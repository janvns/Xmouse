namespace Xmouse.Core.Gestures;

public sealed record GestureRecognitionResult(
    string Pattern,
    double TotalDistance,
    bool IsGesture,
    IReadOnlyList<GestureDirection> Directions)
{
    public static GestureRecognitionResult Empty { get; } = new(string.Empty, 0, false, []);
}
