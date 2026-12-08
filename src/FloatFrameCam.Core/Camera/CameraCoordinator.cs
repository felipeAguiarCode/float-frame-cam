using System.Collections.Immutable;

namespace FloatFrameCam.Core.Camera;

// Intent, polling and lifecycle calls belong to one UI context. Capture callbacks only touch their session.
public sealed class CameraCoordinator(ICameraCapture capture, TimeProvider? clock = null) : IAsyncDisposable
{
    private sealed class Session : IDisposable
    {
        private int _previewResolution;
        internal readonly LatestFrame Frames = new();
        internal CameraFailure? Fault;
        internal long? LastFrameTime;
        internal bool ReaderStarted;

        internal PreviewResolution Resolution
        {
            get => (PreviewResolution)Volatile.Read(ref _previewResolution);
            set => Volatile.Write(ref _previewResolution, (int)value);
        }

        public void Dispose() => Frames.Dispose();
    }

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly SemaphoreSlim _operations = new(1);
    private CancellationTokenSource? _revision;
    private Session? _session;
    private string? _chosenKey;
    private string? _automaticKey;
    private ImmutableDictionary<string, PreviewResolution> _resolutions = ImmutableDictionary<string, PreviewResolution>.Empty;
    private bool _hasCapture;
    private bool _nativePreview;
    private bool _visible;
    private bool _enabled = true;
    private bool _paused;
    private bool _locked;
    private bool _suspended;
    private bool _exiting;

    public CameraState State { get; private set; }
    public bool CaptureRequested => _enabled && _visible && !_paused && !_locked && !_suspended && !_exiting;
    public string? ActiveDeviceKey { get; private set; }
    public string? AutomaticDeviceKey => _automaticKey;
    public string? ResolvedDeviceKey => _chosenKey ?? _automaticKey;
    public event Action? Changed;
    public event Action<CameraFailure>? Failure;

    public Task InitializeAsync(string? key, bool paused, bool locked = false,
        ImmutableDictionary<string, PreviewResolution>? resolutions = null, bool nativePreview = false, bool enabled = true)
    {
        _chosenKey = key;
        _nativePreview = nativePreview;
        if (resolutions is not null)
            _resolutions = resolutions;
        _paused = paused;
        _locked = locked;
        _enabled = enabled;
        _visible = true;
        return ReconcileAsync();
    }

    public Task SetEnabledAsync(bool enabled)
    {
        if (_enabled == enabled)
            return Task.CompletedTask;
        _enabled = enabled;
        return ReconcileAsync();
    }

    public Task SetVisibleAsync(bool visible)
    {
        if (_visible == visible)
            return Task.CompletedTask;
        _visible = visible;
        return ReconcileAsync();
    }

    public Task SetPausedAsync(bool paused)
    {
        if (_paused == paused)
            return Task.CompletedTask;
        _paused = paused;
        return ReconcileAsync();
    }

    public Task SetLockedAsync(bool locked)
    {
        var wasRequested = CaptureRequested;
        _locked = locked;
        return wasRequested != CaptureRequested ? ReconcileAsync() : Task.CompletedTask;
    }

    public Task SetSuspendedAsync(bool suspended)
    {
        var wasRequested = CaptureRequested;
        _suspended = suspended;
        return wasRequested != CaptureRequested ? ReconcileAsync() : Task.CompletedTask;
    }

    public Task SelectAsync(string? key, ImmutableDictionary<string, PreviewResolution>? resolutions = null,
        bool? nativePreview = null)
    {
        _resolutions = resolutions ?? _resolutions;
        _nativePreview = nativePreview ?? _nativePreview;
        if (_chosenKey == key)
        {
            if (_session is { } session)
                session.Resolution = ResolutionFor(ActiveDeviceKey);
            return Task.CompletedTask;
        }
        _chosenKey = key;
        return ReconcileAsync();
    }

    public Task RetryAsync() => CaptureRequested ? ReconcileAsync() : Task.CompletedTask;

