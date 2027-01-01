using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The first ten seconds with Satori. One sits down at a fire that somebody has left, the flame lies flat although there is no wind, and somebody sits on the other side.
/// It says what you do before you do it. Then a log cracks, and it flinches like everybody else: nobody had thought of that. One meets it at the charcoal burner's fire, in any night after the first hunt has ended.
/// </summary>
internal sealed class Fireside : Hunt
{
    public override string Id => "satori";
    public override string Title => "The second bowl";
    public override Place Where => Isle.Of("charcoal");
    public override Step[] Steps { get; } = [new("fire", Fire), new("fight", Fight)];
    /// <summary>In the night, once the first hunt has ended. It begins far out, where the first flakes fall, and one may go away again. Whoever has run from the fight finds it where it was.</summary>
    public override bool Ready(ProjectGame w) => Dark(w) && w.Fact("hunt.ape") != "" && Far(w.Hunter.Feet, Charcoal.Fire) < (w.Fact("rest.satori") == "fight" ? 13 : 105);
    private static bool Shown(ProjectGame w) => (w.Staged ?? Show.Stage)?.StartsWith("hunt:satori") == true;
    internal static bool Dark(ProjectGame w) => w.Hour is > 19.3f or < 4.4f;
    /// <summary>How white it is there. The snow comes and goes slowly, also when the story is over.</summary>
    private sealed class White { public float Much; }
    private static readonly ConditionalWeakTable<ProjectGame, White> Whites = [];
    internal static void Step(ProjectGame w) { var much = Whites.GetValue(w, _ => new()); Calls(w); much.Much = w.Running is Fireside ? MathF.Min(1, much.Much + 1 / 540f) : MathF.Max(0, much.Much - 1 / 3600f); }
    /// <summary>Whoever has been there by day, or has heard of him, sees the smoke when it gets dark, and thinks of the second bowl. On two evenings, and never again after that.</summary>
    private static void Calls(ProjectGame w)
    {
        if (w.Tick % 240 != 0) return; if (w.Hour is > 8 and < 18) w.Facts.Remove("charcoal.dusk");
        if (!Dark(w) || w.Fact("charcoal.dusk") != "" || w.Hour < 12 || w.Hour > 22 || w.Running != null || w.Chapter != Chapter.Free || w.VoiceTicks > 0 || w.LineTicks > 0 || w.Fact("hunt.ape") == "" || w.Fact("hunt.satori") != "" || w.Fact("rest.satori") != "" || w.Fact("seen.charcoal") == "" && w.Fact("told.charcoal") == "" || w.Fact("charcoal.night") == "2" || Tale.Quiet.Here(w)) return;
        float far = Far(w.Hunter.Feet, Isle.Of("charcoal").At); if (far is < 110 or > 700) return; w.Facts["charcoal.dusk"] = "1";
        w.Facts["charcoal.night"] = w.Fact("charcoal.night") == "" ? "1" : "2"; w.Tell(w.Fact("charcoal.saw") != "" ? "Over the trees stands the smoke of the charcoal burner. By now the second bowl is out." : "Over the trees stands a thin smoke. The charcoal burner is cooking, and it smells of enough for two.", 380); Tale.Heard.Mind(w, "charcoal", "He lives alone, and cooks for two.\nThe smoke over the trees, when it gets dark");
    }
    internal static float Lid(ProjectGame w, float blend) => w.Running is Fireside && Of(w).Sits is >= 0 and var sits ? Offering.Blink(w.Tick - sits + blend) : 0;
    internal static void Forget(ProjectGame w) { Whites.Remove(w); Games.Remove(w); }
    internal static bool Snowy(ProjectGame w) => Whites.TryGetValue(w, out var much) && much.Much > .02f;
    /// <summary>The fire burns in every night, until nobody lights it any more.</summary>
    private static bool Burns(ProjectGame w) => w.Fact("hunt.satori") is not ("killed" or "bound") && w.Hour is > 17.6f or < 5.6f && w.Fact("hunt.satori") is not ("killed" or "bound");

