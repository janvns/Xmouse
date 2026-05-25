using Xmouse.Core.Actions;

namespace Xmouse.Core.Configuration;

public sealed class TextPopupAction
{
    public TextPopupAction()
    {
    }

    public TextPopupAction(ActionDefinition action)
    {
        Action = action;
    }

    public ActionDefinition Action { get; set; } = new();

    public bool Enabled { get; set; } = true;
}
