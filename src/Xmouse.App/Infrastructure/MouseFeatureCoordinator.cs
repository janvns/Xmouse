using System.Windows;
using System.Windows.Threading;
using Xmouse.App.Services;
using Xmouse.Core.Actions;
using Xmouse.Core.Configuration;
using Xmouse.Core.Gestures;
using Xmouse.Core.Input;
using Xmouse.Core.Rules;
using Xmouse.Core.Telemetry;
using Xmouse.Native;

namespace Xmouse.App.Infrastructure;

public sealed class MouseFeatureCoordinator
{
    private const double MinimumPointDistance = 2.0;
    private const double MinimumPointDistanceSquared = MinimumPointDistance * MinimumPointDistance;
    private const int MaximumGesturePoints = 240;
    private readonly Dispatcher _dispatcher;
    private readonly AppLogger _logger;
    private readonly WindowInspector _windowInspector;
    private readonly ActionExecutor _actionExecutor;
    private readonly IGestureTrailOverlay _gestureTrailOverlay;
    private readonly ScrollOrbWindow _scrollOrbWindow;
    private readonly TextPopupWindow _textPopupWindow;
    private readonly InputSimulator _inputSimulator = new();
    private readonly List<GesturePoint> _rightButtonPoints = [];
    private AppSettings _settings = AppSettings.CreateDefault();
    private bool _isRightGestureActive;
    private bool _isOverlayFrameQueued;
    private bool _isGestureTrailVisible;
    private int _activeGestureSession;
    private int _gestureSessionCounter;
    private string _currentWindowSummary = "尚未捕获窗口信息。";
    private WindowSnapshot? _gestureStartWindow;
    private GesturePoint? _gestureStartPoint;

    public MouseFeatureCoordinator(
        Dispatcher dispatcher,
        AppLogger logger,
        WindowInspector windowInspector,
        ActionExecutor actionExecutor,
        IGestureTrailOverlay gestureTrailOverlay,
        ScrollOrbWindow scrollOrbWindow,
        TextPopupWindow textPopupWindow)
    {
        _dispatcher = dispatcher;
        _logger = logger;
        _windowInspector = windowInspector;
        _actionExecutor = actionExecutor;
        _gestureTrailOverlay = gestureTrailOverlay;
        _scrollOrbWindow = scrollOrbWindow;
        _textPopupWindow = textPopupWindow;
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
    }

    public bool HandleMouseEvent(MouseInputEvent input, AppSettings settings, out string currentWindowSummary)
    {
        _settings = settings;

        if (!settings.Features.GesturesEnabled)
        {
            if (_isRightGestureActive)
            {
                EndRightGesture(cancelled: true);
            }

            currentWindowSummary = _currentWindowSummary;
            return false;
        }

        var handled = HandleRightButtonGesture(input, settings);
        currentWindowSummary = _currentWindowSummary;
        return handled;
    }

    public void HideTransientUi()
    {
        RunOverlayAction(() =>
        {
            _gestureTrailOverlay.Reset();
            _scrollOrbWindow.CloseIfOpen();
            _textPopupWindow.CloseIfOpen();
        });
    }

    private bool HandleRightButtonGesture(MouseInputEvent input, AppSettings settings)
    {
        if (input.Kind == MouseEventKind.Down && input.Button == MouseButtonKind.Right)
        {
            var surfaceChain = _windowInspector.GetWindowChainAt(input.X, input.Y);
            if (IsBlockedSystemSurface(surfaceChain))
            {
                return false;
            }

            var snapshot = surfaceChain.Count > 0 ? surfaceChain[^1] : _windowInspector.GetForegroundWindowSnapshot();
            UpdateWindowSummary(snapshot);

            var ruleMatch = new AppRuleMatcher(settings).Match(snapshot?.ProcessName);
            if (ruleMatch.DisableGestures)
            {
                return false;
            }

            BeginRightGesture(input, snapshot);
            return true;
        }

        if (!_isRightGestureActive)
        {
            return false;
        }

        if (input.Kind == MouseEventKind.Move)
        {
            if (AddGesturePoint(input))
            {
                EnsureGestureTrailStarted(settings, input);
                UpdateGestureOverlay();
            }

            return false;
        }

        if (input.Kind == MouseEventKind.Up && input.Button == MouseButtonKind.Right)
        {
            AddGesturePoint(input);
            if (_isGestureTrailVisible)
            {
                UpdateGestureOverlay(force: true);
            }

            CompleteRightGesture(settings);
            return true;
        }

        return false;
    }

