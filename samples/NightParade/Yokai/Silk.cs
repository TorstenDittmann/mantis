using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>What the lady of the silk house does: she reels, pulls in what her threads lie on, unwraps it, comes for whoever is in her house, sits in her loft in the dark, or is gone for good.</summary>
internal enum Reeling { Reels, Pulls, Busy, Comes, Dark, Gone }

/// <summary>
/// The silk house in the white valley. A lady gives work to girls, and none of them ever wrote home. Whoever rests on her step gets thread after thread laid over the boot, and nobody says so.
/// Toriyama Sekien drew the Jorogumo in 1776. In the tale of the Joren waterfall in Izu a man takes such threads off his foot and lays them round a stump, and the stump is pulled into the water.
/// Points are metres along the front (X), up, and toward the road (Z), from the middle of the house. See <see cref="SilkHouse"/> for its walls and <see cref="SilkPicture"/> for what moves.
/// Facts: silk.bundles has a letter for each bundle in the loft: w whole, o opened, c cut. silk is "opened" or "cut" when none is left that breathes. silk.nights counts how often she has brought one back.
/// </summary>
internal sealed class Silk
{
    private static readonly ConditionalWeakTable<ProjectGame, Silk> Games = [];
    public static Silk Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    public Reeling Mood { get; private set; } public int Ticks { get; private set; }
    private void Go(Reeling mood) => (Mood, Ticks) = (mood, 0);

    // ---------------------------------------------------------------- the threads

    /// <summary>Where the threads come out: the low window in the paper, behind the reel.</summary>
    public static readonly Vector3 Mouth = new(.9f, .68f, 1.86f), Step = new(.9f, .27f, 5.02f);
    public const int Most = 8, Draws = 6;
    /// <summary>How many threads lie over the boot, and in which tick each was laid.</summary>
    public int Threads { get; private set; } public readonly long[] Laid = new long[Most];
    /// <summary>How many the hand holds.</summary>
    public int Held { get; private set; }
    /// <summary>How tight they are, from 0 to 1, now and a tick ago.</summary>
    public float Taut { get; private set; } public float TautBefore { get; private set; }
    /// <summary>When and where they were last cut or torn.</summary>
    public long Parted { get; private set; } = -9999; public Vector3 PartedAt { get; private set; } public int PartedWere { get; private set; }
    private float _slack; private int _still, _said, _bound;

    // ---------------------------------------------------------------- what can lie at the other end

    /// <summary>Something in the yard that a thread can lie on: how many threads it takes to pull it, and for how many ticks she has something to unwrap.</summary>
    internal sealed record Weight(string Id, Vector3 At, float High, int Needs, int Busy, string Text);
    public static readonly Weight[] Weights =
    [
        new("rack", new(3.05f, 0, 6.55f), 1.25f, 1, 60 * 28, "Lay the threads over the drying rack"),
        new("post", new(-2.30f, 0, 7.75f), 1.15f, 3, 60 * 62, "Lay the threads over the post of the well"),
        new("roller", new(-.95f, 0, 9.45f), .52f, 5, 60 * 100, "Lay the threads over the stone roller")
    ];
    /// <summary>What the threads lie on, or -1, how many, and what she has pulled in tonight.</summary>
    public int On { get; private set; } = -1; public int With { get; private set; } public int Took { get; private set; } = -1;
    public const int Strains = 85, Flies = 52, Pulls = Strains + Flies;
    /// <summary>The paper is torn, and one can go in.</summary>
    public bool Torn => Took >= 0;
    /// <summary>How far along its way into the house the thing is, from 0 to 1.</summary>
    public static float Way(float ticks) { float t = Math.Clamp((ticks - Strains) / Flies, 0, 1); return t * t * (1.6f - .6f * t); }
    public static Vector3 Path(int which, float s) { var a = Weights[which].At; var b = new Vector3(Mouth.X, .55f, Mouth.Z - 1.6f); var over = new Vector3(Mix(a.X, b.X, .8f), .75f, 4.7f); return s < .6f ? Mix(a, over with { Y = .12f }, s / .6f) + new Vector3(0, .63f * MathF.Max(0, s - .45f) / .15f, 0) : Mix(over, b, (s - .6f) / .4f); }
    /// <summary>Ticks until she is done with it.</summary>
    public int Left { get; private set; }

    // ---------------------------------------------------------------- the house

