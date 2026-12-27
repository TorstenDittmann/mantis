using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;
using Town = MantisProject.Tale.Town;

namespace MantisProject.Yokai;

/// <summary>What is being played. Waits: nobody has come in by dark yet. Ball: a ball of silk rolls down the stair. Asks: it wants somebody to count. Counts: your eyes are shut. Seeks: you look for it. Found: it stands before you. Its: it counts at the post. Looks: it looks for you.
/// Ajar: it has hidden in the back room, and the bar stands beside the door. Room: you have gone in to it. Follows: it comes along. Mohei: he has to count. Leaves: it goes down the road. Barred and Quiet: what one has been paid for. Cheated: you have looked.</summary>
internal enum Game_ { Waits, Ball, Asks, Counts, Seeks, Found, Its, Looks, Ajar, Room, Follows, Mohei, Leaves, Barred, Quiet, Cheated }

/// <summary>
/// "Count to ten." Mohei has bought the silk house cheap, and there is a rat in it, he says. It has to stay in the back room, and he pays half at once, which is a great deal for a rat.
/// It is a zashiki-warashi, the child of the closed room, from the tales of the north. A house in which it lives is lucky, and when it goes away the house falls. It has begun to stand at the gate.
/// One plays with it: one counts and seeks, then it counts and seeks, and the third time it runs by itself into the room with the bar outside.
/// Points are metres in the house as in <see cref="Silk"/>. Facts: "count" asked, "count.told", "count.round" 0 to 3, "count.won" if it did not find you, "count.cheat", "count.name", "count.burnt", "count.marks", "count.end" home or gone, "hunt.count".
/// </summary>
internal sealed class CountToTen : Hunt
{
    /// <summary>What the scroll keeps of it. Tale.</summary>
    public override (string Name, string Picture, string Said)? Page(string ending) => ("Zashiki-warashi", "warashi", ending switch { "killed" => "The beams have settled, and nobody runs on the stair.", "bound" => "It is at seven. One hears it when one turns the page.", _ => "Somewhere somebody is counting to ten." });
    public override string Id => "count"; public override string Title => "Count to ten";
    private static readonly Lazy<Place> Here_ = new(() => { var at = SilkHouse.Home.At; return new("count-house", "Mohei's house", Region.White, at.X, at.Z, 16, "hunt"); }); public override Place Where => Here_.Value;
    /* Whoever walks about outside has nothing to do with it. */ public override bool LetsGo => false;
    public override Step[] Steps { get; } = [new("play", Play)];
    public override bool Ready(ProjectGame w) => w.Fact("count") == "asked" && Far(w.Hunter.Feet, SilkHouse.Home.At) < 34;
    private static IEnumerable<Func<bool>> Play(ProjectGame w) { w.Facts["count"] = "asked"; w.Facts.TryAdd("silk", "opened"); w.Facts["silk.walked"] = "1"; yield return () => Of(w).Ends != Verdict.None; w.Finish(Of(w).Ends); }

    internal sealed class Now
    {
        public Game_ Mood; public int Ticks, Age; public Vector3 At = new(-4.7f, SilkHouse.Loft, -1.5f), Before, Ahead = new(1, 0, 0); public float Speed; public bool Here, Sits; public int Spot = -1, Mine = -1; public Vector3[] Way = []; public float Along; public int Beat; public float Lid, LidBefore, Door = 1, DoorBefore = 1; public Verdict Ends;
        public (Vector3 At, Vector3 Before, float Roll, float RollBefore)? Ball; public int BallTicks = -1; public bool Up, Out; public readonly List<int> Order = []; public int Visit, Still, Calls; public double Yaw, Pitch; public string Staged = ""; public bool Poses, Hard, Said; public readonly Queue<Vector3> Trail = []; public Vector3 Man, ManBefore, ManAhead = new(0, 0, -1); public int Bar = -1; public readonly HashSet<int> Tried = [];
        public int Plan = -1, Wait, Stuck, Aside, Leg; public Vector3 Trod; public int Laughs = -999;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    public override void Clear(ProjectGame w) { base.Clear(w); var n = Of(w); if (n.Ends == Verdict.None) { string staged = n.Staged; Games.Remove(w); Of(w).Staged = staged; } }

    // ---------------------------------------------------------------- the house

    private const float F = SilkHouse.F, Up = SilkHouse.Loft; public const int Beats = 50, Its_ = 66;
    /// <summary>Somebody else owns the house now: the lamp burns, the paper is mended, and nothing hangs in the loft.</summary>
    public static bool Owned(ProjectGame w) => w.Fact("count") != "";
    public static bool Over(ProjectGame w) => w.Fact("hunt.count") is "killed" or "bound" or "settled"; private static bool Late(ProjectGame w) => w.Hour is > 18.2f or < 5; public static int Round(ProjectGame w) => w.Fact("count.round") is { Length: 1 } r ? r[0] - '0' : 0;
    /// <summary>Whether somebody can go through the door of the back room.</summary>
    public static bool Open(ProjectGame w) => Owned(w) && (Over(w) ? w.Fact("hunt.count") != "bound" : Of(w).Door > .8f);
    public static readonly Vector3 Post = new(-.30f, F, -.36f), Door_ = new(2.7f, F, .56f), Mother = new(4.25f, F, 4.0f), Gate = new(.9f, 0, 11.6f), Lamp = new(2.20f, F, -.95f), Bar_ = new(2.52f, F, 1.46f);
    /// <summary>The way from the post to each place where a child fits in. The last two are not used in the first round.</summary>
    public static readonly Vector3[][] Ways =
    [
        [Post, new(-1.3f, .2f, -.6f), new(-2.5f, 0, -1.5f), new(-3.5f, 0, -2.35f), new(-3.75f, 0, -2.95f)],
        [Post, new(-1.3f, .2f, -.6f), new(-3.4f, 0, 1.9f), new(-5.0f, 0, 2.3f), new(-5.14f, 0, 3.05f)],
        [Post, new(.4f, F, -1.6f), new(1.45f, F, -2.25f), new(2.25f, F, -2.35f), new(2.28f, F, -3.22f)],
        [Post, new(.9f, F, .6f), new(.9f, F, 3.2f), new(3.2f, F, 4.05f), new(4.4f, F, 3.75f), new(4.98f, F, 3.86f)],
        [Post, new(.9f, F, .6f), new(.9f, F, 4.0f), new(.9f, .27f, 5.0f), new(-.6f, 0, 6.3f), new(-3.3f, 0, 6.2f), new(-4.5f, 0, 7.2f), new(-3.75f, 0, 8.25f)],
        [Post, new(-1.3f, .2f, -.6f), new(-1.2f, 0, -2.2f), new(-1.2f, 0, -2.9f), new(-4.55f, Up, -2.9f), new(-4.8f, Up, -1.5f), new(1.8f, Up, -1.2f), new(3.15f, Up, -.35f)],
    ];
    private static readonly Vector3[] Room_ = [Post, new(.9f, F, -.4f), new(2.1f, F, .54f), new(3.5f, F, .56f), new(5.0f, F, .75f)], Stair = [new(-4.8f, Up, -1.5f), new(-4.6f, Up, -2.9f), new(-1.2f, 0, -2.9f), new(-1.25f, 0, -1.9f), new(-1.9f, 0, -.9f)];
    internal static readonly string[] Spots = ["Look under the stair", "Look behind the trays", "Look behind the chest", "Ask the old woman", "Look behind the well", "Look behind the post"], Creeps = ["Creep under the stair", "Creep behind the trays", "Creep behind the chest", "", "Crouch behind the well", ""];
    internal static readonly int[] Yours = [0, 1, 2, 4];
    /// <summary>What one touches to look into a place.</summary>
    internal static Vector3 Hand(int i) => Ways[i][^1] + new Vector3(0, i == 3 ? 1.0f : .55f, 0) + (i == 3 ? Mother - Ways[3][^1] : default);
    /// <summary>A point of the house in the world. Out in the yard it lies on the land.</summary>
    public static Vector3 To(Vector3 p) => p.Y < .1f && (p.Z > 5.1f) ? Silk.Yard(p.X, p.Z) : Silk.To(p);
    public static Vector3 In(Vector3 p) => Silk.In(p); private static bool Within(Vector3 p) => Silk.Within(p) || MathF.Abs(p.X) < SilkHouse.X && p.Z is > 1.8f and < 3.6f;
    private static bool Inside(Vector3 p) => p.X > 2.8f && p.Z < 1.9f && p.Y < 2 && Within(p);

