using System.Globalization;

namespace FloatFrameCam.App.Windows;

internal sealed class LocalLog(string folder)
{
    private static readonly string ProductVersion = typeof(LocalLog).Assembly.GetName().Version!.ToString(3);
    private readonly string _path = Path.Combine(folder, "app.log");
    private bool _available = true;

    public void Write(string level, string operation, int? code = null, string? metrics = null)
    {
        if (!_available)
            return;

        try
        {
            Directory.CreateDirectory(folder);
            if (File.Exists(_path) && new FileInfo(_path).Length >= 1_048_576)
            {
                if (File.Exists(_path + ".1"))
                    File.Move(_path + ".1", _path + ".2", overwrite: true);
                File.Move(_path, _path + ".1", overwrite: true);
            }
            var line = string.Create(CultureInfo.InvariantCulture,
                $"{DateTimeOffset.UtcNow:O} {level} v{ProductVersion} {operation} {code:X8} {metrics}");
            File.AppendAllText(_path, line + Environment.NewLine);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _available = false;
            System.Diagnostics.Trace.TraceWarning("Float Frame Cam: log unavailable ({0:X8})", ex.HResult);
        }
    }
}
