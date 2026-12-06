using System.Windows;

namespace FloatFrameCam.App.Settings;

public partial class SceneNameWindow : Window
{
    private readonly Func<string, bool> _nameAvailable;

    internal SceneNameWindow(Window owner, string title, string initialName, Func<string, bool> nameAvailable)
    {
        InitializeComponent();
        Owner = owner;
        Title = title;
        _nameAvailable = nameAvailable;
        SceneName.Text = initialName;
        Loaded += (_, _) => { SceneName.Focus(); SceneName.SelectAll(); };
    }

    internal string NameValue => SceneName.Text.Trim();

    private void Accept(object sender, RoutedEventArgs e)
    {
        if (NameValue.Length == 0 || !_nameAvailable(NameValue))
        {
            ErrorMessage.Text = NameValue.Length == 0 ? "Informe um nome para a cena." : "Já existe uma cena com esse nome.";
            SceneName.Focus();
            return;
        }
        DialogResult = true;
    }
}
