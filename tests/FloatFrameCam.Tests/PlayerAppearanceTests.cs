using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class PlayerAppearanceTests
{
    [Theory]
    [InlineData(CornerTarget.All, 24, 24, 24, 24)]
    [InlineData(CornerTarget.Left, 24, 2, 3, 24)]
    [InlineData(CornerTarget.Top, 24, 24, 3, 4)]
    [InlineData(CornerTarget.Right, 1, 24, 24, 4)]
    [InlineData(CornerTarget.Bottom, 1, 2, 24, 24)]
    [InlineData(CornerTarget.TopRight, 1, 24, 3, 4)]
    public void Set_WhenEditingCorners_ShouldLeaveOtherCornersUnchanged(CornerTarget target,
        double topLeft, double topRight, double bottomRight, double bottomLeft)
    {
        var original = new CornerRadii(1, 2, 3, 4);

        var result = original.Set(target, 24);

        Assert.Equal(new CornerRadii(topLeft, topRight, bottomRight, bottomLeft), result);
    }

    [Fact]
    public void Calculate_WhenSquareHasCustomCorners_ShouldClampOnlyTheRenderedRadii()
    {
        var requested = new CornerRadii(64, 18, 36, 0);
        var settings = new AppearanceSettings { Shape = CameraShape.Square, SquareCorners = requested, CornerRadius = 22 };

        var layout = ShapeLayout.Calculate(settings, new SizeD(80, 80));

        Assert.Equal(new CornerRadii(40, 18, 36, 0), layout.Corners);
        Assert.Equal(requested, settings.SquareCorners);
        Assert.Equal(CornerRadii.Uniform(22), (settings with { Shape = CameraShape.RoundedRectangle }).CornersForShape());
    }

    [Theory]
    [InlineData(480, 270, -40, 30, 17, 1)]
    [InlineData(240, 420, 55, -45, -45, 1)]
    [InlineData(640, 200, -55, -45, 45, 1)]
    [InlineData(320, 320, 0, 0, 0, 0)]
    public void Calculate_WhenPerspectiveChanges_ShouldFitProjectionWithinSurface(
        double width, double height, double yaw, double pitch, double roll, double strength)
    {
        var effect = new PerspectiveSettings(true, yaw, pitch, roll, strength);

        var projection = PerspectiveProjection.Calculate(new SizeD(width, height), effect);

        var focalLength = width / (2 * Math.Tan(projection.FieldOfView * PerspectiveProjection.DegreesToRadians / 2));
        foreach (var vertex in projection.Vertices)
        {
            var factor = focalLength / (projection.CameraDistance - vertex.Z);
            Assert.InRange(vertex.X * factor, -width / 2 - 0.001, width / 2 + 0.001);
            Assert.InRange(vertex.Y * factor, -height / 2 - 0.001, height / 2 + 0.001);
            Assert.True(projection.CameraDistance > vertex.Z);
        }
        if (yaw != 0)
            Assert.NotEqual(projection.Vertices[0].Z, projection.Vertices[1].Z);
    }

    [Fact]
    public async Task LoadAsync_WhenOnlyLegacyRadiusExists_ShouldPreserveRectangleAndKeepSquareSharp()
    {
        var folder = Directory.CreateTempSubdirectory("FloatFrameCam-legacy-corners-");
        try
        {
            var path = Path.Combine(folder.FullName, "settings.json");
            await File.WriteAllTextAsync(path, """{"appearance":{"shape":"roundedRectangle","cornerRadius":25}}""");

            var result = await new JsonSettingsStore(path).LoadAsync(CancellationToken.None);

            Assert.Equal(SettingsLoadStatus.Ready, result.Status);
            Assert.Equal(CornerRadii.Uniform(25), result.Settings.Appearance.CornersForShape());
            Assert.Equal(default, (result.Settings.Appearance with { Shape = CameraShape.Square }).CornersForShape());
        }
        finally { folder.Delete(true); }
    }

    [Theory]
    [InlineData("", SettingsLoadStatus.Ready, BorderPreset.Custom, true)]
    [InlineData("\"preset\":\"unknown\",", SettingsLoadStatus.Adjusted, BorderPreset.Custom, true)]
    [InlineData("\"preset\":\"ice\",", SettingsLoadStatus.Ready, BorderPreset.Ice, true)]
    [InlineData("\"preset\":\"copper\",\"animatePreset\":false,", SettingsLoadStatus.Ready, BorderPreset.Copper, false)]
    public async Task LoadAsync_ShouldReadBorderPresetAndAnimationWithLegacyDefaults(
        string fields, SettingsLoadStatus expectedStatus, BorderPreset expectedPreset, bool expectedAnimation)
    {
        var folder = Directory.CreateTempSubdirectory("FloatFrameCam-border-");
        try
        {
            var path = Path.Combine(folder.FullName, "settings.json");
            await File.WriteAllTextAsync(path, $$"""
                {
                  "appearance": { "border": {
                    {{fields}}
                    "enabled": true, "color": "#F87E30", "thickness": 6,
                    "neon": { "enabled": true, "opacity": 0.4, "blurRadius": 21 }
                  } }
                }
                """);

            var result = await new JsonSettingsStore(path).LoadAsync(CancellationToken.None);

            Assert.Equal(expectedStatus, result.Status);
            Assert.Equal(new BorderSettings
            {
                Enabled = true, Preset = expectedPreset, AnimatePreset = expectedAnimation,
                Color = "#F87E30", Thickness = 6,
                Neon = new NeonSettings(true, 0.4, 21)
            }, result.Settings.Appearance.Border);
        }
        finally { folder.Delete(true); }
    }

    [Theory]
    [InlineData(BorderPreset.Custom, true, 0)]
    [InlineData(BorderPreset.InstagramStories, false, 0)]
    [InlineData(BorderPreset.InstagramStories, true, 43)]
    [InlineData(BorderPreset.Aurora, true, 39)]
    [InlineData(BorderPreset.Sunset, true, 35)]
    [InlineData(BorderPreset.CloseFriends, true, 37)]
    [InlineData(BorderPreset.BrilliantWhite, true, 47)]
    [InlineData(BorderPreset.Cyberpunk, true, 51)]
    [InlineData(BorderPreset.Gold, true, 33)]
    [InlineData(BorderPreset.Ice, true, 41)]
    [InlineData(BorderPreset.Ruby, true, 39)]
    [InlineData(BorderPreset.Ocean, true, 43)]
    [InlineData(BorderPreset.Amethyst, true, 47)]
    [InlineData(BorderPreset.Flame, true, 45)]
    [InlineData(BorderPreset.Rainbow, true, 43)]
    [InlineData(BorderPreset.Copper, true, 35)]
    public void Calculate_WhenBorderStyleChanges_ShouldReserveSpaceForItsVisibleHalo(
        BorderPreset preset, bool enabled, double effectMargin)
    {
        var appearance = new AppearanceSettings
        {
            Shadow = new ShadowSettings(Enabled: false),
            Border = new BorderSettings { Preset = preset, Enabled = enabled }
        };

        var result = ShapeLayout.Calculate(appearance, new SizeD(1920, 1080));

        Assert.Equal(effectMargin, result.EffectMargin);
    }

    [Fact]
    public async Task SaveAsync_WhenSceneHasCustomCornersAnd3D_ShouldRestoreBoth()
    {
        var folder = Directory.CreateTempSubdirectory("FloatFrameCam-appearance-scenes-");
        try
        {
            var store = new JsonSettingsStore(Path.Combine(folder.FullName, "settings.json"));
            var appearance = new AppearanceSettings
            {
                Shape = CameraShape.Square,
                RectangleCorners = new CornerRadii(12, 14, 0, 18),
                SquareCorners = new CornerRadii(7, 0, 22, 40),
                Perspective = new PerspectiveSettings(true, -30, 11, 4, 0.65)
            };
            var settings = new AppSettings
            {
                Appearance = appearance,
                Scenes = [new PlayerScene(Guid.NewGuid(), "Aula").Snapshot(new AppSettings { Appearance = appearance }, null)]
            };

            await store.SaveAsync(settings, CancellationToken.None);
            var result = await store.LoadAsync(CancellationToken.None);

            Assert.Equal(SettingsLoadStatus.Ready, result.Status);
            Assert.Equal(appearance, result.Settings.Appearance);
            Assert.Equal(appearance, Assert.Single(result.Settings.Scenes).Apply(new AppSettings()).Appearance);
        }
        finally { folder.Delete(true); }
    }
}