    /// <summary>How much she has heard, from 0 to 1.</summary>
    public float Hears { get; private set; }
    public const int Nears = 420;
    /// <summary>The bundle one is at work on, or -1, and how far each is open.</summary>
    public int Works { get; private set; } = -1; public readonly float[] Open = new float[9], OpenBefore = new float[9]; public readonly long[] Freed = new long[9];
    public const int Along = 480;
    public static readonly Vector2[] Bundles = [new(-4.75f, .55f), new(-2.95f, 1.45f), new(-1.45f, -.25f), new(.05f, 1.75f), new(.45f, -1.55f), new(1.95f, .30f), new(3.15f, -1.60f), new(3.65f, 1.45f), new(4.90f, -.05f)];
    public static bool Breathes(int i) => i is 1 or 4 or 7; private static bool Robes(int i) => i is 3 or 8;
    public static string State(ProjectGame w) => w.Fact("silk.bundles") is { Length: 9 } s ? s : "wwwwwwwww";
    private static void Set(ProjectGame w, int i, char how) { var s = State(w).ToCharArray(); s[i] = how; w.Facts["silk.bundles"] = new(s); }
    public static int Nights(ProjectGame w) => int.TryParse(w.Fact("silk.nights"), CultureInfo.InvariantCulture, out int n) ? n : 0;

    /// <summary>How far the eyes are closed, for the way back to the step.</summary>
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Mantis.Core.Easing.Smooth(Mix(n._lidBefore, n._lid, blend)) : 0;
    private float _lid, _lidBefore; private int _takes;

    // ---------------------------------------------------------------- where one is

    private static readonly Vector3 Middle = SilkHouse.Home.On(0, 0, 0); private static readonly (float S, float C) Turned = SinCos(SilkHouse.Home.Turn);
    /// <summary>A point of the house as one of the world, and the other way round. Both count the height from the ground under the middle of the house.</summary>
    public static Vector3 To(Vector3 p) => Middle + new Vector3(p.X * Turned.C + p.Z * Turned.S, p.Y, -p.X * Turned.S + p.Z * Turned.C);
    public static Vector3 In(Vector3 p) { p -= Middle; return new(p.X * Turned.C - p.Z * Turned.S, p.Y, p.X * Turned.S + p.Z * Turned.C); }
    /// <summary>A point of the yard, on the land there.</summary>
    public static Vector3 Yard(float x, float z, float up = 0) => Ground.On(To(new(x, 0, z)), up);
    public static bool Within(Vector3 p) => MathF.Abs(p.X) < SilkHouse.X && p.Z > -SilkHouse.Z && p.Z < (p.X is > -.9f and < 2.7f ? 1.9f : SilkHouse.Z);
    internal static bool Aloft(Vector3 p) => p.Y > 1.9f;
    public static bool Lit(ProjectGame w) => Of(w).Mood is Reeling.Reels or Reeling.Pulls or Reeling.Busy;

    public void Reset() { Go(Reeling.Reels); (Threads, Held, On, With, Took, Left, Hears, Works, _still, _said, _bound, _lid, _lidBefore, _takes, Taut, TautBefore) = (0, 0, -1, 0, -1, 0, 0, -1, 0, 0, 0, 0, 0, 0, 0, 0); Array.Clear(Open); Array.Clear(OpenBefore); }

    public void Tick(ProjectGame w)
    {
        (TautBefore, _lidBefore) = (Taut, _lid); Array.Copy(Open, OpenBefore, 9); Ticks++; var h = w.Hunter; float far = Far(h.Feet, Middle);
        // The girls go home with the first light.
        if (w.Tick % 30 == 0 && w.Fact("silk") != "" && w.Fact("silk.walked") == "") { if (w.Fact("silk.walk") == "") { if (w.Hour is > 5.3f and < 5.5f) w.Facts["silk.walk"] = "1"; } else if (w.Hour > 6.4f) w.Facts["silk.walked"] = "1"; }
        if (w.Chapter != Chapter.Free || far > 170)
        {
            // Nobody has to stand there to see them go: whoever slept over the dawn or left by day finds the house empty.
            if (w.Tick % 30 == 0 && far > 170 && w.Fact("silk") != "" && w.Hour is > 6.4f and < 18) w.Facts.TryAdd("silk.walked", "1");
            // Whoever has heard them and goes away hears of it later: one more window is lit.
            if (far > 170 && w.Fact("silk") == "" && w.Fact("silk.loft") != "" && !State(w).Contains('o')) w.Facts.TryAdd("silk.left", "1");
            if (Mood != Reeling.Reels || Threads + Held > 0) Reset(); return;
        }
        if (w.Fact("silk") != "" && Mood != Reeling.Gone) { Drop(); Go(Reeling.Gone); }
        if (Brought(w)) return; if (far > 40) { if (Threads + Held > 0) Part(w); if (Mood == Reeling.Dark && Ticks > 60 * 60) Reset(); return; }
        var p = In(h.Feet); if (!Torn && !CountToTen.Owned(w)) Bar(h, p);
        // If nobody comes in for a while she lights her lamp again.
        if (Mood == Reeling.Dark && !Torn && !Within(p) && Hears <= 0 && Ticks > 60 * 40) Go(Reeling.Reels);
        // The torn paper is not the end of it: she pastes a new one and goes on, so that nobody has to guess that they must first go far away.
        if (Mood == Reeling.Dark && Torn && !Within(p) && Ticks > 60 * 25) { Reset(); w.Tell("There is new paper in the front. The wheel turns again.", 240); }
        Lays(w, p); Holds(w, p); Weighs(w, p); Inside(w, p); Sounds(w, p);
    }