    // ---------------------------------------------------------------- sixty times a second

    private static void Go(Now n, Game_ mood) => (n.Mood, n.Ticks) = (mood, 0);
    private static void Runs(Now n, Vector3[] way, float speed) => (n.Way, n.Along, n.Speed) = (way, 0, speed);
    /// <summary>One tick further along its way. True when it is there.</summary>
    private static bool Goes(ProjectGame w, Now n)
    {
        if (n.Way.Length == 0) return true; float was = n.Along; n.Along += n.Speed / 60; float left = n.Along; int i = 0; for (; i < n.Way.Length - 1; i++) { float l = Length(n.Way[i + 1] - n.Way[i]); if (left < l) break; left -= l; }
        if (i >= n.Way.Length - 1) { n.At = n.Way[^1]; n.Way = []; n.Speed = 0; return true; } var d = Unit(n.Way[i + 1] - n.Way[i]); n.At = n.Way[i] + Scale(d, left); if (Length(Flat(d)) > .1f) n.Ahead = Unit(Mix(n.Ahead, Unit(Flat(d)), .25f));
        if ((int)(n.Along / .62f) != (int)(was / .62f)) w.Cue(n.At.X < -.9f && n.At.Y < 1 || n.At.Z > 5 ? "patter-earth" : "patter", To(n.At), .75f); return false;
    }
    private static Vector3[] Back_(Vector3[] way) => [.. way.Reverse()];
    private static void Laughs(ProjectGame w, Now n, float loud = .8f) { if (n.Age - n.Laughs < 80) return; n.Laughs = n.Age; w.Cue("child-laughs", To(n.At) + new Vector3(0, .8f, 0), loud); }

    public static void Step(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var h = w.Hunter; Shut(w, h); if (!Owned(w)) return; var n = Of(w); var p = In(h.Feet); if (n.Staged != "" && (w.Running is CountToTen || Over(w) || n.Staged == "yard")) Poses(w, n);
        n.Age++; n.Ticks++; (n.Before, n.LidBefore, n.DoorBefore, n.ManBefore) = (n.At, n.Lid, n.Door, n.Man); if (n.Ball is { } ball) n.Ball = ball with { Before = ball.At, RollBefore = ball.Roll }; float door = 1, lid = 0;
        if (Over(w)) { After(w, n, p); return; } if (w.Running is not CountToTen) { n.Mood = Game_.Waits; n.Here = false; return; }
        if (Far(h.Feet, SilkHouse.Home.At) > 110) { w.Rest("play"); return; }
        if (!Late(w) && n.Mood is not (Game_.Waits or Game_.Mohei or Game_.Leaves or Game_.Barred or Game_.Quiet)) { w.Tell("It is getting light. Whoever played here is gone.", 240); Games.Remove(w); return; }
        switch (n.Mood)
        {
            case Game_.Waits: n.Here = false; n.Ball = null; if (Late(w) && w.Fact("count.told") != "" && Within(p) && p.Y < 1.4f && p.X > -.8f && w.Fact("count.cheat") != Night(w)) { if (Round(w) >= 1) { Runs(n, Stair, 2.4f); n.At = Stair[0]; n.Here = true; Go(n, Game_.Asks); w.Speak(Round(w) == 1 ? "“Now I count,” says somebody on the stair." : "“Now you count,” says somebody on the stair. “And nobody looks, really.”", 260); } else { Go(n, Game_.Ball); n.BallTicks = 0; } } break;
            case Game_.Ball: Rolls(w, n); if (n.Ticks == 200) w.Tell("A ball wound of silk thread. It stops before your feet.", 240); break;
            case Game_.Asks:
                if (n.Here) { if (Goes(w, n)) { var to = Flat(p - n.At); if (Length(to) > .3f) n.Ahead = Unit(Mix(n.Ahead, Unit(to), .1f)); } if (Round(w) == 1 && n.Ticks > 60 && n.Way.Length == 0) { Runs(n, [n.At, new(-1.3f, .2f, -.6f), new(-.40f, F, -.30f), new(-.58f, F, -.36f)], 1.9f); Go(n, Game_.Its); n.Mine = -1; } }
                if (n.Ticks % 1500 == 1400 && Round(w) != 1) w.Speak("“Count,” says somebody. “It is not hard. After four comes five.”", 260); break;
            case Game_.Counts: lid = 1; Counts(w, n, h); break;
            case Game_.Seeks: Seeks(w, n, p); break;
            case Game_.Found: Goes(w, n); if (n.Way.Length == 0) { var to = Flat(p - n.At); if (Length(to) > .3f) n.Ahead = Unit(Mix(n.Ahead, Unit(to), .1f)); } if (n.Ticks > 240) { if (Round(w) == 1) { Runs(n, [.. Back_(Ways[n.Spot])[..^1], new(-.58f, F, -.36f)], 2.3f); Go(n, Game_.Its); n.Mine = -1; w.Speak("“Now I count,” it says.", 200); } else Again(w, n); } break;
            case Game_.Its: Counting(w, n, h); break;
            case Game_.Looks: Looks(w, n, h, p); break;
            case Game_.Ajar: door = n.Door > .5f && n.Said ? 1 : .13f; n.Here = Inside(p) || n.Door > .5f; n.Sits = true; if (n.Ticks == 200) w.Tell("The door of the back room stands open by the width of a hand. Beside it leans the bar.", 320); if (n.Ticks % 1400 == 1300) w.Speak("“Come and look,” says somebody behind the door.", 220); if (Inside(p) && n.Said) { Go(n, Game_.Room); w.Facts["count.round"] = "4"; } break;
            case Game_.Room: Goes(w, n); { var to = Flat(p - n.At); if (Length(to) > .3f) n.Ahead = Unit(Mix(n.Ahead, Unit(to), .1f)); } if (n.Ticks == 30) { Laughs(w, n); w.Speak("“You have come in,” it says. “He never comes in. He only listens whether I am there.”", 330); } if (n.Ticks == 420) { w.Tell("Everything in here is new. The paper bands are still round the toys.", 280); n.Sits = false; } if (n.Ticks > 460 && !Inside(p)) { n.Trail.Clear(); n.Sits = n.Up = n.Out = false; Go(n, Game_.Follows); w.Speak("“Does he count too?” it asks.", 220); } break;
            case Game_.Follows: Follows(w, n, p); break;
            case Game_.Mohei: Plays(w, n); break;
            case Game_.Leaves: if (n.Ticks == 1) Runs(n, [n.At, new(.9f, 0, 11.2f), new(1.1f, 0, 14.5f), new(3.4f, 0, 20), new(8, 0, 31)], 1.35f); Goes(w, n); if (n.Ticks == 200) w.Tell("It takes its ball along. It does not look round.", 300); if (n.Way.Length == 0 || n.Ticks > 1100) { n.Here = false; w.Facts["count.end"] = "gone"; Town.Pay(w, -Math.Min(30, Town.Mon(w))); w.Friends++; n.Ends = Verdict.Settled; w.Tell("Mohei takes his thirty mon back. He does not say what for.", 300); } break;
            case Game_.Barred:
                door = 0; n.Here = false; if (n.Ticks == 26) { n.Bar = 0; w.Cue("knock-gate", To(Door_) + new Vector3(0, 1, 0), .8f); } if (n.Ticks is > 120 and < 121 + 10 * 48 && (n.Ticks - 121) % 48 == 0) w.Speak($"“{Said((n.Ticks - 121) / 48)}”", 60);
                if (n.Ticks == 680) w.Speak("“Are you coming?”", 260); if (n.Ticks == 960) { w.Pictures++; n.Ends = Verdict.Bound; w.Tell("Nobody in the house says anything. Mohei has already begun to count money.", 330); } break;
            case Game_.Quiet: door = .13f; n.Here = false; if (n.Ticks == 30) w.Cue("bound", To(Door_), .8f); if (n.Ticks == 160) w.Tell("Behind the door something falls down that is made of silk. It rolls a little.", 300); if (n.Ticks == 520) { w.Bones++; n.Ends = Verdict.Killed; w.Tell("It is quiet. The beams settle, all of them, one after the other.", 330); } break;
            case Game_.Cheated: if (n.Ticks == 30) w.Speak("“You have looked,” it says.", 240); if (n.Ticks == 200) { w.Facts["count.cheat"] = Night(w); w.Tell("Then nobody is there any more. Perhaps it plays again tomorrow night.", 300); n.Here = false; n.Ball = null; Go(n, Game_.Waits); } break;
        }
        n.Door += Math.Clamp(door - n.Door, -.045f, .045f); n.Lid += Math.Clamp(lid - n.Lid, -.05f, .035f);
    }
    private static string Night(ProjectGame w) => ((int)((w.Clock / 9000f + 12) / 24)).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static readonly string[] Numbers = ["One!", "Two!", "Three!", "Four!", "Five!", "Six!", "Seven!", "Eight!", "Nine!", "Ten!"]; private static string Said(int i) => Numbers[Math.Clamp(i, 0, 9)]; /* Three people count, and each line has one voice. Those who stand round the inn at midnight say "One." with a full stop. */ private static string Word(int i) => Said(i)[..^1];

