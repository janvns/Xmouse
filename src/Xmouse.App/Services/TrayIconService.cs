using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;

namespace Xmouse.App.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly NotifyIcon _notifyIcon = new();
    private bool _disposed;

    public TrayIconService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _notifyIcon.Icon = SystemIcons.Application;
        _notifyIcon.Text = "Xmouse";
        _notifyIcon.Visible = true;

        var menu = new ContextMenuStrip();
        menu.Items.Add("显示主窗口", null, (_, _) => ShowRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("刷新设置", null, (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("退出", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => ShowRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? ShowRequested;

    public event EventHandler? RefreshRequested;

    public event EventHandler? ExitRequested;

    public void Start()
    {
        _notifyIcon.Visible = true;
    }

    public void SetOwnerWindow(Window window)
    {
        _notifyIcon.Text = string.IsNullOrWhiteSpace(window.Title) ? "Xmouse" : window.Title;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _dispatcher.Invoke(() =>
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        });
    }
}
