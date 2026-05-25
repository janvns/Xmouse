using System.Globalization;
using System.Text;
using System.Windows;
using Xmouse.App.Infrastructure;
using Xmouse.Core.Actions;
using Xmouse.Core.Configuration;
using Xmouse.Native;

namespace Xmouse.App;

public partial class MainWindow : Window
{
    private readonly XmouseHost _host;

    public MainWindow(XmouseHost host)
    {
        _host = host;
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplySettingsToUi(_host.Settings);
        RefreshRuntimeStatus();
        _host.AttachMainWindow(this);
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_host.IsShuttingDown)
        {
            e.Cancel = true;
            Hide();
        }
    }

    public void RefreshRuntimeStatus()
    {
        HeaderTitleTextBlock.Text = "Xmouse";
        HeaderSubtitleTextBlock.Text = "Windows 11 鼠标增强工具，聚焦手势、滚动、文本动作和高级交互。";
        HookStateTextBlock.Text = _host.IsHookRunning ? "钩子状态：运行中" : "钩子状态：已暂停";
        CurrentWindowTextBlock.Text = _host.CurrentWindowSummary;
        SettingsPathTextBlock.Text = $"设置文件：{_host.Paths.SettingsFile}";
        LogPathTextBlock.Text = $"日志目录：{_host.Paths.LogsDirectory}";
        SideButtonsTextBlock.Text = _host.DescribeSideButtonActions();
        GestureBindingsListBox.ItemsSource = _host.DescribeGestureBindings();
        TextPopupActionsListBox.ItemsSource = _host.DescribeTextPopupActions();
        AppRulesListBox.ItemsSource = _host.DescribeAppRules();
        LogPreviewTextBox.Text = _host.GetRecentLogPreview();
    }

    public void ApplySettingsToUi(AppSettings settings)
    {
        GesturesEnabledCheckBox.IsChecked = settings.Features.GesturesEnabled;
        GlobalScrollEnabledCheckBox.IsChecked = settings.Features.GlobalScrollEnabled;
        MiddleMoveEnabledCheckBox.IsChecked = settings.Features.MiddleButtonWindowMoveEnabled;
        TextPopupEnabledCheckBox.IsChecked = settings.Features.TextPopupEnabled;
        SideButtonsEnabledCheckBox.IsChecked = settings.Features.SideButtonsEnabled;
        StartWithWindowsCheckBox.IsChecked = settings.Features.StartWithWindows;

        GestureMinimumDistanceTextBox.Text = settings.Gestures.MinimumDistancePixels.ToString(CultureInfo.InvariantCulture);
        GestureSegmentDistanceTextBox.Text = settings.Gestures.SegmentDistancePixels.ToString(CultureInfo.InvariantCulture);
        ScrollDeadZoneTextBox.Text = settings.Scroll.DeadZonePixels.ToString(CultureInfo.InvariantCulture);
        ScrollSpeedTextBox.Text = settings.Scroll.SpeedMultiplier.ToString(CultureInfo.InvariantCulture);
        ScrollAccelerationTextBox.Text = settings.Scroll.Acceleration.ToString(CultureInfo.InvariantCulture);
        MiddleLongPressTextBox.Text = settings.Scroll.MiddleButtonLongPressMilliseconds.ToString(CultureInfo.InvariantCulture);
        PopupDelayTextBox.Text = settings.TextPopup.PopupDelayMilliseconds.ToString(CultureInfo.InvariantCulture);
        ThemeAccentTextBox.Text = settings.Theme.AccentColor;

        ThemeModeComboBox.SelectedIndex = string.Equals(settings.Theme.Mode, "Light", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
    }

    private void ReloadButton_Click(object sender, RoutedEventArgs e)
    {
        _host.ReloadSettings();
        ApplySettingsToUi(_host.Settings);
        RefreshRuntimeStatus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (TryReadSettingsFromUi(out var settings, out var error))
        {
            _host.UpdateSettings(settings);
            RefreshRuntimeStatus();
            System.Windows.MessageBox.Show(this, "设置已保存。", "Xmouse", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            System.Windows.MessageBox.Show(this, error, "Xmouse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ToggleHookButton_Click(object sender, RoutedEventArgs e)
    {
        if (_host.IsHookRunning)
        {
            _host.StopHook();
        }
        else
        {
            _host.StartHook();
        }

        RefreshRuntimeStatus();
    }

    private void OpenLogsButton_Click(object sender, RoutedEventArgs e)
    {
        _host.OpenLogsFolder();
    }

    private bool TryReadSettingsFromUi(out AppSettings settings, out string error)
    {
        settings = _host.Settings;
        error = string.Empty;

        if (!TryParseInt(GestureMinimumDistanceTextBox.Text, out var gestureMin) ||
            !TryParseInt(GestureSegmentDistanceTextBox.Text, out var gestureSegment) ||
            !TryParseInt(ScrollDeadZoneTextBox.Text, out var deadZone) ||
            !TryParseDouble(ScrollSpeedTextBox.Text, out var speed) ||
            !TryParseDouble(ScrollAccelerationTextBox.Text, out var acceleration) ||
            !TryParseInt(MiddleLongPressTextBox.Text, out var longPress) ||
            !TryParseInt(PopupDelayTextBox.Text, out var popupDelay))
        {
            error = "请输入有效的数字。";
            return false;
        }

        settings.Features.GesturesEnabled = GesturesEnabledCheckBox.IsChecked == true;
        settings.Features.GlobalScrollEnabled = GlobalScrollEnabledCheckBox.IsChecked == true;
        settings.Features.MiddleButtonWindowMoveEnabled = MiddleMoveEnabledCheckBox.IsChecked == true;
        settings.Features.TextPopupEnabled = TextPopupEnabledCheckBox.IsChecked == true;
        settings.Features.SideButtonsEnabled = SideButtonsEnabledCheckBox.IsChecked == true;
        settings.Features.StartWithWindows = StartWithWindowsCheckBox.IsChecked == true;

        settings.Gestures.MinimumDistancePixels = Math.Max(1, gestureMin);
        settings.Gestures.SegmentDistancePixels = Math.Max(1, gestureSegment);
        settings.Scroll.DeadZonePixels = Math.Max(0, deadZone);
        settings.Scroll.SpeedMultiplier = Math.Max(0.1, speed);
        settings.Scroll.Acceleration = Math.Max(0.5, acceleration);
        settings.Scroll.MiddleButtonLongPressMilliseconds = Math.Max(100, longPress);
        settings.TextPopup.PopupDelayMilliseconds = Math.Max(0, popupDelay);
        settings.Theme.AccentColor = ThemeAccentTextBox.Text.Trim();
        settings.Theme.Mode = ThemeModeComboBox.SelectedIndex == 1 ? "Light" : "Dark";

        return true;
    }

    private static bool TryParseInt(string text, out int value)
    {
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryParseDouble(string text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
