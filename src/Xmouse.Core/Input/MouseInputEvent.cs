namespace Xmouse.Core.Input;

public sealed class MouseInputEvent
{
    public MouseEventKind Kind { get; init; }

    public MouseButtonKind Button { get; init; }

    public int X { get; init; }

    public int Y { get; init; }

    public int Delta { get; init; }

    public long TimestampMilliseconds { get; init; }
}
