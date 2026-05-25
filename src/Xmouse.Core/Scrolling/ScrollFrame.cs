namespace Xmouse.Core.Scrolling;

public sealed record ScrollFrame(int HorizontalDelta, int VerticalDelta, bool ShouldScroll)
{
    public static ScrollFrame Empty { get; } = new(0, 0, false);
}
