using System.Windows;
using System.Windows.Media;
using Xmouse.Core.Gestures;

using WpfPoint = System.Windows.Point;

namespace Xmouse.App.Infrastructure;

public partial class GestureOverlayWindow : Window, IGestureTrailOverlay
{
    public GestureOverlayWindow()
    {
        InitializeComponent();
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Topmost = true;
        ShowActivated = false;
        Focusable = false;
        Visibility = Visibility.Hidden;
        WindowStyleHelper.MakeClickThrough(this);
        ResetToPrimaryWorkArea();
    }

    public void ShowOverlay(GesturePoint anchor)
    {
        var screenAnchor = ToWpfPoint(anchor);
        ResetToWorkArea(screenAnchor);
        ClearVisuals();

        if (!IsVisible)
        {
            Opacity = 0;
            Show();
        }

        var localAnchor = ToLocal(screenAnchor);
        ApplyGeometry([localAnchor]);
        System.Windows.Controls.Canvas.SetLeft(AnchorGlow, localAnchor.X - 7);
        System.Windows.Controls.Canvas.SetTop(AnchorGlow, localAnchor.Y - 7);
        System.Windows.Controls.Canvas.SetLeft(PatternPill, localAnchor.X + 16);
        System.Windows.Controls.Canvas.SetTop(PatternPill, localAnchor.Y + 16);
        PatternPill.Visibility = Visibility.Collapsed;
        Opacity = 0.98;
    }

    public void UpdateTrail(IReadOnlyList<GesturePoint> points, string pattern)
    {
        var localPoints = points.Select(ToWpfPoint).Select(ToLocal).ToList();
        ApplyGeometry(localPoints);
        if (string.IsNullOrWhiteSpace(pattern))
        {
            PatternPill.Visibility = Visibility.Collapsed;
            PatternLabel.Text = string.Empty;
        }
        else
        {
            PatternPill.Visibility = Visibility.Visible;
            PatternLabel.Text = pattern;
            if (localPoints.Count > 0)
            {
                var last = localPoints[^1];
                System.Windows.Controls.Canvas.SetLeft(PatternPill, last.X + 16);
                System.Windows.Controls.Canvas.SetTop(PatternPill, last.Y + 16);
            }
        }
    }

    public void CloseIfOpen()
    {
        if (IsVisible)
        {
            Dispatcher.Invoke(Hide);
        }
    }

    public void Reset()
    {
        Opacity = 0;
        ClearVisuals();
        Hide();
    }

    private void ResetToPrimaryWorkArea()
    {
        ApplyDeviceBounds(System.Windows.Forms.Screen.PrimaryScreen?.WorkingArea ?? System.Drawing.Rectangle.Empty);
    }

    private void ResetToWorkArea(WpfPoint anchor)
    {
        var screen = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)anchor.X, (int)anchor.Y));
        ApplyDeviceBounds(screen.WorkingArea);
    }

    private void ApplyDeviceBounds(System.Drawing.Rectangle bounds)
    {
        if (bounds.IsEmpty)
        {
            Left = SystemParameters.WorkArea.Left;
            Top = SystemParameters.WorkArea.Top;
            Width = SystemParameters.WorkArea.Width;
            Height = SystemParameters.WorkArea.Height;
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        Left = bounds.Left / dpi.DpiScaleX;
        Top = bounds.Top / dpi.DpiScaleY;
        Width = bounds.Width / dpi.DpiScaleX;
        Height = bounds.Height / dpi.DpiScaleY;
    }

    private WpfPoint ToLocal(WpfPoint screenPoint)
    {
        try
        {
            // Mouse hooks report physical screen pixels; WPF draws in device-independent pixels.
            return PointFromScreen(screenPoint);
        }
        catch
        {
            return new WpfPoint(screenPoint.X - Left, screenPoint.Y - Top);
        }
    }

    private static WpfPoint ToWpfPoint(GesturePoint point)
    {
        return new WpfPoint(point.X, point.Y);
    }

    private void ApplyGeometry(IReadOnlyList<WpfPoint> points)
    {
        var geometry = BuildSmoothGeometry(points);
        TrailShadow.Data = geometry;
        TrailGlow.Data = geometry;
        TrailBorder.Data = geometry;
        TrailLine.Data = geometry;
    }

    private void ClearVisuals()
    {
        TrailShadow.Data = Geometry.Empty;
        TrailGlow.Data = Geometry.Empty;
        TrailBorder.Data = Geometry.Empty;
        TrailLine.Data = Geometry.Empty;
        PatternPill.Visibility = Visibility.Collapsed;
        PatternLabel.Text = string.Empty;
    }

    private static Geometry BuildSmoothGeometry(IReadOnlyList<WpfPoint> points)
    {
        if (points.Count == 0)
        {
            return Geometry.Empty;
        }

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(points[0], isFilled: false, isClosed: false);

            if (points.Count == 1)
            {
            }
            else if (points.Count == 2)
            {
                context.LineTo(points[^1], isStroked: true, isSmoothJoin: true);
            }
            else
            {
                for (var i = 0; i < points.Count - 1; i++)
                {
                    var p0 = i == 0 ? points[i] : points[i - 1];
                    var p1 = points[i];
                    var p2 = points[i + 1];
                    var p3 = i + 2 < points.Count ? points[i + 2] : p2;

                    var control1 = new WpfPoint(
                        p1.X + (p2.X - p0.X) / 6,
                        p1.Y + (p2.Y - p0.Y) / 6);
                    var control2 = new WpfPoint(
                        p2.X - (p3.X - p1.X) / 6,
                        p2.Y - (p3.Y - p1.Y) / 6);

                    context.BezierTo(control1, control2, p2, isStroked: true, isSmoothJoin: true);
                }
            }
        }

        geometry.Freeze();
        return geometry;
    }
}
