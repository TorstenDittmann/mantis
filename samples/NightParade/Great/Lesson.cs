using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The lesson at night, after you have answered. The leaves roll uphill, and what you took for a part of the roof opens and is seven metres wide. It does not jump. It lets go, and the wind sets it down before you.
/// It begins by itself with whatever was said to the roof, see <see cref="LongWind"/>. Whoever sits down again on the tenth mat and says that he is right, has won, at any time while he stands on the ground.
/// </summary>
internal sealed class Lesson : Hunt
{
    public override string Id => "tengu";
    public override string Title => "The tenth mat";
    public override Place Where => Isle.Of("monastery");
    public override Step[] Steps { get; } = [new("lesson", Answers), new("fight", Fight), new("ridge", Ridge)];
    public override bool Ready(ProjectGame w) => w.Fact("wind.lesson") != "" && w.Hunter.Seated && Far(w.Hunter.Feet, LongWind.Mat(9)) < 1.2f;

    /// <summary>The ticks at which things happen, counted from your answer: the wings open, he lets go, he stands before you, he leans down, and it begins.</summary>
    internal const int Opens = 230, Lets = 440, Lands = 660, Leans = 684, Speaks = 770, Ends = 940, Slips = 250;
    internal sealed class Now
    {
        public int T, Age, Wait, Cuts, Rest, Late, Answer; public string Said = "answered"; public readonly TenguMotion Body = new(); public SatoriPose Pose; public WingPose Wing; public bool Hung; public Vector3 At, Was, Ahead = new(0, 0, 1), Faced = new(0, 0, 1); public float Pitch, PitchWas;
        public Abbot? It; public Sermon Last; public Verdict Wish, Close; public int Veil = -1; public bool High; public readonly LessonLeaves Leaves = new();
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); w.Hunter.Seated = false; w.Hunter.Deck = null; w.Hunter.Low = 1.02f; w.Bound = 0; w.Facts.Remove("wind.fight"); w.Facts.Remove("wind.helps"); w.Facts.Remove("wind.lights"); Games.Remove(w); }

    /// <summary>Between the mats, a step to the right of your knees.</summary>
    private static Vector3 Before => LongWind.Home.On(1.25f, .02f, -1.0f); private static Vector3 Perch => Mix(LongWind.Ridge.From, LongWind.Ridge.To, .5f);
    private static Vector3 To(Vector3 from, Vector3 to) => Unit(Flat(to - from));

    private static IEnumerable<Func<bool>> Answers(ProjectGame w)
    {
        // The studio comes without an answer, and a saved game comes back to it.
        var n = new Now(); Games.AddOrUpdate(w, n); if (!w.Hunter.Seated) { w.Hunter.Place(LongWind.Mat(9), To(LongWind.Mat(9), Perch)); w.Facts["wind.stage"] = w.Fact("wind.lesson") is "unknown" or "silent" ? w.Fact("wind.lesson") : "answered"; }
        n.Said = w.Fact("wind.lesson") is "" ? "answered" : w.Fact("wind.lesson"); w.Dog.Go(Dogs.Away); n.At = n.Was = Perch; yield return () => n.T > (n.Said == "answered" ? Ends : Ends - 150);
    }
    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        var h = w.Hunter; var old = Of(w); bool came = old.Hung && old.T > 100; var n = new Now { Veil = came ? 0 : -1 }; Games.AddOrUpdate(w, n); w.Facts["wind.fight"] = "1"; w.Facts["wind.tonight"] = "1"; for (int i = 0; i < 3; i++) if (LongWind.Tall(w, i) != 0) LongWind.Turn(w, i, 0);
        h.Seated = false; h.Low = 1.02f; var stands = LongWind.Home.On(0, .02f, 2.2f); if (!came) h.Place(stands, To(stands, Before)); var it = n.It = new Abbot(w, 31 + w.Falls * 7) { Patient = !came && Again(w) }; it.Health = MathF.Max(50, w.Kept(100)); var at = came ? old.At : Before; it.Place(at, To(at, h.Feet)); w.Foes.Add(it); w.Dog.Go(Dogs.Away); if (Tenth.Kept(w) && w.Lost == 0) { yield return () => it.Age > 50; w.Speak("“That is my fan in your belt,” he says. “So we do agree about something.”", 260); } yield return () => it.Top;
    }
    /// <summary>Whoever has been up there once and falls begins again up there.</summary>
    private static IEnumerable<Func<bool>> Ridge(ProjectGame w)
    {
        w.Facts["wind.fight"] = "ridge"; w.Facts["wind.tonight"] = "1"; if (Of(w).It is not { Top: true })
        {
            var n = new Now { Veil = 0, High = true }; Games.AddOrUpdate(w, n); var h = w.Hunter; h.Seated = false; h.Low = 1.02f; for (int i = 0; i < 3; i++) if (LongWind.Tall(w, i) != 0) LongWind.Turn(w, i, 0); var it = n.It = new Abbot(w, 47 + w.Falls * 7) { Patient = Again(w) }; it.Begins(h); it.Health = Math.Clamp(w.Kept(100), 8, 48); w.Foes.Add(it); w.Dog.Go(Dogs.Away);
        }
        yield return () => false;
    }

    /// <summary>One more beginning after the first. Whether one has fallen twice by now.</summary>
    private static bool Again(ProjectGame w) { int n = (int.TryParse(w.Fact("wind.begun"), out int k) ? k : 0) + 1; w.Facts["wind.begun"] = n.ToString(); return w.Lost >= 2; }
    private static void End(ProjectGame w, Verdict verdict)
    {
        var n = Of(w); var it = n.It!; if (verdict == Verdict.Killed) { w.Bones++; w.Cue("cut", it.Heart, 1.4f); w.Cue("flesh", it.Heart, 1); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", it.Heart, 1.2f); } else { w.Friends++; w.Cue("cloth", it.Heart, .7f); }
        if (verdict == Verdict.Bound) { it.Go(Sermon.Gone); Blade.Hands.Learns(w, "leap", Blade.Hands.How(verdict)); w.Finish(verdict); } else { n.Close = verdict; it.Go(verdict == Verdict.Killed ? Sermon.Falls : Sermon.Bows); } w.Speak(verdict switch
        {
            Verdict.Killed => "The wind goes out. Every leaf in the yard comes down, and nobody sweeps.",
            Verdict.Bound => "On the page an old man looks over his shoulder. The wind blows on, in no direction.",
            _ => "“You are right,” you say. He opens his beak, and nothing comes."
        }, 420);
    }
    /// <summary>You sit down on the tenth mat, lay the blade on it, and tell him.</summary>
    private static void Agrees(ProjectGame w) { var h = w.Hunter; h.Seated = true; h.Low = .82f; h.Feet = h.FeetBefore = LongWind.Mat(9); End(w, Verdict.Settled); }

    public override bool Asks(ProjectGame w) => Of(w).It is { Mood: Sermon.Kneels, Ticks: > 60 };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Abbot { Mood: Sermon.Kneels } s) return false; if (s.Ticks > 60) End(w, Verdict.Killed); return true; }
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (Of(w).It is not { Mood: Sermon.Kneels } s) return false; if (s.Ticks < 60) return true;
        if ((input.Held & (PlayerButtons.Reload | PlayerButtons.Inventory)) != 0) { if ((w.Bound += 1 / 75f) >= 1) { w.Bound = 0; End(w, Verdict.Bound); } } else w.Bound = 0; if ((input.Pressed & PlayerButtons.Interact) != 0 && Far(w.Hunter.Feet, s.Feet) < 3.4f) End(w, Verdict.Settled); return true;
    }
    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Of(w).It is { Hostile: true, Flies: false } it) yield return new("tengu.right", LongWind.Mat(9) + new Vector3(0, .1f, 0), "Sit down, and tell him that he is right", Agrees) { Reach = 2.4f, Fights = true };
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; w.Dog.Go(Dogs.Away); n.Age++; if (n.Veil >= 0) n.Veil++; n.Leaves.Tick(w, n.It);
        if (n.It is { } it) { if (it.Mood == Sermon.Carries && it.Ticks >= Folded) n.High = true; if (it.Mood is Sermon.Falls or Sermon.Bows && it.Ticks > (it.Mood == Sermon.Falls ? 420 : 400)) { h.Seated = false; h.Low = 1.02f; it.Go(Sermon.Gone); Blade.Hands.Learns(w, "leap", Blade.Hands.How(n.Close)); w.Finish(n.Close); } return; }
        int t = ++n.T; if (n.Said == "answered") Floats(w, n, t); else if (n.Said == "unknown") Tumbles(w, n, t); else Behind(w, n, t);
    }

    /// <summary>He was there all the time.</summary>
    private static void Floats(ProjectGame w, Now n, int t)
    {
        var h = w.Hunter; float S(float a, float b) => Easing.Smooth((t - a) / (b - a)); if (t == 1) n.Ahead = n.Faced = To(Perch, h.Feet); n.Was = n.At; n.Faced = n.Ahead; n.PitchWas = n.Pitch;
        if (t == Opens) { w.Hush(); w.Cue("cloth", Perch, 1.2f); } if (t == Lets - 4) w.Cue("abbot-beat", Perch, 1); if (t == Lands - 70) w.Cue("whoosh", n.At, .6f); if (t == Speaks) w.Speak("“Say that again,” he asks. “Louder.”", 240);
        // The wind takes him up first, and for a moment he stands in the moon. Then he only hangs in it, and the last metre takes as long as five before it.
        float u = Math.Clamp((t - Lets) / (float)(Lands - Lets), 0, 1); u = .45f * u + .55f * (1 - (1 - u) * (1 - u)); u = MathF.Min(1, u * (1 - .35f * MathF.Exp(-u * 14))); float k = Math.Clamp(u + .1f * MathF.Sin(MathF.Tau * (u - .35f) + MathF.PI) - .0809f, 0, 1); var end = Ground.On(Before); var back = To(end, Perch);
        n.At = Mix(Bend(Perch, Perch + new Vector3(0, 7.6f, 0) - Scale(back, 6.0f), end + Scale(back, 4.7f) + new Vector3(0, 14.8f, 0), k), Bend(Perch + new Vector3(0, 7.6f, 0) - Scale(back, 6.0f), end + Scale(back, 4.7f) + new Vector3(0, 14.8f, 0), end, k), k); if (t < Lets) n.At = Perch; if (t > Lands - 40) n.Ahead = Turn(n.Ahead, To(end, h.Feet), .06f);
        float open = S(Opens, Opens + 74), air = S(Lets, Lets + 30) * (1 - S(Lands - 44, Lands - 6)), fold = S(Lands - 4, Lands + 46), lean = S(Leans, Leans + 70), breath = MathF.Sin(t * .035f); n.Pitch = .20f * air * MathF.Sin(MathF.PI * k) - .30f * S(Lands - 70, Lands - 30) * (1 - S(Lands - 26, Lands));
        var p = SatoriPose.Mix(TenguPose.Sit, SatoriPose.Mix(TenguPose.Fly, TenguPose.Stand with { FootL = new(-.10f, .06f, .10f) }, S(Lands - 80, Lands - 16)), S(Lets - 10, Lets + 26)); p = SatoriPose.Mix(p, TenguPose.Near with { Front = Sees(n, TenguPose.Near, h.Eyes) }, lean); p.Hips.Y += .006f * breath; p.Tilt += .10f * MathF.Sin(t * .021f) * lean;
        if (t < Opens) p.Front = new(0, -.75f, -.7f); p.Mouth = t > Speaks ? .35f * MathF.Max(0, MathF.Sin((t - Speaks) * .30f)) * (1 - S(Speaks + 70, Speaks + 90)) : 0;
        var wing = WingPose.Mix(WingPose.Folded with { Open = .08f }, WingPose.Glide with { Lift = .06f + .06f * air, Hand = .08f, Load = .3f + .5f * air }, open); float flare = S(Lands - 80, Lands - 40); wing = WingPose.Mix(wing, new() { Open = 1, Lift = .62f, Hand = .2f, Pitch = -.35f, Load = 1 }, flare); wing = WingPose.Mix(wing, WingPose.Folded with { Open = .10f }, fold);
        Hang(n, p, wing, .4f * open * (1 - fold));
    }
    /// <summary>To "I do not know" there is no answer. He slips off the roof.</summary>
    private static void Tumbles(ProjectGame w, Now n, int t)
    {
        var h = w.Hunter; if (t == 1) n.Ahead = n.Faced = To(Perch, h.Feet); n.Was = n.At; n.Faced = n.Ahead; n.PitchWas = n.Pitch; var eaves = LongWind.Home.On(1.2f, 0, -13.0f); var end = LongWind.Home.On(2.4f, .02f, -7.4f); int down = Slips + 96;
        if (t == Slips) w.Cue("claws-bark", Perch, 1); if (t == Slips + 60) w.Cue("abbot-beat", n.At, 1.2f); if (t == down) { w.Cue("abbot-falls", end, 1); w.Quake(end, .4f); } if (t == down + 150) w.Speak("“I do not know it either,” he says at last, and gets up. “Say something else.”", 260);
        eaves.Y = LongWind.Roof(eaves.X, eaves.Z) ?? Perch.Y - 6; if (t < Slips) n.At = Perch; else if (t < Slips + 62) { float k = (t - Slips) / 62f; n.At = Mix(Perch, eaves, k * k); n.At.Y = MathF.Max(n.At.Y, (LongWind.Roof(n.At.X, n.At.Z) ?? 0) + .02f); } else { float k = Math.Clamp((t - Slips - 62) / (float)(down - Slips - 62), 0, 1); n.At = Mix(eaves, end, k); n.At.Y = float.Lerp(eaves.Y, end.Y, k * k); }
        float falls = Easing.Smooth((t - Slips) / 20f) * (1 - Easing.Smooth((t - down) / 18f)), up = Easing.Smooth((t - down - 150) / 60f); n.Pitch = -.45f * falls; n.Ahead = Turn(n.Ahead, To(n.At, h.Feet), t > down ? .05f : 0); var sits = TenguPose.Sit with { Hips = new(0, .17f, .14f), Spine = new(0, 1, -.25f), FootL = new(-.18f, .03f, -.52f), FootR = new(.20f, .03f, -.44f), WristL = new(-.30f, .08f, -.02f), Lids = 1, Front = new(0, .05f, -1) };
        var p = SatoriPose.Mix(t < Slips ? TenguPose.Sit : sits, TenguPose.Stand, up); if (falls > 0) { p.WristL = Vector3.Lerp(p.WristL, new(-.6f, 1.0f, -.1f), falls); p.WristR = Vector3.Lerp(p.WristR, new(.6f, 1.1f, -.1f), falls); p.Mouth = .9f * falls; }
        float flail = falls * .5f * MathF.Sin(t * .7f); Hang(n, p, WingPose.Mix(WingPose.Mix(WingPose.Folded with { Open = .15f }, new() { Open = .75f, Lift = .5f + flail, Hand = .2f }, falls), WingPose.Mix(new() { Open = .5f, Lift = -.1f, Back = .3f }, WingPose.Folded, up), t < down ? 0 : Easing.Smooth((t - down) / 20f)), falls);
    }
    /// <summary>Nothing happens. Then you notice that somebody breathes behind your mat.</summary>
    private static void Behind(ProjectGame w, Now n, int t)
    {
        var h = w.Hunter; var at = LongWind.Home.On(-.5f, .02f, 2.6f); if (t == 1) { n.At = n.Was = at; } n.Was = n.At = at; n.Faced = n.Ahead = To(at, h.Feet); if (t == 200) w.Cue("breath", at + new Vector3(0, 1.6f, 0), .8f); if (t == 420) w.Speak("“That,” says somebody just behind you, “was very well put.”", 280);
        Hang(n, SatoriPose.Mix(TenguPose.Stand, TenguPose.Lean, .5f + .5f * Easing.Smooth((t - 380) / 80f)), WingPose.Folded with { Open = .1f }, 0);
    }
    /// <summary>The way from his face to a point, in his own frame.</summary>
    private static Vector3 Sees(Now n, in SatoriPose p, Vector3 at) { var o = at - n.At; var v = new Vector3(Dot(Flat(o), Right(n.Ahead)), o.Y, -Dot(Flat(o), n.Ahead)) / TenguBones.Size - (p.Hips + Unit(p.Waist) * .28f + Unit(p.Spine) * .34f); v = Unit(v); return new(Math.Clamp(v.X, -.8f, .8f), Math.Clamp(v.Y, -.9f, .5f), -MathF.Max(.35f, -v.Z)); }
    private static void Hang(Now n, in SatoriPose p, in WingPose wing, float wind)
    {
        n.Pose = n.Hung ? SatoriPose.Mix(n.Pose, p, .16f) : p; n.Wing = n.Hung ? WingPose.Mix(n.Wing, wing, .2f) : wing; float went = Length(Flat(n.At - n.Was)); n.Body.Blown = new Vector3(0, 0, MathF.Min(.0014f, went * .010f)); n.Body.Tick(n.Pose, n.Wing, n.Wing, wind, !n.Hung); n.Hung = true;
    }

    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); n.Leaves.Draw(canvas); if (n.It is { Across: { } across } blows) LessonLeaves.Gale(canvas, across, blows); if (n.Veil is >= 0 and < 100) LessonLeaves.Veil(canvas, w, n.Veil + canvas.Blend); if (n.It != null || !n.Hung) return; if (n.T > Lands - 60) Abbot.Moon(canvas, canvas.Between(n.Was, n.At)); Abbot.Show(canvas, n.Body, canvas.Between(n.Was, n.At), Vector3.Normalize(Vector3.Lerp(n.Faced, n.Ahead, canvas.Blend)), float.Lerp(n.PitchWas, n.Pitch, canvas.Blend), 0);
    }
    /// <summary>What moves, the flag or the wind? You close your eyes once, and now it is the moon. It climbs over your head and stops behind him, and there it stays until it is decided.</summary>
    public static Sites.OwnSky? Sky(ProjectGame w)
    {
        if (w.Running is not Lesson) return null; var n = Of(w); if (n.High) return new(20.6f, 2.06f, 1.05f, 9, .97f); if (n.It == null && n.T < Shut) return null; float t = n.It != null ? 1 : Easing.Smooth((n.T - 120) / 330f); return new(float.Lerp(21, 27.5f, t) % 24, Compass, 1.15f);
    }
    private const int Shut = 14, Folded = 16; private const float Compass = .50f;
    public static float Lid(ProjectGame w, float blend)
    {
        // When he takes you, his wing closes before your eyes once. Up there the moon stands low and large at the end of the ridge.
        if (w.Running is Lesson && Of(w).It is { Mood: Sermon.Carries } up) { float c = up.Ticks + blend; return Easing.Smooth((c - 4) / 10) * (1 - Easing.Smooth((c - Folded - 6) / 16)); }
        if (w.Running is not Lesson || Of(w) is not { It: null } n) return 0; float t = n.T + blend; return Easing.Smooth(t / 11) * (1 - Easing.Smooth((t - Shut - 5) / 14)); }
    /// <summary>Where his voice comes from.</summary>
    public static Vector3? Voice(ProjectGame w, string text) { if (w.Running is not Lesson || !text.StartsWith('“')) return null; var n = Of(w); return n.It is { Here: true } it ? it.Head : n.Hung ? n.At + new Vector3(0, 1.7f, 0) : null; }

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.It is { } it) return AbbotPilot.Guide(w, n, it, random, skill); var at = n.At + new Vector3(0, n.T > Lands - 60 && n.Said == "answered" ? 1.9f : 1.2f, 0); if (n.Said == "silent") at = n.T > 440 ? at : Perch; var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z));
        return new(LookX: -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .07, -.06, .06), LookY: Math.Clamp((pitch - h.Pitch) * .07, -.04, .04));
    }
}
