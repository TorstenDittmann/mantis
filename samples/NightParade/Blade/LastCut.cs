using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>What lies about where a great one falls: how it flies, its colour, how large a piece is, whether some of it comes down from above, and whether it stays there.</summary>
internal sealed record Drift(Coat Air, Vector3 Tint, float Size = .05f, bool Above = false, bool Wet = false)
{
    public static readonly Drift Blossom = new(Coat.Cloth, new(.90f, .50f, .60f), .085f, true), Maple = new(Coat.Cloth, new(.66f, .15f, .04f), .10f, true), Bamboo = new(Coat.Straw, new(.40f, .46f, .16f), .13f, true),
        Snow = new(Coat.Paper, new(.95f, .97f, 1.0f), .09f, true), Rime = new(Coat.Ice, new(.62f, .80f, .92f), .09f, true), Water = new(Coat.Wood, new(.50f, .68f, .74f), .055f, false, true), Earth = new(Coat.Paper, new(.16f, .10f, .07f), .09f), Ash = new(Coat.Paper, new(.10f, .08f, .08f), .06f, true);
}

/// <summary>
/// The last blow of a hunt. It is the largest moment of it, and no film: whoever strikes it keeps their eyes and their feet.
/// The world stands still for longer than at any other cut. Then nothing is heard for a second, and all that lies about flies up in a ring and comes down slowly, also from the trees above. It stays there, so afterwards one sees where it happened.
/// How each of them falls they know themselves. A foe takes part in it with <see cref="Foe.Drifts"/>.
/// </summary>
internal sealed class LastCut
{
    /// <summary>For how many ticks the world stands still.</summary>
    public const int Holds = 20;
    private const int Many = 300, Lies = 60 * 60 * 8;
    private readonly record struct Fell(long Tick, Vector3 At, float Wide, Drift What);
    private readonly record struct One(Vector3 From, Vector3 Way, float Late, float Size, float Lands, Vector3 Rest, float Turn, int Shape);

    private static readonly ConditionalWeakTable<ProjectGame, LastCut> All = [];
    private static LastCut Of(ProjectGame w) => All.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => All.Remove(w);

    private readonly Dictionary<Foe, float> _had = []; private readonly List<Fell> _fell = [];
    /// <summary>Since the last one, in ticks. Whoever speaks then waits until one can hear it.</summary>
    public static long Since(ProjectGame w) => All.TryGetValue(w, out var l) && l._fell.Count > 0 ? w.Tick - l._fell[^1].Tick : 9999;

    /// <summary>After all blows of a tick: whoever had strength left and has none now has fallen, whatever it was that did it.</summary>
    public static void Tick(ProjectGame w)
    {
        if (w.Foes.Count == 0) return; var l = Of(w);
        foreach (var foe in w.Foes)
        {
            if (foe.Drifts is not { } what) continue; float had = l._had.GetValueOrDefault(foe); l._had[foe] = foe.Health; if (had <= 0 || foe.Health > 0) continue;
            if (l._fell.Count > 3) l._fell.RemoveAt(0); l._fell.Add(new(w.Tick, foe.RisesFrom.At, foe.RisesFrom.Wide, what)); foe.AtLast(); w.Stop(Holds); w.Quake(foe.Feet, .55f); w.Cue("last-blow", foe.Heart, 1);
        }
        if (l._had.Count > w.Foes.Count + 8) foreach (var gone in l._had.Keys.Where(f => !w.Foes.Contains(f)).ToArray()) l._had.Remove(gone);
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Dictionary<Fell, One[]> Known = [];
    private static float Floor(Vector3 p, float feet) => Ground.Floor(p with { Y = feet + .4f });

    private static One[] Throw(Fell f)
    {
        var all = new One[Many];
        for (int i = 0; i < Many; i++)
        {
            float R(int k) => (SeededNoise.Hash((int)f.Tick, 700 + i, k) & 0xffff) / 65535f; float a = R(1) * MathF.Tau; var out_ = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); bool above = f.What.Above && i % 3 == 0; float off = above ? 7 * MathF.Sqrt(R(2)) : f.What.Wet ? .3f + .7f * R(2) : .5f + 1.6f * R(2);
            if (!above) off += f.Wide; var from = f.At + out_ * off; from.Y = above ? f.At.Y + 3.6f + 3 * R(3) : Floor(from, f.At.Y) + .05f; float fast = f.What.Wet ? .5f + 3.2f * R(4) : 2 + 7 * R(4); var way = above ? out_ * .5f + new Vector3(0, -.6f, 0) : out_ * fast + new Vector3(0, f.What.Wet ? (f.Wide > 0 ? 5 : 3) + 5 * R(5) : 2 + 9 * R(5), 0);
            // The ring runs outwards: what lies farther away flies up later.
            var one = new One(from, way, above ? .25f + 1.3f * R(6) : (off - f.Wide) * .035f, f.What.Size * (f.Wide > 0 ? 1.8f : 1) * (.6f + .8f * R(7)), 0, default, R(8) * MathF.Tau, (int)(R(9) * 2.99f)); float t = .1f; var p = from; for (; t < 14; t += .05f) { p = Tufts.Way(from, way, f.What.Air, t); if (p.Y <= Floor(p, f.At.Y) + .01f) break; }
            all[i] = one with { Lands = t, Rest = p with { Y = Floor(p, f.At.Y) + .012f } };
        }
        return all;
    }

