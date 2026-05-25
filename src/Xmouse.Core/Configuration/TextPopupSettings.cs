namespace Xmouse.Core.Configuration;

public sealed class TextPopupSettings
{
    public int MinimumSelectionPixels { get; set; } = 12;

    public int PopupDelayMilliseconds { get; set; } = 120;

    public bool UseClipboardFallback { get; set; } = true;

    public List<TextPopupAction> Actions { get; set; } = [];
}
