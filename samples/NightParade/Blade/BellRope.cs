using System.Numerics;
using Mantis.Core;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The rope with bells that one lays in the den before the ape wakes: two pegs of bamboo, a straw rope knee high, three small bells and strips of paper. The ape falls over it.
/// A blade goes through it as well, and then the bells fall, and whoever sleeps there hears that.
/// </summary>
internal static class BellRope
{
    private const float Half = 1.2f, High = .38f;

    public static void Sweep(ProjectGame w, Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1)
    {
        for (int i = w.Ropes.Count - 1; i >= 0; i--)
        {
            var at = w.Ropes[i]; if (Far(at, h1) > 3) continue; Vector3 a = at + new Vector3(-Half, High, 0), b = at + new Vector3(Half, High, 0);
            for (int k = 0; k <= 4; k++)
            {
                var (_, along, off) = Closest(Mix(h0, h1, k / 4f), Mix(t0, t1, k / 4f), a, b); if (off > .16f) continue;
                w.Ropes.RemoveAt(i); Fell(w, at, along); w.Cue("stem", Mix(a, b, along), .7f); w.Hunter.Noise = 1; break;
            }
        }
    }

    /// <summary>It is through, by a blade or by a foot.</summary>
    public static void Fell(ProjectGame w, Vector3 at, float where) { w.Loose.Add((at, w.Tick, where)); w.Cue("bell", at, 1.2f); }

    // ---------------------------------------------------------------- the picture

    private static readonly Vector3 Gold = new(.62f, .44f, .20f);
    private static void Bell(Maker m, Vector3 at) { m.Cord(Looks.Rope, .0025f, at + new Vector3(0, .012f, 0), at - new Vector3(0, .018f, 0)); m.Turned(Looks.Steel, at - new Vector3(0, .062f, 0), [new(0, 0), new(.013f, .003f), new(.022f, .016f), new(.023f, .026f), new(.019f, .038f), new(.008f, .045f), new(0, .047f)], Gold, 14); }
    private static void Strip(Maker m, Vector3 at) { for (int k = 0; k < 3; k++) { float x = k % 2 * .016f, y = -k * .045f; m.Sheet(Looks.Paper, (u, v) => at + new Vector3(x + .028f * (u - .5f), y - .05f * v, .006f * k), 2, 2, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f)); } }
    private static void Peg(Maker m, float x) { m.Bamboo(Looks.Green, new(x, -.22f, 0), new(x * 1.02f, High + .09f, .01f), .017f); m.Cord(Looks.Rope, .010f, new Vector3(x - .02f, High + .015f, .02f), new Vector3(x + .02f, High - .008f, .02f), new Vector3(x + .02f, High + .012f, -.022f), new Vector3(x - .02f, High - .012f, -.02f), new Vector3(x - .015f, High + .02f, .022f)); }
    private static float Sag(float x) => High - .035f * (1 - x * x / (Half * Half));

    private static readonly House Whole = new("bell-rope", (m, _, _) =>
    {
        Peg(m, -Half); Peg(m, Half); m.Cord(Looks.Rope, .0085f, [.. Enumerable.Range(0, 13).Select(i => { float x = -Half + 2 * Half * i / 12; return new Vector3(x, Sag(x), 0); })]);
        foreach (float x in (float[])[-.62f, .05f, .70f]) Bell(m, new(x, Sag(x) - .012f, 0)); foreach (float x in (float[])[-.92f, -.28f, .38f, .96f]) Strip(m, new(x, Sag(x) - .006f, 0));
    }, 1.4f);
    // One half that lies: down from its peg, and in a bow over the ground.
    private static readonly House Lying = new("bell-rope-half", (m, _, _) =>
    {
        Peg(m, -Half); m.Cord(Looks.Rope, .0085f, new Vector3(-Half, High, 0), new Vector3(-Half + .05f, .26f, .03f), new Vector3(-Half + .10f, .08f, .06f), new Vector3(-Half + .22f, .014f, .10f), new Vector3(-Half + .45f, .011f, .06f), new Vector3(-Half + .68f, .011f, .13f), new Vector3(-Half + .86f, .011f, .24f));
        m.Turned(Looks.Steel, new(-Half + .40f, .004f, .10f), [new(0, 0), new(.013f, .003f), new(.022f, .016f), new(.023f, .026f), new(.019f, .038f), new(.008f, .045f), new(0, .047f)], Gold, 14); Strip(m, new(-Half + .07f, .18f, .055f));
    }, 1.4f);
    private static readonly House Falling = new("bell-rope-falls", (m, _, _) => { m.Cord(Looks.Rope, .0085f, new Vector3(0, 0, 0), new Vector3(.4f, -.03f, 0), new Vector3(.8f, -.02f, .02f), new Vector3(1.12f, -.05f, .05f)); Bell(m, new(.55f, -.03f, 0)); Strip(m, new(.28f, -.02f, 0)); }, 1.3f);

    /// <summary>Behind the loading bar.</summary>
    internal static void Make() { foreach (var house in (House[])[Whole, Lying, Falling]) while (house.Ahead()) { } }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        foreach (var r in w.Ropes) Whole.Draw(canvas, Matrix4x4.CreateTranslation(r));
        foreach (var (at, tick, _) in w.Loose)
            for (int s = 0; s < 2; s++)
            {
                var side = (s == 0 ? Matrix4x4.Identity : Matrix4x4.CreateRotationY(MathF.PI)) * Matrix4x4.CreateTranslation(at); float t = (w.Tick - tick + canvas.Turns) / 13; Lying.Draw(canvas, side);
                if (t < 1) Falling.Draw(canvas, Matrix4x4.CreateRotationZ(-1.2f * t * t) * Matrix4x4.CreateTranslation(-Half, High, 0) * side);
            }
    }
}
