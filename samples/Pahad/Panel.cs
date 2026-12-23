using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A rectangle in halves of the view's height from its middle, Y up. Buttons sit around the middle, so a click means the same at every window shape.</summary>
internal readonly record struct Spot(float X, float Y, float HalfWidth, float HalfHeight)
{
    public bool Contains(Vector2 at) => MathF.Abs(at.X - X) <= HalfWidth && MathF.Abs(at.Y - Y) <= HalfHeight;
}

/// <summary>Where the cards and buttons are.</summary>
internal static class Panel
{
    private const float Bottom = -.965f, Gap = .018f;
    public static Spot Card(int i, int count)
    {
        // Three large cards, or two rows of four.
        if (count <= 3) return new((i - (count - 1) / 2f) * .29f, Bottom + .145f, .136f, .136f);
        return new((i % 4 - 1.5f) * .212f, Bottom + .098f + (1 - i / 4) * .196f, .099f, .09f);
    }
    public static Spot Tray(int count) => count <= 3 ? new(0, Bottom + .145f, .29f * 1.5f + Gap * .4f, .145f + Gap * .4f) : new(0, Bottom + .196f, .212f * 2 + Gap * .4f, .196f + Gap * .3f);
    private static Spot Round(float x) => new(x, -.51f, .043f, .043f);
    public static Spot Undo => Round(-.39f);
    public static Spot Turn => Round(.39f);
    public static Spot Hour => Round(.28f);
    public static Spot Book => Round(-.28f);
    public static Spot Eye => Round(-.17f);
    public static Spot Choice(int i) => new((i - 1) * .3f, .02f, .14f, .2f);
    public static readonly Spot Continue = new(0, -.72f, .27f, .062f);
    public static bool Any(Vector2 at, int count) => Tray(count).Contains(at) || Undo.Contains(at) || Turn.Contains(at) || Hour.Contains(at) || Book.Contains(at) || Eye.Contains(at);
}
