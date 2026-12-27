using System.Numerics;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// The charcoal burner sells beside the road, and nobody stands there. Sacks, a scale, and a bowl for the money with more in it than anybody would dare to leave. Whoever once sat at a fire where one's thoughts
/// were said aloud does not steal in this wood. On the board there is no price, only an open eye.
/// </summary>
internal static class Stall
{
    private const int Road = 3;
    private static float Dice(int i, uint of) => Maker.Dice(i, of);
    private static readonly Lazy<(Vector3 At, float Turn)> Where = new(() => { var at = Roadside.On(Road, 357, -2.7f); var to = Roadside.On(Road, 357) - at; return (at, Atan2(to.X, to.Z)); });
    public static Vector3 Middle => Where.Value.At;
    private static readonly Look Coal = new("castiron", new Wear(.1f, 0) { Uneven = .8f, Tint = new(.10f, .10f, .105f, 1) }), Copper = new("lacquer", default) { Plain = new(new(.30f, .150f, .070f, 1), .35f, .42f) }, Paint = new("lacquer", default) { Plain = new(new(.012f, .011f, .010f, 1), 0, .85f) };

    private static readonly House Stand = new("coal-stall", (m, fine, _) =>
    {
        // Four posts with the bark on them and a roof of bark that stones hold down.
        foreach (int s in (int[])[-1, 1]) foreach (int t in (int[])[-1, 1]) m.Log(Looks.Damp, new(s * .92f, -.4f, t * .46f), new(s * .90f, t > 0 ? 1.86f : 1.62f, t * .46f), .046f, .038f, new(.012f * s, 0, .01f * t), null, .07f, 10);
        foreach (int s in (int[])[-1, 1]) m.Log(Looks.Damp, new(s * .90f, 1.60f, -.70f), new(s * .90f, 1.92f, .74f), .034f, .030f, default, null, .05f, 8); foreach (float z in (float[])[-.46f, .46f]) m.Log(Looks.Damp, new(-1.12f, z > 0 ? 1.82f : 1.61f, z), new(1.12f, z > 0 ? 1.83f : 1.60f, z), .032f, .029f, default, null, .05f, 8);
        for (int i = 0; i < 8; i++) { float x = -1.05f + i * .30f, slip = .05f * (Dice(i, 3601) - .5f); m.Timber(Looks.Shingle, new(x, 1.615f + .014f * (i % 2), -.78f + slip), new(x, 1.965f + .014f * (i % 2), .82f + slip), .325f, .016f, Vector3.UnitX, new Vector3(.52f + .25f * Dice(i, 3602)), .008f, default, .01f); }
        for (int i = 0; i < 5; i++) { float x = -.9f + i * .45f, z = i % 2 == 0 ? .42f : -.35f; m.Stone(Looks.Field, new(x, 1.79f + .218f * z + .075f, z), new(.20f, .10f, .16f), i, .7f, new(.6f), 12); }
        // The shelf, and six sacks of straw on it and below it, bound twice, with charcoal looking out at both ends.
        foreach (float z in (float[])[-.30f, .0f, .30f]) m.Timber(Looks.Damp, new(-1.0f, .60f, z), new(1.0f, .60f, z), .28f, .030f, Vector3.UnitZ, new Vector3(.8f + .2f * Dice((int)(z * 10) + 5, 3603)));
        void Sack(Vector3 at, float turn, int k) => Things.Put(m, at, turn, q =>
        {
            const float l = .30f, r = .125f; q.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, x = (v * 2 - 1) * l, w = r * (1 - .16f * Exp(-Pow((Abs(x) - .14f) / .03f, 2))) * (1 - .22f * Pow(Abs(x) / l, 6)) * (1 + .03f * Sin(a * 23 + k)); return new(x, r + Sin(a) * w * .92f, Cos(a) * w); }, 56, 20, Vector3.UnitY, (u, v) => new(v * .6f, u * .8f), (u, v) => new(new Vector3(.80f, .68f, .46f) * (.8f + .2f * Sin(u * Tau * 23)), 1), (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(0, Sin(a), Cos(a))) < 0 ? -n : n; });
            foreach (int s in (int[])[-1, 1]) { for (int i = 0; i < 9; i++) { float a = i * 2.4f, d = .080f * Sqrt(i / 8f); q.Log(Coal, new(s * (l - .09f), r + Sin(a) * d, Cos(a) * d), new(s * (l + .012f + .022f * Dice(k * 9 + i, 3604)), r + Sin(a) * d * 1.04f, Cos(a) * d * 1.04f), .021f, .020f, default, null, .1f, 8); } q.Lash(Looks.Rope, new(s * .14f, r, 0), Vector3.UnitX, r * .84f, .007f, 2); }
        });
        Sack(new(-.56f, .615f, -.18f), .04f, 1); Sack(new(-.55f, .615f, .10f), -.05f, 2); Sack(new(-.55f, .845f, -.04f), .08f, 3); for (int i = 0; i < 3; i++) Sack(new(-.45f + .02f * i, .02f + (i == 2 ? .23f : 0), i == 2 ? -.02f : -.17f + i * .29f), .03f * i, 4 + i); Sack(new(.42f, .02f, .02f), 1.1f, 7);
        // The bowl for the money. It is heaped, and three have fallen beside it.
        Vector3 bowl = new(.42f, .616f, .16f); Things.Put(m, bowl, 0, q => Things.Bowl(q, Looks.Bowl, .115f, .062f, new(.50f, .46f, .42f))); for (int i = 0; i < 46; i++) { float a = i * 2.4f, d = .088f * Sqrt(Dice(i, 3605)), y = .038f + .040f * (1 - d / .09f) * Dice(i, 3606) + .0008f * i; var tilt = Vector3.Normalize(new Vector3(.5f * (Dice(i, 3607) - .5f), 1, .5f * (Dice(i, 3608) - .5f))); var at = bowl + new Vector3(Cos(a) * d, y, Sin(a) * d); fine.Tube(Copper, [at, at + tilt * .0028f], _ => .0125f, new Vector3(.6f + .6f * Dice(i, 3609)), 12, caps: true); }
        for (int i = 0; i < 3; i++) { var at = new Vector3(.58f + .05f * i, .6165f, .24f - .07f * i); fine.Tube(Copper, [at, at + new Vector3(0, .0028f, 0)], _ => .0125f, null, 12, caps: true); }
        // A scale hangs from the roof, with a stone in one of its pans.
        Vector3 hook = new(.52f, 1.66f, .36f), beam = new(.52f, 1.36f, .36f); fine.Cord(Looks.Hemp, .003f, hook, beam); m.Log(Looks.Hinoki, beam + new Vector3(-.24f, .012f, 0), beam + new Vector3(.24f, -.012f, 0), .010f, .008f, default, new(.6f, .48f, .36f), .02f, 8);
        foreach (int s in (int[])[-1, 1]) { var end = beam + new Vector3(s * .23f, -s * .011f, 0); var pan = end - new Vector3(0, .26f, 0); for (int i = 0; i < 3; i++) { float a = i * Tau / 3; fine.Cord(Looks.Hemp, .0016f, end, pan + new Vector3(Cos(a) * .072f, .006f, Sin(a) * .072f)); } m.Turned(Copper, pan, [new(0, 0), new(.050f, .003f), new(.078f, .014f), new(.074f, .015f), new(.048f, .006f), new(0, .003f)], new(.7f), 24, null, .001f); if (s > 0) m.Stone(Looks.Pebble, pan + new Vector3(0, .022f, 0), new(.06f, .04f, .05f), 1, .3f, new(.6f), 12); }
        // The board: an open eye in charcoal, by somebody who cannot draw and has been looked at.
        Vector3 middle = new(-.42f, 1.42f, .50f); m.Box(Looks.Cedar, new(.42f, .34f, .022f), middle, null, .004f); foreach (int s in (int[])[-1, 1]) fine.Cord(Looks.Hemp, .003f, middle + new Vector3(s * .15f, .16f, .005f), new(-.42f + s * .13f, 1.80f, .47f)); Vector3 On(float x, float y) => middle + new Vector3(x, y, .0125f);
        void Line(float thick, params Vector3[] way) => fine.Tube(Paint, way, t => thick * (.45f + .55f * Sin(PI * Min(1, t * .9f + .12f))), null, 5);
        foreach (int s in (int[])[-1, 1]) Line(.0070f, [.. Enumerable.Range(0, 17).Select(i => { float t = i / 16f, x = -.150f + .305f * t; return On(x, s * (s > 0 ? .088f : .062f) * Pow(Sin(PI * t), .8f) + .006f * Sin(x * 40)); })]); Line(.0058f, [.. Enumerable.Range(0, 21).Select(i => { float a = .5f + i * 6.0f / 20; return On(.006f + Cos(a) * .054f, .012f + Sin(a) * .052f); })]); fine.Stone(Paint, On(.008f, .012f), new(.046f, .046f, .004f), 0, .25f, null, 12); Line(.0052f, On(-.135f, .088f), On(-.06f, .124f), On(.03f, .130f), On(.13f, .098f));
    }, 1.6f) { Plain = 9 };

    public static IEnumerable<Action> Parts() { yield return () => { while (Stand.Ahead()) { } }; }
    public static void Solids(Plan plan) => plan.Box(Where.Value.At, new(1.95f, 1.6f, 1.0f), Where.Value.Turn, new(1, 1, 1, 0));
    public static bool Stands(Vector3 p, float more) { var at = Where.Value.At; float dx = p.X - at.X, dz = p.Z - at.Z, r = 1.25f + more; return dx * dx + dz * dz < r * r; }
    public static void Draw(Canvas canvas, ProjectGame w) { var (at, turn) = Where.Value; if (canvas.Sees(at, 2, 170)) Stand.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at)); }
    /// <summary>stall:road from some steps away, stall:close before it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words) { var to = Where.Value.At; var from = words.Length > 1 && words[1] == "close" ? Roadside.On(Road, 357, -.9f) : Roadside.On(Road, 350, .4f); var d = to - from; return (from, Math.Atan2(-d.X, -d.Z)); }
}
