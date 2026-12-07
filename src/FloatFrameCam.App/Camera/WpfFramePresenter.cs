using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.App.Camera;

internal sealed class WpfFramePresenter
{
    public WriteableBitmap? Bitmap { get; private set; }

    public WriteableBitmap Present(CameraFrame frame)
    {
        if (Bitmap is null || Bitmap.PixelWidth != frame.Width || Bitmap.PixelHeight != frame.Height)
            Bitmap = new WriteableBitmap(frame.Width, frame.Height, 96, 96, PixelFormats.Bgr24, null);

        Bitmap.WritePixels(new Int32Rect(0, 0, frame.Width, frame.Height), frame.Pixels, frame.Stride, 0);
        return Bitmap;
    }

    public void Clear() => Bitmap = null;
}