    private void Drop() => (Threads, Held, On, With, _slack, _bound) = (0, 0, -1, 0, 0, 0);
    private void Part(ProjectGame w) { (Parted, PartedAt, PartedWere) = (w.Tick, w.Hunter.Feet, Threads + Held); Drop(); }

    /// <summary>As long as the paper is whole nobody goes through it.</summary>
    private static void Bar(Hunter h, Vector3 p) { if (p.X is < -.9f or > 2.7f || p.Y is < .2f or > 1.9f || MathF.Abs(p.Z - 1.9f) > .42f) return; float to = (p.Z > 1.9f ? .42f : -.42f) + 1.9f - p.Z; h.Shove(To(new(0, 0, to)) - To(default)); }

    private void Lays(ProjectGame w, Vector3 p)
    {
        var h = w.Hunter; if (Mood != Reeling.Reels) return; float near = MathF.Sqrt((p.X - Step.X) * (p.X - Step.X) + (p.Z - Step.Z) * (p.Z - Step.Z)); bool steps = p.X is > -1.3f and < 3.3f && p.Z is > 2.3f and < 6.3f;
        if (near < 5.2f && _said == 0) { _said = 1; w.Facts["silk.met"] = "1"; w.Speak("“You walked far,” says a lady behind the paper. “Rest your feet.”", 300); }
        if (h.Seated && steps) { h.Health = MathF.Min(100, h.Health + .03f); if (h.Wants) h.Seated = false; }
        // Whoever stands still has a new one every few seconds, and whoever sits has it sooner.
        _still = steps && Far(h.Feet, h.FeetBefore) < .012f && Held == 0 && On < 0 ? _still + 1 : 0; if (_still < (h.Seated ? 130 : 190) || Threads >= Most) return;
        _still = 0; Laid[Threads++] = w.Tick; _slack = MathF.Max(_slack, Far(h.Feet, To(Mouth)) + .35f); w.Cue("silk-lays", h.Feet, .35f);
        if (Threads == 2) w.Speak("“So few people come through the valley now.”", 220); if (Threads == 4) w.Speak("“You have strong feet. My girls have such soft hands.”", 260); if (Threads == Draws) w.Speak("“Stay,” says the lady.", 160);
    }

    /// <summary>How fast so many threads draw one back, in metres a second.</summary>
    private static float Strong(int n) => n >= Draws ? 6.6f : n == 5 ? 4.1f : .64f * n;
    private void Holds(ProjectGame w, Vector3 p)
    {
        var h = w.Hunter; float d = Far(h.Feet, To(Mouth)); float tight = 0;
        if (Threads > 0)
        {
            if (h.JustSwung) { bool first = w.Fact("silk.cut") == ""; w.Facts["silk.cut"] = "1"; Part(w); w.Cue("silk-snaps", h.Feet, 1); Go(Reeling.Dark); w.Hush(); if (first) w.Tell("The light goes out. She has felt that.", 220); return; }
            float over = d - _slack; tight = Math.Clamp(over / 1.1f, 0, 1); if (over > 0) h.Shove(Scale(Unit(Flat(To(Mouth) - h.Feet)), Strong(Threads) * tight / 60));
            // Even who looks only up feels it: a small tug with each turn of the head.
            if (Math.Abs(h.Yaw - h.YawBefore) > .012 && w.Tick % 34 == 0) { h.Shake = MathF.Max(h.Shake, .10f + .03f * Threads); w.Cue("silk-tightens", h.Feet, .25f); }
            if (Threads <= 2 && over > 5.5f) { w.Cue("silk-snaps", h.Feet, .4f); w.Tell("Something tears at your foot.", 170); Part(w); return; }
            // Six of them are a rope. Then the reel turns, whether one walks or not.
            if (Threads >= Draws) { h.Seated = false; tight = MathF.Max(tight, .7f); if (d > 2.75f) h.Shove(Scale(Unit(Flat(To(Mouth) - h.Feet)), .55f / 60)); _bound = d < 3.4f ? _bound + 1 : Math.Max(0, _bound - 1); if (_bound > 300) { Take(w); return; } }
        }
        else if (Held > 0) { tight = Math.Clamp((d - 9) / 3, 0, 1); if (h.JustSwung || d > 12.5f) { w.Tell(h.JustSwung ? "The threads fall down. She has felt that." : "The threads slip out of your hand.", 190); if (h.JustSwung) { w.Facts["silk.cut"] = "1"; Go(Reeling.Dark); } w.Cue("silk-snaps", h.Feet, .5f); Part(w); return; } }
        Taut = Mix(Taut, On >= 0 ? Mood == Reeling.Pulls ? 1 : MathF.Min(.6f, Ticks / 120f) : tight, .12f);
    }

