namespace FloatFrameCam.Core.Camera;

public sealed class CameraFrame : IDisposable
{
    public const int BytesPerPixel = 3;
    private readonly CameraFramePool? _pool;
    private byte[]? _pixels;

    public CameraFrame(int width, int height, CameraFramePool? pool = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        Stride = checked(width * BytesPerPixel);
        Length = checked(Stride * height);
        _pool = pool;
        _pixels = pool?.Rent(Length) ?? GC.AllocateUninitializedArray<byte>(Length);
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
            _pool?.Return(pixels);
    }
}

// A reader keeps one reusable frame buffer at the current resolution.
public sealed class CameraFramePool : IDisposable
{
    private readonly object _gate = new();
    private byte[]? _available;
    private int _length;
    private bool _disposed;

    internal byte[] Rent(int length)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var buffer = _length == length ? _available : null;
            _available = null;
            _length = length;
            if (buffer is not null)
                return buffer;
        }
        return GC.AllocateUninitializedArray<byte>(length);
    }

    internal void Return(byte[] buffer)
    {
        lock (_gate)
        {
            if (!_disposed && buffer.Length == _length)
                _available ??= buffer;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _available = null;
        }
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
