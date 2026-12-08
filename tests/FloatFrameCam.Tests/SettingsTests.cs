using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("FloatFrameCam.Tests-").FullName;
    private string PathToSettings => Path.Combine(_directory, "settings.json");

    [Fact]
    public void Validate_WhenValuesAreInvalid_ShouldClampOrRestoreDefaults()
    {
        var settings = new AppSettings
        {
            Appearance = new AppearanceSettings
            {
                Shape = (CameraShape)99, RectangleAspect = (RectangleAspect)99, Size = 900, CornerRadius = -1,
                CustomWidth = 900, CustomHeight = double.NaN,
                Shadow = new ShadowSettings(Color: "#FFx000", Opacity: double.NaN, BlurRadius: double.PositiveInfinity,
                    OffsetX: -100, OffsetY: double.NaN),
                Border = new BorderSettings
                {
                    Color = "#aa00ff", Thickness = 0, Neon = new NeonSettings(Opacity: 1.5, BlurRadius: -3)
                }
            },
            Camera = new CameraSettings(DeviceKey: " ", Zoom: -5, PanX: 99, PanY: double.NegativeInfinity),
            Window = new WindowSettings(Position: new WindowPosition("one", -1, 2))
        };

        var valid = SettingsValidator.Validate(settings);

        Assert.Equal(CameraShape.RoundedRectangle, valid.Appearance.Shape);
        Assert.Equal(RectangleAspect.Portrait4x5, valid.Appearance.RectangleAspect);
        Assert.Equal(640, valid.Appearance.Size);
        Assert.Equal(0, valid.Appearance.CornerRadius);
        Assert.Equal(640, valid.Appearance.CustomWidth);
        Assert.Equal(AppearanceSettings.DefaultCustomHeight, valid.Appearance.CustomHeight);
        Assert.Equal(new ShadowSettings(OffsetX: -64), valid.Appearance.Shadow);
        Assert.Equal("#AA00FF", valid.Appearance.Border.Color);
        Assert.Equal(1, valid.Appearance.Border.Thickness);
        Assert.Equal(new NeonSettings(Opacity: 1, BlurRadius: 0), valid.Appearance.Border.Neon);
        Assert.Equal(new CameraSettings(PanX: 1), valid.Camera);
        Assert.Equal(new WindowPosition("one", 0, 1), valid.Window.Position);
    }

    [Fact]
    public void ResetAppearance_WhenPaused_ShouldPreservePrivacyDeviceAndPosition()
    {
        var settings = new AppSettings
        {
            Appearance = new AppearanceSettings { Shape = CameraShape.Circle },
            Camera = new CameraSettings("device", false, 2, 1, -1),
            Window = new WindowSettings(false, new WindowPosition("monitor", 0.5, 0.7)),
            Privacy = new PrivacySettings(true)
        };

        var reset = settings.ResetAppearance();

        Assert.Equal(new CameraSettings("device"), reset.Camera);
        Assert.Equal(new AppearanceSettings(), reset.Appearance);
        Assert.Equal(settings.Privacy, reset.Privacy);
        Assert.Equal(new WindowSettings(true, settings.Window.Position), reset.Window);
    }

    [Fact]
    public async Task LoadAsync_WhenMissing_ShouldReturnDefaults()
    {
        var store = new JsonSettingsStore(PathToSettings);

        var result = await store.LoadAsync(TestContextToken);

        Assert.Equal(new SettingsLoadResult(new AppSettings()), result);
    }

    [Fact]
    public async Task SaveAsync_WhenReplacing_ShouldRoundTripAndRemoveTemporaryFiles()
    {
        var store = new JsonSettingsStore(PathToSettings);
        var settings = new AppSettings
        {
            Appearance = new AppearanceSettings
            {
                Shape = CameraShape.CustomRectangle, CustomWidth = 500, CustomHeight = 300,
                Shadow = new ShadowSettings(OffsetX: 36, OffsetY: -12)
            },
            Window = new WindowSettings(Position: new WindowPosition("monitor", 0.2, 0.8))
        };
        await store.SaveAsync(new AppSettings(), TestContextToken);

        await store.SaveAsync(settings, TestContextToken);
        var result = await store.LoadAsync(TestContextToken);
        var json = await File.ReadAllTextAsync(PathToSettings, TestContextToken);

        Assert.Equal(new SettingsLoadResult(settings), result);
        Assert.Contains("\"shape\": \"customRectangle\"", json);
        Assert.Equal([PathToSettings], Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task LoadAsync_WhenSomeFieldsAreInvalid_ShouldPreserveValidFields()
    {
        var store = new JsonSettingsStore(PathToSettings);
        await File.WriteAllTextAsync(PathToSettings,
            """{"appearance":{"shape":"square","size":"invalid","shadow":{"color":null}},"camera":{"zoom":2,"mirror":false}}""",
            TestContextToken);

        var result = await store.LoadAsync(TestContextToken);

        Assert.Equal(SettingsLoadStatus.Adjusted, result.Status);
        Assert.Equal(CameraShape.Square, result.Settings.Appearance.Shape);
        Assert.Equal(320, result.Settings.Appearance.Size);
        Assert.Equal(2, result.Settings.Camera.Zoom);
        Assert.False(result.Settings.Camera.Mirror);
    }

    [Fact]
    public async Task LoadAsync_WhenCameraAdjustmentsContainInvalidFields_ShouldPreserveValidAdjustments()
    {
        var store = new JsonSettingsStore(PathToSettings);
        await File.WriteAllTextAsync(PathToSettings,
            """{"camera":{"adjustments":{"exposure":160,"shadows":-150,"saturation":-25,"sharpness":-15,"noiseReduction":140,"tint":"unknown"}}}""",
            TestContextToken);

        var result = await store.LoadAsync(TestContextToken);

        Assert.Equal(SettingsLoadStatus.Adjusted, result.Status);
        Assert.Equal(new CameraAdjustments { Exposure = 100, Shadows = -100, Saturation = -25, NoiseReduction = 100 },
            result.Settings.Camera.Adjustments);
    }

    [Fact]
    public async Task LoadAsync_WhenCorrupt_ShouldPreserveBackupAndPause()
    {
        var store = new JsonSettingsStore(PathToSettings);
        await File.WriteAllTextAsync(PathToSettings, "{corrupt", TestContextToken);

        var result = await store.LoadAsync(TestContextToken);

        Assert.Equal(SettingsLoadStatus.Corrupt, result.Status);
        Assert.True(result.Settings.Privacy.ManuallyPaused);
        var backup = Assert.Single(Directory.GetFiles(_directory, "settings.corrupt-*.json"));
        Assert.Equal("{corrupt", await File.ReadAllTextAsync(backup, TestContextToken));
    }

    [Fact]
    public async Task LoadAsync_WhenSchemaIsFuture_ShouldPreserveFileAndPause()
    {
        const string json = """{"schemaVersion":2,"privacy":{"manuallyPaused":false}}""";
        var store = new JsonSettingsStore(PathToSettings);
        await File.WriteAllTextAsync(PathToSettings, json, TestContextToken);

        var result = await store.LoadAsync(TestContextToken);

        Assert.False(result.CanOverwrite);
        Assert.True(result.Settings.Privacy.ManuallyPaused);
        Assert.Equal(SettingsLoadStatus.FutureVersion, result.Status);
        Assert.Equal(json, await File.ReadAllTextAsync(PathToSettings, TestContextToken));
    }

    [Fact]
    public async Task SaveAsync_WhenDestinationIsADirectory_ShouldCleanTemporaryFiles()
    {
        Directory.CreateDirectory(PathToSettings);
        var store = new JsonSettingsStore(PathToSettings);

        var error = await Record.ExceptionAsync(() => store.SaveAsync(new AppSettings(), TestContextToken));

        Assert.True(error is IOException or UnauthorizedAccessException, error?.ToString());
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task SaveAsync_WhenCalledConcurrently_ShouldLeaveIntactJson()
    {
        var store = new JsonSettingsStore(PathToSettings);
        var a = new AppSettings { Camera = new CameraSettings("A") };
        var b = new AppSettings { Camera = new CameraSettings("B") };

        await Task.WhenAll(store.SaveAsync(a, TestContextToken), store.SaveAsync(b, TestContextToken));
        var result = await store.LoadAsync(TestContextToken);

        Assert.Equal(SettingsLoadStatus.Ready, result.Status);
        Assert.Contains(result.Settings, new[] { a, b });
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    private static CancellationToken TestContextToken => CancellationToken.None;
    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
