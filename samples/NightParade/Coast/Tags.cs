using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Coast;

/// <summary>
/// The board on Isa's back wall. A tag hangs there for everyone who goes out: its painted side says that they are in, and its black side that they are at sea. The upper row has been black for nine years, until
/// their boat is bailed out. Whoever owns a boat has a tag in the lower row. Facts: "tags.seen" is how many of the upper row have been turned over, "tags.out" says that the hunter has turned their own to sea.
/// </summary>
internal static class Tags
{
    private const int Six = 6, Own = 12, Turns = 24, Holds = 190, Sways = 50;
    private const float High = .25f, Wide = .15f, Gap = .205f;
    /// <summary>The middle of the board, in the numbers of the house.</summary>
    private static Vector3 Board => new(-1.02f, Isa.Floor + 1.30f, -Farmhouse.Ken * 1.5f + .135f);
    private static Matrix4x4 On => Matrix4x4.CreateScale(1.15f) * Matrix4x4.CreateTranslation(Board) * Isa.Home.Place;
    /// <summary>Where the cord of each tag goes over its nail.</summary>
    private static Vector3 Nail(int i) => i < Six ? new((i - 2.5f) * Gap, .345f, .045f) : new((i - Six - 3) * Gap * .93f, -.035f, .045f);

    private sealed class Now { public int Tag = -1, T, Says = -1; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static int Seen(ProjectGame w) => int.TryParse(w.Fact("tags.seen"), out int n) ? n : 0;
    private static Vector3 World(Vector3 at) => Vector3.Transform(at, On);