    /// <summary>Nobody goes through a door that is shut.</summary>
    public static void Shut(ProjectGame w, Blade.Hunter h) { if (Open(w)) return; var p = In(h.Feet); if (p.Z is < -.06f or > 1.18f || p.Y is < .2f or > 1.9f || MathF.Abs(p.X - 2.7f) > .42f) return; float to = (p.X > 2.7f ? .42f : -.42f) + 2.7f - p.X; h.Shove(Silk.To(new(to, 0, 0)) - Silk.To(default)); }

    private static void Rolls(ProjectGame w, Now n)
    {
        // Down one step after the other, across the earth floor, up to whoever stands there.
        if (n.BallTicks < 0) return; int t = n.BallTicks++; float down = n.Up ? 1 - Math.Clamp(t / 170f, 0, 1) : Math.Clamp(t / 170f, 0, 1); Vector3 at; const int steps = 12; float s = down * steps, part = s - MathF.Floor(s);
        if (down < 1) { float x = Mix(-4.45f, -1.35f, s / steps), y = Up - MathF.Floor(s) * Up / steps - Up / steps * part * part; at = new(x, MathF.Max(0, y) + .075f, -2.9f); if (t % 14 == 4) w.Cue("ball", To(at), .7f); } else { float u = Math.Clamp((t - 170) / 70f, 0, 1); u = 1 - (1 - u) * (1 - u); at = Vector3.Lerp(new(-1.35f, .075f, -2.9f), new(-1.72f, .075f, -.95f), u); }
        float roll = (n.Ball?.Roll ?? 0) + (n.Ball is { } was ? Length(at - was.At) / .075f : 0); n.Ball = (at, n.Ball?.At ?? at, roll, n.Ball?.Roll ?? roll);
        if (n.Up && t > 175) { n.Ball = null; n.BallTicks = -1; n.Up = false; Go(n, Game_.Asks); w.Cue("child-laughs", To(new(-4.5f, Up + .8f, -2.4f)), .7f); w.Speak("“Count,” says somebody under the roof. “At the post. To ten, and do not look.”", 330); }
    }

