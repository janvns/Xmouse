using System.Windows;
using Xmouse.App.Infrastructure;
using Xmouse.Core.Storage;
using Xmouse.Core.Telemetry;

namespace Xmouse.App;

public partial class App : System.Windows.Application
{
    private XmouseHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var paths = new AppPaths();
        var store = new SettingsStore(paths);
        var logger = new AppLogger(paths.LogsDirectory);

        _host = new XmouseHost(this, paths, store, logger);
        _host.Start();

        var window = new MainWindow(_host)
        {
            Title = "Xmouse"
        };

        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }
}
