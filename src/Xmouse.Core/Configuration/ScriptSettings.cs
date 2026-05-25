namespace Xmouse.Core.Configuration;

public sealed class ScriptSettings
{
    public bool EnableCustomScripts { get; set; } = true;

    public int DefaultTimeoutMilliseconds { get; set; } = 5000;

    public bool ConfirmBeforeRunningNewScript { get; set; } = true;
}
