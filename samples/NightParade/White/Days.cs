using System.Numerics;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>
/// What they do in Tokowa between dawn and dusk. Kyubei splits wood until noon and then carves. Umeno hangs the small clothes out in the morning and takes them in before the evening, and nobody has worn them. Denzo rakes the sand round the kettle.
/// At noon all of them put down what they hold and eat, in the same minute, and nobody says a word. It is the same on every day, so that one can set a clock by it.
/// </summary>
internal static class Days
{
    /// <summary>What the hands do that is no <see cref="Work"/>: with an axe, or with a wet cloth and a pole.</summary>
    public enum Deed { None, Chops, Hangs, Takes }
    private readonly record struct Hour(float From, Vector3 Place, Vector3 Ahead, Work Does, bool Sits, Deed Deed, Vector3[] Way);
    private const float Seconds = 150, Pace = .62f, Noon = 12, Full = 12.7f; public const int Clothes = 5; private const float Each = 15;
    private static Vector3 Off(int house, float x, float z, float up = 0) { var h = Tokowa.Village[house]; return h.At.On(-h.House.X + x, 0, h.House.Z + z) + new Vector3(0, up, 0); }
    private static Vector3 Front(int house) { var (s, c) = MathF.SinCos(Tokowa.Village[house].At.Turn); return new(s, 0, c); }

    // ---------------------------------------------------------------- where they stand

    private static readonly Vector3 Cuts = Vector3.Normalize(new Vector3(-.25f, 0, .97f));
    private static float Reach => .93f * Likeness.High("kyubei");
    /// <summary>The line seen from the village, and the way along it.</summary>
    private static (Vector3 Along, Vector3 Out) Line() { var (s, c) = MathF.SinCos(Yard.Line.Turn); return (new(c, 0, -s), new(s, 0, c)); }
    private static Vector3 Before(float slot) { var (along, out_) = Line(); return Yard.On(Yard.Line.X, Yard.Line.Z) + along * (-1.32f + slot * .66f) + out_ * .44f; }
    private static readonly Lazy<Dictionary<string, Hour[]>> All = new(() => new()
    {
        ["kyubei"] =
        [
            new(6.3f, Ground.On(Yard.Block - Cuts * Reach), Cuts, Work.None, false, Deed.Chops, [Off(2, .92f, .75f), Yard.On(-10.6f, -17.0f), Yard.On(-8.5f, -20.6f)]),
            new(Noon, Off(2, .92f, -.82f, Townhouse.Raised + .045f), Front(2), Work.Eats, true, Deed.None, [Yard.On(-8.5f, -20.6f), Yard.On(-10.6f, -17.0f), Off(2, .92f, .75f)]),
            new(Full, Off(2, .92f, -.82f, Townhouse.Raised + .045f), Front(2), Work.Carves, true, Deed.None, [])
        ],
        ["umeno"] =
        [
            new(6.3f, Before(0), -Line().Out, Work.None, false, Deed.Hangs, [Off(1, 2.72f, .75f), Yard.On(11.2f, -14.4f)]),
            new(7.3f, Off(1, 2.72f, -.80f, Townhouse.Raised + .05f), Front(1), Work.Sews, true, Deed.None, [Yard.On(11.2f, -14.4f), Off(1, 2.72f, .75f)]),
            new(Noon, Off(1, 2.72f, -.80f, Townhouse.Raised + .05f), Front(1), Work.Eats, true, Deed.None, []),
            new(Full, Off(1, 2.72f, -.80f, Townhouse.Raised + .05f), Front(1), Work.Sews, true, Deed.None, []),
            new(16.3f, Before(0), -Line().Out, Work.None, false, Deed.Takes, [Off(1, 2.72f, .75f), Yard.On(11.2f, -14.4f)]),
            new(17.3f, Off(1, 2.72f, -.80f, Townhouse.Raised + .05f), Front(1), Work.Sews, true, Deed.None, [Yard.On(11.2f, -14.4f), Off(1, 2.72f, .75f)])
        ]
    });