    private void Weighs(ProjectGame w, Vector3 p)
    {
        var h = w.Hunter;
        if (On >= 0 && Mood == Reeling.Reels && (Ticks > 260 || Ticks > 40 && Far(p, Weights[On].At) > 3.4f))
        {
            if (With >= Weights[On].Needs) { Go(Reeling.Pulls); w.Hush(); w.Cue("silk-tightens", To(Weights[On].At), 1.2f); }
            else { w.Cue("silk-snaps", To(Weights[On].At), .8f); w.Tell(On == 2 ? "It does not move. The threads tear." : "It only leans. The threads tear.", 200); (Parted, PartedAt, PartedWere) = (w.Tick, To(Weights[On].At), With); Drop(); Go(Reeling.Reels); }
        }
        if (Mood == Reeling.Pulls)
        {
            if (Ticks < Strains && Ticks % 26 == 4) w.Cue(On == 2 ? "stone" : "wood", To(Weights[On].At), .5f + Ticks / 120f); var at = Path(On, Way(Ticks)); var was = Path(On, Way(Ticks - 1));
            if (Ticks == Strains) w.Cue("whoosh-big", To(at), 1.2f); if (Ticks > Strains && Ticks % 9 == 0) w.Cue(On == 2 ? "stone" : "wood", To(at), .9f);
            // Whoever stands in its way goes along.
            if (Ticks > Strains + 4 && Far(at, was) > .02f && Far(at, p) < .85f && p.Y < 1.6f && h.Act != Act.Thrown) { h.Seated = false; h.Throw(To(new(p.X < at.X ? -2.2f : 2.2f, 0, .5f)) - To(default), .3f, 18); }
            if (Ticks == Strains + 40) { w.Cue("bar-break", To(Mouth), .8f); w.Cue("splinters", To(Mouth), .6f); }
            if (Ticks >= Pulls) { (Took, Left) = (On, Weights[On].Busy); Drop(); Go(Reeling.Busy); Hears = 0; w.Once("The paper is torn, and the light behind it still burns.", 240); }
        }
        if (Mood == Reeling.Busy && --Left <= 0) { if (Within(p)) Comes(w); else Go(Reeling.Dark); }
    }

    private void Comes(ProjectGame w) { Go(Reeling.Comes); Works = -1; w.Hush(); w.Cue("silk-stops", To(new(4.4f, 1, 0)), 1); }

