using Xmouse.Core.Actions;

namespace Xmouse.Core.Configuration;

public sealed class GestureBinding
{
    public GestureBinding()
    {
    }

    public GestureBinding(string pattern, ActionDefinition action)
    {
        Pattern = pattern;
        Action = action;
    }

    public string Pattern { get; set; } = string.Empty;

    public ActionDefinition Action { get; set; } = new();

    public bool Enabled { get; set; } = true;
}