    /// <summary>Where somebody is while it is day, if they are not where they always are.</summary>
    public static Tokowa.Stand? Where(ProjectGame w, string id)
    {
        float hour = w.Hour; if (id == "denzo") return hour is > 7 and < 9.4f ? Rakes(w, (hour - 7) * Seconds) : hour is > Noon and < Full ? Kettle(0) with { Does = Work.Eats, Sits = true } : null;
        if (id == "kume") return Kume(w, hour); if (!All.Value.TryGetValue(id, out var day) || hour < day[0].From) return null;
        int i = day.Length - 1; while (day[i].From > hour) i--; var now = day[i]; var from = i > 0 ? Ends(day[i - 1]) : day[^1].Place; float since = (hour - now.From) * Seconds;
        if (Walks(from, now.Way, now.Place, since, out float left) is { } goes) return goes; if (now.Deed is Deed.Hangs or Deed.Takes) { var (at, moves) = Slot(left); if (left < Clothes * Each) return new(Ground.On(at), now.Ahead, false, Work.None, moves) { Deed = now.Deed, Since = left }; return new(Ground.On(Before(Clothes - 1)), now.Ahead, false, Work.None, 0); }
        return new(now.Place, now.Ahead, now.Sits, now.Does, 0) { Deed = now.Deed, Since = left };
    }
    private static Vector3 Ends(Hour h) => h.Deed is Deed.Hangs or Deed.Takes ? Before(Clothes - 1) : h.Place;
    /// <summary>From piece to piece: two seconds to the next, and the rest of the time before it.</summary>
    private static (Vector3 At, float Speed) Slot(float s) { int k = (int)Floor(s / Each); float t = Math.Clamp((s - k * Each - Each + 1.6f) / 1.6f, 0, 1); return (Before(Math.Min(k + t, Clothes - 1)), t > 0 && k < Clothes - 1 ? .42f : 0); }

    /// <summary>On the way from one place to the next, or nothing when one has arrived. Left is then how long one has been there.</summary>
    private static Tokowa.Stand? Walks(Vector3 from, Vector3[] way, Vector3 to, float since, out float left)
    {
        Span<Vector3> path = stackalloc Vector3[way.Length + 2]; path[0] = from; way.CopyTo(path[1..]); path[^1] = to; float all = 0; for (int i = 1; i < path.Length; i++) all += Exact.Far(path[i], path[i - 1]); left = since - all / Pace; if (left >= 0) return null;
        float go = since * Pace; int k = 1; while (k < path.Length - 1 && go > Exact.Far(path[k], path[k - 1])) { go -= Exact.Far(path[k], path[k - 1]); k++; } float leg = Exact.Far(path[k], path[k - 1]), t = Math.Clamp(go / leg, 0, 1); var at = Vector3.Lerp(path[k - 1], path[k], t); var on = Vector3.Normalize((path[k] - path[k - 1]) with { Y = 0 });
        float floor = Ground.Height(at.X, at.Z), high = k == 1 ? from.Y - floor : k == path.Length - 1 ? to.Y - floor : 0, edge = high < .12f ? 0 : k == 1 ? 1 - Math.Clamp((t * leg - .75f) / .35f, 0, 1) : Math.Clamp((t * leg - (leg - 1.10f)) / .35f, 0, 1); at.Y = floor + Max(0, high) * edge; return new(at, on, false, Work.None, Pace);
    }

    /// <summary>She goes over to the open room of Umeno for it, and sits at the edge of the boards. She comes from wherever the broom has taken her, and goes back there.</summary>
    private static Tokowa.Stand? Kume(ProjectGame w, float hour)
    {
        if (hour is < Noon or > Full + .4f) return null; var (broom, _) = Tokowa.Sweeping(w); var seat = Off(1, 2.02f, -.42f, Townhouse.Raised + .01f); var step = Off(1, 2.02f, .75f); float since = (hour - Noon) * Seconds;
        if (Walks(broom, [step], seat, since, out _) is { } goes) return goes; if (hour < Full) return new(seat, Front(1), true, Work.Eats, 0); return Walks(seat, [step], broom, (hour - Full) * Seconds, out _);
    }

    private const float Ring = 2.41f, First = .23f, Turns = 12, Step = .26f;
    private static Tokowa.Stand Kettle(float angle) { var out_ = new Vector3(Cos(First + angle), 0, Sin(First + angle)); return new(Yard.On(Yard.Kettle.X + out_.X * Ring, Yard.Kettle.Y + out_.Z * Ring), out_, false, Work.Leans, 0); }
    /// <summary>With his back to the kettle he draws the sand straight, some strokes at each place and then a step to the side. Where the bowls stand he turns round and comes back.</summary>
    private static Tokowa.Stand Rakes(ProjectGame w, float since)
    {
        int k = (int)(since / Turns); float t = Math.Clamp((since - k * Turns - Turns + 1.4f) / 1.4f, 0, 1); static float At(int k) { k %= 30; return k <= 9 ? k : k <= 24 ? 18 - k : k - 30; }
        if (since > 30 * Turns) return Kettle(0); return Kettle(Step * float.Lerp(At(k), At(k + 1), t)) with { Does = Work.Rakes, Speed = t > 0 && t < 1 ? .40f : 0 };
    }