    private void Inside(ProjectGame w, Vector3 p)
    {
        var h = w.Hunter; bool inside = Within(p); if (inside && Aloft(p)) w.Facts["silk.loft"] = "1";
        if (Mood == Reeling.Comes)
        {
            if (Ticks % 7 == 0) w.Cue("silk-feet", To(Mix(new Vector3(5, 5.5f, 0), p + new Vector3(0, 2.4f, 0), MathF.Min(1, Ticks / (float)Nears))), .35f + .9f * Ticks / Nears);
            if (Ticks == 60) w.Tell("Many feet run over the roof.", 200); if (!inside) { Go(Reeling.Dark); w.Tell("At the threshold it stops.", 200); } else if (Ticks >= Nears) Take(w); return;
        }
        // She hears steps and boards, and hears them less while she has something to unwrap.
        if (inside && Mood is Reeling.Reels or Reeling.Dark && inside) { Hears += h.Noise * h.Noise * (Aloft(p) ? .011f : .008f); if (Mood == Reeling.Dark && Aloft(p)) Hears += .004f; if (Hears >= 1) { Comes(w); return; } } else if (!inside) Hears = MathF.Max(0, Hears - .0005f);
        // Blades are quick, and one sees afterwards what they went through.
        if (inside && Aloft(p) && h.JustSwung) for (int i = 0; i < 9; i++) if (State(w)[i] == 'w') { var b = Bundles[i]; var to = To(new(b.X, 0, b.Y)) - h.Feet; if (Length(Flat(to)) < 1.75f && Dot(h.Ahead, Unit(Flat(to))) > .75f) { Slashes(w, i); break; } }
        if (Works < 0) return; var at = To(new(Bundles[Works].X, SilkHouse.Loft + 1.2f, Bundles[Works].Y)); if (Far(at, h.Feet) > 1.8f || h.Act != Act.Ready || Far(h.Feet, h.FeetBefore) > .03f && Ticks % 2 == 0 && Dot(h.Ahead, Unit(Flat(at - h.Feet))) < .3f) { Works = -1; return; }
        Open[Works] = MathF.Min(1, Open[Works] + 1f / Along); if (Mood != Reeling.Busy) Hears += .0011f; if (w.Tick % 46 == 0) w.Cue("silk-opens", at, .6f); if (Open[Works] < 1) return; int done = Works; Works = -1; Freed[done] = w.Tick; Set(w, done, 'o');
        if (Breathes(done))
        {
            int free = State(w).Where((c, i) => c == 'o' && Breathes(i)).Count(); w.Cue("walker-gasp", at, .8f);
            w.Speak(free switch { 1 => "“Is it still spring?” asks the girl. “I had only seven skeins left.”", 2 => "“Do not cut,” whispers the girl. “She feels it when one cuts.”", _ => "“My sandals,” says the girl. “They stand the wrong way round.”" }, 300);
        }
        else Find(w, done); Ends(w);
    }
    private static void Find(ProjectGame w, int i) { if (Robes(i)) { w.Facts["silk.letter"] = "1"; w.Tell(i == 3 ? "A sleeping robe, and a letter in its sleeve: “Mother, the work is light and the lady is kind. I will write more when my hands are free.”" : "A sleeping robe, folded. In its sleeve lies a letter that has only a beginning: “Mother,”.", 420); } else w.Tell("It is empty, and very light.", 170); }
    private void Slashes(ProjectGame w, int i)
    {
        Open[i] = OpenBefore[i] = 1; Freed[i] = w.Tick; Set(w, i, 'c'); Works = -1; var at = To(new(Bundles[i].X, SilkHouse.Loft + 1, Bundles[i].Y)); w.Cue("silk-snaps", at, 1.2f); w.Cue("cloth", at, 1); if (Mood != Reeling.Busy) Hears += .35f;
        if (Breathes(i)) { w.Hunter.Blood = 1; w.Hunter.Shake = 1; w.Cue("walker-gasp", at, 1); w.Tell("This one was breathing.", 260); } else Find(w, i); Ends(w);
    }
    private void Ends(ProjectGame w)
    {
        var s = State(w); if (Enumerable.Range(0, 9).Any(i => Breathes(i) && s[i] == 'w')) return; bool cut = Enumerable.Range(0, 9).Any(i => Breathes(i) && s[i] == 'c');
        w.Facts["silk"] = cut ? "cut" : "opened"; if (!cut) w.Charms++; Go(Reeling.Gone); w.Cue("silk-stops", To(new(4.4f, 1, 0)), 1);
    }

    /// <summary>She does not kill. She brings whoever she has back to the step, one evening later.</summary>
    private void Take(ProjectGame w) { _takes = 1; w.Hunter.Seated = false; w.Hush(); w.Cue("silk-takes", w.Hunter.Eyes, 1); }
    private bool Brought(ProjectGame w)
    {
        if (_takes == 0) { _lid = MathF.Max(0, _lid - 1 / 110f); return false; } _lid = MathF.Min(1, _lid + 1 / 40f); var h = w.Hunter; h.Feet = h.FeetBefore; if (++_takes < 130) return true;
        var open = (float[])Open.Clone(); Reset(); open.CopyTo(Open, 0); _said = 1; _lid = _lidBefore = 1; h.Place(To(Step + new Vector3(0, 0, .2f)), To(new(0, 0, 1)) - To(default)); h.Pitch = h.PitchBefore = -.7; w.Hour = 20.3f; w.Facts["silk.nights"] = $"{Nights(w) + 1}"; if (w.Dog.Mood == Dogs.Heel) w.Dog.Place(Yard(1.9f, 8.6f), Dogs.Heel);
        w.Tell(Nights(w) == 1 ? "You wake on the step, and it is evening. Beside the nine pairs stands a tenth. It has your size." : "You wake on the step. It is evening again.", 360); return true;
    }

