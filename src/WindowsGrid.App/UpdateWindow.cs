using System.Windows;
using System.Windows.Controls;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>Offers a new version, and installs it when the user agrees.</summary>
internal sealed class UpdateWindow : Window
{
    private readonly App _app;
    private readonly UpdateResult _update;
    private readonly TextBlock _details = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly ProgressBar _progress = new()
    {
        Height = 14, Maximum = 1, Margin = new Thickness(0, 12, 0, 0), Visibility = Visibility.Collapsed,
    };
    private readonly Button _action = new() { IsDefault = true, MinWidth = 100, Padding = new Thickness(10, 3, 10, 3) };
    private readonly Button _close = new()
    {
        IsCancel = true, MinWidth = 76, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(8, 0, 0, 0),
    };
    private CancellationTokenSource? _download;
    private bool _manual;

    public UpdateWindow(App app, UpdateResult update)
    {
        _app = app;
        _update = update;
        Title = Strings.Update_Title;
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/WindowsGrid.ico"));
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true;

        var notes = new Button { Content = Strings.Update_Notes, Padding = new Thickness(10, 3, 10, 3) };
        notes.Click += (_, _) => App.Open(update.Page!);
        _action.Click += OnAction;
        _close.Content = Strings.Update_Later;
        _close.Click += (_, _) => Close();

        var buttons = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(_close, Dock.Right);
        DockPanel.SetDock(_action, Dock.Right);
        buttons.Children.Add(notes);
        buttons.Children.Add(_close);
        buttons.Children.Add(_action);

        Content = new StackPanel
        {
            Margin = new Thickness(16),
            Children =
            {
                new TextBlock
                {
                    Text = string.Format(Strings.Update_Question,
                        UpdateChecker.DisplayName(update.Latest!), App.CurrentVersionName),
                    FontSize = 15,
                    TextWrapping = TextWrapping.Wrap,
                },
                _details, _progress, buttons,
            },
        };

        if (update.File is { } file && Updater.CanUpdate)
        {
            _details.Text = string.Format(Strings.Update_Details, Math.Ceiling(file.Size / 1048576.0));
            _action.Content = Strings.Update_Now;
        }
        else
        {
            OfferPage(Strings.Update_Manual);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _download?.Cancel();
        base.OnClosed(e);
    }

    private async void OnAction(object sender, RoutedEventArgs e)
    {
        if (_manual)
        {
            App.Open(_update.Page!);
            Close();
            return;
        }

        _action.IsEnabled = false;
        _close.Content = Strings.Settings_Cancel;
        _progress.Visibility = Visibility.Visible;
        _details.Text = Strings.Update_Downloading;
        var progress = new Progress<double>(part =>
        {
            _progress.Value = part;
            if (part < 1)
                return;
            // From here on it takes only seconds and can no longer be cancelled.
            _details.Text = Strings.Update_Starting;
            _progress.IsIndeterminate = true;
            _close.IsEnabled = false;
        });
        using var download = _download = new CancellationTokenSource();
        try
        {
            await _app.UpdateAsync(_update, progress, download.Token);
        }
        catch (OperationCanceledException)
        {
            // The window is already closed.
        }
        catch (UpdateException error)
        {
            _progress.Visibility = Visibility.Collapsed;
            _action.IsEnabled = _close.IsEnabled = true;
            _close.Content = Strings.Update_Later;
            OfferPage($"{Strings.Update_InstallFailed}\n{error.Message}");
        }
        finally
        {
            _download = null;
        }
    }

    private void OfferPage(string reason)
    {
        _manual = true;
        _details.Text = reason;
        _action.Content = Strings.Update_OpenPage;
    }
}
