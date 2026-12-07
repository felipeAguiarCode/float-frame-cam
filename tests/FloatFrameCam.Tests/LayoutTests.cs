using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class LayoutTests
{
    [Theory]
    [InlineData(RectangleAspect.Portrait4x5, 256, 320)]
    [InlineData(RectangleAspect.Portrait3x4, 240, 320)]
    [InlineData(RectangleAspect.Portrait9x16, 180, 320)]
    [InlineData(RectangleAspect.Landscape4x3, 320, 240)]
    [InlineData(RectangleAspect.Landscape16x10, 320, 200)]
    [InlineData(RectangleAspect.Landscape16x9, 320, 180)]
    public void Calculate_WhenRectangle_ShouldRetainAspect(RectangleAspect aspect, double width, double height)
    {
        var appearance = new AppearanceSettings { RectangleAspect = aspect };

        var layout = ShapeLayout.Calculate(appearance, new SizeD(640, 640));

        Assert.Equal(new SizeD(width, height), layout.Body);
        Assert.Equal(CornerRadii.Uniform(16), layout.Corners);
        Assert.Equal(52, layout.EffectMargin);
    }

    [Theory]
    [InlineData(CameraShape.Circle, 40)]
    [InlineData(CameraShape.Square, 0)]
    [InlineData(CameraShape.RoundedRectangle, 40)]
    public void Calculate_WhenAreaIsSmall_ShouldFitAndClampRadius(CameraShape shape, double radius)
    {
        var appearance = new AppearanceSettings
        {
            Shape = shape, CornerRadius = 64, Shadow = new ShadowSettings(Enabled: false)
        };

        var layout = ShapeLayout.Calculate(appearance, new SizeD(80, 120));

        Assert.Equal(80, layout.Body.Width, 8);
        Assert.Equal(CornerRadii.Uniform(radius), layout.Corners);
        Assert.Equal(0, layout.EffectMargin);
    }

    [Fact]
    public void Calculate_WhenBorderIsOff_ShouldIgnoreNeon()
    {
        var appearance = new AppearanceSettings
        {
            Shadow = new ShadowSettings(Enabled: false),
            Border = new BorderSettings { Neon = new NeonSettings(Enabled: true, BlurRadius: 48) }
        };

        var withoutBorder = ShapeLayout.Calculate(appearance, new SizeD(640, 640));
        var withBorder = ShapeLayout.Calculate(appearance with { Border = appearance.Border with { Enabled = true } },
            new SizeD(640, 640));

        Assert.Equal(0, withoutBorder.EffectMargin);
        Assert.Equal(103, withBorder.EffectMargin);
        Assert.Equal(withoutBorder.Body, withBorder.Body);
    }

    [Theory]
    [InlineData(700, 500, 480, 240)]
    [InlineData(360, 500, 360, 180)]
    public void Calculate_WhenUsingCustomRectangle_ShouldUseBothDimensionsAndFitProportionally(
        double availableWidth, double availableHeight, double bodyWidth, double bodyHeight)
    {
        var appearance = new AppearanceSettings
        {
            Shape = CameraShape.CustomRectangle, CustomWidth = 480, CustomHeight = 240,
            RectangleAspect = RectangleAspect.Portrait9x16, RectangleCorners = new CornerRadii(20, 0, 0, 0)
        };

        var layout = ShapeLayout.Calculate(appearance, new SizeD(availableWidth, availableHeight));

        Assert.Equal(new SizeD(bodyWidth, bodyHeight), layout.Body);
        Assert.Equal(appearance.RectangleCorners.GetValueOrDefault(), layout.Corners);
    }

    [Theory]
    [InlineData(360, 360, 180)]
    [InlineData(120, 120, 120)]
    public void ResizeTo_WhenUsingCustomRectangle_ShouldResizeBothSidesWithinTheirLimits(
        double size, double width, double height)
    {
        var appearance = new AppearanceSettings { Shape = CameraShape.CustomRectangle, CustomWidth = 480, CustomHeight = 240 };

        var resized = appearance.ResizeTo(size);

        Assert.Equal(width, resized.CustomWidth);
        Assert.Equal(height, resized.CustomHeight);
        Assert.Equal(appearance.Size, resized.Size);
    }

    [Theory]
    [InlineData(true, 24, 104)]
    [InlineData(true, 0, 56)]
    [InlineData(false, 24, 0)]
    public void Calculate_WhenShadowIsOffset_ShouldAllowRoomWithoutChangingBody(bool enabled, double blur, double margin)
    {
        var appearance = new AppearanceSettings
        {
            Shadow = new ShadowSettings(Enabled: enabled, BlurRadius: blur, OffsetX: -14, OffsetY: 52)
        };

        var layout = ShapeLayout.Calculate(appearance, new SizeD(640, 640));

        Assert.Equal(new SizeD(256, 320), layout.Body);
        Assert.Equal(margin, layout.EffectMargin);
    }

    [Theory]
    [InlineData(CameraShape.Oval, 256, 320, 0)]
    [InlineData(CameraShape.Capsule, 256, 320, 128)]
    [InlineData(CameraShape.Hexagon, 320, 320, 0)]
    [InlineData(CameraShape.Diamond, 320, 320, 0)]
    public void Calculate_WhenUsingAdditionalShape_ShouldKeepItsExpectedSilhouette(
        CameraShape shape, double width, double height, double radius)
    {
        var layout = ShapeLayout.Calculate(new AppearanceSettings { Shape = shape }, new SizeD(640, 640));

        Assert.Equal(new SizeD(width, height), layout.Body);
        Assert.Equal(CornerRadii.Uniform(radius), layout.Corners);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.35)]
    [InlineData(1)]
    public void Interpolate_WhenSwitchingDisplayModes_ShouldPreserveVideoAspect(double progress)
    {
        var source = new SizeD(1920, 1080);
        var floating = VideoCrop.Calculate(source, new SizeD(240, 320), new CameraSettings(Zoom: 1.8, PanX: .4));
        var fullscreen = VideoCrop.FitFrame(source, new SizeD(1920, 1200), mirror: true);

        var bounds = floating.Destination.Interpolate(fullscreen.Destination, progress);

        Assert.Equal(source.Width / source.Height, bounds.Width / bounds.Height, 10);
        Assert.Equal((1 - progress) * floating.Destination.X + progress * fullscreen.Destination.X, bounds.X, 10);
    }

    [Theory]
    [InlineData(-1, -1, 0, 0)]
    [InlineData(0, 0, -405.5555555556, -62.5)]
    [InlineData(5, 9, -811.1111111111, -125)]
    public void Calculate_WhenZooming_ShouldCoverAndClampPan(double x, double y, double left, double top)
    {
        var camera = new CameraSettings(Zoom: 1.25, PanX: x, PanY: y);

        var crop = VideoCrop.Calculate(new SizeD(1600, 900), new SizeD(300, 500), camera);

        Assert.Equal(left, crop.Destination.X, 7);
        Assert.Equal(top, crop.Destination.Y, 7);
        Assert.Equal(16d / 9, crop.Destination.Width / crop.Destination.Height, 8);
        Assert.True(crop.Mirror && crop.CanPanX && crop.CanPanY);
    }

    [Fact]
    public void Calculate_WhenAxesMatch_ShouldDisablePan()
    {
        var crop = VideoCrop.Calculate(new SizeD(1, 1), new SizeD(300, 300), new CameraSettings(Mirror: false));

        Assert.False(crop.CanPanX || crop.CanPanY || crop.Mirror);
        Assert.Equal(new RectD(0, 0, 300, 300), crop.Destination);
    }

    [Fact]
    public void Restore_WhenMonitorIsNegative_ShouldRoundTripNormalizedBody()
    {
        var monitor = new MonitorArea("left", new RectD(-1500, -400, 1400, 800),
            new RectD(-1500, -400, 1500, 900), 1.5, 1.5, false);
        var position = new WindowPosition("left", 0.25, 0.75);

        var body = PlacementMath.Restore(monitor, new SizeD(400, 400), position);

        Assert.Equal(new RectD(-1250, -100, 400, 400), body);
        Assert.Equal(position, PlacementMath.Normalize(monitor, body));
    }

    [Fact]
    public void Clamp_WhenNoTravel_ShouldUseWorkAreaOrigin()
    {
        var work = new RectD(-50, 7, 120, 80);
        var monitor = new MonitorArea("A", work, work, 1.2, 1.2, true);

        var positioned = PlacementMath.Clamp(work, new RectD(100, -100, 120, 80));
        var normalized = PlacementMath.Normalize(monitor, positioned);

        Assert.Equal(work, positioned);
        Assert.Equal(new WindowPosition("A", 0, 0), normalized);
    }

    [Fact]
    public void SelectMonitor_WhenCenterMisses_ShouldUseIntersectionThenPrimary()
    {
        var left = new MonitorArea("left", new RectD(-150, 0, 100, 100), new RectD(-150, 0, 100, 100), 1.25, 1.25, false);
        var primary = new MonitorArea("primary", new RectD(0, 0, 100, 100), new RectD(0, 0, 100, 100), 1, 1, true);
        MonitorArea[] screens = [left, primary];

        var matchingCenter = PlacementMath.SelectMonitor(screens, new RectD(-100, 1, 10, 10));
        var overlap = PlacementMath.SelectMonitor(screens, new RectD(-70, 1, 60, 10));
        var missing = PlacementMath.SelectMonitor(screens, new RectD(500, 500, 80, 80));
        var restored = PlacementMath.Restore(primary, new SizeD(30, 20), null);

        Assert.Equal(left, matchingCenter);
        Assert.Equal(left, overlap);
        Assert.Equal(primary, missing);
        Assert.Equal(new RectD(46, 56, 30, 20), restored);
        Assert.Equal(restored.Center, PlacementMath.Around(restored.Center, new SizeD(10, 10)).Center);
    }
}
