using System.Security.Principal;
using System.Windows.Threading;

namespace FloatFrameCam.App.Windows;

internal sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _show;
    private RegisteredWaitHandle? _watch;

    public SingleInstance()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var name = $@"Local\FloatFrameCam.{identity.User?.Value}";
        // Create the event before competing for ownership, so an early second launch can signal it.
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".Show");
        try { _mutex = new Mutex(false, name + ".Instance"); }
        catch { _show.Dispose(); throw; }

        try { IsPrimary = _mutex.WaitOne(0); }
        catch (AbandonedMutexException) { IsPrimary = true; }

        if (!IsPrimary)
            _show.Set();
    }

    public bool IsPrimary { get; }

    public void Watch(Dispatcher dispatcher, Action show)
    {
        _watch = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) =>
        {
            if (!dispatcher.HasShutdownStarted)
                dispatcher.InvokeAsync(show);
        }, null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public void Dispose()
    {
        _watch?.Unregister(null);
        if (IsPrimary)
            _mutex.ReleaseMutex();
        _mutex.Dispose();
        _show.Dispose();
    }
}
