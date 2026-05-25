using Xmouse.Core.Gestures;

namespace Xmouse.App.Infrastructure;

public interface IGestureTrailOverlay
{
    void ShowOverlay(GesturePoint anchor);

    void UpdateTrail(IReadOnlyList<GesturePoint> points, string pattern);

    void Reset();

    void CloseIfOpen();
}
