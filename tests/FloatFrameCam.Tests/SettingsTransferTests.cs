using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class SettingsTransferTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("FloatFrameCam.Transfer-");
    private string ExportPath => Path.Combine(_directory.FullName, "profile.json");

    [Theory]
    [InlineData(BorderPreset.InstagramStories, true)]
    [InlineData(BorderPreset.Cyberpunk, false)]
    [InlineData(BorderPreset.BrilliantWhite, true)]
    [InlineData(BorderPreset.Rainbow, false)]
    public async Task ReadImportAsync_ShouldRoundTripACompleteExport(BorderPreset borderPreset, bool animatePreset)
    {
        var appearance = new AppearanceSettings
        {
            Shape = CameraShape.CustomRectangle, Size = 440, CustomWidth = 410, CustomHeight = 260,
            RectangleAspect = RectangleAspect.Landscape16x10, CornerRadius = 25,
            RectangleCorners = new CornerRadii(12, 25, 7, 0),
            SquareCorners = new CornerRadii(5, 16, 3, 29),
            Shadow = new ShadowSettings(false, "#56CBAD", 0.45, 21, -18, 12),
            Border = new BorderSettings
            {
                Enabled = true, Preset = borderPreset, AnimatePreset = animatePreset,
                Color = "#A4582C", Thickness = 5,
                Neon = new NeonSettings(true, 0.6, 22)
            },
            Perspective = new PerspectiveSettings(true, 33, -15, 7, .7)
        };
        var lut = new ImportedLut(Guid.NewGuid(), "Estúdio", 2, new(0, 0.1f, 0), new(1, 0.9f, 1),
            Enumerable.Range(0, 24).Select(value => (byte)(value * 11)).ToArray());
        var camera = new CameraSettings("usb", Mirror: false, Zoom: 1.5, PanX: .3, PanY: -.4)
        {
            PreviewResolutions = ImmutableDictionary<string, PreviewResolution>.Empty
                .Add("usb", PreviewResolution.P720).Add("integrated", PreviewResolution.P480),
            Looks = new VideoLooks(ImportedLutId: lut.Id, LutIntensity: .62, Filter: FilterPreset.Noir, FilterIntensity: .47),
            Adjustments = new CameraAdjustments
            {
                Exposure = 30, Luminosity = -18, Highlights = -45, Shadows = 24, Contrast = 15, Brightness = 6,
                BlackPoint = -14, Saturation = 25, Vibrance = 41, Warmth = 13, Tint = -22,
                Sharpness = 21, Definition = 32, NoiseReduction = 49, Vignette = 27
            }
        };
        var firstAvatar = new AvatarImage(Guid.NewGuid(), "Retrato.png");
        var secondAvatar = new AvatarImage(Guid.NewGuid(), "Fundo.gif");
        var avatar = new AvatarSettings
        {
            Mode = AvatarMode.Collection, Timing = AvatarTiming.Random, FixedSeconds = 16,
            MinimumRandomSeconds = 7, MaximumRandomSeconds = 24,
            SelectedImageId = secondAvatar.Id, Images = [firstAvatar, secondAvatar]
        };
        var window = new WindowSettings(false, new WindowPosition("display", .51, .6), Fullscreen: true);
        var scene = new PlayerScene(Guid.NewGuid(), "Apresentação")
        {
            Appearance = appearance with { Shape = CameraShape.Circle, Size = 210 },
            Camera = camera with
            {
                DeviceKey = "integrated",
                Adjustments = new CameraAdjustments
                {
                    Exposure = -23, Luminosity = 21, Highlights = 19, Shadows = -11, Contrast = -34, Brightness = -12,
                    BlackPoint = 10, Saturation = -36, Vibrance = -7, Warmth = -22, Tint = 16,
                    Sharpness = 74, Definition = 18, NoiseReduction = 9, Vignette = 56
                }
            },
            Avatar = avatar with { Mode = AvatarMode.Photo, SelectedImageId = firstAvatar.Id },
            Window = window with { Fullscreen = false },
            Shortcut = new ShortcutChord("F8", ShortcutModifiers.None)
        };
        var exported = new AppSettings
        {
            Appearance = appearance, Camera = camera, Window = window, Avatar = avatar,
            Privacy = new PrivacySettings(true), Scenes = [scene], ImportedLuts = [lut],
            Shortcuts = new ShortcutSettings
            {
                Resize = ResizeShortcut.Alt,
                Bindings = ImmutableDictionary<PlayerAction, ShortcutChord?>.Empty
                    .Add(PlayerAction.OpenSettings, new ShortcutChord("F3", ShortcutModifiers.None))
                    .Add(PlayerAction.ToggleCamera, null)
                    .Add(PlayerAction.ToggleTopmost, new ShortcutChord("F5", ShortcutModifiers.Shift))
                    .Add(PlayerAction.HidePlayer, new ShortcutChord("F6", ShortcutModifiers.Ctrl))
                    .Add(PlayerAction.ToggleFullscreen, new ShortcutChord("F9", ShortcutModifiers.None))
            }
        };
        await new JsonSettingsStore(ExportPath).SaveAsync(exported, CancellationToken.None);

        var result = await JsonSettingsStore.ReadImportAsync(ExportPath, CancellationToken.None);
        var reexport = Path.Combine(_directory.FullName, "reexport.json");
        await new JsonSettingsStore(reexport).SaveAsync(result, CancellationToken.None);

        Assert.Equal(camera.Adjustments, result.Camera.Adjustments);
        var importedScene = Assert.Single(result.Scenes);
        Assert.Equal(scene.Camera.Adjustments, importedScene.Camera.Adjustments);
        Assert.Equal(lut.Data.ToArray(), Assert.Single(result.ImportedLuts).Data.ToArray());
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(await File.ReadAllTextAsync(ExportPath)),
            JsonNode.Parse(await File.ReadAllTextAsync(reexport))));
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("""{"schemaVersion":1,"unrelated":true}""")]
    [InlineData("""{"schemaVersion":1,"appearance":{"shape":"invalid"},"camera":{},"window":{}}""")]
    [InlineData("""{"schemaVersion":1,"appearance":{"size":0},"camera":{},"window":{}}""")]
    public async Task ReadImportAsync_WhenInvalid_ShouldRejectWithoutMovingOrChangingTheFile(string json)
    {
        await File.WriteAllTextAsync(ExportPath, json);

        await Assert.ThrowsAnyAsync<JsonException>(() => JsonSettingsStore.ReadImportAsync(ExportPath, CancellationToken.None));

        Assert.Equal(json, await File.ReadAllTextAsync(ExportPath));
        Assert.Equal([ExportPath], Directory.GetFiles(_directory.FullName));
    }

    [Fact]
    public async Task ReadImportAsync_WhenExportPredatesCameraSliders_ShouldKeepOtherValuesAndUseNeutralAdjustments()
    {
        const string legacy = """
            {
              "schemaVersion": 1,
              "appearance": { "shape": "circle" },
              "camera": { "mirror": false, "zoom": 2 },
              "window": { "alwaysOnTop": false },
              "scenes": [
                { "id": "88533fd2-f46e-4f95-a1a3-4f7b5814ff34", "name": "Aula", "camera": { "zoom": 1.5 } }
              ]
            }
            """;
        await File.WriteAllTextAsync(ExportPath, legacy);

        var result = await JsonSettingsStore.ReadImportAsync(ExportPath, CancellationToken.None);

        Assert.Equal(CameraShape.Circle, result.Appearance.Shape);
        Assert.False(result.Camera.Mirror);
        Assert.Equal(2, result.Camera.Zoom);
        Assert.False(result.Window.AlwaysOnTop);
        Assert.Equal(new CameraAdjustments(), result.Camera.Adjustments);
        var scene = Assert.Single(result.Scenes);
        Assert.Equal(1.5, scene.Camera.Zoom);
        Assert.Equal(new CameraAdjustments(), scene.Camera.Adjustments);
    }

    [Fact]
    public async Task ReadImportAsync_WhenSchemaIsFuture_ShouldRejectTheFile()
    {
        const string json = """{"schemaVersion":99,"appearance":{},"camera":{},"window":{}}""";
        await File.WriteAllTextAsync(ExportPath, json);

        await Assert.ThrowsAsync<NotSupportedException>(() => JsonSettingsStore.ReadImportAsync(ExportPath, CancellationToken.None));

        Assert.Equal(json, await File.ReadAllTextAsync(ExportPath));
    }

    [Fact]
    public void ForImport_WhenSourceIsMissing_ShouldKeepLocalCameraAndPauseAndTransferItsPreviewResolution()
    {
        var current = new AppSettings { Camera = new CameraSettings("local"), Privacy = new PrivacySettings(true) };
        var foreign = new CameraSettings("foreign", Mirror: false)
        {
            PreviewResolutions = ImmutableDictionary<string, PreviewResolution>.Empty.Add("foreign", PreviewResolution.P720),
            Adjustments = new CameraAdjustments { Exposure = 21, Sharpness = 40, Vignette = 12 }
        };
        var sceneCamera = foreign with { Adjustments = foreign.Adjustments with { Exposure = -30, Tint = 20 } };
        var localScene = new PlayerScene(Guid.NewGuid(), "Outra câmera") { Camera = new CameraSettings("other") };
        var imported = new AppSettings
        {
            Camera = foreign,
            Scenes = [new PlayerScene(Guid.NewGuid(), "Portátil") { Camera = sceneCamera }, localScene]
        };

        var result = SettingsTransfer.ForImport(imported, current, new HashSet<string> { "local", "other" }, "local");

        Assert.True(result.Privacy.ManuallyPaused);
        Assert.Equal("local", result.Camera.DeviceKey);
        Assert.False(result.Camera.Mirror);
        Assert.Equal(foreign.Adjustments, result.Camera.Adjustments);
        Assert.Equal(PreviewResolution.P720, result.Camera.PreviewResolutions["local"]);
        Assert.Equal("local", result.Scenes[0].Camera.DeviceKey);
        Assert.Equal(PreviewResolution.P720, result.Scenes[0].Camera.PreviewResolutions["local"]);
        Assert.Equal(sceneCamera.Adjustments, result.Scenes[0].Apply(result).Camera.Adjustments);
        Assert.Equal(localScene, result.Scenes[1]);
    }

    [Fact]
    public void ForImport_WhenAutomaticHasOneForeignResolution_ShouldUseItForTheLocalAutomaticDevice()
    {
        var imported = new AppSettings
        {
            Camera = new CameraSettings
            {
                PreviewResolutions = ImmutableDictionary<string, PreviewResolution>.Empty.Add("foreign", PreviewResolution.P480)
            }
        };

        var result = SettingsTransfer.ForImport(imported, new AppSettings(),
            new HashSet<string> { "local" }, "local");

        Assert.Null(result.Camera.DeviceKey);
        Assert.Equal(PreviewResolution.P480, result.Camera.PreviewResolutions["local"]);
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
