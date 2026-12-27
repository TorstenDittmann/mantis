using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The castle in the ice. When the enemy stood in his court, the lord asked the winter for help, and it came out of his door. Both armies stand where it found them, in the middle of a blow. Nobody has won,
/// and nobody has died: once in a minute all of them breathe out. Four of them would die in the first moment after it. Whoever walks between them can take the arrow out of the air before that.
/// When it thaws, the moment goes on where it stopped, with whatever one has left in it.
/// The hall behind the door is Great's. Points are metres east (X), up from the road (Y) and south (Z) of the middle of the place.
/// Facts: castle.jiro is "home" when the boy has left the fire, castle.sleeve when one has taken the small knife from under his mat.
/// Facts: castle.arrow, castle.spear, castle.knife and castle.stone when one has taken it away, castle.saw when one has seen the knife. castle.end is "thaw" when the winter has left the castle.
/// </summary>
internal static partial class Castle
{
    /// <summary>The road before the gate is so high, the court lies above it, the ice of the moat below it, and the floor of the hall above the court.</summary>
    private const float Level = 32.5f, Court = 2.6f, Water = -2.4f, Rise = 1.6f; private const int Steps = 8;
    private const float West = -36, East = 36, North = -44, South = 36, Edge = 1.4f;
    /// <summary>Half of the keep on the outside. Its walls are three metres thick, so the hall is 26 by 34.</summary>
    private const float Wide = 16, Deep = 20, Thick = 3; private static readonly Vector2 KeepAt = new(4, -20), GateAt = new(-32.2f, 16), Second = new(12.2f, 15.4f), Third = new(8.6f, 10.8f), Fourth = new(6.2f, 7.0f); private const float Through = 2.8f;
    private static readonly Vector3 Middle = Isle.Of("castle").At with { Y = Level };
    /// <summary>The middle of the floor of the hall. Its door is in the south, seventeen metres from here.</summary>
    /// <summary>Before the door of the keep, at the top of its steps.</summary>
    public static readonly Vector3 Threshold = Middle + new Vector3(KeepAt.X + .3f, Court + Rise, 1.7f);
    public static readonly Vector3 Hall = Middle + new Vector3(KeepAt.X, Court + Rise, KeepAt.Y);
    private static Vector3 At(float x, float y, float z) => Middle + new Vector3(x, y, z);
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 3200 + s); private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x); private static float Max(float a, float b) => MathF.Max(a, b);

    // ---------------------------------------------------------------- who and what. All of it stands here, because the fields of one file are made in their order

    private static readonly Look Stones = new("fieldstone", new Wear(.45f, .5f, .22f) { Uneven = 1, Tint = new(.50f, .51f, .54f, .7f) }, 1.7f, true), Tile = new("clay", new Wear(.35f, .5f) { Uneven = .8f, Relief = .5f, Tint = new(.105f, .115f, .135f, .25f) }), Plaster = new("lime", new Wear(.28f, .2f, .04f) { Uneven = .9f, Tint = new(.80f, .82f, .86f, .9f) }), Tarred = new("cedar", new Wear(.4f, .4f) { Uneven = .9f, Tint = new(.16f, .14f, .13f, .6f) }), Beam = new("cedar", new Wear(.5f, .55f) { Uneven = .9f, Tint = new(.36f, .31f, .28f, .8f) }), Gilt = new("brass", new Wear(.35f, .5f) { Tint = new(.80f, .56f, .24f, 1) });
    private static readonly Look Rust = new("castiron", new Wear(.4f, .35f) { Tint = new(.62f, .52f, .46f, 1) });
    private static readonly Look Lacquer = new("lacquer", new Wear(.35f, .6f) { Uneven = .7f, Tint = new(.030f, .028f, .030f, .5f) }), Oxblood = new("lacquer", new Wear(.35f, .6f) { Uneven = .7f, Tint = new(.112f, .042f, .026f, .5f) }), Skin = new("clay", new Wear(.05f, 0) { Uneven = .3f, Relief = .15f, Tint = new(.42f, .37f, .37f, .15f) }), White = new("canvas", new Wear(.10f, 0) { Both = true, Tint = new(.74f, .74f, .74f, .4f) }), Rust_ = new("canvas", new Wear(.10f, 0) { Both = true, Tint = new(.32f, .060f, .036f, .35f) });
    private static readonly Vector2 Door = new(4, 1.5f);
    private static readonly Pose[] Poses =
    [
        // 0 runs with the spear low
        new(.80f, new(0, .42f), .35f, new(.12f, .05f, .46f), new(-.13f, .16f, -.52f), new(.20f, 1.02f, .62f), new(-.24f, .92f, .02f), Arms.Spear, new(.12f, .04f, 1), .1f),
        // 1 stabs down from above
        new(.84f, new(0, .22f), .5f, new(.16f, .05f, .34f), new(-.18f, .05f, -.30f), new(.16f, 1.48f, .50f), new(-.26f, 1.74f, -.02f), Arms.Spear, new(.18f, -.52f, 1), .25f),
        // 2 has the sword above his head
        new(.82f, new(.05f, -.06f), .1f, new(.18f, .05f, .30f), new(-.18f, .05f, -.26f), new(.05f, 1.62f, .23f), new(-.03f, 1.71f, .19f), Arms.Sword, new(-.12f, .55f, -.8f), .05f),
        // 3 wards off, both hands under the blade
        new(.70f, new(-.06f, -.22f), -.2f, new(.22f, .05f, .22f), new(-.20f, .05f, -.42f), new(.34f, 1.38f, .40f), new(-.22f, 1.30f, .42f), Arms.Sword, new(1, .12f, .05f), -.15f),
        // 4 on one knee, one hand on the ground
        new(.46f, new(.10f, .40f), .2f, new(.16f, .05f, .36f), new(-.14f, .08f, -.42f), new(.26f, .16f, .60f), new(-.30f, .62f, .30f), Arms.None, default, .2f),
        // 5 carries the banner
        new(.86f, new(0, .20f), 0, new(.10f, .05f, .34f), new(-.12f, .10f, -.40f), new(.06f, 1.42f, .30f), new(.02f, 1.02f, .26f), Arms.Banner, new(-.02f, 1, .14f), -.1f),
        // 6 has drawn the bow
        new(.88f, new(0, -.05f), 1.35f, new(.10f, .05f, .28f), new(-.10f, .05f, -.26f), new(.10f, 1.44f, .72f), new(.02f, 1.46f, -.16f), Arms.Bow, new(0, .06f, 1), 0),
        // 7 falls back
        new(.66f, new(.12f, -.72f), .3f, new(.18f, .05f, .52f), new(-.20f, .22f, .34f), new(.56f, 1.34f, .14f), new(-.58f, 1.10f, -.30f), Arms.None, default, -.3f),
        // 8 strikes from the side
        new(.78f, new(.12f, .18f), -.7f, new(.24f, .05f, .30f), new(-.20f, .05f, -.34f), new(.34f, 1.08f, .38f), new(.24f, 1.14f, .30f), Arms.Sword, new(.85f, .25f, .35f), .1f),
        // 9 holds an arm before his face
        new(.80f, new(-.08f, -.14f), .3f, new(.16f, .05f, .16f), new(-.18f, .05f, -.34f), new(.10f, 1.52f, .34f), new(-.30f, .92f, .12f), Arms.None, default, .25f),
        // 10 stands over somebody, both hands on the shaft that is no longer in them
        new(.80f, new(0, .34f), .35f, new(.26f, .05f, .30f), new(-.26f, .05f, -.26f), new(.10f, 1.16f, .52f), new(-.16f, 1.44f, .16f), Arms.None, default, .5f),
        // 11 lies on his back, one hand before him, the other in his sleeve
        new(.86f, new(0, -.10f), 0, new(.20f, .42f, .30f), new(-.14f, .10f, .16f), new(.30f, 1.20f, .50f), new(-.26f, .84f, .20f), Arms.None, default, .45f),
        // 12 kneels and has somebody's arm over his neck
        new(.44f, new(-.10f, .34f), 0, new(.18f, .05f, .30f), new(-.16f, .08f, -.40f), new(.30f, .86f, .34f), new(-.22f, .60f, .44f), Arms.None, default, .1f),
        // and the guard of the hall, one picture of its drill after the other
        .. Enumerable.Range(0, Drills).Select(Drill)
    ];
    private static readonly Man[] Men =
    [
        // The four about whom one can do something: the captain, the spear, the boy, and the one who carries somebody out.
        new(-19.6f, 11.2f, 112, 2, false, true), new(-9.6f, 18.4f, 72, 10, false, Flag: true), new(-8.17f, 17.96f, 252, 11, true), new(-10.6f, 3.9f, 235, 12, false), new(-10.2f, 3.35f, 215, 7, false),
        // Those who came through the gate.
        new(-24.0f, 18.6f, 82, 5, false), new(-21.5f, 20.6f, 95, 0, false, Flag: true), new(-23.4f, 14.0f, 100, 0, false, Flag: true), new(-17.0f, 22.4f, 78, 0, false, Flag: true), new(-15.2f, 8.2f, 120, 1, false, Flag: true), new(-13.4f, 25.2f, 88, 2, false, true), new(-14.6f, 13.6f, 95, 0, false), new(-6.0f, 24.0f, 70, 8, false, Flag: true), new(-2.6f, 14.6f, 130, 0, false, Flag: true), new(.4f, 20.6f, 95, 1, false, Flag: true), new(3.2f, 26.4f, 60, 8, false), new(-1.6f, 9.4f, 140, 2, false, true), new(-16.8f, 28.4f, 70, 6, false),
        new(-22.6f, 24.4f, 80, 6, false), new(6.8f, 17.4f, 110, 0, false, Flag: true),
        // The lord's.
        new(-11.2f, 25.9f, 268, 3, true, true), new(-3.6f, 25.0f, 250, 9, true), new(-.6f, 12.8f, 310, 3, true, Flag: true), new(3.0f, 21.2f, 275, 7, true), new(6.0f, 27.6f, 240, 1, true, Flag: true), new(1.2f, 7.9f, 318, 3, true, true), new(9.4f, 16.2f, 290, 8, true, Flag: true), new(-12.6f, 9.6f, 300, 9, true, Flag: true), new(12.2f, 20.8f, 280, 0, true, Flag: true), new(13.8f, 14.2f, 285, 0, true), new(14.4f, 25.6f, 265, 5, true), new(10.8f, 24.4f, 270, 1, true, Flag: true), new(17.8f, 18.4f, 278, 0, true, Flag: true), new(18.6f, 23.2f, 270, 2, true, true),
        // Archers before the door, on the last step.
        new(.6f, 6.0f, 318, 6, true), new(8.8f, 5.6f, 312, 6, true), new(11.6f, 6.4f, 306, 6, true), new(6.8f, 7.6f, 300, 4, true),
    ];

    // ---------------------------------------------------------------- the land

    private static float Outside(float x, float z) { float a = Max(West - x, x - East), b = Max(North - z, z - South); return a > 0 && b > 0 ? Sqrt(a * a + b * b) : Max(a, b); }
    private static float Box_(float x, float z, float x0, float x1, float z0, float z1) { float a = Max(x0 - x, x - x1), b = Max(z0 - z, z - z1); return a > 0 && b > 0 ? Sqrt(a * a + b * b) : Max(a, b); }
    /// <summary>How far it is to the moat, which lies in the west and in the south. In the north and in the east the hill falls away by itself.</summary>
    private static float Moat(float x, float z) => Min(Box_(x, z, -48, West, -40, 48), Box_(x, z, -48, 38, South, 48));
    private static float Dam(float x) => Court * Math.Clamp((x + 49) / 11.5f, 0, 1);
    /// <summary>The land with the castle on it. The island asks for it.</summary>
    public static float Dig(float x, float z, float land)
    {
        x -= Middle.X; z -= Middle.Z; if (x is < -64 or > 60 || z is < -64 or > 66) return land; land -= Level; float out_ = Outside(x, z), moat = Moat(x, z), h = land;
        if (moat < 7) h = float.Lerp(Water, float.Lerp(Max(land, Water + 1.1f), land, Smooth(3.2f, 7, moat)), Smooth(0, 3.2f, moat)); if (out_ < 0) h = float.Lerp(moat < 3 ? Water : Min(land, Court), Court, Smooth(-.6f, -2.0f, out_));
        if (x is > -52 and < -33) h = float.Lerp(h, Dam(x), Smooth(3.4f, 2.4f, Abs(z - GateAt.Y)) * Smooth(-52, -49, x)); return h + Level;
    }
    private static float Lies(float x, float z) => Ground.Height(Middle.X + x, Middle.Z + z) - Level;
    /// <summary>Whether something that grows there would stand in the castle or before its walls.</summary>
    public static bool Stands(float x, float z, float round) { x -= Middle.X; z -= Middle.Z; return Outside(x, z) < 7 + round || Moat(x, z) < 4 + round || x is > -56 and < -46 && Abs(z - GateAt.Y) < 6 + round; }

    /// <summary>How quiet the air is there: 1 before its walls and within them.</summary>
    public static float Still(Vector3 at) => Smooth(210, 95, Exact.Far(at, Middle));

    // ---------------------------------------------------------------- what one game remembers

    private sealed class Now { public long Breath = -9999; public int Rest = 700; public string Text = ""; public long Since; public float Drop = -1, Slip = -1; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>For pictures a stage at the castle can end in :fires (all basins burn), :open (the great door stands open), :hall (one stands on its floor), :breath, :saved, :thaw (everybody is alive) or :late (nobody has done anything).</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now(); if (Show.Stage?.Contains("at:-1", StringComparison.Ordinal) != true) return n; bool Is(string word) => Show.Stage?.Contains(word, StringComparison.Ordinal) == true;
        if (Is(":saved") || Is(":thaw")) foreach (var f in (string[])["arrow", "spear", "knife", "stone"]) w.Facts["castle." + f] = "1"; if (Is(":thaw") || Is(":late")) w.Facts["castle.end"] = "thaw"; if (Is(":breath")) n.Rest = 30; if (Is(":fires")) w.Facts["castle.fires"] = "abcdef"; if (Is(":open")) w.Facts["castle.open"] = "1"; if (Is(":hall")) w.Hunter.Feet = w.Hunter.FeetBefore = w.Hunter.Feet with { Y = Hall.Y }; return n;
    });
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free; private static bool Is(ProjectGame w, string fact) => w.Fact("castle." + fact) != "";
    /// <summary>Whether the winter has left it. Great's hunt says so with the fact castle.end.</summary>
    public static bool Thawed(ProjectGame w) => w.Fact("castle.end") == "thaw";
    private static bool Lives(ProjectGame w, int who) => who switch { Leader => Is(w, "arrow"), Boy => Is(w, "spear"), Spearman => !Is(w, "spear") || Is(w, "knife"), _ => Is(w, "stone") };
    private static string Next(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int k) ? k : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
    /// <summary>The boy has left the fire and walks home to his sister. Folk says so when nobody looks.</summary>
    private static bool Gone(ProjectGame w, int who) => who == Boy && Lives(w, Boy) && w.Fact("castle.jiro") == "home";
    private static int Saved(ProjectGame w) => new[] { "arrow", "spear", "knife", "stone" }.Count(f => Is(w, f));
    public static string Thought(ProjectGame w) => Thawed(w) ? Enumerable.Range(0, 4).Count(i => Lives(w, i)) switch { 4 => "The ice has gone. Nobody lies under a mat.", _ => "The ice has gone. The moment went on." } : Saved(w) switch { 4 => "Nothing hangs in the air any more.", > 0 => "It has not happened yet. Some of it will not.", _ => Is(w, "breath") ? "They breathe. Nobody here has died yet." : Is(w, "met") ? "Two armies, in the middle of a blow." : "" };
    public static Vector3? Mouth(ProjectGame w, string text) => text.Contains("says somebody behind the door") ? At(KeepAt.X + .3f, Court + Rise + 1.6f, -.8f) : Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? w.Hunter.Eyes + Exact.Scale(w.Hunter.Sight, 1.4f) : null;
    public static bool Warm(ProjectGame w, Vector3 at) => Thawed(w) && Vector3.Distance(at, At(Camp.X, Court, Camp.Y)) < 3.2f;

    /// <summary>The whole castle breathes out now, court and hall. While somebody fights here it does not do so by itself, and the lord asks for it.</summary>
    public static void Breathe(ProjectGame w) { var n = Of(w); n.Rest = 2300; n.Breath = w.Tick; w.Cue("ice-breath", At(-4, Court + 1.4f, 14), 1); }
    /// <summary>The tick of the last breath, and how many ticks are left until the next one that comes by itself.</summary>
    public static (long Last, int Left) Breath(ProjectGame w) => (Of(w).Breath, Of(w).Rest);

    public static void Tick(ProjectGame w)
    {
        if (!There(w)) return; var h = w.Hunter; float x = h.Feet.X - Middle.X, z = h.Feet.Z - Middle.Z; if (Abs(x) > 90 || Abs(z) > 90) return; var n = Of(w); if (n.Drop >= 0 && n.Drop < 1) { n.Drop = Min(1, n.Drop + 1 / 26f); if (n.Drop >= 1) { w.Cue("stone-lands", StoneTo, 1); w.Quake(StoneTo, .35f); } } if (n.Slip >= 0 && n.Slip < 1) n.Slip = Min(1, n.Slip + 1 / 34f);
        if (!Open(w) && Abs(x - KeepAt.X) < 1.75f && z is < .32f and > -Thick) h.Feet = h.Feet with { Z = Middle.Z + (z > -Thick * .5f ? .32f : -Thick) }; bool within = Outside(x, z) < -2; if (Thawed(w)) return; if (within && !Is(w, "met")) { w.Facts["castle.met"] = "1"; w.Tell("None of them has fallen. All of them are about to.", 300); }
        if (!within || w.Rival != null || --n.Rest > 0) return; Breathe(w);
        if (!Is(w, "breath") && z > -1) { w.Facts["castle.breath"] = "1"; w.Tell("They have breathed out. All of them, at once.", 300); }
    }

    // ---------------------------------------------------------------- what one can do

    private static Vector3 World(Man man, Vector3 p) => Vector3.Transform(p, Stand(man));
    /// <summary>The arrow: its point is a hand's breadth from his throat, and it came out of a window of the keep.</summary>
    private static readonly Vector3 Throat = World(Men[Leader], new(.0f, 1.34f, .12f)), ArrowFrom = new(-2.6f, Court + Rise + 8.5f, .3f), ArrowWay = Vector3.Normalize(Throat - ArrowFrom), Nock = Throat - ArrowWay * (.93f + .16f);
    private static readonly Vector3 GripL = World(Men[Spearman], Poses[10].HandL), GripR = World(Men[Spearman], Poses[10].HandR), SpearWay = Vector3.Normalize(GripL - GripR), SpearEnd = GripR - SpearWay * .55f, Knife = World(Men[Boy], Poses[11].HandR);
    private static readonly Vector3 StoneAt = World(Men[Carrier], new(.02f, 1.62f, .30f)), StoneFrom = new(StoneAt.X + .2f, Court + Rise + 5.0f, 2.1f), StoneLies = new(StoneAt.X - 1.15f, Court + .16f, StoneAt.Z + .55f); private static Vector3 StoneTo => Middle + StoneLies;

    /// <summary>What to do here now, in one plain line, and where. Until he rises: his fight is Great's. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (!There(w) || Thawed(w) || Is(w, "awake")) return null; var door = At(KeepAt.X + .3f, Court + Rise + 1.4f, .2f);
        if (w.Fact("gate.word") == "") return w.Fact("said.castle.door") != "" && int.TryParse(w.Fact("said.castle.hear"), out _) && Exact.Far(w.Hunter.Feet, Middle) < 40 ? ("[look] Listen to one man after the other until one says the word", World(Men[4], new(0, 1.2f, 0)) + Middle) : ShutGate.Next(w);
        // One way leads in: over the dam in the west and through the gate.
        float x = w.Hunter.Feet.X - Middle.X, z = w.Hunter.Feet.Z - Middle.Z; if (Outside(x, z) > -5 && !Within(w.Hunter.Eyes)) return ("Go into the castle through its gate", Abs(z - GateAt.Y) < 3.4f && x is > -56 and < 0 ? At(-27, Court + 1.4f, GateAt.Y) : At(-54, 3.5f, GateAt.Y));
        // The door lies at the top of steps that begin in the south.
        if (!Is(w, "knock") && w.Hunter.Feet.Y < Middle.Y + Court + Rise - .3f && Abs(x - KeepAt.X - .3f) > 1.6f) return ("Go to the steps of the keep", At(KeepAt.X + .3f, Court + 1.4f, 8.5f));
        if (w.Fact("said.castle.door") == "") return ("[look] Lay your hand on the great door", door); if (!Is(w, "knock")) return ("[look] Say the word of the gate", door);
        var h = w.Hunter.Feet; if (!Within(w.Hunter.Eyes)) return ("Go into the hall", Hall + new Vector3(0, 1.2f, 12)); int lit = w.Fact("castle.fires").Length; int near = Enumerable.Range(0, Basins.Length).Where(i => !Burns(w, i)).DefaultIfEmpty(0).MinBy(i => Exact.Far(Hall + Basins[i], h));
        return lit >= 2 ? null : (lit == 0 ? "[look] Light two of the fire basins" : "[look] Light one more basin", Hall + Basins[near] + new Vector3(0, 1.1f, 0));
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w)) yield break; var h = w.Hunter; float x = h.Feet.X - Middle.X, z = h.Feet.Z - Middle.Z; if (!Thawed(w)) foreach (var one in Fires(w)) yield return one; if (Outside(x, z) > 2) yield break; var n = Of(w); if (Within(h.Eyes)) { foreach (var one in InHall(w)) yield return one; yield break; }
        if (Thawed(w)) { foreach (var one in After(w, n)) yield return one; yield break; }
        if (!Is(w, "arrow")) yield return new("castle.arrow", Middle + Nock + ArrowWay * .35f, "Take the arrow out of the air", g => { g.Facts["castle.arrow"] = "1"; g.Cue("still-arrow", Middle + Nock, 1); g.Tell("It lets go of the air as a fruit lets go of a twig. The captain looks past you, at the place where it was.", 420); }) { Reach = 2.2f };
        if (!Is(w, "spear")) yield return new("castle.spear", Middle + SpearEnd + SpearWay * 1.5f, "Take the spear out of his hands", g => { g.Facts["castle.spear"] = "1"; Of(g).Slip = 0; g.Cue("still-fingers", Middle + GripL, 1); g.Tell("One finger after the other. Now he stands bent over a boy, and holds nothing.", 380); }) { Reach = 2.2f };
        if (!Is(w, "knife")) { if (!Is(w, "saw")) { if (Is(w, "spear")) yield return new("castle.look", Middle + Knife, "Look at the boy’s other hand", g => { g.Facts["castle.saw"] = "1"; g.Tell("Under his sleeve he has a knife. The man over him has not seen it.", 340); }) { Reach = 2.0f }; } else yield return new("castle.knife", Middle + Knife, "Take the knife as well", g => { g.Facts["castle.knife"] = "1"; g.Cue("still-arrow", Middle + Knife, .8f); g.Tell("He is about sixteen. His fingers are warmer than the ice.", 300); }) { Reach = 2.0f }; }
        if (!Is(w, "stone")) yield return new("castle.stone", Middle + StoneAt, "Push the stone out of its way", g => { g.Facts["castle.stone"] = "1"; Of(g).Drop = 0; g.Cue("still-stone", Middle + StoneAt, 1); }) { Reach = 2.3f };
        var by = -1; float best = 1.7f; for (int i = 4; i < Men.Length; i++) { float d = Vector2.Distance(new(x, z), new(Men[i].X, Men[i].Z)); if (d < best) (best, by) = (d, i); }
        if (by >= 0) { var man = Men[by]; yield return new("castle.hear" + by, Middle + World(man, new(0, Poses[man.Pose].Hip + .32f, .16f)), "Put your ear to his breast", g =>
        {
            // A second way to the word: his men know it too, and one of them has been about to say it for forty winters.
            if (g.Fact("said.castle.door") != "" && g.Fact("gate.word") == "" && int.TryParse(g.Fact("said.castle.hear"), out int heard) && heard >= 3) { g.Facts["gate.word"] = "1"; g.Tell("This one was about to say something. You hold your ear to his lips until it comes. Thaw.", 420); return; }
            g.Tell(Next(g, "castle.hear", "Nothing. Nothing. Then, after a long time, one beat.", "This one is afraid. It beats twice.", "Nothing. You count to a hundred. There it is.", "One beat. He is waiting."), 340);
        }) { Reach = 1.9f }; }
        if (Vector2.Distance(new(x, z), new(KeepAt.X, 2.2f)) < 5) yield return w.Fact("gate.word") != "" && w.Fact("said.castle.door") != "" ? new("castle.knock", At(KeepAt.X + .3f, Court + Rise + 1.4f, .2f), "Say the word of the gate", g => { g.Facts["castle.knock"] = "1"; g.Tell("Inside, the steps stop.", 260); }) { Reach = 2.4f } : new("castle.door", At(KeepAt.X + .3f, Court + Rise + 1.4f, .2f), "Lay your hand on the door", g =>
        {
            // He asks for the same word as the guard below. Whoever has not heard it there now knows that there is one.
            bool first = g.Fact("said.castle.door") == ""; g.Tell(Next(g, "castle.door", "Behind it somebody walks to and fro. Eleven steps, and eleven back. Then they stop.", "The cold comes from inside. It has pushed the leaves outward as it left.", "He stands on the other side of the wood, as close as you do."), 340); if (first || g.Fact("gate.word") == "") g.Speak("“The word,” says somebody behind the door.", 220);
        }) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- after it

    private static readonly Vector2 Camp = new(-10.5f, 14.5f); private static readonly string[] Names = ["hayato", "kyuzo", "jiro", "mosuke"];
    private static (Vector2 At, Vector3 Ahead) Place_(int who) { float a = (who switch { Leader => 200, Spearman => 62, Boy => 105, _ => 318 }) * PI / 180; var o = new Vector2(Sin(a), Cos(a)); return (Camp + o * 1.75f, new(-o.X, 0, -o.Y)); }
    private static Vector2 Mat_(int who) => new(-17.5f + 1.5f * who, 24.6f);
    private static string Line(ProjectGame w, int who) => who switch
    {
        Leader => Next(w, "castle.leader", "“I heard the string,” says the captain. “I know how long an arrow needs from up there. I have waited for it ever since.”", "“Whoever has it can keep it,” says the captain.", "“We go home tomorrow,” he says. “I will say that the winter won.”"),
        Spearman when Gone(w, Boy) => Next(w, "castle.gone", "“He has gone home,” says the man. “He has a sister. He took my half of the rice as well.”", "“It is quiet without him,” says the man."),
        Spearman when Lives(w, Boy) => Next(w, "castle.man", "“I had a spear,” says the man. “He says that he had a knife. We have looked everywhere.”", "“He eats like my youngest,” says the man."),
        Spearman => Next(w, "castle.alone", "“He lay there already,” says the man. “I would have stopped. I think that I would have stopped.”", "“It was so quick,” he says. “After all that time.”"),
        Boy when Lives(w, Spearman) => Next(w, "castle.boy", "“He stood over me with empty hands,” says the boy. “So I laughed. I could not help it.”", "“He has given me half of his rice,” says the boy. “The larger half.”"),
        Boy => Next(w, "castle.stab", "“He had nothing in his hands,” says the boy. “Why did he have nothing in his hands?”", "“I thought that he had a spear,” says the boy."),
        _ => Next(w, "castle.carrier", "“I carry them out,” says the man. “I never look up. If you do this work, you must not look up.”", "“Somebody looked up for me,” he says."),
    };
    private static IEnumerable<Handle> After(ProjectGame w, Now n)
    {
        for (int i = 0; i < 4; i++)
        {
            int who = i; if (Gone(w, i)) continue; if (Lives(w, i)) { var (at, _) = Place_(i); yield return new("talk." + Names[i], At(at.X, Court + 1.1f, at.Y), who switch { Leader => "Talk to the captain", Boy => "Talk to the boy", _ => "Talk to the man" }, g => { var now = Of(g); string text = Line(g, who); (now.Text, now.Since) = (text, g.Tick); g.Speak(text, 110 + text.Length * 4); }) { Reach = 2.5f }; }
            else if (i == Boy && Is(w, "under") && !Is(w, "sleeve")) { var m = Mat_(i); yield return new("castle.sleeve", At(m.X, Court + .3f, m.Y - .6f), "Take the small knife", g => { g.Facts["castle.sleeve"] = "1"; g.Cue("cloth", At(m.X, Court + .3f, m.Y), .6f); g.Tell("It is for peeling fruit. On the handle somebody has scratched a small wave.", 320); }) { Reach = 2.2f }; }
            else { var m = Mat_(i); yield return new("castle.mat" + i, At(m.X, Court + .3f, m.Y - .6f), "Lift the mat", g => { if (who == Boy) g.Facts["castle.under"] = "1"; g.Tell(who switch { Leader => "The captain. The arrow is where it was going.", Spearman => "The man who had no spear. He looks surprised.", Boy => Is(g, "sleeve") ? "The boy. His sleeve is empty." : "The boy. In his sleeve there is a knife.", _ => "He has his arm round nobody. Beside him lies a stone." }, 340); }) { Reach = 2.2f }; }
        }
    }

    // ---------------------------------------------------------------- what cannot be walked through

    /// <summary>Waves that the winter threw up as it came out of the door: how far from it, from where to where around it in degrees (0 is south, the west is less), and how high.</summary>
    private static readonly (float Far, float From, float To, float High)[] Waves = [(8.6f, -52, -24, 1.0f), (10.5f, 14, 62, .95f), (15.2f, -58, -36, 1.45f), (15.6f, 2, 30, 1.25f), (25.5f, -41, -17, 1.3f), (23.5f, -96, -77, 1.25f), (28.5f, -34, -8, 1.05f), (21.5f, 44, 74, 1.5f), (27.5f, 14, 34, 1.0f), (31, -58, -47, 1.0f)];
    private static Vector2 Round(float degrees, float far) => Door + new Vector2(Sin(degrees * PI / 180), Cos(degrees * PI / 180)) * far;
    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); void Box(float x, float z, float y, float wide, float high, float deep) => plan.Box(At(x, y, z), new(wide, high, deep), 0, none);
        float kx = KeepAt.X, kz = KeepAt.Y; Box(kx, kz, Court - 1, 2 * Wide + 2.0f, 1 + Rise, 2 * Deep + 2.0f); foreach (int s in (int[])[-1, 1]) { Box(kx + s * (Wide - Thick / 2), kz, Court, Thick, 14, 2 * Deep); if (s < 0) Box(kx, kz - (Deep - Thick / 2), Court, 2 * Wide, 14, Thick); else foreach (int q in (int[])[-1, 1]) Box(kx + q * (Wide + 1.6f) / 2, kz + Deep - Thick / 2, Court, Wide - 1.6f, 14, Thick); Box(kx + s * 3.45f, Steps * .19f + 1.05f, Court - 1, .6f, 1 + Rise + .1f, Steps * .38f + .6f); }
        for (int i = 0; i < Baskets.Length; i++) plan.Post(Foot(i), .42f, 1.8f);
        // The great door is no block, because it opens: Tick keeps one out as long as it is shut. Only the wall above it is one.
        Box(kx, kz + Deep - .15f, Court + Rise + 3.4f, 3.2f, 9, .3f); HallSolids((x, z, y, wide, high, deep) => Box(kx + x, kz + z, Court + Rise + y, wide, high, deep));
        for (int i = 0; i < Steps; i++) { float deep = (Steps - i) * .38f + 1.0f; Box(kx, deep / 2, Court - 1, 6.4f, 1 + Rise * (i + 1) / Steps, deep); }
        const float e = 1.85f; Box(0, North + e, Court - 1, East - West - 2, 3.1f, .6f); Box(0, South - e, Court - 1, East - West - 2, 3.1f, .6f); Box(East - e, (North + South) / 2, Court - 1, .6f, 3.1f, South - North - 2); float a = GateAt.Y - 6.4f, b = GateAt.Y + 6.4f; Box(West + e, (North + a) / 2, Court - 1, .6f, 3.1f, a - North - 1); Box(West + e, (South + b) / 2, Court - 1, .6f, 3.1f, South - b - 1);
        foreach (int s in (int[])[-1, 1]) Box(GateAt.X, GateAt.Y + s * (Through + 6.6f) / 2, Court - 1, 4.6f, 9, 6.6f - Through); foreach (var (x, z, t) in Corners) Box(x, z, Court - 1, 7.4f, 8.5f, 7.4f); Box(GateAt.X - .4f, GateAt.Y - .72f, Court, 7.6f, .88f, .85f);
        for (int i = 0; i < Men.Length; i++) if (Men[i].Pose != 11) plan.Post(At(Men[i].X, Court, Men[i].Z), .30f, 1.6f); else Box(Men[i].X + .3f, Men[i].Z + .1f, Court - .5f, 1.2f, .85f, .6f);
        foreach (var (far, from, to, high) in Waves) { int n = (int)((to - from) * PI / 180 * far / .8f); for (int i = 1; i < n; i++) { var p = Round(float.Lerp(from, to, i / (float)n), far - .35f * high); plan.Post(At(p.X, Court, p.Y), .55f, high); } }
    }

    // ---------------------------------------------------------------- the ice, and the land before the walls

    private static readonly (float X, float Z, float Turn)[] Corners = [(-31.2f, 31.2f, 0), (-31.2f, -39.2f, PI / 2), (31.2f, 31.2f, 0), (31.2f, -39.2f, PI / 2)];
    private static void Wave(Maker m, float far, float from, float to, float high, int seed)
    {
        float long_ = (to - from) * PI / 180 * far; var bow = Curve.Through([new(-2.9f, -.04f, 0), new(-1.8f, .10f, 0), new(-.95f, .42f, 0), new(-.35f, .86f, 0), new(.10f, 1.08f, 0), new(.55f, 1.06f, 0), new(.84f, .84f, 0), new(.74f, .66f, 0), new(.42f, .60f, 0), new(.16f, .36f, 0), new(.05f, -.04f, 0)]); float High(float u) => high * Pow(Smooth(0, .30f, u) * Smooth(0, .30f, 1 - u), .8f) * (1 + .28f * Maker.Wave(u * long_ * .55f, seed, 3280));
        Vector3 P(float u, float v) { var q = bow.At(bow.Length * v).Position; float h = High(u), more = 1 + .10f * Maker.Wave(u * long_ * 1.4f, v * 5 + seed, 3281) + .05f * Maker.Wave(u * long_ * 3.3f, v * 11 + seed, 3285); float r = far + q.X * h * more + .55f * Maker.Wave(u * long_ * .35f, seed, 3282) + (v > .45f && v < .8f ? .16f * h * Maker.Wave(u * long_ * 2.6f, seed, 3283) : 0); var p = Round(float.Lerp(from, to, u), r); return new(p.X, Court + q.Y * h * more, p.Y); }
        Vector3 Heart(float u, float v) { var p = Round(float.Lerp(from, to, u), far + (v > .5f ? .28f : -.35f) * High(u)); return new(p.X, Court + (v > .5f ? .84f : .15f) * High(u), p.Y); }
        m.Sheet(Snow.Ice, P, Math.Clamp((int)(long_ * 2.6f), 10, 58), 18, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(.12f + .55f * Smooth(.42f, .62f, v), .001f, 1 - Smooth(.25f, .45f, v), 1), (u, v, n) => Vector3.Dot(n, P(u, v) - Heart(u, v)) < 0 ? -n : n);
        // Where it broke there are fingers of ice, thrown forward.
        int many = (int)(long_ / .36f); for (int i = 0; i < many; i++) { float u = (i + Dice(seed * 90 + i, 50)) / many, h = High(u), l = h * (.18f + .62f * Pow(Dice(seed * 90 + i, 51), 2)); if (h < .25f) continue; var p = P(u, .60f + .12f * Dice(seed * 90 + i, 52)); var d = Round(float.Lerp(from, to, u), far) - Door; d /= d.Length(); var o = new Vector3(d.X, 0, d.Y); float rise = .55f * (Dice(seed * 90 + i, 53) - .25f); m.Tube(Snow.Ice, [p - o * .10f, p + (o + new Vector3(0, rise, 0)) * (l * .55f), p + (o + new Vector3(0, rise * .5f - .15f, 0)) * l], t => (.045f + .065f * l) * (1 - .92f * t), new(.7f, .001f, 0), 6); }
    }

    private static readonly Lazy<ShaderMaterial> Black = new(() => Assets.Load(typeof(ProjectGame).Assembly).Surface("hounds_ice").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f)));
    /// <summary>Flat black ice over a rectangle. <paramref name="shore"/> says how far it is to where snow lies on it.</summary>
    private static void Flat_(List<Vertex> v, List<uint> f, float x0, float x1, float z0, float z1, float y, Func<float, float, float> shore)
    {
        int a = (int)((x1 - x0) / 1.5f) + 1, b = (int)((z1 - z0) / 1.5f) + 1; uint first = (uint)v.Count; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float x = float.Lerp(x0, x1, i / (float)a), z = float.Lerp(z0, z1, j / (float)b); v.Add(new(new(x, y, z), Vector3.UnitY, new(Math.Clamp(shore(x, z) / 12, 0, 1), 0, 0, 1), new(x, z))); }
        for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { uint q = first + (uint)(j * (a + 1) + i), r = q + (uint)a + 1; f.AddRange([q, r, q + 1, q + 1, r, r + 1]); }
    }

    private static void Ring(Maker m, Maker ice, Snow? snow, int part)
    {
        Vector2 S(float x, float z) => new(x, z); Func<Vector2, float> Foot(Vector2 out_) => p => Min(Water, Lies(p.X + out_.X * 1.2f, p.Y + out_.Y * 1.2f));
        const float e = 1.85f; float a = GateAt.Y - 6.7f, b = GateAt.Y + 6.7f; float w = West + e, o = East - e, n = North + e, z = South - e; void Corner(int k) => Turret(m, ice, snow, new(Corners[k].X, Corners[k].Z), Corners[k].Turn, 85 + 5 * k);
        void Wall(Vector2 a, Vector2 b, Vector2 out_) => Dry(m, a, b, out_, Foot(out_), Water, Court, Edge, 61 + part, 1.45f);
        switch (part)
        {
            case 0:
                Wall(S(West, North), S(West, South), S(-1, 0)); Parapet(m, snow, S(w, n + 5.4f), S(w, a), S(-1, 0), 1); Parapet(m, snow, S(w, b), S(w, z - 5.4f), S(-1, 0), 2); Corner(0); Gate(m, ice, snow);
                // The dam that carries the road through the moat.
                In(m, new Matrix4x4(1, Court / 11.5f, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 49 * Court / 11.5f, 0, 1), () => { foreach (int s in (int[])[-1, 1]) Dry(m, S(-49.5f, GateAt.Y + s * 3.1f), S(-35.2f, GateAt.Y + s * 3.1f), S(0, s), _ => -5.2f, -5, .06f, .35f, 70 + s, 1); }); break;
            case 1: Wall(S(West, South), S(East, South), S(0, 1)); Parapet(m, snow, S(w + 5.4f, z), S(o - 5.4f, z), S(0, 1), 3); Corner(2); break;
            case 2: Wall(S(East, South), S(East, North), S(1, 0)); Parapet(m, snow, S(o, n + 5.4f), S(o, z - 5.4f), S(1, 0), 4); Corner(3); break;
            default: Wall(S(East, North), S(West, North), S(0, -1)); Parapet(m, snow, S(w + 5.4f, n), S(o - 5.4f, n), S(0, -1), 5); Corner(1); break;
        }
    }
    /// <summary>Arrows that have found nobody.</summary>
    private static void Spent(Maker m)
    {
        for (int i = 0; i < 70; i++)
        {
            float x, z, y; Vector3 way; if (i < 26) { x = -46 + 12 * Dice(i, 60); z = GateAt.Y + 5.2f * (Dice(i, 61) - .5f); y = Dam(x); way = new(-.7f, -.75f, .3f * (Dice(i, 62) - .5f)); } else if (i < 56) { x = -26 + 44 * Dice(i, 60); z = 6 + 24 * Dice(i, 61); y = Court; var d = Away(x, z); way = (i % 3 == 0 ? -d : d) + new Vector3(0, -.8f - .5f * Dice(i, 62), 0); } else { x = -12 + 32 * Dice(i, 60); if (Abs(x - KeepAt.X) < 4) continue; z = .25f; y = Court + Rise + .6f + 3.8f * Dice(i, 61); way = new(.35f, .18f, -1); }
            way = Vector3.Normalize(way + .12f * new Vector3(Dice(i, 63) - .5f, 0, Dice(i, 64) - .5f)); Arrow(m, new Vector3(x, y, z) - way * (.74f - .10f * Dice(i, 65)), way);
        }
    }
    private static void Frozen(Maker m)
    {
        // What the winter has poured over the keep. It came out of the door and climbed.
        In(m, Matrix4x4.CreateTranslation(KeepAt.X, 0, KeepAt.Y), () =>
        {
            float f = Court + Rise, y1 = f + 5.2f, y2 = f + 9.7f, y3 = f + 16.2f; int k = 0; float Hang(float x, float top, float half, float second) => top + .8f * Swing(x / ((top < y3 ? half : second) + 1.8f)); // It follows the eave it hangs from.
            void S(float x0, float x1, float z, float top, float down, float flare) => Curtain(m, new(x0, Hang(x0, top, Wide, Second.X), z), new(x1, Hang(x1, top, Wide, Second.X), z), Vector3.UnitZ, down + Hang((x0 + x1) / 2, 0, Wide, Wide), flare, ++k); void W(float z0, float z1, float x, float top, float down, float flare) => Curtain(m, new(x, Hang(z0, top, Deep, Second.Y), z0), new(x, Hang(z1, top, Deep, Second.Y), z1), -Vector3.UnitX, down + Hang((z0 + z1) / 2, 0, Deep, Deep), flare, ++k);
            S(-15.5f, -9.6f, Deep + 1.6f, y1, 6.6f, .7f); S(9.0f, 15.8f, Deep + 1.6f, y1, 6.7f, .9f); S(4.6f, 7.4f, Deep + 1.7f, y1, 4.2f, .2f); S(-6.8f, -4.4f, Deep + 1.7f, y1, 3.0f, .1f); S(-13, -6, Deep + 1.5f, y2, 3.6f, .3f); S(6.8f, 13.6f, Deep + 1.5f, y2, 3.5f, .3f); S(-9, -5, Second.Y + 1.4f, y3, 3.4f, .3f); S(5, 10, Second.Y + 1.4f, y3, 3.4f, .3f);
            W(-17, -10, -Wide - 1.6f, y1, 6.6f, .9f); W(-5, -1.5f, -Wide - 1.7f, y1, 4.8f, .2f); W(9, 18.6f, -Wide - 1.6f, y1, 6.7f, 1.1f); W(-2, 3, -Wide - 1.5f, y2, 3.5f, .3f); W(12, 18, -Wide - 1.5f, y2, 3.6f, .3f); W(-14, -9, -Second.X - 1.4f, y3, 3.4f, .3f); W(6, 11, -Second.X - 1.4f, y3, 3.4f, .3f);
        });
        In(m, Matrix4x4.CreateTranslation(0, 0, 0), () => { Curtain(m, new(West + 1.0f, Court + .1f, -26), new(West + 1.0f, Court + .1f, -14), -Vector3.UnitX, 4.7f, 1.5f, 40); Curtain(m, new(West + 1.0f, Court + .1f, 24), new(West + 1.0f, Court + .1f, 29), -Vector3.UnitX, 4.7f, 1.4f, 41); Curtain(m, new(-20, Court + .1f, South - 1.0f), new(-8, Court + .1f, South - 1.0f), Vector3.UnitZ, 4.7f, 1.5f, 42); Curtain(m, new(8, Court + .1f, South - 1.0f), new(16, Court + .1f, South - 1.0f), Vector3.UnitZ, 4.7f, 1.4f, 43); });
    }
    private static void Threads(Maker m, Vector3 from, Vector3 to, float thick, int seed)
    {
        // The way that something has taken through the air has frozen behind it.
        var way = to - from; float l = way.Length(); m.Tube(Snow.Ice, [.. Enumerable.Range(0, 25).Select(i => from + way * (i / 24f) + new Vector3(.02f * Sin(i * 1.7f), .02f * Sin(i * 2.3f), 0) * Sin(PI * i / 24f))], t => thick * (.25f + .75f * t * t) * (1 + .3f * Sin(t * l * 9)), new(.8f, .001f, 0), 6); int n = (int)(l / .16f); for (int i = 0; i < n; i++) { float t = (i + Dice(seed * 40 + i, 54)) / n, long_ = (.05f + .22f * Pow(Dice(seed * 40 + i, 55), 2)) * (.4f + .6f * t); var p = from + way * t; m.Tube(Snow.Ice, [p + new Vector3(0, .01f, 0), p - new Vector3(0, long_, 0)], q => (thick * .5f + .003f) * (1 - .9f * q), new(.7f, .001f, 0), 5); }
    }

    private static readonly Vector3 KeepHeart = new(KeepAt.X, Court, KeepAt.Y), RingHeart = new(0, Court, -4), ArmyHeart = new(-3, Court, 16);
    private static int Troop(Man man) => (man.X < -9.0f ? 0 : 1) + (man.Z < 15 ? 0 : 2);
    private static readonly Vector3[] Troops = [.. Enumerable.Range(0, 4).Select(k => { var all = Men.Where(m => Troop(m) == k).ToArray(); return new Vector3(all.Average(m => m.X), Court, all.Average(m => m.Z)); })], Sides = [new(West, 0, 0), new(0, 0, South), new(East, 0, 0), new(0, 0, North)];
    /// <summary>Those who stand together, with the ice on them.</summary>
    private static House Army(int part) => new("pass-castle-army" + part, (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-Troops[part]); var none = new Snow(); for (int i = 0; i < Men.Length; i++) if (Troop(Men[i]) == part) { Soldier(m, fine, Men[i], i); Rimed(m, none, Men[i], i); } }, 12) { Plain = 17, Casts = 0b0011 };
    private static House Side_(int part) => new("pass-castle-side" + part, (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-Sides[part]); Ring(m, fine, null, part); }, 46) { Plain = 48 };
    private static readonly House Keep_ = new("pass-castle-keep", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-KeepHeart + new Vector3(KeepAt.X, 0, KeepAt.Y)); Keep(m, fine, null); }, 34) { Plain = 40 }; private static readonly House[] Ring_ = [Side_(0), Side_(1), Side_(2), Side_(3)];
    private static readonly House Ice_ = new("pass-castle-ice", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-RingHeart); Frozen(m); }, 50) { Casts = 0b0011 }, Spent_ = new("pass-castle-arrows", (m, _, _) => { m.At = Matrix4x4.CreateTranslation(-ArmyHeart); Spent(m); }, 30) { Casts = 0b0001 };
    private static readonly House Surge = new("pass-castle-surge", (m, _, _) => { m.At = Matrix4x4.CreateTranslation(-ArmyHeart); int k = 0; foreach (var (far, from, to, high) in Waves) Wave(m, far, from, to, high, ++k); Threads(m, Nock - ArrowWay * 4.6f, Nock, .010f, 1); Threads(m, StoneFrom, StoneAt, .055f, 2); }, 34) { Casts = 0b0011 };
    private static readonly House Shaft = new("pass-castle-arrow", (m, _, _) => Arrow(m, default, Vector3.UnitZ), 1), Pike_ = new("pass-castle-spear", (m, _, _) => Pike(m, default, Vector3.UnitZ, 2.55f), 3), Blade_ = new("pass-castle-knife", (m, _, _) => { m.Tube(Looks.Rope, [new(0, 0, -.10f), default], _ => .012f, null, 7); m.Tube(Looks.Steel, [default, new(0, 0, .08f), new(0, .006f, .17f)], t => .011f * (1 - .9f * t), null, 4); }, .4f), Block_ = new("pass-castle-stone", (m, _, _) => { m.Stone(Stones, default, new(.44f, .34f, .40f), .4f, .8f, new(.8f), 22); }, .6f);
    private static readonly House Wake = new("pass-castle-camp", (m, fine, _) =>
    {
        for (int i = 0; i < 11; i++) { float a = i * Tau / 11, r = .52f; m.Stone(Stones, new(Sin(a) * r, .05f, Cos(a) * r), new(.24f, .18f, .20f), a, .5f, new(.6f), 12); } for (int i = 0; i < 6; i++) { float a = i * Tau / 6 + .3f; m.Log(Looks.Smoked, new(Sin(a) * .42f, .04f, Cos(a) * .42f), new(-Sin(a) * .05f, .26f, -Cos(a) * .05f), .045f, .035f, default, new(.5f), .06f, 8); }
        for (int i = 0; i < 4; i++) { var (at, ahead) = Place_(i); var o = at - Camp; var side = new Vector3(ahead.Z, 0, -ahead.X); var p = new Vector3(o.X, .19f, o.Y); m.Log(Beam, p - side * .55f, p + side * .55f, .20f, .19f, default, new(1.1f), .05f, 12); } fine.Turned(Rust, new(0, .30f, 0), [new(0, 0), new(.17f, .01f), new(.23f, .08f), new(.24f, .17f), new(.255f, .18f), new(.225f, .17f), new(.21f, .08f), new(0, .03f)], null, 18);
        // Both armies have stuck their banners into the snow, one beside the other, and gone home.
        for (int i = 0; i < 9; i++) { float x = 5.4f + 1.25f * i, z = -5.0f + .6f * Sin(i * 2.1f); bool lord = i % 2 == 0; var top = new Vector3(x + .1f * Sin(i), 2.9f + .3f * Dice(i, 70), z); m.Log(Looks.Bamboo, new(x, -.1f, z), top, .017f, .012f, default, new(.8f), .02f, 7); m.Tube(Looks.Bamboo, [top, top + new Vector3(.42f, .02f, .05f)], _ => .008f, new(.8f), 5); m.Sheet(lord ? White : Rust_, (u, v) => top + new Vector3(.42f * u, -1.25f * v, .05f * u + .05f * Sin(v * 6 + i) * (.4f + u)), 6, 10, Vector3.UnitZ, (u, v) => new(u * .4f, v * 1.2f), (u, v) => new(Vector2.Distance(new(u * .42f, v * 1.25f), new(.21f, .30f)) is < .14f and > .085f ? new Vector3(.16f) : new Vector3(1), 1)); }
    }, 14) { Casts = 0b0011 };
    private static readonly House Mat = new("pass-castle-mat", (m, _, _) => { m.Sheet(Looks.Mat, (u, v) => { float x = (u - .5f) * 1.05f, z = (v - .5f) * 1.75f, body = Exp(-Pow(x / .25f, 2)) * (.20f + .09f * Exp(-Pow((z + .62f) / .13f, 2)) + .05f * Smooth(.2f, -.3f, z)); return new(x, .025f + body, z); }, 18, 22, Vector3.UnitY, (u, v) => new(u, v * 1.7f), (_, _) => new(.8f, .74f, .62f, 1)); foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Straw, new(s * .09f, .11f, .95f), new(.11f, .25f, .12f), 0, .3f, new(.8f), 10); }, 1.3f);

    private static readonly Lazy<(Mesh Keep, Mesh Ring, Mesh Men, Mesh Court, Mesh Floor, Mesh Moat)> Made = new(() =>
    {
        var keep = new Snow(); { var m = new Maker { Coarse = true, At = Matrix4x4.CreateTranslation(-KeepHeart + new Vector3(KeepAt.X, 0, KeepAt.Y)) }; keep.At = m.At; Keep(m, new Maker { Coarse = true, At = m.At }, keep); }
        var ring = new Snow(); { var m = new Maker { Coarse = true, At = Matrix4x4.CreateTranslation(-RingHeart) }; ring.At = m.At; for (int k = 0; k < 4; k++) Ring(m, new Maker { Coarse = true, At = m.At }, ring, k); }
        var men = new Snow { At = Matrix4x4.CreateTranslation(-ArmyHeart) }; { var none = new Maker(); for (int i = 0; i < Men.Length; i++) Rimed(none, men, Men[i], i); }
        // Drifts in the lee of the walls, in the court and before the keep, and over the dam the snow of all the winters since.
        var court = new Snow(); void Drift(Vector2 a, Vector2 b, Vector2 in_, float high, float wide, uint seed) { float l = Vector2.Distance(a, b); court.Sheet(Math.Clamp((int)(l * 2.2f), 10, 90), 12, (u, v) => { float w = 1.4f * wide * (1 + .45f * Maker.Wave(u * l * .3f, 1, seed)), end = Smooth(0, .06f, Min(u, 1 - u)); var p = Vector2.Lerp(a, b, u) + in_ * (v * w); return new(p.X, Court + high * end * Pow(1 - v, 1.8f) * (1 + .5f * Maker.Wave(u * l * .4f, v * 2, seed + 1)) + .05f * end - .10f * Smooth(.75f, 1, v) - .05f * (1 - end), p.Y); }); }
        Drift(new(-27, 33.8f), new(27, 33.8f), new(0, -1), .9f, 3.4f, 3300); Drift(new(-33.8f, 23), new(-33.8f, 27), new(1, 0), .8f, 2.4f, 3303); Drift(new(33.8f, -34), new(33.8f, 27), new(-1, 0), 1.1f, 4, 3306); Drift(new(-33.8f, -34), new(-33.8f, 9), new(1, 0), 1.0f, 3.6f, 3309); Drift(new(-13.8f, -40), new(-13.8f, 1), new(-1, 0), .8f, 2.8f, 3312); Drift(new(9, 1.9f), new(21, 1.9f), new(0, 1), .55f, 2.0f, 3315); Drift(new(-9.5f, 1.9f), new(-.4f, 1.9f), new(0, 1), .35f, 1.4f, 3318); Drift(new(21.8f, 1), new(21.8f, -40), new(1, 0), .9f, 3.4f, 3321);
        court.Sheet(46, 26, (u, v) => { float x = float.Lerp(-51.5f, -34.6f, u), z = (v - .5f) * 6.0f, rim = Smooth(0, .10f, Min(u, 1 - u)) * Smooth(0, .16f, Min(v, 1 - v)); return new(x, Dam(x) + (.10f + .10f * Smooth(.9f, 2.2f, Abs(z)) + .05f * Maker.Wave(x * .6f, z * .8f, 3324)) * rim - .16f * (1 - rim) * Smooth(.02f, 0, Min(v, 1 - v)), GateAt.Y + z); });
        var v = new List<Vertex>(); var f = new List<uint>(); Flat_(v, f, -34.4f, 34.4f, -42, 34.4f, Court + .045f, (x, z) => { float d = -Outside(x, z) - 1.8f; d = Min(d, Max(0, Box_(x, z, -13, 21, -41, 1.6f))); return Min(12, 1.2f * d); });
        var fc = f; var vc = v; v = []; f = []; Flat_(v, f, -51, -34.6f, -44, GateAt.Y - 3, Water + .05f, (x, z) => Max(0, -Moat(x, z))); Flat_(v, f, -51, -34.6f, GateAt.Y + 3, 51, Water + .05f, (x, z) => Max(0, -Moat(x, z))); Flat_(v, f, -34.6f, 41, South - .6f, 51, Water + .05f, (x, z) => Max(0, -Moat(x, z)));
        return (keep.Done(.45f), ring.Done(.45f), men.Done(.7f), court.Done(.5f), new([.. vc], [.. fc]) { Shading = Black.Value }, new([.. v], [.. f]) { Shading = Black.Value });
    });
    public static IEnumerable<Action> Parts()
    {
        yield return () => _ = Made.Value; foreach (var h in (House[])[Keep_, .. Ring_, Ice_, Surge, .. Armies, Spent_]) { var house = h; yield return () => { while (house.Ahead()) { } }; } yield return () => { foreach (var h in (House[])[Shaft, Pike_, Blade_, Block_, Leaves, Seam, .. HallParts, Wake, Mat, Basket, Fire_, Over, Flight, Torch]) while (h.Ahead()) { } };
        foreach (var part in Folk.People.Ahead([.. Names.Select(n => (n, Folk.Likeness.Kind.Out, false))])) yield return part;
    }
    private static readonly House[] Armies = [Army(0), Army(1), Army(2), Army(3)];

    // ---------------------------------------------------------------- the picture

    private static readonly PuffField Puffs = new(420, new PuffStyle { Erosion = .5f, Translucency = .85f, Billows = 1.5f, Strokes = 1 }); private static ParticleEmitter[]? _fire; private static readonly Folk.Likeness?[] _faces = new Folk.Likeness?[3];
    private static Matrix4x4 Along(Vector3 at, Vector3 way) { var side = Vector3.Normalize(Vector3.Cross(Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.UnitY, way)); var up = Vector3.Cross(way, side); return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, at.X, at.Y, at.Z, 1); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!There(w)) return; float away = Vector3.Distance(canvas.Eye, Middle); if (away > 1300) return; _ = Of(w); DrawHall(canvas, w); if (Within(canvas.Eye) && !Open(w)) { Keep_.Draw(canvas, Matrix4x4.CreateTranslation(KeepHeart) * Matrix4x4.CreateTranslation(Middle), RenderPass.Shadow); return; } var here = Matrix4x4.CreateTranslation(Middle); var n = Of(w); bool thawed = Thawed(w);
        Keep_.Draw(canvas, Matrix4x4.CreateTranslation(KeepHeart) * here); for (int k = 0; k < 4; k++) Ring_[k].Draw(canvas, Matrix4x4.CreateTranslation(Sides[k]) * here); if (away > 700) return; var (keep, ring, men, court, floor, moat) = Made.Value;
        void Lay(Mesh mesh, Vector3 heart, string id, float round) { if (canvas.Sees(Middle + heart, round, 700)) canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(heart) * here, Vector4.One)]) { StaticTransforms = true, Id = "pass-castle-" + id, Passes = RenderPass.Color, Layers = Shades.Fine }); }
        Lay(keep, KeepHeart, "keep-snow", 40); Lay(ring, RingHeart, "ring-snow", 56); if (away > 420) return; Lay(court, default, "court-snow", 60);
        if (canvas.Sees(Middle, 70, 420)) { if (!thawed) canvas.Scene.Batches.Add(new(floor, [new(here, default)]) { StaticTransforms = true, Id = "pass-castle-floor", Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(moat, [new(here, default)]) { StaticTransforms = true, Id = "pass-castle-moat", Passes = RenderPass.Color }); }
        if (!thawed) Ice_.Draw(canvas, Matrix4x4.CreateTranslation(RingHeart) * here); if (away > 190) return; var army = Matrix4x4.CreateTranslation(ArmyHeart) * here; Spent_.Draw(canvas, army); if (!Open(w)) Leaves.Draw(canvas, Matrix4x4.CreateTranslation(KeepAt.X, Court + Rise, -.05f) * here); if (!thawed && !Open(w)) Seam.Draw(canvas, Matrix4x4.CreateTranslation(KeepAt.X, Court + Rise, -.05f) * here);
        // One window at the top has light. Somebody up there has not blown out his lamp for a long time.
        canvas.Lights.Add(LocalLight.Point(At(KeepAt.X - 5.2f, Court + Rise + 28.4f, KeepAt.Y + 1.0f), new Vector3(1, .55f, .22f) * 1.4f, 7, false));
        DrawFires(canvas, w, thawed, here); if (thawed) { Later(canvas, w, n); return; }
        for (int k = 0; k < 4; k++) Armies[k].Draw(canvas, Matrix4x4.CreateTranslation(Troops[k]) * here); Surge.Draw(canvas, army); Lay(men, ArmyHeart, "men-snow", 26);
        // Three of them have a face of their own. One will see it again.
        for (int i = 0; i < 3; i++)
        {
            var skull = Skull(Men[i]) * Stand(Men[i]) * here; if (Vector3.Distance(canvas.Eye, skull.Translation) > 22 || !Folk.Likeness.Here(Names[i])) continue; var face = _faces[i] ??= new(Names[i]); face["browInnerUp"] = i == Boy ? .9f : .2f; face["jawOpen"] = i switch { Leader => .55f, Boy => .30f, _ => .12f }; face["browDownLeft"] = face["browDownRight"] = i == Boy ? 0 : .8f; face["eyeWideLeft"] = face["eyeWideRight"] = i == Spearman ? 0 : .8f; face["mouthStretchLeft"] = face["mouthStretchRight"] = .45f; face.Gaze = i == Leader ? new(.12f, .22f) : new(0, 0); face.Turn = default; face.Alone(canvas, Matrix4x4.CreateTranslation(0, -1.40f, -.015f) * skull);
        }
        // What hangs in the air, or lies where one has put it.
        var arrow = Is(w, "arrow") ? Along(new(Men[0].X + 1.1f, Court + .06f, Men[0].Z + 1.0f), Vector3.Normalize(new Vector3(.8f, .02f, .5f))) : Along(Nock, ArrowWay); Shaft.Draw(canvas, arrow * here);
        float slip = Is(w, "spear") ? n.Slip < 0 ? 1 : Easing.Smooth(n.Slip) : 0; Vector3 lies = new(Men[1].X - 1.5f, Court + .07f, Men[1].Z + 1.25f), lay = Vector3.Normalize(new Vector3(.93f, 0, .36f)); Pike_.Draw(canvas, Along(Vector3.Lerp(SpearEnd, lies, slip) + new Vector3(0, .25f * Sin(slip * PI), 0), Vector3.Normalize(Vector3.Lerp(SpearWay, lay, slip))) * here, moves: slip is > 0 and < 1);
        Blade_.Draw(canvas, (Is(w, "knife") ? Along(new(Men[2].X + .4f, Court + .06f, Men[2].Z + 1.0f), Vector3.UnitX) : Along(Knife, Vector3.Normalize(Vector3.TransformNormal(new(.2f, .9f, .35f), Stand(Men[Boy]))))) * here); float drop = Is(w, "stone") ? n.Drop < 0 ? 1 : n.Drop : 0; var stone = Vector3.Lerp(StoneAt, StoneLies, drop) with { Y = float.Lerp(StoneAt.Y, StoneLies.Y, drop * drop) }; Block_.Draw(canvas, Matrix4x4.CreateRotationZ(1.3f * drop) * Matrix4x4.CreateTranslation(stone) * here, moves: drop is > 0 and < 1);
        // The breath of all of them.
        float age = (w.Tick - n.Breath + canvas.Blend) / 60; if (age is < 0 or > 5.5f) return; Puffs.Clear(); for (int i = 0; i < Men.Length; i++)
        {
            var man = Men[i]; var p = Poses[man.Pose]; var up = Vector3.Normalize(new Vector3(p.Lean.X, 1, p.Lean.Y)); var mouth = Middle + World(man, new Vector3(0, p.Hip, 0) + up * .62f + new Vector3(0, 0, .16f)); if (Vector3.Distance(mouth, canvas.Eye) > 45) continue; var out_ = Vector3.TransformNormal(new(0, .05f, 1), Stand(man)); if (man.Pose == 11) out_ = Vector3.UnitY; float own = age - .25f * Dice(i, 72);
            for (int k = 0; k < 9; k++) { float q = (own - k * .11f) / 3.9f; if (q is <= 0 or >= 1) continue; float a = Dice(i * 9 + k, 73) - .5f; float go = 1 - Exp(-q * 3.2f); Puffs.Add(new Puff(mouth + out_ * (.06f + .62f * go) + new Vector3(a * .22f * go, .30f * q * q + .10f * (Dice(i * 9 + k, 74) - .5f) * go, (Dice(i * 9 + k, 75) - .5f) * .22f * go), .07f + .30f * go, new(.72f, .77f, .84f), .20f * Easing.Smooth(Min(1, q * 7)) * Easing.Smooth((1 - q) * 1.3f), a + .5f, 0, .2f + .6f * q, canvas.Time - own, .35f)); }
        }
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
    }

    /// <summary>The morning after. Whoever is left sits at one fire.</summary>
    private static void Later(Canvas canvas, ProjectGame w, Now n)
    {
        var fire = At(Camp.X, Court, Camp.Y); Wake.Draw(canvas, Matrix4x4.CreateTranslation(fire)); float t = canvas.Time; foreach (var one in _fire ??= [new(EffectLibrary.Flames(.55f), 3211, fire + new Vector3(0, .12f, 0), 0), new(EffectLibrary.Embers(.35f), 3212, fire + new Vector3(0, .2f, 0), 0), new(EffectLibrary.Smoke(.40f, .6f).Layers[0].Effect, 3213, fire + new Vector3(0, .9f, 0), 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
        canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.03f * Sin(t * 7), .55f, .03f * Cos(t * 5)), new Vector3(1, .42f, .13f) * 1.1f * (1 + .10f * Sin(t * 8.3f) + .08f * Sin(t * 21.7f)), 12, true) with { Scatter = .3f });
        for (int i = 0; i < 4; i++)
        {
            if (Gone(w, i)) continue; if (!Lives(w, i)) { var m = Mat_(i); Mat.Draw(canvas, Matrix4x4.CreateRotationY(.08f * Sin(i * 3)) * Matrix4x4.CreateTranslation(At(m.X, Court, m.Y)), copy: i); continue; }
            var (at, ahead) = Place_(i); var feet = At(at.X, Court + .40f, at.Y); if (!canvas.Sees(feet, 2.5f, 90)) continue; string? says = w.VoiceTicks > 0 && w.Voice == n.Text && Speaks(n.Text, i) ? n.Text : null; bool near = Vector3.Distance(canvas.Eye, feet) < 3.2f;
            Folk.People.Draw(canvas, new(Names[i], feet, ahead, says != null || near ? canvas.Eye : i == Boy && Lives(w, Spearman) ? At(Place_(Spearman).At.X, Court + 1.1f, Place_(Spearman).At.Y) : fire + new Vector3(0, .5f, 0), true, says, (w.Tick - n.Since) / 60f, .08f, Holds: true));
        }
    }
    private static bool Speaks(string text, int who) => text.Contains("captain", StringComparison.Ordinal) || text.Contains("We go home", StringComparison.Ordinal) ? who == Leader : text.Contains("the boy.", StringComparison.Ordinal) || text.Contains("“I thought that he had a spear", StringComparison.Ordinal) ? who == Boy : text.Contains("carry them out", StringComparison.Ordinal) || text.Contains("looked up for me", StringComparison.Ordinal) ? who == Carrier : who == Spearman;
}
