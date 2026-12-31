using System.Windows;
using WindowsGrid.Core;
using Forms = System.Windows.Forms;

namespace WindowsGrid.App;

/// <summary>The notification area icon and its menu.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly App _app;
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripMenuItem _settingsItem;
    private readonly Forms.ToolStripMenuItem _enabledItem;
    private readonly Forms.ToolStripMenuItem _updateItem;
    private readonly Forms.ToolStripMenuItem _aboutItem;
    private readonly Forms.ToolStripMenuItem _exitItem;
    private UpdateResult? _update;

    public TrayIcon(App app)
    {
        _app = app;
        _settingsItem = new Forms.ToolStripMenuItem(null, null, (_, _) => app.ShowSettings());
        _enabledItem = new Forms.ToolStripMenuItem { Checked = true, CheckOnClick = true };
        _enabledItem.CheckedChanged += (_, _) => app.GridEnabled = _enabledItem.Checked;
        _updateItem = new Forms.ToolStripMenuItem(null, null, OnUpdateClicked);
        _aboutItem = new Forms.ToolStripMenuItem(null, null, (_, _) => app.ShowAbout());
        _exitItem = new Forms.ToolStripMenuItem(null, null, (_, _) => app.Shutdown());
        ShowTexts();

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(_settingsItem);
        menu.Items.Add(_enabledItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_updateItem);
        menu.Items.Add(_aboutItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_exitItem);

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

    /// <summary>Writes the menu in the current language.</summary>
    public void ShowTexts()
    {
        _settingsItem.Text = Strings.Tray_Settings;
        _enabledItem.Text = Strings.Tray_Enabled;
        _updateItem.Text = _update is null
            ? Strings.Tray_CheckForUpdates
            : string.Format(Strings.Tray_GetUpdate, UpdateChecker.DisplayName(_update.Latest!));
        _aboutItem.Text = Strings.Tray_About;
        _exitItem.Text = Strings.Tray_Exit;
    }

    public void AnnounceUpdate(UpdateResult update)
    {
        _update = update;
        ShowTexts();
        _icon.ShowBalloonTip(10_000, Strings.Update_Title,
            string.Format(Strings.Update_Available, UpdateChecker.DisplayName(update.Latest!)), Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        // Hide first, or the icon stays until the mouse passes over it.
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void OpenUpdatePage()
    {
        if (_update is not null)
            App.Open(_update.Page!);
    }

    private async void OnUpdateClicked(object? sender, EventArgs e)
    {
        if (_update is not null)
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
                MessageBox.Show(Strings.Update_UpToDate, "WindowsGrid");
                break;
            case UpdateStatus.NoRelease:
                MessageBox.Show(Strings.Update_NoRelease, "WindowsGrid");
                break;
            default:
                MessageBox.Show($"{Strings.Update_Failed}\n{result.Error}", "WindowsGrid");
                break;
        }
    }
}
