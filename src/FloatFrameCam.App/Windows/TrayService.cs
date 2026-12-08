using System.Drawing;
using Forms = System.Windows.Forms;

namespace FloatFrameCam.App.Windows;

internal sealed class TrayService : IDisposable
{
    private readonly Icon _icon;
    private readonly Forms.NotifyIcon _notify;
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly Forms.ToolStripMenuItem _visibility = new();
    private readonly Forms.ToolStripMenuItem _pause = new();

    public TrayService(Stream icon, Action show, Action toggleVisibility, Action togglePause,
        Action settings, Action exit)
    {
        _icon = new Icon(icon);
        _notify = new Forms.NotifyIcon();
        try
        {
            _visibility.Click += (_, _) => toggleVisibility();
            _pause.Click += (_, _) => togglePause();
            _menu.Items.Add(_visibility);
            _menu.Items.Add(_pause);
            _menu.Items.Add("Configurações", null, (_, _) => settings());
            _menu.Items.Add(new Forms.ToolStripSeparator());
            _menu.Items.Add("Sair", null, (_, _) => exit());
            _notify.Text = "Float Frame Cam";
            _notify.Icon = _icon;
            _notify.ContextMenuStrip = _menu;
            _notify.DoubleClick += (_, _) => show();
            _notify.Visible = true;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Update(bool visible, bool paused, bool avatar)
    {
        _visibility.Text = visible ? "Ocultar player" : "Mostrar player";
        var verb = paused ? "Retomar" : "Pausar";
        _pause.Text = avatar ? $"{verb} avatar" : $"{verb} câmera";
    }

    public void Dispose()
    {
        _notify.Visible = false;
        _notify.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }

    public void ShowSaveFailure() => _notify.ShowBalloonTip(6000, "Float Frame Cam",
        "A pausa pode não sobreviver ao reinício. Não foi possível salvar as configurações.",
        Forms.ToolTipIcon.Warning);
}
