using System.Numerics;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>What the village has put beside the road for a dead hunter: rice with the sticks upright in it, a post on which nobody has written yet, and sandals for the way.</summary>
internal static class Offering
{
    /// <summary>Halfway between the last lantern and the tables, on the side of the hill.</summary>
    private static readonly Lazy<(Vector3 At, Vector3 On)> Place = new(() =>
    {
        var bed = Isle.Beds.First(); var from = Wake.Lantern; var to = Wake.On(0, 0); int i = Enumerable.Range(1, bed.Count - 2).MinBy(k => Far(bed[k], Vector3.Lerp(from, to, .48f)));
        var on = Unit(Flat(bed[i + 1] - bed[i - 1])); if (Dot(on, to - bed[i]) < 0) on = -on; return (Ground.On(bed[i] + Scale(Right(on), 2.1f)), on);
    });
    public static Vector3 At => Place.Value.At;
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free && !Bride.Waits(w);

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w) || w.Fact("sandals") != "" || Far(w.Hunter.Feet, At) > 6) yield break;
        // They are of new straw, and make no sound. At the tables one is heard later in them.
        yield return new("road.sandals", At + new Vector3(0, .12f, 0), "Take the sandals", g => { g.Facts["sandals"] = "1"; g.Cue("cloth", At, .7f); g.Tell("They fit.", 170); }) { Reach = 2.4f };
    }

    internal static void Sandal(Maker m, float side) => m.Sheet(Looks.Rope, (u, v) => { float a = v * Tau_, z = (u - .5f) * .245f, w = .047f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(u * 2 - 1), 3.5f))) * (1 + .15f * u); return new(MathF.Cos(a) * w, .011f + MathF.Sin(a) * .010f + .0022f * MathF.Sin(u * 120), z); }, 60, 14, Vector3.UnitY, (u, v) => new(u * .9f, v * .4f), (_, _) => new(1.0f, .88f, .62f, 1), (u, v, n) => Vector3.Dot(n, new(MathF.Cos(v * Tau_), MathF.Sin(v * Tau_), 0)) < 0 ? -n : n);
    private const float Tau_ = MathF.Tau;
    private static readonly House Goods = new("offering", (m, fine, _) =>
    {
        // Two flat stones carry a board, and the post stands behind it a little askew.
        foreach (int s in (int[])[-1, 1]) m.Slab(Looks.Field, new(s * .24f, .012f, 0), new(.17f, .07f, .24f), .03f, new(.62f, .62f, .58f), 5 + s);
        m.Timber(Looks.Hinoki, new(-.42f, .062f, 0), new(.42f, .062f, .008f), .27f, .024f, Vector3.UnitZ, null, .001f); m.Timber(Looks.Hinoki, new(.05f, -.12f, -.34f), new(.085f, 1.18f, -.36f), .105f, .105f, Vector3.UnitZ, null, .002f);
        m.Turned(Looks.Celadon, new(-.25f, .075f, .01f), [new(0, .010f), new(.030f, .012f), new(.054f, .030f), new(.064f, .062f), new(.067f, .063f), new(.068f, .060f), new(.058f, .028f), new(.034f, .004f), new(.030f, 0), new(0, 0)], null, 28);
        m.Turned(Looks.Cake, new(-.25f, .075f, .01f), [new(0, .108f), new(.022f, .104f), new(.044f, .088f), new(.058f, .066f), new(.061f, .055f)], null, 24);
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Red, [new(-.25f + s * .009f, .150f, .01f), new(-.25f + s * .016f, .325f, .004f + s * .004f)], _ => .0032f, null, 8, null, 0, true);
        // Two sticks of incense, burnt down in a dish of ash.
        m.Turned(Looks.Jar, new(-.02f, .075f, .03f), [new(0, .004f), new(.034f, .004f), new(.043f, .036f), new(.039f, .037f), new(.036f, .028f), new(0, .030f)], null, 24); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Ash, [new(-.02f + s * .008f, .100f, .03f), new(-.02f + s * .012f, .150f + .02f * s, .032f)], _ => .0013f, null, 6);
    }, 1);
    private static readonly House Sandals = new("offering-sandals", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { var at = Matrix4x4.CreateRotationY(s * .09f) * Matrix4x4.CreateTranslation(.23f + s * .062f, .076f, .012f * s); Things.Put(m, at.Translation, s * .09f, q => { Sandal(q, s); foreach (int k in (int[])[-1, 1]) q.Tube(Looks.Hemp, [new(0, .022f, .070f), new(k * .022f, .052f, .034f), new(k * .038f, .042f, -.022f), new(k * .041f, .020f, -.062f)], _ => .0048f, new(.80f, .74f, .60f), 9); }); }
    }, 1);

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!There(w) || !canvas.Sees(At, 2, 70)) return; var on = Place.Value.On; var face = -Right(on); var at = Matrix4x4.CreateRotationY(MathF.Atan2(face.X, face.Z)) * Matrix4x4.CreateTranslation(At);
        Goods.Draw(canvas, at); if (w.Fact("sandals") == "") Sandals.Draw(canvas, at);
    }
}
