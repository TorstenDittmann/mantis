using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>
/// The fox beside the bar for brightness. It sits in the darkest ground that the night has, and both answer the bar as the world does:
/// if one can just see it, one sees the way through the woods too.
/// </summary>
internal static class Glim
{
    /// <summary>What the bar does to the picture: a power on the finished one, so that the dark opens and no lamp burns out. 5 changes nothing.</summary>
    public static float Power(int bar) => 1 + (bar - 5) * (bar > 5 ? .07f : .05f);
    private static readonly Vector3 Ground = new(.046f, .051f, .066f), Coat = new(.104f, .110f, .126f);
    private static Vector4 Shown(Vector3 color, float power) => new(MathF.Pow(color.X, 1 / power), MathF.Pow(color.Y, 1 / power), MathF.Pow(color.Z, 1 / power), 1);

    public static void Draw(Ink ink, float x, float y, int bar)
    {
        float power = Power(bar); ink.Hud.Image(new(x, y, 132, 104), Strokes.Night, tint: Shown(Ground, power)); ink.Hud.Image(new(x + 25, y + 11, 82, 82), Fox, tint: Shown(Coat, power));
        var says = Ink.Lay("The fox should be just visible", 8); ink.Say(says, x + 66 - says.Width / 2, y + 110, Ink.Faint);
    }

    private static readonly Vector2[] Body = Round([new(28, 30), new(31, 23), new(33, 11), new(38, 19), new(42, 20), new(48, 11), new(48, 24), new(48, 33), new(50, 42), new(57, 51), new(64, 62), new(68, 74), new(68, 87), new(62, 94), new(48, 94), new(46, 92), new(45, 86), new(43, 93), new(33, 94), new(33, 91), new(38, 88), new(38, 76), new(35, 64), new(34, 54), new(36, 45), new(33, 40), new(26, 39), new(18, 39), new(16, 36.5f), new(21, 33)], 2, 5, 16);
    private static readonly Vector2[] Tail = Round([new(58, 93), new(66, 84), new(76, 76), new(80, 66), new(78, 54), new(77, 44), new(83, 33), new(87, 44), new(93, 56), new(94, 70), new(88, 83), new(77, 92), new(64, 95)], 6);
    private static readonly UiTexture Fox = Strokes.Paint(200, 200, (u, v) =>
    {
        int hit = 0; for (int i = 0; i < 9; i++) { var p = new Vector2(u * 100 + (i % 3 - 1) * .17f, v * 100 + (i / 3 - 1) * .17f); if (Holds(Body, p) || Holds(Tail, p)) hit++; } return hit / 9f;
    });

    // A soft line through the points, with a corner at the sharp ones.
    private static Vector2[] Round(Vector2[] p, params int[] sharp)
    {
        int n = p.Length; var all = new Vector2[n * 8]; Vector2 Way(int i) => sharp.Contains(i % n) ? default : (p[(i + 1) % n] - p[(i + n - 1) % n]) / 2;
        for (int i = 0; i < n; i++) for (int k = 0; k < 8; k++) { float t = k / 8f, a = t * t, b = a * t; all[i * 8 + k] = (2 * b - 3 * a + 1) * p[i] + (b - 2 * a + t) * Way(i) + (3 * a - 2 * b) * p[(i + 1) % n] + (b - a) * Way(i + 1); } return all;
    }
    private static bool Holds(Vector2[] line, Vector2 p)
    {
        bool holds = false; for (int i = 0, j = line.Length - 1; i < line.Length; j = i++) if (line[i].Y > p.Y != line[j].Y > p.Y && p.X < (line[j].X - line[i].X) * (p.Y - line[i].Y) / (line[j].Y - line[i].Y) + line[i].X) holds = !holds; return holds;
    }
}