    private static void Counts(ProjectGame w, Now n, Blade.Hunter h)
    {
        // The forehead is at the post. One hears where it goes.
        h.Feet = h.FeetBefore = To(Post); (h.Seated, h.Low) = (true, 1.32f); var way = To(Post + new Vector3(-1, 0, 0)) - To(Post); h.Yaw = h.YawBefore = Math.Atan2(-way.X, -way.Z); h.Pitch = h.PitchBefore = -.35; int k = n.Ticks / Beats;
        if (n.Ticks % Beats == 1 && k is >= 1 and <= 10) { n.Beat = k; w.Speak($"“{Word(k - 1)},” you say.", 44); }
        if (n.Ticks == Beats + 10) { var to = n.Spot < 0 ? Room_ : Ways[n.Spot]; n.Here = true; Runs(n, [new(-1.6f, 0, -.8f), .. to[1..]], n.Spot == 5 || n.Spot == 4 ? 3.0f : 2.3f); } if (n.Way.Length > 0) Goes(w, n);
        if (n.Ticks == Beats * 9 + 10) { if (n.Spot < 0) w.Cue("shoji", To(Door_), .8f); else if (!n.Hard) Laughs(w, n, .5f); }
        if (n.Ticks < Beats * 11) return; h.Seated = false; n.Way = []; n.At = n.Spot < 0 ? Room_[^1] : Ways[n.Spot][^1]; n.Sits = true; n.Tried.Clear(); n.Calls = 0; if (n.Spot < 0) { w.Facts["count.round"] = "3"; n.Said = false; n.Door = n.DoorBefore = .13f; Go(n, Game_.Ajar); } else { Go(n, Game_.Seeks); n.Ahead = Unit(Flat(Ways[n.Spot][^2] - n.At)); }
    }
    private static void Seeks(ProjectGame w, Now n, Vector3 p)
    {
        // Whoever stands about hears it now and then. It cannot keep quiet, and it does not really want to.
        if (n.Ticks % 700 == 600 && (!n.Hard || n.Calls > 1)) Laughs(w, n, .8f); if (n.Ticks % 700 == 600) n.Calls++; if (n.Ticks == 2700) w.Speak("“Here,” says somebody, very softly.", 200);
        if (Far(p, n.At) < 1.0f && MathF.Abs(p.Y - n.At.Y) < 1) Finds(w, n);
    }
    private static void Finds(ProjectGame w, Now n)
    {
        n.Sits = false; Laughs(w, n, 1); w.Hush(); Go(n, Game_.Found); int round = Round(w); if (round == 0) { w.Facts["count.round"] = "1"; w.Speak("“Found,” it says, before you can say it. It is a girl of six, and her hand is quite cold.", 330); }
        else if (n.Hard) w.Speak("“Found,” it says. It keeps one hand in its sleeve.", 260); else w.Speak("“Found,” it says.", 200);
    }
    private static void Again(ProjectGame w, Now n) { n.Hard = false; n.Spot = -1; Runs(n, [n.At, .. n.At.Y > 2 ? new Vector3[] { new(-4.8f, Up, -1.5f), new(-4.55f, Up, -2.9f), new(-1.2f, 0, -2.9f) } : [], new(-1.6f, 0, -.8f)], 2.4f); Go(n, Game_.Asks); w.Speak("“Now you count,” it says. “And nobody looks, really.”", 280); }

    private static void Counting(ProjectGame w, Now n, Blade.Hunter h)
    {
        if (!Goes(w, n)) { n.Ticks = 0; return; } n.Ahead = Unit(Mix(n.Ahead, new Vector3(-1, 0, 0), .2f)); int k = n.Ticks / Its_; if (n.Ticks % Its_ == 1 && k is >= 1 and <= 10) w.Speak($"“{Said(k - 1)}”", 56); if (n.Ticks == 20) w.Tell("It lays its face against the post.", 200);
        if (n.Mine >= 0 && !h.Seated) n.Mine = -1; if (n.Ticks < Its_ * 11) return; n.Order.Clear(); n.Visit = 0; n.Still = 0; (n.Yaw, n.Pitch) = (h.Yaw, h.Pitch);
        if (n.Mine < 0) { Caught(w, n, "“You are standing there,” it says. “That is not hidden.”"); return; } int first = (w.Falls + (int)(w.Hour * 5)) % 4; for (int i = 0; i < 4; i++) if (Yours[(first + i) % 4] != n.Mine) n.Order.Add(Yours[(first + i) % 4]); n.Order.Insert(Lit(w) ? 0 : 2, n.Mine); Runs(n, Ways[n.Order[0]][..^1], 2.0f); Go(n, Game_.Looks);
    }
    internal static bool Lit(ProjectGame w) => w.Hunter.Lamp is { Lit: true, Yours: true };
    private static void Caught(ProjectGame w, Now n, string says) { w.Hunter.Seated = false; w.Facts["count.round"] = "2"; n.Mine = -1; Laughs(w, n, 1); w.Speak(says, 260); n.Spot = 0; Go(n, Game_.Found); }
    private static void Looks(ProjectGame w, Now n, Blade.Hunter h, Vector3 p)
    {
        // It hears whoever stirs, and sees every lantern.
        double turned = Math.Abs(h.Yaw - n.Yaw) + Math.Abs(h.Pitch - n.Pitch); (n.Yaw, n.Pitch) = (h.Yaw, h.Pitch); float far = Far(p, n.At); n.Still = turned > .004 ? 0 : n.Still + 1; if (!h.Seated) n.Mine = -1;
        if (n.Mine < 0 && far < 7 && n.Ticks > 20) { Caught(w, n, "“Found,” it says. “You must not run.”"); return; } int spot = n.Order[n.Visit];
        if (!Goes(w, n)) { n.Ticks = 1; if (far < 5 && spot == n.Mine && Lit(w)) Caught(w, n, "“Found,” it says. “You shine.”"); return; } n.Ahead = Unit(Mix(n.Ahead, Unit(Flat(Ways[spot][^1] - n.At)), .1f));
        if (spot == n.Mine) { if (n.Ticks == 30) w.Tell("It stands so near that you could count the threads in its sleeve.", 200); if (n.Ticks > 40 && (n.Still < 30 || Lit(w))) { Caught(w, n, "“Found,” it says, and lays a cold finger on your nose."); return; } if (n.Ticks < 190) return; } else if (n.Ticks == 50) w.Speak("“Not here,” it says.", 120); if (n.Ticks < 100) return;
        var home = Back_(Ways[spot][..^1]); if (++n.Visit < 4) { Runs(n, [.. home, .. Ways[n.Order[n.Visit]][1..^1]], 2.2f); n.Ticks = 1; return; }
        w.Facts["count.won"] = "1"; w.Facts["count.round"] = "2"; h.Seated = false; n.Mine = -1; Runs(n, home, 1.2f); n.Spot = 0; Go(n, Game_.Found); w.Speak("“I do not know any more,” it says. “Nobody has ever hidden so well.”", 300);
    }

    private static float Floor(Vector3 p) => p.Y > 2 ? p.Y : p.Z > 5.35f ? Silk.In(Silk.Yard(p.X, p.Z)).Y : p.Z > 4.5f ? .27f : p.X > -.9f ? F : p.Y;
    private static void Follows(ProjectGame w, Now n, Vector3 p)
    {
        // It goes where you have gone, two steps behind.
        if (!n.Out) { n.Out = true; n.Trail.Enqueue(new(3.5f, F, .56f)); n.Trail.Enqueue(new(2.2f, F, .56f)); } if (n.Ticks % 8 == 0 && Far(p, n.At) > .9f) n.Trail.Enqueue(p); float far = Length(p - n.At);
        if (n.Trail.Count > 0 && far > 1.5f) { var to = n.Trail.Peek(); var d = to - n.At; float l = Length(d), v = Math.Clamp(far * 1.1f, 1.2f, 4.2f) / 60; if (l <= v) { n.At = to; n.Trail.Dequeue(); } else n.At += Scale(d, v / l); if (Length(Flat(d)) > .05f) n.Ahead = Unit(Mix(n.Ahead, Unit(Flat(d)), .2f)); n.Speed = v * 60; if (n.Ticks % 17 == 0) w.Cue(n.At.X < -.9f || n.At.Z > 5 ? "patter-earth" : "patter", To(n.At), .5f); } else { n.Speed = 0; var to = Flat(p - n.At); if (Length(to) > .3f) n.Ahead = Unit(Mix(n.Ahead, Unit(to), .1f)); }
        while (n.Trail.Count > 90) n.Trail.Dequeue(); if (!n.Up && p.Z > 7.5f) { n.Up = true; w.Tell("In the yard it goes slower. It looks at the gate, and at the road behind it.", 300); }
    }

