using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Xmouse.Native;

public sealed class InputSimulator
{
    public void SendShortcut(string shortcut)
    {
        var keys = ShortcutParser.Parse(shortcut);
        var inputs = new List<NativeMethods.INPUT>();

        foreach (var modifier in keys.Modifiers)
        {
            inputs.Add(CreateKeyInput(modifier, keyUp: false));
        }

        inputs.Add(CreateKeyInput(keys.MainKey, keyUp: false));
        inputs.Add(CreateKeyInput(keys.MainKey, keyUp: true));

        for (var i = keys.Modifiers.Count - 1; i >= 0; i--)
        {
            inputs.Add(CreateKeyInput(keys.Modifiers[i], keyUp: true));
        }

        Send(inputs);
    }

    public void SendText(string text)
    {
        var inputs = new List<NativeMethods.INPUT>(text.Length * 2);
        foreach (var character in text)
        {
            inputs.Add(CreateUnicodeInput(character, keyUp: false));
            inputs.Add(CreateUnicodeInput(character, keyUp: true));
        }

        Send(inputs);
    }

    public void SendMouseWheel(int verticalDelta, int horizontalDelta = 0)
    {
        var inputs = new List<NativeMethods.INPUT>();
        if (verticalDelta != 0)
        {
            inputs.Add(CreateMouseWheelInput(verticalDelta, horizontal: false));
        }

        if (horizontalDelta != 0)
        {
            inputs.Add(CreateMouseWheelInput(horizontalDelta, horizontal: true));
        }

        Send(inputs);
    }

    public void SendRightClick()
    {
        SendMouseButtonClick(NativeMethods.MOUSEEVENTF_RIGHTDOWN, NativeMethods.MOUSEEVENTF_RIGHTUP);
    }

    public void SendMiddleClick()
    {
        SendMouseButtonClick(NativeMethods.MOUSEEVENTF_MIDDLEDOWN, NativeMethods.MOUSEEVENTF_MIDDLEUP);
    }

    public void MoveWindowByCaption()
    {
        if (NativeMethods.ReleaseCapture())
        {
            NativeMethods.SendMessage(NativeMethods.GetForegroundWindow(), NativeMethods.WM_NCLBUTTONDOWN, (nint)NativeMethods.HTCAPTION, 0);
        }
    }