    private void BeginRightGesture(MouseInputEvent input, WindowSnapshot? snapshot)
    {
        _isRightGestureActive = true;
        _activeGestureSession = ++_gestureSessionCounter;
        _gestureStartWindow = snapshot;
        _gestureStartPoint = new GesturePoint(input.X, input.Y, input.TimestampMilliseconds);
        _isOverlayFrameQueued = false;
        _isGestureTrailVisible = false;
        _rightButtonPoints.Clear();
        AddGesturePoint(input, force: true);

        var session = _activeGestureSession;
        RunOverlayAction(() =>
        {
            if (_isRightGestureActive && _activeGestureSession == session && !_isGestureTrailVisible)
            {
                _gestureTrailOverlay.Reset();
            }
        });
    }

    private void CompleteRightGesture(AppSettings settings)
    {
        var recognizer = new GestureRecognizer(settings.Gestures);
        var result = recognizer.Recognize(_rightButtonPoints);
        var action = result.IsGesture
            ? settings.Gestures.Bindings.FirstOrDefault(binding =>
                binding.Enabled &&
                string.Equals(binding.Pattern, result.Pattern, StringComparison.OrdinalIgnoreCase))?.Action
            : null;

        var context = new ActionContext(
            ActiveProcess: _gestureStartWindow?.ProcessName,
            ActiveWindowTitle: _gestureStartWindow?.Title,
            Gesture: result.Pattern,
            Trigger: "RightGesture");

        _logger.Info($"Right gesture completed: pattern={result.Pattern}, distance={result.TotalDistance:0.0}, action={action?.Name ?? "none"}");
        EndRightGesture(cancelled: false);

        if (action is not null)
        {
            _ = Task.Run(async () => await _actionExecutor.ExecuteAsync(action, context).ConfigureAwait(false));
            return;
        }

        // If the user only did a normal right click, replay it so context menus still work.
        if (!result.IsGesture)
        {
            _ = Task.Run(() =>
            {
                try
                {
                    _inputSimulator.SendRightClick();
                }
                catch (Exception exception)
                {
                    _logger.Error(exception, "Failed to replay right click");
                }
            });
        }
    }

    private void EndRightGesture(bool cancelled)
    {
        _isRightGestureActive = false;
        var endedSession = _activeGestureSession;
        _activeGestureSession = 0;
        _isOverlayFrameQueued = false;
        var hadVisibleTrail = _isGestureTrailVisible;
        _isGestureTrailVisible = false;
        _gestureStartWindow = null;
        _gestureStartPoint = null;
        _rightButtonPoints.Clear();
        if (hadVisibleTrail)
        {
            RunOverlayAction(() =>
            {
                if (_activeGestureSession == 0 || _activeGestureSession == endedSession)
                {
                    _gestureTrailOverlay.Reset();
                }
            });
        }

        if (cancelled)
        {
            _logger.Info("Right gesture cancelled.");
        }
    }

    private bool AddGesturePoint(MouseInputEvent input, bool force = false)
    {
        if (!force && _rightButtonPoints.Count > 0)
        {
            var last = _rightButtonPoints[^1];
            var dx = input.X - last.X;
            var dy = input.Y - last.Y;
            if (dx * dx + dy * dy < MinimumPointDistanceSquared)
            {
                return false;
            }
        }

        _rightButtonPoints.Add(new GesturePoint(input.X, input.Y, input.TimestampMilliseconds));
        if (_rightButtonPoints.Count > MaximumGesturePoints)
        {
            _rightButtonPoints.RemoveAt(0);
        }

        return true;
    }

    private void UpdateGestureOverlay(bool force = false)
    {
        if (!_isGestureTrailVisible)
        {
            return;
        }

        var session = _activeGestureSession;
        var points = _rightButtonPoints.ToList();

        if (_dispatcher.CheckAccess())
        {
            if (_isRightGestureActive && _activeGestureSession == session)
            {
                _gestureTrailOverlay.UpdateTrail(points, string.Empty);
            }

            return;
        }

        if (!force && _isOverlayFrameQueued)
        {
            return;
        }

        _isOverlayFrameQueued = true;

        _dispatcher.InvokeAsync(() =>
        {
            _isOverlayFrameQueued = false;
            if (_isRightGestureActive && _activeGestureSession == session)
            {
                _gestureTrailOverlay.UpdateTrail(points, string.Empty);
            }
        }, DispatcherPriority.Send);
    }

