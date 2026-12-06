using System.Collections.Immutable;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class SceneShortcutTests
{
    [Fact]
    public void Apply_WhenSceneUsesAnotherCamera_ShouldRestoreSnapshotAndKeepPause()
    {
        var oldModes = ImmutableDictionary<string, PreviewResolution>.Empty.Add("USB", PreviewResolution.P480)
            .Add("integrated", PreviewResolution.P720);
        var current = new AppSettings
        {
            Camera = new CameraSettings("integrated") { PreviewResolutions = oldModes },
            Privacy = new PrivacySettings(true)
        };
        var scene = new PlayerScene(Guid.NewGuid(), "Aula").Snapshot(current with
        {
            Camera = new CameraSettings("USB", false, 1.6) { PreviewResolutions = oldModes.SetItem("USB", PreviewResolution.P1080) },
            Appearance = new AppearanceSettings
            {
                Shape = CameraShape.Square, Border = new BorderSettings { Enabled = true },
                Shadow = new ShadowSettings(false), RectangleAspect = RectangleAspect.Landscape16x9
            },
            Window = new WindowSettings(false, new WindowPosition("display", 0.2, 0.7), true)
        }, resolvedDeviceKey: null);

        var applied = scene.Apply(current);

        Assert.Equal(scene.Appearance, applied.Appearance);
        Assert.Equal(scene.Window, applied.Window);
        Assert.Equal("USB", applied.Camera.DeviceKey);
        Assert.False(applied.Camera.Mirror);
        Assert.Equal(1.6, applied.Camera.Zoom);
        Assert.Equal(PreviewResolution.P1080, applied.Camera.PreviewResolutions["USB"]);
        Assert.Equal(PreviewResolution.P720, applied.Camera.PreviewResolutions["integrated"]);
        Assert.True(applied.Privacy.ManuallyPaused);
    }

    [Fact]
    public void Snapshot_WhenAutomaticCameraIsActive_ShouldSaveThatDeviceAndAutomaticPreview()
    {
        var current = new AppSettings
        {
            Camera = new CameraSettings("USB")
            {
                PreviewResolutions = ImmutableDictionary<string, PreviewResolution>.Empty.Add("integrated", PreviewResolution.P480)
            }
        };

        var scene = new PlayerScene(Guid.NewGuid(), "Mesa").Snapshot(new AppSettings(), "integrated");
        var applied = scene.Apply(current);

        Assert.Equal("integrated", applied.Camera.DeviceKey);
        Assert.Empty(applied.Camera.PreviewResolutions);
    }

    [Fact]
    public void Validate_WhenShortcutsConflict_ShouldRetainOneAndProtectFixedKeys()
    {
        var conflict = new ShortcutChord("F8", ShortcutModifiers.None);
        var fixedMenu = new ShortcutChord("F10", ShortcutModifiers.Shift);
        var settings = new AppSettings
        {
            Shortcuts = new ShortcutSettings
            {
                Bindings = ImmutableDictionary<PlayerAction, ShortcutChord?>.Empty
                    .Add(PlayerAction.ToggleCamera, conflict).Add(PlayerAction.HidePlayer, fixedMenu)
            },
            Scenes = [new PlayerScene(Guid.NewGuid(), " Sala ") { Shortcut = conflict }]
        };

        var result = SettingsValidator.Validate(settings);

        Assert.Equal(conflict, result.Shortcuts.For(PlayerAction.ToggleCamera));
        Assert.Null(result.Shortcuts.For(PlayerAction.HidePlayer));
        Assert.Equal("Sala", result.Scenes[0].Name);
        Assert.Null(result.Scenes[0].Shortcut);
    }

    [Theory]
    [InlineData("F11", ShortcutModifiers.None, true)]
    [InlineData("F10", ShortcutModifiers.Shift, false)]
    [InlineData("F4", ShortcutModifiers.Alt, false)]
    [InlineData("Escape", ShortcutModifiers.None, false)]
    [InlineData("A", ShortcutModifiers.None, false)]
    [InlineData("D3", ShortcutModifiers.Ctrl | ShortcutModifiers.Shift, true)]
    public void IsValid_ShouldAcceptOnlyLocalConfigurableBindings(string key, ShortcutModifiers modifiers, bool valid)
    {
        var chord = new ShortcutChord(key, modifiers);

        Assert.Equal(valid, chord.IsValid());
    }

    [Fact]
    public async Task SaveAsync_WhenSceneAndShortcutsAreCustomized_ShouldRestoreThem()
    {
        var directory = Directory.CreateTempSubdirectory("FloatFrameCam-scenes-");
        try
        {
            var store = new JsonSettingsStore(Path.Combine(directory.FullName, "settings.json"));
            var chord = new ShortcutChord("D3", ShortcutModifiers.Ctrl | ShortcutModifiers.Shift);
            var scene = new PlayerScene(Guid.NewGuid(), "Jogo")
            {
                Shortcut = chord,
                Window = new WindowSettings(Fullscreen: true)
            };
            var settings = new AppSettings
            {
                Scenes = [scene],
                Shortcuts = new ShortcutSettings
                {
                    Bindings = ImmutableDictionary<PlayerAction, ShortcutChord?>.Empty.Add(PlayerAction.ToggleCamera, null),
                    Resize = ResizeShortcut.Alt
                }
            };

            await store.SaveAsync(settings, CancellationToken.None);
            var result = await store.LoadAsync(CancellationToken.None);

            Assert.Equal(SettingsLoadStatus.Ready, result.Status);
            Assert.Equal(scene, Assert.Single(result.Settings.Scenes));
            Assert.Equal("Ctrl + Shift + 3", result.Settings.Scenes[0].Shortcut!.Display());
            Assert.Null(result.Settings.Shortcuts.For(PlayerAction.ToggleCamera));
            Assert.Equal(ResizeShortcut.Alt, result.Settings.Shortcuts.Resize);
            Assert.Single(result.Settings.ResetAppearance().Scenes);
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData(1920, 1200, 0, 60, 1920, 1080, false)]
    [InlineData(1920, 1200, 0, 60, 1920, 1080, true)]
    [InlineData(1080, 1920, 0, 656.25, 1080, 607.5, false)]
    [InlineData(1080, 1920, 0, 656.25, 1080, 607.5, true)]
    public void FitFrame_ShouldCenterTheEntireCameraFrameAndRespectMirror(double width, double height, double x, double y,
        double frameWidth, double frameHeight, bool mirror)
    {
        var crop = VideoCrop.FitFrame(new SizeD(1920, 1080), new SizeD(width, height), mirror);

        Assert.Equal(new RectD(x, y, frameWidth, frameHeight), crop.Destination);
        Assert.Equal(mirror, crop.Mirror);
        Assert.False(crop.CanPanX);
        Assert.False(crop.CanPanY);
    }
}
