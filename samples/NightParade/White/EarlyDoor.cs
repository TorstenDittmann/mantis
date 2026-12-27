using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>
/// The door of Kume. It stands open all day, because she only sweeps before it. Long before the light goes, when everybody else still works, she puts the broom away, walks over, pushes it shut, stands before it for a while, and goes to the bench alone.
/// Nobody in the village asks why. Since the last night of the roots it stays shut.
/// </summary>
internal static class EarlyDoor
{
    internal const int House_ = 4; private static Dwelling Home => Tokowa.Village[House_]; private static Townhouse H => Home.House;
    /// <summary>Where she stands to push it.</summary>
    public static Vector3 Before => Home.At.On(-H.X + .55f, 0, H.Z + 1.02f);
    public static Vector3 Out { get { var (s, c) = MathF.SinCos(Home.At.Turn); return new(s, 0, c); } }
    /// <summary>How many seconds she stands there, and in which of them the door moves.</summary>
    public const float Stays = 9, From = 1.6f, Until = 4.4f;
    /// <summary>How far it stands open after that many seconds. In the morning she walks the same way backwards, the seconds run down, and it opens.</summary>
    public static float Open(float since) { float t = Math.Clamp((since - From) / (Until - From), 0, 1); return 1 - t * t * (3 - 2 * t); }

    private static readonly House Leaf = new("tokowa-leaf", (m, _, _) => { H.Coarse = false; H.Leaf(m, m, new(), 0, 0); }, 1.4f), Hall = new("tokowa-hall", (m, _, _) => Behind.Hall(m, -H.X, H.Z), 1.6f) { Throws = false };
    // From far away the walls are one piece, and the open door is a dark place on them.
    private static readonly House Gap = new("tokowa-gap", (m, _, _) => { m.Flat(Looks.Dark, new(-H.X + .10f, .36f, H.Z + .06f), new(.78f, 0, 0), new(0, 1.80f, 0), Vector3.UnitZ); m.Flat(Looks.Tatami, new(-H.X + .14f, .38f, H.Z + .065f), new(.70f, 0, 0), new(0, .16f, 0), Vector3.UnitZ, new(.5f)); }, 1.4f) { Throws = false };
    public static IEnumerable<Action> Parts() { foreach (var h in (House[])[Leaf, Hall, Gap]) yield return () => { while (h.Ahead()) { } }; }

    public static void Draw(Canvas canvas, float open)
    {
        if (!canvas.Sees(Before, 3, 160)) return; if (!Home.Close(canvas.Eye)) { if (open > .3f) Gap.Draw(canvas, Home.At.Place); return; }
        Leaf.Draw(canvas, Matrix4x4.CreateTranslation(.78f * open, 0, 0) * Home.At.Place, RenderPass.Color, true); if (open > 0) Hall.Draw(canvas, Home.At.Place, RenderPass.Color);
    }
    /// <summary>One hand on the edge of the leaf, and she goes with it. Then it lies on the wood for a while.</summary>
    public static Action<Folk.Stance>? Pushes(float since)
    {
        float up = Math.Clamp((since - .6f) / .9f, 0, 1) * Math.Clamp((Stays - 1.2f - since) / 1.4f, 0, 1); if (up <= 0) return null; float gone = 1 - Open(since); up = up * up * (3 - 2 * up);
        return s => s.Part(up, b => b.Bend("spine", 0, .10f).Bend("chest", .16f - .30f * gone, .05f).Bend("neck", 0, .22f * gone).Arm(false, new(.10f - .24f * gone, 1.02f, .40f), new(-.1f, .85f, .5f), new(0, -.2f, 1), .1f));
    }
}
