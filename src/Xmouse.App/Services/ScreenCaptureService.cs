using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Xmouse.Core.Geometry;

namespace Xmouse.App.Services;

public sealed class ScreenCaptureService
{
    public Bitmap Capture(ScreenRegion region)
    {
        var bounds = region.ToPixelRegion();
        if (bounds.IsEmpty)
        {
            throw new ArgumentException("Screen capture region must not be empty.", nameof(region));
        }

        var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(
            sourceX: bounds.Left,
            sourceY: bounds.Top,
            destinationX: 0,
            destinationY: 0,
            blockRegionSize: new Size(bounds.Width, bounds.Height),
            copyPixelOperation: CopyPixelOperation.SourceCopy);

        return bitmap;
    }

    public void SavePng(ScreenRegion region, string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var bitmap = Capture(region);
        bitmap.Save(path, ImageFormat.Png);
    }
}
