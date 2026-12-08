using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FloatFrameCam.App.Avatar;

internal sealed record AvatarFrame(BitmapSource Image, TimeSpan Duration);
internal sealed record AvatarMedia(IReadOnlyList<AvatarFrame> Frames);

internal static class AvatarDecoder
{
    private const int MaximumSide = 2560;
    private const int MaximumPixels = 32_000_000;
    private const int MaximumGifFrames = 1200;
    private const int GifDecodedByteBudget = 64 * 1024 * 1024;

    public static AvatarMedia Decode(byte[] bytes, CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            using var stream = new MemoryStream(bytes, writable: false);
            const BitmapCreateOptions options = BitmapCreateOptions.PreservePixelFormat;
            const BitmapCacheOption cache = BitmapCacheOption.None;
            if (bytes.AsSpan().StartsWith("GIF87a"u8) || bytes.AsSpan().StartsWith("GIF89a"u8))
                return DecodeGif(new GifBitmapDecoder(stream, options, cache), bytes, token);

            BitmapDecoder decoder = bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                ? new PngBitmapDecoder(stream, options, cache)
                : bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 })
                    ? new JpegBitmapDecoder(stream, options, cache)
                    : throw new InvalidDataException("Expected PNG, JPEG or GIF.");
            var frame = decoder.Frames[0];
            CheckSize(frame.PixelWidth, frame.PixelHeight);
            var scale = Math.Min(1, (double)MaximumSide / Math.Max(frame.PixelWidth, frame.PixelHeight));
            var bitmap = Premultiply(Scale(frame, scale));
            var stride = checked(bitmap.PixelWidth * 4);
            var pixels = new byte[stride * bitmap.PixelHeight];
            bitmap.CopyPixels(pixels, stride, 0);
            var transform = decoder is JpegBitmapDecoder ? Orientation(frame.Metadata as BitmapMetadata) : null;
            BitmapSource image = Snapshot(bitmap.PixelWidth, bitmap.PixelHeight, pixels, stride);
            if (transform is not null)
            {
                image = new TransformedBitmap(image, transform);
                image.Freeze();
            }
            return new AvatarMedia([new(image, TimeSpan.Zero)]);
        }
        catch (Exception error) when (error is FileFormatException or NotSupportedException or
            ArgumentException or InvalidOperationException or COMException or OverflowException)
        {
            throw new InvalidDataException("Unable to decode the avatar image.", error);
        }
    }

    private static AvatarMedia DecodeGif(GifBitmapDecoder decoder, byte[] bytes, CancellationToken token)
    {
        if (bytes.Length < 13 || decoder.Frames.Count is 0 or > MaximumGifFrames)
            throw new InvalidDataException("Invalid GIF or too many frames.");

        var width = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(6));
        var height = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(8));
        CheckSize(width, height);
        var scale = Math.Min(1, Math.Min((double)MaximumSide / Math.Max(width, height),
            Math.Sqrt((double)GifDecodedByteBudget / (width * height * 4d * decoder.Frames.Count))));
        var canvasWidth = Math.Max(1, (int)Math.Round(width * scale));
        var canvasHeight = Math.Max(1, (int)Math.Round(height * scale));
        var stride = canvasWidth * 4;
        var canvas = new byte[stride * canvasHeight];
        byte[]? saved = null;
        var background = GifBackground(decoder, bytes);
        Fill(canvas, stride, new Int32Rect(0, 0, canvasWidth, canvasHeight), background);
        var result = new List<AvatarFrame>(decoder.Frames.Count);

        foreach (var frame in decoder.Frames)
        {
            token.ThrowIfCancellationRequested();
            var metadata = frame.Metadata as BitmapMetadata;
            var originalLeft = Query<ushort>(metadata, "/imgdesc/Left");
            var originalTop = Query<ushort>(metadata, "/imgdesc/Top");
            CheckSize(frame.PixelWidth, frame.PixelHeight);
            if (originalLeft + frame.PixelWidth > width || originalTop + frame.PixelHeight > height)
                throw new InvalidDataException("GIF frame is outside its canvas.");

            var disposal = Query<byte>(metadata, "/grctlext/Disposal");
            if (disposal == 3)
            {
                saved ??= new byte[canvas.Length];
                canvas.CopyTo(saved, 0);
            }

            var bitmap = Premultiply(Scale(frame, scale));
            var left = Math.Min(canvasWidth - 1, (int)Math.Round(originalLeft * scale));
            var top = Math.Min(canvasHeight - 1, (int)Math.Round(originalTop * scale));
            var rectangle = new Int32Rect(left, top, Math.Min(bitmap.PixelWidth, canvasWidth - left),
                Math.Min(bitmap.PixelHeight, canvasHeight - top));
            Composite(bitmap, canvas, stride, rectangle);
            var centiseconds = Query<ushort>(metadata, "/grctlext/Delay");
            var duration = TimeSpan.FromMilliseconds(centiseconds == 0 ? 100 : Math.Max(20, centiseconds * 10));
            result.Add(new(Snapshot(canvasWidth, canvasHeight, canvas, stride), duration));

            if (disposal == 2)
                Fill(canvas, stride, rectangle, background);
            else if (disposal == 3)
                saved!.CopyTo(canvas, 0);
        }
        return new AvatarMedia(result);
    }

    private static Color GifBackground(GifBitmapDecoder decoder, byte[] bytes)
    {
        var index = bytes[11];
        var tableSize = 2 << (bytes[10] & 7);
        var offset = 13 + index * 3;
        var transparent = decoder.Frames.Any(frame => Query<bool>(frame.Metadata as BitmapMetadata,
            "/grctlext/TransparencyFlag"));
        return transparent || (bytes[10] & 0x80) == 0 || index >= tableSize || offset + 2 >= bytes.Length
            ? Colors.Transparent
            : Color.FromRgb(bytes[offset], bytes[offset + 1], bytes[offset + 2]);
    }

    private static void Composite(BitmapSource image, byte[] canvas, int stride, Int32Rect rectangle)
    {
        var sourceStride = rectangle.Width * 4;
        var source = new byte[sourceStride * rectangle.Height];
        image.CopyPixels(new Int32Rect(0, 0, rectangle.Width, rectangle.Height), source, sourceStride, 0);
        for (var row = 0; row < rectangle.Height; row++)
        {
            var targetStart = (rectangle.Y + row) * stride + rectangle.X * 4;
            for (var column = 0; column < sourceStride; column += 4)
            {
                var from = row * sourceStride + column;
                var to = targetStart + column;
                var remaining = 255 - source[from + 3];
                if (remaining == 255)
                    continue;

                for (var channel = 0; channel < 4; channel++)
                    canvas[to + channel] = (byte)(source[from + channel] + (canvas[to + channel] * remaining + 127) / 255);
            }
        }
    }

    private static void Fill(byte[] pixels, int stride, Int32Rect rectangle, Color color)
    {
        for (var y = rectangle.Y; y < rectangle.Y + rectangle.Height; y++)
        {
            var row = pixels.AsSpan(y * stride + rectangle.X * 4, rectangle.Width * 4);
            if (color.A == 0)
            {
                row.Clear();
                continue;
            }
            for (var x = 0; x < row.Length; x += 4)
            {
                row[x] = color.B;
                row[x + 1] = color.G;
                row[x + 2] = color.R;
                row[x + 3] = color.A;
            }
        }
    }

    private static BitmapSource Scale(BitmapSource image, double scale)
    {
        if (scale >= 1)
            return image;
        return new TransformedBitmap(image, new ScaleTransform(
            Math.Max(1, image.PixelWidth * scale) / image.PixelWidth,
            Math.Max(1, image.PixelHeight * scale) / image.PixelHeight));
    }

    private static BitmapSource Premultiply(BitmapSource image) => image.Format == PixelFormats.Pbgra32
        ? image : new FormatConvertedBitmap(image, PixelFormats.Pbgra32, null, 0);

    private static BitmapSource Snapshot(int width, int height, byte[] pixels, int stride)
    {
        var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        image.Freeze();
        return image;
    }

    private static Transform? Orientation(BitmapMetadata? metadata) =>
        Query<ushort>(metadata, "/app1/ifd/{ushort=274}") switch
        {
            2 => new ScaleTransform(-1, 1),
            3 => new RotateTransform(180),
            4 => new ScaleTransform(1, -1),
            5 => new MatrixTransform(0, 1, 1, 0, 0, 0),
            6 => new RotateTransform(90),
            7 => new MatrixTransform(0, -1, -1, 0, 0, 0),
            8 => new RotateTransform(270),
            _ => null
        };

    // WIC exposes GIF frame offsets, transparency, delay and disposal as native metadata.
    private static T Query<T>(BitmapMetadata? metadata, string key) where T : struct =>
        metadata?.GetQuery(key) is T value ? value : default;

    private static void CheckSize(int width, int height)
    {
        if (width <= 0 || height <= 0 || (long)width * height > MaximumPixels)
            throw new InvalidDataException("Invalid image dimensions.");
    }
}
