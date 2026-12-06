using System.Runtime.InteropServices;
using System.Text;

namespace FloatFrameCam.App.Windows;

internal static class SessionDesktop
{
    public static bool IsAvailable()
    {
        var desktop = OpenInputDesktop(0, false, 1);
        if (desktop == IntPtr.Zero)
            return false;
        try
        {
            var name = new StringBuilder(256);
            return GetUserObjectInformation(desktop, 2, name, name.Capacity * sizeof(char), out _) &&
                string.Equals(name.ToString(), "Default", StringComparison.OrdinalIgnoreCase);
        }
        finally { CloseDesktop(desktop); }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder output,
        int outputBytes, out int needed);

    [DllImport("user32.dll")]
    private static extern bool CloseDesktop(IntPtr desktop);
}
