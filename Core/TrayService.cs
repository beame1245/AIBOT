using System.Drawing;
using Forms = System.Windows.Forms;

namespace DeepDesktopAI.Core;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Action _show;
    private readonly Action _hide;
    private readonly Action _settings;
    private readonly Action _exit;
    private bool _visible = true;

    public TrayService(Action showWindow, Action hideWindow, Action openSettings, Action exit)
    {
        _show = showWindow; _hide = hideWindow; _settings = openSettings; _exit = exit;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open assistant", null, (_, _) => _show());
        menu.Items.Add("Hide assistant", null, (_, _) => _hide());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Settings", null, (_, _) => _settings());
        menu.Items.Add("Exit", null, (_, _) => _exit());
        _icon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Deep Desktop AI · F9",
            ContextMenuStrip = menu,
            Visible = true
        };
        _icon.DoubleClick += (_, _) => _show();
    }

    public void ShowBalloon(string title, string message)
    {
        if (!_visible) return;
        _icon.BalloonTipTitle = title;
        _icon.BalloonTipText = message;
        _icon.ShowBalloonTip(2500);
    }

    public void Dispose()
    {
        _visible = false;
        _icon.Visible = false;
        _icon.Dispose();
    }
}