    // ---------------------------------------------------------------- the axe

    private const float Stroke = 7.5f; public const float Hit = .50f; private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>The handle from its end to the iron, in the measure of a body of a metre and a half. It goes up over the shoulder, falls, stays in the block, and is drawn out again.</summary>
    private static (Vector3 End, Vector3 Way) Axe(float t)
    {
        float up = S(.22f, .42f, t) * (1 - Pow(Math.Clamp((t - .46f) / .04f, 0, 1), 1.6f)), aside = Max(1 - S(.14f, .24f, t), S(.62f, .74f, t)); float a = float.Lerp(-.52f, 1.35f, up); var grip = Vector3.Lerp(new(.02f, .82f, .24f), new(-.02f, 1.16f, .12f), up); var way = new Vector3(0, Sin(a), Cos(a));
        // While the left hand puts up the next piece, the right one holds the axe beside the knee.
        return (Vector3.Lerp(grip, new(-.25f, .80f, .06f), aside), Vector3.Normalize(Vector3.Lerp(way, new(-.18f, -.55f, .80f), aside)));
    }
    /// <summary>How many strokes of the rake there have been. A rake is set down at each whole number.</summary>
    public static float Strokes(ProjectGame w, float blend) => (w.Tick % 90000 + blend) / 60f * .33f;
    public static float Turn(ProjectGame w, float blend) => (w.Tick % 90000 + blend) / 60f / Stroke % 1;
    private static Action<Stance> Chops(float t) => s =>
    {
        var (end, way) = Axe(t); float puts = S(.66f, .80f, t) * (1 - S(.97f, 1, t)) + (t < .16f ? 1 - S(.04f, .16f, t) : 0), low = S(.46f, .50f, t) * (1 - S(.58f, .70f, t)), bow = .34f * Min(1, puts) + .24f * low, up = S(.22f, .42f, t) * (1 - S(.46f, .50f, t)); Vector3 l = s.At("foot.L"), r = s.At("foot.R");
        s.Hips(new(0, -.05f - .07f * Max(low, puts), -.06f * Max(low, puts)), 0, .5f * bow).Bend("spine", 0, .5f * bow - .10f * up).Bend("chest", 0, .5f * bow - .10f * up).Bend("neck", 0, .10f * Max(low, puts) + .12f * up);
        s.Leg(true, l + new Vector3(.05f, 0, .10f), new(.25f, 0, 1), new(.2f, 0, 1)).Leg(false, r + new Vector3(-.05f, 0, -.10f), new(-.25f, 0, 1), new(-.35f, 0, 1)).Hold(false, end + way * .03f, way, new(.45f, .5f, .5f), 1, new(-1, -.6f, -.2f));
        float one = S(.58f, .68f, t) + (t < .2f ? 1 - S(.12f, .22f, t) : 0); if (one < .02f) s.Hold(true, end + way * .34f, way, new(-.45f, .5f, .5f), 1, new(1, -.6f, -.1f));
        else { var wrist = Piece(t); var both = end + way * .34f; s.Arm(true, Vector3.Lerp(both, wrist, Min(1, one)), new(-.55f, -.55f, .60f), new(-.8f, 0, -.3f), .45f, new(1, -.2f, -.2f)); }
    };
    /// <summary>Where the left wrist is while it has to do with the wood: down beside the foot where the pile lies, and then over the block.</summary>
    private static Vector3 Piece(float t) { float on = t < .3f ? 1 : S(.80f, .93f, t); return Vector3.Lerp(new(.40f, .46f, .40f), new(.13f, .66f, .70f), on) + new Vector3(0, .16f * Sin(on * PI), 0) + new Vector3(.20f, .18f, -.20f) * S(.04f, .16f, t < .3f ? t : 0); }

