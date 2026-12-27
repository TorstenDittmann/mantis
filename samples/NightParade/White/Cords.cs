using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// They fear children, since none has been born. A cord runs round the whole village, no higher than the breast of a child of six, and on it hang bells. Whoever comes in rings them,
/// and then everybody stops and looks at the place, but not at the face of a grown person.
/// </summary>
internal static class Cords
{
    public const float R = 42.6f, High = .80f; private const int Posts = 60, Sectors = 6;
    private sealed class State { public int Side, Dog, Rang = -99999; public Vector3 At; }
    private static readonly ConditionalWeakTable<ProjectGame, State> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>Where it rang, and how many ticks ago.</summary>
    public static (Vector3 At, int Since) Rang(ProjectGame w) => Games.TryGetValue(w, out var s) ? (s.At, (int)w.Tick - s.Rang) : (default, 99999);

    public static void Tick(ProjectGame w)
    {
        var s = Games.GetValue(w, _ => new()); var middle = Isle.Of("tokowa").At; if (Exact.Far(w.Hunter.Feet, middle) > 120) { (s.Side, s.Dog) = (0, 0); return; }
        void Through(Vector3 feet, ref int side) { int now = Exact.Far(feet, middle) < R ? -1 : 1; if (side != 0 && now != side && w.Tick - s.Rang > 60) { (s.At, s.Rang) = (feet, (int)w.Tick); w.Cue("cord-bells", feet + new Vector3(0, High, 0), 1); } side = now; }
        Through(w.Hunter.Feet, ref s.Side); Through(w.Dog.Feet, ref s.Dog);
    }

    private static float Dice(int k) => Maker.Dice(k, 1330);
    private static Vector2 At(int i) { float a = (i + .30f * (Dice(i % Posts) - .5f)) * Tau / Posts, r = R + .5f * (Dice(i % Posts + 100) - .5f); return new(Cos(a) * r, Sin(a) * r); }
    private static Vector3 Middle(int sector) { float a = (sector + .5f) * Tau / Sectors; return Yard.On(Cos(a) * R, Sin(a) * R); }
    private static readonly House[] Parts_ = [.. Enumerable.Range(0, Sectors).Select(sector => new House("tokowa-cord-" + sector, (m, fine, _) =>
    {
        m.Spare = fine.Spare = true; var from = Middle(sector); int each = Posts / Sectors;
        for (int i = sector * each; i < (sector + 1) * each; i++)
        {
            Vector2 a = At(i), b = At(i + 1); Vector3 On(float t, float up) { var p = Vector2.Lerp(a, b, t); return Yard.On(p.X, p.Y, up) - from; } var post = On(0, 0); float lean = .10f * (Dice(i + 200) - .5f);
            m.Timber(Looks.Damp, post - new Vector3(0, .15f, 0), post + new Vector3(lean, High + .16f, .08f * (Dice(i + 240) - .5f)), .062f, .055f, null, new(.78f, .72f, .66f), .004f); if (!m.Coarse) m.Lash(Looks.Rope, post + new Vector3(lean * .85f, High, 0), Vector3.UnitY, .040f, .007f, 3);
            // The cord sinks a little between two posts, and the bells hang where it is lowest.
            Vector3 Hang(float t) => On(t, High - .10f * 4 * t * (1 - t)); var line = new Vector3[9]; for (int k = 0; k <= 8; k++) line[k] = Hang(k / 8f); m.Tube(Looks.Rope, line, _ => .0085f, new(1.15f, 1.05f, .9f), 6);
            for (int k = 0; k < 9; k++)
            {
                float t = (k + .5f + .4f * (Dice(i * 9 + k) - .5f)) / 9; var p = Hang(t); if (k % 4 == 2) { var way = Vector3.Normalize(Hang(t + .02f) - Hang(t - .02f)); float turn = Atan2(-way.Z, way.X); Put(m, p, turn, q => Strip(q, .30f)); continue; }
                float r = .021f + .005f * Dice(i * 9 + k + 700); var c = p - new Vector3(0, r + .022f, 0); if (m.Coarse) { fine.Turned(Yard.Bronze, c, [new(0, -r), new(r, 0), new(r * .2f, r)], new Vector3(1.5f, 1.35f, 1.0f), 5); continue; } fine.Turned(Yard.Bronze, c, [new(0, -r), new(r * .72f, -r * .70f), new(r, -.05f * r), new(r * 1.07f, 0), new(r, .05f * r), new(r * .72f, r * .70f), new(r * .2f, r)], new Vector3(1.5f, 1.35f, 1.0f) * (.8f + .4f * Dice(i * 9 + k + 800)), 9); fine.Tube(Looks.Rope, [c + new Vector3(0, r * .9f, 0), p], _ => .0028f, null, 4); { float a0 = Dice(i + k) * 3; var d = new Vector3(Cos(a0), 0, Sin(a0)) * r * .75f; var q = c - new Vector3(0, r * .62f, 0); fine.Timber(Looks.Dark, q - d, q + d, .005f, .003f, null, null, 0); }
            }
        }
    }, 24) { Plain = 34 })];
    internal static House[] Pieces => Parts_;

    public static void Draw(Canvas canvas) { for (int i = 0; i < Sectors; i++) Parts_[i].Draw(canvas, Matrix4x4.CreateTranslation(Middle(i))); }
    public static void Solids(Plan plan) { for (int i = 0; i < Posts; i++) { var p = At(i); plan.Post(Yard.On(p.X, p.Y), .05f, .9f); } }
}
