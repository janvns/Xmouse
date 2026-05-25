using System.Diagnostics;
using System.IO;
using System.Windows;
using Xmouse.App.Services;
using Xmouse.Core.Actions;
using Xmouse.Core.Configuration;
using Xmouse.Core.Storage;
using Xmouse.Core.Telemetry;
using Xmouse.Native;

namespace Xmouse.App.Infrastructure;

public sealed class XmouseHost : IDisposable
{
    private readonly System.Windows.Application _application;
    private readonly SettingsStore _settingsStore;
    private readonly AppLogger _logger;
    private readonly InputSimulator _inputSimulator = new();
    private readonly WindowInspector _windowInspector = new();
    private readonly TrayIconService _trayIconService;
    private readonly ActionExecutor _actionExecutor;
    private readonly IGestureTrailOverlay _gestureTrailOverlay;
    private readonly ScrollOrbWindow _scrollOrbWindow;
    private readonly TextPopupWindow _textPopupWindow;
    private readonly MouseFeatureCoordinator _mouseFeatureCoordinator;
    private readonly LowLevelMouseHook _mouseHook = new();
    private bool _disposed;

    public XmouseHost(System.Windows.Application application, AppPaths paths, SettingsStore settingsStore, AppLogger logger)
    {
        _application = application;
        Paths = paths;
        _settingsStore = settingsStore;
        _logger = logger;

        Settings = _settingsStore.LoadOrCreateDefault();
        _actionExecutor = new ActionExecutor(_inputSimulator, _logger);
        _gestureTrailOverlay = new Win32GestureTrailOverlay();
        _scrollOrbWindow = new ScrollOrbWindow();
        _textPopupWindow = new TextPopupWindow(_actionExecutor);
        _mouseFeatureCoordinator = new MouseFeatureCoordinator(
            _application.Dispatcher,
            _logger,
            _windowInspector,
            _actionExecutor,
            _gestureTrailOverlay,
            _scrollOrbWindow,
            _textPopupWindow);
        _trayIconService = new TrayIconService(_application.Dispatcher);
        _trayIconService.ShowRequested += (_, _) => ShowMainWindow();
        _trayIconService.ExitRequested += (_, _) => ExitApplication();
    }

    public AppPaths Paths { get; }

    public AppSettings Settings { get; private set; }

    public bool IsHookRunning => _mouseHook.IsInstalled;

    public bool IsShuttingDown { get; private set; }

    public string CurrentWindowSummary { get; private set; } = "尚未捕获窗口信息。";

    public void Start()
    {
        _mouseHook.MouseEvent += MouseHook_MouseEvent;
        try
        {
            _mouseHook.Install();
            _logger.Info("Mouse hook installed.");
        }
        catch (Exception exception)
        {
            _logger.Error(exception, "Failed to install mouse hook");
        }

        _trayIconService.Start();
        CurrentWindowSummary = BuildWindowSummary();
    }

    public void AttachMainWindow(Window window)
    {
        _trayIconService.SetOwnerWindow(window);
    }

    public void UpdateSettings(AppSettings settings)
    {
        Settings = settings;
        _settingsStore.Save(settings);
        _mouseFeatureCoordinator.UpdateSettings(settings);
        CurrentWindowSummary = BuildWindowSummary();
    }

    public void ReloadSettings()
    {
        Settings = _settingsStore.LoadOrCreateDefault();
        _mouseFeatureCoordinator.UpdateSettings(Settings);
        CurrentWindowSummary = BuildWindowSummary();
    }

    public void StopHook()
    {
        _mouseHook.Uninstall();
        _mouseFeatureCoordinator.HideTransientUi();
    }

    public void StartHook()
    {
        if (!_mouseHook.IsInstalled)
        {
            _mouseHook.Install();
        }
    }

