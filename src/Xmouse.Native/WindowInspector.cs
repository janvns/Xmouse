using System.Diagnostics;
using System.Text;

namespace Xmouse.Native;

public sealed record WindowSnapshot(nint Hwnd, string Title, string ProcessName, string ClassName);

public sealed class WindowInspector
{
    public WindowSnapshot? GetForegroundWindowSnapshot()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == 0)
        {
            return null;
        }

        return CreateSnapshot(hwnd);
    }

    public WindowSnapshot? GetWindowUnderCursor()
    {
        if (!NativeMethods.GetCursorPos(out var point))
        {
            return null;
        }

        return GetWindowAt(point.X, point.Y);
    }

    public WindowSnapshot? GetWindowAt(int x, int y)
    {
        var point = new NativeMethods.POINT
        {
            X = x,
            Y = y
        };

        var hwnd = NativeMethods.WindowFromPoint(point);
        if (hwnd == 0)
        {
            return null;
        }

        hwnd = NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOT);
        return CreateSnapshot(hwnd);
    }

    public IReadOnlyList<WindowSnapshot> GetWindowChainAt(int x, int y)
    {
        var point = new NativeMethods.POINT
        {
            X = x,
            Y = y
        };

        var initialHwnd = NativeMethods.WindowFromPoint(point);
        if (initialHwnd == 0)
        {
            return [];
        }

        var snapshots = new List<WindowSnapshot>();
        var seen = new HashSet<nint>();
        var hwnd = initialHwnd;
        while (hwnd != 0 && seen.Add(hwnd))
        {
            snapshots.Add(CreateSnapshot(hwnd));
            hwnd = NativeMethods.GetParent(hwnd);
        }

        var root = NativeMethods.GetAncestor(initialHwnd, NativeMethods.GA_ROOT);
        if (root != 0 && seen.Add(root))
        {
            snapshots.Add(CreateSnapshot(root));
        }

        return snapshots;
    }

    public static void BeginWindowDrag()
    {
        NativeMethods.ReleaseCapture();
        NativeMethods.SendMessage(NativeMethods.GetForegroundWindow(), NativeMethods.WM_NCLBUTTONDOWN, (nint)NativeMethods.HTCAPTION, 0);
    }

    private static WindowSnapshot CreateSnapshot(nint hwnd)
    {
        var titleBuilder = new StringBuilder(NativeMethods.GetWindowTextLength(hwnd) + 1);
        NativeMethods.GetWindowText(hwnd, titleBuilder, titleBuilder.Capacity);

        var classBuilder = new StringBuilder(256);
        NativeMethods.GetClassName(hwnd, classBuilder, classBuilder.Capacity);

        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        var processName = ResolveProcessName(processId);

        return new WindowSnapshot(hwnd, titleBuilder.ToString(), processName, classBuilder.ToString());
    }

    private static string ResolveProcessName(uint processId)
    {
        if (processId == 0)
        {
            return string.Empty;
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }
}
