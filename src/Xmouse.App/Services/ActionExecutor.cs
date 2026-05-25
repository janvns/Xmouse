using System.Diagnostics;
using System.Windows;
using Xmouse.Core.Actions;
using Xmouse.Core.Telemetry;
using Xmouse.Native;

namespace Xmouse.App.Services;

public sealed class ActionExecutor
{
    private readonly InputSimulator _inputSimulator;
    private readonly AppLogger _logger;

    public ActionExecutor(InputSimulator inputSimulator, AppLogger logger)
    {
        _inputSimulator = inputSimulator;
        _logger = logger;
    }

    public async Task ExecuteAsync(ActionDefinition action, ActionContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (action.Kind)
            {
                case ActionKind.Shortcut:
                    if (!string.IsNullOrWhiteSpace(action.Shortcut))
                    {
                        _inputSimulator.SendShortcut(TokenExpander.Expand(action.Shortcut, context));
                    }
                    break;
                case ActionKind.OpenUrl:
                case ActionKind.SearchSelectedText:
                    await OpenUrlAsync(TokenExpander.Expand(action.Url, context));
                    break;
                case ActionKind.OpenFile:
                    await OpenFileAsync(TokenExpander.Expand(action.FilePath, context), TokenExpander.Expand(action.Arguments, context));
                    break;
                case ActionKind.RunScript:
                    await RunScriptAsync(action, context, cancellationToken);
                    break;
                case ActionKind.CopySelectedText:
                    await CopySelectedTextAsync(context);
                    break;
                case ActionKind.WindowClose:
                    _inputSimulator.SendShortcut("Alt+F4");
                    break;
                case ActionKind.WindowMinimize:
                    _inputSimulator.SendShortcut("Win+Down");
                    break;
                case ActionKind.WindowMaximizeRestore:
                    _inputSimulator.SendShortcut("Win+Up");
                    break;
                case ActionKind.DisableOriginalInput:
                case ActionKind.None:
                default:
                    break;
            }
        }
        catch (Exception exception)
        {
            _logger.Error(exception, $"Action execution failed for {action.Name}");
        }
    }

    private static Task OpenUrlAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Task.CompletedTask;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
        return Task.CompletedTask;
    }

    private static Task OpenFileAsync(string? filePath, string? arguments)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.CompletedTask;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = true
        });
        return Task.CompletedTask;
    }

    private async Task RunScriptAsync(ActionDefinition action, ActionContext context, CancellationToken cancellationToken)
    {
        var scriptPath = TokenExpander.Expand(action.ScriptPath, context);
        if (string.IsNullOrWhiteSpace(scriptPath))
        {
            return;
        }

        var arguments = TokenExpander.Expand(action.Arguments, context);
        await Task.Run(() =>
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = scriptPath,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = true
            });
        }, cancellationToken).ConfigureAwait(false);
    }

    private static async Task CopySelectedTextAsync(ActionContext context)
    {
        var selectedText = context.SelectedText ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(selectedText))
        {
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => System.Windows.Clipboard.SetText(selectedText));
        }
    }
}
