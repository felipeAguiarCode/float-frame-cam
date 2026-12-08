namespace FloatFrameCam.Core.Camera;

public enum LutPreset
{
    None, Cinema, Amber, Cool, Matte, Portrait, Film35, BleachBypass,
    Forest, Pastel, Midnight, Copper, CrossProcess
}

public enum FilterPreset
{
    None, Fisheye, GoldenHour, Noir, Vintage, Vivid, Soft, Sepia,
    BlueHour, SoftMono, Instant, Neon, Vignette, Negative, HighKey
}

public sealed record VideoLooks(LutPreset Lut = LutPreset.None, Guid? ImportedLutId = null,
    double LutIntensity = 1, FilterPreset Filter = FilterPreset.None, double FilterIntensity = 1);

public readonly record struct LutRgb(float R, float G, float B)
{
    internal bool HasRangeTo(LutRgb max) =>
        IsChannelRange(R, max.R) && IsChannelRange(G, max.G) && IsChannelRange(B, max.B);

    private static bool IsChannelRange(float min, float max) =>
        float.IsFinite(min) && float.IsFinite(max) && max - min >= 0.000001f && float.IsFinite(max - min);
}

// Samples are display RGB bytes, with red changing fastest and blue selecting the slice.
public sealed record ImportedLut(Guid Id, string Name, int Size, LutRgb DomainMin, LutRgb DomainMax,
    ReadOnlyMemory<byte> Data)
{
    public const int MaximumSize = 65;
    public const int MaximumLibrarySize = 12;
    public const int MaximumNameLength = 96;

    internal bool IsValid() => Id != Guid.Empty && !string.IsNullOrWhiteSpace(Name) &&
        Name.Length <= MaximumNameLength && Size is >= 2 and <= MaximumSize &&
        Data.Length == Size * Size * Size * 3 && DomainMin.HasRangeTo(DomainMax);
}
