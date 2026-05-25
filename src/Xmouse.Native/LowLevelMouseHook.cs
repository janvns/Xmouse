using System.Runtime.InteropServices;
using Xmouse.Core.Input;

namespace Xmouse.Native;

public sealed class LowLevelMouseHook : IDisposable
{
    private readonly NativeMethods.LowLevelMouseProc _proc;
    private nint _hookHandle;
    private bool _disposed;

    public LowLevelMouseHook()
    {
        _proc = HookCallback;
    }

    public event EventHandler<NativeMouseEvent>? MouseEvent;

    public bool IsInstalled => _hookHandle != 0;

    public void Install()
    {
        if (IsInstalled)
        {
            return;
        }

        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_MOUSE_LL,
            _proc,
            NativeMethods.GetModuleHandle(null),
            0);

        if (_hookHandle == 0)
        {
            throw new InvalidOperationException($"Unable to install mouse hook. Win32 error {Marshal.GetLastWin32Error()}.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Uninstall();

        GC.SuppressFinalize(this);
    }

    public void Uninstall()
    {
        if (_hookHandle == 0)
        {
            return;
        }

        NativeMethods.UnhookWindowsHookEx(_hookHandle);
        _hookHandle = 0;
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode < 0)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        var message = (int)wParam;
        var hookStruct = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
        if ((hookStruct.flags & NativeMethods.LLMHF_INJECTED) != 0)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        var input = Translate(message, hookStruct);
        if (input is not null)
        {
            var args = new NativeMouseEvent { Input = input };
            MouseEvent?.Invoke(this, args);
            if (args.Handled)
            {
                return (nint)1;
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private static MouseInputEvent? Translate(int message, NativeMethods.MSLLHOOKSTRUCT data)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return message switch
        {
            NativeMethods.WM_MOUSEMOVE => new MouseInputEvent
            {
                Kind = MouseEventKind.Move,
                Button = MouseButtonKind.None,
                X = data.pt.X,
                Y = data.pt.Y,
                TimestampMilliseconds = timestamp
            },
            NativeMethods.WM_LBUTTONDOWN => Create(MouseEventKind.Down, MouseButtonKind.Left, data, timestamp),
            NativeMethods.WM_LBUTTONUP => Create(MouseEventKind.Up, MouseButtonKind.Left, data, timestamp),
            NativeMethods.WM_RBUTTONDOWN => Create(MouseEventKind.Down, MouseButtonKind.Right, data, timestamp),
            NativeMethods.WM_RBUTTONUP => Create(MouseEventKind.Up, MouseButtonKind.Right, data, timestamp),
            NativeMethods.WM_MBUTTONDOWN => Create(MouseEventKind.Down, MouseButtonKind.Middle, data, timestamp),
            NativeMethods.WM_MBUTTONUP => Create(MouseEventKind.Up, MouseButtonKind.Middle, data, timestamp),
            NativeMethods.WM_XBUTTONDOWN => CreateXButton(MouseEventKind.Down, data, timestamp),
            NativeMethods.WM_XBUTTONUP => CreateXButton(MouseEventKind.Up, data, timestamp),
            NativeMethods.WM_MOUSEWHEEL => new MouseInputEvent
            {
                Kind = MouseEventKind.Wheel,
                Button = MouseButtonKind.None,
                X = data.pt.X,
                Y = data.pt.Y,
                Delta = (short)((data.mouseData >> 16) & 0xffff),
                TimestampMilliseconds = timestamp
            },
            NativeMethods.WM_MOUSEHWHEEL => new MouseInputEvent
            {
                Kind = MouseEventKind.HorizontalWheel,
                Button = MouseButtonKind.None,
                X = data.pt.X,
                Y = data.pt.Y,
                Delta = (short)((data.mouseData >> 16) & 0xffff),
                TimestampMilliseconds = timestamp
            },
            _ => null
        };
    }

    private static MouseInputEvent Create(MouseEventKind kind, MouseButtonKind button, NativeMethods.MSLLHOOKSTRUCT data, long timestamp)
    {
        return new MouseInputEvent
        {
            Kind = kind,
            Button = button,
            X = data.pt.X,
            Y = data.pt.Y,
            TimestampMilliseconds = timestamp
        };
    }

    private static MouseInputEvent CreateXButton(MouseEventKind kind, NativeMethods.MSLLHOOKSTRUCT data, long timestamp)
    {
        var xButton = ((data.mouseData >> 16) & 0xffff) == 1 ? MouseButtonKind.XButton1 : MouseButtonKind.XButton2;
        return new MouseInputEvent
        {
            Kind = kind,
            Button = xButton,
            X = data.pt.X,
            Y = data.pt.Y,
            TimestampMilliseconds = timestamp
        };
    }
}
