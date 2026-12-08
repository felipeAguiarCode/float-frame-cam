using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Settings;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _model;
    private Button? _recordingButton;
    private Button? _navigationButton;

    internal event Action? RefreshRequested, RetryRequested, PrivacyRequested, ResetRequested;
    internal event Action<PlayerScene>? SceneSaveRequested, SceneApplyRequested;

    internal SettingsWindow(SettingsViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        SettingsTabs.SelectedItem = HomePage;
        StateChanged += (_, _) => UpdateChromeMargin();
        SizeChanged += (_, _) => UpdateChromeMargin();
        LocationChanged += (_, _) => UpdateChromeMargin();
        DpiChanged += (_, _) => UpdateChromeMargin();
        Closed += (_, _) => _avatarImport?.Cancel();
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
    private void MinimizeWindow(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void ToggleWindowMaximized(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(this);
        else
            SystemCommands.MaximizeWindow(this);
    }

    private void UpdateChromeMargin()
    {
        if (WindowState != WindowState.Maximized)
        {
            SettingsLayout.Margin = default;
            return;
        }

        // The native maximized frame extends past the monitor's usable area.
        var bounds = MonitorService.WindowBounds(this);
        var workArea = PlacementMath.SelectMonitor(MonitorService.All(), bounds).WorkArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        SettingsLayout.Margin = new Thickness(
            Math.Max(0, workArea.X - bounds.X) / dpi.DpiScaleX,
            Math.Max(0, workArea.Y - bounds.Y) / dpi.DpiScaleY,
            Math.Max(0, bounds.Right - workArea.Right) / dpi.DpiScaleX,
            Math.Max(0, bounds.Bottom - workArea.Bottom) / dpi.DpiScaleY);
    }

    private void RefreshDevices(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke();
    private void RetryCamera(object sender, RoutedEventArgs e) => RetryRequested?.Invoke();
    private void OpenPrivacy(object sender, RoutedEventArgs e) => PrivacyRequested?.Invoke();

    private void ResetCameraAdjustments(object sender, RoutedEventArgs e) => _model.ResetCameraAdjustments();

    private void OpenSection(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TabItem page } button)
            return;
        _navigationButton = button;
        SettingsTabs.SelectedItem = page;
        BackButton.Visibility = Visibility.Visible;
        BackButton.Focus();
    }

    private void BackToSettings(object sender, RoutedEventArgs e)
    {
        SettingsTabs.SelectedItem = HomePage;
        BackButton.Visibility = Visibility.Hidden;
        if (_navigationButton is { } button)
            Dispatcher.InvokeAsync(() => button.Focus(), System.Windows.Threading.DispatcherPriority.Input);
    }

    private void ResetSize(object sender, RoutedEventArgs e) => _model.ResetSize();

    private void ResetSliderOnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.ClickCount != 2)
            return;

        for (var source = e.OriginalSource as Visual; source is not null; source = VisualTreeHelper.GetParent(source) as Visual)
        {
            if (source is not Slider { DataContext: CameraAdjustmentRow adjustment })
                continue;
            e.Handled = true;
            adjustment.Value = 0;
            return;
        }

        if (FloatingSizeSlider.IsMouseOver)
        {
            _model.ResetSize();
            e.Handled = true;
        }
    }

    private void ResetPerspective(object sender, RoutedEventArgs e) => _model.ResetPerspective();

    private void ResetAppearance(object sender, RoutedEventArgs e)
    {
        if (Confirm("Restaurar aparência, ajustes da imagem e opção Sempre no topo? A fonte, a posição e a pausa serão preservadas."))
            ResetRequested?.Invoke();
    }

    private void AddToScene(object sender, RoutedEventArgs e)
    {
        if (!_model.HasScenes || sender is not Button button)
        {
            CreateScene();
            return;
        }

        var menu = new ContextMenu { Placement = PlacementMode.Top, PlacementTarget = button, MaxHeight = 360 };
        var create = new MenuItem { Header = "Nova cena…" };
        create.Click += (_, _) =>
        {
            menu.IsOpen = false;
            CreateScene();
        };
        menu.Items.Add(create);
        menu.Items.Add(new Separator());
        foreach (var scene in _model.Scenes)
        {
            var existing = new MenuItem
            {
                Header = new TextBlock { Text = $"Atualizar {scene.Name}", TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 310 }
            };
            existing.Click += (_, _) =>
            {
                menu.IsOpen = false;
                UpdateScene(scene);
            };
            menu.Items.Add(existing);
        }
        menu.IsOpen = true;
    }

    private void CreateScene()
    {
        var number = _model.Scenes.Count + 1;
        while (!_model.SceneNameAvailable($"Cena {number}", null))
            number++;
        var dialog = new SceneNameWindow(this, "Nova cena", $"Cena {number}", name => _model.SceneNameAvailable(name, null));
        if (dialog.ShowDialog() != true)
            return;

        SceneSaveRequested?.Invoke(new PlayerScene(Guid.NewGuid(), dialog.NameValue));
        SceneFeedback.Text = $"Cena “{dialog.NameValue}” salva.";
    }

    private void ApplySelectedScene(object sender, RoutedEventArgs e)
    {
        if (_model.SelectedScene is not { } scene)
            return;
        SceneApplyRequested?.Invoke(scene);
        SceneFeedback.Text = $"Cena “{scene.Name}” aplicada.";
    }

    private void UpdateSelectedScene(object sender, RoutedEventArgs e)
    {
        if (_model.SelectedScene is { } scene)
            UpdateScene(scene);
    }

    private void UpdateScene(PlayerScene scene)
    {
        if (!Confirm($"Substituir os ajustes salvos em “{scene.Name}” pelos ajustes atuais?"))
            return;
        SceneSaveRequested?.Invoke(scene);
        SceneFeedback.Text = $"Cena “{scene.Name}” atualizada.";
    }

    private void RenameSelectedScene(object sender, RoutedEventArgs e)
    {
        if (_model.SelectedScene is not { } scene)
            return;

        var dialog = new SceneNameWindow(this, "Renomear cena", scene.Name,
            name => _model.SceneNameAvailable(name, scene.Id));
        if (dialog.ShowDialog() == true)
            _model.SaveScene(scene with { Name = dialog.NameValue });
    }

    private void DeleteSelectedScene(object sender, RoutedEventArgs e)
    {
        if (_model.SelectedScene is { } scene && Confirm($"Excluir a cena “{scene.Name}”?"))
        {
            _model.DeleteScene(scene);
            SceneFeedback.Text = "Cena excluída.";
        }
    }

    private void StartShortcut(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ShortcutRow row } button)
            return;
        Activate();
        button.BringIntoView();
        Keyboard.Focus(button);
        _recordingButton = button;
        button.SetCurrentValue(ContentControl.ContentProperty, "Digite…");
        ShortcutPrompt.Text = $"Pressione o atalho para “{row.Label}”. Esc cancela.";
    }

    private void CaptureShortcut(object sender, KeyEventArgs e)
    {
        if (_recordingButton is not { DataContext: ShortcutRow row } button)
        {
            if (e.Key == Key.Escape && SettingsTabs.SelectedItem != HomePage)
            {
                BackToSettings(sender, e);
                e.Handled = true;
            }
            return;
        }
        if (e.Key == Key.Tab)
        {
            EndShortcut(button, "Edição cancelada.");
            return;
        }

        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            EndShortcut(button, "Edição cancelada.");
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (e.IsRepeat || key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt)
            return;

        if (ShortcutInput.Read(e) is not { } chord)
        {
            ShortcutPrompt.Text = "Use F1 a F12 ou uma letra ou número com Ctrl, Alt ou Shift. Esc cancela.";
            return;
        }

        if (!_model.SetShortcut(row, chord))
        {
            ShortcutPrompt.Text = "Essa combinação já está em uso. Pressione outra ou Esc.";
            return;
        }
        EndShortcut(button, $"Atalho {chord.Display()} salvo.");
    }

    private void LeaveShortcut(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (ReferenceEquals(sender, _recordingButton) && _recordingButton is { } button)
            EndShortcut(button, "Edição cancelada.");
    }

    private void EndShortcut(Button button, string message)
    {
        _recordingButton = null;
        button.GetBindingExpression(ContentControl.ContentProperty)?.UpdateTarget();
        ShortcutPrompt.Text = message;
    }

    private void ClearShortcut(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ShortcutRow row })
        {
            _model.SetShortcut(row, null);
            ShortcutPrompt.Text = "Atalho removido.";
        }
    }

    private void RestoreShortcuts(object sender, RoutedEventArgs e)
    {
        if (!Confirm("Restaurar os atalhos do player? Combinações iguais usadas por cenas serão liberadas."))
            return;
        _model.RestorePlayerShortcuts();
        ShortcutPrompt.Text = "Atalhos do player restaurados.";
    }

    private bool Confirm(string message) => MessageBox.Show(this, message, "Float Frame Cam",
        MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}
