using System.Collections.Immutable;
using System.Text.Json;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class SettingsTransferTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("FloatFrameCam.Transfer-");
    private string ExportPath => Path.Combine(_directory.FullName, "profile.json");

    [Fact]
    public async Task ReadImportAsync_ShouldRoundTripACompleteExport()
    {
        var appearance = new AppearanceSettings
        {
            Shape = CameraShape.CustomRectangle, CustomWidth = 410, CustomHeight = 260,
            RectangleCorners = new CornerRadii(12, 25, 7, 0),
            Shadow = new ShadowSettings(Color: "#56CBAD", OffsetX: -18, OffsetY: 12),
            Border = new BorderSettings { Enabled = true, Thickness = 5, Neon = new NeonSettings(Enabled: true) },
            Perspective = new PerspectiveSettings(true, 33, -15, 7, .7)
        };
        var camera = new CameraSettings("usb", Mirror: false, Zoom: 1.5, PanX: .3)
        {
            PreviewResolutions = ImmutableDictionary<string, PreviewResolution>.Empty.Add("usb", PreviewResolution.P720)
        };
        var window = new WindowSettings(false, new WindowPosition("display", .51, .6), Fullscreen: true);
        var scene = new PlayerScene(Guid.NewGuid(), "Apresentação")
        {
            Appearance = appearance,
            Camera = camera,
            Window = window,
            Shortcut = new ShortcutChord("F8", ShortcutModifiers.None)
        };
        var exported = new AppSettings
        {
            Appearance = appearance, Camera = camera, Window = window,
            Privacy = new PrivacySettings(true), Scenes = [scene],
            Shortcuts = new ShortcutSettings
            {
                Resize = ResizeShortcut.Alt,
                Bindings = ImmutableDictionary<PlayerAction, ShortcutChord?>.Empty
                    .Add(PlayerAction.ToggleFullscreen, new ShortcutChord("F9", ShortcutModifiers.None))
            }
        };
        await new JsonSettingsStore(ExportPath).SaveAsync(exported, CancellationToken.None);

        var result = await JsonSettingsStore.ReadImportAsync(ExportPath, CancellationToken.None);

        Assert.Equal(exported.SchemaVersion, result.SchemaVersion);
        Assert.Equal(appearance, result.Appearance);
        Assert.Equal(camera with { PreviewResolutions = result.Camera.PreviewResolutions }, result.Camera);
        Assert.Equal(PreviewResolution.P720, result.Camera.PreviewResolutions["usb"]);
        Assert.Equal(window, result.Window);
        Assert.Equal(exported.Privacy, result.Privacy);
        Assert.Equal(ResizeShortcut.Alt, result.Shortcuts.Resize);
        Assert.Equal(exported.Shortcuts.For(PlayerAction.ToggleFullscreen), result.Shortcuts.For(PlayerAction.ToggleFullscreen));
        var importedScene = Assert.Single(result.Scenes);
        Assert.Equal(scene with { Camera = camera with { PreviewResolutions = importedScene.Camera.PreviewResolutions } }, importedScene);
        Assert.Equal(PreviewResolution.P720, importedScene.Camera.PreviewResolutions["usb"]);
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
            PreviewResolutions = ImmutableDictionary<string, PreviewResolution>.Empty.Add("foreign", PreviewResolution.P720)
        };
        var localScene = new PlayerScene(Guid.NewGuid(), "Outra câmera") { Camera = new CameraSettings("other") };
        var imported = new AppSettings
        {
            Camera = foreign,
            Scenes = [new PlayerScene(Guid.NewGuid(), "Portátil") { Camera = foreign }, localScene]
        };

        var result = SettingsTransfer.ForImport(imported, current, new HashSet<string> { "local", "other" }, "local");

        Assert.True(result.Privacy.ManuallyPaused);
        Assert.Equal("local", result.Camera.DeviceKey);
        Assert.False(result.Camera.Mirror);
        Assert.Equal(PreviewResolution.P720, result.Camera.PreviewResolutions["local"]);
        Assert.Equal("local", result.Scenes[0].Camera.DeviceKey);
        Assert.Equal(PreviewResolution.P720, result.Scenes[0].Camera.PreviewResolutions["local"]);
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
