using System.Collections.Immutable;

namespace FloatFrameCam.Core.Settings;

public enum AvatarMode { Camera, Photo, Collection }
public enum AvatarTiming { Fixed, Random }

public sealed record AvatarImage(Guid Id, string Name);

public sealed record AvatarSettings
{
    public const int MaximumImages = 40;
    public const int MinimumSeconds = 1;
    public const int MaximumSeconds = 3600;

    public AvatarMode Mode { get; init; }
    public AvatarTiming Timing { get; init; }
    public int FixedSeconds { get; init; } = 10;
    public int MinimumRandomSeconds { get; init; } = 5;
    public int MaximumRandomSeconds { get; init; } = 20;
    public Guid? SelectedImageId { get; init; }
    public ImmutableArray<AvatarImage> Images { get; init; } = [];

    public TimeSpan NextInterval(Random random) => TimeSpan.FromSeconds(Timing == AvatarTiming.Random
        ? random.Next(MinimumRandomSeconds, MaximumRandomSeconds + 1)
        : FixedSeconds);

    public AvatarImage? NextImage(Guid? previous, IReadOnlySet<Guid> unavailable, Random random)
    {
        if (Mode == AvatarMode.Photo)
            return Images.FirstOrDefault(image => image.Id == SelectedImageId && !unavailable.Contains(image.Id));
        if (Mode != AvatarMode.Collection)
            return null;

        var candidates = Images.Where(image => !unavailable.Contains(image.Id)).ToArray();
        if (candidates.Length <= 1)
            return candidates.FirstOrDefault();

        var others = candidates.Where(image => image.Id != previous).ToArray();
        return others[random.Next(others.Length)];
    }
}
