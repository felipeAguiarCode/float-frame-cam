using System.Runtime.InteropServices;
using FloatFrameCam.Core.Camera;
using Windows.Foundation;
using Windows.Graphics.Imaging;

namespace FloatFrameCam.App.Camera;

internal static class BitmapCopy
{
    private static readonly Guid ByteAccess = new("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D");

    public static unsafe CameraFrame Copy(SoftwareBitmap bitmap, PreviewResolution previewResolution, CameraFramePool pool)
    {
        using var locked = bitmap.LockBuffer(BitmapBufferAccessMode.Read);
        using var reference = locked.CreateReference();
        var plane = locked.GetPlaneDescription(0);
        var unknown = WinRT.MarshalInspectable<IMemoryBufferReference>.FromManaged(reference);
        try
        {
            var iid = ByteAccess;
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unknown, in iid, out var access));
            try
            {
                var getBuffer = (delegate* unmanaged[Stdcall]<IntPtr, byte**, uint*, int>)(*(IntPtr**)access)[3];
                byte* bytes;
                uint capacity;
                Marshal.ThrowExceptionForHR(getBuffer(access, &bytes, &capacity));
                var source = new FrameSize(bitmap.PixelWidth, bitmap.PixelHeight);
                return CopyRows(source, source.FitPreview(previewResolution), plane, bytes, capacity, pool);
            }
            finally { Marshal.Release(access); }
        }
        finally { Marshal.Release(unknown); }
    }

    private static unsafe CameraFrame CopyRows(FrameSize source, FrameSize output, BitmapPlaneDescription plane,
        byte* bytes, uint capacity, CameraFramePool pool)
    {
        var (width, height) = source;
        var stride = checked(width * 4);
        var lastRow = plane.StartIndex + (long)(height - 1) * plane.Stride;
        if (width <= 0 || height <= 0 || bytes == null || Math.Abs((long)plane.Stride) < stride ||
            Math.Min(plane.StartIndex, lastRow) < 0 || Math.Max(plane.StartIndex, lastRow) + stride > capacity)
            throw new InvalidDataException("Invalid BGRA frame dimensions or stride.");

        var frame = new CameraFrame(output.Width, output.Height, pool);
        try
        {
            if (source != output)
                ScaleRows(source, plane, bytes, frame);
            else
                CopyColorRows(plane, bytes, frame);
            return frame;
        }
        catch
        {
            frame.Dispose();
            throw;
        }
    }

    private static unsafe void CopyColorRows(BitmapPlaneDescription plane, byte* bytes, CameraFrame output)
    {
        var pixels = output.Pixels;
        for (var y = 0; y < output.Height; y++)
        {
            var source = bytes + plane.StartIndex + (long)y * plane.Stride;
            var row = pixels.AsSpan(y * output.Stride, output.Stride);
            for (var x = 0; x < row.Length; x += CameraFrame.BytesPerPixel, source += 4)
            {
                row[x] = source[0];
                row[x + 1] = source[1];
                row[x + 2] = source[2];
            }
        }
    }

    // Scale the preview without reconfiguring the native reader.
    private static unsafe void ScaleRows(FrameSize source, BitmapPlaneDescription plane, byte* bytes, CameraFrame output)
    {
        const int unit = 1 << 16;
        var xStep = (long)source.Width * unit / output.Width;
        var yStep = (long)source.Height * unit / output.Height;
        var xStart = (xStep - unit) / 2;
        var yPosition = (yStep - unit) / 2;
        var pixels = output.Pixels;

        for (var y = 0; y < output.Height; y++, yPosition += yStep)
        {
            var y0 = (int)(yPosition / unit);
            var y1 = Math.Min(y0 + 1, source.Height - 1);
            var yWeight = (int)(yPosition % unit);
            var top = bytes + plane.StartIndex + (long)y0 * plane.Stride;
            var bottom = bytes + plane.StartIndex + (long)y1 * plane.Stride;
            var row = pixels.AsSpan(y * output.Stride, output.Stride);
            var xPosition = xStart;

            for (var x = 0; x < row.Length; x += CameraFrame.BytesPerPixel, xPosition += xStep)
            {
                var x0 = (int)(xPosition / unit);
                var x1 = Math.Min(x0 + 1, source.Width - 1);
                var xWeight = (int)(xPosition % unit);
                for (var channel = 0; channel < 3; channel++)
                {
                    var left = x0 * 4 + channel;
                    var right = x1 * 4 + channel;
                    var above = Interpolate(top[left], top[right], xWeight);
                    var below = Interpolate(bottom[left], bottom[right], xWeight);
                    row[x + channel] = (byte)Interpolate(above, below, yWeight);
                }
            }
        }
    }

    private static int Interpolate(int first, int second, int weight) =>
        (first * (65536 - weight) + second * weight + 32768) >> 16;
}
