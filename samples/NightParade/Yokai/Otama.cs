using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Tale;
using Town = MantisProject.Tale.Town;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// "A face at the windows. Thirty mon for a name." A door in the street stands open a hand wide, and out of it goes a neck. One can follow the face, or follow the neck the other way.
/// She is asleep, and knows nothing of it. There is nobody to fight, and only you decide what the morning is told.
/// After the long necks of Toriyama Sekien (1776) and the older tales, in which the head goes about while the body sleeps.
/// </summary>
internal sealed class Otama : Hunt
{
    public override string Id => "otama";
    public override string Title => "A face at the windows";
    private static readonly Place Street_ = new("otama-street", "Momiji", Region.Red, -325.8f, -291.6f, 4, "hunt");
    public override Place Where => Street_;
    public override Step[] Steps { get; } = [new("night", Night), new("morning", Morning)];
    /// <summary>When the lamps are lit, in the street, once the strip has been taken from the board.</summary>
    public override bool Ready(ProjectGame w) => w.Fact("rest.otama") != "" ? w.Hour is > 5.7f and < 18 && Far(w.Hunter.Feet, Gap) < 45 : w.Fact("otama") == "asked" && w.Hour is > 18.3f or < 4 && Far(w.Hunter.Feet, Gap) < 45;

    internal enum Goes { In, Pass, Back, Out, Listen, Home, Look, Knock, Fright, Done }
    private sealed record Stop(Vector3 At, Vector3 Look, int Wait = 0, string Hears = "", bool Back = false);