    private static readonly Vector3[] His = [new(1.9f, 0, 11.7f), new(.95f, 0, 10.8f), new(.9f, 0, 6.0f), new(.9f, .27f, 5.0f), new(.9f, F, 4.0f), new(.9f, F, .6f), new(-.20f, F, -.30f), new(-.56f, F, -.36f)];
    private static void Plays(ProjectGame w, Now n)
    {
        // He goes in like somebody who enters a stranger's house.
        float d = n.Ticks * 1.15f / 60, left = d; int i = 0; for (; i < His.Length - 1; i++) { float l = Length(His[i + 1] - His[i]); if (left < l) break; left -= l; } bool there = i >= His.Length - 1; var way = there ? new Vector3(-1, 0, 0) : Unit(His[i + 1] - His[i]); n.Man = there ? His[^1] : His[i] + Scale(way, left); n.ManAhead = Unit(Mix(n.ManAhead, Unit(Flat(way)), .12f));
        if (n.Ticks == 1) { Runs(n, [n.At, .. Length(n.At - new Vector3(.9f, 0, 9)) < 6 ? new Vector3[] { new(.9f, 0, 7.5f), new(.9f, .27f, 5.0f), new(.9f, F, 4.0f), new(.9f, F, .6f) } : [], .. Ways[0][1..]], 3.0f); n.Sits = false; } if (n.Way.Length > 0) { if (Goes(w, n)) { n.Sits = true; n.Ahead = Unit(Flat(Ways[0][^2] - n.At)); } }
        if (!there) { n.Beat = 0; return; } int t = ++n.Beat; if (t == 30) w.Tell("He looks round whether anybody sees it. Then he lays his forehead on the post.", 300); if (t is > 200 && (t - 200) % 58 == 1 && (t - 200) / 58 < 10) w.Speak($"“{Word((t - 200) / 58)},” says Mohei.", 52);
        if (t == 850) { Laughs(w, n, 1); w.Speak("“He has counted,” says somebody under the stair. “To ten.”", 280); } if (t == 1120) { n.Bar = 1; w.Cue("knock-gate", To(new(-3.0f, .4f, .9f)), .5f); w.Tell("Before he goes to look for it, he puts the bar into the stove.", 320); } if (t > 1420) { w.Facts["count.end"] = "home"; w.Friends++; n.Ends = Verdict.Settled; }
    }

    /// <summary>What somebody hears who comes by later.</summary>
    private static void After(ProjectGame w, Now n, Vector3 p)
    {
        n.Here = false; n.Ball = null; n.Lid = Math.Max(0, n.Lid - .05f); string end = w.Fact("hunt.count"); n.Door = n.DoorBefore = end == "bound" ? 0 : end == "killed" ? .13f : 1; n.Bar = end == "bound" ? 0 : w.Fact("count.end") == "home" ? n.Bar == 1 ? 1 : 2 : -1; if (!Within(p)) { n.Ticks = 0; return; }
        if (end == "bound" && p.X is > -.9f and < 2.7f) { int t = n.Ticks % 1500; if (t > 240 && (t - 240) % 54 == 1 && (t - 240) / 54 < 10) w.Speak($"“{Said((t - 240) / 54)}”", 50); if (t == 240 + 54 * 11) w.Speak("“Are you coming?”", 240); }
        if (w.Fact("count.end") == "home") { if (n.Ticks == 200) { (n.At, n.Before) = (new(-4.7f, Up, -1.5f), new(-4.7f, Up, -1.5f)); Laughs(w, n, .8f); } if (n.Ticks % 1400 == 420) w.Speak("“Nine,” says Mohei. “Go away. It hears where I am.”", 260); }
        if (end == "killed" && n.Ticks == 160) w.Once("Rain has come through the thatch, although it has not rained here.", 280);
    }

    // ---------------------------------------------------------------- the hands

    private const string Rat = "“A rat,” says Mohei. “In the loft. It has to stay in the back room, there is a bar for that. Half of the money now.”", Hears = "“It laughs in the evening,” says his mother. “I cannot see it. But I have never heard a rat that counts.”";
    private static string Man_(ProjectGame w) => w.Fact("hunt.count") switch { "bound" => "“Listen,” says Mohei. “It is still there.” He has a new coat, and he does not go into the house.", "killed" => "“Quiet,” says Mohei. “You were to keep it, not to make it quiet.” He pays. He has begun to carry his things out.", "settled" => "“Nine,” says Mohei. “Go away. It hears where I am.”", _ => w.Fact("count.told") == "" ? Rat : "“Has it gone to the gate again?” asks Mohei. “I have bought rice on credit. For three years.”" };
    private static string She(ProjectGame w) => w.Fact("hunt.count") switch { "bound" => "“I count along,” says the old woman. “So that it is not alone.”", "killed" => "The old woman says nothing. She has laid a small sandal on her knees.", "settled" => w.Fact("count.end") == "gone" ? "“He has gone after the money,” she says. “I have stayed. Somebody must be here if it comes by.”" : "“They have been at it since morning,” she says. “He loses.”", _ => w.Fact("count.told") == "" ? "“You are the one for the rat,” says the old woman. “Do you play?”" : Hears };
    /// <summary>Where he is: at the gate until he has played. Afterwards at the post, or gone.</summary>
    public static Vector3? Mohei(ProjectGame w) => w.Fact("hunt.count") == "settled" ? w.Fact("count.end") == "home" ? His[^1] : null : Tale.Quiet.Here(w) ? null : new(1.9f, 0, 11.7f);
    public static bool Sits(ProjectGame w) => !Tale.Quiet.Here(w);

