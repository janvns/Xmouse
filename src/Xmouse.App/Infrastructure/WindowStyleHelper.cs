using System.Windows;
using System.Windows.Interop;
using Xmouse.Native;

namespace Xmouse.App.Infrastructure;

internal static class WindowStyleHelper
{
    public static void MakeClickThrough(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE);
            style |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_LAYERED;
            NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, style);
        };
    }
}
