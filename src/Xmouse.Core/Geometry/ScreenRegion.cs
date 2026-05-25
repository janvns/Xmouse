namespace Xmouse.Core.Geometry;

public readonly record struct ScreenRegion(double Left, double Top, double Right, double Bottom)
{
    public double Width => Math.Max(0, Right - Left);

    public double Height => Math.Max(0, Bottom - Top);

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public static ScreenRegion FromPoints(double startX, double startY, double endX, double endY)
    {
        return new ScreenRegion(
            Math.Min(startX, endX),
            Math.Min(startY, endY),
            Math.Max(startX, endX),
            Math.Max(startY, endY));
    }

    public ScreenRegion Inflate(double pixels)
    {
        return new ScreenRegion(Left - pixels, Top - pixels, Right + pixels, Bottom + pixels);
    }

    public ScreenPixelRegion ToPixelRegion()
    {
        var left = (int)Math.Floor(Left);
        var top = (int)Math.Floor(Top);
        var right = (int)Math.Ceiling(Right);
        var bottom = (int)Math.Ceiling(Bottom);

        return new ScreenPixelRegion(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }
}

public readonly record struct ScreenPixelRegion(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;

    public int Bottom => Top + Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;
}
