using System.Text;
using System.Windows;
using System.Windows.Automation;
using Xmouse.Core.Telemetry;
using Xmouse.Native;

namespace Xmouse.App.Services;

public sealed class SelectionService
{
    private readonly InputSimulator _inputSimulator;
    private readonly AppLogger _logger;

    public SelectionService(InputSimulator inputSimulator, AppLogger logger)
    {
        _inputSimulator = inputSimulator;
        _logger = logger;
    }

    public async Task<string> TryReadSelectionAsync(bool useClipboardFallback, CancellationToken cancellationToken = default)
    {
        try
        {
            var automationText = TryReadSelectionFromAutomation();
            if (!string.IsNullOrWhiteSpace(automationText))
            {
                return automationText;
            }
        }
        catch (Exception exception)
        {
            _logger.Warning($"UI Automation selection read failed: {exception.Message}");
        }

        if (!useClipboardFallback)
        {
            return string.Empty;
        }

        return await TryReadSelectionFromClipboardAsync(cancellationToken);
    }

    private static string TryReadSelectionFromAutomation()
    {
        var focused = AutomationElement.FocusedElement;
        if (focused is null)
        {
            return string.Empty;
        }

        if (!focused.TryGetCurrentPattern(TextPattern.Pattern, out var pattern))
        {
            return string.Empty;
        }

        var textPattern = (TextPattern)pattern;
        var ranges = textPattern.GetSelection();
        if (ranges.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        foreach (var range in ranges)
        {
            var text = range.GetText(-1);
            if (!string.IsNullOrWhiteSpace(text))
            {
                if (builder.Length > 0)
                {
                    builder.AppendLine();
                }

                builder.Append(text);
            }
        }

        return builder.ToString().Trim();
    }

    private async Task<string> TryReadSelectionFromClipboardAsync(CancellationToken cancellationToken)
    {
        System.Windows.IDataObject? originalData = null;
        try
        {
            originalData = System.Windows.Clipboard.GetDataObject();
        }
        catch
        {
            // Ignore clipboard acquisition failures and continue with the fallback.
        }

        try
        {
            _inputSimulator.SendShortcut("Ctrl+C");
            await Task.Delay(80, cancellationToken).ConfigureAwait(true);

            if (System.Windows.Clipboard.ContainsText())
            {
                return System.Windows.Clipboard.GetText().Trim();
            }
        }
        catch (Exception exception)
        {
            _logger.Warning($"Clipboard selection fallback failed: {exception.Message}");
        }
        finally
        {
            if (originalData is not null)
            {
                try
                {
                    System.Windows.Clipboard.SetDataObject(originalData, true);
                }
                catch
                {
                    // If clipboard restore fails, keep the error silent so we do not interrupt the workflow.
                }
            }
        }

        return string.Empty;
    }
}