    /// <summary>Where a line of this house comes from, or null.</summary>
    internal Vector3? Says(ProjectGame w, string text)
    {
        if (Far(w.Hunter.Feet, Middle) > 40) return null; if (text.Contains("lady behind the paper") || text.Contains("says the lady") || text.Contains("through the valley now") || text.Contains("such soft hands")) return To(new(.9f, 1.5f, 1.5f));
        if (!text.Contains("the girl")) return null; int last = -1; for (int i = 0; i < 9; i++) if (Breathes(i) && Freed[i] > 0 && (last < 0 || Freed[i] > Freed[last])) last = i; return last < 0 ? null : To(new(Bundles[last].X, SilkHouse.Loft + 1.35f, Bundles[last].Y));
    }

    private void Sounds(ProjectGame w, Vector3 p)
    {
        if (Mood is Reeling.Gone) return; if (Ticks % 300 == 1 && Mood != Reeling.Comes) w.Cue("silk-worms", To(new(-4.6f, 1.2f, 1.6f)), 1);
        if (Mood == Reeling.Reels && Ticks % (Taut > .5f && Threads > 0 ? 30 : 62) == 5) w.Cue("silk-reel", To(Mouth), .7f);
        if (Mood == Reeling.Busy) { bool last = Left < 60 * 9; if (Left % (last ? 74 : 27) == 0) w.Cue(Left % 54 == 0 ? "silk-opens" : "cloth", To(new(4.4f, .9f, 0)), last ? .5f : .9f); if (Left == 60 * 9 && Within(p)) w.Tell("Next door it gets quiet.", 200); }
        // One hears which of them breathe, if one stands beside them.
        if (Aloft(p) && Within(p)) for (int i = 0; i < 9; i++) if (Breathes(i) && State(w)[i] == 'w' && (w.Tick + i * 40) % 190 == 0) w.Cue("breath", To(new(Bundles[i].X, SilkHouse.Loft + 1.3f, Bundles[i].Y)), .5f);
    }

