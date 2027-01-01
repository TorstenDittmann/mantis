using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// The morning of Yunomori, before anybody bathes. Toyo kneels at the hot brook beside the street and cooks eggs in it: the net hangs in the water, and now and then she lifts it and looks. Roku clears the street. Going out he throws the snow into the hot water, where it is gone at once, and on the way back to the other side. In the afternoon he does it again.
/// Both follow from the clock of the game alone.
/// </summary>
internal static class Mornings
{
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static bool Cooks(ProjectGame w) => Lane.Free(w) && w.Hour is > 6.2f and < 11.6f;
    private static bool Shovels(ProjectGame w) => Lane.Free(w) && w.Hour is > 6.6f and < 11.2f or > 13 and < 15.5f;
    private static float Clock(ProjectGame w, float blend) => (w.Tick % 1000000 + blend) / 60f;

    // ---------------------------------------------------------------- the eggs

    private static readonly Lazy<(Vector3 Water, Vector3 Knees, Vector3 Ahead)> Brook = new(() =>
    {
        float q = Enumerable.Range(0, 200).Select(i => i / 199f).MinBy(i => { var p = BathYard.Stream(i) - BathYard.On(0, 0); return Abs(p.X - 14.2f); }); var at = BathYard.Stream(q); var run = Vector3.Normalize((BathYard.Stream(q + .01f) - BathYard.Stream(q - .01f)) with { Y = 0 }); var north = new Vector3(run.Z, 0, -run.X); if (north.Z > 0) north = -north;
        var o = BathYard.On(0, 0); var knees = at + north * .98f; return (at + north * .10f, BathYard.Stand(knees.X - o.X, knees.Z - o.Z), -north);
    });
    private static readonly House Net = new("mornings-net", (m, _, _) => { Things.Basket(m, .15f, .11f); for (int i = 0; i < 6; i++) Egg(m, new(.065f * Cos(i * 1.05f), .055f + .012f * (i % 2), .065f * Sin(i * 1.05f)), i); Egg(m, new(0, .065f, 0), 7); foreach (int k in (int[])[0, 1, 2]) m.Tube(Looks.Rope, [new(.145f * Cos(k * 2.09f), .11f, .145f * Sin(k * 2.09f)), new(0, .34f, 0)], _ => .004f, null, 4); }, .4f) { Plain = 14 },
        Cooked = new("mornings-bowl", (m, _, _) => { Things.Basket(m, .20f, .13f); for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = .035f * Sqrt(i); Egg(m, new(r * Cos(a), .075f + .020f * (i % 3 == 0 ? 1 : 0), r * Sin(a)), i + 9); } }, .4f) { Plain = 14 },
        Cord = new("mornings-cord", (m, _, _) => m.Tube(Looks.Rope, [default, new(0, .5f, 0), new(0, 1, 0)], _ => .005f, null, 4), 1) { Plain = 12 };
    private static void Egg(Maker m, Vector3 at, int k) { float long_ = .030f; m.Sheet(Looks.Lime, (u, v) => { float a = u * Tau, b = v * PI; return at + new Vector3(Sin(b) * Cos(a) * .023f, -Cos(b) * long_ * (Cos(b) < 0 ? 1.15f : 1), Sin(b) * Sin(a) * .023f); }, 10, 7, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(k % 3 == 0 ? new(.92f, .78f, .62f) : new(1.02f, .96f, .88f), 1)); }
    /// <summary>How high the net hangs over where it cooks. Every eleven seconds she has a look.</summary>
    private static float Lifted(float t) { t %= 11; return S(5.2f, 6.6f, t) * (1 - S(9.0f, 10.4f, t)); }

    private static void Eggs(Canvas canvas, ProjectGame w)
    {
        var (water, knees, ahead) = Brook.Value; if (!canvas.Sees(knees, 2, 110)) return; var (says, since) = Lips(w, "toyo"); float t = Clock(w, canvas.Blend), up = Lifted(t), near = Vector3.Distance(canvas.Eye, knees); var net = water + new Vector3(0, -.10f + .27f * up, 0); var side = Vector3.Cross(Vector3.UnitY, ahead);
        People.Draw(canvas, new("toyo/morning", knees, ahead, says != null || near < 4.5f && up < .5f ? canvas.Eye : net, Sits: true, Says: says, Since: since, Bow: .16f - .06f * up, Idles: false, Stance: b => { float y = .60f + .20f * up; b.Arm(true, new(.055f, y + .07f, .44f), new(-.35f, .1f, .9f), new(-.9f, 0, -.2f), .9f, new(.8f, -.6f, 0)).Arm(false, new(-.045f, y - .03f, .42f), new(.35f, .1f, .9f), new(.9f, 0, -.2f), .9f, new(-.8f, -.6f, 0)); }));
        var top = net + new Vector3(0, .34f, 0); if (People.Has("toyo")) { var (l, r) = People.Tools("toyo/morning"); var hands = (l.Translation + r.Translation) / 2; float far = Vector3.Distance(hands, top); if (far < 1.6f) { var y = Vector3.Normalize(hands - top); var x = Vector3.Normalize(Vector3.Cross(y, Vector3.UnitZ)); var z = Vector3.Cross(x, y); Cord.Draw(canvas, new(x.X, x.Y, x.Z, 0, y.X * far, y.Y * far, y.Z * far, 0, z.X, z.Y, z.Z, 0, top.X, top.Y, top.Z, 1), moves: true); } }
        Net.Draw(canvas, Matrix4x4.CreateRotationY(.3f * Sin(t * .9f) * up) * Matrix4x4.CreateTranslation(net), moves: true); Cooked.Draw(canvas, Matrix4x4.CreateTranslation(knees + side * .52f + ahead * .18f));
    }

    // ---------------------------------------------------------------- the snow

    private static readonly Look White = new("ash", default) { Plain = new(new(.74f, .83f, .96f, 1), 0, .9f) };
    private static readonly Vector2[] Way = [new(23.4f, -12.9f), new(27, -14.0f), new(30, -15.0f), new(33.6f, -16.1f)]; private const int Places = 9, Throws = 5; private const float Each = 4.6f;
    private static Vector3 Spot(float s) { s = Math.Clamp(s, 0, 1) * (Way.Length - 1); int i = Math.Min((int)s, Way.Length - 2); var p = Vector2.Lerp(Way[i], Way[i + 1], s - i); return BathYard.Stand(p.X, p.Y); }
    private static (Vector3 End, Vector3 Way) Shovel(float t)
    {
        // Into the snow, up, round to the left, and back. The end of the handle is in the right hand.
        float into = S(.00f, .16f, t) * (1 - S(.18f, .36f, t)), up = S(.18f, .38f, t) * (1 - S(.70f, .95f, t)), round = S(.34f, .52f, t) * (1 - S(.66f, .92f, t)); float low = -.50f - .10f * into + .58f * up, turn = 1.15f * round; var way = new Vector3(Sin(turn) * Cos(low), Sin(low), Cos(turn) * Cos(low)); return (new(-.14f + .06f * round, .74f - .04f * into + .12f * up, .10f + .16f * into), way);
    }
    private static Action<Stance> Throws_(float t) => s =>
    {
        var (end, way) = Shovel(t); float into = S(0, .16f, t) * (1 - S(.20f, .38f, t)), round = S(.34f, .52f, t) * (1 - S(.66f, .92f, t)); Vector3 l = s.At("foot.L"), r = s.At("foot.R");
        s.Hips(new(0, -.07f - .06f * into, -.02f), .25f * round, .12f + .10f * into).Bend("spine", .25f * round, .14f + .14f * into).Bend("chest", .30f * round, .08f + .10f * into).Bend("neck", .1f * round, .06f);
        s.Leg(true, l + new Vector3(.03f, 0, .20f), new(.25f, 0, 1), new(.2f, 0, 1)).Leg(false, r + new Vector3(-.03f, 0, -.12f), new(-.25f, 0, 1), new(-.35f, 0, 1)).Hold(true, end + way * .52f, way, new(-.45f, .5f, .5f), 1, new(1, -.5f, -.1f)).Hold(false, end + way * .03f, way, new(.45f, .5f, .5f), 1, new(-1, -.4f, -.3f));
    };
    private static readonly House Spade = new("mornings-spade", (m, _, _) => { m.Log(Looks.Hinoki, new(0, 0, -.05f), new(0, 0, .98f), .016f, .017f, default, new(.72f, .56f, .42f), .02f, 7); m.Box(Looks.Hinoki, new(.24f, .014f, .34f), new Vector3(0, -.008f, 1.10f), new(.86f, .66f, .46f), .004f); foreach (int k in (int[])[-1, 1]) m.Box(Looks.Hinoki, new(.016f, .045f, .34f), new Vector3(k * .116f, .014f, 1.10f), new(.80f, .60f, .42f), .004f); m.Box(Looks.Hinoki, new(.24f, .045f, .016f), new Vector3(0, .014f, .935f), new(.80f, .60f, .42f), .004f); }, 1.3f) { Plain = 22 },
        Lump = new("mornings-lump", (m, _, _) => m.Stone(White, default, new(.24f, .15f, .30f), .3f, .45f, new(1), 9), .4f) { Plain = 22 },
        Heap = new("mornings-heap", (m, _, _) => { m.Stone(White, new(0, .04f, 0), new(1.0f, .52f, .8f), .3f, .4f, new(1), 12); for (int i = 0; i < 9; i++) { float a = i * 2.1f, r = .42f + .10f * (i % 3); m.Stone(White, new(r * Cos(a), .06f + .05f * (i % 4), r * Sin(a) * .8f), new(.24f, .17f, .22f), a, .5f, new(1), 7); } }, .9f) { Plain = 30 };

    /// <summary>How far he is along the street, the how manieth place it is, how much of the step to the next, and where the spade is in its throw.</summary>
    private static (float S, int K, float Step, float T) Place(ProjectGame w, float blend)
    {
        float all = Clock(w, blend) / Each, place = Floor(all / Throws), on = all - place * Throws, step = Math.Clamp((on - Throws + .30f) / .30f, 0, 1); int k = (int)(place % (2 * Places)); static float At(int i) { i %= 2 * Places; return (i < Places ? i : 2 * Places - i) / (float)Places; } return (float.Lerp(At(k), At(k + 1), step), k, step, on < Throws - .30f ? on / (Throws - .30f) * Throws % 1 : 0);
    }

    /// <summary>For the ears: what the spade does in this tick, and where. Going out the snow lands in the hot brook, on the way back on the heaps.</summary>
    internal static (string Cue, Vector3 At)? Heard(ProjectGame w)
    {
        if (Cooks(w) && w.Tick % 660 == 330) return ("net-lifted", Brook.Value.Water); if (!Shovels(w)) return null; var (s, k, step, t) = Place(w, 0); float was = Place(w, -1).T; if (step > 0) return null; var at = Spot(s); var down = Vector3.Normalize((Spot(s + .05f) - Spot(s - .05f)) with { Y = 0 }); if (k >= Places) down = -down; var left = new Vector3(down.Z, 0, -down.X);
        return t >= .03f && (was < .03f || was > t) ? ("snow-dug", at + down * .9f) : t >= .72f && was < .72f ? (k < Places ? "snow-hisses" : "snow-lands", at + left * 2.1f + down * .6f) : null;
    }

    private static void Snow(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Spot(.5f), 7, 130)) return; var out_ = new Vector3(-.30f, 0, .95f);
        for (int i = 0; i < 4; i++) Heap.Draw(canvas, Matrix4x4.CreateScale(.8f + .15f * (i % 2)) * Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(Spot((i + .9f) / 4.2f) + out_ * 1.95f - new Vector3(0, .06f, 0)), RenderPass.Color, copy: i);
        if (!Shovels(w)) return;
        // Some throws at each place, and then a step further down the way. At the end he turns round.
        var (s, k, step, t) = Place(w, canvas.Blend); var (says, since) = Lips(w, "roku");
        var feet = Spot(s); var down = Vector3.Normalize((Spot(s + .05f) - Spot(s - .05f)) with { Y = 0 }); if (k >= Places) down = -down; float near = Vector3.Distance(canvas.Eye, feet), goes = step > 0 && step < 1 ? Vector3.Distance(Spot(0), Spot(1)) / Places / (.30f * Each) : 0; var (end, way) = Shovel(t);
        People.Draw(canvas, new("roku/morning", feet, down, says != null || near < 3.6f ? canvas.Eye : null, Says: says, Since: since, Speed: goes, Idles: false, Stance: Throws_(t))); if (!People.Has("roku")) return; var body = People.Place("roku/morning"); var iron = Matrix4x4.CreateWorld(end, -way, Vector3.UnitY) * body; Spade.Draw(canvas, iron, moves: true);
        if (t is > .14f and < .53f) Lump.Draw(canvas, Matrix4x4.CreateScale(S(.12f, .22f, t)) * Matrix4x4.CreateTranslation(0, .05f, 1.10f) * iron, moves: true);
        else if (t is >= .53f and < .72f) { var (e, v) = Shovel(.53f); var left = Vector3.Transform(e + v * 1.10f, body); float fly = (t - .53f) / .19f; var lands = left with { Y = feet.Y + .25f } + Vector3.TransformNormal(new(v.X, 0, v.Z * .4f), body) * (k < Places ? 1.25f : .75f); if (k < Places) lands.Y -= .45f; Lump.Draw(canvas, Matrix4x4.CreateRotationX(fly * 2) * Matrix4x4.CreateTranslation(Vector3.Lerp(left, lands, fly) + new Vector3(0, .5f * fly * (1 - fly), 0)), moves: true); }
    }

    // ---------------------------------------------------------------- what they say

    private static readonly string[] Toyo = ["“Here the yellow gets firm first,” says Toyo. “The white takes longer.”", "“She has never come to this water,” says Toyo. “It is too hot for her.”", "“One of them is for whoever comes back,” says Toyo."], Roku = ["“Yesterday I was here too,” says Roku. “So was the snow.”", "“In the brook it is gone at once,” says Roku. “I like to watch that.”", "“At noon I lie in the water,” says Roku. “Until then I shovel.”"];
    private static readonly string[] Killed = ["“The brook has never been so hot,” says Toyo. “They are done before I have sat down.”", "“There is less of it every morning,” says Roku. “I go slower, so that it lasts.”"];
    private static IEnumerable<(string Id, string Called, Vector3 Mouth)> There(ProjectGame w) { if (Cooks(w)) yield return ("toyo", "Talk to the woman with the eggs", Brook.Value.Knees + new Vector3(0, .95f, 0)); if (Shovels(w)) yield return ("roku", "Talk to the man with the spade", Spot(Place(w, 0).S) + new Vector3(0, 1.4f, 0)); }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        foreach (var (id, called, mouth) in There(w)) yield return new("morning." + id, mouth, called, x => { string key = "said.morning." + id, text; if (Relief.Of(x) == Relief.Mood.Killed) text = Killed[id == "toyo" ? 0 : 1]; else { int i = int.TryParse(x.Fact(key), out int n) ? n : 0; x.Facts[key] = $"{i + 1}"; var all = id == "toyo" ? Toyo : Roku; if (i == 1 && id == "toyo" && Relief.Of(x) != Relief.Mood.Fears) i = 2; text = all[Math.Min(i, all.Length - 1)]; } x.Speak(text, 90 + text.Length * 4); }) { Reach = 2.8f };
    }
    private static (string? Text, float Since) Lips(ProjectGame w, string id) => w.VoiceTicks > 0 && (id == "toyo" ? Toyo.Contains(w.Voice) || w.Voice == Killed[0] : Roku.Contains(w.Voice) || w.Voice == Killed[1]) ? (w.Voice, (90 + w.Voice.Length * 4 - w.VoiceTicks) / 60f) : (null, 0);

    public static IEnumerable<Action> Parts() { foreach (var house in (House[])[Net, Cooked, Cord, Spade, Lump, Heap]) yield return () => { while (house.Ahead()) { } }; foreach (var part in People.Ahead(("toyo", default, true), ("roku", default, false))) yield return part; }
    public static void Draw(Canvas canvas, ProjectGame w) { if (Cooks(w)) Eggs(canvas, w); Snow(canvas, w); }
    /// <summary>mornings:eggs, and mornings:snow.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words) { bool snow = words.Length > 1 && words[1].StartsWith("snow"); var to = snow ? Spot(.5f) : Brook.Value.Knees; var at = snow ? BathYard.On(36.2f, -15.6f) : BathYard.On(12.6f, -7.2f); var way = to - at; return (at, Math.Atan2(-way.X, -way.Z)); }
}
