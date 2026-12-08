namespace FloatFrameCam.Core.Camera;

public sealed record CameraAdjustments
{
    public const double SignedMinimum = -100;
    public const double Maximum = 100;

    public double Exposure { get; init; }
    public double Luminosity { get; init; }
    public double Highlights { get; init; }
    public double Shadows { get; init; }
    public double Contrast { get; init; }
    public double Brightness { get; init; }
    public double BlackPoint { get; init; }
    public double Saturation { get; init; }
    public double Vibrance { get; init; }
    public double Warmth { get; init; }
    public double Tint { get; init; }
    public double Sharpness { get; init; }
    public double Definition { get; init; }
    public double NoiseReduction { get; init; }
    public double Vignette { get; init; }

    public bool HasTone() => Exposure != 0 || Luminosity != 0 || Highlights != 0 || Shadows != 0 ||
        Contrast != 0 || Brightness != 0 || BlackPoint != 0 || Saturation != 0 || Vibrance != 0 ||
        Warmth != 0 || Tint != 0 || Vignette != 0;

    public bool HasDetail() => Sharpness != 0 || Definition != 0 || NoiseReduction != 0;
}
