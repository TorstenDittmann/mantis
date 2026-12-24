namespace Mantis.Rendering;

/// <summary>
/// One player's part of a split screen: a whole scene, with its own camera, effects and interface, and where it goes.
/// Add panes to <see cref="Scene.Panes"/>. See docs/split-screen.md.
/// </summary>
public readonly record struct ScenePane(Scene Scene, PaneArea Area);

/// <summary>A rectangle of the output as fractions of its width and height, from the top left.</summary>
public readonly record struct PaneArea(float X, float Y, float Width, float Height)
{
    /// <summary>The most panes of one frame.</summary>
    public const int Limit = 4;

    /// <summary>The whole output.</summary>
    public static PaneArea Full => new(0, 0, 1, 1);

    /// <summary>
    /// The usual places for one to four players, first player first. Two players share the screen one above the other, or
    /// next to each other with <paramref name="sideBySide"/>. Three and four get a quarter each, from the top left. With
    /// three the last quarter shows the frame's own scene.
    /// </summary>
    public static PaneArea[] Split(int players, bool sideBySide = false) => players switch
    {
        1 => [Full],
        2 when sideBySide => [new(0, 0, .5f, 1), new(.5f, 0, .5f, 1)],
        2 => [new(0, 0, 1, .5f), new(0, .5f, 1, .5f)],
        3 => [new(0, 0, .5f, .5f), new(.5f, 0, .5f, .5f), new(0, .5f, .5f, .5f)],
        4 => [new(0, 0, .5f, .5f), new(.5f, 0, .5f, .5f), new(0, .5f, .5f, .5f), new(.5f, .5f, .5f, .5f)],
        _ => throw new ArgumentOutOfRangeException(nameof(players), $"Expected 1 to {Limit} players.")
    };

    /// <summary>The pane's width over its height, for its camera and <see cref="Hud.Begin"/>, from that of the output.</summary>
    public float Aspect(float output) => output * Width / Height;

    /// <summary>The pixels it covers in an output. Areas that share an edge meet there without a gap or an overlap.</summary>
    public (int X, int Y, int Width, int Height) Pixels(int width, int height)
    {
        int left = Edge(X, width), top = Edge(Y, height);
        return (left, top, Math.Max(1, Edge(X + Width, width) - left), Math.Max(1, Edge(Y + Height, height) - top));

        static int Edge(float at, int size) => Math.Clamp((int)MathF.Round(at * size, MidpointRounding.AwayFromZero), 0, size);
    }

    internal void Check()
    {
        const float slack = 1e-4f;
        if (!(X >= 0 && Y >= 0 && Width > 0 && Height > 0 && X + Width <= 1 + slack && Y + Height <= 1 + slack))
            throw new ArgumentOutOfRangeException(nameof(PaneArea), $"Expected a pane inside the output, got {this}.");
    }
}