    /// <summary>The ticks at which things happen, counted from the moment one sits.</summary>
    internal const int Flat = 150, Comes = 168, Speaks = 262, Second = 560, Dog = 760, Cracks = 1010, Lies = 1330, Gone = 1348;
    internal sealed class Now { public long Sits = -1; public int T = -1, Heard = -9999, Said = -1; public bool No, Dogs; public Vector3 At, Noise; public readonly SatoriMotion Body = new(); public SnowTracks? Snow; public float Went; public int Steps; public Satori? It; public int Plan = -1, Wait, Answer, Stuck, Aside, Cuts; public Hears Last; public Vector3 Was, Trod; public Verdict Wish; public readonly SkinPose?[] Poses = new SkinPose?[3]; public bool Here => T is >= Comes and < Gone; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); if (Of(w).T >= 0) { w.Hunter.Seated = false; w.Hunter.Low = 1.02f; } Games.AddOrUpdate(w, new Now { Snow = Of(w).Snow, Steps = Of(w).Steps }); w.Bound = 0; w.Dog.Leave(); }

    /// <summary>The first snow falls straight down, and only here, while this is told.</summary>
    internal static float Snows(ProjectGame w, Vector3 at) => Whites.TryGetValue(w, out var much) && much.Much > 0 ? much.Much * (1 - Math.Clamp((Far(at, Isle.Of("charcoal").At) - 60) / 60, 0, 1)) : 0;

    private static IEnumerable<Func<bool>> Fire(ProjectGame w)
    {
        var n = Of(w); if (Shown(w)) { var from = Charcoal.On(-3.6f, 11.5f); w.Hunter.Place(from, Charcoal.Fire - from); w.Hunter.Lamp.Lit = false; w.Dog.Place(Charcoal.On(-2.2f, 11.2f), Hounds.Dogs.Heel); Whites.GetValue(w, _ => new()).Much = 1; }
        yield return () => n.T >= 0; w.Dog.Visit(Charcoal.On(1.15f, 1.25f), Charcoal.Fire); yield return () => n.T > Gone + 40; Says(w, "“Stand up. You want to.”", 160); yield return () => n.T > Gone + 130;
    }
    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        // It stands where you came from, and you have not heard it go there.
        var n = Of(w); var h = w.Hunter; if (Far(h.Feet, Charcoal.Fire) > 14) h.Place(Charcoal.Seat, new(0, 0, 1));
        var it = n.It = new Satori(w, 17 + w.Falls * 13); it.Place(Charcoal.On(.6f, 6.2f), Charcoal.Fire - Charcoal.On(.6f, 6.2f)); w.Foes.Add(it); if (w.Dog.Mood != Dogs.Hurt) w.Dog.Go(Dogs.Fight);
        yield return () => false;
    }
    private static void End(ProjectGame w, Verdict verdict)
    {
        var s = Of(w).It!; Blade.Hands.Learns(w, "half", Blade.Hands.How(verdict)); if (verdict == Verdict.Killed) { w.Bones++; w.Cue("cut", s.Heart, 1.4f); w.Cue("flesh", s.Heart, 1); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", s.Heart, 1.2f); } else { w.Friends++; w.Cue("breath", s.Head, .8f); }
        s.Go(Hears.Gone); w.Finish(verdict); w.Speak(verdict switch
        {
            Verdict.Killed => "“You thought of my bowl,” it says. It was a kind thought. Then nobody says what you think.",
            Verdict.Bound => "On the page somebody old holds both hands over his ears. The moss is still green.",
            _ => "You go up with it, above the last trees. There is only wind there. It takes the moss out of its ears."
        }, 480);
    }
    public override bool Asks(ProjectGame w) => Of(w).It is { Mood: Hears.Kneels, Ticks: > 60 };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Satori { Mood: Hears.Kneels } s) return false; if (s.Ticks > 60) End(w, Verdict.Killed); return true; }
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (Of(w).It is not { Mood: Hears.Kneels } s) return false; if (s.Ticks < 60) return true;
        // The rope wants to be tied while you look elsewhere.
        if ((input.Held & (PlayerButtons.Reload | PlayerButtons.Inventory)) != 0) { if (Dot(Unit(s.Heart - w.Hunter.Eyes), w.Hunter.Sight) > .80f) { if (w.Bound > 0 || s.Ticks % 200 == 0) w.Tell("It hears the knot. Look somewhere else while you tie it.", 150); w.Bound = 0; } else if ((w.Bound += 1 / 75f) >= 1) { w.Bound = 0; End(w, Verdict.Bound); } } else w.Bound = 0;
        if ((input.Pressed & PlayerButtons.Interact) != 0 && Far(w.Hunter.Feet, s.Feet) < 3) End(w, Verdict.Settled);
        return true;
    }

    private static SnowTracks Snowed(Now n)
    {
        if (n.Snow is { } there) return there; var snow = n.Snow = new(new WeatherTimeline(7, null, new WeatherKey(0) { Snow = .02f, Temperature = -2 })) { Thickness = .09f }; Charcoal.Melt(snow);
        // Somebody has walked here before you, barefoot, out of the wood and toward the fire. In the middle of the clean snow it ends.
        Vector3 a = Charcoal.On(-9.5f, 17), b = Charcoal.On(-1.6f, 5.6f), side = Right(Unit(Flat(b - a))); int count = (int)(Far(a, b) / .56f); for (int i = 0; i <= count; i++) Foot(snow, 0, Mix(a, b, i / (float)count) + Scale(side, .35f * MathF.Sin(i * .33f) * (1 - i / (float)count)), Unit(Flat(b - a)), i % 2 * 2 - 1, .31f);
        return snow;
    }
    private static void Foot(SnowTracks snow, int tick, Vector3 at, Vector3 ahead, int side, float length)
    {
        var foot = at + Scale(Right(ahead), .095f * side); var way = Unit(ahead + Scale(Right(ahead), .16f * side)); Vector3 On(float t) => Ground.On(foot + Scale(way, length * t)); snow.Press(new(tick, On(-.36f), On(-.30f), .115f, 1)); snow.Press(new(tick, On(-.2f), On(.10f), .095f, .85f)); snow.Press(new(tick, On(.18f), On(.34f), .135f, 1));
    }
    /// <summary>Called when the weather is in the picture.</summary>
    public static void Prints(Canvas canvas, ProjectGame w) { if (Snowy(w)) Snowed(Of(w)).Update(canvas.Scene, (int)w.Tick); }

    private static void Says(ProjectGame w, string text, int ticks) { Of(w).Said = Of(w).T; w.Speak(text, ticks); }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter;
        // Its feet leave prints too, when it takes the trouble to walk.
        if (n.It is { Here: true } it && Far(it.Feet, n.Trod) > .62f) { n.Trod = it.Feet; if (it.Mood is not (Hears.Aside or Hears.Slips)) Foot(Snowed(n), (int)Math.Min(int.MaxValue, w.Tick), it.Feet, it.Ahead, it.Age / 20 % 2 * 2 - 1, .31f); }
        // Your own feet go into the snow as well.
        n.Went += Far(h.Feet, h.FeetBefore); if (n.T < 0 && n.Went > .68f) { n.Went = 0; Foot(Snowed(n), (int)Math.Min(int.MaxValue, w.Tick), h.Feet, h.Ahead, n.Steps++ % 2 * 2 - 1, .27f); }
        // Whoever goes away again, or waits until it is light, has met nobody. And it lets everybody go: it knows that they will come back.
        float far = Far(h.Feet, Charcoal.Fire); if (n.It is { Mood: not Hears.Kneels } && far > 48) { w.Rest("fight"); w.Speak("“You will come back. You have just thought of it.”", 260); return; } if (n.It == null && n.T < 0 && (far > 130 || !Dark(w) && !Shown(w))) { w.Rest("fire"); return; }
        // While one sits down the eyes are shut for a moment.
        if (n.T < 0 && n.Sits >= 0 && w.Tick - n.Sits >= 12) { n.T = 0; h.Lamp.Lit = false; h.Seated = true; h.Low = .96f; h.Feet = h.FeetBefore = Charcoal.Seat; h.Yaw = h.YawBefore = 0; h.Pitch = h.PitchBefore = -.30; }
        if (n.T < 0) return; int t = ++n.T; h.Feet = h.FeetBefore = Charcoal.Seat; if (h.Wants && t > Gone + 60) { Clear(w); return; }
        if (t == Flat) w.Cue("breath", Charcoal.Fire, .5f);
        if (t == Speaks) Says(w, "“You will look up now.”", 200);
        bool dog = Dot(Unit(w.Dog.Feet + new Vector3(0, .4f, 0) - h.Eyes), h.Sight) > .93f;
        // Your hand has not moved yet.
        if (!n.No && t > Speaks + 160 && t < Cracks - 100 && (h.Act != Act.Ready || h.Guarding || t >= Second)) { n.No = true; Says(w, "“No.”", 130); }
        else if (!n.Dogs && n.No && t > n.Said + 110 && t < Cracks - 60 && (dog || t >= Dog)) { n.Dogs = true; Says(w, "“It is afraid. You are too.”", 190); }
        if (t == Cracks) { (n.Heard, n.Noise) = (t, Charcoal.Fire); w.Cue("branch", Charcoal.Fire, .9f); w.Hush(); }
        if (t == Lies) w.Cue("breath", Charcoal.Fire, .6f);
        if (n.Here) Sit(n, t, dog);
    }

    private static void Sit(Now n, int t, bool dog)
    {
        var p = SatoriPose.Squat; int since = t - n.Heard; var want = n.Body.Want; Array.Clear(want); void Face(string shape, float much) => want[Array.IndexOf(SatoriFace.Shapes, shape)] = much;
        // It listens past you, a little to one side, and rocks as old people do.
        float rock = MathF.Sin(t * .021f), turn = .16f * MathF.Sin(t * .0083f + 1); p.Front = new(turn, -.06f + .02f * rock, -1); p.Tilt = .26f + .06f * rock; p.Hips += new Vector3(0, 0, .010f * rock); n.Body.Gaze = new(.22f - turn, .10f);
        // Your own face, a little before you make it: surprise when it is there, a hard mouth before your hand goes to the sword, and worry for the dog.
        if (t < Speaks + 70) { Face("lift", .9f); Face("smile", .15f); } else if (t is > Second - 40 and < Second + 90) { Face("brow", .75f); Face("squint", .4f); } else if (dog || t is > Dog - 40 and < Dog + 170) { Face("worry", 1); Face("sulk", .35f); } else { Face("smile", .55f); Face("lift", .25f); }
        (n.Body.EarL, n.Body.EarR) = (.25f, .05f);
        // Long fingers lie round the bowl, not through it.
        if (n.Heard < 0) { p.WristL.X -= .020f; p.WristR.X += .020f; p.AlongL.X = .20f; p.AlongR.X = -.20f; p.CurlL = p.CurlR = .22f; }
        if (since is >= 0 and < 300)
        {
            // Nobody has thought of that. It goes back from the fire, both hands come up, and the ears turn before the head does.
            float jump = since < 5 ? since / 5f : MathF.Max(0, 1 - (since - 24) / 90f); jump = Math.Clamp(jump, 0, 1); p.Hips += new Vector3(0, .02f, .10f) * jump; p.Spine = Vector3.Lerp(p.Spine, new(.10f, 1, .10f), jump); p.WristL += new Vector3(-.13f, .10f, .02f) * jump; p.WristR += new Vector3(.12f, .14f, .04f) * jump; p.CurlL *= 1 - .8f * jump; p.CurlR *= 1 - .8f * jump;
            // First it is only frightened, with its face up and its palms out. Then one ear goes to the fire, and there it stays.
            float ear = Easing.Smooth((since - 34) / 16f) * (since < 230 ? 1 : MathF.Max(0, 1 - (since - 230) / 60f)); p.Front = Vector3.Lerp(Vector3.Lerp(p.Front, new(.30f, .10f, -.95f), jump), new(-.80f, -.22f, -.62f), ear);
            p.AlongL = Vector3.Lerp(p.AlongL, new(-.25f, 1, -.12f), jump); p.AlongR = Vector3.Lerp(p.AlongR, new(.25f, 1, -.12f), jump); p.PalmL = Vector3.Lerp(p.PalmL, new(.15f, .1f, -1), jump); p.PalmR = Vector3.Lerp(p.PalmR, new(-.15f, .1f, -1), jump);
            p.Tilt -= .5f * jump; p.Mouth = .30f * jump; p.Lids = .55f + .45f * jump; Array.Clear(want); Face("lift", 1); Face("worry", .8f * jump); Face("bare", .5f * jump); (n.Body.EarL, n.Body.EarR) = (.9f * MathF.Min(1, since / 4f), .9f * MathF.Min(1, since / 4f)); n.Body.Gaze = new(0, -.25f);
        }
        n.Body.Tick(p, t == Comes);
    }

    /// <summary>It has no direction. It is as close as your own voice.</summary>
    internal static Vector3? Voice(ProjectGame w) => w.Running is Fireside ? w.Hunter.Eyes + Scale(w.Hunter.Ahead, .35f) : null;

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.It is { } it) { if (it is { Hostile: true, Dark: false, Bamboo: null, Stock: > 0 }) yield return new("satori.bamboo", Charcoal.Fire + new Vector3(0, .15f, 0), "Push green bamboo into the embers", _ => it.Put()) { Reach = 2.4f, Fights = true }; yield break; }
        if (n.T < 0 && n.Sits < 0) yield return new("satori.sit", Charcoal.Seat + new Vector3(0, .15f, 0), "Sit down and warm your hands", g => { Of(g).Sits = g.Tick; g.Cue("cloth", g.Hunter.Feet, .5f); }) { Reach = 2.6f };
    }

    /// <summary>What one finds there when nobody else sits at it.</summary>
    internal static IEnumerable<Handle> Found(ProjectGame w)
    {
        if (w.Running is Fireside || Far(w.Hunter.Feet, Charcoal.Fire) > 5) yield break; string end = w.Fact("hunt.satori");
        yield return new("charcoal.bowls", Charcoal.Its + new Vector3(0, .10f, 0), end switch { "" => "Look at the two bowls", "settled" => "Look at the second bowl", _ => "Look at the bowl" }, g =>
        {
            g.Facts["charcoal.saw"] = "1"; g.Tell(g.Fact("hunt.satori") switch
            {
                "killed" => "One bowl. You had meant to put a second one beside it.",
                "bound" => "One bowl. When a log cracks, something in your scroll moves.",
                "settled" => "Somebody has eaten from it, and washed it with snow. A little moss sticks to the rim.",
                _ => g.Hour is > 6 and < 18 ? "Two bowls, and the ash is warm. The charcoal burner lives alone." : "Two bowls. One is still warm."
            }, 420);
        }) { Reach = 2.4f };
    }
    internal static string? Thought(ProjectGame w) => w.Fact("hunt.satori") switch { "killed" => "I have to say aloud what I think, now.", "bound" => "It is quiet here. It does not listen any more.", "settled" => "Above the last trees somebody can hear nothing but the wind.", _ => w.Fact("rest.satori") == "fight" ? "It said that I would come back." : w.Fact("charcoal.saw") != "" ? "Who gets the second bowl?" : null };

    /// <summary>One looks harder at whoever sits there, and the hut falls away at the sides. The crack of the log throws one's eyes open again.</summary>
    public static float Lens(ProjectGame w, float blend)
    {
        if (w.Running is not Fireside || Of(w) is not { T: > Speaks } n) return 1; float t = n.T + blend, hard = Easing.Smooth((t - Speaks - 30) / 150); if (t > Cracks) hard = MathF.Max(1 - Easing.Smooth((t - Cracks) / 7), .8f * Easing.Smooth((t - Cracks - 50) / 160)); return 1 - .38f * hard * (1 - Easing.Smooth((t - Lies) / 12));
    }
    /// <summary>How flat the flame lies: twice for a moment, without any wind.</summary>
    private static float Flame(Now n, float t) { float One(int at) => Easing.Smooth((t - at) / 8) * (1 - Easing.Smooth((t - at - 26) / 30)); if (n.It is { Dark: true, Burns: true } fell) return Easing.Smooth((fell.Ticks - Satori.Kindles) / 10f) * (1 - .55f * Easing.Smooth((fell.Ticks - Satori.Kindles - 30) / 90f)); return n.T < 0 ? 0 : MathF.Max(One(Flat), One(Lies)); }
    /// <summary>The place is there for everybody. Who sits in it is only there in this story.</summary>
    public static void Place(Canvas canvas, ProjectGame w)
    {
        Offering.Place(canvas, w);
        if (!canvas.Sees(Charcoal.Fire, 9, 260)) return; Repairs.Kiln(canvas, w); var n = w.Running is Fireside ? Of(w) : null; Charcoal.Draw(canvas, n == null ? 0 : Flame(n, n.T + canvas.Blend), n is { It: null } or { It.Burns: true } || n == null && Burns(w), n == null ? w.Fact("hunt.satori") is not ("killed" or "bound") : n is not { Here: true } and not { It: not null });
        if (n?.It is { } it) SatoriFight.Draw(canvas, w, it);
        if (n is not { Here: true }) return; SatoriLook.Draw(canvas, n.Body, n.Poses, Charcoal.Other, MathF.PI);
        // It holds the second bowl in both hands, until the log cracks. Then nobody holds it.
        float fell = n.Heard < 0 ? 0 : MathF.Max(0, n.T - n.Heard + canvas.Blend - 3) / 60, drop = MathF.Min(1, fell / .29f), roll = MathF.Min(1, fell / .7f); float ground = Ground.Height(Charcoal.Other.X, Charcoal.Other.Z + .44f) + .05f;
        var held = Charcoal.Other + Vector3.Transform(new(0, .452f, -.425f), Matrix4x4.CreateRotationY(MathF.PI)); held.Y = float.Lerp(held.Y, ground, drop * drop); held.X -= .16f * roll * (2 - roll);
        Charcoal.DrawBowl(canvas, Matrix4x4.CreateRotationZ(1.75f * roll * (2 - roll)) * Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(held));
        // The log has cracked: a handful of sparks, straight up.
        int since = n.T - n.Heard; if (since < 80) for (int i = 0; i < 26; i++) { float t = (since + canvas.Blend) / 60, up = .6f + 1.6f * SeededNoise.At(i, 1, 840), life = .4f + .9f * SeededNoise.At(i, 2, 840); if (t > life) continue; float a = i * 2.4f; canvas.Scene.Batches.Add(new(Spark, [new(Matrix4x4.CreateScale(.0035f, .010f, .0035f) * Matrix4x4.CreateTranslation(Charcoal.Fire + new Vector3(MathF.Cos(a) * .35f * t, .15f + up * t - .5f * t * t, MathF.Sin(a) * .35f * t)), Vector4.One)]) { Passes = RenderPass.Color }); }
    }
    private static readonly Mesh Spark = Solid.Box(new(1)).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(9, 3.6f, .7f)));

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .1, -.08, .08), LookY = Math.Clamp((pitch - h.Pitch) * .1, -.08, .08) }; }
        if (n.It is { } it) return SatoriFight.Guide(w, n, it, random, skill);
        if (n.T < 0) return Far(h.Feet, Charcoal.Seat) > 1.5f ? Look(Charcoal.Seat with { Y = h.Eyes.Y - .5f }, new(MoveY: 1)) : Look(Charcoal.Seat, w.Offer?.Id == "satori.sit" && w.Tick % 24 == 0 ? new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact) : default);
        var face = Charcoal.Other + new Vector3(0, .62f, 0); return Look(n.T < Speaks + 20 ? Charcoal.Fire + new Vector3(0, .1f, 0) : n.T is > Dog - 60 and < Dog + 50 ? w.Dog.Feet + new Vector3(0, .4f, 0) : face, default);
    }
}
