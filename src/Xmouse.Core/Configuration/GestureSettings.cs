namespace Xmouse.Core.Configuration;

public sealed class GestureSettings
{
    public int MinimumDistancePixels { get; set; } = 24;

    public int SegmentDistancePixels { get; set; } = 12;

    public int TrailActivationDistancePixels { get; set; } = 10;

    public double DirectionSnapDegrees { get; set; } = 28;

    public bool ShowTrail { get; set; } = true;

    public List<GestureBinding> Bindings { get; set; } = [];
}
