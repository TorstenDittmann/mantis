using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Hounds;
using MantisProject.Island;
using MantisProject.Yokai;
using static MantisProject.Exact;

namespace MantisProject.Great;

using Choir = MantisProject.Coast.Choir;

/// <summary>
/// The hunt in the drowned temple: the only one in which the hunter decides how high the water stands. What was under the bell is blind and knows of the world only what water tells it.
/// Low water: it is slow, and hears every step. High water: it is quick, but the voices sing, and it lifts its throat to them. The drum calls the water, and every stroke tells it where the drum is.
/// It begins when somebody unties the bell (Coast/Choir.cs, the fact temple is "awake"). Facts: lid.half when it has shaken off the bell, lid.begun counts the beginnings, temple.end is killed, bound or settled.
/// </summary>
internal sealed class TheLid : Hunt
{
    /// <summary>What the scroll keeps of it. Tale.</summary>
    public override (string Name, string Picture, string Said)? Page(string ending) => ("Hanzaki", "hanzaki", ending switch { "killed" => "The temple is quiet. It had never been quiet.", "bound" => "This page hums when one closes it.", _ => "Whoever hums on that shore does not hum alone." });
    public const float Low = Sunken.Floor + .12f, High = Sunken.Floor + .70f;
    /// <summary>The sea is far out. Then its skin dries and splits, so that steel bites, and a step does not carry so far.</summary>
    internal static bool Ebbs(ProjectGame w) => !Favour.None && Tides.Ebb(w.Hour) > .55f;
    public override string Id => "temple"; public override string Title => "The lid"; public override Place Where => Isle.Of("temple");
    public override Step[] Steps { get; } = [new("wakes", Wakes), new("fight", Fight)];
    private static bool OnFloor(Vector3 p) { var l = Sunken.In(p); return MathF.Abs(l.X) < 9.2f && MathF.Abs(l.Z) < 8 && l.Y is > .9f and < 4; }
    public override bool Ready(ProjectGame w) => w.Fact("temple") == "awake" && w.Fact("temple.end") == "" && OnFloor(w.Hunter.Feet) && Choir.Of(w).Bell.Tip >= 1;

