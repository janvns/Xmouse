namespace Xmouse.Core.Configuration;

public sealed class AppRule
{
    public string ProcessName { get; set; } = string.Empty;

    public bool DisableAllFeatures { get; set; }

    public bool DisableGestures { get; set; }

    public bool DisableGlobalScroll { get; set; }

    public bool DisableTextPopup { get; set; }

    public bool DisableSideButtons { get; set; }
}
