using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using FloatFrameCam.Core.Geometry;

namespace FloatFrameCam.App.Windows;

internal static class MonitorService
{
    public static IReadOnlyList<MonitorArea> All()
    {
        var monitors = new List<MonitorArea>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (handle, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>(), Device = "" };
            if (!GetMonitorInfo(handle, ref info))
                return true;

            var device = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            var key = EnumDisplayDevices(info.Device, 0, ref device, 1) && !string.IsNullOrWhiteSpace(device.Id)
                ? device.Id : info.Device;
            var result = GetDpiForMonitor(handle, 0, out var x, out var y);
            monitors.Add(new MonitorArea(key, info.Work.ToRect(), info.Monitor.ToRect(),
                result == 0 ? x / 96d : 1, result == 0 ? y / 96d : 1, (info.Flags & 1) != 0));
            return true;
        }, IntPtr.Zero);

        if (monitors.Count == 0)
        {
            var area = SystemParameters.WorkArea;
            var bounds = new RectD(area.X, area.Y, area.Width, area.Height);
            monitors.Add(new MonitorArea("primary", bounds, bounds, 1, 1, true));
        }
        return monitors;
    }

    public static RectD WindowBounds(Window window)
    {
        GetWindowRect(new WindowInteropHelper(window).Handle, out var bounds);
        return bounds.ToRect();
    }

    public static PointD Cursor()
    {
        GetCursorPos(out var point);
        return new PointD(point.X, point.Y);
    }

    public static void Move(Window window, double x, double y)
    {
        const uint noSize = 0x0001;
        const uint noZOrder = 0x0004;
        const uint noActivate = 0x0010;
        SetWindowPos(new WindowInteropHelper(window).Handle, IntPtr.Zero,
            (int)Math.Round(x), (int)Math.Round(y), 0, 0, noSize | noZOrder | noActivate);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
        public readonly RectD ToRect() => new(Left, Top, Right - Left, Bottom - Top);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor, Work;
        public int Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Device;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
        public int Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Key;
    }

    private delegate bool MonitorCallback(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorCallback callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice info, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr handle, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr handle, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
