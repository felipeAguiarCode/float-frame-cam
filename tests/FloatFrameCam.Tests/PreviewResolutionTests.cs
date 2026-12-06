using System.Collections.Immutable;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class PreviewResolutionTests
{
    [Theory]
    [InlineData(1920, 1080, PreviewResolution.Automatic, 1920, 1080)]
    [InlineData(1920, 1080, PreviewResolution.P1080, 1920, 1080)]
    [InlineData(1920, 1080, PreviewResolution.P720, 1280, 720)]
    [InlineData(1920, 1080, PreviewResolution.P480, 854, 480)]
    [InlineData(1600, 1200, PreviewResolution.P480, 640, 480)]
    [InlineData(640, 480, PreviewResolution.P1080, 640, 480)]
    public void FitPreview_WhenRequested_ShouldPreserveAspectAndNeverEnlargeSource(
        int sourceWidth, int sourceHeight, PreviewResolution mode, int expectedWidth, int expectedHeight)
    {
        var source = new FrameSize(sourceWidth, sourceHeight);

        var output = source.FitPreview(mode);

        Assert.Equal(new FrameSize(expectedWidth, expectedHeight), output);
    }

    [Fact]
    public async Task SaveAsync_WhenCamerasUseDifferentModes_ShouldRestoreEachPreference()
    {
        var directory = Directory.CreateTempSubdirectory("FloatFrameCam.Tests-");
        try
        {
            var store = new JsonSettingsStore(Path.Combine(directory.FullName, "settings.json"));
            var modes = ImmutableDictionary<string, PreviewResolution>.Empty
                .Add("integrated", PreviewResolution.P720)
                .Add("usb.camera", PreviewResolution.P1080);
            var settings = new AppSettings { Camera = new CameraSettings("usb.camera") { PreviewResolutions = modes } };

            await store.SaveAsync(settings, CancellationToken.None);
            var restored = await store.LoadAsync(CancellationToken.None);

            Assert.Equal(SettingsLoadStatus.Ready, restored.Status);
            Assert.Equal("usb.camera", restored.Settings.Camera.DeviceKey);
            Assert.Equal(PreviewResolution.P720, restored.Settings.Camera.PreviewResolutions["integrated"]);
            Assert.Equal(PreviewResolution.P1080, restored.Settings.Camera.PreviewResolutions["usb.camera"]);
            Assert.Same(modes, settings.ResetAppearance().Camera.PreviewResolutions);
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task LoadAsync_WhenOnePreviewModeIsInvalid_ShouldKeepOtherModes()
    {
        var directory = Directory.CreateTempSubdirectory("FloatFrameCam.Tests-");
        try
        {
            var path = Path.Combine(directory.FullName, "settings.json");
            var store = new JsonSettingsStore(path);
            await File.WriteAllTextAsync(path,
                """{"camera":{"previewResolutions":{"usb":"p480","invalid":"p100"}}}""");

            var result = await store.LoadAsync(CancellationToken.None);

            Assert.Equal(SettingsLoadStatus.Adjusted, result.Status);
            Assert.Single(result.Settings.Camera.PreviewResolutions);
            Assert.Equal(PreviewResolution.P480, result.Settings.Camera.PreviewResolutions["usb"]);
        }
        finally { directory.Delete(true); }
    }
}
