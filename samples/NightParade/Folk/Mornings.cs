using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// The morning of Yunomori, before anybody bathes. Toyo kneels at the hot brook beside the street and cooks eggs in it: the net hangs in the water, and now and then she lifts it and looks. Roku clears the street. Going out he throws the snow into the hot water, where it is gone at once, and on the way back to the other side. Shortly before noon he shoulders the spade, goes into the bath house, and then he lies in the water.
/// Toyo carries her bowl to the plank where the hot water runs along the street. Kanbei comes out to her, and the two sit there with their feet in the water and eat the eggs, until they go into the bath house as well.
/// All of it follows from the clock of the game alone.
/// </summary>
internal static class Mornings
{
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static bool Cooks(ProjectGame w) => Lane.Free(w) && w.Hour is > 6.2f and < Carries;
    private static bool Shovels(ProjectGame w) => Lane.Free(w) && w.Hour is > 6.6f and < Leaves;
    private const float Leaves = 11.2f, Carries = 11.6f, Ends = 14.6f, Seconds = 150;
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

    // ---------------------------------------------------------------- the way to the bath house

    /// <summary>Behind the blue curtain, on the trodden way before it, and where that way comes over the channel.</summary>
    private static readonly Vector3[] Hall = [On(-7.9f, -16.6f), On(-7.7f, -19.2f)], Yard = [On(-5.4f, -6.9f), On(-6.7f, -9.8f), On(-7.6f, -13)];
    private static Vector3 On(float x, float z) => BathYard.On(x, z);
    private static Vector3 Snowy(Vector3 at) { var o = BathYard.On(0, 0); return BathYard.Stand(at.X - o.X, at.Z - o.Z); }
    private static Footway? _home; private static int _from = -1;
    /// <summary>The spade lies on his shoulder, and the end of it is before his chest.</summary>
    private static readonly Vector3 Before = new(-.19f, 1.06f, .24f), Over = Vector3.Normalize(new Vector3(-.03f, .52f, -.85f));
    private static void Homeward(Canvas canvas, ProjectGame w)
    {
        if (!Lane.Free(w) || w.Hour is < Leaves or > 12.2f) return; float gone = (w.Hour - Leaves) * Seconds + canvas.Blend / 60, all = (w.Tick % 1000000 + canvas.Blend) / 60f - gone; int place = (int)(Floor(all / Each / Throws) % (2 * Places));
        // He goes from wherever he has thrown last.
        if (_home == null || _from != place) { _from = place; float at = (place < Places ? place : 2 * Places - place) / (float)Places; _home = new([.. Way.Select((p, i) => (p, At: i / (float)(Way.Length - 1))).Where(p => p.At < at - .05f).Select(p => On(p.p.X, p.p.Y)).Append(Spot(at)).Reverse(), On(22, -12.8f), On(15, -9.1f), On(8, -5.1f), On(2.5f, -3.4f), On(-2.6f, -2.6f), .. Yard, .. Hall]) { Lies = Snowy }; }
        float s = gone * 1.05f; if (s > _home.Long) return; var (feet, ahead) = _home.On(s); if (!canvas.Sees(feet, 2, 120)) return; People.Draw(canvas, new("roku/morning", feet, ahead, null, Speed: 1.05f, Idles: false, Stance: b => b.Hold(false, Before + Over * .05f, Over, new(.3f, .2f, .9f), 1, new(-.9f, -.6f, 0))));
        if (People.Has("roku")) Spade.Draw(canvas, Matrix4x4.CreateWorld(Before, -Over, Vector3.UnitY) * People.Place("roku/morning"), moves: true);
    }

    // ---------------------------------------------------------------- feet in the water