    // ---------------------------------------------------------------- the hands

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Far(w.Hunter.Feet, Middle) > 18 || CountToTen.Owned(w)) yield break; var n = Of(w); if (n._takes > 0) yield break; var h = w.Hunter; var p = In(h.Feet);
        if (n.Threads > 0) yield return new("silk.take", h.Feet + Scale(h.Ahead, .42f) + new Vector3(0, .08f, 0), n.Threads == 1 ? "Take the thread off your boot" : "Take the threads off your boot", g => { var m = Of(g); (m.Held, m.Threads, m._bound) = (m.Threads, 0, 0); g.Hunter.Seated = false; g.Cue("cloth", g.Hunter.Feet, .4f); g.Once("They stick to your fingers. They must lie on something.", 220); }) { Reach = 2.2f };
        if (n.Held > 0) for (int i = 0; i < Weights.Length; i++) { int k = i; yield return new("silk." + Weights[i].Id, To(Weights[i].At) + new Vector3(0, Weights[i].High, 0), Weights[i].Text, g => { var m = Of(g); (m.On, m.With, m.Held) = (k, m.Held, 0); m.Go(Reeling.Reels); g.Cue("cloth", To(Weights[k].At), .5f); }) { Reach = 2.5f }; }
        if (n.Mood == Reeling.Reels && n.Held == 0 && !h.Seated && n.On < 0 && p.Z is > 4.4f and < 6.2f && MathF.Abs(p.X - Step.X) < 1.6f) yield return new("silk.sit", To(new(1.75f, .52f, 4.15f)), "Sit down and rest", g => { g.Hunter.Seated = true; g.Hunter.Low = 1.0f; }) { Reach = 2.2f };
        if (p.Z > 3.6f) yield return new("silk.sandals", To(new(-.05f, .22f, 5.05f)), "Look at the sandals", g => { bool turned = g.Fact("silk") == "opened"; g.Facts["silk.sandals"] = "1"; g.Tell(turned ? "Somebody has turned them round. They point to the road." : Nights(g) > 0 ? "Ten pairs. All point into the house. The last pair is yours." : "Nine pairs, small and worn. All of them point into the house.", 300); }) { Reach = 2.0f };
        foreach (var s in SilkHouse.Looks_) if (Far(To(s), h.Feet) < 1.7f) yield return new("silk.skein", Yard(s.X, s.Z, s.Y), "Look at the silk", g => { bool first = g.Fact("silk.hair") == ""; g.Facts["silk.hair"] = "1"; g.Tell(first ? "It is not quite white. One long black hair runs through it." : "In this one too. One long black hair.", 280); }) { Reach = 1.7f };
        if (n.Works >= 0 || !Aloft(p) || n.Mood == Reeling.Comes) yield break; string state = State(w);
        for (int i = 0; i < 9; i++) if (state[i] == 'w') { int k = i; yield return new("silk.open", To(new(Bundles[i].X, SilkHouse.Loft + 1.25f, Bundles[i].Y)), n.Open[i] > 0 ? "Go on along the thread" : "Open it along the thread", g => Of(g).Works = k) { Reach = 1.5f }; }
    }

    /// <summary>For the studio: silk:six with six threads on the boot, silk:torn with the paper open, silk:loft, silk:opened and silk:cut afterwards.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string how)
    {
        var n = Of(w); n.Reset(); Vector3 at = Step + new Vector3(.3f, 0, .75f), look = Mouth; n._said = how is "met" or "guide" ? 0 : 1;
        if (how is "six" or "one") { n.Threads = how == "six" ? 6 : 1; for (int i = 0; i < 6; i++) n.Laid[i] = -999; n._slack = 4.4f; at = new(.5f, 0, 5.9f); }
        if (how == "pulls") { n.Go(Reeling.Pulls); (n.On, n.With) = (1, 4); at = new(3.4f, 0, 9.4f); }
        if (how is "torn" or "room" or "loft" or "free") { n.Go(Reeling.Busy); (n.Took, n.Left) = (1, 60 * 62); } if (how == "room") (at, look) = (new(.6f, .55f, .9f), new(4, .5f, -1.0f)); if (how is "loft" or "free") (at, look) = (new(-1.4f, SilkHouse.Loft, 2.0f), new(2.5f, SilkHouse.Loft, -.9f));
        if (how == "free") { w.Facts["silk.bundles"] = "wowwwwwww"; n.Open[1] = 1; n.Open[4] = .6f; n.Freed[1] = -999; } if (how is "opened" or "cut") { w.Facts["silk"] = how; w.Facts["silk.bundles"] = how == "cut" ? "wowwcwwow" : "wowwowwow"; n.Go(Reeling.Gone); n.Took = 1; }
        if (how is "road" or "sneaks") (at, look) = (new(-4, 0, 11.5f), new(1, 0, 3)); var world = To(at); if (at.Y > .4f) { } else world = Ground.On(world); var to = To(look) - world; return (world, Math.Atan2(-to.X, -to.Z));
    }
}

