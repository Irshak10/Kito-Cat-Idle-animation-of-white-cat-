using System.Windows;
using Kito.Core;
using Forms = System.Windows.Forms;

namespace Kito.App;

/// <summary>The tray icon, and the menu shared by the tray icon and Kito herself.</summary>
internal sealed class KitoMenu : IDisposable
{
    private readonly KitoWindow _window;
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly Forms.ToolStripMenuItem _feed;
    private readonly Forms.ToolStripMenuItem _play;
    private readonly Forms.ToolStripMenuItem _alwaysOnTop;
    private readonly Forms.ToolStripMenuItem _visibility;
    private readonly System.Drawing.Icon _icon;
    private readonly Forms.NotifyIcon _trayIcon;
    private nint _previousForeground;

    public KitoMenu(KitoWindow window, Action<KitoSettings> changeSettings, Action openSettings, Action save)
    {
        _window = window;

        _feed = Add(string.Empty, () =>
        {
            _window.Behaviour.Feed();
            save();
        });
        _play = Add(string.Empty, () =>
        {
            _window.Behaviour.Play();
            save();
        });
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _alwaysOnTop = Add("Always on top", () => changeSettings(_window.Settings with { AlwaysOnTop = !_window.Settings.AlwaysOnTop }));
        _visibility = Add(string.Empty, () => _window.IsHiddenByUser = !_window.IsHiddenByUser);
        Add("Settings...", openSettings);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        Add("Exit", Application.Current.Shutdown);
        _menu.Closed += (_, _) => RestoreFocus();

        using (var stream = Application.GetResourceStream(new Uri("Kito.ico", UriKind.Relative)).Stream)
        {
            _icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
        }

        _trayIcon = new Forms.NotifyIcon { Icon = _icon, Text = "Kito", Visible = true };
        _trayIcon.MouseUp += (_, _) => Open();
    }

    public void Open()
    {
        var needs = _window.Behaviour.Needs;
        _feed.Text = $"Feed ({needs.Fullness:P0} full)";
        _play.Text = $"Play ({needs.Happiness:P0} happy)";
        _feed.Enabled = _window.IsVisible;
        _play.Enabled = _window.IsVisible;
        _alwaysOnTop.Checked = _window.Settings.AlwaysOnTop;
        _visibility.Text = _window.IsHiddenByUser ? "Show Kito" : "Hide Kito";

        // Windows only closes a menu on an outside click if its application is in the foreground.
        _previousForeground = NativeMethods.GetForegroundWindow();
        NativeMethods.SetForegroundWindow(_window.Handle);
        _menu.Show(Forms.Cursor.Position);
    }

    public void Dispose()
    {
        _trayIcon.Dispose();
        _icon.Dispose();
        _menu.Dispose();
    }

    private Forms.ToolStripMenuItem Add(string text, Action onClick)
    {
        var item = new Forms.ToolStripMenuItem(text, null, (_, _) => onClick());
        _menu.Items.Add(item);
        return item;
    }

    private void RestoreFocus()
    {
        // If the user clicked another application, it already has the focus and must keep it.
        var current = NativeMethods.GetForegroundWindow();
        if (current == _window.Handle || current == _menu.Handle)
        {
            NativeMethods.SetForegroundWindow(_previousForeground);
        }
    }
}
