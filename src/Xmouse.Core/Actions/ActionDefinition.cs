namespace Xmouse.Core.Actions;

public sealed class ActionDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "New action";

    public ActionKind Kind { get; set; } = ActionKind.Shortcut;

    public string? Shortcut { get; set; }

    public string? Url { get; set; }

    public string? FilePath { get; set; }

    public string? Arguments { get; set; }

    public string? ScriptPath { get; set; }

    public int TimeoutMilliseconds { get; set; } = 5000;

    public bool RequiresConfirmation { get; set; }

    public static ActionDefinition ShortcutAction(string name, string shortcut)
    {
        return new ActionDefinition
        {
            Name = name,
            Kind = ActionKind.Shortcut,
            Shortcut = shortcut
        };
    }

    public static ActionDefinition OpenUrlAction(string name, string url)
    {
        return new ActionDefinition
        {
            Name = name,
            Kind = ActionKind.OpenUrl,
            Url = url
        };
    }
}
