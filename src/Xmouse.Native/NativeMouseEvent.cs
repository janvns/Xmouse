using Xmouse.Core.Input;

namespace Xmouse.Native;

public sealed class NativeMouseEvent
{
    public MouseInputEvent Input { get; init; } = new();

    public bool Handled { get; set; }
}
