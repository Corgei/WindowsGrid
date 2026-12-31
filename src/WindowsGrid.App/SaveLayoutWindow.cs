using System.Windows;
using System.Windows.Controls;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>Asks for the name of a new layout and for the windows in it.</summary>
internal sealed class SaveLayoutWindow : Window
{
    private readonly App _app;
    private readonly TextBox _name = new() { Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(2), MaxLength = 60 };
    private readonly List<(CheckBox Box, nint Window)> _windows = [];
    private readonly Button _save = new()
    {
        Content = Strings.Settings_Save, IsDefault = true, MinWidth = 76, Padding = new Thickness(10, 3, 10, 3),
    };

    public SaveLayoutWindow(App app, string name)
    {
        _app = app;
        Title = Strings.Layout_SaveTitle;
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/WindowsGrid.ico"));
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true;

        var list = new StackPanel { Margin = new Thickness(8) };
        foreach (var window in WindowLayouts.Capture(out _))
        {
            // Text in a TextBlock, because an underscore in plain content would mark an access key.
            var box = new CheckBox
            {
                Content = new TextBlock { Text = window.Title, TextTrimming = TextTrimming.CharacterEllipsis },
                ToolTip = window.Title,
                IsChecked = true,
                Margin = new Thickness(0, 3, 0, 3),
            };
            box.Click += (_, _) => Check();
            _windows.Add((box, window.Handle));
            list.Children.Add(box);
        }
        if (_windows.Count == 0)
            list.Children.Add(new TextBlock { Text = Strings.Tray_NoWindows });

        _name.Text = name;
        _name.TextChanged += (_, _) => Check();
        _save.Click += OnSave;
        var cancel = new Button
        {
            Content = Strings.Settings_Cancel, IsCancel = true, MinWidth = 76,
            Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(8, 0, 0, 0),
        };
        cancel.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(16),
            Children =
            {
                new Label { Content = Strings.Layout_Name, Target = _name, Padding = new Thickness(0, 0, 0, 4) },
                _name,
                new TextBlock { Text = Strings.Layout_Windows, Margin = new Thickness(0, 0, 0, 4) },
                new Border
                {
                    BorderBrush = SystemColors.ActiveBorderBrush,
                    BorderThickness = new Thickness(1),
                    Child = new ScrollViewer
                    {
                        MaxHeight = 280, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = list,
                    },
                },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 16, 0, 0),
                    Children = { _save, cancel },
                },
            },
        };
        Check();
        Loaded += (_, _) =>
        {
            _name.Focus();
            _name.SelectAll();
        };
    }

    private void Check() =>
        _save.IsEnabled = !string.IsNullOrWhiteSpace(_name.Text) && _windows.Any(w => w.Box.IsChecked == true);

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var chosen = _windows.Where(w => w.Box.IsChecked == true).Select(w => w.Window).ToHashSet();
        if (_app.SaveLayout(this, _name.Text.Trim(), chosen))
            Close();
    }
}
