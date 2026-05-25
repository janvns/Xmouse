namespace Xmouse.Core.Actions;

public sealed record ActionContext(
    string? SelectedText = null,
    string? ActiveProcess = null,
    string? ActiveWindowTitle = null,
    string? Gesture = null,
    string? Trigger = null);
