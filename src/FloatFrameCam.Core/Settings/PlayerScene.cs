using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.Core.Settings;

public sealed record PlayerScene(Guid Id, string Name)
{
    public AppearanceSettings Appearance { get; init; } = new();
    public CameraSettings Camera { get; init; } = new();
    public AvatarSettings Avatar { get; init; } = new();
    public WindowSettings Window { get; init; } = new();
    public ShortcutChord? Shortcut { get; init; }

    public PlayerScene Snapshot(AppSettings settings, string? resolvedDeviceKey)
    {
        var key = settings.Camera.DeviceKey ?? resolvedDeviceKey;
        return this with
        {
            Appearance = settings.Appearance,
            Camera = settings.Camera with { DeviceKey = key },
            Avatar = settings.Avatar,
            Window = settings.Window
        };
    }

    public AppSettings Apply(AppSettings current)
    {
        var modes = current.Camera.PreviewResolutions;
        if (Camera.DeviceKey is { } key)
        {
            var resolution = Camera.PreviewResolutions.GetValueOrDefault(key);
            modes = resolution == PreviewResolution.Automatic ? modes.Remove(key) : modes.SetItem(key, resolution);
        }
        return current with
        {
            Appearance = Appearance,
            Camera = Camera with { PreviewResolutions = modes },
            Avatar = Avatar,
            Window = Window
        };
    }
}
