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

    // The session owns native resources until StopAsync completes. onFrame takes ownership.
    Task StartAsync(string deviceKey, PreviewResolution previewResolution, Action<CameraFrame> onFrame,
        Action<CameraFailure> onFault, CancellationToken cancellationToken);

    Task StopAsync();
}