    private static readonly House Iron = new("tokowa-axe", (m, _, _) =>
    {
        // From the end of the handle, with the edge down. Forward is +Z.
        m.Log(Looks.Hinoki, new(0, 0, -.06f), new(0, 0, .80f), .018f, .016f, new(0, -.015f, 0), new(.72f, .58f, .44f), .02f, 8); m.Box(Looks.Steel, new(.024f, .17f, .085f), Matrix4x4.CreateTranslation(0, -.05f, .765f), new(.75f, .75f, .78f), .006f);
    }, 1),
    Billet = new("tokowa-billet", (m, _, _) => m.Log(Looks.Damp, default, new(0, .30f, 0), .085f, .080f, default, new(.72f, .58f, .48f), .03f, 12), .4f),
    Half = new("tokowa-half", (m, _, _) => { m.Box(Looks.Clean, new(.15f, .30f, .012f), new Vector3(0, .15f, .004f), new(1.1f, .86f, .62f), .002f); m.Sheet(Looks.Damp, (u, v) => { float a = u * PI; return new(Cos(a) * .082f, v * .30f, Sin(a) * .078f); }, 10, 2, Vector3.UnitZ, (u, v) => new(u * .26f, v * .3f), (_, _) => new(.72f, .58f, .48f, 1)); m.Sheet(Looks.Clean, (u, v) => { float a = u * PI; return new(Cos(a) * .082f * v, .30f, Sin(a) * .078f * v); }, 10, 2, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(1.1f, .88f, .64f, 1)); }, .4f);

    /// <summary>The axe, in his hands or in the block, and the piece that is being split.</summary>
    public static void Draw(Canvas canvas, ProjectGame w, bool gone)
    {
        if (!canvas.Sees(Yard.Block, 2, 90)) return; var s = gone ? default : Tokowa.Where(w, "kyubei"); var top = Yard.Block + new Vector3(0, .46f, 0); float yaw = Atan2(Cuts.X, Cuts.Z);
        if (s.Deed != Deed.Chops || !Folk.People.Has("kyubei")) { Iron.Draw(canvas, Matrix4x4.CreateTranslation(0, .12f, -.765f) * Matrix4x4.CreateRotationX(-.42f) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(top)); return; }
        float t = Turn(w, canvas.Blend); var (end, way) = Axe(t); var body = Folk.People.Place("kyubei"); Iron.Draw(canvas, Matrix4x4.CreateWorld(end, -way, Vector3.UnitY) * body, moves: true);
        if (t is > .66f and < .93f) { var hand = Folk.People.Tools("kyubei").Left.Translation; float stands = S(.74f, .92f, t); var foot = Vector3.Lerp(hand - new Vector3(0, .15f, 0) + Cuts * .06f, top, S(.86f, .93f, t)); Billet.Draw(canvas, Matrix4x4.CreateTranslation(0, -.15f, 0) * Matrix4x4.CreateRotationX(1.2f * (1 - stands)) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(foot + new Vector3(0, .15f, 0)), moves: true); }
        else if (t is >= .93f or < Hit - .004f) Billet.Draw(canvas, Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(top), moves: true);
        else
        {
            // It opens, falls to both sides, and lies there until he bends for the next.
            float since = (t - Hit) * Stroke, over = Min(1, since * 2.6f), falls = Math.Clamp((since - .22f) / .30f, 0, 1); foreach (int side in (int[])[-1, 1]) Half.Draw(canvas, Matrix4x4.CreateRotationX(1.5f * over * over) * Matrix4x4.CreateRotationY(yaw + side * PI / 2) * Matrix4x4.CreateTranslation(top + Vector3.Transform(Vector3.UnitZ, Matrix4x4.CreateRotationY(yaw + side * PI / 2)) * (.03f + .34f * over) - new Vector3(0, .38f * falls * falls, 0)), moves: true, copy: side + 1);
        }
    }

    // ---------------------------------------------------------------- the small clothes

