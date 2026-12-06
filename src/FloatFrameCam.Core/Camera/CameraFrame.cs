using System.Buffers;

namespace FloatFrameCam.Core.Camera;

public sealed class CameraFrame : IDisposable
{
    private byte[]? _pixels;

    public CameraFrame(int width, int height)
    {
        Width = width;
        Height = height;
        Stride = checked(width * 4);
        Length = checked(Stride * height);
        _pixels = ArrayPool<byte>.Shared.Rent(Length);
    }

    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }
    public int Length { get; }
    public byte[] Pixels => _pixels ?? throw new ObjectDisposedException(nameof(CameraFrame));

    public void Dispose()
    {
        var pixels = Interlocked.Exchange(ref _pixels, null);
        if (pixels is not null)
            ArrayPool<byte>.Shared.Return(pixels);
    }
}

public sealed class LatestFrame : IDisposable
{
    private readonly object _gate = new();
    private CameraFrame? _frame;
    private bool _disposed;

    public void Offer(CameraFrame frame)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                frame.Dispose();
                return;
            }

            _frame?.Dispose();
            _frame = frame;
        }
    }

    public CameraFrame? Take()
    {
        lock (_gate)
        {
            var frame = _frame;
            _frame = null;
            return frame;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _frame?.Dispose();
            _frame = null;
        }
    }
}
