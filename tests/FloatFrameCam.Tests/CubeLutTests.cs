using System.Collections.Immutable;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class CubeLutTests
{
    private const string Identity = """
        # Standard .cube order: red changes fastest.
        TITLE "Identity"
        LUT_3D_SIZE 2
        DOMAIN_MIN 0.1 0.2 0.3
        DOMAIN_MAX 0.9 0.8 0.7
        0 0 0
        1 0 0
        0 1 0
        1 1 0
        0 0 1
        1 0 1
        0 1 1
        1 1 1 # white
        """;

    [Fact]
    public void ReadParsesRgbDataAndPerChannelInputDomain()
    {
        using var reader = new StringReader(Identity);

        var lut = CubeLut.Read(reader, "Identity");

        Assert.Equal(2, lut.Size);
        Assert.Equal(new LutRgb(0.1f, 0.2f, 0.3f), lut.DomainMin);
        Assert.Equal(new LutRgb(0.9f, 0.8f, 0.7f), lut.DomainMax);
        Assert.Equal(new byte[] { 255, 0, 0, 0, 255, 0 }, lut.Data.Slice(3, 6).ToArray());
        Assert.Equal(new byte[] { 0, 0, 255 }, lut.Data.Slice(12, 3).ToArray());
    }

    [Fact]
    public void ReadSupportsResolveInputRangeAndClampsDisplaySamples()
    {
        using var reader = new StringReader(Identity.Replace("DOMAIN_MIN 0.1 0.2 0.3", "LUT_3D_INPUT_RANGE -0.5 1.5")
            .Replace("DOMAIN_MAX 0.9 0.8 0.7", "").Replace("0 0 0", "-0.1 0.5 1.2"));

        var lut = CubeLut.Read(reader, "Resolve");

        Assert.Equal(new LutRgb(-0.5f, -0.5f, -0.5f), lut.DomainMin);
        Assert.Equal(new LutRgb(1.5f, 1.5f, 1.5f), lut.DomainMax);
        Assert.Equal(new byte[] { 0, 128, 255 }, lut.Data[..3].ToArray());
    }

    [Theory]
    [InlineData("LUT_3D_SIZE 2", "LUT_3D_SIZE 66")]
    [InlineData("1 1 1 # white", "")]
    [InlineData("1 1 1 # white", "1 1 1\n1 1 1")]
    [InlineData("1 1 1 # white", "NaN 1 1")]
    [InlineData("DOMAIN_MAX 0.9 0.8 0.7", "DOMAIN_MAX 0.1 0.8 0.7")]
    public void ReadRejectsMalformedLuts(string original, string replacement)
    {
        using var reader = new StringReader(Identity.Replace(original, replacement));

        Assert.Throws<FormatException>(() => CubeLut.Read(reader, "Invalid"));
    }

    [Fact]
    public void ReadRejectsOneDimensionalLuts()
    {
        using var reader = new StringReader("LUT_1D_SIZE 2\n0 0 0\n1 1 1");

        Assert.Throws<NotSupportedException>(() => CubeLut.Read(reader, "1D"));
    }

    [Fact]
    public async Task SettingsExportCarriesLutDataForTheActiveCameraAndScenes()
    {
        using var reader = new StringReader(Identity);
        var lut = CubeLut.Read(reader, "Reusable");
        var looks = new VideoLooks(ImportedLutId: lut.Id, LutIntensity: 0.5, Filter: FilterPreset.Noir, FilterIntensity: 0.3);
        var settings = new AppSettings { Camera = new() { Looks = looks }, ImportedLuts = [lut] };
        settings = settings with { Scenes = [new PlayerScene(Guid.NewGuid(), "Noir").Snapshot(settings, null)] };
        var path = Path.Combine(Path.GetTempPath(), $"FloatFrameCam-lut-test-{Guid.NewGuid():N}.json");
        try
        {
            await new JsonSettingsStore(path).SaveAsync(settings, CancellationToken.None);
            var imported = await JsonSettingsStore.ReadImportAsync(path, CancellationToken.None);

            Assert.Equal(looks, imported.Camera.Looks);
            Assert.Equal(looks, Assert.Single(imported.Scenes).Camera.Looks);
            Assert.Equal(lut.Data.ToArray(), Assert.Single(imported.ImportedLuts).Data.ToArray());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SettingsRoundTripPreservesEveryBuiltInLookInScenes()
    {
        var presets = Enum.GetValues<LutPreset>().Select(preset => new VideoLooks(Lut: preset, LutIntensity: 0.67))
            .Concat(Enum.GetValues<FilterPreset>().Select(preset => new VideoLooks(Filter: preset, FilterIntensity: 0.42)));
        var scenes = presets.Select((look, index) => new PlayerScene(Guid.NewGuid(), $"Look {index}")
        {
            Camera = new CameraSettings { Looks = look }
        }).ToImmutableArray();
        var settings = new AppSettings { Scenes = scenes };
        var path = Path.Combine(Path.GetTempPath(), $"FloatFrameCam-looks-test-{Guid.NewGuid():N}.json");
        try
        {
            await new JsonSettingsStore(path).SaveAsync(settings, CancellationToken.None);
            var imported = await JsonSettingsStore.ReadImportAsync(path, CancellationToken.None);

            Assert.Equal(scenes, imported.Scenes.AsEnumerable());
            Assert.Empty(imported.ImportedLuts);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void RemovingALutClearsItsReferencesAndPreservesTheFilter()
    {
        var looks = new VideoLooks(ImportedLutId: Guid.NewGuid(), LutIntensity: 2,
            Filter: FilterPreset.GoldenHour, FilterIntensity: -1);
        var settings = new AppSettings { Camera = new() { Looks = looks }, ImportedLuts = ImmutableArray<ImportedLut>.Empty };
        settings = settings with { Scenes = [new PlayerScene(Guid.NewGuid(), "Look").Snapshot(settings, null)] };

        var validated = SettingsValidator.Validate(settings);

        var expected = new VideoLooks(Filter: FilterPreset.GoldenHour, FilterIntensity: 0);
        Assert.Equal(expected, validated.Camera.Looks);
        Assert.Equal(expected, Assert.Single(validated.Scenes).Camera.Looks);
    }
}
