using System.Collections.Immutable;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.Core.Settings;

public static class SettingsTransfer
{
    public static AppSettings ForImport(AppSettings imported, AppSettings current, IReadOnlySet<string> devices,
        string? automaticDeviceKey) => imported with
    {
        Privacy = current.Privacy,
        Camera = AdaptCamera(imported.Camera, current.Camera.DeviceKey, devices, automaticDeviceKey),
        Scenes = imported.Scenes.Select(scene => scene with
        {
            Camera = AdaptCamera(scene.Camera, current.Camera.DeviceKey, devices, automaticDeviceKey)
        }).ToImmutableArray()
    };

    private static CameraSettings AdaptCamera(CameraSettings imported, string? localDeviceKey,
        IReadOnlySet<string> devices, string? automaticDeviceKey)
    {
        var sourceKey = imported.DeviceKey;
        if (sourceKey is null && imported.PreviewResolutions.Count == 1)
            sourceKey = imported.PreviewResolutions.Keys.Single();
        if (sourceKey is null || devices.Contains(sourceKey))
            return imported;

        var deviceKey = imported.DeviceKey is null ? null : localDeviceKey;
        var outputKey = deviceKey ?? automaticDeviceKey;
        var modes = imported.PreviewResolutions;
        if (outputKey is not null && !modes.ContainsKey(outputKey))
        {
            var resolution = modes.GetValueOrDefault(sourceKey);
            if (resolution != PreviewResolution.Automatic)
                modes = modes.SetItem(outputKey, resolution);
        }

        return imported with { DeviceKey = deviceKey, PreviewResolutions = modes };
    }
}