    public static IEnumerable<Handle> Handles_(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || !Owned(w)) yield break; var n = Of(w); var h = w.Hunter; var p = In(h.Feet); bool runs = w.Running is CountToTen; if (n.Mood == Game_.Counts) { if (n.Ticks > 80) yield return new("count.look", h.Eyes + Scale(h.Sight, .6f), "Look through your fingers", g => { var m = Of(g); g.Hunter.Seated = false; m.Way = []; m.Sits = false; m.Spot = 0; Go(m, Game_.Cheated); }) { Reach = 2 }; yield break; }
        if (n.Mood is Game_.Mohei or Game_.Leaves or Game_.Barred or Game_.Quiet or Game_.Cheated || h.Seated && n.Mood is Game_.Its or Game_.Looks) yield break;
        if (Mohei(w) is { } man && Far(To(man), h.Feet) < 3.4f)
        {
            var head = To(man) + new Vector3(0, 1.45f, 0); if (n.Mood == Game_.Follows) yield return new("count.his", head, "Say to him: “Now you count.”", g => { var m = Of(g); m.Man = m.ManBefore = new(1.9f, 0, 11.7f); g.Speak("“I?” says Mohei. “I have bought this house.” He looks at the ball. “To ten?”", 330); Go(m, Game_.Mohei); }) { Reach = 2.8f };
            else yield return new("count.man", head, "Talk to Mohei", g => { string says = Man_(g); g.Speak(says, 160 + says.Length * 3); if (Over(g)) { if (g.Fact("count.paid") == "") { g.Facts["count.paid"] = "1"; if (g.Fact("hunt.count") != "settled") Town.Pay(g, 30); } } else if (g.Fact("count.told") == "") { g.Facts["count.told"] = "1"; Town.Pay(g, 30); g.Cue("paper", g.Hunter.Feet, .6f); } }) { Reach = 2.8f };
        }
        if (n.Mood == Game_.Follows) yield return new("count.gate", To(new(.9f, 0, 10.75f)) + new Vector3(0, .95f, 0), "Hold the gate open for it", g => { g.Cue("wood", To(new(.9f, 0, 10.75f)), .6f); Go(Of(g), Game_.Leaves); }) { Reach = 2.2f };
        if (Sits(w) && Far(To(Mother), h.Feet) < 3.2f && n.Mood != Game_.Seeks) { yield return new("count.mother", To(Mother) + new Vector3(0, .80f, 0), "Talk to the old woman", g => { string says = She(g); g.Speak(says, 160 + says.Length * 3); }) { Reach = 2.6f }; if (runs && !Late(w) && w.Fact("count.told") != "") yield return new("count.dusk", To(Mother + new Vector3(-1.1f, .05f, .2f)), "Sit beside her until it is dark", g => { g.Hour = 18.4f; g.Cue("cloth", g.Hunter.Feet, .5f); g.Tell("She hums, and stops in the middle, and listens.", 260); }) { Reach = 2.5f }; }
        if (w.Fact("hunt.count") == "bound") yield return new("count.nailed", To(Door_ + new Vector3(-.08f, .95f, 0)), "Lift the bar", g => g.Tell("It has been nailed down. Behind it somebody is at seven.", 280)) { Reach = 1.9f };
        if (!runs) yield break;
        if (n.Mood == Game_.Ball && n.BallTicks > 235 && !n.Up && n.Ball is { } ball) yield return new("count.ball", To(ball.At), "Roll it back to the stair", g => { var m = Of(g); m.Up = true; m.BallTicks = 0; g.Cue("ball", To(m.Ball!.Value.At), .8f); }) { Reach = 2.4f };
        if (n.Mood == Game_.Asks && Round(w) != 1) yield return new("count.post", To(new(-.86f, F + .95f, -.33f)), "Lay your forehead on the post and count", g => { var m = Of(g); int round = Round(g); m.Hard = m.Hard && round >= 2; m.Spot = round == 0 ? new[] { 0, 1, 2, 3 }[(g.Falls + (int)(g.Hour * 6)) % 4] : m.Hard ? 4 + (int)(g.Hour * 6) % 2 : -1; m.At = new(-1.6f, 0, -.8f); m.Here = round > 0; m.Sits = false; Go(m, Game_.Counts); }) { Reach = 2.1f };
        if (n.Mood == Game_.Seeks) for (int i = 0; i < 6; i++) { int k = i; if (i is 4 or 5 && !n.Hard && i != n.Spot || MathF.Abs(Hand(i).Y - p.Y) > 2) continue; yield return new("count.spot." + i, To(Hand(i)), Spots[i], g => { var m = Of(g); m.Tried.Add(k); if (m.Spot == k) { if (k == 3) g.Speak("“There is nobody behind me,” says the old woman, and has to laugh herself.", 260); Finds(g, m); return; } if (!m.Hard) Laughs(g, m, .8f); if (k == 3) g.Speak("“Cold,” says the old woman.", 140); else g.Tell("Nobody.", 80); }) { Reach = 2.1f }; }
        if (n.Mood == Game_.Its) foreach (int i in Yours) { int k = i; if (Far(p, Ways[i][^1]) < 2.4f) yield return new("count.hide." + i, To(Ways[i][^1]) + new Vector3(0, .5f, 0), Creeps[i], g => { var m = Of(g); var x = g.Hunter; x.Feet = x.FeetBefore = To(Ways[k][^1]); (x.Seated, x.Low) = (true, .72f); var to = To(Ways[k][^2]) - x.Feet; x.Yaw = Math.Atan2(-to.X, -to.Z); x.Pitch = 0; m.Mine = k; g.Cue("cloth", x.Feet, .5f); if (Lit(g)) g.Once("Your lantern shines on the wall behind you.", 220); }) { Reach = 2.4f }; }
        if (n.Mood == Game_.Ajar && !n.Said)
        {
            yield return new("count.in", To(Door_ + new Vector3(-.05f, 1.35f, -.32f)), "Push the door open", g => { Of(g).Said = true; Of(g).Door = MathF.Max(Of(g).Door, .52f); g.Cue("shoji", To(Door_), .8f); }) { Reach = 2.0f };
            yield return new("count.bar", To(Bar_ + new Vector3(0, .75f, 0)), "Shut the door and lay the bar", g => { Go(Of(g), Game_.Barred); g.Cue("shoji", To(Door_), 1); }) { Reach = 2.0f };
            yield return new("count.charm", To(Door_ + new Vector3(-.10f, .05f, -.1f)), "Lay his charm on the sill", Charm) { Reach = 2.3f };
        }
        if (n.Mood is Game_.Room or Game_.Follows && Inside(p)) yield return new("count.marks", To(Door_ + new Vector3(.12f, .85f, .88f)), "Look at the inside of the door", g => { g.Facts["count.marks"] = "1"; g.Tell("Strokes, in tens, at the height of a child. The lowest ones are black with age.", 420); }) { Reach = 2.2f };
    }
    private static void Charm(ProjectGame w)
    {
        var n = Of(w); string name = w.Fact("count.name"); if (name == "") { w.Tell("The strip is empty. It has to say what it is for.", 220); return; }
        if (name == Names[0].Id) { w.Cue("paper", To(Door_), .8f); Go(n, Game_.Quiet); return; }
        // Written for the dead, or for a beast. It does not hold a child. It burns.
        w.Facts.Remove("count.name"); w.Facts["count.burnt"] = "1"; w.Cue("child-cries", To(Door_) + new Vector3(0, .8f, 0), .8f); w.Facts["count.round"] = "2"; n.Hard = true; n.Said = false; n.At = new(-1.6f, 0, -.8f); n.Here = false; n.Sits = false; n.Spot = -1; n.Door = n.DoorBefore = 1; Go(n, Game_.Asks); w.Tell("It smells of burnt hair. Something small runs past you and holds its hand.", 330);
    }

