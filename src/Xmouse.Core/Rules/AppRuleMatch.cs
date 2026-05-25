using Xmouse.Core.Configuration;

namespace Xmouse.Core.Rules;

public sealed class AppRuleMatch
{
    public static AppRuleMatch Empty { get; } = new(null);

    public AppRuleMatch(AppRule? rule)
    {
        Rule = rule;
    }

    public AppRule? Rule { get; }

    public bool DisableGestures => Rule?.DisableAllFeatures == true || Rule?.DisableGestures == true;

    public bool DisableGlobalScroll => Rule?.DisableAllFeatures == true || Rule?.DisableGlobalScroll == true;

    public bool DisableTextPopup => Rule?.DisableAllFeatures == true || Rule?.DisableTextPopup == true;

    public bool DisableSideButtons => Rule?.DisableAllFeatures == true || Rule?.DisableSideButtons == true;
}
