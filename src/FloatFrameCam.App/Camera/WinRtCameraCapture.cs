using FloatFrameCam.Core.Camera;
using FloatFrameCam.App.Windows;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;

namespace FloatFrameCam.App.Camera;

internal sealed class WinRtCameraCapture(LocalLog log) : ICameraCapture
{
    private sealed record Source(string Key, string Name, MediaFrameSourceGroup Group, MediaFrameSourceInfo Info);

    private MediaCapture? _capture;
    private MediaFrameReader? _reader;
    private TypedFrameHandler? _handler;
    private MediaCaptureFailedEventHandler? _failed;

    private sealed class TypedFrameHandler(PreviewResolution previewResolution,
        Action<CameraFrame> onFrame, Action<CameraFailure> onFault)
    {
        private readonly object _gate = new();
        private bool _stopped;
        private long _firstFrame;
        private long _lastFrame;
        private int _arrivals;
        private int _convertedFrames;

        public void OnFrame(MediaFrameReader reader, MediaFrameArrivedEventArgs args)
        {
            Interlocked.Increment(ref _arrivals);
            if (!Monitor.TryEnter(_gate))
                return;

            try
            {
                if (_stopped)
                    return;

                using var frame = reader.TryAcquireLatestFrame();
                using var bitmap = frame?.VideoMediaFrame?.SoftwareBitmap;
                if (bitmap is null)
                    return;

                using var converted = bitmap.BitmapPixelFormat == BitmapPixelFormat.Bgra8
                    ? null : SoftwareBitmap.Convert(bitmap, BitmapPixelFormat.Bgra8);
                onFrame(BitmapCopy.Copy(converted ?? bitmap, previewResolution));
                _lastFrame = System.Diagnostics.Stopwatch.GetTimestamp();
                if (_convertedFrames++ == 0)
                    _firstFrame = _lastFrame;
            }
            catch (Exception ex)
            {
                onFault(MapFailure(ex.HResult, "Frame"));
            }
            finally
            {
                Monitor.Exit(_gate);
            }
        }

        public void Stop()
        {
            lock (_gate)
                _stopped = true;
        }

        public string? Summary()
        {
            if (_convertedFrames == 0)
                return null;
            var seconds = System.Diagnostics.Stopwatch.GetElapsedTime(_firstFrame, _lastFrame).TotalSeconds;
            var fps = seconds > 0 ? (_convertedFrames - 1) / seconds : 0;
            return FormattableString.Invariant($"arrivals={_arrivals} frames={_convertedFrames} seconds={seconds:F2} fps={fps:F2}");
        }
    }

