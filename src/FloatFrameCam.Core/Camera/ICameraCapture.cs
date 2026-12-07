namespace FloatFrameCam.Core.Camera;

public enum CameraState
{
    Stopped, Starting, Running, Paused, NoDevice, PermissionDenied, Busy, Disconnected, Error
}

public sealed record CameraDevice(string Key, string DisplayName);

public sealed class CameraFailure(CameraState state, string operation, int? code = null)
    : Exception(operation)
{
    public CameraState State { get; } = state;
    public string Operation { get; } = operation;
    public int? Code { get; } = code;
}

public interface ICameraCapture : IAsyncDisposable
{
    Task<IReadOnlyList<CameraDevice>> GetDevicesAsync(CancellationToken cancellationToken);

    // The session owns native resources until StopAsync completes. The frame callback owns each delivered frame.
    // readPreviewResolution may be called on the reader thread for each frame.
    Task StartAsync(string deviceKey, Func<PreviewResolution> readPreviewResolution, Action<CameraFrame> onFrame,
        Action<CameraFailure> onFault, CancellationToken cancellationToken);

    Task StopAsync();
}