    public async Task<CameraFrame?> PollAsync()
    {
        var session = _session;
        if (session is null)
            return null;

        var fault = Interlocked.Exchange(ref session.Fault, null);
        if (fault is not null)
        {
            await ReconcileAsync(fault);
            return null;
        }

        var frame = session.Frames.Take();
        if (frame is not null)
        {
            session.LastFrameTime = _clock.GetTimestamp();
            SetState(CameraState.Running);
            if (_session != session)
            {
                frame.Dispose();
                return null;
            }
            return frame;
        }

        if (session.ReaderStarted && session.LastFrameTime is long lastTime &&
            _clock.GetElapsedTime(lastTime) >= TimeSpan.FromSeconds(5))
            await ReconcileAsync(new CameraFailure(
                State == CameraState.Starting ? CameraState.Error : CameraState.Disconnected, "FrameTimeout"));

        return null;
    }

    public Task ReportPresentationFailureAsync(int code) =>
        ReconcileAsync(new CameraFailure(CameraState.Error, "Presentation", code));

    private async Task ReconcileAsync(CameraFailure? failure = null)
    {
        var previous = _revision;
        using var revision = new CancellationTokenSource();
        _revision = revision;
        previous?.Cancel();
        var token = revision.Token;
        _session?.Dispose();
        _session = null;
        ActiveDeviceKey = null;
        try
        {
            SetState(failure?.State ?? (CaptureRequested ? CameraState.Starting : _paused ? CameraState.Paused : CameraState.Stopped),
                force: true);
            if (failure is not null)
                Failure?.Invoke(failure);

            await _operations.WaitAsync();
            try
            {
                if (token.IsCancellationRequested)
                    return;

                await StopCaptureAsync();
                if (!CaptureRequested || failure is not null || token.IsCancellationRequested)
                    return;

                var devices = await capture.GetDevicesAsync(token);
                token.ThrowIfCancellationRequested();
                var key = _chosenKey ?? _automaticKey;
                if (key is null && devices.Count > 0)
                    key = _automaticKey = devices[0].Key;
                if (key is null)
                    throw new CameraFailure(CameraState.NoDevice, "NoSource");
                if (!devices.Any(device => device.Key == key))
                    throw new CameraFailure(CameraState.Disconnected, "SelectedSourceMissing");

                var session = new Session { Resolution = ResolutionFor(key) };
                _session = session;
                ActiveDeviceKey = key;
                _hasCapture = true;
                await capture.StartAsync(key, () => session.Resolution, session.Frames.Offer,
                    fault => Interlocked.CompareExchange(ref session.Fault, fault, null), token);
                token.ThrowIfCancellationRequested();
                session.LastFrameTime ??= _clock.GetTimestamp();
                session.ReaderStarted = true;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await StopCaptureAsync();
            }
            catch (Exception ex)
            {
                await StopCaptureAsync();
                if (token.IsCancellationRequested)
                    return;

                _session?.Dispose();
                _session = null;
                ActiveDeviceKey = null;
                var error = ex as CameraFailure ?? new CameraFailure(CameraState.Error, "Lifecycle", ex.HResult);
                SetState(error.State);
                Failure?.Invoke(error);
            }
            finally { _operations.Release(); }
        }
        finally
        {
            if (_revision == revision)
                _revision = null;
        }
    }

    private PreviewResolution ResolutionFor(string? key) =>
        _nativePreview || key is null ? PreviewResolution.Automatic : _resolutions.GetValueOrDefault(key);

    private async Task StopCaptureAsync()
    {
        if (!_hasCapture)
            return;
        _hasCapture = false;
        try { await capture.StopAsync(); }
        catch (Exception ex) { Failure?.Invoke(new CameraFailure(CameraState.Error, "Stop", ex.HResult)); }
    }

    private void SetState(CameraState state, bool force = false)
    {
        if (State == state && !force)
            return;
        State = state;
        Changed?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        if (_exiting)
            return;
        _exiting = true;
        await ReconcileAsync();
        await capture.DisposeAsync();
        // Invalidated callers may still be completing their pending semaphore waits.
    }
}