    /// <summary>What is painted on the six, in the order of the board.</summary>
    private static readonly string[] Lines =
    [
        "A pipe. The same one lies beside the fire.", "An octopus with seven arms.", "A moon, painted over the name of an older boat.",
        "A child has painted this one. It is a whale, or a shoe.", "A heron. The knot in the cord is Isa's.", "There is nothing on this one yet."
    ];
    private static bool Settled(ProjectGame w) => Lend.Done(w) == "settled"; private static bool Gone(ProjectGame w) => Lend.Done(w) == "killed";
    /// <summary>Whether the painted side of a tag is to be seen while nobody touches it.</summary>
    private static bool In(ProjectGame w, int i) => i < Six ? Settled(w) : i == Own ? w.Fact("tags.out") == "" : i is not (7 or 10) || w.Hour is < 6.4f or > 16.4f || Neighbours.Of(w).Now == Neighbours.Hours.Rain;
    private static bool Hangs(ProjectGame w, int i) => i < Six ? !Gone(w) : i < Own || Mine.Owned(w);

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) return; if (n.Says > 0 && w.VoiceTicks <= 0 && --n.Says == 0 && Neighbours.Of(w)["isa"] is { Settled: true }) w.Speak("“I turn them when they come in,” says Isa.", 300);
        if (n.Tag < 0) return; n.T++; var at = World(Nail(n.Tag)); bool back = n.Tag < Six && !Settled(w);
        if (back && n.T == Turns + Holds) w.Cue("rope", at, .2f); if (n.T == (back ? 2 * Turns + Holds : Turns)) w.Cue("little-knock", at, .5f); if (n.T >= Turns + Holds + Turns + Sways) n.Tag = -1;
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Running != null || w.Rival != null) yield break; if (Games.TryGetValue(w, out var is_) && is_.Tag >= 0 && is_.T < Turns + Holds + Turns) yield break;
        if (Vector3.Distance(World(default), w.Hunter.Feet) > 4) yield break; int next = Seen(w) % Six; void Takes(ProjectGame g, int i) { var n = Games.GetValue(g, _ => new()); (n.Tag, n.T) = (i, 0); g.Cue("wood", World(Nail(i)), .35f); }
        if (!Gone(w)) yield return new("isa.tags", World(Nail(next) - new Vector3(0, .15f, 0)), Settled(w) ? "Look at the other side" : "Turn a black one over", g =>
        {
            Takes(g, next); g.Facts["tags.seen"] = $"{Seen(g) + 1}"; g.Tell(Settled(g) ? "The black has been scrubbed off." : Lines[next], 230); if (Seen(g) == 2 && !Settled(g)) Games.GetValue(g, _ => new()).Says = 150;
        }) { Reach = 2.3f };
        if (Mine.Owned(w)) yield return new("isa.tag", World(Nail(Own) - new Vector3(0, .15f, 0)), w.Fact("tags.out") == "" ? "Turn yours to sea" : "Turn yours to the shore", g =>
        {
            Takes(g, Own); if (!g.Facts.Remove("tags.out")) g.Facts["tags.out"] = "1"; if (g.Fact("tags.own") == "") { g.Facts["tags.own"] = "1"; g.Tell("There is a dog's paw on it. The paint is still soft.", 230); }
        }) { Reach = 2.3f };
    }
    /// <summary>"tags" before the board, "tags:2:60" with the third one in the hand for so many ticks, "tags:own" and "tags:settled" later on.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        foreach (string word in words) { if (word == "own") w.Facts["boat.mine"] = "1"; if (word == "settled") w.Facts["ladle.end"] = w.Facts["hunt.ladle"] = "settled"; }
        if (words.Length > 1 && int.TryParse(words[1], out int tag)) { w.Facts["tags.seen"] = $"{tag + 1}"; var n = Games.GetValue(w, _ => new()); (n.Tag, n.T) = (tag, words.Length > 2 ? int.Parse(words[2]) : 0); }
        var at = Isa.Home.On(-.75f, Isa.Floor, -1.15f); var to = World(default) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Paint = new("cedar", new Wear(.22f, .2f) { Uneven = .6f, Tint = new(1, 1, 1, .93f) }), Pale = new("cedar", new Wear(.45f, .3f) { Uneven = .9f, Tint = new(.92f, .88f, .80f, 1) });
    private static readonly Vector3 Ochre = new(.86f, .52f, .15f), Ink = new(.045f, .075f, .17f), Soot = new(.030f, .027f, .036f);
    private static readonly House Back = new("coast-tags", (m, _, _) =>
    {
        // Three planks of a boat, still bent, and a row of nails on each batten.
        for (int i = 0; i < 3; i++) m.Timber(Pale, new(-.76f - .03f * i, .27f - i * .265f, 0), new(.75f + .04f * (2 - i), .275f - i * .265f, 0), .258f, .030f, Vector3.UnitY, new Vector3(1, .97f, .90f) * (2.5f + .35f * i), .004f, new(0, .012f, 0), .008f);
        foreach (float y in (float[])[.345f, -.035f]) { m.Timber(Looks.Smoked, new(-.68f, y, .022f), new(.68f, y, .022f), .048f, .022f, Vector3.UnitY, null, .002f); }
        for (int i = 0; i <= Own; i++) { var at = Nail(i); m.Tube(Looks.Iron, [at - new Vector3(0, 0, .02f), at + new Vector3(0, .003f, .022f)], _ => .0045f, null, 6, null, 0, true); }
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .008f, new Vector3(s * .55f, .38f, 0), new Vector3(s * .50f, .52f, -.03f), new Vector3(s * .46f, .60f, -.05f));
    }, 1) { Layers = 0 };

    private static void Blot(Maker m, float x, float y, float wide, float high, Vector3 tint, float lift = 0, float turn = 0) => m.Sheet(Paint, (u, v) => { float a = u * Tau, r = v * (1 + .05f * Sin(a * 3 + x * 90)); float p = r * wide * Cos(a), q = r * high * Sin(a); return new(x + p * Cos(turn) - q * Sin(turn), y + p * Sin(turn) + q * Cos(turn), .0085f + lift); }, 18, 2, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(tint, 1));
    /// <summary>One stroke of a broad brush, which ends thin.</summary>
    private static void Stroke(Maker m, float thick, params Vector2[] way) => m.Sheet(Paint, (u, v) =>
    {
        float t = u * (way.Length - 1); int i = Min((int)t, way.Length - 2); Vector2 P(int k) => way[Math.Clamp(k, 0, way.Length - 1)]; var at = Curve(P(i - 1), P(i), P(i + 1), P(i + 2), t - i); var next = Curve(P(i - 1), P(i), P(i + 1), P(i + 2), t - i + .02f); var go = Vector2.Normalize(next - at);
        float w = thick * 1.25f * (1 - .55f * u * u) * (v - .5f); return new(at.X - go.Y * w, at.Y + go.X * w, .0092f);
    }, 16, 1, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(Ink, 1));
    private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    private static int Min(int a, int b) => Math.Min(a, b);

    /// <summary>A tag hangs from the origin: a board with a point like a bow, ochre on its painted side (+Z) and charred on the other.</summary>
    private static readonly House[] All = [.. Enumerable.Range(0, Own + 1).Select(i => new House($"coast-tag-{i}", (m, _, _) =>
    {
        const float top = -.045f, mid = top - High * .28f, low = top - High, w = Wide / 2, d = .007f; Vector2[] edge = [new(0, top), new(w * .62f, top - .030f), new(w, mid), new(w * .94f, low), new(-w * .94f, low), new(-w, mid), new(-w * .62f, top - .030f)];
        var middle = new Vector2(0, mid - .05f); foreach (int s in (int[])[-1, 1]) { var tone = (s > 0 ? Ochre : Soot) * (.90f + .18f * Maker.Dice(i, 1601)); m.Sheet(Paint, (u, v) => { float t = u * edge.Length; int k = (int)t % edge.Length; var p = Vector2.Lerp(middle, Vector2.Lerp(edge[k], edge[(k + 1) % edge.Length], t - (int)t), v); return new(p.X, p.Y, s * d); }, edge.Length * 2, 1, new(0, 0, s), (u, v) => new(u, v), (_, v) => new(tone * (1 - .22f * v), 1)); }
        m.Sheet(Paint, (u, v) => { float t = u * edge.Length; int k = (int)t % edge.Length; var p = Vector2.Lerp(edge[k], edge[(k + 1) % edge.Length], t - (int)t); return new(p.X, p.Y, (v * 2 - 1) * d); }, edge.Length * 2, 1, Vector3.UnitX, (u, v) => new(u, v), (_, _) => new(new Vector3(.34f, .20f, .09f), 1), (u, _, n) => { var p = edge[(int)(u * edge.Length) % edge.Length] - middle; return Vector3.Dot(n, new(p, 0)) < 0 ? -n : n; });
        m.Tube(Looks.Rope, [new(0, .004f, 0), new(-.016f, -.03f, 0), new(0, top - .022f, d + .002f), new(.016f, -.03f, 0), new(0, .004f, 0)], _ => .0036f, null, 5);
        const float y = low + .085f; var whole = m; m = new() { Coarse = whole.Coarse }; switch (i)
        {
            case 0: Stroke(m, .011f, new(-.050f, y + .035f), new(-.01f, y + .012f), new(.030f, y - .010f)); Blot(m, .036f, y + .002f, .014f, .019f, Ink, 0, .3f); Blot(m, .038f, y + .050f, .007f, .010f, Ink); break;
            case 1: Blot(m, 0, y + .035f, .028f, .034f, Ink); foreach (int s in (int[])[-1, 1]) Blot(m, s * .011f, y + .032f, .0055f, .0055f, Ochre, .001f); for (int k = 0; k < 7; k++) { float a = (k - 3) * .019f; Stroke(m, .011f, new(a * .5f, y + .010f), new(a * 1.05f, y - .022f), new(a * 1.02f + .010f * (k % 2 * 2 - 1), y - .048f)); } break;
            case 2: Blot(m, 0, y + .01f, .046f, .046f, Ink); Blot(m, .017f, y + .024f, .038f, .038f, Ochre * .95f, .001f); break;
            case 3: Blot(m, .006f, y, .044f, .024f, Ink, 0, .12f); Stroke(m, .016f, new(-.030f, y), new(-.052f, y + .020f), new(-.046f, y + .045f)); Stroke(m, .012f, new(-.046f, y + .010f), new(-.062f, y + .012f)); Blot(m, .030f, y + .010f, .006f, .006f, Ochre, .001f); break;
            case 4: Blot(m, .012f, y + .002f, .032f, .017f, Ink, 0, -.35f); Stroke(m, .012f, new(-.012f, y + .008f), new(-.030f, y + .030f), new(-.016f, y + .052f), new(-.034f, y + .068f)); Stroke(m, .008f, new(-.030f, y + .066f), new(-.062f, y + .060f)); Stroke(m, .007f, new(.006f, y - .010f), new(.002f, y - .060f)); Stroke(m, .007f, new(.018f, y - .010f), new(.022f, y - .060f)); break;
            case 5: break;
            case 6: Blot(m, -.008f, y + .01f, .040f, .020f, Ink); Blot(m, .044f, y + .01f, .012f, .026f, Ink); Blot(m, -.030f, y + .015f, .005f, .005f, Ochre, .001f); break;
            case 7: for (int k = 0; k < 3; k++) Stroke(m, .012f, new(-.052f, y - .035f + k * .034f), new(-.026f, y - .020f + k * .034f), new(0, y - .035f + k * .034f), new(.026f, y - .020f + k * .034f), new(.052f, y - .035f + k * .034f)); break;
            case 8: Stroke(m, .016f, new(-.055f, y - .035f), new(-.010f, y + .050f), new(.014f, y + .050f), new(.056f, y - .035f)); break;
            case 9: Blot(m, 0, y - .018f, .036f, .034f, Ink); Blot(m, 0, y + .032f, .020f, .021f, Ink); break;
            case 10: for (int k = 0; k < 3; k++) { float r = (k - 1) * .026f; Blot(m, r, y + .020f - Abs(r) * .9f, .020f, .024f, Ink); } Stroke(m, .012f, new(0, y), new(0, y - .050f)); break;
            case 11: foreach (int s in (int[])[-1, 1]) Stroke(m, .012f, new(s * .045f, y + .045f), new(0, y), new(-s * .045f, y - .045f)); break;
            case Own: Blot(m, 0, y - .016f, .027f, .022f, Ink); for (int k = 0; k < 4; k++) { float a = (k - 1.5f) * .55f; Blot(m, .042f * Sin(a), y - .016f + .046f * Cos(a), .010f, .014f, Ink, 0, -a); } break;
        }
        whole.Join(m, Matrix4x4.CreateTranslation(0, -y, 0) * Matrix4x4.CreateScale(1.22f, 1.22f, 1) * Matrix4x4.CreateTranslation(0, y + .012f, 0));
    }, .3f) { Casts = 0b0001 })];
    internal static IEnumerable<Action> Parts() { yield return () => { while (Back.Ahead()) { } }; foreach (var tag in All) yield return () => { while (tag.Ahead()) { } }; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Amagaura.Stands) return; var on = On; float far = Vector3.Distance(canvas.Eye, on.Translation); if (far > 26 || !canvas.Sees(on.Translation, 1, 26)) return;
        Back.Draw(canvas, on); Games.TryGetValue(w, out var n);
        for (int i = 0; i <= Own; i++)
        {
            if (!Hangs(w, i)) continue; bool held = n?.Tag == i; bool back = i < Six; float t = held ? n!.T + canvas.Blend : 0, turn = In(w, i) ? 0 : PI, tip = 0;
            if (held)
            {
                float there = Easing.Smooth(Math.Clamp(t / Turns, 0, 1)), home = back ? Easing.Smooth(Math.Clamp((t - Turns - Holds) / Turns, 0, 1)) : 0, rest = Max(0, t - (back ? 2 * Turns + Holds : Turns)); turn += back ? PI * (there - home) : PI * (there - 1); turn += .30f * Exp(-rest * .07f) * Sin(rest * .30f); tip = .10f * (there - home) * (back ? 1 : 1 - Math.Clamp(rest / 20, 0, 1));
            }
            // None of them hangs quite straight.
            var nail = Nail(i); All[i].Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateRotationX(-tip) * Matrix4x4.CreateRotationZ(.07f * (Maker.Dice(i, 1602) - .5f)) * Matrix4x4.CreateTranslation(nail + new Vector3(0, 0, .012f + .03f * Sin(Min(PI, Abs(turn) % PI)))) * on, held ? RenderPass.Color : RenderPass.Both, moves: held);
        }
    }
    private static float Min(float a, float b) => MathF.Min(a, b);

    /// <summary>What the day brings into the room: light from the sea on the floor, and through the hole for the smoke one shaft that falls on the board.</summary>
    internal static void Morning(Canvas canvas, ProjectGame w)
    {
        if (!Amagaura.Stands) return; float far = Vector3.Distance(canvas.Eye, World(default)); if (far > 15) return; float hour = w.Hour, day = Homestead.Smooth(6, 7.6f, hour) * (1 - Homestead.Smooth(16.2f, 17.8f, hour)) * (Neighbours.Of(w).Now == Neighbours.Hours.Rain ? .35f : 1) * (1 - Homestead.Smooth(11, 15, far)); if (day <= 0) return; float eyes = Homestead.Glow(canvas);
        var from = new Vector3(.9f, Isa.Floor + 3.7f, 1.0f); var to = Board + new Vector3(0, -.02f, 0); canvas.Lights.Add(LocalLight.Spot(Isa.Home.On(from.X, from.Y, from.Z), new Vector3(1, .80f, .50f) * (Shaft * day * eyes), 8, Vector3.Normalize(Isa.Home.On(to.X, to.Y, to.Z) - Isa.Home.On(from.X, from.Y, from.Z)), 0.02f, .30f) with { Scatter = .5f, Falloff = 1, Specular = .2f });
        canvas.Lights.Add(LocalLight.Point(Isa.Home.On(1.2f, Isa.Floor + 1.5f, 2.1f), new Vector3(1, .82f, .58f) * (Fill * day * eyes), 9, false) with { Falloff = 1.1f, Scatter = .1f, Specular = .2f }); canvas.Lights.Add(LocalLight.Point(Isa.Home.On(-2.6f, Isa.Floor + 2.0f, -.6f), new Vector3(.36f, .50f, 1) * (.6f * Fill * day * eyes), 7, false) with { Falloff = 1, Scatter = 0, Specular = 0 });
    }
    private const float Fill = 1.7f;
    private const float Shaft = 20f;
}
