using System.Globalization;
using System.Text;

namespace Xmouse.Core.Actions;

public static class TokenExpander
{
    public static string Expand(string? template, ActionContext context)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        return template
            .Replace("{selectedText}", context.SelectedText ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{selectedText:url}", Uri.EscapeDataString(context.SelectedText ?? string.Empty), StringComparison.OrdinalIgnoreCase)
            .Replace("{activeProcess}", context.ActiveProcess ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{activeWindowTitle}", context.ActiveWindowTitle ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{gesture}", context.Gesture ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{trigger}", context.Trigger ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{timestamp}", DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
    }

    public static string QuoteForCommandLine(string value)
    {
        if (value.Length == 0)
        {
            return "\"\"";
        }

        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (var character in value)
        {
            if (character is '"' or '\\')
            {
                builder.Append('\\');
            }

            builder.Append(character);
        }

        builder.Append('"');
        return builder.ToString();
    }
}
