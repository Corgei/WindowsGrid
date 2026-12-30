using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WindowsGrid.App;

/// <summary>Shows briefly at start that the program is running.</summary>
internal sealed class SplashWindow : Window
{
    public SplashWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var icon = BitmapDecoder.Create(new Uri("pack://application:,,,/Assets/WindowsGrid.ico"),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth);
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(28, 22, 32, 22) };
        panel.Children.Add(new Image { Source = icon, Width = 48, Height = 48, Margin = new Thickness(0, 0, 16, 0) });
        panel.Children.Add(new TextBlock
        {
            Text = $"WindowsGrid {App.CurrentVersion.ToString(3)}",
            FontSize = 22,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
        });
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x10, 0x18, 0x20)),
            CornerRadius = new CornerRadius(8),
            Child = panel,
        };

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Close();
        };
        timer.Start();
    }
}