    internal sealed class Now
    {
        public Hanzaki? It; public Choir? Choir; public readonly PondDrift Drift = new(); public int Age, Wait; public float Level = Sunken.Low; public readonly float[] Full = new float[Sunken.Voices]; private readonly int[] _dull = new int[Sunken.Voices]; public readonly bool[] Gone = new bool[Sunken.Voices];
        /// <summary>How much water the drum has called, from 0 to 1. And how long ago the last stroke was.</summary>
        public float Called; public int Struck = 999, Row; public bool Drains, Creeps;
        /// <summary>In the empty place: strokes in time, and where its breath is.</summary>
        public bool Sits; public int Good, Beat, Done = -1; public Verdict Close, Wish; public Matrix4x4 BellFrom; public int Flies = -1; public long Tick = -1;
        /// <summary>The rings that run over the water: from where, how wide now and a tick ago, how far they go, and whose they are.</summary>
        public readonly List<Ring> Rings = []; public int Stride; public void Sends(Vector3 at, float reach, bool own = false) { if (Rings.Count < 40) Rings.Add(new() { At = at, Reach = reach, Own = own }); }
        public int Plan, Cuts, Dodge, Last; public bool Guards; public Vector3 Spot;
        public int Voices { get { int n = 0; for (int i = 1; i < Full.Length; i++) if (Full[i] > .7f) n++; return n; } }
        public int Lost { get { int n = 0; foreach (bool g in Gone) if (g) n++; return n; } }
        public void Mute(int i) => _dull[i] = 900; public bool Dull(int i) => _dull[i] > 0; public void Swallow(int i) { Gone[i] = true; }
        public void Throws(Matrix4x4 from) { BellFrom = from; Flies = 0; }
        public void Fades() { for (int i = 0; i < _dull.Length; i++) if (_dull[i] > 0) _dull[i]--; }
        public int Needs => 4 + Math.Min(6, Lost); public bool Lifts => Beat is > 74 and < 126;
    }
    internal sealed class Ring { public Vector3 At; public float Wide, Before, Reach, Flares; public bool Own, Told; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [], Goes = []; internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); Of(w).Choir?.Crests.Clear(); if (Of(w) is { It.Hostile: true, Age: > 200 } same && w.Hunter.Act != Blade.Act.Down && w.Fact("hunt.temple") is "wakes") Goes.AddOrUpdate(w, same); else Goes.Remove(w); if (Of(w).Sits) w.Hunter.Seated = false; w.Bound = 0; Games.Remove(w); }

    private static Hanzaki Comes(ProjectGame w) { Goes.Remove(w); var n = new Now { Choir = Choir.Of(w) }; Games.AddOrUpdate(w, n); int begun = (int.TryParse(w.Fact("lid.begun"), out int k) ? k : 0) + 1; w.Facts["lid.begun"] = begun.ToString(); w.Facts["temple"] = "awake"; w.Dog.Go(Dogs.Away); var it = n.It = new Hanzaki(w, n, 91 + 7 * w.Falls) { Patient = w.Lost >= 2 }; w.Foes.Add(it); if (w.Lost >= 1) n.Called = w.Lost >= 2 ? .62f : .42f; if (w.Fact("lid.half") != "") it.Halfway(); if (float.TryParse(w.Fact("lid.left"), out float left)) it.Heals(left); return it; }
    private static void Stands(ProjectGame w) { var h = w.Hunter; if (OnFloor(h.Feet)) return; var at = Sunken.On(3.4f, Sunken.Floor, 5.0f); var to = Unit(Flat(Hanzaki.Hole - at)); h.Place(at, to); h.Feet = h.FeetBefore = at; }

    private static IEnumerable<Func<bool>> Wakes(ProjectGame w)
    {
        var it = Comes(w); Stands(w); it.Below(Sunken.On(-1, 0, 0) - Sunken.On(0, 0, 0)); it.Go(Deep.Rises); w.Cue("lid-breath", Hanzaki.Hole, 1.2f);
        yield return () => it.Mood != Deep.Rises; if (it.Age < 900) w.Speak("The bell gets up. Under it there are hands.", 300); yield return () => it.Age > 700; w.Tell("It turns to each step that you take.", 300); yield return () => it.Age > 1500 || it.Health < 90;
    }
    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        if (Goes.TryGetValue(w, out var kept)) { Goes.Remove(w); Games.AddOrUpdate(w, kept); w.Foes.Add(kept.It!); w.Dog.Go(Dogs.Away); }
        else { var it = Comes(w); Stands(w); it.Below(Sunken.On(-1, 0, 0) - Sunken.On(0, 0, 0)); it.Go(Deep.Rises); }
        yield return () => false;
    }

    private static void End(ProjectGame w, Verdict verdict)
    {
        var n = Of(w); var it = n.It!; n.Close = verdict; w.Facts["temple.end"] = verdict.ToString().ToLowerInvariant();
        if (verdict == Verdict.Killed) { w.Bones++; w.Cue("cut", it.Heart, 1.2f); w.Cue("temple-breath", it.Head, 1.5f); w.Quake(it.Feet, .5f); it.Go(Deep.Falls); }
        else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", it.Heart, 1.2f); it.Go(Deep.Gone); w.Finish(verdict); }
        else { w.Friends++; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; Choir.Of(w).Returns(); w.Finish(verdict); }
        w.Speak(verdict switch { Verdict.Killed => "It breathes out, and goes on breathing out for a long time. Then twenty-three robes are only robes.", Verdict.Bound => "On the page there is nothing but a mouth, and in the mouth there is a bell. The hall is dry.", _ => "The lid lies on it, and the water lies on the lid. Beside you somebody begins to hum, and then all of them." }, 460);
    }
    public override bool Asks(ProjectGame w) => Of(w) is { It: { Mood: Deep.Stops, Ticks: > 60 }, Sits: false };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Hanzaki { Mood: Deep.Stops } s) return false; if (s.Ticks > 60 && !Of(w).Sits) End(w, Verdict.Killed); return true; }

    private static Vector3 Drum => Sunken.On(Sunken.Drum.X, Sunken.Drum.Y + .25f, Sunken.Drum.Z);
    private static void Strike(ProjectGame w)
    {
        var n = Of(w); var it = n.It!; int since = n.Struck; n.Struck = 0; bool under = n.Level > Sunken.Floor + .3f; if (!n.Drains) n.Sends(Drum with { Y = 0 }, 16); w.Cue(under ? "temple-drum-under" : "temple-drum", Drum, 1); n.Choir!.Splash(Drum, .5f, .3f); n.Choir.Beaten();
        if (n.Sits) { if (!n.Lifts) { w.Cue("sea-bell", Hanzaki.Hole, .15f); w.Tell(n.Beat <= 74 ? "Too early. It lifts its head." : "Too late. It has already breathed out.", 200); return; } n.Good++; n.Beat = 0; n.Called = MathF.Min(1, n.Good / (float)n.Needs); w.Cue("temple-voice", Drum, .5f + .06f * n.Good); if (n.Good >= n.Needs) { it.Go(Deep.Turns); w.Tell("It gets up, and does not look for you.", 260); } return; }
        // In the dry hall it hears the drum through the boards, and comes along the row beside it.
        if (it.Mood == Deep.Waits) { it.Called(Drum); w.Once("Somewhere under the boards something turns toward the drum.", 260); return; }
        if (n.Drains) return; if (since is < 34) { n.Row = 0; w.Once("Too quick. The water loses the beat.", 240); return; } n.Row = since < 110 ? n.Row + 1 : 1; n.Called = MathF.Min(1, n.Called + (n.Row > 1 ? .22f : .16f)); if (n.Row == 1) w.Once("The water comes to the beat, and so does what is in it.", 300); w.Cue("temple-voice", Drum, .3f + .06f * n.Row);
    }
    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Of(w) is not { It: { } it } n) yield break;
        if (n.Sits) { if (it.Mood == Deep.Stops) yield return new("lid.beat", Drum, "Strike the drum", Strike) { Reach = 9 }; yield break; }
        if (it.Hostile && it.Mood != Deep.Rises) { yield return new("lid.drum", Drum, "Strike the drum", Strike) { Reach = 2.5f, Fights = true }; yield return new("lid.leave", Sunken.On(0, Sunken.Terrace + .5f, 7.75f), "Let the water carry you to the stair", g => { Choir.Of(g).Leaves(); g.Cue("wade", g.Hunter.Feet, 1.2f); }) { Reach = 1.9f, Fights = true }; }
        if (it.Mood == Deep.Stops && it.Ticks > 60) yield return new("lid.sit", Sunken.On(Sunken.Seat.X, Sunken.Floor + .2f, Sunken.Seat.Z), "Sit down in the empty place", g =>
        {
            var c = Of(g); c.Sits = true; c.Beat = 0; c.Good = 0; c.Called = 0; var h = g.Hunter; h.Seated = true; h.Low = .92f; h.Feet = h.FeetBefore = Sunken.On(Sunken.Seat.X, Sunken.Floor, Sunken.Seat.Z); h.Yaw = h.YawBefore = -Math.PI / 2; h.Pitch = h.PitchBefore = -.06; g.Cue("cloth", h.Feet, .7f); g.Tell("When its throat lifts, strike.", 300);
        }) { Reach = 2.0f };
    }
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (Of(w) is not { It: { Mood: Deep.Stops } s } n) return false; if (n.Sits) { if (w.Hunter.Wants && n.Good == 0) { n.Sits = false; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; } return false; } if (s.Ticks < 60) return true; if ((input.Pressed & PlayerButtons.Interact) != 0 && w.Offer != null) return false;
        if ((input.Held & (PlayerButtons.Reload | PlayerButtons.Inventory)) != 0) { if ((w.Bound += 1 / 75f) >= 1) { w.Bound = 0; End(w, Verdict.Bound); } } else w.Bound = 0; if ((input.Pressed & PlayerButtons.Interact) != 0) w.Tell("It lies there and listens. Behind the hole one place is empty, and before it stands a drum.", 340); return true;
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); if (n.It is not { } it) return; n.Age++; n.Struck++; if (it.Hostile && n.Age % 60 == 0 && (int)it.Health is var left && w.Fact("lid.left") != left.ToString()) w.Facts["lid.left"] = left.ToString(); n.Choir ??= Choir.Of(w); w.Dog.Go(Dogs.Away); var h = w.Hunter; if (n.Sits) h.FeetBefore = h.Feet;
        if (it.Hostile && n.Age > 60 && !OnFloor(h.Feet) && Far(h.Feet, Sunken.Middle) > 12.5f) { w.Rest("fight"); return; }
        if (it.Mood == Deep.Stops && n.Sits) { n.Beat++; if (n.Beat == 70) w.Cue("temple-lift", it.Head, 1); if (n.Beat > 170) n.Beat = 0; it.Breathes = n.Beat is > 60 and < 130 ? Easing.Smooth(MathF.Min(1, (n.Beat - 60) / 26f)) * (1 - Easing.Smooth(Math.Clamp((n.Beat - 104) / 26f, 0, 1))) : 0; } else it.Breathes = 0;
        if (n.Age == 260 && Ebbs(w)) w.Once("The sea is far out. Between its folds the skin is white and dry.", 300);
        // ---- Every step sends a ring over the water. When one of yours reaches it, it knows where you stood. Whoever stands still sees their own rings die.
        float loud = it.Hostile ? it.Loud() : 0; n.Stride--; if (loud > 0 && (n.Stride <= 0 || h.JustSwung)) { n.Sends(h.Feet, loud); n.Stride = h.Noise > .8f || h.Dodging ? 16 : h.Noise > .3f ? 24 : 34; }
        foreach (var r in n.Rings) { r.Before = r.Wide; r.Wide += Choir.Runs / 60; if (r.Flares > 0) r.Flares = MathF.Max(0, r.Flares - .04f); if (r.Own || r.Told) continue; float near = MathF.Min(Far(r.At, it.Nose), Far(r.At, it.Feet)); if (r.Wide < near) continue; r.Told = true; if (!it.Hostile || near > r.Reach) continue; r.Flares = 1; it.Hears(r.At); } n.Rings.RemoveAll(r => r.Wide > r.Reach + .5f); n.Choir.Crests.Clear(); foreach (var r in n.Rings) n.Choir.Crests.Add((r.At, r.Wide, (r.Own ? .0050f : .0095f + .005f * r.Flares) * Math.Clamp((r.Reach + .5f - r.Wide) / (r.Reach * .6f + .5f), 0, 1) * Math.Clamp(r.Reach / 8, .35f, 1.2f)));
        // ---- The water. What the drum has called runs off again by itself.
        n.Fades(); if (!n.Sits && it.Mood is not Deep.Turns) n.Called = n.Drains ? MathF.Max(0, n.Called - .02f) : MathF.Max(0, n.Called - 1 / (60f * 38)); float to = n.Drains ? Sunken.Low : it.Mood == Deep.Rises && it.Ticks < 60 ? Sunken.Low + .2f : it.Mood is Deep.Falls ? Sunken.Low : Mix(Low, High, n.Called); float quick = n.Drains ? 1.0f / 60 : it.Mood == Deep.Bursts ? 1.5f / 60 : it.Mood == Deep.Rises ? .45f / 60 : .22f / 60; if (n.Creeps) to = Sunken.Floor - .12f; n.Level += Math.Clamp(to - n.Level, -quick, n.Creeps ? .8f / 60 : quick);
        // ---- The voices. Two for every stroke, first the ones on the other side.
        int many = n.Level > Sunken.Floor + .14f ? (int)(n.Called * 12.5f) : 0; for (int i = Sunken.Voices - 1; i > 0; i--) { bool on = !n.Gone[i] && many-- > 0; if (it.Mood == Deep.Home) on = true; n.Full[i] += Math.Clamp((on ? 1 : 0) - n.Full[i], n.Gone[i] ? -1 / 40f : -1 / 90f, 1 / 70f); }
        if (n.Flies >= 0) { n.Flies++; if (n.Flies == 46) { w.Cue("lid-bell-falls", Sunken.On(-2.4f, 1, 0), 1.2f); w.Quake(Hanzaki.Hole, .5f); n.Choir.Splash(Sunken.On(-2.4f, 0, 0), 1.2f, .4f); } if (n.Flies > 60) n.Flies = -1; }
        n.Choir.Steers(w, n.Level, n.Full, it.Wears_ || n.Flies >= 0); n.Drift.Step(Sunken.Middle.Y + MathF.Max(n.Level, Sunken.Floor), at => n.Choir.Splash(at, .10f, .02f));
        if (it.Mood == Deep.Falls && it.Ticks > 330) { Keep(w, it); w.Finish(n.Close); return; } if (it.Mood == Deep.Home && it.Ticks > 110) End(w, Verdict.Settled);
    }
    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); Deepens(canvas, n); n.Drift.Draw(canvas); Rings(canvas, n); if (n.Flies >= 0) { float t = Math.Clamp((n.Flies + canvas.Blend) / 46, 0, 1); var at = Hanzaki.Between(n.BellFrom, Choir.Lies(0, 1, .3f), t); at.Translation += new Vector3(0, 3.0f * t * (1 - t), 0); Sunken.Lid.Draw(canvas, at, moves: true); }
    }

    /// <summary>What light there is comes from below, through the water. The roof falls into black. The more voices, the brighter it is.</summary>
    private static void Deepens(Canvas canvas, Now n)
    {
        var l = Sunken.In(canvas.Eye); if (n.It == null || MathF.Abs(l.X) > 10 || MathF.Abs(l.Z) > 9 || l.Y > 5.6f) return; var scene = canvas.Scene; // By day the picture is exposed for the voices in the water as well, and what comes from the sky is brought to the same measure.
        const float stops = 5.3f; float sky = scene.HdrExposure is { } had && had < stops ? MathF.Pow(2, had - stops) : 1; float day = scene.HdrExposure is { } light ? Math.Clamp((stops - light) / 4.8f, 0, 1) : 0; if (sky < 1) scene.HdrExposure = stops; float wet = Easing.Smooth(Math.Clamp((n.Level - Sunken.Floor) / .15f, 0, 1)), t = canvas.Time;
        if (scene.Atmosphere is { } air) scene.Atmosphere = air with { Mist = null, Density = air.Density * .45f, SunIntensity = air.SunIntensity * sky, Ambient = air.Ambient * Vector3.Lerp(new(.10f, .19f, .19f), new(.25f, .36f, .36f), day) * sky, Albedo = new(.55f, .85f, .80f) }; if (scene.Environment is { } around) scene.Environment = around with { Intensity = around.Intensity * Mix(.34f, 1.4f, day) * sky }; scene.SunLight *= Mix(.35f, 1.0f, day) * sky; if (wet <= 0) return;
        for (int i = 0; i < 6; i++) { float x = -4 + 4 * (i % 3), z = i < 3 ? -2.7f : 2.7f, b = (.40f + .40f * n.Called) * (1 + .14f * MathF.Sin(t * .7f + i * 2.1f)); canvas.Lights.Add(LocalLight.Point(Sunken.On(x + .5f * MathF.Sin(t * .21f + i), Sunken.Floor + .10f, z + .4f * MathF.Cos(t * .17f + i)), new Vector3(.20f, .74f, .62f) * b * wet, 5.2f, false) with { Falloff = .9f, Specular = .12f, Scatter = .05f }); }
    }

    private static ShaderMaterial? _ring; private static readonly House Circle = new("temple-ring", (m, _, _) => m.Sheet(new Look("cedarbark", default) { Own = () => _ring ??= Assets.Load(typeof(ProjectGame).Assembly).Surface("great_ring").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f), new MaterialState { Blend = MaterialBlend.Pass, Cull = MaterialCull.None }) }, (u, v) => new(u * 2 - 1, 0, v * 2 - 1), 2, 2, Vector3.UnitY, (u, v) => new(u * 2 - 1, v * 2 - 1)), 1) { Layers = 1 << 5, Casts = 0 };
    public static IEnumerable<Action> Parts() { yield return () => Circle.Beside(); }
    private static void Rings(Canvas canvas, Now n)
    {
        if (n.Rings.Count == 0) return; var all = new List<Instance>(); float y = Sunken.Middle.Y + n.Level + .012f; int k = 0; foreach (var r in n.Rings) { float wide = Mix(r.Before, r.Wide, canvas.Blend), left = Math.Clamp((r.Reach + .5f - wide) / (r.Reach * .6f + .5f), 0, 1); if (wide < .05f) continue; all.Add(new(Matrix4x4.CreateScale(wide * 1.04f + .25f) * Matrix4x4.CreateTranslation(r.At.X, y + .0006f * k++, r.At.Z), new((wide * 1.04f + .25f) / 1.04f, left * Math.Clamp(wide * 2.5f, 0, 1), r.Own ? 1 : 0, r.Flares))); } if (all.Count == 0) return; int first = canvas.Scene.Batches.Count; Circle.Many(canvas, [.. all], "all"); for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = RenderPass.Transparent };
    }

    // ---- Whoever has killed it finds it there again.
    private static readonly ConditionalWeakTable<ProjectGame, HanzakiMotion> Dead = []; private static void Keep(ProjectGame w, Hanzaki it) => Dead.AddOrUpdate(w, it.Motion);
    public static void Rests(Canvas canvas, ProjectGame w)
    {
        if (w.Fact("temple.end") != "killed" || w.Running is TheLid || Vector3.Distance(canvas.Eye, Sunken.Middle) > 90) return; if (!Dead.TryGetValue(w, out var lies)) { var it = new Hanzaki(w, new(), 1); it.Dies(); Dead.AddOrUpdate(w, lies = it.Motion); } lies.Now.CopyTo(lies.Was, 0); HanzakiLook.Draw(canvas, lies, Matrix4x4.Identity, false, angry: Hanzaki.Out);
    }

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill) => LidPilot.Guide(w, Of(w), random, skill);
}