    public async Task<IReadOnlyList<CameraDevice>> GetDevicesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var sources = await FindSourcesAsync(cancellationToken);
            var duplicateNames = sources.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> counts = new(StringComparer.OrdinalIgnoreCase);
            return sources.Select(s =>
            {
                if (!duplicateNames.Contains(s.Name))
                    return new CameraDevice(s.Key, s.Name);
                counts[s.Name] = counts.GetValueOrDefault(s.Name) + 1;
                return new CameraDevice(s.Key, $"{s.Name} ({counts[s.Name]})");
            }).ToArray();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw MapFailure(ex.HResult, "Enumerate");
        }
    }

    public async Task StartAsync(string deviceKey, PreviewResolution previewResolution, Action<CameraFrame> onFrame,
        Action<CameraFailure> onFault, CancellationToken cancellationToken)
    {
        try
        {
            var source = (await FindSourcesAsync(cancellationToken)).FirstOrDefault(s => s.Key == deviceKey);
            if (source is null)
                throw new CameraFailure(CameraState.Disconnected, "Source");

            _capture = new MediaCapture();
            _failed = (_, args) => onFault(MapFailure(unchecked((int)args.Code), "CaptureFailed"));
            _capture.Failed += _failed;
            await _capture.InitializeAsync(new MediaCaptureInitializationSettings
            {
                SourceGroup = source.Group,
                MemoryPreference = MediaCaptureMemoryPreference.Cpu,
                StreamingCaptureMode = StreamingCaptureMode.Video,
                SharingMode = MediaCaptureSharingMode.SharedReadOnly
            });
            cancellationToken.ThrowIfCancellationRequested();

            var frameSource = _capture.FrameSources[source.Info.Id];
            _handler = new TypedFrameHandler(previewResolution, onFrame, onFault);
            _reader = await StartReaderAsync(_capture, frameSource, previewResolution, _handler, cancellationToken);

            var format = frameSource.CurrentFormat;
            var rate = format.FrameRate;
            log.Write("INFO", "StreamNegotiated",
                metrics: $"{format.VideoFormat.Width}x{format.VideoFormat.Height} fps={rate.Numerator}/{rate.Denominator}");
        }
        catch (Exception ex) when (ex is not (CameraFailure or OperationCanceledException))
        {
            throw MapFailure(ex.HResult, "Start");
        }
    }

    public async Task StopAsync()
    {
        var reader = _reader;
        var capture = _capture;
        var handler = _handler;
        var failed = _failed;
        _reader = null;
        _capture = null;
        _handler = null;
        _failed = null;

        try
        {
            try
            {
                if (capture is not null && failed is not null)
                    capture.Failed -= failed;
            }
            finally
            {
                if (reader is not null)
                {
                    handler?.Stop();
                    if (handler is not null)
                        reader.FrameArrived -= handler.OnFrame;
                    await reader.StopAsync();
                }
            }
        }
        finally
        {
            try { reader?.Dispose(); }
            finally { capture?.Dispose(); }
        }
        if (capture is not null)
            log.Write("INFO", "CaptureReleased", metrics: handler?.Summary());
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    private async Task<MediaFrameReader> StartReaderAsync(MediaCapture capture,
        MediaFrameSource source, PreviewResolution previewResolution, TypedFrameHandler handler,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (previewResolution != PreviewResolution.Automatic)
        {
            try
            {
                var format = source.CurrentFormat.VideoFormat;
                var native = new FrameSize((int)format.Width, (int)format.Height);
                var output = native.FitPreview(previewResolution);
                if (output != native)
                {
                    var size = new BitmapSize { Width = (uint)output.Width, Height = (uint)output.Height };
                    var scaledReader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Argb32, size);
                    var activeReader = await StartAttemptAsync(scaledReader, handler, cancellationToken);
                    log.Write("INFO", "PreviewReaderSize", metrics: $"{output.Width}x{output.Height}");
                    return activeReader;
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                log.Write("WARN", "PreviewSoftwareScaling", ex.HResult);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var reader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Argb32);
            return await StartAttemptAsync(reader, handler, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return await StartAttemptAsync(await capture.CreateFrameReaderAsync(source), handler, cancellationToken);
        }
    }

    private static async Task<MediaFrameReader> StartAttemptAsync(MediaFrameReader reader,
        TypedFrameHandler handler, CancellationToken cancellationToken)
    {
        var subscribed = false;
        var started = false;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
            reader.FrameArrived += handler.OnFrame;
            subscribed = true;
            var status = await reader.StartAsync();
            started = status == MediaFrameReaderStartStatus.Success;
            cancellationToken.ThrowIfCancellationRequested();
            if (!started)
                throw new CameraFailure(CameraState.Error, $"ReaderStart:{status}");
            return reader;
        }
        catch
        {
            try
            {
                if (subscribed)
                    reader.FrameArrived -= handler.OnFrame;
                if (started)
                    await reader.StopAsync();
            }
            finally { reader.Dispose(); }
            throw;
        }
    }

    private static async Task<Source[]> FindSourcesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var groups = await MediaFrameSourceGroup.FindAllAsync();
        cancellationToken.ThrowIfCancellationRequested();

        return groups.SelectMany(group => group.SourceInfos
                .Where(info => info.SourceKind == MediaFrameSourceKind.Color &&
                    info.MediaStreamType is MediaStreamType.VideoPreview or MediaStreamType.VideoRecord)
                .Select(info => new Source($"{group.Id.Length}:{group.Id}{info.Id}", group.DisplayName, group, info)))
            .OrderBy(s => s.Info.MediaStreamType != MediaStreamType.VideoPreview)
            .ThenBy(s => s.Key, StringComparer.Ordinal)
            .DistinctBy(s => s.Info.DeviceInformation?.Id ?? s.Group.Id, StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Key, StringComparer.Ordinal)
            .ToArray();
    }

    private static CameraFailure MapFailure(int code, string operation) => new(code switch
    {
        unchecked((int)0x80070005) => CameraState.PermissionDenied,
        unchecked((int)0x800700AA) or unchecked((int)0x80070020) or unchecked((int)0xC00D3704) => CameraState.Busy,
        unchecked((int)0x8007048F) or unchecked((int)0xC00D3EA2) => CameraState.Disconnected,
        _ => CameraState.Error
    }, operation, code);
}
