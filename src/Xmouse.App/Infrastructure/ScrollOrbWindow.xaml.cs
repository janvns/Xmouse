using System.Windows;
using System.Windows.Interop;
using Xmouse.Native;

using WpfPoint = System.Windows.Point;

namespace Xmouse.App.Infrastructure;

public partial class ScrollOrbWindow : Window
{
    public ScrollOrbWindow()
    {
        InitializeComponent();
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Topmost = true;
        Visibility = Visibility.Hidden;
        WindowStyleHelper.MakeClickThrough(this);
    }

    public void ShowOrb(WpfPoint position, string hint)
    {
        Left = position.X - (Width / 2);
        Top = position.Y - (Height / 2);
        HintTextBlock.Text = hint;
        Show();
    }

    public void UpdateHint(string hint)
    {
        HintTextBlock.Text = hint;
    }

    public void CloseIfOpen()
    {
        if (IsVisible)
        {
            Dispatcher.Invoke(Hide);
        }
    }
}
