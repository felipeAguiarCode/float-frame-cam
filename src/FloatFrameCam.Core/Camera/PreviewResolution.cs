namespace FloatFrameCam.Core.Camera;

public enum PreviewResolution
{
    Automatic = 0,
    P360 = 360,
    P480 = 480,
    P720 = 720,
    P1080 = 1080,
    P1440 = 1440,
    P2160 = 2160
}

public readonly record struct FrameSize(int Width, int Height)
{
    public FrameSize FitPreview(PreviewResolution resolution)
    {
        var height = (int)resolution;
        if (height <= 0 || height >= Height || Width <= 0)
            return this;

        // Prefer an even width for Media Foundation transforms, without enlarging the source.
        var width = (int)Math.Round((double)Width * height / Height / 2) * 2;
        return new FrameSize(Math.Clamp(width, Math.Min(2, Width), Width), height);
    }
}
