using System.Collections.Immutable;
using System.Text.Json.Serialization;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;

namespace FloatFrameCam.Core.Settings;

public enum CameraShape { RoundedRectangle, Circle, Square, Oval, Capsule, Hexagon, Diamond, CustomRectangle }
public enum RectangleAspect { Portrait4x5, Portrait3x4, Landscape4x3, Landscape16x9, Portrait9x16, Landscape16x10, Landscape21x9 }

public sealed record ShadowSettings(bool Enabled = true, string Color = "#52C6A2",
    double Opacity = 0.65, double BlurRadius = 24, double OffsetX = 0, double OffsetY = 0)
{
    public bool IsVisible() => Enabled && Opacity > 0 && (BlurRadius > 0 || OffsetX != 0 || OffsetY != 0);
}

public sealed record NeonSettings(bool Enabled = false, double Opacity = 0.75, double BlurRadius = 16);

public sealed record PerspectiveSettings(bool Enabled = false, double Yaw = 24, double Pitch = -5,
    double Roll = 0, double Strength = 0.5);

public enum BorderPreset
{
    Custom, InstagramStories, Aurora, Sunset, CloseFriends, BrilliantWhite, Cyberpunk, Gold, Ice, Ruby,
    Ocean, Amethyst, Flame, Rainbow, Copper
}

public sealed record BorderSettings
{
    public bool Enabled { get; init; }
    public BorderPreset Preset { get; init; }
    public bool AnimatePreset { get; init; } = true;
    public string Color { get; init; } = "#00CAFD";
    public double Thickness { get; init; } = 3;
    public NeonSettings Neon { get; init; } = new();

    public NeonSettings ResolveNeon() => Preset switch
    {
        BorderPreset.InstagramStories => new(true, 1, 18),
        BorderPreset.Aurora => new(true, 0.75, 16),
        BorderPreset.Sunset => new(true, 0.75, 14),
        BorderPreset.CloseFriends => new(true, 0.9, 15),
        BorderPreset.BrilliantWhite => new(true, 1, 20),
        BorderPreset.Cyberpunk => new(true, 1, 22),
        BorderPreset.Gold => new(true, 0.75, 13),
        BorderPreset.Ice => new(true, 0.8, 17),
        BorderPreset.Ruby => new(true, 0.9, 16),
        BorderPreset.Ocean => new(true, 0.9, 18),
        BorderPreset.Amethyst => new(true, 0.95, 20),
        BorderPreset.Flame => new(true, 1, 19),
        BorderPreset.Rainbow => new(true, 0.85, 18),
        BorderPreset.Copper => new(true, 0.8, 14),
        _ => Neon
    };
}

public sealed record AppearanceSettings
{
    public const double DefaultSize = 320;
    public const double DefaultCustomWidth = 320;
    public const double DefaultCustomHeight = 240;
    public const double MinimumSize = 120;
    public const double MaximumSize = 640;
    public CameraShape Shape { get; init; } = CameraShape.RoundedRectangle;
    public double Size { get; init; } = DefaultSize;
    public double CustomWidth { get; init; } = DefaultCustomWidth;
    public double CustomHeight { get; init; } = DefaultCustomHeight;
    public RectangleAspect RectangleAspect { get; init; } = RectangleAspect.Portrait4x5;
    public double CornerRadius { get; init; } = 16;
    public CornerRadii? RectangleCorners { get; init; }
    public CornerRadii SquareCorners { get; init; }
    public ShadowSettings Shadow { get; init; } = new();
    public BorderSettings Border { get; init; } = new();
    public PerspectiveSettings Perspective { get; init; } = new();

    public bool HasAdjustableAspect() => Shape is CameraShape.RoundedRectangle or CameraShape.Oval or CameraShape.Capsule;

    public double FloatingSize() => Shape == CameraShape.CustomRectangle ? Math.Max(CustomWidth, CustomHeight) : Size;

    public AppearanceSettings ResizeTo(double size)
    {
        var target = Math.Clamp(size, MinimumSize, MaximumSize);
        if (Shape != CameraShape.CustomRectangle)
            return this with { Size = target };

        var scale = target / FloatingSize();
        return this with
        {
            CustomWidth = Math.Clamp(CustomWidth * scale, MinimumSize, MaximumSize),
            CustomHeight = Math.Clamp(CustomHeight * scale, MinimumSize, MaximumSize)
        };
    }

    public CornerRadii CornersForShape() => Shape switch
    {
        CameraShape.RoundedRectangle or CameraShape.CustomRectangle => RectangleCorners ?? CornerRadii.Uniform(CornerRadius),
        CameraShape.Square => SquareCorners,
        _ => default
    };
}

public sealed record CameraSettings(string? DeviceKey = null, bool Mirror = true,
    double Zoom = 1, double PanX = 0, double PanY = 0)
{
    public ImmutableDictionary<string, PreviewResolution> PreviewResolutions { get; init; } =
        ImmutableDictionary<string, PreviewResolution>.Empty;
    public VideoLooks Looks { get; init; } = new();
    public CameraAdjustments Adjustments { get; init; } = new();
}

public sealed record WindowPosition(string MonitorKey, double X, double Y);
public sealed record WindowSettings(bool AlwaysOnTop = true, WindowPosition? Position = null,
    [property: JsonPropertyName("fullscreenSquare")] bool Fullscreen = false);
public sealed record PrivacySettings(bool ManuallyPaused = false);

public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public AppearanceSettings Appearance { get; init; } = new();
    public CameraSettings Camera { get; init; } = new();
    public AvatarSettings Avatar { get; init; } = new();
    public WindowSettings Window { get; init; } = new();
    public PrivacySettings Privacy { get; init; } = new();
    public ShortcutSettings Shortcuts { get; init; } = new();
    public ImmutableArray<PlayerScene> Scenes { get; init; } = [];
    public ImmutableArray<ImportedLut> ImportedLuts { get; init; } = [];

    public AppSettings ResetAppearance() => new()
    {
        Camera = new CameraSettings(DeviceKey: Camera.DeviceKey) { PreviewResolutions = Camera.PreviewResolutions },
        Avatar = Avatar,
        Window = new WindowSettings(Position: Window.Position),
        Privacy = Privacy,
        Shortcuts = Shortcuts,
        Scenes = Scenes,
        ImportedLuts = ImportedLuts
    };
}
