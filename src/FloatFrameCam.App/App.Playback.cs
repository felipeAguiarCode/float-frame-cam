using System.Diagnostics;
using System.Globalization;
using System.Windows.Threading;
using FloatFrameCam.App.Camera;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;

namespace FloatFrameCam.App;

public partial class App
{
    private static readonly long FrameInterval = (long)Math.Ceiling(Stopwatch.Frequency / 30.0);
    private readonly WpfFramePresenter _presenter = new();
    private readonly DispatcherTimer _frameTimer = new(DispatcherPriority.Render)
    {
        Interval = TimeSpan.FromMilliseconds(12)
    };
    private bool _polling;
    private int _presented;
    private long _firstPresentation;
    private long _lastPresentation;
    private long _startRequest;
    private long _nextPresentation;
    private SizeD? _resolution;

    private void CameraChanged()
    {
        if (_camera.State != CameraState.Running)
        {
            LogFrameSummary();
            _presenter.Clear();
            _resolution = null;
        }
        if (_camera.State == CameraState.Starting)
        {
            _startRequest = Stopwatch.GetTimestamp();
            _nextPresentation = _startRequest;
            if (!_exiting)
                _frameTimer.Start();
        }
        else if (_camera.State != CameraState.Running)
        {
            _frameTimer.Stop();
        }

        if (!UsesAvatar)
            _overlay.SetCameraState(_camera.State, preserveFrame: true);
        _settingsModel.SetCameraStatus(_camera.State, _resolution, _camera.ResolvedDeviceKey);
    }

    private async Task PresentLatestAsync()
    {
        var now = Stopwatch.GetTimestamp();
        if (_polling || _exiting || UsesAvatar || now < _nextPresentation)
            return;
        _polling = true;
        try
        {
            using var frame = await _camera.PollAsync();
            if (frame is null || _exiting || UsesAvatar || !_camera.CaptureRequested)
                return;
            var bitmap = _presenter.Present(frame);
            _overlay.SetFrame(bitmap);
            _lastPresentation = Stopwatch.GetTimestamp();
            // Keep the 30 FPS cadence despite dispatcher timer jitter, without catching up after a long gap.
            _nextPresentation = Math.Max(_nextPresentation, now - FrameInterval / 2) + FrameInterval;
            if (_presented++ == 0)
            {
                _firstPresentation = _lastPresentation;
                _log.Write("INFO", "FirstFrame", metrics: string.Create(CultureInfo.InvariantCulture,
                    $"{frame.Width}x{frame.Height} ms={Stopwatch.GetElapsedTime(_startRequest, _firstPresentation).TotalMilliseconds:F0}"));
            }
            _resolution = new SizeD(frame.Width, frame.Height);
            _settingsModel.SetCameraStatus(CameraState.Running, _resolution, _camera.ResolvedDeviceKey);
        }
        catch (Exception ex)
        {
            await _camera.ReportPresentationFailureAsync(ex.HResult);
        }
        finally { _polling = false; }
    }

    private void LogFrameSummary()
    {
        if (_presented == 0)
            return;
        var seconds = Stopwatch.GetElapsedTime(_firstPresentation, _lastPresentation).TotalSeconds;
        var fps = seconds > 0 ? (_presented - 1) / seconds : 0;
        _log.Write("INFO", "PreviewEnded", metrics: string.Create(CultureInfo.InvariantCulture,
            $"frames={_presented} seconds={seconds:F2} fps={fps:F2}"));
        _presented = 0;
    }
}
