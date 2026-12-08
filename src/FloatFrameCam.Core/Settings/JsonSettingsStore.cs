using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;

namespace FloatFrameCam.Core.Settings;

public enum SettingsLoadStatus { Ready, Adjusted, Corrupt, FutureVersion, Unreadable }

public sealed record SettingsLoadResult(AppSettings Settings, SettingsLoadStatus Status = SettingsLoadStatus.Ready,
    bool CanOverwrite = true);

public interface ISettingsStore
{
    Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}

public sealed class JsonSettingsStore(string path) : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        WriteIndented = true
    };

    private readonly string _path = Path.GetFullPath(path);
    private readonly SemaphoreSlim _writes = new(1);

    public string FilePath => _path;

    public async Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(_path);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var reader = new SettingsReader(document.RootElement);
            if (reader.Read("schemaVersion", AppSettings.CurrentSchemaVersion) > AppSettings.CurrentSchemaVersion)
                return SafeDefaults(SettingsLoadStatus.FutureVersion, canOverwrite: false);

            return ReadSettings(reader);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(new AppSettings());
        }
        catch (JsonException)
        {
            var safe = SafeDefaults(SettingsLoadStatus.Corrupt);
            try
            {
                var backup = Path.Combine(Path.GetDirectoryName(_path)!,
                    $"settings.corrupt-{DateTime.UtcNow:yyyyMMddTHHmmssfff}-{Guid.NewGuid():N}.json");
                File.Move(_path, backup);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return SafeDefaults(SettingsLoadStatus.Corrupt, canOverwrite: false);
            }

            try { await SaveAsync(safe.Settings, cancellationToken); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return SafeDefaults(SettingsLoadStatus.Unreadable);
            }
            return safe;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return SafeDefaults(SettingsLoadStatus.Unreadable, canOverwrite: false);
        }
    }

    public static async Task<AppSettings> ReadImportAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        var reader = new SettingsReader(root);
        if (!root.TryGetProperty("schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number ||
            !schema.TryGetInt32(out var version) || version < 1)
            throw new JsonException("Expected a settings schema version.");
        if (version > AppSettings.CurrentSchemaVersion)
            throw new NotSupportedException("The settings file uses a newer schema version.");
        if (!HasObject("appearance") || !HasObject("camera") || !HasObject("window"))
            throw new JsonException("Expected appearance, camera and window settings.");

        var result = ReadSettings(reader);
        if (result.Status != SettingsLoadStatus.Ready)
            throw new JsonException("The file contains invalid settings.");
        return result.Settings;

        bool HasObject(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object;
    }

    private static SettingsLoadResult ReadSettings(SettingsReader reader)
    {
        var loaded = reader.ReadSettings();
        var validated = SettingsValidator.Validate(loaded);
        return new(validated, reader.Adjusted || validated != loaded
            ? SettingsLoadStatus.Adjusted : SettingsLoadStatus.Ready);
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        await _writes.WaitAsync(cancellationToken);
        string? temporary = null;
        try
        {
            var directory = Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(directory);
            temporary = Path.Combine(directory, $"settings-{Guid.NewGuid():N}.tmp");
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, SettingsValidator.Validate(settings), JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (File.Exists(_path))
                File.Replace(temporary, _path, null);
            else
                File.Move(temporary, _path);
        }
        finally
        {
            try
            {
                if (temporary is not null)
                    File.Delete(temporary);
            }
            finally { _writes.Release(); }
        }
    }

    private static SettingsLoadResult SafeDefaults(SettingsLoadStatus status, bool canOverwrite = true) =>
        new(new AppSettings { Privacy = new PrivacySettings(true) }, status, canOverwrite);

    private sealed class SettingsReader
    {
        private readonly JsonElement _root;
        public bool Adjusted { get; private set; }

        public SettingsReader(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
                throw new JsonException("Expected a settings object.");
            _root = root;
        }

        public T Read<T>(string path, T fallback)
        {
            var element = _root;
            foreach (var property in path.Split('.'))
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    Adjusted = true;
                    return fallback;
                }

                if (!element.TryGetProperty(property, out var child))
                    return fallback;
                element = child;
            }

            try
            {
                return element.Deserialize<T>(JsonOptions) is { } value ? value : fallback;
            }
            catch (JsonException)
            {
                Adjusted = true;
                return fallback;
            }
        }

        public AppSettings ReadSettings()
        {
            var defaults = new AppSettings();
            var appearance = defaults.Appearance;
            var border = appearance.Border;
            var shadow = appearance.Shadow;
            var neon = border.Neon;
            var camera = defaults.Camera;
            var perspective = appearance.Perspective;
            var radius = Read("appearance.cornerRadius", appearance.CornerRadius);
            var position = Read<JsonElement>("window.position", default);
            var monitor = position.ValueKind == JsonValueKind.Object
                ? Read<string?>("window.position.monitorKey", null) : null;
            if (position.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null or JsonValueKind.Undefined))
                Adjusted = true;
            return new AppSettings
            {
                Appearance = new AppearanceSettings
                {
                    Shape = Read("appearance.shape", appearance.Shape),
                    Size = Read("appearance.size", appearance.Size),
                    CustomWidth = Read("appearance.customWidth", appearance.CustomWidth),
                    CustomHeight = Read("appearance.customHeight", appearance.CustomHeight),
                    RectangleAspect = Read("appearance.rectangleAspect", appearance.RectangleAspect),
                    CornerRadius = radius,
                    RectangleCorners = ReadCorners("appearance.rectangleCorners", CornerRadii.Uniform(radius)),
                    SquareCorners = ReadCorners("appearance.squareCorners", default) ?? default,
                    Perspective = new PerspectiveSettings(Read("appearance.perspective.enabled", perspective.Enabled),
                        Read("appearance.perspective.yaw", perspective.Yaw), Read("appearance.perspective.pitch", perspective.Pitch),
                        Read("appearance.perspective.roll", perspective.Roll), Read("appearance.perspective.strength", perspective.Strength)),
                    Shadow = new ShadowSettings(Read("appearance.shadow.enabled", shadow.Enabled),
                        Read("appearance.shadow.color", shadow.Color), Read("appearance.shadow.opacity", shadow.Opacity),
                        Read("appearance.shadow.blurRadius", shadow.BlurRadius),
                        Read("appearance.shadow.offsetX", shadow.OffsetX), Read("appearance.shadow.offsetY", shadow.OffsetY)),
                    Border = new BorderSettings
                    {
                        Enabled = Read("appearance.border.enabled", border.Enabled),
                        Preset = Read("appearance.border.preset", border.Preset),
                        AnimatePreset = Read("appearance.border.animatePreset", border.AnimatePreset),
                        Color = Read("appearance.border.color", border.Color),
                        Thickness = Read("appearance.border.thickness", border.Thickness),
                        Neon = new NeonSettings(Read("appearance.border.neon.enabled", neon.Enabled),
                            Read("appearance.border.neon.opacity", neon.Opacity),
                            Read("appearance.border.neon.blurRadius", neon.BlurRadius))
                    }
                },
                Camera = new CameraSettings(Read("camera.deviceKey", camera.DeviceKey), Read("camera.mirror", camera.Mirror),
                    Read("camera.zoom", camera.Zoom), Read("camera.panX", camera.PanX), Read("camera.panY", camera.PanY))
                {
                    PreviewResolutions = ReadPreviewResolutions(),
                    Looks = Read("camera.looks", camera.Looks),
                    Adjustments = ReadCameraAdjustments()
                },
                Window = new WindowSettings(Read("window.alwaysOnTop", defaults.Window.AlwaysOnTop), monitor is not null
                    ? new WindowPosition(monitor, Read("window.position.x", 0d), Read("window.position.y", 0d))
                    : null, Read("window.fullscreenSquare", false)),
                Avatar = ReadAvatar(defaults.Avatar),
                Privacy = new PrivacySettings(Read("privacy.manuallyPaused", false)),
                Shortcuts = Read("shortcuts", defaults.Shortcuts),
                Scenes = Read("scenes", defaults.Scenes),
                ImportedLuts = Read("importedLuts", defaults.ImportedLuts)
            };
        }

        private AvatarSettings ReadAvatar(AvatarSettings fallback) =>
            Read<JsonElement>("avatar", default).ValueKind == JsonValueKind.Undefined
                ? fallback : Read("avatar", fallback with { Mode = AvatarMode.Photo });

        private CameraAdjustments ReadCameraAdjustments() => new()
        {
            Exposure = Read("camera.adjustments.exposure", 0d),
            Luminosity = Read("camera.adjustments.luminosity", 0d),
            Highlights = Read("camera.adjustments.highlights", 0d),
            Shadows = Read("camera.adjustments.shadows", 0d),
            Contrast = Read("camera.adjustments.contrast", 0d),
            Brightness = Read("camera.adjustments.brightness", 0d),
            BlackPoint = Read("camera.adjustments.blackPoint", 0d),
            Saturation = Read("camera.adjustments.saturation", 0d),
            Vibrance = Read("camera.adjustments.vibrance", 0d),
            Warmth = Read("camera.adjustments.warmth", 0d),
            Tint = Read("camera.adjustments.tint", 0d),
            Sharpness = Read("camera.adjustments.sharpness", 0d),
            Definition = Read("camera.adjustments.definition", 0d),
            NoiseReduction = Read("camera.adjustments.noiseReduction", 0d),
            Vignette = Read("camera.adjustments.vignette", 0d)
        };

        private CornerRadii? ReadCorners(string path, CornerRadii fallback)
        {
            var field = Read<JsonElement>(path, default);
            if (field.ValueKind is not JsonValueKind.Object)
            {
                Adjusted |= field.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);
                return null;
            }

            return new CornerRadii(
                Read($"{path}.topLeft", fallback.TopLeft),
                Read($"{path}.topRight", fallback.TopRight),
                Read($"{path}.bottomRight", fallback.BottomRight),
                Read($"{path}.bottomLeft", fallback.BottomLeft));
        }

        private ImmutableDictionary<string, PreviewResolution> ReadPreviewResolutions()
        {
            var entries = Read<JsonElement>("camera.previewResolutions", default);
            if (entries.ValueKind != JsonValueKind.Object)
            {
                Adjusted |= entries.ValueKind != JsonValueKind.Undefined;
                return ImmutableDictionary<string, PreviewResolution>.Empty;
            }

            var result = ImmutableDictionary.CreateBuilder<string, PreviewResolution>();
            foreach (var entry in entries.EnumerateObject())
            {
                try { result[entry.Name] = entry.Value.Deserialize<PreviewResolution>(JsonOptions); }
                catch (JsonException) { Adjusted = true; }
            }
            return result.ToImmutable();
        }
    }
}
