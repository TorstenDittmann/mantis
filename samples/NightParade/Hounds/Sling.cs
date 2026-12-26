using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// Beside the hole behind the den a pole of an old litter leans on the rock, and from it hangs a small sling. Somebody has sewn it from the silk of a bride, for something that weighed
/// as much as a cat. It is there from the first hour on and nobody mentions it. Whoever comes back and looks into it knows something that is asked much later.
/// </summary>
internal static class Sling
{
    private static readonly Vector3 Foot = Valley.Cave + new Vector3(-2.75f, 0, 3.95f), Top = new(-1.05f, 1.62f, -.42f);
    private const float Along = .86f, Long = .74f;
    private static Vector3 Hook => Top * Along + new Vector3(0, -.03f, .03f);
    /// <summary>The middle of its opening.</summary>
    public static Vector3 Mouth => Ground.On(Foot) + Hook + new Vector3(0, -.40f, .08f);

    /// <summary>A point of the cloth: round, and from the knot down to the bottom.</summary>
    private static Vector3 Cloth(float u, float v)
    {
        float a = u * Tau, wide = v < .70f ? .016f + .128f * Pow(v / .70f, 1.35f) : .144f * Sqrt(Max(0, 1 - Pow((v - .70f) / .30f, 2.2f))); float pull = Pow(1 - v, .8f), fold = 1 + pull * (.20f * Sin(a * 7 + 3 * v) + .12f * Sin(a * 13 + 1)) + .05f * Maker.Wave(Cos(a) * 3 + 4, Sin(a) * 3 + v * 5, 711);
        // It has been pushed out from inside, on one side more than on the other: that is where the back lay.
        float sag = 1 + .22f * Max(0, Cos(a - 2.2f)) * Exp(-Pow((v - .74f) / .16f, 2)); return new(Cos(a) * wide * fold * sag * 1.18f, -Long * v + .010f * Sin(a * 5) * v, Sin(a) * wide * fold * sag * .92f);
    }
    /// <summary>In front the cloth is open: two edges that part below the knot and meet again above the bottom.</summary>
    private static bool Open(float u, float v) { float a = MathF.IEEERemainder(u * Tau - PI / 2, Tau), half = 1.02f * Sqrt(Max(0, 1 - Pow((v - .42f) / .26f, 2))); return Abs(a) < half + .05f * Maker.Wave(v * 9, 2, 712); }

    private static readonly House Hangs = new("fox-sling", (m, fine, _) =>
    {
        m.Log(Looks.Pole, new(0, -.10f, .07f), Top * 1.06f, .034f, .028f, new(.02f, 0, .01f), null, .02f, 14); fine.Lash(Looks.GoldCord, Hook, Vector3.Normalize(Top), .033f, .006f, 4);
        var o = Hook + new Vector3(0, -.055f, 0); fine.Cord(Looks.GoldCord, .006f, Hook + new Vector3(.02f, -.02f, .02f), o + new Vector3(0, .01f, .005f), o + new Vector3(0, -.03f, 0));
        for (int side = 0; side < 2; side++)
        {
            // Red outside, and inside the pale lining of a wedding dress that has been washed many times.
            bool in_ = side == 1; float k = in_ ? .965f : 1; m.Sheet(in_ ? Looks.Hemp : Looks.Silk, (u, v) => { var p = Cloth(u, v); return o + new Vector3(p.X * k, p.Y + (in_ ? .004f : 0), p.Z * k); }, 150, 90, Vector3.UnitZ, (u, v) => new(u * .8f, v * .7f), (u, v) =>
            {
                float a = u * Tau, crease = .72f + .28f * (.5f + .5f * Sin(a * 7 + 3 * v)) + .10f * v, worn = .10f * Maker.Wave(u * 22, v * 14, 713); var c = in_ ? new Vector3(1.0f, .93f, .86f) * (.62f + .38f * (1 - v)) : new Vector3(1, .95f, .92f) * crease; return new(c * (1 + worn), 1);
            }, (u, v, n) => { var p = Cloth(u, v); return Vector3.Dot(n, new(p.X, 0, p.Z)) < 0 != in_ ? -n : n; }, Open);
        }
        // The hem, with stitches that somebody made with patience and a needle of bone.
        for (int s = -1; s <= 1; s += 2) { var edge = new List<Vector3>(); for (float v = .175f; v <= .672f; v += .024f) { float half = 1.02f * Sqrt(Max(0, 1 - Pow((v - .42f) / .26f, 2))), u = (PI / 2 + s * half) / Tau; edge.Add(o + Cloth(u, v) * new Vector3(1.01f, 1, 1.01f)); } fine.Tube(Looks.Silk, [.. edge], _ => .0052f, new Vector3(1.15f, 1.0f, .95f), 7, null, 0, true); for (int i = 1; i + 1 < edge.Count; i++) fine.Tube(Looks.GoldCord, [edge[i] + new Vector3(0, .003f, .005f), edge[i] + new Vector3(s * .010f, -.003f, .001f)], _ => .0012f, null, 4); }
        // White hairs on the edge.
        for (int i = 0; i < 46; i++) { float v = .46f + .20f * Maker.Dice(i, 714), half = 1.02f * Sqrt(Max(0, 1 - Pow((v - .42f) / .26f, 2))), u = (PI / 2 + half * (2 * Maker.Dice(i, 715) - 1)) / Tau; var at = o + Cloth((PI / 2 + (Maker.Dice(i, 716) < .5f ? -1 : 1) * half) / Tau, v); if (i % 3 == 0) at = o + Cloth(u, .675f); var way = Vector3.Normalize(new Vector3(Maker.Dice(i, 717) - .5f, .5f * Maker.Dice(i, 718) - .2f, .5f + Maker.Dice(i, 719))); fine.Stalk(Looks.Hemp, at, at + way * (.018f + .022f * Maker.Dice(i, 720)), .0009f, new Vector3(2.0f, 2.0f, 2.05f), new(0, -.006f, 0)); }
    }, 1.4f) { Casts = 0b0011, Plain = 12 };

    public static void Draw(Canvas canvas) { var at = Ground.On(Foot); if (canvas.Sees(at + new Vector3(0, .8f, 0), 1.4f, 70)) Hangs.Draw(canvas, Matrix4x4.CreateTranslation(at)); }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter == Chapter.Free) yield return new("fox.sling", Mouth, "Look into the sling", g => { g.Facts["fox.sling"] = "1"; g.Cue("cloth", Mouth, .4f); g.Tell("White hairs, and a hollow where somebody small lay rolled up. The seams are finer than those of a wedding dress.", 330); }) { Reach = 2.2f };
    }
    public static void Show() => MantisProject.Show.Add("sling", c => Hangs.Draw(c, Matrix4x4.Identity));
}