    public void OpenLogsFolder()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = Paths.LogsDirectory,
            UseShellExecute = true
        });
    }

    public void ExitApplication()
    {
        IsShuttingDown = true;
        Dispose();
        _application.Shutdown();
    }

    public IReadOnlyList<string> DescribeGestureBindings()
    {
        return Settings.Gestures.Bindings
            .Where(binding => binding.Enabled)
            .Select(binding => $"{binding.Pattern} -> {binding.Action.Name} ({DescribeAction(binding.Action)})")
            .ToList();
    }

    public IReadOnlyList<string> DescribeTextPopupActions()
    {
        return Settings.TextPopup.Actions
            .Where(action => action.Enabled)
            .Select(action => $"{action.Action.Name} ({DescribeAction(action.Action)})")
            .ToList();
    }

    public IReadOnlyList<string> DescribeAppRules()
    {
        return Settings.AppRules
            .Select(rule =>
            {
                var flags = new List<string>();
                if (rule.DisableAllFeatures) flags.Add("全部禁用");
                if (rule.DisableGestures) flags.Add("手势");
                if (rule.DisableGlobalScroll) flags.Add("滚动");
                if (rule.DisableTextPopup) flags.Add("弹窗");
                if (rule.DisableSideButtons) flags.Add("侧键");

                return $"{rule.ProcessName} -> {(flags.Count == 0 ? "默认" : string.Join("、", flags))}";
            })
            .ToList();
    }

    public string DescribeSideButtonActions()
    {
        return $"XButton1: {DescribeAction(Settings.SideButtons.XButton1Action)} | XButton2: {DescribeAction(Settings.SideButtons.XButton2Action)}";
    }

    public string GetRecentLogPreview()
    {
        var logFile = Path.Combine(Paths.LogsDirectory, $"xmouse-{DateTimeOffset.Now:yyyyMMdd}.log");
        if (!File.Exists(logFile))
        {
            return "暂无日志。";
        }

        var lines = File.ReadAllLines(logFile);
        return string.Join(Environment.NewLine, lines.TakeLast(24));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _mouseHook.Dispose();
        _trayIconService.Dispose();
        _gestureTrailOverlay.CloseIfOpen();
        _scrollOrbWindow.CloseIfOpen();
        _textPopupWindow.CloseIfOpen();
    }

    private void MouseHook_MouseEvent(object? sender, NativeMouseEvent e)
    {
        e.Handled = _mouseFeatureCoordinator.HandleMouseEvent(e.Input, Settings, out var currentWindowSummary);
        CurrentWindowSummary = currentWindowSummary;
    }

    private void ShowMainWindow()
    {
        var window = _application.MainWindow;
        if (window is null)
        {
            return;
        }

        window.Dispatcher.Invoke(() =>
        {
            window.Show();
            window.WindowState = WindowState.Normal;
            window.Activate();
        });
    }

    private static string DescribeAction(ActionDefinition? action)
    {
        if (action is null)
        {
            return "未设置";
        }

        return action.Kind switch
        {
            ActionKind.Shortcut => action.Shortcut ?? "快捷键",
            ActionKind.OpenUrl => action.Url ?? "网址",
            ActionKind.OpenFile => action.FilePath ?? "文件",
            ActionKind.RunScript => action.ScriptPath ?? "脚本",
            ActionKind.CopySelectedText => "复制文本",
            ActionKind.SearchSelectedText => "搜索文本",
            ActionKind.WindowClose => "关闭窗口",
            ActionKind.WindowMinimize => "最小化",
            ActionKind.WindowMaximizeRestore => "最大化/还原",
            ActionKind.DisableOriginalInput => "禁用原始输入",
            _ => action.Name
        };
    }

    private static string BuildWindowSummary()
    {
        var inspector = new WindowInspector();
        var snapshot = inspector.GetForegroundWindowSnapshot();
        if (snapshot is null)
        {
            return "当前前台窗口：未知";
        }

        return $"当前前台窗口：{snapshot.ProcessName} | {snapshot.Title}";
    }
}
