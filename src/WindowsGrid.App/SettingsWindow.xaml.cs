using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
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
        SizeChanged += (_, _) => Dispatcher.BeginInvoke(StayOnScreen, DispatcherPriority.Loaded);

        ColumnsSlider.Value = settings.Columns;
        RowsSlider.Value = settings.Rows;
        TransposeBox.IsChecked = settings.TransposeOnPortrait;
        OpacitySlider.Value = settings.OverlayOpacity;
        BlurBox.IsChecked = settings.BlurBackground;
        CoverBox.IsChecked = settings.CoverWindow;
        LanguageBox.ItemsSource = Strings.Languages.Select(l => KeyValuePair.Create(l.Code, l.Name))
            .Prepend(KeyValuePair.Create(Strings.Automatic, Strings.Settings_LanguageAuto)).ToList();
        LanguageBox.SelectedValue = settings.Language;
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

    /// <summary>The tabs differ in height. On a small screen the buttons must not end up behind the taskbar.</summary>
    private void StayOnScreen()
    {
        if (!Native.TryGetOuterRect(new WindowInteropHelper(this).Handle, out var rect))
            return;
        var area = Native.GetWorkArea(new PointI((rect.Left + rect.Right) / 2, rect.Top));
        int up = Math.Min(rect.Bottom - area.Bottom, rect.Top - area.Top);
        if (up > 0)
            Top -= up / VisualTreeHelper.GetDpi(this).DpiScaleY;
    }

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
        _settings.Language = (string)LanguageBox.SelectedValue;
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
        var answer = MessageBox.Show(this, Strings.Install_Question, "WindowsGrid", MessageBoxButton.OKCancel);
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
            MessageBox.Show(this, Strings.Input_Conflict, "WindowsGrid");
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
            MessageBox.Show(this, Strings.Input_ResizeRequired, "WindowsGrid");
            return;
        }
        inputs.RemoveAt(index);
        ShowInputs();
    }

    private void ShowInputs()
    {
        ResizeList.ItemsSource = _settings.ResizeInputs.Select(DisplayName).ToList();
        MoveList.ItemsSource = _settings.MoveInputs.Select(DisplayName).ToList();
        HotkeyText.Text = HotkeyName(_settings.ResetHotkey);
        LayoutHotkeyText.Text = HotkeyName(_settings.LayoutHotkey);
    }

    private static string HotkeyName(string value) =>
        Hotkey.TryParse(value, out var hotkey) ? HotkeyListener.DisplayName(hotkey) : Strings.Settings_HotkeyOff;

    private void OnChangeHotkey(object sender, RoutedEventArgs e)
    {
        // The current hotkey must reach the dialog instead of resetting a window.
        App.PauseHotkeys();
        try
        {
            var dialog = new InputCaptureWindow(hotkey: true) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                bool layout = sender == ChangeLayoutHotkeyButton;
                if (dialog.Input == (layout ? _settings.ResetHotkey : _settings.LayoutHotkey))
                    MessageBox.Show(this, Strings.Input_Conflict, "WindowsGrid");
                else if (layout)
                    _settings.LayoutHotkey = dialog.Input!;
                else
                    _settings.ResetHotkey = dialog.Input!;
            }
        }
        finally
        {
            App.ResumeHotkeys();
        }
        ShowInputs();
    }

    private void OnRemoveHotkey(object sender, RoutedEventArgs e)
    {
        if (sender == RemoveLayoutHotkeyButton)
            _settings.LayoutHotkey = "";
        else
            _settings.ResetHotkey = "";
        ShowInputs();
    }

    private static string DisplayName(string input) => input switch
    {
        Settings.MouseRight => Strings.Input_MouseRight,
        Settings.MouseMiddle => Strings.Input_MouseMiddle,
        Settings.MouseX1 => Strings.Input_MouseX1,
        Settings.MouseX2 => Strings.Input_MouseX2,
        _ => string.Format(Strings.Input_Key, KeyInterop.KeyFromVirtualKey(int.Parse(input.Split(':')[1]))),
    };
}