    /// <summary>Whoever sits on the plank: where on it, how tall, the way there and the way from there into the bath house.</summary>
    private sealed record Sitter(string Id, float X, float Tall, float Comes, Footway In, Footway Out, float Pace) { public Vector3 Feet => Footbath.Feet(X, Tall); }
    private static readonly Lazy<Sitter[]> Two = new(() =>
    {
        var o = On(0, 0); Vector3 Behind(float x) { var p = Footbath.Feet(x, 1) - o; return On(p.X, p.Z - .98f); } var back = new Vector3(0, 0, -.7f); Vector3 a = Behind(.52f), b = Behind(-.52f), knees = Brook.Value.Knees; var west = On(-.5f, -7.5f);
        return [new("toyo", .52f, .97f, Carries, new(knees, On(11.5f, -10.6f), On(7.6f, -8.0f), a + back, a) { Lies = Snowy }, new(a, On(3.2f, -7.7f), west, On(-4.4f, -8.3f), Yard[1], Yard[2], Hall[0], Hall[1]) { Lies = Snowy }, .85f),
            new("kanbei", -.52f, 1.10f, 11.75f, new(Hall[1], Hall[0], Yard[2], Yard[1], On(-4.4f, -8.2f), west, b + back, b) { Lies = Snowy }, new(b, On(2.3f, -7.5f), west, On(-4.4f, -8.3f), Yard[1], Yard[2], Hall[0], Hall[1]) { Lies = Snowy }, 1)];
    });
    private const float Down = 3.2f, Puts = 1.7f;
    /// <summary>Where one of them is: on the way with so much speed, or how far they have sat down, from 0 behind the plank to 1 with the feet in the water. Before that Toyo puts down the bowl, from -1 to 0.</summary>
    private static (Vector3 At, Vector3 Ahead, float Pace, float Sat)? Is(ProjectGame w, Sitter p, float blend = 0)
    {
        if (!Lane.Free(w) || w.Hour < p.Comes || w.Hour > 15.1f) return null; float t = (w.Hour - p.Comes) * Seconds + blend / 60, s = t * p.Pace, left = (w.Hour - Ends) * Seconds + blend / 60 - (p.Id == "toyo" ? 4 : 0);
        if (s < p.In.Long) { var (at, ahead) = p.In.On(s); return (at, ahead, p.Pace, 0); } if (left * p.Pace > p.Out.Long + Down * p.Pace) return null; if (left > Down) { var (at, ahead) = p.Out.On((left - Down) * p.Pace); float turned = S(0, 1.1f, left - Down); if (turned < 1) ahead = Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Atan2(ahead.X, ahead.Z) * turned)); return (at, ahead, p.Pace, 0); }
        float there = t - p.In.Long / p.Pace, puts = p.Id == "toyo" ? Puts : 0; var (from, _) = p.In.On(p.In.Long); if (there < puts) return (from, Vector3.UnitZ, 0, there / puts - 1.0001f);
        float sat = Math.Clamp((there - puts) / Down, 0, 1) * (1 - Math.Clamp(left / Down, 0, 1)); return (Root(from, p.Feet, sat), Vector3.UnitZ, 0, sat);
    }
    private static Vector3 Root(Vector3 from, Vector3 feet, float sat) => Vector3.Lerp(from, feet, S(.10f, .66f, sat));
    /// <summary>One leg goes over the plank and then the other, and only then one sits down.</summary>
    private static Action<Stance> Over_(Vector3 from, Vector3 feet, float tall, float sat) => s =>
    {
        var root = Root(from, feet, sat); float hip = s.At("hips").Y, sinks = S(.64f, 1, sat), leans = Sin(Math.Clamp((sat - .05f) / .9f, 0, 1) * PI); s.Hips(new(0, (.47f - hip) * sinks - .05f * leans, -.40f * sinks), 0, -.05f * sinks + .12f * leans).Bend("spine", 0, .10f * sinks + .16f * leans).Bend("neck", 0, .10f * leans);
        foreach (bool left in (bool[])[true, false])
        {
            float x = left ? 1 : -1, q = left ? S(.04f, .36f, sat) : S(.40f, .72f, sat); var rest = s.At(left ? "foot.L" : "foot.R"); var at = (Vector3.Lerp(from + rest * tall, feet + new Vector3(x * .085f, .065f, .035f) * tall, q) - root) / tall + new Vector3(0, .46f * Sin(q * PI), 0); s.Leg(left, at, new(x * .10f, .5f * sinks, 1), new(x * .12f, 0, 1));
            s.Arm(left, Vector3.Lerp(new(x * .30f, .86f, .10f), new(x * .115f, .595f, -.12f), sinks), new(-x * .25f, -.3f, 1), new(0, -1, -.1f), .15f);
        }
    };
    /// <summary>Somebody who sits there. Every nine seconds an egg goes to the mouth, in two bites.</summary>
    private static Action<Stance> Sits(float t, float quick) => s =>
    {
        Footbath.Sits(t, quick)(s); float up = Lifts(t); s.Arm(false, Vector3.Lerp(new(-.10f, .66f, -.08f), new(-.035f, .875f, -.165f), up), new(.45f, .55f, -.2f), new(.8f, 0, -.6f), .75f, new(-.9f, -.6f, 0)).Bend("neck", 0, .12f * up);
    };
    private static float Lifts(float t) { t %= 9; return S(1.0f, 1.9f, t) * (1 - .55f * S(2.5f, 2.9f, t) * (1 - S(3.4f, 3.8f, t))) * (1 - S(4.4f, 5.2f, t)); }
    private static readonly House One_ = new("mornings-egg", (m, _, _) => Egg(m, default, 2), .2f) { Plain = 9 }, Half = new("mornings-half", (m, _, _) => { m.Turned(Looks.Lime, default, [new(0, -.030f), new(.016f, -.024f), new(.023f, -.006f), new(.022f, .004f), new(.013f, .003f), new(0, .004f)], new(1.02f, .96f, .88f), 10); m.Turned(Looks.Lime, new(0, .004f, 0), [new(.012f, 0), new(0, .003f)], new(1.25f, .72f, .16f), 10); }, .2f) { Plain = 9 };
    private static readonly Vector3 Lap = new(0, .93f, .30f);
    private static Vector3 Bowl_ => Two.Value[0].Feet with { Y = Footbath.Top.Y } + new Vector3(.47f, 0, -.44f);

    private static Action<Stance> Bears(Vector3 mid, float k) => b => { foreach (bool left in (bool[])[true, false]) { float x = left ? 1 : -1; var rest = new Vector3(x * .26f, .80f, .06f); b.Arm(left, Vector3.Lerp(rest, mid + new Vector3(x * .19f, 0, 0), Math.Clamp(k, 0, 1)), new(-x * .5f, .1f, .8f), new(-x * .8f, .5f, 0), .5f, new(x * .8f, -.7f, 0)); } };

    private static void Feet(Canvas canvas, ProjectGame w)
    {
        foreach (var p in Two.Value)
        {
            if (Is(w, p, canvas.Blend) is not { } now || !canvas.Sees(now.At, 2, 110)) continue; bool eggs = p.Id == "toyo", bears = eggs && now.Sat <= 0 && w.Hour < 13; float puts = now.Pace > 0 ? 0 : S(-.95f, -.35f, now.Sat) * (1 - S(-.30f, 0, now.Sat)), place = now.Pace > 0 ? 0 : S(-.95f, -.35f, now.Sat); string id = p.Id + "/feet"; float near = Vector3.Distance(canvas.Eye, now.At), t = canvas.Time + (eggs ? 0 : 4.3f); var (says, since) = Lips(w, p.Id == "toyo" ? "toyo.feet" : "kanbei.feet");
            if (now.Pace > 0) People.Draw(canvas, new(id, now.At, now.Ahead, null, Speed: now.Pace, Idles: false, Stance: bears ? Bears(Lap, 1) : null));
            else if (now.Sat <= 0) People.Draw(canvas, new(id, now.At, now.Ahead, Bowl_, Idles: false, Stance: b => { b.Hips(new(0, -.10f * puts, -.10f * puts), 0, .30f * puts).Bend("spine", -.15f * puts, .30f * puts).Bend("chest", -.10f * puts, .20f * puts); Bears(Vector3.Lerp(Lap, (Bowl_ + new Vector3(0, .06f, 0) - now.At) / p.Tall, place), puts + (place < 1 ? 1 - place : 0))(b); }));
            else if (now.Sat < .999f) People.Draw(canvas, new(id, now.At, now.Ahead, p.Feet + new Vector3(0, .2f, 0), Barefoot: true, Idles: false, Stance: Over_(p.In.On(99).At, p.Feet, p.Tall, now.Sat)));
            else People.Draw(canvas, new(id, now.At, now.Ahead, says != null || near < 4.5f && t % 9 > 5.4f ? canvas.Eye : Two.Value[eggs ? 1 : 0].Feet + new Vector3(0, t % 9 < 5 ? .3f : .8f, .2f), Says: says, Since: since, Barefoot: now.Sat > .5f, Idles: false, Stance: Sits(t, eggs ? 1.2f : .7f)));
            if (!People.Has(p.Id)) continue; if (bears) { var held = Vector3.Transform(Lap - new Vector3(0, .06f, 0), People.Place(id)); Cooked.Draw(canvas, Matrix4x4.CreateTranslation(Vector3.Lerp(held, Bowl_, place)), moves: true); continue; }
            if (now.Sat > .999f && says == null && near < 30 && t % 9 is > .7f and < 4.1f) { var hand = People.Tools(id).Right; (t % 9 < 2.4f ? One_ : Half).Draw(canvas, Matrix4x4.CreateTranslation(hand.Translation + new Vector3(0, .012f, 0)), moves: true); }
        }
        // The bowl stays on the plank until the night.
        if (Lane.Free(w) && (Is(w, Two.Value[0]) is { Sat: > 0 } || w.Hour is > Ends)) Cooked.Draw(canvas, Matrix4x4.CreateTranslation(Bowl_));
    }

    // ---------------------------------------------------------------- what they say

    private static readonly string[] Toyo = ["“Here the yellow gets firm first,” says Toyo. “The white takes longer.”", "“She has never come to this water,” says Toyo. “It is too hot for her.”", "“One of them is for whoever comes back,” says Toyo."], Roku = ["“Yesterday I was here too,” says Roku. “So was the snow.”", "“In the brook it is gone at once,” says Roku. “I like to watch that.”", "“At noon I lie in the water,” says Roku. “Until then I shovel.”"];
    private static readonly string[] Killed = ["“The brook has never been so hot,” says Toyo. “They are done before I have sat down.”", "“There is less of it every morning,” says Roku. “I go slower, so that it lasts.”"];
    private static readonly string[] Plank = ["“My feet have been cold since six,” says Toyo. “Take an egg. There is no room on the plank.”", "“He eats them with the shell,” says Toyo. “I have stopped looking.”"], Woods = ["“In winter wood weighs more,” says Kanbei. “Or I eat too many eggs.”", "“I have three toes that I no longer feel,” says Kanbei. “In here I count five again.”"];
    private static IEnumerable<(string Id, string Called, Vector3 Mouth)> There(ProjectGame w) { foreach (var p in Two.Value) if (Is(w, p) is { Sat: > .98f }) yield return (p.Id + ".feet", p.Id == "toyo" ? "Talk to the woman with the eggs" : "Talk to the woodcutter", p.Feet + new Vector3(0, .95f, -.25f)); if (Cooks(w)) yield return ("toyo", "Talk to the woman with the eggs", Brook.Value.Knees + new Vector3(0, .95f, 0)); if (Shovels(w)) yield return ("roku", "Talk to the man with the spade", Spot(Place(w, 0).S) + new Vector3(0, 1.4f, 0)); }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Fact("mornings.egg") == "" && Is(w, Two.Value[0]) is { Sat: > .98f }) yield return new("morning.egg", Bowl_ + new Vector3(0, .12f, 0), "Take an egg", x => { x.Facts["mornings.egg"] = "1"; x.Hunter.Health = MathF.Min(100, x.Hunter.Health + 20); x.Cue("gulp", x.Hunter.Eyes, .4f); x.Tell("The white is soft and the yellow is firm. It smells of the brook.", 260); }) { Reach = 2.6f };
        foreach (var (id, called, mouth) in There(w)) yield return new("morning." + id, mouth, called, x => { string key = "said.morning." + id, text; if (id.EndsWith(".feet")) { int i = int.TryParse(x.Fact(key), out int n) ? n : 0; x.Facts[key] = $"{i + 1}"; text = (id[0] == 't' ? Plank : Woods)[i % 2]; } else if (Relief.Of(x) == Relief.Mood.Killed) text = Killed[id == "toyo" ? 0 : 1]; else { int i = int.TryParse(x.Fact(key), out int n) ? n : 0; x.Facts[key] = $"{i + 1}"; var all = id == "toyo" ? Toyo : Roku; if (i == 1 && id == "toyo" && Relief.Of(x) != Relief.Mood.Fears) i = 2; text = all[Math.Min(i, all.Length - 1)]; } x.Speak(text, 90 + text.Length * 4); }) { Reach = 2.8f };
    }
    private static (string? Text, float Since) Lips(ProjectGame w, string id) => w.VoiceTicks > 0 && (id.EndsWith(".feet") ? (id[0] == 't' ? Plank : Woods).Contains(w.Voice) : id == "toyo" ? Toyo.Contains(w.Voice) || w.Voice == Killed[0] : Roku.Contains(w.Voice) || w.Voice == Killed[1]) ? (w.Voice, (90 + w.Voice.Length * 4 - w.VoiceTicks) / 60f) : (null, 0);

    public static IEnumerable<Action> Parts() { foreach (var house in (House[])[Net, Cooked, Cord, Spade, Lump, Heap, One_, Half]) yield return () => { while (house.Ahead()) { } }; foreach (var part in People.Ahead(("toyo", default, true), ("roku", default, false), ("toyo", default, false), ("kanbei", default, false))) yield return part; }
    public static void Draw(Canvas canvas, ProjectGame w) { if (Cooks(w)) Eggs(canvas, w); Snow(canvas, w); Homeward(canvas, w); Feet(canvas, w); }
    /// <summary>The next morning one may take an egg again.</summary>
    public static void Tick(ProjectGame w) { if (w.Hour < 10 && w.Fact("mornings.egg") != "") w.Facts.Remove("mornings.egg"); }
    /// <summary>mornings:eggs, mornings:snow, mornings:feet@13, and mornings:yard@14.7.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words) { if (words.Length > 1 && words[1] is "feet" or "yard") { bool feet = words[1] == "feet"; Vector3 there = feet ? Two.Value[0].Feet + new Vector3(-.5f, 0, 0) : On(-7, -14), here = feet ? On(5.9f, -3.2f) : On(-2.0f, -6.9f), look = there - here; return (here, Math.Atan2(-look.X, -look.Z)); } bool snow = words.Length > 1 && words[1].StartsWith("snow"); var to = snow ? Spot(.5f) : Brook.Value.Knees; var at = snow ? BathYard.On(36.2f, -15.6f) : BathYard.On(12.6f, -7.2f); var way = to - at; return (at, Math.Atan2(-way.X, -way.Z)); }
}
