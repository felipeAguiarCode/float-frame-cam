using System.Collections.Immutable;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.Core.Settings;

public static class SettingsValidator
{
    public static bool IsRgb(string? value) =>
        value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    private static double Range(double value, double fallback, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    public static AppSettings Validate(AppSettings settings)
    {
        var usedKeys = new HashSet<ShortcutChord>();
        var shortcuts = ValidateShortcuts(settings.Shortcuts ?? new(), usedKeys);
        var scenes = settings.Scenes.IsDefaultOrEmpty ? ImmutableArray<PlayerScene>.Empty : settings.Scenes;
        var ids = new HashSet<Guid>();
        var validated = scenes.Where(scene => scene is not null && scene.Id != Guid.Empty &&
            !string.IsNullOrWhiteSpace(scene.Name) && ids.Add(scene.Id))
            .Select(scene => ValidateScene(scene, usedKeys)).ToImmutableArray();
        return ValidatePlayer(settings) with
        {
            Shortcuts = shortcuts,
            Scenes = validated.SequenceEqual(scenes) ? scenes : validated
        };
    }

    private static ShortcutSettings ValidateShortcuts(ShortcutSettings shortcuts, HashSet<ShortcutChord> used)
    {
        var bindings = shortcuts.Bindings ?? ImmutableDictionary<PlayerAction, ShortcutChord?>.Empty;
        var result = shortcuts with
        {
            Bindings = bindings.RemoveRange(bindings.Keys.Where(action => !Enum.IsDefined(action))),
            Resize = Enum.IsDefined(shortcuts.Resize) ? shortcuts.Resize : ResizeShortcut.Ctrl
        };
        foreach (var action in Enum.GetValues<PlayerAction>())
        {
            var chord = result.For(action);
            if (chord is not null && (!chord.IsValid() || !used.Add(chord)))
                result = result with { Bindings = result.Bindings.SetItem(action, null) };
        }
        return result;
    }

    private static PlayerScene ValidateScene(PlayerScene scene, HashSet<ShortcutChord> used)
    {
        var player = ValidatePlayer(new AppSettings { Appearance = scene.Appearance, Camera = scene.Camera, Window = scene.Window });
        return scene with
        {
            Name = scene.Name.Trim(),
            Appearance = player.Appearance,
            Camera = player.Camera,
            Window = player.Window,
            Shortcut = scene.Shortcut is { } chord && chord.IsValid() && used.Add(chord) ? chord : null
        };
    }

    private static AppSettings ValidatePlayer(AppSettings settings)
    {
        var appearance = settings.Appearance ?? new();
        var shadow = appearance.Shadow ?? new();
        var border = appearance.Border ?? new();
        var neon = border.Neon ?? new();
        var perspective = appearance.Perspective ?? new();
        var camera = settings.Camera ?? new();
        var modes = camera.PreviewResolutions ?? ImmutableDictionary<string, PreviewResolution>.Empty;
        var window = settings.Window ?? new();
        var position = window.Position;
        var radius = Range(appearance.CornerRadius, 16, 0, 64);

        return settings with
        {
            Appearance = appearance with
            {
                Shape = Enum.IsDefined(appearance.Shape) ? appearance.Shape : CameraShape.RoundedRectangle,
                RectangleAspect = Enum.IsDefined(appearance.RectangleAspect) ? appearance.RectangleAspect : RectangleAspect.Portrait4x5,
                Size = Range(appearance.Size, AppearanceSettings.DefaultSize, AppearanceSettings.MinimumSize, AppearanceSettings.MaximumSize),
                CustomWidth = Range(appearance.CustomWidth, AppearanceSettings.DefaultCustomWidth,
                    AppearanceSettings.MinimumSize, AppearanceSettings.MaximumSize),
                CustomHeight = Range(appearance.CustomHeight, AppearanceSettings.DefaultCustomHeight,
                    AppearanceSettings.MinimumSize, AppearanceSettings.MaximumSize),
                CornerRadius = radius,
                RectangleCorners = appearance.RectangleCorners?.Clamp(64, radius),
                SquareCorners = appearance.SquareCorners.Clamp(64),
                Shadow = shadow with
                {
                    Color = IsRgb(shadow.Color) ? shadow.Color.ToUpperInvariant() : "#52C6A2",
                    Opacity = Range(shadow.Opacity, 0.65, 0, 1),
                    BlurRadius = Range(shadow.BlurRadius, 24, 0, 48),
                    OffsetX = Range(shadow.OffsetX, 0, -64, 64),
                    OffsetY = Range(shadow.OffsetY, 0, -64, 64)
                },
                Perspective = perspective with
                {
                    Yaw = Range(perspective.Yaw, 24, -55, 55),
                    Pitch = Range(perspective.Pitch, -5, -45, 45),
                    Roll = Range(perspective.Roll, 0, -45, 45),
                    Strength = Range(perspective.Strength, 0.5, 0, 1)
                },
                Border = border with
                {
                    Color = IsRgb(border.Color) ? border.Color.ToUpperInvariant() : "#00CAFD",
                    Thickness = Range(border.Thickness, 3, 1, 12),
                    Neon = neon with
                    {
                        Opacity = Range(neon.Opacity, 0.75, 0, 1),
                        BlurRadius = Range(neon.BlurRadius, 16, 0, 48)
                    }
                }
            },
            Camera = camera with
            {
                DeviceKey = string.IsNullOrWhiteSpace(camera.DeviceKey) ? null : camera.DeviceKey,
                Zoom = Range(camera.Zoom, 1, 1, 3),
                PanX = Range(camera.PanX, 0, -1, 1),
                PanY = Range(camera.PanY, 0, -1, 1),
                PreviewResolutions = modes.RemoveRange(modes
                    .Where(entry => string.IsNullOrWhiteSpace(entry.Key) ||
                        entry.Value == PreviewResolution.Automatic || !Enum.IsDefined(entry.Value))
                    .Select(entry => entry.Key))
            },
            Window = window with
            {
                Position = position is not null && !string.IsNullOrWhiteSpace(position.MonitorKey)
                    ? position with { X = Range(position.X, 0, 0, 1), Y = Range(position.Y, 0, 0, 1) }
                    : null
            }
        };
    }
}