    /// <summary>How much of a piece hangs on the pole, from nothing to all of it.</summary>
    private static float Hung(ProjectGame w, int i)
    {
        float h = w.Hour; bool takes = h > 12; var day = All.Value["umeno"]; int k = takes ? 4 : 0; if (h < day[k].From) return takes ? 1 : 0;
        float since = (h - day[k].From) * Seconds - Long(Ends(day[takes ? 3 : ^1]), day[k].Way, day[k].Place) / Pace, on = Math.Clamp((since - i * Each - (takes ? 6.6f : 5.2f)) / 1.3f, 0, 1); return takes ? 1 - on : on;
    }
    private static float Long(Vector3 from, Vector3[] way, Vector3 to) { float all = 0; foreach (var p in way) { all += Exact.Far(p, from); from = p; } return all + Exact.Far(to, from); }
    public static void Wash(Canvas canvas, ProjectGame w) { var at = Yard.WashAt(canvas.Time); Yard.Wash[0].Draw(canvas, at, moves: true); for (int i = 0; i < Clothes; i++) if (Hung(w, i) is > .01f and var much) Yard.Wash[i + 1].Draw(canvas, much >= 1 ? at : Matrix4x4.CreateScale(1, .12f + .88f * much * much, 1) * at, moves: true); var s = Tokowa.Where(w, "umeno"); if (s.Deed is Deed.Hangs or Deed.Takes) Basket(canvas, s, canvas.Blend); }
    /// <summary>The basket with the small clothes stands at her feet, and she pushes it along. What she has in her hands is folded once.</summary>
    private static void Basket(Canvas canvas, in Tokowa.Stand s, float blend)
    {
        float since = s.Since + blend / 60, t = since % Each; bool takes = s.Deed == Deed.Takes; if (takes) t = Each - 2.6f - t; int i = Math.Min((int)(since / Each), Clothes - 1); var (along, out_) = Line(); var at = Ground.On(s.Feet + along * .46f - out_ * .10f); Yard.Stub.Draw(canvas, Matrix4x4.CreateTranslation(at), RenderPass.Color, true);
        int left = takes ? t < 2 ? i + 1 : i : Clothes - i - (t > 2 ? 1 : 0); for (int k = 0; k < left; k++) { int which = takes ? k : Clothes - 1 - k; Folded[which].Draw(canvas, Matrix4x4.CreateRotationY(k * .5f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .07f + .035f * k, 0)), moves: true); }
        if (t is < 2 or > 5.3f || since >= Clothes * Each) return; var (l, r) = Folk.People.Tools("umeno"); var hands = (l.Translation + r.Translation) / 2; Folded[i].Draw(canvas, Matrix4x4.CreateRotationX(.5f) * Matrix4x4.CreateRotationY(Yard.Line.Turn) * Matrix4x4.CreateTranslation(hands), moves: true, copy: 1);
    }
    private static readonly House[] Folded = [.. Yard.Dyes.Select((dye, i) => new House("tokowa-folded-" + i, (m, _, _) => { for (int k = 0; k < 2; k++) m.Box(Looks.Hemp, new(.24f, .022f, .17f), new Vector3(0, -.012f + k * .024f, .006f * k), dye * (1 - .12f * k), .010f); }, .3f))];
    private static Action<Stance> Cloth(float since, bool takes) => s =>
    {
        float t = since % Each; if (takes) t = Each - 2.6f - t; float bends = S(.4f, 1.8f, t) * (1 - S(2.4f, 3.8f, t)), lifts = S(3.0f, 5.0f, t) * (1 - S(6.4f, 7.2f, t)), smooth = S(6.8f, 7.4f, t) * (1 - S(11.6f, 12.4f, t)), much = Math.Clamp(Max(bends, Max(S(2.2f, 3.2f, t) * (1 - S(6.9f, 7.4f, t)), smooth)), 0, 1), down = .5f + .5f * Sin((t - 7.2f) * 2.4f); if (much < .01f) return;
        s.Hips(new(0, -.16f * bends, -.10f * bends), 0, .40f * bends).Bend("spine", 0, .40f * bends - .05f * lifts).Bend("chest", 0, .30f * bends - .05f * lifts).Bend("neck", 0, .20f * bends - .22f * lifts);
        var hands = Vector3.Lerp(new(.15f, 1.02f, .30f), new(.17f, .42f, .46f), bends); hands = Vector3.Lerp(hands, new(.12f, 1.50f, .34f), lifts); hands = Vector3.Lerp(hands, new(.08f, 1.44f - .30f * down, .36f), smooth);
        s.Part(much, b => b.Arm(true, hands, new(-.15f, .75f * (1 - bends) - .6f * bends, .55f), new(-.5f, -.1f, .8f), .35f, new(.7f, -.7f, -.1f)).Arm(false, hands with { X = -hands.X }, new(.15f, .75f * (1 - bends) - .6f * bends, .55f), new(.5f, -.1f, .8f), .35f, new(-.7f, -.7f, -.1f)));
    };

    public static Action<Stance>? Stance(ProjectGame w, in Tokowa.Stand s, float blend) => s.Deed switch { Deed.Chops => Chops(Turn(w, blend)), Deed.Hangs => Cloth(s.Since + blend / 60, false), Deed.Takes => Cloth(s.Since + blend / 60, true), _ => null };
    public static IEnumerable<House> Pieces => [Iron, Billet, Half, .. Folded];
}
