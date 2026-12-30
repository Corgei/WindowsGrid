using System.Windows;
using WindowsGrid.Core;
using Forms = System.Windows.Forms;

namespace WindowsGrid.App;

/// <summary>The notification area icon and its menu.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly App _app;
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripMenuItem _updateItem;
    private Uri? _updatePage;

    public TrayIcon(App app)
    {
        _app = app;
        _updateItem = new Forms.ToolStripMenuItem("Check for updates", null, OnUpdateClicked);
        var enabled = new Forms.ToolStripMenuItem("Enabled") { Checked = true, CheckOnClick = true };
        enabled.CheckedChanged += (_, _) => app.GridEnabled = enabled.Checked;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Settings", null, (_, _) => app.ShowSettings());
        menu.Items.Add(enabled);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_updateItem);
        menu.Items.Add("About", null, (_, _) => app.ShowAbout());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => app.Shutdown());

        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/WindowsGrid.ico")).Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
            Text = "WindowsGrid",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => app.ShowSettings();
        _icon.BalloonTipClicked += (_, _) => OpenUpdatePage();
    }

    public void AnnounceUpdate(UpdateResult update)
    {
        RememberUpdate(update);
        _icon.ShowBalloonTip(10_000, "WindowsGrid update",
            $"{UpdateChecker.DisplayName(update.Latest!)} is available. Click to open the download page.", Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        // Hide first, or the icon stays until the mouse passes over it.
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void RememberUpdate(UpdateResult update)
    {
        _updatePage = update.Page;
        _updateItem.Text = $"Get {UpdateChecker.DisplayName(update.Latest!)}";
    }

    private void OpenUpdatePage()
    {
        if (_updatePage is not null)
            App.Open(_updatePage);
    }

    private async void OnUpdateClicked(object? sender, EventArgs e)
    {
        if (_updatePage is not null)
        {
            OpenUpdatePage();
            return;
        }
        _updateItem.Enabled = false;
        var result = await _app.CheckForUpdatesAsync();
        _updateItem.Enabled = true;
        switch (result.Status)
        {
            case UpdateStatus.UpdateAvailable:
                AnnounceUpdate(result);
                break;
            case UpdateStatus.UpToDate:
                MessageBox.Show("You have the latest version.", "WindowsGrid");
                break;
            case UpdateStatus.NoRelease:
                MessageBox.Show("No public release was found on GitHub.", "WindowsGrid");
                break;
            default:
                MessageBox.Show($"The update check failed.\n{result.Error}", "WindowsGrid");
                break;
        }
    }
}