    private static readonly (string Id, string Name, string Called, string Book)[] Names =
    [
        ("warashi", "Zashiki-warashi", "the child of the room", "It lives in the back room of old houses, and nobody has seen it come. The house does well as long as it stays. When it is seen at the gate, one should ask oneself why."),
        ("dead", "Yurei", "a weaver girl", "She has died in the house and wants to say one thing. She stands where it happened, and she does not play."),
        ("rat", "Tesso", "a rat of iron", "It eats books and prayers. It does not laugh.")
    ];
    public override Tale.Riddle? Riddle(ProjectGame w)
    {
        var found = new List<(string, string)>(); int r = Round(w); if (w.Fact("count.told") != "") found.Add(("count_half", "Half the money for a rat")); if (r >= 1) found.Add(("count_hand", "A cold hand, and it laughs")); if (r >= 2) found.Add(("count_ten", "It can count to ten")); if (w.Fact("count.marks") != "") found.Add(("count_marks", "Strokes on the inside")); if (w.Fact("count.burnt") != "") found.Add(("count_burnt", "The charm has burnt it"));
        return new([.. found], [.. Names.Select(n => (n.Name, n.Called, n.Book))], Array.FindIndex(Names, n => n.Id == w.Fact("count.name")), found.Count < 2 ? "Two things are not yet a name." : "", i => { w.Facts["count.name"] = Names[i].Id; w.Reading = false; w.Cue("brush", w.Hunter.Eyes, .8f); });
    }
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Easing.Smooth(n.LidBefore + (n.Lid - n.LidBefore) * blend) : 0;

    internal static bool Inside_(ProjectGame w) => Within(In(w.Hunter.Feet));
    /// <summary>Who says it, and from where. The child is heard from where it is, behind paper and boards too.</summary>
    public static Vector3? Mouth(ProjectGame w, string text)
    {
        if (!Owned(w) || Far(w.Hunter.Feet, SilkHouse.Home.At) > 40) return null; var n = Of(w); Vector3 Up_(Vector3 p, float y) => To(p) + new Vector3(0, y, 0); bool number = Array.IndexOf(Numbers, text.Trim('“', '”')) >= 0;
        if (text.Contains("Mohei", StringComparison.Ordinal)) return n.Mood == Game_.Mohei ? Up_(n.Man, 1.4f) : Mohei(w) is { } man ? Up_(man, 1.4f) : null;
        if (text.Contains("old woman", StringComparison.Ordinal) || text.Contains("his mother", StringComparison.Ordinal) || text == She(w)) return Up_(Mother, .75f);
        if (n.Mood == Game_.Barred || w.Fact("hunt.count") == "bound") return Up_(Door_ + new Vector3(.4f, 0, 0), .8f); if (!number && !text.EndsWith("it says.", StringComparison.Ordinal) && !text.Contains(" it says", StringComparison.Ordinal) && !text.Contains("somebody", StringComparison.Ordinal) && !text.Contains("it asks", StringComparison.Ordinal)) return null;
        return Up_(n.Here ? n.At : n.Mood == Game_.Ajar ? Room_[^1] : new(-4.6f, Up, -2.2f), .75f);
    }

    // ---------------------------------------------------------------- stages

