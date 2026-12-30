using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WindowsGrid.Core;
using Forms = System.Windows.Forms;

namespace WindowsGrid.App;

public partial class SettingsWindow : Window
{
    private readonly Settings _settings;

    /// <param name="settings">A copy that this window may change.</param>
    public SettingsWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;

        ColumnsSlider.Value = settings.Columns;
        RowsSlider.Value = settings.Rows;
        TransposeBox.IsChecked = settings.TransposeOnPortrait;
        OpacitySlider.Value = settings.OverlayOpacity;
        BlurBox.IsChecked = settings.BlurBackground;
        CoverBox.IsChecked = settings.CoverWindow;
        SplashBox.IsChecked = settings.ShowSplash;
        UpdateBox.IsChecked = settings.CheckForUpdates;
        ShowColor(GridColorButton, settings.GridColor);
        ShowColor(BackgroundColorButton, settings.BackgroundColor);
        ShowColor(SelectionColorButton, settings.SelectionColor);
        ShowInputs();

        StartupBox.IsChecked = SystemOptions.StartWithWindows;
        DragContentsBox.IsChecked = SystemOptions.ShowContentsWhileDragging;
        ShakeBox.IsChecked = SystemOptions.AeroShakeDisabled;
        InstallButton.Visibility = Installer.CanInstall ? Visibility.Visible : Visibility.Collapsed;
    }

    private static App App => (App)Application.Current;

    private void OnSave(object sender, RoutedEventArgs e)
    {
        Save();
        Close();
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private void Save()
    {
        _settings.Columns = (int)ColumnsSlider.Value;
        _settings.Rows = (int)RowsSlider.Value;
        _settings.TransposeOnPortrait = TransposeBox.IsChecked == true;
        _settings.OverlayOpacity = Math.Round(OpacitySlider.Value, 2);
        _settings.BlurBackground = BlurBox.IsChecked == true;
        _settings.CoverWindow = CoverBox.IsChecked == true;
        _settings.ShowSplash = SplashBox.IsChecked == true;
        _settings.CheckForUpdates = UpdateBox.IsChecked == true;
        App.ApplySettings(_settings);

        // Write Windows settings only when they change.
        if (SystemOptions.StartWithWindows != (StartupBox.IsChecked == true))
            SystemOptions.StartWithWindows = StartupBox.IsChecked == true;
        if (SystemOptions.ShowContentsWhileDragging != (DragContentsBox.IsChecked == true))
            SystemOptions.ShowContentsWhileDragging = DragContentsBox.IsChecked == true;
        if (SystemOptions.AeroShakeDisabled != (ShakeBox.IsChecked == true))
            SystemOptions.AeroShakeDisabled = ShakeBox.IsChecked == true;
    }

    private void OnInstall(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(this,
            "Install WindowsGrid for this account and add it to the Start menu? It restarts from the new place.",
            "WindowsGrid", MessageBoxButton.OKCancel);
        if (answer != MessageBoxResult.OK)
            return;
        Save();
        App.RestartAs(Installer.Install());
    }

    private void OnPickColor(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var current = ((SolidColorBrush)button.BorderBrush).Color;
        using var dialog = new Forms.ColorDialog
        {
            FullOpen = true,
            Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B),
        };
        if (dialog.ShowDialog() != Forms.DialogResult.OK)
            return;
        string color = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
        if (button == GridColorButton)
            _settings.GridColor = color;
        else if (button == BackgroundColorButton)
            _settings.BackgroundColor = color;
        else
            _settings.SelectionColor = color;
        ShowColor(button, color);
    }

    private static void ShowColor(Button button, string color)
    {
        button.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        button.BorderThickness = new Thickness(0, 0, 0, 5);
    }

    private void OnAddInput(object sender, RoutedEventArgs e)
    {
        var dialog = new InputCaptureWindow { Owner = this };
        if (dialog.ShowDialog() != true)
            return;
        bool resize = sender == AddResizeButton;
        var (target, other) = resize
            ? (_settings.ResizeInputs, _settings.MoveInputs)
            : (_settings.MoveInputs, _settings.ResizeInputs);
        string input = dialog.Input!;
        if (other.Contains(input))
        {
            MessageBox.Show(this, "That input already has the other job. Remove it there first.", "WindowsGrid");
            return;
        }
        if (!target.Contains(input))
            target.Add(input);
        ShowInputs();
    }

    private void OnRemoveInput(object sender, RoutedEventArgs e)
    {
        bool resize = sender == RemoveResizeButton;
        int index = (resize ? ResizeList : MoveList).SelectedIndex;
        if (index < 0)
            return;
        var inputs = resize ? _settings.ResizeInputs : _settings.MoveInputs;
        if (resize && inputs.Count == 1)
        {
            MessageBox.Show(this, "At least one resize input is needed. Add another one first.", "WindowsGrid");
            return;
        }
        inputs.RemoveAt(index);
        ShowInputs();
    }

    private void ShowInputs()
    {
        ResizeList.ItemsSource = _settings.ResizeInputs.Select(DisplayName).ToList();
        MoveList.ItemsSource = _settings.MoveInputs.Select(DisplayName).ToList();
    }

    private static string DisplayName(string input)
    {
        var parts = input.Split(':');
        return parts[0] == "Mouse"
            ? $"Mouse: {parts[1]}"
            : $"Key: {KeyInterop.KeyFromVirtualKey(int.Parse(parts[1]))}";
    }
}
