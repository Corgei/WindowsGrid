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
    private readonly Forms.ToolStripMenuItem _layoutsItem = new();
    private readonly Forms.ToolStripMenuItem _resetItem = new();
    private readonly Forms.ToolStripMenuItem _setOriginalItem = new();
    private readonly Forms.ToolStripMenuItem _updateItem;
    private readonly Forms.ToolStripMenuItem _aboutItem;
    private readonly Forms.ToolStripMenuItem _exitItem;
    private UpdateResult? _update;
    private Action? _balloonClicked;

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
        menu.Opening += (_, _) =>
        {
            ListLayouts();
            ListWindows();
        };
        menu.Items.Add(_settingsItem);
        menu.Items.Add(_enabledItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_layoutsItem);
        menu.Items.Add(_resetItem);
        menu.Items.Add(_setOriginalItem);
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
        _icon.BalloonTipClicked += (_, _) => _balloonClicked?.Invoke();
    }

    /// <summary>Writes the menu in the current language.</summary>
    public void ShowTexts()
    {
        _settingsItem.Text = Strings.Tray_Settings;
        _enabledItem.Text = Strings.Tray_Enabled;
        _layoutsItem.Text = Strings.Tray_Layouts;
        _resetItem.Text = Strings.Tray_Reset;
        _setOriginalItem.Text = Strings.Tray_SetOriginal;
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
        Notify(Strings.Update_Title,
            string.Format(Strings.Update_Available, UpdateChecker.DisplayName(update.Latest!)),
            () => _app.ShowUpdate(update));
    }

    /// <summary>Shows a notification.</summary>
    public void Notify(string title, string text, Action? clicked = null)
    {
        _balloonClicked = clicked;
        _icon.ShowBalloonTip(10_000, title, text, Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        // Hide first, or the icon stays until the mouse passes over it.
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void ListLayouts()
    {
        var layouts = _app.Layouts.Layouts;
        var chosen = _app.Layouts.Default;
        Clear(_layoutsItem);
        var items = _layoutsItem.DropDownItems;
        foreach (var layout in layouts)
        {
            items.Add(new Forms.ToolStripMenuItem(Escape(layout.Name), null, (_, _) => _app.RestoreLayout(layout))
            {
                ShortcutKeyDisplayString = layout == chosen ? _app.LayoutHotkeyName : null,
            });
        }
        if (layouts.Count == 0)
            items.Add(new Forms.ToolStripMenuItem(Strings.Tray_NoLayouts) { Enabled = false });
        items.Add(new Forms.ToolStripSeparator());
        items.Add(new Forms.ToolStripMenuItem(Strings.Tray_UndoLayout, null, (_, _) => _app.UndoLayout())
        {
            Enabled = _app.CanUndoLayout,
        });
        items.Add(new Forms.ToolStripMenuItem(Strings.Tray_SaveLayout, null, (_, _) => _app.ShowSaveLayout()));
        if (layouts.Count > 1 && _app.LayoutHotkeyName is not null)
        {
            var choose = new Forms.ToolStripMenuItem(Strings.Tray_LayoutHotkey);
            foreach (var layout in layouts)
            {
                choose.DropDownItems.Add(new Forms.ToolStripMenuItem(
                    Escape(layout.Name), null, (_, _) => _app.ChooseLayout(layout.Name)) { Checked = layout == chosen });
            }
            items.Add(choose);
        }
        if (layouts.Count > 0)
        {
            var delete = new Forms.ToolStripMenuItem(Strings.Tray_DeleteLayout);
            foreach (var layout in layouts)
            {
                delete.DropDownItems.Add(new Forms.ToolStripMenuItem(
                    Escape(layout.Name), null, (_, _) => _app.DeleteLayout(layout.Name)));
            }
            items.Add(delete);
        }
    }

    // An ampersand would mark an access key.
    private static string Escape(string text) => text.Replace("&", "&&");

    private static void Clear(Forms.ToolStripMenuItem menu)
    {
        // Clearing the list alone would keep the old items in memory.
        foreach (var old in menu.DropDownItems.Cast<Forms.ToolStripItem>().ToList())
            old.Dispose();
    }

    private void ListWindows()
    {
        var windows = WindowSizes.GetWindows();
        Fill(_resetItem, windows, _app.ResetWindow);
        Fill(_setOriginalItem, windows, _app.SetOriginalSize);
        if (_app.ResetHotkeyName is { } hotkey)
        {
            _resetItem.DropDownItems.Add(new Forms.ToolStripSeparator());
            _resetItem.DropDownItems.Add(new Forms.ToolStripMenuItem(
                string.Format(Strings.Tray_ActiveWindow, hotkey)) { Enabled = false });
        }
    }

    private static void Fill(Forms.ToolStripMenuItem menu, List<(nint Window, string Title)> windows, Action<nint> action)
    {
        const int longest = 60;
        Clear(menu);
        foreach (var (window, title) in windows)
        {
            string text = title.Length > longest ? title[..longest] + "..." : title;
            menu.DropDownItems.Add(new Forms.ToolStripMenuItem(
                Escape(text), null, (_, _) => action(window)));
        }
        if (windows.Count == 0)
            menu.DropDownItems.Add(new Forms.ToolStripMenuItem(Strings.Tray_NoWindows) { Enabled = false });
    }

    private void OnUpdateClicked(object? sender, EventArgs e) => CheckForUpdates();

    /// <summary>Checks now and shows the result, whatever it is.</summary>
    public async void CheckForUpdates()
    {
        if (_update is not null)
        {
            _app.ShowUpdate(_update);
            return;
        }
        _updateItem.Enabled = false;
        var result = await _app.CheckForUpdatesAsync();
        _updateItem.Enabled = true;
        switch (result.Status)
        {
            case UpdateStatus.UpdateAvailable:
                _update = result;
                ShowTexts();
                _app.ShowUpdate(result);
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