    /// <summary>For the studio: count:yard, ball, asks, seeks, its, looks, ajar, room, follows, plays, leaves, barred, home, gone, killed, guide.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : "yard"; w.Facts["silk"] = "opened"; w.Facts["silk.walk"] = w.Facts["silk.walked"] = "1"; w.Facts["silk.bundles"] = "wowwowwow"; w.Facts["count"] = "asked"; var n = Of(w); n.Staged = how; if (how is not ("yard" or "guide")) w.Facts["count.told"] = "1";
        if (how is "home" or "gone") { w.Facts["hunt.count"] = "settled"; w.Facts["count.end"] = how; } if (how == "killed") w.Facts["hunt.count"] = "killed"; if (how == "nailed") w.Facts["hunt.count"] = "bound"; w.Facts["count.round"] = how switch { "its" or "looks" => "1", "ajar" or "barred" => "3", "room" or "follows" or "plays" or "leaves" => "4", _ => "0" };
        var (at, look) = how switch { "ball" or "asks" => (new Vector3(-.2f, F, .3f), new Vector3(-2.6f, .8f, -2.9f)), "seeks" => (new(-2.4f, 0, -.9f), new(-3.7f, 0, -2.9f)), "its" => (new(1.2f, F, .6f), new(-.7f, F, -.2f)), "looks" => (new(-3.75f, 0, -2.95f), new(-3.5f, 0, -2.0f)), "ajar" or "barred" or "nailed" => (new(.60f, F, .1f), Door_), "room" => (new(3.3f, F, .2f), new(5.0f, F, .75f)), "follows" or "leaves" => (new(.2f, 0, 8.6f), new(1.0f, 0, 11.6f)), "plays" or "home" => (new(1.5f, F, .6f), Post), "killed" => (new(.9f, 0, 9.5f), new(.9f, 1.6f, 3)), _ => (new(.6f, 0, 14.2f), new(1.3f, 0.6f, 9)) };
        var world = To(at); var to = To(look) - world; return (world, Math.Atan2(-to.X, -to.Z));
    }
    private static void Poses(ProjectGame w, Now n)
    {
        string how = n.Staged; n.Staged = ""; n.Poses = how is not ("guide" or "yard" or "ball"); var h = w.Hunter; void Put(Vector3 at, Vector3 look, bool sits = false) { (n.At, n.Before, n.Here, n.Sits) = (at, at, true, sits); n.Ahead = Unit(Flat(look - at)); }
        switch (how)
        {
            case "ball": h.Pitch = h.PitchBefore = -.12; break; case "asks": Go(n, Game_.Asks); break; case "seeks": Put(Ways[0][^1], Ways[0][^2], true); n.Spot = 0; Go(n, Game_.Seeks); break; case "its": Put(new(-.58f, F, -.36f), Post); Go(n, Game_.Its); break;
            case "looks": Put(Ways[0][^2], Ways[0][^1]); (h.Seated, h.Low) = (true, .72f); n.Mine = 0; n.Order.AddRange([1, 0, 2, 4]); n.Visit = 1; (n.Yaw, n.Pitch) = (h.Yaw, h.Pitch); Go(n, Game_.Looks); break;
            case "ajar": n.Door = n.DoorBefore = .13f; Put(Room_[^1], Door_, true); Go(n, Game_.Ajar); break; case "barred": Go(n, Game_.Barred); break; case "room": Put(Room_[^1], Door_, true); Go(n, Game_.Room); break; case "follows": Put(new(.9f, 0, 9.6f), new(.9f, 0, 14)); n.Out = n.Up = true; Go(n, Game_.Follows); break;
            case "plays": Put(Ways[0][^1], Ways[0][^2], true); n.Ticks = 1; Go(n, Game_.Mohei); n.Ticks = 900; break; case "leaves": Put(new(.9f, 0, 9.6f), new(.9f, 0, 14)); Go(n, Game_.Leaves); break;
        }
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>It goes to where it heard the steps end if it can hear well, and else from place to place. Which way it ends it has decided before.</summary>
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Poses) return default; if (n.Wait > 0) n.Wait--; var p = In(h.Feet); PlayerCommand Press(PlayerButtons b, int rest = 26) { n.Wait = rest; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 local) { var to = To(local); n.Stuck = Far(n.Trod, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Trod = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 30 : -30; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0)); }
        PlayerCommand Path(Vector3 to) { var next = Next(p, to); return Walk(next); }
        PlayerCommand Use_(string id, Vector3 stand, Vector3 at, float near = .5f) => Far(p, stand) > near || MathF.Abs(p.Y - stand.Y) > 1 ? Path(stand) : Look(at, w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default);
        if (n.Plan < 0) n.Plan = w.Leans != Verdict.None ? w.Wishes(random) switch { Verdict.Killed => 1, Verdict.Bound => 0, _ => random.Chance(.5f) ? 2 : 3 } : random.Value() is var v && v < .30f ? 0 : v < .52f ? 1 : v < .76f ? 2 : 3; if (w.Fact("count.told") == "") return Use_("count.man", new(1.2f, 0, 13.4f), To(new(1.9f, 0, 11.7f)) + new Vector3(0, 1.45f, 0), .8f);
        switch (n.Mood)
        {
            case Game_.Waits: if (!Late(w)) return Use_("count.dusk", new(2.6f, F, 4.05f), To(Mother + new Vector3(-1.1f, .05f, .2f)), .5f); return Path(new(.9f, F, .3f));
            case Game_.Ball: return n.Ball is { } b && n.BallTicks > 235 && !n.Up ? Use_("count.ball", new(-1.72f, 0, .2f), To(b.At), .8f) : Look(To(new(-2.5f, 1, -2.9f)), default);
            case Game_.Asks: if (Round(w) == 1) return default; return Use_("count.post", new(-.1f, F, .1f), To(new(-.86f, F + .95f, -.33f)), .5f);
            case Game_.Seeks: { if (n.Leg is 0 or > 6) n.Leg = random.Chance(skill) ? n.Spot + 1 : 1 + random.Next(4); int k = n.Leg - 1; if (n.Tried.Contains(k)) { k = Enumerable.Range(0, 6).FirstOrDefault(i => !n.Tried.Contains(i)); n.Leg = k + 1; if (n.Tried.Count >= 6) n.Tried.Clear(); } if (k is 4 or 5 && !n.Hard) { n.Tried.Add(k); return default; } return Use_("count.spot." + k, Ways[k][^2], To(Hand(k)), .6f); }
            case Game_.Its: { if (h.Seated) return Lit(w) && skill > .5f && n.Wait == 0 ? Press(HandLamp.Key, 40) : default; if (n.Leg is < 10) n.Leg = 10 + Yours[random.Next(3)]; int k = n.Leg - 10; return Use_("count.hide." + k, Ways[k][^2], To(Ways[k][^1]) + new Vector3(0, .5f, 0), .7f); }
            case Game_.Looks: return skill < .5f && random.Chance(.02f) ? new(LookX: .05) : default;
            case Game_.Ajar:
                if (n.Said) return Path(new(3.6f, F, .56f)); if (n.Plan >= 2) return Use_("count.in", new(1.7f, F, .45f), To(Door_ + new Vector3(-.05f, 1.35f, -.32f))); if (n.Plan == 0) return Use_("count.bar", new(1.7f, F, 1.1f), To(Bar_ + new Vector3(0, .75f, 0)));
                if (w.Fact("count.name") == "" && n.Wait == 0) { n.Wait = 40; w.Facts["count.name"] = w.Fact("count.burnt") != "" || random.Chance(skill) ? "warashi" : "dead"; } return Use_("count.charm", new(1.7f, F, .5f), To(Door_ + new Vector3(-.10f, .05f, -.1f)));
            case Game_.Room: return n.Ticks < 470 ? Look(To(n.At) + new Vector3(0, .8f, 0), default) : skill > .7f && w.Fact("count.marks") == "" ? Use_("count.marks", new(3.7f, F, 1.4f), To(Door_ + new Vector3(.12f, .85f, .88f)), .5f) : Path(new(1.6f, F, .5f));
            case Game_.Follows: return n.Plan == 3 ? Use_("count.gate", new(.9f, 0, 9.6f), To(new(.9f, 0, 10.75f)) + new Vector3(0, .95f, 0), .7f) : Use_("count.his", new(1.0f, 0, 12.6f), To(new(1.9f, 0, 11.7f)) + new Vector3(0, 1.45f, 0), .8f);
            default: return default;
        }
    }
    /// <summary>The next point on the way through the house, which has a stair, a step and one door.</summary>
    internal static Vector3 Next(Vector3 p, Vector3 to)
    {
        // The rooms: 0 yard, 1 step and veranda, 2 mats, 3 earth floor, 4 loft, 5 back room. One goes from each to its neighbour.
        static int Part(Vector3 q) => q.Y > 2 || q.X < -1.3f && q.Z < -2.2f && q.Y > .3f ? 4 : q.Z > 4.6f ? 0 : q.Z > 1.9f && q.X > -.95f ? 1 : q.X > 2.75f ? 5 : q.X > -.95f ? 2 : 3; int a = Part(p), b = Part(to); if (a == b) return a == 0 && p.Z > 10.9f != to.Z > 10.9f && Far(p, new(.9f, 0, 10.9f)) > .6f && MathF.Abs(p.X - .9f) > .5f ? new(.9f, 0, 10.9f) : a == 4 && p.Z < -2.1f && p.X > -4.4f ? new(-4.75f, Up, -2.9f) : a == 4 && p.Z < -2.0f && to.Z > -2 && p.X < -4.4f ? new(-4.9f, Up, -1.4f) : to;
        switch (a)
        {
            case 0: return p.Z > 11.0f && MathF.Abs(p.X - .9f) > .5f ? new(.9f, 0, 11.4f) : p.Z > 5.7f && MathF.Abs(p.X - .9f) > .35f ? new(.9f, 0, MathF.Max(5.9f, MathF.Min(p.Z, 9.6f) - (MathF.Abs(p.X - .9f) > 2 ? 0 : 1))) : new(.9f, F, 4.0f);
            case 1: return b == 0 ? MathF.Abs(p.X - .9f) > .35f ? new(.9f, F, 4.0f) : new(.9f, 0, 5.9f) : MathF.Abs(p.X - .9f) > .5f ? new(.9f, F, 3.4f) : new(.9f, F, 1.2f);
            case 2: return b is 0 or 1 ? MathF.Abs(p.X - .9f) > .5f && p.Z < 1.9f ? new(.9f, F, .9f) : new(.9f, F, 3.4f) : b == 5 ? p.X < 1.9f || MathF.Abs(p.Z - .56f) > .2f ? p.X > 2.0f ? new(1.9f, F, .56f) : new(2.1f, F, .56f) : new(3.5f, F, .56f) : p.Z is < -1.2f or > -.1f && p.X < 1 || p.X > .2f ? new(-.2f, F, -.75f) : new(-1.9f, 0, -.8f);
            case 3: return b == 4 ? p.X > -1.28f && p.Z < -2.6f ? new(-4.75f, Up, -2.9f) : p.Z < -1.9f && p.X > -1.4f ? new(-1.15f, 0, -2.95f) : new(-1.2f, 0, -1.95f) : MathF.Abs(p.Z + .65f) > .3f && p.X < -1.4f ? new(-1.9f, 0, -.65f) : new(-.2f, F, -.65f);
            case 4: return p.Z > -2.1f ? p.X > -4.5f ? new(-4.8f, Up, -1.5f) : new(-4.8f, Up, -2.9f) : new(-1.0f, 0, -2.9f);
            default: return p.X > 3.6f || MathF.Abs(p.Z - .56f) > .2f ? new(3.5f, F, .56f) : new(1.9f, F, .56f);
        }
    }
}
