using Xmouse.Core.Configuration;

namespace Xmouse.Core.Scrolling;

public sealed class ScrollCalculator
{
    private readonly ScrollSettings _settings;

    public ScrollCalculator(ScrollSettings settings)
    {
        _settings = settings;
    }

    public ScrollFrame Calculate(double anchorX, double anchorY, double currentX, double currentY)
    {
        var dx = currentX - anchorX;
        var dy = currentY - anchorY;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance <= _settings.DeadZonePixels)
        {
            return ScrollFrame.Empty;
        }

        var intensity = Math.Pow((distance - _settings.DeadZonePixels) / 48d, _settings.Acceleration) * _settings.SpeedMultiplier;
        var ticks = Math.Clamp((int)Math.Round(intensity), 1, _settings.MaxWheelTicksPerFrame);

        var vertical = Math.Abs(dy) >= Math.Abs(dx) || !_settings.HorizontalScrollEnabled;
        if (vertical)
        {
            var sign = dy > 0 ? -1 : 1;
            if (_settings.ReverseVertical)
            {
                sign *= -1;
            }

            return new ScrollFrame(0, sign * ticks * 120, true);
        }

        var horizontalSign = dx > 0 ? 1 : -1;
        if (_settings.ReverseHorizontal)
        {
            horizontalSign *= -1;
        }

        return new ScrollFrame(horizontalSign * ticks * 120, 0, true);
    }
}