    internal sealed class Now
    {
        public LongNeck? Neck; public readonly LongNeckPicture Picture = new(); public Goes Goes; public int At, Ticks, Glared, Seen, Knocks, Met = -1; public bool Shut, Waits; public Wake.Guest? She, Head; public Meal? Meal; public int Said, Choice = -1, Since;
        public int Plan = -1, Pick = -1, Wait, Stuck, Aside; public Vector3 Was;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); if (Of(w).Meal is { } meal) meal.Up(w); Games.Remove(w); }
    /// <summary>The town sleeps: from late in the evening only one window has light.</summary>
    public static bool Sleeps(ProjectGame w) => (w.Running is Otama || w.Fact("rest.otama") != "") && w.Hour is (> 22.4f or < 4.6f);

    // ---------------------------------------------------------------- the street

    /// <summary>Her door. The gap is narrower than a head and wider than a neck.</summary>
    private const int Teahouse_ = 15; private static readonly string Leaf = "door." + Teahouse_;
    // The left edge of the leaf, which slides to the right.
    private static readonly Lazy<Vector3> Gap_ = new(() => { var (_, at, way) = Momiji.Doors.First(d => d.House == Teahouse_); return Ground.On(at + Scale(way, -.5f) - Scale(new(way.Z, 0, -way.X), .74f), 1.32f); });
    public static Vector3 Gap => Gap_.Value;
    internal static Vector3 Bench => Momiji.On(13.4f, -2.35f, .5f);
    private static readonly Lazy<Stop[]> Round = new(() =>
    [
        new(Momiji.On(16.3f, -1.95f, 1.55f), Momiji.On(18, 0, 1.6f)), new(Momiji.On(18.5f, -.6f, 2.3f), Momiji.On(22, 4, 1.7f)), new(Momiji.On(20.6f, 1.90f, 1.62f), Momiji.On(20.6f, 4.2f, 1.6f), 250),
        new(Momiji.On(22.5f, .2f, 2.4f), Momiji.On(25, -5, 1.7f)), new(Momiji.On(24.0f, -2.50f, 1.60f), Momiji.On(24.0f, -5.2f, 1.5f), 230),
        new(Momiji.On(27.5f, 0, 2.3f), Momiji.On(29, 4, 1.7f)), new(Momiji.On(30.6f, 1.95f, 1.62f), Momiji.On(30.6f, 4.2f, 1.6f), 220),
        new(Momiji.On(16.3f, -1.65f, 1.6f), Momiji.On(8, 0, 1.6f), 0, "", true), new(Momiji.On(8, -1.2f, 2.35f), Momiji.On(-14, 0, 1.6f)), new(Momiji.On(-4, -.6f, 2.2f), Momiji.On(-14, 0, 1.6f)),
        new(Momiji.On(-13.75f, -.4f, 1.58f), Momiji.On(-16, -.4f, 1.55f), 480, "“He counts the rice again. He counts it every night.”")
    ]);

    /// <summary>From her door round the corner of the house to the window of the room above it, past it, and on.</summary>
    private static readonly Lazy<Vector3[]> Past = new(() =>
    {
        var west = Loft.West; var window = Loft.Window; float front = Dot(Gap - window, Out) + .9f; Vector3 At(float x, float z, float y) => window + Scale(west, x) + Scale(Out, z) + new Vector3(0, y, 0);
        return [Gap + Scale(Out, 1.5f), At(.4f, Math.Max(front, 2.6f), -1.3f), At(.85f, 1.9f, -.55f), At(.30f, .10f, .06f), At(.75f, -1.9f, .35f)];
    });

    // ---------------------------------------------------------------- the night

    private static IEnumerable<Func<bool>> Night(ProjectGame w)
    {
        if (w.Hour is < 18 and > 4.6f) w.Hour = 20.5f; var n = Of(w); w.Facts.Remove("otama.night");
        yield return () => n.Waits || w.Hour is > 22.5f or < 4;
        if (n.Waits) { w.Hour = 23.2f; if (w.Hunter.Lamp.Yours) w.Hunter.Lamp.Lit = false; w.Cue("wood", Gap, .5f); w.Speak("One after the other the lamps go out. Then a door slides, a hand wide, and nobody comes.", 330); }
        n.Neck = new(); n.Neck.Place(Gap - Scale(Out, .42f), Out, Out); n.Goes = Goes.Out; n.Ticks = 0;
        // Whoever lies in the room above her sees her pass, and she looks in. Until then she is still below the window.
        if (Upstairs.Inside(w)) { n.Goes = Goes.Pass; for (int i = 0, leg = 0; i < 1600 && leg < 3; i++) { n.Neck.Go(Past.Value[leg], 5, Past.Value[leg + 1]); if (Length(n.Neck.Head - Past.Value[leg]) < .30f) leg++; } }
        yield return () => n.Goes == Goes.Done || n.Met >= 0 && n.Goes == Goes.Knock || w.Hour is > 4.6f and < 12;
        if (w.Fact("otama.night") == "") w.Facts["otama.night"] = "quiet";
    }
    private static Vector3 Out => Unit(Flat(Momiji.On(16.35f, -3) - Momiji.On(16.35f, -5)));

    public override void Tick(ProjectGame w)
    {
        // Whoever walks out of the town without a word can come back on any day. She still wants to know, and nothing else waits for it.
        if (w.Fact("hunt.otama") == "morning" && Of(w) is { Choice: < 0, Waits: false } && Far(w.Hunter.Feet, Gap) > 110) { w.Rest("morning"); return; }
        var n = Of(w); if (n is { She: { } brings, Meal: { } meal }) meal.Tick(w, brings); n.She?.Tick(); n.Head?.Tick(); bool gone = n.Neck == null || n.Goes is Goes.In or Goes.Done; w.Facts[Leaf] = gone ? n.Meal?.Open == true ? "open" : "" : n.Shut ? "pinched" : "ajar"; if (gone) return; var neck = n.Neck!; n.Ticks++; var h = w.Hunter; var lamp = h.Lamp;
        var eyes = h.Eyes; var to = eyes - neck.Head; float far = Length(to); bool before = Dot(neck.Ahead, Unit(to)) > .25f;
        // One sees whose face it is only from the front, and only close by.
        if (n.Goes != Goes.Pass && far < 7 && before && Dot(h.Sight, Scale(Unit(to), -1)) > .92f) { if (++n.Seen == 50 && w.Fact("otama.face") == "") { w.Facts["otama.face"] = "1"; w.Tell("You know this face. This morning it asked whether you had eaten.", 260); } }
        // Light in her eyes, or a hard hand on the neck, and it runs home.
        if (n.Goes is not (Goes.Fright or Goes.Knock or Goes.Pass))
        {
            var near = neck.Nearest(h.Eyes + Scale(h.Sight, .9f)); bool light = lamp.Lit && lamp.Where != LampAt.Lost && Length(lamp.At - neck.Head) < 4.2f && Dot(neck.Ahead, Unit(lamp.At - neck.Head)) > .30f, cut = h.Act == Act.Cut && h.Ticks is > 3 and < 10 && Math.Min(near.Far, far) < .55f;
            n.Glared = light ? n.Glared + 1 : Math.Max(0, n.Glared - 1); if (cut || n.Glared > 34) { n.Goes = Goes.Fright; n.Ticks = 0; w.Facts["otama.night"] = cut ? "cut" : "fright"; w.Cue("breath", neck.Head, 1.2f); w.Stop(3); return; }
        }
        switch (n.Goes)
        {
            case Goes.Pass:
                // First only a breath outside. Then a face in the window for as long as one needs to be sure, and a neck that is still going by when the face has long gone.
                if (n.Ticks == 40) w.Cue("breath", neck.Head, .5f); if (n.Ticks < 100) { neck.Go(Past.Value[2], .3f, Past.Value[3]); break; }
                if (n.Ticks < 330) neck.Go(Past.Value[3], 1.5f, n.Ticks is > 150 and < 270 ? eyes : Past.Value[4]); else neck.Go(Past.Value[4], 1.3f, Past.Value[4] - Scale(Out, 3)); if (n.Ticks == 215) w.Cue("breath", neck.Head, .8f); if (n.Ticks == 400) neck.Gulps.Add(0);
                if (n.Ticks > 560) { n.Goes = Goes.Back; n.Ticks = 0; } break;
            case Goes.Back: if (neck.Home(3.4f, neck.Line[^1] + Scale(neck.Ahead, 2)) || neck.Long < 1.6f) { n.Goes = Goes.Out; n.Ticks = 0; } break;
            case Goes.Out:
                var stop = Round.Value[n.At]; if (stop.Back) { if (neck.Home(2.6f, neck.Line[^1] + Scale(neck.Ahead, 2)) || neck.Long < 1.6f) { if (n.Shut) { n.Goes = Goes.Knock; n.Ticks = 100; } else Next(n); } break; }
                neck.Go(stop.At, 1.9f, n.Ticks > 60 || stop.Wait == 0 ? stop.Look : stop.At); if (Length(neck.Head - stop.At) < (stop.Wait > 0 ? .07f : .5f)) { if (stop.Wait > 0) { n.Goes = Goes.Listen; n.Ticks = 0; } else Next(n); }
                break;
            case Goes.Listen:
                var here = Round.Value[n.At]; neck.Go(here.At + new Vector3(0, .02f * SinCos(n.Ticks * .021).Sin, 0), .5f, here.Look); if (n.Ticks % 150 == 90) { neck.Gulps.Add(0); w.Cue("breath", neck.Head, .35f); }
                if (here.Hears != "" && n.Ticks == 200 && far < 11) { w.Speak(here.Hears, 330); w.Facts["otama.heard"] = "1"; }
                if (n.Ticks > here.Wait) { if (here.Hears != "") { n.Goes = Goes.Look; n.Ticks = 0; } else Next(n); }
                break;
            case Goes.Look:
                // Who stands there in the dark is looked at, from a hand's breadth away, by eyes that are open and see nothing.
                if (n.Ticks < 420 && far < 16 && n.Met < 420) { var face = eyes - Scale(Unit(Flat(to)), .62f) + new Vector3(0, .02f, 0); neck.Go(face, 1.5f, eyes); if (far < .95f && ++n.Met == 40) { w.Cue("breath", neck.Head, .7f); w.Facts["otama.met"] = "1"; } if (n.Met > 170) { n.Ticks = 420; } break; }
                Shutting(w, n, 2.4f); break;
            case Goes.Home: Shutting(w, n, 2.4f); break;
            case Goes.Fright: Shutting(w, n, 13); break;
            case Goes.Knock:
                // A neck fits through, a head does not.
                int beat = n.Ticks % 190; neck.Go(Gap + Scale(Out, beat is > 150 and < 160 ? .17f : .34f) + new Vector3(0, .30f, 0), beat > 150 ? 2.6f : .5f, Gap + new Vector3(0, .25f, 0)); if (beat == 158) { w.Cue("wood", Gap, .55f); if (++n.Knocks == 3) { n.Met = Math.Max(n.Met, 0); w.Facts["otama.night"] = "shut"; } }
                break;
        }
        static void Next(Now n) { n.At++; n.Ticks = 0; n.Goes = n.At < Round.Value.Length ? Goes.Out : Goes.Home; }
    }
    private static void Shutting(ProjectGame w, Now n, float speed)
    {
        var neck = n.Neck!; var last = neck.Line[^1]; if (n.Shut && neck.Long < 1.3f) { n.Goes = Goes.Knock; n.Ticks = 100; return; }
        if (!neck.Home(speed, last + Scale(neck.Ahead, 1))) return; n.Goes = Goes.Done; w.Cue("wood", Gap, speed > 5 ? 1.1f : .5f); if (speed > 5) w.Dog.Go(Dogs.Heel);
    }

    // ---------------------------------------------------------------- the morning

    private static IEnumerable<Func<bool>> Morning(ProjectGame w)
    {
        // The rest of this night belongs to the room above the teahouse. What the morning is told comes after it.
        if (w.Hour is > 18 or < 4 && w.Fact("hunt.night") == "" && w.Fact("hunt.mill") is ("killed" or "bound" or "settled")) { w.Rest("morning"); yield break; }
        var n = Of(w); bool sat = false; n.Waits = false; if (w.Hour is > 6 and < 18) sat = true;
        yield return () => sat || n.Waits || w.Hour is > 6.4f and < 18; if (!sat && n.Waits) { w.Hour = 7.4f; w.Cue("wood", Gap, .8f); }
        var she = n.She = new("otama", 0, 0, false); she.Feet = she.Before = Ground.On(Town.Tea); she.Ahead = Out; n.Meal = new(); var head = n.Head = new("tadasuke", 0, 0, false); head.Feet = head.Before = Counter; head.Ahead = Unit(Flat(Momiji.On(0, 1.5f) - head.Feet));
        yield return () => { if (n.Meal.Now == Meal.Does.Stands) she.Look = w.Hunter.Feet; if (Far(she.Feet, w.Hunter.Feet) < 5 && MathF.Abs(she.Feet.Y - w.Hunter.Feet.Y) < 1.2f && n.Said == 0) { n.Said = 1; w.Speak(Hello(w), 330); } if (Far(head.Feet, w.Hunter.Feet) < 6) head.Look = w.Hunter.Feet; return n.Choice >= 0; };
        string end = n.Choice switch { 0 => "told", 1 => "quiet", 2 => "named", _ => "wind" }; int t = 0;
        // Whoever says it hears a cup break, and nothing else for a while.
        if (end == "told") { n.Meal.Break(w); yield return () => { she.Look = Meal.Fell - new Vector3(0, .3f, 0); return ++t > 330; }; she.Look = w.Hunter.Feet; w.Speak("“Is that why I know about the headman?”", 320); }
        else if (end == "quiet") w.Speak("“You look at me as if I had something on my face.”", 300);
        else { bool her = end == "named"; Town.Pay(w, 30); w.Speak(her ? "“Otama,” he reads. “She knows a great deal, that woman.”" : "“The wind,” he reads, and pays. The wind cannot complain.", 340); }
        w.Facts["otama"] = end; t = 0; yield return () => { if (++t == 230) n.Meal.End(); return t > 260 && n.Meal.Over || t > 2400; }; if (end is "told" or "quiet") w.Friends++; w.Finish(Verdict.None);
    }
    private static string Hello(ProjectGame w) => w.Fact("otama.night") switch
    {
        "fright" or "cut" => "“My throat,” says Otama. “I must have sung in my sleep.”", "shut" => "“I dreamed I was locked out,” says Otama. “I knocked with my forehead.”", _ => "“I dream of windows,” says Otama. “Stupid dreams. Everybody is asleep.”"
    };
    /// <summary>Where the headman stands in the morning, before the boards with his book.</summary>
    internal static Vector3 Counter => Ground.On(Town.Head + Scale(Unit(Flat(Momiji.On(4, 0) - Momiji.On(-4, 0))), 2.4f));
    internal static bool Knows(ProjectGame w) => w.Fact("otama.face") != "" || w.Fact("otama.in") != "";

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); string step = w.Fact("hunt.otama");
        if (step == "night" && n.Neck == null && !n.Waits) yield return new("otama.wait", Bench, "Sit here until the lamps are out", g => Of(g).Waits = true) { Reach = 2.6f };
        if (step == "night" && n.Neck != null && n.Goes is not (Goes.In or Goes.Done))
        {
            if (w.Fact("otama.in") == "") yield return new("otama.in", Gap + new Vector3(0, .30f, 0), "Look in", g => { g.Facts["otama.in"] = "1"; g.Tell("A blanket that rises and falls, slowly. On the pillow lie a persimmon cloth and the beginning of a neck.", 330); }) { Reach = 2.4f };
            if (!n.Shut && n.Neck.Long > 3) yield return new("otama.shut", Gap - new Vector3(0, .35f, 0), "Slide the door to, as far as it goes", g => { Of(g).Shut = true; g.Cue("wood", Gap, .7f); }) { Reach = 2.4f };
            else if (n.Shut) yield return new("otama.open", Gap - new Vector3(0, .35f, 0), "Slide it open a hand wide", g => { var m = Of(g); m.Shut = false; if (m.Goes == Goes.Knock) m.Goes = Goes.Home; g.Cue("wood", Gap, .7f); }) { Reach = 2.4f };
        }
        if (step == "morning" && n.She == null && !n.Waits) yield return new("otama.dawn", Bench, "Sit here until it gets light", g => Of(g).Waits = true) { Reach = 2.6f };
        if (step != "morning" || n.She is not { } she || n.Choice >= 0) yield break; var at = she.Feet; var door = Counter; foreach (var h in n.Said > 0 && n.Meal != null ? n.Meal.Handles(w) : []) yield return h;
        if (n.Meal is { Sat: true } or { Now: > Meal.Does.Stands })
        {
            if (n.Meal.Ends is not { } ends) yield break; if (Knows(w)) yield return new("otama.tell", ends.Tell, "Tell her what you saw", g => Of(g).Choice = 0) { Reach = 2.8f };
            if (n.Meal.Eaten || !n.Meal.Sat) yield return new("otama.quiet", ends.Quiet, "Drink your tea and say nothing", g => Of(g).Choice = 1) { Reach = 2.8f }; if (n.Meal.Sat) yield break;
        }
        bool stands = n.Meal is not { Now: > Meal.Does.Stands }; if (stands && Knows(w)) yield return new("otama.tell", at + new Vector3(0, 1.62f, 0), "Tell her what you saw", g => Of(g).Choice = 0) { Reach = 2.8f };
        if (stands && n.Said > 0) yield return new("otama.quiet", at + new Vector3(0, 1.10f, 0), "Drink your tea and say nothing", g => Of(g).Choice = 1) { Reach = 2.8f };
        if (Knows(w)) yield return new("otama.name", door + new Vector3(0, 1.62f, 0), "Write on the strip: “Otama”", g => Of(g).Choice = 2) { Reach = 2.8f };
        yield return new("otama.wind", door + new Vector3(0, 1.10f, 0), "Write on the strip: “The wind”", g => Of(g).Choice = 3) { Reach = 2.8f };
    }

    // ---------------------------------------------------------------- the picture

    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (n.She is { } she) { WakePicture.Body(canvas, she, w); n.Meal?.Draw(w, canvas, she); } if (n.Head is { } head) WakePicture.Body(canvas, head, w); if (n.Neck is not { } neck) return;
        // The lamp behind the headman's paper lights what stands before it.
        Counting(canvas); if (Sleeps(w)) canvas.Lights.Add(LocalLight.Point(Momiji.On(-14.05f, -.35f, 1.35f), new Vector3(1, .60f, .28f) * .10f * (1 + .04f * MathF.Sin(canvas.Time * 9)), 4.5f, true) with { Falloff = 1.4f });
        if (n.Goes is Goes.In or Goes.Done) return; n.Picture.Draw(canvas, neck, .30f); LongNeckShow.Head(canvas, n.Picture.Top, true, n.Goes == Goes.Look);
        // Paper and planks throw the lamp back from one side, so that chin and sinews have a shadow.
        var face = canvas.Between(neck.HeadBefore, neck.Head); canvas.Lights.Add(LocalLight.Point(face + neck.Ahead * .55f + Right(neck.Ahead) * .80f + new Vector3(0, .42f, 0), new Vector3(1, .62f, .36f) * (Far(face, Momiji.On(-14, 0)) < 7 ? .080f : .020f), 2.6f, true) with { Falloff = 1.2f, Scatter = 0 });
    }

    /// <summary>The headman on his own paper: he sits, and lays one grain of rice after another from the left to the right.</summary>
    private static void Counting(Canvas canvas)
    {
        var ink = new Vector4(.012f, .007f, .004f, 1); const float l = -.35f, floor = .50f; float t = canvas.Time / 2.6f % 1, over = t < .5f ? t * 2 : 2 - t * 2; over = over * over * (3 - 2 * over); float lean = .03f * over;
        var turn = Matrix4x4.CreateRotationY(Momiji.Toward(0)); void Spot(float x, float y, float wide, float high, float tilt = 0) => canvas.Ball(Matrix4x4.CreateScale(wide, high, .012f) * Matrix4x4.CreateRotationZ(tilt) * turn * Matrix4x4.CreateTranslation(Momiji.On(-14.425f, l - x, floor + y)), ink);
        void Arm(Vector2 a, Vector2 b, float r) { for (int i = 0; i <= 10; i++) { var p = Vector2.Lerp(a, b, i / 10f); Spot(p.X, p.Y, r * (1.2f - i * .03f), r); } }
        Spot(lean, .80f, .085f, .115f, -.12f); Spot(lean - .05f, .91f, .05f, .035f, .3f); Spot(lean - .11f, .87f, .035f, .022f, .7f); Spot(lean + .085f, .785f, .020f, .022f); Spot(lean * .8f, .66f, .055f, .08f); Spot(lean * .5f - .02f, .47f, .20f, .20f, -.15f); Spot(-.03f, .28f, .23f, .17f);
        var hand = new Vector2(.34f + .30f * over, .30f + .13f * MathF.Sin(over * MathF.PI)); var elbow = new Vector2(.22f + .07f * over, .36f); Arm(new(lean + .10f, .56f), elbow, .055f); Arm(elbow, hand, .032f); Spot(hand.X + .03f, hand.Y - .01f, .035f, .022f, -.4f);
        Spot(.40f, .20f, .13f, .055f); Spot(.72f, .19f, .10f, .040f); Spot(.55f, .165f, .34f, .018f);
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>How far along the street a place is.</summary>
    private static float Beside(Vector3 at) => Enumerable.Range(-24, 80).Select(s => (float)s).MinBy(s => Far(Momiji.On(s, 0), at));

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Wait > 0) n.Wait--; PlayerCommand Press(PlayerButtons b) { n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to) { n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0)); }
        PlayerCommand Use_(string id, Vector3 at, float near = 1.7f) => Far(at, h.Feet) > near ? Walk(at) : Look(at, w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default);
        // In the street one walks in the middle, and goes to a front only straight across.
        PlayerCommand Go(string id, Vector3 at, float s) => Far(at, h.Feet) > 6 && Far(Momiji.On(s, 0), h.Feet) > 1.2f ? Walk(Momiji.On(s, 0)) : Use_(id, at);
        if (n.Plan < 0) { n.Plan = random.Value() is var p && p < .3f ? 3 : p < .5f ? 1 : p < .7f ? 2 : p < .85f ? 0 : 3; n.Pick = (int)(random.Value() * 3.999f); }
        if (w.Fact("hunt.otama") == "night")
        {
            if (n.Neck == null) return n.Waits ? default : Go("otama.wait", Bench, 13.4f);
            bool dark = n.Plan != 0; if (dark == h.Lamp.Lit && h.Lamp.Yours && n.Wait == 0) { n.Wait = 24; return new(Held: HandLamp.Key, Pressed: HandLamp.Key); }
            if (n.Plan == 1 && !n.Shut && n.Neck.Long > 3.2f) return Go("otama.shut", Gap - new Vector3(0, .35f, 0), 16.3f); if (n.Plan == 2 && w.Fact("otama.in") == "" && n.Neck.Long > 2) return Go("otama.in", Gap + new Vector3(0, .30f, 0), 16.3f);
            if (n.Goes == Goes.Knock) return Look(n.Neck.Head, default); var face = n.Neck.Head + Scale(Flat(n.Neck.Ahead), n.Plan == 0 ? 2.2f : 1.2f) + Scale(Right(n.Neck.Ahead), 1.8f); if (n.Goes == Goes.Look) return Look(n.Neck.Head, default);
            return Far(face, h.Feet) > 2.4f ? Walk(face) : Look(n.Neck.Head, default);
        }
        if (n.She == null) return n.Waits ? default : Go("otama.dawn", Bench, 13.4f); if (n.Choice >= 0) return default; int pick = !Knows(w) ? n.Pick % 2 == 0 ? 1 : 3 : n.Pick;
        var she = n.She.Feet; if (n.Said == 0) return Go("otama.quiet", she + new Vector3(0, 1.1f, 0), 15);
        // Who does not go to the headman sits down first.
        if (pick < 2 && n.Meal is { } meal) { if (meal.Next(n.Pick + (int)(n.Met & 1)) is { } next) return next.Id == "meal.sit" ? Go(next.Id, next.At, 13) : Look(next.At, next.Id != "" && w.Offer?.Id == next.Id && n.Wait == 0 ? Press(Interact) : default); if (meal.Ends is { } ends) return Look(pick == 0 ? ends.Tell : ends.Quiet, w.Offer?.Id == (pick == 0 ? "otama.tell" : "otama.quiet") && n.Wait == 0 ? Press(Interact) : default); if (meal.Sat) return default; }
        return pick switch { 0 => Go("otama.tell", she + new Vector3(0, 1.62f, 0), 15), 1 => Go("otama.quiet", she + new Vector3(0, 1.10f, 0), 15), 2 => Go("otama.name", Counter + new Vector3(0, 1.62f, 0), Beside(Counter)), _ => Go("otama.wind", Counter + new Vector3(0, 1.10f, 0), Beside(Counter)) };
    }
}
