namespace FloatFrameCam.Core.Geometry;

[Flags]
public enum CornerTarget
{
    TopLeft = 1,
    TopRight = 2,
    BottomRight = 4,
    BottomLeft = 8,
    Top = TopLeft | TopRight,
    Right = TopRight | BottomRight,
    Bottom = BottomRight | BottomLeft,
    Left = BottomLeft | TopLeft,
    All = Top | Bottom
}

public readonly record struct CornerRadii(double TopLeft, double TopRight, double BottomRight, double BottomLeft)
{
    public static CornerRadii Uniform(double radius) => new(radius, radius, radius, radius);

    public CornerRadii Set(CornerTarget target, double radius) => new(
        target.HasFlag(CornerTarget.TopLeft) ? radius : TopLeft,
        target.HasFlag(CornerTarget.TopRight) ? radius : TopRight,
        target.HasFlag(CornerTarget.BottomRight) ? radius : BottomRight,
        target.HasFlag(CornerTarget.BottomLeft) ? radius : BottomLeft);

    public IEnumerable<double> Values(CornerTarget target)
    {
        if (target.HasFlag(CornerTarget.TopLeft)) yield return TopLeft;
        if (target.HasFlag(CornerTarget.TopRight)) yield return TopRight;
        if (target.HasFlag(CornerTarget.BottomRight)) yield return BottomRight;
        if (target.HasFlag(CornerTarget.BottomLeft)) yield return BottomLeft;
    }

    public CornerRadii Clamp(double maximum, double fallback = 0) => new(
        ClampRadius(TopLeft, maximum, fallback), ClampRadius(TopRight, maximum, fallback),
        ClampRadius(BottomRight, maximum, fallback), ClampRadius(BottomLeft, maximum, fallback));

    private static double ClampRadius(double radius, double maximum, double fallback) =>
        Math.Clamp(double.IsFinite(radius) ? radius : fallback, 0, maximum);
}
