using Xmouse.Core.Configuration;

namespace Xmouse.Core.Gestures;

public sealed class GestureRecognizer
{
    private readonly GestureSettings _settings;

    public GestureRecognizer(GestureSettings settings)
    {
        _settings = settings;
    }

    public GestureRecognitionResult Recognize(IReadOnlyList<GesturePoint> points)
    {
        if (points.Count < 2)
        {
            return GestureRecognitionResult.Empty;
        }

        var totalDistance = 0d;
        var directions = new List<GestureDirection>();
        var anchor = points[0];

        for (var i = 1; i < points.Count; i++)
        {
            var current = points[i];
            var dx = current.X - anchor.X;
            var dy = current.Y - anchor.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            totalDistance += Distance(points[i - 1], current);

            if (distance < _settings.SegmentDistancePixels)
            {
                continue;
            }

            var direction = ResolveDirection(dx, dy);
            if (direction != GestureDirection.None && (directions.Count == 0 || directions[^1] != direction))
            {
                directions.Add(direction);
            }

            anchor = current;
        }

        if (totalDistance < _settings.MinimumDistancePixels || directions.Count == 0)
        {
            return new GestureRecognitionResult(string.Empty, totalDistance, false, directions);
        }

        var pattern = string.Concat(directions.Select(ToPatternToken));
        return new GestureRecognitionResult(pattern, totalDistance, true, directions);
    }

    private GestureDirection ResolveDirection(double dx, double dy)
    {
        var angle = Math.Atan2(-dy, dx) * 180 / Math.PI;
        if (angle < 0)
        {
            angle += 360;
        }

        return angle switch
        {
            >= 337.5 or < 22.5 => GestureDirection.Right,
            >= 22.5 and < 67.5 => GestureDirection.UpRight,
            >= 67.5 and < 112.5 => GestureDirection.Up,
            >= 112.5 and < 157.5 => GestureDirection.UpLeft,
            >= 157.5 and < 202.5 => GestureDirection.Left,
            >= 202.5 and < 247.5 => GestureDirection.DownLeft,
            >= 247.5 and < 292.5 => GestureDirection.Down,
            >= 292.5 and < 337.5 => GestureDirection.DownRight,
            _ => GestureDirection.None
        };
    }

    private static double Distance(GesturePoint a, GesturePoint b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static string ToPatternToken(GestureDirection direction)
    {
        return direction switch
        {
            GestureDirection.Left => "L",
            GestureDirection.Right => "R",
            GestureDirection.Up => "U",
            GestureDirection.Down => "D",
            GestureDirection.UpLeft => "UL",
            GestureDirection.UpRight => "UR",
            GestureDirection.DownLeft => "DL",
            GestureDirection.DownRight => "DR",
            _ => string.Empty
        };
    }
}
