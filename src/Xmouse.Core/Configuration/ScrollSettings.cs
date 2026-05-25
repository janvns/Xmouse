namespace Xmouse.Core.Configuration;

public sealed class ScrollSettings
{
    public int DeadZonePixels { get; set; } = 18;

    public double SpeedMultiplier { get; set; } = 1.0;

    public double Acceleration { get; set; } = 1.15;

    public int MaxWheelTicksPerFrame { get; set; } = 4;

    public bool HorizontalScrollEnabled { get; set; } = true;

    public bool ReverseVertical { get; set; }

    public bool ReverseHorizontal { get; set; }

    public int MiddleButtonLongPressMilliseconds { get; set; } = 220;
}