/// <summary>Somebody who comes to the house. "post", "rack" and "roller" take the threads off and lay them there, and open what breathes. "cuts" cuts them, "stays" goes on resting, "sneaks" goes in at the back, "slashes" cuts in the loft, "by" stays on the road.</summary>
internal sealed class SilkGuide(string how)
{
    private int _at, _wait; public int Caught { get; private set; } public float Most { get; private set; } public bool Came { get; private set; }
    // From the step through the paper, over the mats, down to the earth floor and up the stair.
    private static readonly Vector3[] Front = [new(.9f, 0, 5.6f), new(.9f, .5f, 3.6f), new(.9f, .5f, 1.2f), new(-.2f, .5f, -.6f), new(-1.25f, 0, -1.3f), new(-1.25f, 0, -2.55f), new(-1.9f, .5f, -2.9f), new(-4.75f, SilkHouse.Loft, -2.9f), new(-4.9f, SilkHouse.Loft, -1.4f), new(-2.9f, SilkHouse.Loft, -1.4f)];
    private static readonly Vector3[] Behind = [new(-9.4f, 0, 11.6f), new(-9.4f, 0, 7.5f), new(-8.2f, 0, 3.5f), new(-7.9f, 0, -5.2f), new(-5.55f, 0, -4.9f), new(-5.55f, 0, -2.0f), new(-1.25f, 0, -1.6f), new(-1.25f, 0, -2.55f), new(-1.9f, .5f, -2.9f), new(-4.75f, SilkHouse.Loft, -2.9f), new(-4.9f, SilkHouse.Loft, -1.4f), new(-2.9f, SilkHouse.Loft, -1.4f)];
    private static readonly int[] Order = [4, 1, 7]; private int _out;
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var n = Silk.Of(w); var p = Silk.In(h.Feet); Caught = Silk.Nights(w); Most = MathF.Max(Most, n.Threads); Came |= n.Mood == Reeling.Comes; if (n.Mood == Reeling.Comes || n.Mood == Reeling.Busy && n.Left < 300) _out = 1; PlayerButtons held = 0, pressed = 0; if (_wait > 0) _wait--;
        Vector3 at = new(.9f, 0, 5.75f), look = Silk.Mouth; bool goes = true, crouch = false; int need = how switch { "rack" => 1, "roller" => 5, _ => 3 };
        void Use(string id) { if (_wait == 0 && w.Offer?.Id == id) { held |= PlayerButtons.Interact; pressed |= PlayerButtons.Interact; _wait = 30; } }
        if (how == "by") at = look = new(14, 0, 11.8f);
        else if (w.Fact("silk") != "" || _out > 0) { _out = 1; var back = how == "sneaks" ? Behind : Front; if (_at > 0 && Exact.Far(p, back[_at - 1]) < .5f) _at--; at = look = _at > 0 ? back[_at - 1] : new(.9f, 0, 11.5f); if (_at == 0 && w.Fact("silk") == "" && n.Hears <= .02f && n.Mood == Reeling.Reels && !Silk.Within(p)) _out = 0; }
        else if (how == "stays" || how == "cuts") { goes = n.Threads < Silk.Draws && Exact.Far(p, at) > .5f; if (how == "cuts" && n.Threads >= 3 && _wait == 0) { held = pressed = PlayerButtons.Fire; _wait = 60; } if (n.Mood == Reeling.Dark) { at = look = new(.9f, 0, 11.5f); goes = true; } }
        else if (how == "sneaks" || n.Mood == Reeling.Busy)
        {
            var way = how == "sneaks" ? Behind : Front; crouch = how == "sneaks" && p.Z < 0; if (_at < way.Length) { at = look = way[_at]; if (Exact.Far(p, at) < .4f) _at++; }
            else
            {
                string s = Silk.State(w); int next = Order.Where(i => s[i] == 'w').DefaultIfEmpty(-1).First(); if (next < 0) goes = false; else { var b = Silk.Bundles[next]; var spot = new Vector3(b.X, p.Y, b.Y); var off = Exact.Unit(Exact.Flat(p - spot)); at = spot + Exact.Scale(off, 1.05f); look = spot with { Y = SilkHouse.Loft + 1.25f }; goes = Exact.Far(p, at) > .15f; if (how == "slashes") { if (!goes && _wait == 0) { held = pressed = PlayerButtons.Fire; _wait = 70; } } else if (!goes && n.Works < 0) Use("silk.open"); }
                if (how == "sneaks" && n.Works < 0 && n.Hears > .42f) _out = 1;
            }
            if (Exact.Length(Exact.Flat(at - p)) < .02f) goes = false;
        }
        else if (n.On >= 0 || n.Mood == Reeling.Pulls) { at = look = new(4.2f, 0, 9.6f); goes = Exact.Far(p, at) > .5f; if (!goes) look = Silk.Mouth; }
        else if (n.Held > 0) { var to = Silk.Weights[how switch { "rack" => 0, "roller" => 2, _ => 1 }]; look = to.At + new Vector3(0, to.High, 0); var o = Exact.Unit(Exact.Flat(new Vector3(.9f, 0, 7) - to.At)); at = to.At + Exact.Scale(o, 1.1f); goes = Exact.Far(p, at) > .4f; Use("silk." + to.Id); }
        else if (n.Mood == Reeling.Dark) { at = look = new(.9f, 0, 11.5f); }
        else { goes = Exact.Far(p, at) > .5f; if (n.Threads >= need) { look = p + new Vector3(0, 0, -.42f); Use("silk.take"); } }
        var toward = Silk.To(at) - h.Feet; var see = Silk.To(goes ? look with { Y = p.Y + 1.5f } : look) - h.Eyes; if (Exact.Length(Exact.Flat(see)) < .05f) see = h.Ahead; double yaw = Math.IEEERemainder(Math.Atan2(-see.X, -see.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(see.Y, Math.Sqrt(see.X * see.X + see.Z * see.Z)) - h.Pitch; var step = Exact.Unit(Exact.Flat(toward));
        if (crouch) held |= PlayerButtons.Crouch; double pace = goes ? Math.Min(1, Exact.Length(Exact.Flat(toward)) * 1.6) : 0;
        return new(MoveX: Math.Clamp(Exact.Dot(step, Exact.Right(h.Ahead)) * pace, -1, 1), MoveY: Math.Clamp(Exact.Dot(step, h.Ahead) * pace, -1, 1), LookX: -Math.Clamp(yaw * .14, -.07, .07), LookY: Math.Clamp(pitch * .10, -.04, .04), Held: held, Pressed: pressed);
    }
}
