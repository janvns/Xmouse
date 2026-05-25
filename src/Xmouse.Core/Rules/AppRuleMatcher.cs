using Xmouse.Core.Configuration;

namespace Xmouse.Core.Rules;

public sealed class AppRuleMatcher
{
    private readonly AppSettings _settings;

    public AppRuleMatcher(AppSettings settings)
    {
        _settings = settings;
    }

    public AppRuleMatch Match(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return AppRuleMatch.Empty;
        }

        var normalized = NormalizeProcessName(processName);
        var rule = _settings.AppRules.FirstOrDefault(candidate =>
            string.Equals(NormalizeProcessName(candidate.ProcessName), normalized, StringComparison.OrdinalIgnoreCase));

        return rule is null ? AppRuleMatch.Empty : new AppRuleMatch(rule);
    }

    public static string NormalizeProcessName(string processName)
    {
        return processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? processName[..^4]
            : processName;
    }
}
