using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.DXGI;
using Vortice.Mathematics;
using Xmouse.Core.Gestures;
using Xmouse.Native;

namespace Xmouse.App.Infrastructure;

public sealed class Win32GestureTrailOverlay : Form, IGestureTrailOverlay
{
    private const int TransparentColorKey = 0x000000;
    private const int LayerPaddingPixels = 72;
    private const int MinimumLayerWidthPixels = 760;
    private const int MinimumLayerHeightPixels = 520;
    private readonly List<Vector2> _screenPoints = [];
    private ID2D1Factory? _factory;
    private ID2D1HwndRenderTarget? _renderTarget;
    private ID2D1StrokeStyle? _roundStrokeStyle;
    private ID2D1SolidColorBrush? _shadowBrush;
    private ID2D1SolidColorBrush? _closeShadowBrush;
    private ID2D1SolidColorBrush? _borderBrush;
    private ID2D1SolidColorBrush? _bodyBrush;
    private ID2D1SolidColorBrush? _innerBrush;

    public Win32GestureTrailOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = System.Drawing.Color.Black;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var createParams = base.CreateParams;
            createParams.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW
                | NativeMethods.WS_EX_NOACTIVATE
                | NativeMethods.WS_EX_TRANSPARENT
                | NativeMethods.WS_EX_LAYERED;
            return createParams;
        }
    }

    public void ShowOverlay(GesturePoint anchor)
    {
        _screenPoints.Clear();
        _screenPoints.Add(ToScreenPoint(anchor));
        EnsureLayerBounds();
        Render();

        if (!Visible)
        {
            Show();
        }
    }

    public void UpdateTrail(IReadOnlyList<GesturePoint> points, string pattern)
    {
        if (points.Count == 0)
        {
            Reset();
            return;
        }

        _screenPoints.Clear();
        foreach (var point in points)
        {
            _screenPoints.Add(ToScreenPoint(point));
        }

        EnsureLayerBounds();
        Render();
    }

    public void Reset()
    {
        _screenPoints.Clear();
        Clear();
        Hide();
    }

    public void CloseIfOpen()
    {
        _screenPoints.Clear();
        Clear();
        Hide();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SetLayeredWindowAttributes(Handle, TransparentColorKey, 255, LayeredWindowAttributeFlags.ColorKey);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Direct2D owns painting for this transparent overlay.
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Direct2D owns painting for this transparent overlay.
    }

    protected override void WndProc(ref Message m)
    {
        const int wmNcHitTest = 0x0084;
        const int htTransparent = -1;

        if (m.Msg == wmNcHitTest)
        {
            m.Result = htTransparent;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        ReleaseRenderResources();
        _roundStrokeStyle?.Dispose();
        _factory?.Dispose();
        base.Dispose(disposing);
    }

    private static Vector2 ToScreenPoint(GesturePoint point)
    {
        return new Vector2((float)point.X, (float)point.Y);
    }

    private Vector2 ToLocal(Vector2 point)
    {
        return new Vector2(point.X - Left, point.Y - Top);
    }

    private void Render()
    {
        EnsureRenderTarget();
        if (_renderTarget is null)
        {
            return;
        }

        _renderTarget.BeginDraw();
        _renderTarget.Clear(new Color4(0f, 0f, 0f, 1f));

        if (_screenPoints.Count > 0)
        {
            var localPoints = _screenPoints.Select(ToLocal).ToList();
            using var geometry = BuildGeometry(localPoints);
            DrawTrail(geometry);
        }

        _renderTarget.EndDraw();
    }

    private void Clear()
    {
        EnsureRenderTarget();
        if (_renderTarget is null)
        {
            return;
        }

        _renderTarget.BeginDraw();
        _renderTarget.Clear(new Color4(0f, 0f, 0f, 1f));
        _renderTarget.EndDraw();
    }

    private void DrawTrail(ID2D1PathGeometry geometry)
    {
        if (_renderTarget is null
            || _roundStrokeStyle is null
            || _shadowBrush is null
            || _closeShadowBrush is null
            || _borderBrush is null
            || _bodyBrush is null
            || _innerBrush is null)
        {
            return;
        }

        _renderTarget.Transform = Matrix3x2.CreateTranslation(0f, 2.2f);
        _renderTarget.DrawGeometry(geometry, _shadowBrush, 14.8f, _roundStrokeStyle);

        _renderTarget.Transform = Matrix3x2.Identity;
        _renderTarget.DrawGeometry(geometry, _closeShadowBrush, 10.4f, _roundStrokeStyle);

        _renderTarget.DrawGeometry(geometry, _borderBrush, 8.2f, _roundStrokeStyle);
        _renderTarget.DrawGeometry(geometry, _bodyBrush, 5.25f, _roundStrokeStyle);
        _renderTarget.DrawGeometry(geometry, _innerBrush, 1.15f, _roundStrokeStyle);
    }

    private ID2D1PathGeometry BuildGeometry(IReadOnlyList<Vector2> points)
    {
        EnsureFactory();
        if (_factory is null)
        {
            throw new InvalidOperationException("Direct2D factory was not created.");
        }

        var geometry = _factory.CreatePathGeometry();
        using var sink = geometry.Open();

        sink.BeginFigure(points[0], FigureBegin.Hollow);
        if (points.Count == 1)
        {
            sink.AddLine(points[0] + new Vector2(0.01f, 0.01f));
        }
        else if (points.Count == 2)
        {
            sink.AddLine(points[1]);
        }
        else
        {
            var simplified = SmoothPoints(SimplifyPoints(points));
            for (var i = 0; i < simplified.Count - 1; i++)
            {
                var p0 = i == 0 ? simplified[i] : simplified[i - 1];
                var p1 = simplified[i];
                var p2 = simplified[i + 1];
                var p3 = i + 2 < simplified.Count ? simplified[i + 2] : p2;
                var control1 = p1 + (p2 - p0) / 6f;
                var control2 = p2 - (p3 - p1) / 6f;
                sink.AddBezier(new BezierSegment(control1, control2, p2));
            }
        }

        sink.EndFigure(FigureEnd.Open);
        sink.Close();
        return geometry;
    }

    private void EnsureLayerBounds()
    {
        if (_screenPoints.Count == 0)
        {
            return;
        }

        var tightBounds = CalculateTightBounds(_screenPoints);
        var lastPoint = _screenPoints[^1];
        var screen = Screen.FromPoint(new System.Drawing.Point((int)lastPoint.X, (int)lastPoint.Y));
        tightBounds = KeepInside(tightBounds, screen.WorkingArea);
        if (!Bounds.IsEmpty && Bounds.Contains(tightBounds))
        {
            return;
        }

        var desiredBounds = CalculateLayerBounds(_screenPoints);
        if (Bounds == desiredBounds)
        {
            return;
        }

        Bounds = desiredBounds;
        ResizeRenderTarget();
    }

    private void EnsureFactory()
    {
        if (_factory is not null)
        {
            return;
        }

        _factory = D2D1.D2D1CreateFactory<ID2D1Factory>(FactoryType.SingleThreaded);
        _roundStrokeStyle = _factory.CreateStrokeStyle(new StrokeStyleProperties
        {
            StartCap = CapStyle.Round,
            EndCap = CapStyle.Round,
            DashCap = CapStyle.Round,
            LineJoin = LineJoin.Round
        });
    }

    private void EnsureRenderTarget()
    {
        _ = Handle;
        EnsureFactory();
        if (_factory is null)
        {
            return;
        }

        if (_renderTarget is not null)
        {
            return;
        }

        var renderTargetProperties = new RenderTargetProperties(
            RenderTargetType.Hardware,
            new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied),
            96,
            96,
            RenderTargetUsage.None,
            FeatureLevel.Default);
        var hwndProperties = new HwndRenderTargetProperties
        {
            Hwnd = Handle,
            PixelSize = new SizeI(Math.Max(1, Width), Math.Max(1, Height)),
            PresentOptions = PresentOptions.Immediately
        };

        _renderTarget = _factory.CreateHwndRenderTarget(renderTargetProperties, hwndProperties);
        _shadowBrush = _renderTarget.CreateSolidColorBrush(new Color4(0.04f, 0.03f, 0.025f, 0.26f));
        _closeShadowBrush = _renderTarget.CreateSolidColorBrush(new Color4(1f, 0.34f, 0.02f, 0.34f));
        _borderBrush = _renderTarget.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 0.98f));
        _bodyBrush = _renderTarget.CreateSolidColorBrush(new Color4(1f, 0.31f, 0.02f, 1f));
        _innerBrush = _renderTarget.CreateSolidColorBrush(new Color4(1f, 0.78f, 0.42f, 0.72f));
    }

    private void ResizeRenderTarget()
    {
        if (_renderTarget is not null)
        {
            _renderTarget.Resize(new SizeI(Math.Max(1, Width), Math.Max(1, Height)));
        }
    }

    private void ReleaseRenderResources()
    {
        _innerBrush?.Dispose();
        _bodyBrush?.Dispose();
        _borderBrush?.Dispose();
        _closeShadowBrush?.Dispose();
        _shadowBrush?.Dispose();
        _renderTarget?.Dispose();
        _innerBrush = null;
        _bodyBrush = null;
        _borderBrush = null;
        _closeShadowBrush = null;
        _shadowBrush = null;
        _renderTarget = null;
    }

    private static System.Drawing.Rectangle CalculateLayerBounds(IReadOnlyList<Vector2> points)
    {
        var bounds = CalculateTightBounds(points);
        var left = bounds.Left;
        var top = bounds.Top;
        var width = bounds.Width;
        var height = bounds.Height;

        if (width < MinimumLayerWidthPixels)
        {
            var extra = MinimumLayerWidthPixels - width;
            left -= extra / 2;
            width = MinimumLayerWidthPixels;
        }

        if (height < MinimumLayerHeightPixels)
        {
            var extra = MinimumLayerHeightPixels - height;
            top -= extra / 2;
            height = MinimumLayerHeightPixels;
        }

        var lastPoint = points[^1];
        var screen = Screen.FromPoint(new System.Drawing.Point((int)lastPoint.X, (int)lastPoint.Y));
        return KeepInside(new System.Drawing.Rectangle(left, top, width, height), screen.WorkingArea);
    }

    private static System.Drawing.Rectangle CalculateTightBounds(IReadOnlyList<Vector2> points)
    {
        var minX = points[0].X;
        var maxX = points[0].X;
        var minY = points[0].Y;
        var maxY = points[0].Y;

        for (var i = 1; i < points.Count; i++)
        {
            var point = points[i];
            minX = Math.Min(minX, point.X);
            maxX = Math.Max(maxX, point.X);
            minY = Math.Min(minY, point.Y);
            maxY = Math.Max(maxY, point.Y);
        }

        var left = (int)Math.Floor(minX) - LayerPaddingPixels;
        var top = (int)Math.Floor(minY) - LayerPaddingPixels;
        var right = (int)Math.Ceiling(maxX) + LayerPaddingPixels;
        var bottom = (int)Math.Ceiling(maxY) + LayerPaddingPixels;

        return System.Drawing.Rectangle.FromLTRB(left, top, right, bottom);
    }

    private static System.Drawing.Rectangle KeepInside(System.Drawing.Rectangle bounds, System.Drawing.Rectangle container)
    {
        if (container.IsEmpty)
        {
            return bounds;
        }

        if (bounds.Width > container.Width)
        {
            bounds.Width = container.Width;
        }

        if (bounds.Height > container.Height)
        {
            bounds.Height = container.Height;
        }

        if (bounds.Left < container.Left)
        {
            bounds.X = container.Left;
        }

        if (bounds.Top < container.Top)
        {
            bounds.Y = container.Top;
        }

        if (bounds.Right > container.Right)
        {
            bounds.X = container.Right - bounds.Width;
        }

        if (bounds.Bottom > container.Bottom)
        {
            bounds.Y = container.Bottom - bounds.Height;
        }

        return bounds;
    }

    private static List<Vector2> SimplifyPoints(IReadOnlyList<Vector2> points)
    {
        if (points.Count <= 2)
        {
            return points.ToList();
        }

        var simplified = new List<Vector2> { points[0] };
        var last = points[0];
        for (var i = 1; i < points.Count - 1; i++)
        {
            var point = points[i];
            var delta = point - last;
            if (delta.LengthSquared() >= 4f)
            {
                simplified.Add(point);
                last = point;
            }
        }

        simplified.Add(points[^1]);
        return simplified;
    }

    private static List<Vector2> SmoothPoints(IReadOnlyList<Vector2> points)
    {
        if (points.Count <= 3)
        {
            return points.ToList();
        }

        var smoothed = new List<Vector2>(points.Count) { points[0] };
        for (var i = 1; i < points.Count - 1; i++)
        {
            var point = points[i - 1] * 0.18f + points[i] * 0.64f + points[i + 1] * 0.18f;
            smoothed.Add(point);
        }

        smoothed.Add(points[^1]);
        return smoothed;
    }

    [Flags]
    private enum LayeredWindowAttributeFlags : uint
    {
        ColorKey = 0x00000001
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetLayeredWindowAttributes(
        nint hwnd,
        int colorKey,
        byte alpha,
        LayeredWindowAttributeFlags flags);
}
