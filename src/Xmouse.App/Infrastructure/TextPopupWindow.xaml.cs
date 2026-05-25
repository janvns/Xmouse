using System.Windows;
using System.Windows.Controls;
using Xmouse.Core.Actions;
using Xmouse.Core.Configuration;

using WpfPoint = System.Windows.Point;

namespace Xmouse.App.Infrastructure;

public partial class TextPopupWindow : Window
{
    private readonly Services.ActionExecutor _actionExecutor;
    private ActionContext _context = new();
    private IReadOnlyList<TextPopupAction> _actions = [];

    public TextPopupWindow(Services.ActionExecutor actionExecutor)
    {
        _actionExecutor = actionExecutor;
        InitializeComponent();
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Topmost = true;
        Visibility = Visibility.Hidden;
    }

    public void ShowPopup(WpfPoint anchor, string selectedText, ActionContext context, IReadOnlyList<TextPopupAction> actions)
    {
        _context = context with { SelectedText = selectedText };
        _actions = actions;
        PreviewTextBlock.Text = selectedText;
        ActionsPanel.Children.Clear();

        foreach (var action in actions.Where(item => item.Enabled))
        {
            var button = new System.Windows.Controls.Button
            {
                Content = action.Action.Name,
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(12, 8, 12, 8),
                MinWidth = 72
            };

            button.Click += async (_, _) =>
            {
                await _actionExecutor.ExecuteAsync(action.Action, _context);
                Hide();
            };

            ActionsPanel.Children.Add(button);
        }

        Left = anchor.X + 14;
        Top = anchor.Y + 14;
        Show();
        Activate();
    }

    public void CloseIfOpen()
    {
        if (IsVisible)
        {
            Dispatcher.Invoke(Hide);
        }
    }
}