    private void EnsureGestureTrailStarted(AppSettings settings, MouseInputEvent input)
    {
        if (_isGestureTrailVisible || !settings.Gestures.ShowTrail || _gestureStartPoint is null)
        {
            return;
        }

        var startPoint = _gestureStartPoint.Value;
        var dx = input.X - startPoint.X;
        var dy = input.Y - startPoint.Y;
        var activationDistance = Math.Max(settings.Gestures.TrailActivationDistancePixels, MinimumPointDistance);
        if (dx * dx + dy * dy < activationDistance * activationDistance)
        {
            return;
        }

        var session = _activeGestureSession;
        _isGestureTrailVisible = true;
        RunOverlayAction(() =>
        {
            if (_isRightGestureActive && _activeGestureSession == session)
            {
                _gestureTrailOverlay.ShowOverlay(startPoint);
            }
        });
    }

    private void RunOverlayAction(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
            return;
        }

        _dispatcher.InvokeAsync(action, DispatcherPriority.Send);
    }

    private void UpdateWindowSummary(WindowSnapshot? snapshot)
    {
        _currentWindowSummary = snapshot is null
            ? "当前前台窗口：未知"
            : $"当前前台窗口：{snapshot.ProcessName} | {snapshot.Title}";
    }

    private static bool IsBlockedSystemSurface(IReadOnlyList<WindowSnapshot> snapshots)
    {
        if (snapshots.Count == 0)
        {
            return false;
        }

        foreach (var snapshot in snapshots)
        {
            if (IsBlockedSystemSurface(snapshot))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBlockedSystemSurface(WindowSnapshot snapshot)
    {
        var className = snapshot.ClassName;
        var processName = snapshot.ProcessName;
        var title = snapshot.Title;

        if (string.IsNullOrWhiteSpace(className) && string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        if (className.Equals("Shell_TrayWnd", StringComparison.OrdinalIgnoreCase)
            || className.Equals("Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase)
            || className.Equals("NotifyIconOverflowWindow", StringComparison.OrdinalIgnoreCase)
            || className.Equals("NotifyIconOverflowWindowClass", StringComparison.OrdinalIgnoreCase)
            || className.Equals("DV2ControlHost", StringComparison.OrdinalIgnoreCase)
            || className.Equals("MSTaskSwWClass", StringComparison.OrdinalIgnoreCase)
            || className.Equals("MSTaskListWClass", StringComparison.OrdinalIgnoreCase)
            || className.Equals("Shell_NotifyIconOverflowWindow", StringComparison.OrdinalIgnoreCase)
            || className.Equals("TopLevelWindowForOverflowXamlIsland", StringComparison.OrdinalIgnoreCase)
            || className.Equals("XamlExplorerHostIslandWindow", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var isShellProcess = processName.Equals("explorer", StringComparison.OrdinalIgnoreCase)
            || processName.Equals("ShellExperienceHost", StringComparison.OrdinalIgnoreCase)
            || processName.Equals("StartMenuExperienceHost", StringComparison.OrdinalIgnoreCase)
            || processName.Equals("SearchHost", StringComparison.OrdinalIgnoreCase);

        if (!isShellProcess)
        {
            return false;
        }

        return className.Contains("Tray", StringComparison.OrdinalIgnoreCase)
            || className.Contains("TaskList", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Taskbar", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Notify", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Overflow", StringComparison.OrdinalIgnoreCase)
            || className.Contains("Shell", StringComparison.OrdinalIgnoreCase)
            || className.Contains("DesktopWindowContentBridge", StringComparison.OrdinalIgnoreCase)
            || title.Contains("Overflow", StringComparison.OrdinalIgnoreCase)
            || title.Contains("Notification", StringComparison.OrdinalIgnoreCase)
            || title.Contains("通知", StringComparison.OrdinalIgnoreCase);
    }
}