    private static readonly List<Instance>[] Lists = [[], [], []];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!All.TryGetValue(w, out var l)) return;
        foreach (var f in l._fell)
        {
            float age = (w.Tick - f.Tick + canvas.Turns) / 60; if (age < 0 || age * 60 > Lies || !canvas.Sees(f.At, 14, 60)) continue; if (!Known.TryGetValue(f, out var all)) { if (Known.Count > 8) Known.Clear(); Known[f] = all = Throw(f); }
            foreach (var list in Lists) list.Clear(); var tint = new Vector4(f.What.Tint, 1);
            foreach (var o in all)
            {
                float t = age - o.Late; if (t < 0) continue; bool lies = t >= o.Lands; if (lies && f.What.Wet) continue; float s = MathF.Min(t, o.Lands), flat = Math.Clamp((o.Lands - s) * 4, 0, 1); var at = lies ? o.Rest : Tufts.Way(o.From, o.Way, f.What.Air, s);
                // Nothing of it flies right before the eyes.
                float size = o.Size * Math.Clamp((Vector3.Distance(at, canvas.Eye) - .5f) / 1.5f, .05f, 1); var turn = Matrix4x4.CreateFromYawPitchRoll(o.Turn + s * 1.6f, MathF.Sin(o.Turn + s * 4) * 1.2f * flat, MathF.Cos(o.Turn * 2 + s * 3.3f) * 1.1f * flat);
                // Water is drawn as strokes along the way that they fly.
                if (f.What.Wet)
                {
                    var on = Tufts.Way(o.From, o.Way, f.What.Air, s + .02f) - at; var seen = Vector3.Normalize(canvas.Eye - at); float fast = on.Length() / .02f;
                    Lists[0].Add(new(Paint.Facing(at, seen, Vector3.Normalize(on), size, size * (3 + .95f * fast)), tint * new Vector4(new Vector3(.7f + .7f * (o.Turn % 1)), 1))); continue;
                }
                Lists[o.Shape].Add(new(turn * Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), tint * new Vector4(new Vector3(.8f + .4f * (o.Turn % 1)), 1)));
            }
            if (f.What.Wet)
            {
                if (Lists[0].Count > 0) canvas.Scene.Batches.Add(new(Give.Gash, [.. Lists[0]]) { Id = "drift", Passes = RenderPass.Color });
                // Where it came down the earth is dark for a while.
                float wet = Easing.Smooth((age - .5f) / .8f) * (1 - Easing.Smooth((age - 70) / 40)); if (wet > .02f && f.Wide == 0) for (int i = 0; i < 11; i++) { var o = all[i]; if (o.Lands < .2f) continue; float a = o.Turn, r = (.35f + .45f * (o.Turn * 7 % 1)) * wet; canvas.Scene.Batches.Add(new(Paint.Blots[i % 3], [new(Paint.Facing(o.Rest, Vector3.UnitY, new(MathF.Sin(a), 0, MathF.Cos(a)), r, r), new(f.What.Tint * .34f, 1))]) { Id = "wet", Passes = RenderPass.Color }); }
                continue;
            }
            var shapes = Tufts.Shapes(f.What.Air); for (int i = 0; i < 3; i++) if (Lists[i].Count > 0) { canvas.Scene.Batches.Add(new(shapes[i], [.. Lists[i]]) { Id = "drift", Passes = RenderPass.Color }); }
        }
    }
}