    public void OpenOrActivateProcess(string filePath, string? arguments = null)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = true
        });
    }

    public static void BringWindowToFront(nint hwnd)
    {
        if (hwnd != 0)
        {
            NativeMethods.SetForegroundWindow(hwnd);
        }
    }

    private static NativeMethods.INPUT CreateKeyInput(ushort virtualKey, bool keyUp)
    {
        return new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.INPUTUNION
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = virtualKey,
                    wScan = 0,
                    dwFlags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0,
                    time = 0,
                    dwExtraInfo = 0
                }
            }
        };
    }

    private static NativeMethods.INPUT CreateUnicodeInput(char character, bool keyUp)
    {
        return new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.INPUTUNION
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = 0,
                    wScan = character,
                    dwFlags = NativeMethods.KEYEVENTF_UNICODE | (keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0),
                    time = 0,
                    dwExtraInfo = 0
                }
            }
        };
    }

    private static NativeMethods.INPUT CreateMouseWheelInput(int delta, bool horizontal)
    {
        return new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_MOUSE,
            U = new NativeMethods.INPUTUNION
            {
                mi = new NativeMethods.MOUSEINPUT
                {
                    dx = 0,
                    dy = 0,
                    mouseData = unchecked((uint)delta),
                    dwFlags = horizontal ? NativeMethods.MOUSEEVENTF_HWHEEL : NativeMethods.MOUSEEVENTF_WHEEL,
                    time = 0,
                    dwExtraInfo = 0
                }
            }
        };
    }

    private static void SendMouseButtonClick(uint downFlag, uint upFlag)
    {
        var inputs = new[]
        {
            new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                U = new NativeMethods.INPUTUNION
                {
                    mi = new NativeMethods.MOUSEINPUT
                    {
                        dwFlags = downFlag
                    }
                }
            },
            new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                U = new NativeMethods.INPUTUNION
                {
                    mi = new NativeMethods.MOUSEINPUT
                    {
                        dwFlags = upFlag
                    }
                }
            }
        };

        Send(inputs);
    }

    private static void Send(IReadOnlyList<NativeMethods.INPUT> inputs)
    {
        if (inputs.Count == 0)
        {
            return;
        }

        var array = inputs as NativeMethods.INPUT[] ?? inputs.ToArray();
        var sent = NativeMethods.SendInput((uint)array.Length, array, Marshal.SizeOf<NativeMethods.INPUT>());
        if (sent != array.Length)
        {
            throw new InvalidOperationException($"SendInput sent {sent}/{array.Length} events.");
        }
    }

    private sealed class ShortcutParser
    {
        public ShortcutParser(List<ushort> modifiers, ushort mainKey)
        {
            Modifiers = modifiers;
            MainKey = mainKey;
        }

        public List<ushort> Modifiers { get; }

        public ushort MainKey { get; }

        public static ShortcutParser Parse(string shortcut)
        {
            var parts = shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
            {
                throw new ArgumentException("Shortcut is empty.", nameof(shortcut));
            }

            var modifiers = new List<ushort>();
            ushort? mainKey = null;
            foreach (var part in parts)
            {
                if (TryParseModifier(part, out var modifier))
                {
                    modifiers.Add(modifier);
                    continue;
                }

                mainKey = ParseKey(part);
            }

            if (mainKey is null)
            {
                throw new ArgumentException("Shortcut must contain a main key.", nameof(shortcut));
            }

            return new ShortcutParser(modifiers, mainKey.Value);
        }

        private static bool TryParseModifier(string text, out ushort key)
        {
            switch (text.ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    key = NativeMethods.VK_CONTROL;
                    return true;
                case "shift":
                    key = NativeMethods.VK_SHIFT;
                    return true;
                case "alt":
                case "menu":
                    key = NativeMethods.VK_MENU;
                    return true;
                case "win":
                case "windows":
                    key = NativeMethods.VK_LWIN;
                    return true;
                default:
                    key = 0;
                    return false;
            }
        }

        private static ushort ParseKey(string text)
        {
            if (text.Length == 1)
            {
                var character = char.ToUpperInvariant(text[0]);
                if (character is >= 'A' and <= 'Z')
                {
                    return (ushort)character;
                }

                if (character is >= '0' and <= '9')
                {
                    return (ushort)character;
                }
            }

            return text.ToUpperInvariant() switch
            {
                "TAB" => NativeMethods.VK_TAB,
                "ENTER" or "RETURN" => NativeMethods.VK_RETURN,
                "ESC" or "ESCAPE" => NativeMethods.VK_ESCAPE,
                "SPACE" => NativeMethods.VK_SPACE,
                "LEFT" => NativeMethods.VK_LEFT,
                "RIGHT" => NativeMethods.VK_RIGHT,
                "UP" => NativeMethods.VK_UP,
                "DOWN" => NativeMethods.VK_DOWN,
                "HOME" => NativeMethods.VK_HOME,
                "END" => NativeMethods.VK_END,
                "PAGEUP" or "PRIOR" => NativeMethods.VK_PRIOR,
                "PAGEDOWN" or "NEXT" => NativeMethods.VK_NEXT,
                "DELETE" or "DEL" => NativeMethods.VK_DELETE,
                "INSERT" or "INS" => NativeMethods.VK_INSERT,
                "BACKSPACE" or "BACK" => NativeMethods.VK_BACK,
                string value when value.StartsWith("F", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(value[1..], out var fKey)
                    && fKey is >= 1 and <= 24 => (ushort)(NativeMethods.VK_F1 + fKey - 1),
                _ => throw new NotSupportedException($"Unsupported key token: {text}")
            };
        }
    }
}
