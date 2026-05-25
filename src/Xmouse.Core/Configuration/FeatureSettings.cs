namespace Xmouse.Core.Configuration;

public sealed class FeatureSettings
{
    public bool GesturesEnabled { get; set; } = true;

    public bool GlobalScrollEnabled { get; set; } = true;

    public bool MiddleButtonWindowMoveEnabled { get; set; } = true;

    public bool TextPopupEnabled { get; set; } = true;

    public bool SideButtonsEnabled { get; set; } = true;

    public bool StartWithWindows { get; set; }
}
