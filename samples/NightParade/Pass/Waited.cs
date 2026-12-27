using System.Numerics;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// Beside the road below the shut gate lie seven places where somebody has made a fire. Whoever fled from the valley waited here to be let in, and every few days they moved a little nearer. The first fires are far
/// apart and grown over, the last ones lie close together, and in the last one there is still an ember. A mat, a bowl and the sandals of a child are left beside it. Nobody is there.
/// </summary>
internal static class Waited
{
    private const int Road = 4, Count = 7;
    private static float Dice(int i, uint of) => Maker.Dice(i, of);
    private static readonly Lazy<(Vector3 At, float Turn)[]> Fires = new(() => [.. ((IEnumerable<(float S, float Off)>)[(430, 2.7f), (446, -2.8f), (459, 2.6f), (470, 3.1f), (478.5f, 2.5f), (485, 3.0f), (490.5f, 2.55f)]).Select(f => { var at = Roadside.On(Road, f.S, f.Off); var to = Roadside.On(Road, f.S) - at; return (at, Atan2(to.X, to.Z)); })]);
    public static Vector3 Middle => Fires.Value[4].At;
    private static Matrix4x4 Place(int k) => Matrix4x4.CreateRotationY(Fires.Value[k].Turn) * Matrix4x4.CreateTranslation(Fires.Value[k].At);

    private static readonly House[] Burnt = [.. Enumerable.Range(0, Count).Select(k => new House("waited-fire-" + k, (m, fine, _) =>
    {
        // A ring of stones out of the ditch, black on their inner side, and what has not burnt.
        int n = 8 + k % 3; for (int i = 0; i < n; i++) { if (k < 3 && Dice(k * 11 + i, 3501) < .22f) continue; float a = i * Tau / n + .2f * Dice(k * 11 + i, 3502), r = .40f + .05f * Dice(k * 11 + i, 3503), size = .17f + .08f * Dice(k * 11 + i, 3504); m.Stone(Looks.Field, new(Cos(a) * r, size * .22f, Sin(a) * r), new(size * 1.2f, size * .85f, size), a, .8f, new(.42f + .16f * Dice(k * 11 + i, 3505)), 12); }
        m.Sheet(Looks.Loam, (u, v) => new(Cos(u * Tau) * v * .36f, .035f * (1 - v * v) + .010f * Maker.Wave(Cos(u * Tau) * v * 6, Sin(u * Tau) * v * 6, 3506) + .008f, Sin(u * Tau) * v * .36f), 24, 5, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .4f, Sin(u * Tau) * v * .4f), (_, _) => new(k == Count - 1 ? .55f : .28f, k == Count - 1 ? .54f : .27f, k == Count - 1 ? .52f : .25f, 1));
        for (int i = 0; i < 5; i++) { float a = i * 1.26f + k, l = .16f + .16f * Dice(k * 7 + i, 3507); m.Log(Looks.Dark, new(Cos(a) * .05f, .055f + .014f * i, Sin(a) * .05f), new(Cos(a) * (.05f + l), .035f + .02f * (i % 2), Sin(a) * (.05f + l)), .026f, .019f, new(0, .006f, 0), null, .12f, 8); }
        // A stone to sit on, and for some a second one, smaller.
        m.Stone(Looks.Field, new(-.62f, .07f, -.52f), new(.44f, .24f, .34f), k, .55f, new(.62f), 16); if (k % 2 == 0) m.Stone(Looks.Field, new(.26f, .05f, -.80f), new(.26f, .16f, .22f), k + 2, .55f, new(.6f), 14);
        if (k is 2 or 4 or 6)
        {
            // Two forks, a pole and a mat over it, against the wind from the pass. The older ones have come down.
            float down = k == 2 ? .75f : k == 4 ? .30f : 0, high = 1.02f * (1 - down) + .10f; foreach (int s in (int[])[-1, 1]) m.Log(Looks.Damp, new(s * .82f, -.1f, -1.02f), new(s * (.80f + .3f * down * (s + 1)), high, -1.02f + .35f * down), .024f, .019f, default, null, .08f, 8); m.Log(Looks.Bamboo, new(-1.0f, high, -1.0f + .35f * down), new(1.0f, high * (1 - .5f * down) + .02f, -1.0f + .35f * down), .020f, .017f, default, null, .02f, 8);
            m.Sheet(Looks.Grey, (u, v) => { float x = (u - .5f) * 1.72f, y = high * (1 - .5f * down * u); return new(x, .015f + .05f * Dice((int)(u * 120), 3509) * (1 - v) + (y + .012f) * v + .02f * Sin(u * 9 + v * 4) * (1 - v), -1.0f + .35f * down - (.78f) * (1 - v) - .04f * Sin(v * PI)); }, 120, 22, new(0, .5f, 1), (u, v) => new(u * 1.7f, v * 1.2f), (u, v) => new(Vector3.Lerp(new(1.5f, 1.25f, .85f), new(.72f, .66f, .54f), Dice((int)(u * 120), 3510)) * (.65f + .35f * v) * (.82f + .18f * Sin(v * 40)), 1), null, k == 6 ? null : (u, v) => Maker.Wave(u * 5, v * 5, 3508 + (uint)k) > (k == 2 ? .18f : .42f));
        }
        if (k != Count - 1) return;
        Things.Put(m, new(-.30f, .012f, -1.12f), .3f, q => Things.Bowl(q, Looks.Bowl, .062f, .055f, new(.62f, .56f, .48f))); foreach (int s in (int[])[-1, 1]) { int e = s; Things.Put(fine, new(.42f + e * .052f, .006f, -.50f + .012f * e), -PI / 2 + .06f * e, q => Things.Sandal(q, .145f)); }
        for (int i = 0; i < 6; i++) { float a = i * 2.4f, d = .035f + .02f * i; fine.Stone(Looks.Ember, new(Cos(a) * d, .050f, Sin(a) * d), new(.036f, .022f, .030f), a, .8f, null, 8); }
    }, 1.9f))];

    public static IEnumerable<Action> Parts() { foreach (var h in Burnt) yield return () => { while (h.Ahead()) { } }; }
    public static void Solids(Plan plan) { for (int k = 0; k < Count; k++) plan.Post(Fires.Value[k].At, .40f, .16f); }
    public static bool Stands(Vector3 p, float more) { foreach (var (at, _) in Fires.Value) { float dx = p.X - at.X, dz = p.Z - at.Z, r = .9f + more; if (dx * dx + dz * dz < r * r) return true; } return false; }
    public static bool Warm(ProjectGame w, Vector3 at) => Vector3.Distance(at, Fires.Value[^1].At) < 1.1f;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        for (int k = 0; k < Count; k++) if (canvas.Sees(Fires.Value[k].At, 1.8f, 150)) Burnt[k].Draw(canvas, Place(k));
        var last = Fires.Value[^1].At; if (canvas.Sees(last, 3, 60)) canvas.Lights.Add(LocalLight.Point(last + new Vector3(0, .38f, 0), new Vector3(1, .36f, .10f) * (.010f * Candle.Flicker(canvas.Time * .5f, 41)), 2.4f));
    }

    /// <summary>waited:first, waited:row and waited:last.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "row"; var to = Fires.Value[word == "first" ? 0 : word == "last" ? Count - 1 : 4].At; var from = Roadside.On(Road, Roadside.Along(Road, to).S - (word == "row" ? 14 : 2.6f), .2f); var d = to - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
