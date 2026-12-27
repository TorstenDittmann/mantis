using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using static MantisProject.Exact;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The hut on the mountain becomes yours, after the stroke for this year is cut. One climbs up to the three holes in its roof, splits wood and lights the hearth, and breaks open what the teacher has shut away.
/// Nothing of it is a menu: what is broken is seen, and each step is done where it is. Facts: "own.straw" (paid, there), "own.roof" (0 to 12, four for each hole), "own.log", "own.wood" (0 to 3, in), "own.hearth"
/// (laid, 1, 2, spark, lit), "own.post" (in), "own.alcove" (0 to 6), "own.paper" and "own.seed" (bought), "own.door" (0 to 8, four for each leaf), "own.garden" (0 to 7), "own.sown" (the day), "own.days" (nights since the stroke), "own.tied.0" to "own.tied.2" (the day on which a hole was shut), "own.met.carpenter", "own.met.oyuki" and "own.met.kichi" (who has been here), "own.cloth" (from Oyuki), "own.step" (what lies before the door), "own.has.HUNT" (what stands in the alcove), "own.rung" (the day on which somebody answered the bell), "own.rested", "own.hoops", "own.plank" and "own.cotton" (bought), "own.bath" (0 to 7), "own.bucket" (full), "own.heated" and "own.bathed" (the day), "own.rack" (0 to 5), "own.strokes", "own.honed" (the day), "own.den" (0 to 3), "own.dogslept" (the day), and "own.done" when nothing is left to do.
/// </summary>
internal static class Own
{
    private const float X = Mountain.Hermit.X, Z = Mountain.Hermit.Z, F = Mountain.Hermit.F, Out = .84f; private static Homestead Home => Mountain.Hermit.Home; private static Vector3 Fire => Mountain.Hermit.Fire;
    public const int Price = 30;
    private static readonly Vector2 Block = new(-3.62f, Z + .62f); private static readonly Vector3 Bed = new(-X + .40f, F + .5f, .98f), StepAt = new(.34f, .24f, Z + Out + .24f);

    private sealed class Now { public int Up = -1, Went, Since = 99, Split = -999, Slept = -1, Blown = -999, Struck = -999, Fell = -999, Board = -1, Mends, Laid = -999, Pulled = -999, Comes = -1, Soak = -1, Den = -1, Does = -999, Planes = -999, Hones = -999, Rang = -999, Heard = -1, Unheard = -1, Said, SaidAt = 999; public string Guest = "", Says = ""; public float Hour = float.NaN; public string Who = ""; public Vector3 From, Stood; public float Walked; public bool Down; public float Tilt = float.NaN; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    public static int Roof(ProjectGame w) => int.TryParse(w.Fact("own.roof"), out int n) ? n : 0; private static int Wood(ProjectGame w) => w.Fact("own.wood") == "in" ? 3 : int.TryParse(w.Fact("own.wood"), out int n) ? n : 0; private static int Alcove(ProjectGame w) => int.TryParse(w.Fact("own.alcove"), out int n) ? n : 0;
    public static bool Tight(ProjectGame w) => Roof(w) >= 12; public static bool Burns(ProjectGame w) => w.Fact("own.hearth") == "lit";
    private static int Number(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0; private static int Door(ProjectGame w) => Number(w, "own.door"); private static int Garden(ProjectGame w) => Number(w, "own.garden"); private static int Days(ProjectGame w) => Number(w, "own.days");
    private static int Bath(ProjectGame w) => Number(w, "own.bath"); private static int Rack(ProjectGame w) => Number(w, "own.rack"); private static int Den(ProjectGame w) => Number(w, "own.den"); private static bool Today(ProjectGame w, string fact) => w.Fact(fact) == Days(w).ToString();
    /// <summary>What it gives one, until the next night: breath from the bath, an edge from the stone, and a dog that has slept well smells further.</summary>
    public static bool Bathed(ProjectGame w) => Today(w, "own.bathed"); public static bool Honed(ProjectGame w) => Today(w, "own.honed"); public static bool Rested(ProjectGame w) => w.Fact("own.dogslept") != "" && Days(w) - Number(w, "own.dogslept") <= 1;
    /// <summary>Whether there is paper in a leaf of the door that a lamp can shine on.</summary>
    public static bool Papered(ProjectGame w, int leaf) => OwnDoor.Papered(Door(w), leaf);
    /// <summary>It is yours from the stroke on. Until then one is a guest.</summary>
    public static bool Yours(ProjectGame w) => w.Fact("hermit.stroke") != "";
    private static float Low(float x, float z) => Mountain.Hermit.Low(x, z);
    private static Vector3 On(Vector3 p) => Home.On(p.X, p.Y, p.Z);

    // ---------------------------------------------------------------- the ladder

    // Up the ladder to the eave, and from there over the straw to one of the holes. Lying there, the eyes are an arm away from it.
    private const int Climbs = 96, Crosses = 58; private const float Lying = .58f;
    private static Vector3 Eyes(int leg) => leg switch { 0 => OwnRoof.Foot + new Vector3(0, 1.62f, .30f), 1 => OwnRoof.Head + new Vector3(0, .92f, .52f), _ => OwnRoof.Eyes(leg - 2) };
    private static void Climb(ProjectGame w, Now n)
    {
        var h = w.Hunter; if (n.Up < 0) return; n.Since++; h.Seated = true; h.Low = Lying; h.FeetBefore = h.Feet;
        if (w.Rival != null) { Leave(w, n); return; }
        if (n.Went > 0)
        {
            // Each rung is one step, and between two of them the body hangs a little lower.
            int all = n.Up == 0 || n.Down && n.Up == 1 ? Climbs : Crosses, went = all - --n.Went; float t = went / (float)all, s = t * t * (3 - 2 * t), rung = Sin(t * MathF.PI * 2 * (all / 20f)); var to = n.Down ? Eyes(n.Up - 1 is 0 ? 0 : 1) : Eyes(n.Up + 1 >= 2 ? 2 + Hole(w) : 1);
            h.Feet = On(Mix(n.From, to, s) + new Vector3(.018f * rung, -.030f * MathF.Abs(rung), 0)) - new Vector3(0, Lying, 0); if (went % 20 == 8) w.Cue("wood", h.Feet, .35f); if (n.Up >= 1 && went % 20 == 14) w.Cue("straw", h.Feet, .4f);
            var look = On(n.Down ? Eyes(0) + new Vector3(0, -.9f, -1) : OwnRoof.Middle(Hole(w))) - h.Eyes; double yaw = Math.Atan2(-look.X, -look.Z), pitch = Math.Atan2(look.Y, Length(Flat(look))), turn = yaw - h.Yaw; while (turn > Math.PI) turn -= 2 * Math.PI; while (turn < -Math.PI) turn += 2 * Math.PI; h.Yaw += turn * .06; h.Pitch += (pitch - h.Pitch) * .06;
            if (n.Went > 0) return; n.From = to;
            if (!n.Down) { n.Up++; if (n.Up == 1) n.Went = Crosses; else n.Since = 0; } else { n.Up--; if (n.Up == 1) n.Went = Climbs; else Leave(w, n); } return;
        }
        if (h.Wants && n.Since > 30 || Tight(w) && n.Since > 200) { n.Down = true; n.Went = Crosses; n.Up = 2; }
    }
    private static float Sin(float a) => SinCos(a).Sin;
    private static int Hole(ProjectGame w) => Math.Min(2, Roof(w) / 4);
    private static void Leave(ProjectGame w, Now n) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Ground.On(On(OwnRoof.Foot + new Vector3(0, 0, .55f))); n.Up = -1; n.Went = 0; n.Down = false; }

    // ---------------------------------------------------------------- each tick

    public static void Step(ProjectGame w)
    {
        var h = w.Hunter; float far = Far(h.Feet, Home.At); var n = Of(w); if (!float.IsNaN(n.Tilt) && w.Tick < 40) h.Pitch = h.PitchBefore = n.Tilt;
        // Whoever has slept a whole night under a tight roof gets up once more in a fight, and only once.
        if (w.Fact("own.rested") != "" && w.Rival != null && h.Health is > 0 and < 38 && h.Act != Act.Down) { w.Facts.Remove("own.rested"); n.Mends = 170; w.Cue("breath-let", h.Eyes, .8f); w.Tell("You have slept a whole night.", 220); }
        if (n.Mends > 0) { n.Mends--; if (h.Act != Act.Down && h.Health > 0) h.Health = MathF.Min(100, h.Health + .2f); }
        // The nights are counted from the stroke on, wherever one sleeps. Straw goes grey by them, and seed comes up.
        if (Yours(w)) { if (!float.IsNaN(n.Hour) && w.Hour < n.Hour - 6) w.Facts["own.days"] = (Days(w) + 1).ToString(); n.Hour = w.Hour; if (far is > 60 and < 9999 && w.Fact("own.torn") == "" && Door(w) == 0 && w.Tick % 60 == 0) w.Facts["own.torn"] = "1"; }
        // Somebody throws a stone on the roof, and it rolls down over the straw. That is the answer to the bell.
        if (n.Unheard > 0 && --n.Unheard == 0) w.Tell("You wait for the stone. Nobody throws one.", 300);
        if (n.Heard > 0) { n.Heard--; var ridge = On(new(-.4f, OwnRoof.Head.Y + 1.0f, .5f)); if (n.Heard == 90) { w.Cue("stone", ridge, .9f); w.Cue("thud", ridge, .5f); } if (n.Heard is 70 or 58) w.Cue("straw", ridge, .4f); if (n.Heard == 40) { w.Cue("stone-lands", On(new(.6f, .1f, Z + 1.4f)), .6f); w.Tell("Something has thrown a stone on your roof. It has heard you.", 280); } }
        if (w.Fact("own.straw") == "paid" && far > 120) w.Facts["own.straw"] = "there"; Hosts(w, n, far); if (far > 160) return;
        Climb(w, n); Sleeps(w, n); Soaks(w, n); Beds(w, n, far); Passes(w, n, far); n.Since = Math.Min(n.Since + (n.Up < 0 ? 1 : 0), 9999);
        // One blow of the sword for each log, as one would cut a neck: that is what a hunter can do.
        if (w.Fact("own.log") != "" && h.Act == Act.Cut && h.Ticks == 3) { var log = On(new(Block.X, Low(Block.X, Block.Y) + .62f, Block.Y)); var to = log - h.Eyes; if (Length(Flat(to)) < 2.0f && Dot(Unit(Flat(to)), h.Ahead) > .86f) { w.Facts.Remove("own.log"); w.Facts["own.wood"] = (Wood(w) + 1).ToString(); n.Split = w.Tick; w.Cue("break", log, .8f); w.Cue("block", log, .7f); w.Cue("splinters", log, .6f); h.Shake = .35f; } }
        // The water comes through the straw as long as one lets it, in the rain faster.
        if (far < 16) for (int i = 0; i < 3; i++) if (Drops(w, i) is > 0 and var each && (w.Tick + i * 37) % each == Falls(i)) w.Cue("drip", On(Lands(i)), .55f);
        if (Burns(w) && far < 14 && w.Tick % 97 == 0) w.Cue("kindle", On(Fire), .18f);
    }
    private static bool Hot(ProjectGame w) => Bath(w) >= OwnBath.Steps && Today(w, "own.heated");
    /// <summary>One sits in the hot water up to the neck and looks down the road, as long as one likes. The hour goes on, and it does not hurry.</summary>
    private static void Soaks(ProjectGame w, Now n)
    {
        var h = w.Hunter; if (w.Fact("own.bucket") != "") { n.Walked += Length(Flat(h.Feet - h.FeetBefore)); if (h.Act is Act.Cut or Act.Thrown || Far(h.Feet, Home.At) > 26) { w.Facts.Remove("own.bucket"); w.Cue("splash", h.Feet, .6f); w.Cue("wood", h.Feet, .5f); } }
        if (w.Tick % 60 == 0 && w.Fact("own.done") == "" && Tight(w) && Burns(w) && Door(w) >= OwnDoor.Steps && Garden(w) >= OwnGarden.Steps && Alcove(w) >= 6 && Bath(w) >= OwnBath.Steps && Den(w) >= OwnRack.Bed && Rack(w) >= OwnRack.Steps) w.Facts["own.done"] = "1";
        if (n.Soak < 0) return; n.Soak++; h.Seated = true; h.Low = .58f; h.FeetBefore = h.Feet = On(OwnBath.Middle + new Vector3(.05f, OwnBath.Stands + OwnBath.High - .44f, .14f));
        if (n.Soak == 1) { var look = Home.On(3.5f, 0, 16) - h.Feet; h.Yaw = h.YawBefore = Math.Atan2(-look.X, -look.Z); h.Pitch = h.PitchBefore = -.04; n.Does = w.Tick; w.Cue("splash", h.Feet, .7f); w.Cue("pour", h.Feet, .6f); }
        w.Hour += .00045f; if (n.Soak % 6 == 0 && h.Health is > 0 and < 100) h.Health = MathF.Min(100, h.Health + .5f); if (n.Soak % 260 == 200) w.Cue("drip", h.Eyes, .3f); if (n.Soak == 90) w.Cue("breath-let", h.Eyes, .7f);
        if (n.Soak == 300) { w.Facts["own.bathed"] = Days(w).ToString(); w.Tell("The breath goes slower, and deeper.", 260); }
        if (!(n.Soak > 45 && h.Wants) && w.Rival == null) return; n.Soak = -1; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Ground.On(On(OwnBath.Middle + new Vector3(.62f, 0, .92f))); w.Cue("splash", h.Feet, .7f);
    }
    /// <summary>The dog looks at its new place, turns round three times, and lies down. From then on it goes there by itself when one is at home.</summary>
    private static void Beds(ProjectGame w, Now n, float far)
    {
        var d = w.Dog; if (Den(w) < OwnRack.Bed) return; var lair = Ground.On(On(OwnRack.Lair)); var road = Home.On(1, 0, 12);
        if (n.Den < 0) { if (far < 10 && w.Tick % 30 == 0 && w.Chapter == Chapter.Free && w.Rival == null && w.Running == null && d.Goes == null && d.Lent == null && d.Mood is Hounds.Dogs.Heel or Hounds.Dogs.Sit) { n.Den = 0; d.Lies = false; d.Visit(lair, road); } return; }
        if (far > 15 || w.Rival != null || w.Running != null) { n.Den = -1; if (d.Goes is { } at && Far(at, lair) < .3f) { d.Lies = false; d.Leave(); } return; }
        if (!d.Visits || n.Den > Turns) return; n.Den++; if (n.Den % 12 == 5 && n.Den < Turns) w.Cue("straw", lair, .3f); if (n.Den < Turns) { var (s, c) = SinCos(n.Den / (float)Turns * 3 * MathF.Tau); d.Visit(lair, lair + new Vector3(s, 0, c) * 3); } else if (n.Den == Turns) { d.Lies = true; d.Visit(lair, road); w.Cue("sniff", lair, .5f); }
    }
    private const int Turns = 330;
    /// <summary>When there is paper in the door, one sees by night who comes: a light goes by outside, and before it a shadow, that bends down and lays something on the step. Whoever opens too early finds nobody.</summary>
    private static void Passes(ProjectGame w, Now n, float far)
    {
        var me = Local(w.Hunter.Feet); bool inside = MathF.Abs(me.X) < X && MathF.Abs(me.Z) < Z, night = w.Hour is > 20.3f or < 4;
        if (n.Comes < 0)
        {
            if (!inside || !night || Tale.Eve.Cut(w) && w.Fact("parade.end") == "" || Door(w) < OwnDoor.Steps || n.Slept >= 0 || w.Rival != null || w.Running != null || w.Tick % 60 != 0 || w.Fact("own.step") != "" || w.Fact("own.came") == Days(w).ToString() || OwnAlcove.Next(w) is not { } next) return;
            (n.Comes, n.Who) = (-180, next); w.Facts["own.came"] = Days(w).ToString(); n.Comes = 0; return;
        }
        int t = ++n.Comes; var at = On(OwnDoor.Stands(t)); if (t < OwnDoor.Comes && t % 26 == 6 || t > OwnDoor.Rises + 30 && t < OwnDoor.Goes - 60 && t % 26 == 6) w.Cue(n.Who is "ape" or "lord" ? "foot-board" : "foot-small", at, .45f); if (t == OwnDoor.Comes + 20) w.Cue("sniff", On(new(1.0f, F, 1.0f)), .4f);
        if (t == OwnDoor.Lays) { w.Facts["own.step"] = n.Who; w.Cue(n.Who == "ape" ? "bell" : "cloth", On(StepAt), .5f); }
        if (t >= OwnDoor.Goes || !inside && t < OwnDoor.Goes - 60 || w.Rival != null || far > 40) { if (t < OwnDoor.Lays) w.Facts.Remove("own.came"); n.Comes = -1; }
    }
    // ---------------------------------------------------------------- who comes by day

    private const string Carpenter = "kyubei/carpenter", Oyuki = "oyuki", Kichi = "kichi";
    /// <summary>Where each of them stands, and where he looks when nobody is there.</summary>
    private static (Vector3 At, Vector3 To) Stays(string who) { var (at, to) = who switch { Carpenter => (new Vector2(OwnRoof.Foot.X + .78f, OwnRoof.Foot.Z + .30f), new Vector2(OwnRoof.Foot.X, OwnRoof.Foot.Z - .8f)), Oyuki => (new(-.55f, Z + 2.55f), new(0, Z)), _ => (new(OwnGarden.Middle.X + .2f, OwnGarden.Middle.Z + 1.62f), new(OwnGarden.Middle.X, OwnGarden.Middle.Z)) }; return (Ground.On(Home.On(at.X, 0, at.Y)), Home.On(to.X, 0, to.Y)); }
    /// <summary>Who has a reason to come now. Each comes once, for something, and nobody comes for the hunter.</summary>
    private static string? Calls(ProjectGame w)
    {
        if (!Yours(w) || w.Fact("hermit.last") != "" || Tale.Eve.Called(w)) return null; int roof = Roof(w), garden = Garden(w);
        if (w.Fact("own.met.carpenter") == "" && w.Fact("own.straw") == "there" && roof == 0 && w.Hour is > 6.5f and < 18) return Carpenter; if (w.Hour is < 8 or > 17) return null;
        if (w.Fact("own.met.oyuki") == "" && Burns(w) && Alcove(w) < 4 && (w.Fact("oyuki.home") is not ("" or "den" or "street") || w.Fact("hunt.wake") == "none")) return Oyuki;
        return w.Fact("own.met.kichi") == "" && garden >= OwnGarden.Steps && Days(w) - Number(w, "own.sown") is 1 or 2 ? Kichi : null;
    }
    /// <summary>They come and go while one is far away. Before one, each says two things, and the carpenter a third when the roof is done.</summary>
    private static void Hosts(ProjectGame w, Now n, float far)
    {
        if (far > 55) { if (w.Tick % 60 == 0 || w.Tick < 40) { if (n.Guest != "" && n.Says != "") w.Facts["own.met." + n.Guest.Split('/')[^1]] = "1"; n.Guest = Calls(w) ?? ""; (n.Said, n.Says) = (0, ""); } return; }
        if (n.Guest == "") return; n.SaidAt++; var at = Stays(n.Guest).At; float near = Far(w.Hunter.Feet, at); int roof = Roof(w); if (w.Rival != null || w.Running != null || w.VoiceTicks > 0 || n.SaidAt < 200) return;
        string? next = n.Guest switch
        {
            Carpenter => n.Said == 0 ? near < 4.5f ? "“Three holes,” says the carpenter. “I had hoped for five.”" : null : n.Said == 1 ? roof % 4 == 2 ? "“Not so tight,” says the carpenter. “Straw wants to breathe.”" : null : n.Said == 2 && roof >= 12 && n.Up < 0 && near < 7 ? "“It will drip in one place,” says the carpenter. “It always does. One puts a bowl there.”" : null,
            Oyuki => n.Said == 0 ? near < 4.5f ? "“It is for a shelf,” says Oyuki. “You have none yet. I know that.”" : null : n.Said == 1 && n.SaidAt > 420 && near < 7 ? "“Does one hear them from here?” asks Oyuki." : null,
            _ => n.Said == 0 ? near < 4.5f ? "“It has grown by a thumb,” says Kichi. “By mine. By yours it has not grown.”" : null : n.Said == 1 && n.SaidAt > 560 && near < 9 ? "“Who lived here before?” asks Kichi. “They were taller than you.”" : null,
        };
        if (next == null) return; n.Said++; (n.Says, n.SaidAt) = (next, 0); w.Speak(next, 280); if (n.Guest == Oyuki && n.Said == 1) { w.Facts["own.cloth"] = "1"; w.Cue("cloth", at, .5f); }
    }
    private static void Guests(Canvas canvas, ProjectGame w, Now n)
    {
        if (n.Guest == "") return; var (at, to) = Stays(n.Guest); if (Vector3.Distance(canvas.Eye, at) > 70) return; bool speaks = n.Says != "" && w.VoiceTicks > 0 && w.Voice == n.Says, sees = Vector3.Distance(canvas.Eye, at) < 6; var ahead = Vector3.Normalize((to - at) with { Y = 0 });
        // Whoever speaks turns half round to the one who listens. After her question Oyuki does not: she looks down the road.
        bool away = n.Guest == Oyuki && n.Said >= 2; if (away) ahead = Vector3.Normalize((Home.On(2.5f, 0, 16) - at) with { Y = 0 }); else if (sees && n.Up < 0) ahead = Vector3.Normalize(ahead + 1.1f * Vector3.Normalize((canvas.Eye - at) with { Y = 0 }));
        var look = away ? (Vector3?)null : sees || n.Up >= 0 ? canvas.Eye : n.Guest == Carpenter ? On(OwnRoof.Middle(Hole(w))) : null; Folk.People.Draw(canvas, new(n.Guest, at, ahead, look, Says: speaks ? n.Says : null, Since: n.SaidAt / 60f, Bow: n.Guest == Kichi && !sees ? .55f : 0, Holds: n.Guest == Oyuki && n.Said == 0, Idles: false));
    }
    /// <summary>How many ticks lie between two drops, or zero. The last place always drips: it is in the nature of roofs, says the carpenter.</summary>
    private static int Drops(ProjectGame w, int i) { bool rain = Skies.Air.Over(w, Home.At).Rain > .1f; return Roof(w) >= i * 4 + 2 ? i == 0 && rain ? 260 : 0 : rain ? 34 + 9 * i : 150 + 41 * i; }
    /// <summary>How hard it rains over the hut, from 0 to 1: every afternoon the cloud of the mountain comes down as far as here. Not on the last evening.</summary>
    public static float Rains(ProjectGame w, Vector3 at) => !Yours(w) || w.Fact("hermit.last") != "" || Tale.Eve.Called(w) || Far(at, Home.At) > 170 ? 0 : Smooth(170, 70, Far(at, Home.At)) * Smooth(15.4f, 16.0f, w.Hour) * Smooth(18.6f, 17.9f, w.Hour);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static int Falls(int i) => (int)(60 * MathF.Sqrt(2 * (OwnRoof.Beneath(i).Y - F) / 9.8f)); private static Vector3 Lands(int i) => OwnRoof.Beneath(i) with { Y = i == 2 ? F + .05f : F + .06f };

    // ---------------------------------------------------------------- sleep

    private const int Closes = 90, Dark = 70, Opens = 130;
    private static void Sleeps(ProjectGame w, Now n)
    {
        if (n.Slept < 0) return; var h = w.Hunter; h.Seated = true; h.Low = .34f; h.FeetBefore = h.Feet = On(new(-X + .52f, F + .02f, .70f)); n.Slept++;
        if (n.Slept == 1) { n.Stood = h.Feet; var look = On(Fire) - h.Feet; h.Yaw = h.YawBefore = Math.Atan2(-look.X, -look.Z); h.Pitch = h.PitchBefore = .10; w.Cue("cloth", h.Feet, .5f); }
        if (n.Slept == Closes + Dark / 2)
        {
            bool night = w.Hour is > 17.5f or < 5; w.Hour = night ? Tight(w) ? 6.4f : 4.6f : 18.2f; h.Health = Tight(w) ? 100 : MathF.Max(h.Health, 70); w.Facts["slept"] = "1"; if (Tight(w)) w.Facts["own.rested"] = "1"; if (Den(w) >= OwnRack.Bed) w.Facts["own.dogslept"] = Days(w).ToString();
            // One of those whom one has let go comes by in each night. Nobody is seen.
            if (night && w.Fact("own.step") == "" && OwnAlcove.Next(w) is { } next) { w.Facts["own.step"] = next; w.Cue("foot-small", On(StepAt), .35f); }
        }
        if (n.Slept == Closes + Dark + 40 && !Tight(w)) { w.Cue("drip", h.Eyes, .8f); w.Tell("A drop falls on your forehead. Then another one.", 260); }
        if (n.Slept < Closes + Dark + Opens && !(n.Slept > Closes + Dark + 50 && h.Wants)) return; n.Slept = -1; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = On(new(-X + 1.05f, F, .75f));
    }
    public static float Lid(ProjectGame w, float blend) { int t = Of(w).Slept; if (t < 0) return 0; float s = t - 1 + blend; s = s < Closes ? (s - 30) / (Closes - 30) : s < Closes + Dark ? 1 : 1 - (s - Closes - Dark) / 60; s = Math.Clamp(s, 0, 1); return s * s * (3 - 2 * s); }

    // ---------------------------------------------------------------- what the hands do

    /// <summary>Before the board in Momiji lean the bundles of the carpenter, and a slip with the price.</summary>
    internal static readonly Lazy<Vector3> Offered = new(() => Tale.Wake.On(17.4f, 4.7f));
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Yours(w)) yield break; var me = w.Hunter.Feet; var n = Of(w);
        if (w.Fact("own.straw") == "" && Far(me, Offered.Value) < 6 && w.Running is not Tale.Wake) yield return new("own.order", Offered.Value + new Vector3(0, .95f, 0), Tale.Town.Mon(w) >= Price ? "Straw for your roof, thirty mon" : "Straw for a roof costs thirty mon", g => { if (Tale.Town.Mon(g) < Price) { g.Cue("straw", Offered.Value, .5f); return; } Tale.Town.Pay(g, -Price); g.Facts["own.straw"] = "paid"; g.Cue("straw", Offered.Value, .9f); g.Tell("On the slip stands: the ladder is lent.", 260); }) { Reach = 2.4f };
        if (Door(w) == 0 && w.Fact("own.paper") == "" && Far(me, Paper.Value) < 6 && w.Running is not Tale.Wake) yield return new("own.paper", Paper.Value + new Vector3(0, .6f, 0), Tale.Town.Mon(w) >= 8 ? "Paper for your door, eight mon" : "Paper for a door costs eight mon", g => Buys(g, "own.paper", 8, Paper.Value, "paper")) { Reach = 2.4f };
        if (Garden(w) < OwnGarden.Steps && w.Fact("own.seed") == "" && Far(me, Seed.Value) < 6 && w.Running is not Tale.Wake) yield return new("own.seed", Seed.Value + new Vector3(0, .45f, 0), Tale.Town.Mon(w) >= 6 ? "Seed for your garden, six mon" : "Seed for a garden costs six mon", g => Buys(g, "own.seed", 6, Seed.Value, "beans")) { Reach = 2.4f };
        if (Bath(w) < 4 && w.Fact("own.hoops") == "" && Far(me, Hoops.Value) < 6 && w.Running is not Tale.Wake) yield return new("own.hoops", Hoops.Value + new Vector3(0, .8f, 0), Tale.Town.Mon(w) >= 24 ? "Three hoops for your bath, twenty-four mon" : "Three hoops cost twenty-four mon", g => Buys(g, "own.hoops", 24, Hoops.Value, "steel")) { Reach = 2.4f };
        if (w.Fact("own.straw") != "" && w.Fact("own.plank") == "" && Far(me, Offered.Value) < 6 && w.Running is not Tale.Wake) yield return new("own.plank", Offered.Value + new Vector3(0, .7f, 0), Tale.Town.Mon(w) >= 18 ? "A board for your wall, eighteen mon" : "A board for a wall costs eighteen mon", g => Buys(g, "own.plank", 18, Offered.Value, "wood")) { Reach = 2.4f };
        if (w.Fact("own.cotton") == "" && Far(me, Cotton.Value) < 6 && w.Running is not Tale.Wake) yield return new("own.cotton", Cotton.Value + new Vector3(0, .5f, 0), Tale.Town.Mon(w) >= 10 ? "Old cotton for the dog, ten mon" : "Old cotton costs ten mon", g => Buys(g, "own.cotton", 10, Cotton.Value, "cloth")) { Reach = 2.4f };
        if (Far(me, Home.At) > 14 || n.Slept >= 0 || n.Soak >= 0) yield break; int roof = Roof(w), wood = Wood(w), alcove = Alcove(w); string hearth = w.Fact("own.hearth");
        if (n.Up >= 0)
        {
            if (n.Up < 2 || n.Went > 0 || n.Since < 34 || roof >= 12) yield break; int hole = roof / 4; var there = On(OwnRoof.Middle(hole));
            yield return new("own.roof", there, (roof % 4) switch { 0 => "Pull out the rotten straw", 1 => "Push in a new bundle", 2 => "Beat it even", _ => "Tie it down" }, g => Works(g, there)) { Reach = 2.6f }; yield break;
        }
        if (roof < 12 && w.Fact("own.straw") == "there" && w.Rival == null) yield return new("own.ladder", On(OwnRoof.Foot + new Vector3(0, 1.35f, -.35f)), "Climb the ladder", g => { var m = Of(g); (m.Up, m.Went, m.Down) = (0, Climbs, false); m.From = Local(g.Hunter.Eyes); g.Cue("wood", g.Hunter.Feet, .4f); }) { Reach = 2.5f };
        if (roof == 0 && w.Fact("own.straw") == "") yield return new("own.look", On(Lands(1) + new Vector3(0, .05f, 0)), "Look up", g => g.Tell("Three holes. In Momiji they sell straw for roofs.", 280)) { Reach = 2.2f };
        // Wood.
        var block = On(new(Block.X, Low(Block.X, Block.Y) + .5f, Block.Y));
        if (wood < 3 && w.Fact("own.log") == "" && w.Tick - n.Split > 50) yield return new("own.log", block, "Set a log on the block", g => { g.Facts["own.log"] = "1"; g.Cue("block", block, .5f); g.Once("One blow of the sword for each", 200); }) { Reach = 2.4f };
        if (wood == 3 && w.Fact("own.wood") != "in" && w.Tick - n.Split > 50) yield return new("own.wood", block with { Y = block.Y - .35f }, "Take the wood", g => { g.Facts["own.wood"] = "in"; g.Cue("wood", block, .7f); }) { Reach = 2.6f };
        if (w.Fact("own.wood") == "in" && !Burns(w)) { var on = On(Fire); yield return new("own.fire", on, hearth switch { "" => "Lay the wood", "spark" => "Blow into it", _ => "Strike the flint" }, g => Lights(g, on)) { Reach = 2.5f }; }
        // In the night in which the sixtieth stroke is cut nobody goes to bed here. They would come past, and one would sleep through it.
        if (Burns(w) && w.Running == null && w.Rival == null && !(Tale.Eve.Cut(w) && w.Fact("parade.end") == "" && w.Hour is (> 17.5f or < 5))) yield return new("own.sleep", On(Bed), w.Hour is > 17.5f or < 5 ? "Sleep" : "Sleep until the evening", g => Of(g).Slept = 0) { Reach = 2.3f };
        // The door.
        int door = Door(w), garden = Garden(w); if (door < OwnDoor.Steps && w.Fact("own.torn") != "")
        {
            var leaf = On(OwnDoor.Middle(door / 4) with { Y = F + .85f }); if (w.Fact("own.paper") != "" || door > 0) yield return new("own.door", leaf, (door % 4) switch { 0 => "Pull off the old paper", 1 => "Brush on the paste", 2 => "Lay on the new sheet", _ => "Spray it with water" }, g => Papers(g, leaf)) { Reach = 3.0f, When = g => g.Tick - Of(g).Laid > 45 };
            else yield return new("own.torn", leaf, "Touch the paper", g => { g.Cue("paper-tears", leaf, .5f); g.Tell("It tears under your finger. The paper maker in Momiji has better paper.", 280); }) { Reach = 2.8f };
        }
        // The garden.
        if (garden < OwnGarden.Steps) { var works = On(OwnGarden.Works(garden)); if (garden < 6 || w.Fact("own.seed") != "") yield return new("own.garden", works, garden < 3 ? "Pull out the weeds" : garden < 6 ? "Draw a ridge" : "Put in the seed", g => Digs(g, works)) { Reach = 3.4f, When = g => g.Tick - Of(g).Pulled > 50 }; else yield return new("own.bare", works, "Look at the ridges", g => g.Tell("Granny Suma has seed.", 240)) { Reach = 3.4f }; }
        else if (Days(w) - Number(w, "own.sown") >= 3 && (w.Fact("own.picked") == "" || Days(w) - Number(w, "own.picked") >= 3)) { var ripe = On(OwnGarden.Works(6) + new Vector3(0, .5f, 0)); yield return new("own.pick", ripe, w.Fact("cucumber") == "" ? "Pick a cucumber" : "Eat a cucumber", g => { g.Facts["own.picked"] = Days(g).ToString(); g.Cue("twig", ripe, .6f); if (g.Fact("cucumber") == "") g.Facts["cucumber"] = "1"; else { g.Hunter.Health = 100; g.Cue("chew", g.Hunter.Eyes, .7f); } }) { Reach = 3.4f }; }
        // The bath.
        int bath = Bath(w); var tub = On(OwnBath.Middle + new Vector3(0, .62f, 0)); bool full = w.Fact("own.bucket") != ""; string? does = bath switch { 0 => "Set up the staves", < 4 => w.Fact("own.hoops") != "" ? "Drive the hoop down" : null, < OwnBath.Steps => full ? "Pour it in" : null, _ => null };
        if (does != null) yield return new("own.bath", tub, does, g => Bathes(g, tub)) { Reach = 2.7f, When = g => g.Tick - Of(g).Does > 45 }; else if (bath is > 0 and < 4) yield return new("own.loose", tub, "Shake the staves", g => { Of(g).Does = g.Tick; g.Cue("wood", tub, .6f); g.Tell("Without hoops it is a fence. The smith in Momiji makes some.", 280); }) { Reach = 2.7f, When = g => g.Tick - Of(g).Does > 45 };
        if (bath is >= 4 and < OwnBath.Steps && !full) { var spring = On(new(X + 1.65f, Low(X + 1.65f, Z + 1.1f) + .4f, Z + 1.1f)); yield return new("own.bucket", spring, "Fill the bucket", g => { g.Facts["own.bucket"] = "full"; Of(g).Walked = 0; g.Cue("pour", spring, .9f); }) { Reach = 2.6f }; }
        if (bath >= OwnBath.Steps && w.Rival == null && w.Running == null) yield return Hot(w) ? new("own.soak", tub, "Get into the bath", g => Of(g).Soak = 0) { Reach = 2.7f } : new("own.heat", tub, "Make a fire in the pipe", g => { g.Facts["own.heated"] = Days(g).ToString(); g.Cue("click", tub, .8f); g.Cue("kindle", tub, .9f); }) { Reach = 2.7f };
        // The place of the dog.
        int den = Den(w); var lair = On(OwnRack.Lair + new Vector3(0, .10f, 0)); if (den < 2 || den == 2 && w.Fact("own.cotton") != "") yield return new("own.den", lair, den switch { 0 => "Scoop out the water", 1 => "Fill it with straw", _ => "Lay the cloth over it" }, g => { int now = Den(g) + 1; g.Facts["own.den"] = now.ToString(); Of(g).Planes = g.Tick; g.Cue(now switch { 1 => "scoop", 2 => "straw", _ => "cloth" }, lair, .9f); }) { Reach = 2.4f, When = g => g.Tick - Of(g).Planes > 45 };
        else if (den == 2) yield return new("own.pricks", lair, "Lay your hand on the straw", g => { g.Cue("straw", lair, .5f); g.Tell("It pricks. The dyer in Momiji gives away old cotton, almost.", 280); }) { Reach = 2.4f };
        // The board for the wall.
        int rack = Rack(w); var wallAt = On(OwnRack.Wall); if (w.Fact("own.plank") == "") yield return new("own.hooks", wallAt, "Look at the two holes in the wall", g => { g.Cue("rub", wallAt, .3f); g.Tell("A board has hung here. The carpenter in Momiji has boards.", 280); }) { Reach = 2.2f };
        else if (rack < 4) { var bench = On(OwnRack.Bench); yield return new("own.rack", bench, rack switch { 0 => "Plane the board", 1 => "Plane the other half", 2 => "Turn it over", _ => "Turn it back, and drive in the pegs" }, g => Joins(g, bench)) { Reach = 2.6f, When = g => g.Tick - Of(g).Planes > 48 }; }
        else if (rack == 4) yield return new("own.rack", wallAt, "Hang up the board", g => Joins(g, wallAt)) { Reach = 3.0f };
        else if (!Honed(w)) { var stone = On(OwnRack.Hones + new Vector3(0, .2f, 0)); yield return new("own.hone", stone, "Draw the blade over the stone", g => { Of(g).Hones = g.Tick; g.Cue("rub", stone, .9f); g.Cue("steel", stone, .25f); int strokes = Number(g, "own.strokes") + 1; if (strokes < 3) { g.Facts["own.strokes"] = strokes.ToString(); return; } g.Facts.Remove("own.strokes"); g.Facts["own.honed"] = Days(g).ToString(); g.Tell("It takes a hair without pulling.", 240); }) { Reach = 3.0f, When = g => g.Tick - Of(g).Hones > 50 }; }
        // What was shut away.
        var wall = On(OwnAlcove.Middle + new Vector3(0, 0, .10f));
        if (alcove < 4) { var board = On(OwnAlcove.Middle + new Vector3(-.60f + .40f * alcove, 0, .08f)); yield return new("own.board", board, "Pull the board away", g => { var m = Of(g); g.Facts["own.alcove"] = (Alcove(g) + 1).ToString(); (m.Fell, m.Board) = (g.Tick, Alcove(g) - 1); g.Cue("break", board, .7f); g.Cue("splinters", board, .7f); }) { Reach = 2.5f, When = g => g.Tick - Of(g).Fell > 40 }; }
        else if (alcove == 4 && w.Fact("own.post") == "in") yield return new("own.stand", wall, "Set the crooked one", g => { g.Facts["own.alcove"] = "5"; g.Cue("block", wall, .8f); }) { Reach = 2.5f };
        else if (alcove == 5) yield return new("own.wipe", wall, "Wipe the shelf", g => { g.Facts["own.alcove"] = "6"; g.Cue("rub", wall, .8f); g.Cue("cloth", wall, .5f); }) { Reach = 2.5f };
        if (alcove == 4 && w.Fact("own.post") == "") { var lies = On(Crooked); yield return new("own.post", lies, "Take the crooked one", g => { g.Facts["own.post"] = "in"; g.Cue("wood", lies, .7f); }) { Reach = 2.4f }; }
        // The bell of the one whom you let go. Whoever has already thrown a stone for you in a fight will do it again, once in three nights.
        if (alcove >= 6 && w.Fact("hunt.ape") == "settled" && w.Fact("own.has.ape") != "") { var bell = On(OwnAlcove.Bell); yield return new("own.bell", bell, "Ring the bell", g => Rings(g, bell)) { Reach = 2.5f, When = g => g.Tick - Of(g).Rang > 60 }; }
        if (w.Fact("own.step") is { Length: > 0 } left) { var at = On(StepAt); yield return new("own.step", at, "Pick it up", g => { g.Facts["own.has." + left] = "1"; g.Facts.Remove("own.step"); g.Cue(left == "ape" ? "bell" : "cloth", at, .5f); }) { Reach = 2.6f }; }
    }
    /// <summary>Beside the shop of the paper maker, and beside the door of Granny Suma.</summary>
    internal static readonly Lazy<Vector3> Paper = new(() => { var (_, at, outward) = Momiji.Doors.First(d => d.House == 13); return Ground.On(at + outward * .15f + new Vector3(-outward.Z, 0, outward.X) * 1.25f); }), Seed = new(() => { var outward = Tale.Town.Out(true); return Ground.On(Tale.Town.Suma + outward * .55f + new Vector3(-outward.Z, 0, outward.X) * 1.30f); });
    internal static readonly Lazy<Vector3> Hoops = new(() => Ground.On(Momiji.Forge.On(-1.75f, 0, 2.95f))), Cotton = new(() => { var (_, at, outward) = Momiji.Doors.First(d => d.House == 22); return Ground.On(at + outward * .20f + new Vector3(-outward.Z, 0, outward.X) * 1.35f); });
    private static void Rings(ProjectGame w, Vector3 at)
    {
        var n = Of(w); n.Rang = w.Tick; w.Cue("bell", at, .8f); if (Tale.Quiet.Here(w)) { if (w.Friends > 0) n.Unheard = 300; return; } if (w.Friends == 0 || w.Helped == 0 || w.Fact("own.rung") != "" && Days(w) - Number(w, "own.rung") < 3) return;
        w.Helped = 0; w.Facts["own.rung"] = Days(w).ToString(); n.Heard = 260;
    }
    private static void Bathes(ProjectGame w, Vector3 at)
    {
        int bath = Bath(w) + 1; w.Facts["own.bath"] = bath.ToString(); Of(w).Does = w.Tick; if (bath == 1) { w.Cue("wood", at, .9f); w.Cue("leaves", at, .7f); w.Cue("rope", at, .5f); return; }
        if (bath <= 4) { w.Hunter.Shake = .3f; w.Cue("block", at, .9f); w.Cue("steel", at, .4f); return; } w.Facts.Remove("own.bucket"); w.Cue("pour", at, 1); w.Cue("splash", at, .5f);
    }
    private static void Joins(ProjectGame w, Vector3 at) { int rack = Rack(w) + 1; w.Facts["own.rack"] = rack.ToString(); Of(w).Planes = w.Tick; w.Cue(rack switch { 1 or 2 => "rub", 3 => "wood", _ => "block" }, at, 1); if (rack < 3) w.Cue("splinters", at, .3f); if (rack == 4) w.Hunter.Shake = .2f; }
    private static void Buys(ProjectGame w, string fact, int mon, Vector3 at, string cue) { w.Cue(cue, at, .7f); if (Tale.Town.Mon(w) < mon) return; Tale.Town.Pay(w, -mon); w.Facts[fact] = "1"; }
    private static void Papers(ProjectGame w, Vector3 at) { int door = Door(w) + 1; w.Facts["own.door"] = door.ToString(); Of(w).Laid = w.Tick; w.Cue((door % 4) switch { 1 => "paper-tears", 2 => "brush", 3 => "paper", _ => "hiss" }, at, .8f); if (door % 4 == 3) w.Cue("rub", at, .5f); }
    private static void Digs(ProjectGame w, Vector3 at) { int garden = Garden(w) + 1; w.Facts["own.garden"] = garden.ToString(); Of(w).Pulled = w.Tick; w.Hunter.Shake = .15f; w.Cue(garden < 4 ? "stem" : "dig", at, .9f); w.Cue(garden < 4 ? "leaves" : garden < 7 ? "foot-dirt" : "beans", at, .6f); if (garden == OwnGarden.Steps) w.Facts["own.sown"] = Days(w).ToString(); }
    private static Vector3 Crooked => new(-X - .38f, Low(-X - .36f, -.2f) + 1.16f, .32f);
    /// <summary>A place in the world in the measures of the hut.</summary>
    private static Vector3 Local(Vector3 p) { var o = p - Home.On(0, 0, 0); var (s, c) = SinCos(Home.Turn); return new(o.X * c - o.Z * s, o.Y, o.X * s + o.Z * c); }

    private static void Works(ProjectGame w, Vector3 at)
    {
        var n = Of(w); int roof = Roof(w) + 1; w.Facts["own.roof"] = roof.ToString(); if (roof % 4 == 0) w.Facts["own.tied." + (roof / 4 - 1)] = Days(w).ToString(); n.Since = 0; w.Hunter.Shake = .12f; switch (roof % 4) { case 1: w.Cue("straw", at, 1); w.Cue("splash", at, .15f); w.Cue("thud", On(new(OwnRoof.Holes[(roof - 1) / 4].X, .1f, Z + 1.6f)), .5f); break; case 2: w.Cue("straw", at, .9f); w.Cue("cloth", at, .5f); break; case 3: foreach (string cue in (string[])["block", "straw"]) w.Cue(cue, at, .6f); break; default: w.Cue("rope", at, .8f); break; }
        // One hole is shut. The hooks of the ladder are thrown over to the next one.
        if (roof % 4 == 0 && roof < 12) { n.From = Eyes(2 + roof / 4 - 1); n.Up = 1; n.Went = Crosses; w.Cue("wood", at, .5f); }
    }
    private static void Lights(ProjectGame w, Vector3 at)
    {
        var n = Of(w); string now = w.Fact("own.hearth"); w.Facts["own.hearth"] = now switch { "" => "laid", "laid" => "1", "1" => "2", "2" => "spark", _ => "lit" }; if (now == "") { w.Cue("wood", at, .7f); return; }
        if (now == "spark") { n.Blown = w.Tick; w.Cue("blow", at, .8f); w.Cue("kindle", at, .9f); } else { n.Struck = w.Tick; w.Cue("click", at, .9f); w.Cue("steel", at, .25f); }
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Fresh = new("hinoki", new Wear(0, 0) { Uneven = .2f, Tint = new(1.45f, 1.25f, 1.0f, .8f) }), Bark = new("cedar", new Wear(.6f, .1f, .25f) { Uneven = 1, Relief = 1.5f, Tint = new(.42f, .36f, .31f, 1) }); private static float Dice(int k) => Maker.Dice(k, 2550);
    /// <summary>Half of a log, or the whole one: bark outside, and a split face that was never seen before.</summary>
    private static void Billet(Maker m, float r, float high, float from, float to, int seed)
    {
        Vector3 Skin(float u, float v) { float a = float.Lerp(from, to, u), q = r * (1 + .07f * Maker.Wave(MathF.Cos(a) * 2 + seed, MathF.Sin(a) * 2, 2551) + .02f * Maker.Wave(a * 7, v * 6 + seed, 2552)); return new(MathF.Cos(a) * q, v * high, MathF.Sin(a) * q); }
        m.Sheet(Bark, Skin, 26, 8, Vector3.UnitY, (u, v) => new(v * high, u * (to - from) * r), (_, _) => Vector4.One, (u, v, n) => Vector3.Dot(n, Skin(u, v) with { Y = 0 }) < 0 ? -n : n); foreach (int e in (int[])[0, 1]) m.Sheet(Fresh, (u, v) => { var p = Skin(u, e); return new(p.X * v, e * high + .004f * Maker.Wave(p.X * v * 60, p.Z * v * 60, 2553), p.Z * v); }, 26, 4, e == 1 ? Vector3.UnitY : -Vector3.UnitY, (u, v) => new(u * .3f, v * r), (_, v) => new(Vector3.Lerp(new(.78f, .60f, .44f), new(1, .92f, .80f), v), 1));
        if (to - from < 6) m.Sheet(Fresh, (u, v) => { var p = Vector3.Lerp(Skin(0, v), Skin(1, v), u); return p + new Vector3(0, 0, .008f * Maker.Wave(u * 5, v * 9 + seed, 2554) * MathF.Sin(u * MathF.PI)); }, 14, 16, -Vector3.UnitZ, (u, v) => new(v * high, u * r * 2), (u, v) => new(Vector3.One * (.9f + .2f * Maker.Wave(u * 20, v * 2, 2555)), 1));
    }
    private const float Tau = MathF.Tau, PI = MathF.PI, Tree = .115f, Long = .36f;
    private static readonly House Stump = new("own-block", (m, fine, _) =>
    {
        // The block has stood here for forty years, and each blow that went too far is still in it.
        m.Sheet(Bark, (u, v) => { float a = u * Tau, r = .235f * (1 + .06f * Maker.Wave(MathF.Cos(a) * 2, MathF.Sin(a) * 2, 2556) + .10f * MathF.Pow(1 - v, 4)); return new(MathF.Cos(a) * r, -.08f + v * .50f, MathF.Sin(a) * r); }, 44, 14, Vector3.UnitY, (u, v) => new(v * .5f, u * 1.5f), (u, v) => new(Vector3.One * (.55f + .4f * v), 1), (u, v, n) => Vector3.Dot(n, new(MathF.Cos(u * Tau), 0, MathF.Sin(u * Tau))) < 0 ? -n : n);
        m.Sheet(Looks.Rubbed, (u, v) => { float a = u * Tau, r = .235f * v * (1 + .06f * Maker.Wave(MathF.Cos(a) * 2, MathF.Sin(a) * 2, 2556)); float x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; return new(x, .42f - .012f * MathF.Exp(-(x * x + z * z) / .012f) + .003f * Maker.Wave(x * 40, z * 9, 2557), z); }, 44, 16, Vector3.UnitY, (u, v) => new(MathF.Cos(u * Tau) * v * .235f, MathF.Sin(u * Tau) * v * .235f), (u, v) => new(new Vector3(.72f, .64f, .56f) * (.75f + .25f * MathF.Sin(v * 70)), 1));
        for (int i = 0; i < 17; i++) { float x = .28f * (Dice(i) - .5f), z = .28f * (Dice(i + 30) - .5f), a = .5f * (Dice(i + 60) - .5f), l = .05f + .06f * Dice(i + 90); m.Quad(Looks.Dark, new(x - l, .4225f, z - l * a), new(x + l, .4225f, z + l * a), new(x + l, .4225f, z + l * a + .003f), new(x - l, .4225f, z - l * a + .003f), Vector3.UnitY, new(1, 1, 1, 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f)); }
        for (int i = 0; i < 90; i++) { float a = Dice(i + 200) * Tau, r = .28f + .75f * MathF.Pow(Dice(i + 300), 1.6f); var p = new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r); p.Y = Low(Block.X + p.X, Block.Y + p.Z) - Low(Block.X, Block.Y) + .010f; float t = Dice(i + 400) * Tau, l = .02f + .05f * Dice(i + 500); fine.Stalk(Fresh, p, p + new Vector3(MathF.Cos(t) * l, .006f, MathF.Sin(t) * l), .005f + .006f * Dice(i + 600), new Vector3(.85f, .72f, .55f) * (.5f + .5f * Dice(i + 700)), new(0, .004f, 0)); }
    }, 1.2f);
    private static readonly House Whole = new("own-log", (m, _, _) => Billet(m, Tree, Long, 0, Tau, 3), .3f), Half = new("own-half", (m, _, _) => Billet(m, Tree, Long, 0, PI, 3), .3f);
    private static readonly House Laid = new("own-laid", (m, _, _) => { for (int i = 0; i < 5; i++) { float a = i * Tau / 5 + .3f; Put(m, new(MathF.Cos(a) * .05f, .055f, MathF.Sin(a) * .05f), -a, q => { var foot = new Vector3(.21f, -.015f, 0); q.Log(Bark, foot, new(.0f, .055f + .02f * Dice(i + 800), 0), .034f, .026f, default, new(.9f), .12f, 9); }); } for (int i = 0; i < 60; i++) { float a = Dice(i + 820) * Tau, l = .04f + .05f * Dice(i + 890); m.Stalk(Fresh, new(MathF.Cos(a) * .02f, .02f, MathF.Sin(a) * .02f), new(MathF.Cos(a) * l, .02f + .05f * Dice(i + 950), MathF.Sin(a) * l), .003f, new(1, .85f, .65f), new(0, .02f, 0)); } }, .5f),
        Coals = new("own-coals", (m, _, _) => { for (int i = 0; i < 40; i++) { float a = i * 2.4f, r = .10f * MathF.Sqrt(i / 40f); m.Stone(i % 3 == 0 ? Looks.Coal : Looks.Ember, new(MathF.Cos(a) * r, .004f + .010f * Dice(i + 1000), MathF.Sin(a) * r), new Vector3(.030f, .020f, .026f) * (.7f + .7f * Dice(i + 1050)), i, .6f, null, 7); } }, .3f) { Throws = false, Layers = 1 << 5 },
        Drop = new("own-drop", (m, _, _) => m.Turned(Looks.Water, default, [new(0, 0), new(.0042f, .005f), new(.0036f, .011f), new(.0012f, .022f), new(0, .030f)], new(4), 8), .1f) { Throws = false },
        Bowls = new("own-bowls", (m, _, _) => { foreach (int i in (int[])[0, 1]) { var p = Lands(i) with { Y = F + .010f }; float R = i == 0 ? .100f : .135f; m.Sheet(Looks.Jar, (u, v) => p + new Vector3(MathF.Cos(u * Tau) * v * R, (i == 0 ? .055f : .09f) + .0012f * MathF.Cos(v * 34), MathF.Sin(u * Tau) * v * R), 30, 14, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, v) => new(new Vector3(.75f, .80f, .82f) * (.55f + .45f * v), 1)); Put(m, p, i, q => { if (i == 0) Bowl(q, Looks.Jar, .15f, .10f); else Tub(q, .16f, .17f); }); } var wet = Lands(2) with { Y = F - .028f }; m.Sheet(Looks.Water, (u, v) => { float a = u * Tau; return wet + new Vector3(MathF.Cos(a) * v * .26f * (1 + .3f * Maker.Wave(MathF.Cos(a) * 2, MathF.Sin(a) * 2, 2558)), 0, MathF.Sin(a) * v * .085f); }, 30, 1, Vector3.UnitY, (u, v) => new(u, v)); }, 3) { Throws = false },
        Slip = new("own-offer", (m, fine, _) =>
        {
            // Three bundles lean against a stake, and on the stake hangs a board: straw, thirty mon.
            m.Log(Looks.Cedar, new(0, -.2f, 0), new(.01f, 1.84f, 0), .035f, .030f, default, new(.8f, .74f, .66f), .05f, 9); m.Timber(Looks.Hinoki, new(0, 1.36f, .045f), new(0, 1.80f, .045f), .22f, .020f, Vector3.UnitX, new(1.05f, .95f, .80f), .002f); Brushed.Write(m, "三十文", new(0, 1.72f, .057f), new(.105f, 0, 0), new(0, -.118f, 0), .145f); m.Lash(Looks.Rope, new(0, 1.74f, .02f), Vector3.UnitY, .040f, .005f, 3);
            _ = fine;
        }, 1.2f);
    public static House[] Pieces => [.. OwnRoof.Pits, .. OwnRoof.Rots, .. OwnRoof.Stuffed, .. OwnRoof.Beaten, .. OwnRoof.Held, .. OwnRoof.Gaps, OwnRoof.Skirt, OwnRoof.Leans, .. OwnRoof.Lies, OwnRoof.Bundle, OwnRoof.Mallet, .. OwnAlcove.Pieces, .. OwnDoor.Pieces, .. OwnGarden.Pieces, .. OwnBath.Pieces, .. OwnRack.Pieces, Stump, Whole, Half, Laid, Coals, Drop, Bowls, Slip];
    private static ParticleEmitter[]? _fire, _smoke, _sparks, _steam;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Fact("own.straw") == "" && Vector3.Distance(canvas.Eye, Offered.Value) < 70) { var way = Tale.Wake.On(15.2f, 1.6f) - Offered.Value; var at = Matrix4x4.CreateRotationY(MathF.Atan2(way.X, way.Z)) * Matrix4x4.CreateTranslation(Ground.On(Offered.Value)); Slip.Draw(canvas, at); foreach (var (x, lean, k) in ((float, float, int)[])[(-.44f, 1.32f, 0), (.46f, 1.30f, 1), (.16f, 1.36f, 2)]) OwnRoof.Bundle.Draw(canvas, Matrix4x4.CreateTranslation(.62f, -.125f, 0) * Matrix4x4.CreateRotationZ(lean) * Matrix4x4.CreateRotationY(k == 0 ? 0 : k == 1 ? PI : PI / 2 + .3f) * Matrix4x4.CreateTranslation(x, 0, k == 2 ? -.42f : -.06f) * at, copy: k); }
        if (Yours(w))
        {
            void Stall(House house, Vector3 at, Vector3 way) { if (Vector3.Distance(canvas.Eye, at) < 60) house.Draw(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(way.X, way.Z)) * Matrix4x4.CreateTranslation(at)); }
            if (Door(w) == 0 && w.Fact("own.paper") == "") Stall(OwnDoor.Rolls, Paper.Value, Momiji.Doors.First(d => d.House == 13).Out); if (Garden(w) < OwnGarden.Steps && w.Fact("own.seed") == "") Stall(OwnGarden.Seeds, Seed.Value, Tale.Town.Out(true));
            if (Bath(w) < 4 && w.Fact("own.hoops") == "") Stall(OwnBath.Offers, Hoops.Value, Home2(Momiji.Forge)); if (w.Fact("own.straw") != "" && w.Fact("own.plank") == "") Stall(OwnRack.Offers(true), Offered.Value, Tale.Wake.On(15.2f, 1.6f) - Offered.Value); if (w.Fact("own.cotton") == "") Stall(OwnRack.Offers(false), Cotton.Value, Momiji.Doors.First(d => d.House == 22).Out);
        }
        if (!Mountain.Hermit.Stands(canvas)) return; var here = Home.Place; float far = Vector3.Distance(canvas.Eye, here.Translation), t = w.Tick - 1 + canvas.Turns; if (far > 170) return; var n = Of(w); int roof = Roof(w), alcove = Alcove(w), wood = Wood(w); string hearth = w.Fact("own.hearth");
        bool day = w.Hour is > 5.4f and < 18.6f; float light = day ? 1 : .02f;
        if (far < 24) OwnRoof.Skirt.Draw(canvas, here, RenderPass.Color);
        for (int i = 0; i < 3; i++)
        {
            int done = Math.Clamp(roof - i * 4, 0, 4); var at = Matrix4x4.CreateTranslation(OwnRoof.Middle(i)) * here; if (done < 2) OwnRoof.Pits[i].Draw(canvas, at, RenderPass.Color); if (done == 0) OwnRoof.Rots[i].Draw(canvas, at, RenderPass.Color); if (done >= 2) (done == 2 ? OwnRoof.Stuffed[i] : done == 3 ? OwnRoof.Beaten[i] : OwnRoof.Held[i + 3 * (w.Fact("own.tied." + i) == "" || Days(w) - Number(w, "own.tied." + i) is > 2 ? 2 : Days(w) - Number(w, "own.tied." + i) > 0 ? 1 : 0)]).Draw(canvas, at, RenderPass.Color);
            if (done >= 2 || far > 16) continue; var gap = OwnRoof.Beneath(i); OwnRoof.Gaps[i].Draw(canvas, Matrix4x4.CreateTranslation(gap) * here, RenderPass.Color, light: Homestead.Glow(canvas) * (day ? .11f : .015f));
            if (i < 2 && day) canvas.Lights.Add(LocalLight.Spot(On(gap), new Vector3(.80f, .92f, 1.05f) * 9, 5.5f, Vector3.Normalize(new Vector3(.05f, -1, .10f)), .07f, .16f) with { Scatter = 1.2f });
        }
        int door = Door(w); OwnDoor.Draw(canvas, here, door, w.Fact("own.torn") != "", Math.Clamp(1 - (t - n.Laid - 20) / 170, 0, 1)); if (far < 30 && door is > 0 and < OwnDoor.Steps || door == 0 && w.Fact("own.paper") != "") OwnDoor.Things_.Draw(canvas, Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(.5f * Mountain.Hermit.Ken + .62f, F + .012f, Z + .42f) * here);
        if (Yours(w)) OwnGarden.Draw(canvas, here, Garden(w), Days(w) - Number(w, "own.sown"), Math.Clamp((t - n.Pulled) / 34, 0, 1)); if (n.Comes >= 0) OwnDoor.Night(canvas, here, n.Who, n.Comes - 1 + canvas.Turns);
        if (Yours(w)) { bool carried = w.Fact("own.bucket") != ""; OwnBath.Draw(canvas, here, Bath(w), w.Fact("own.hoops") != "", Hot(w), carried, n.Soak >= 0, t - n.Does); if (carried && !w.Hunter.Seated) OwnBath.Carried(canvas, n.Walked); if (far < 40) { OwnRack.Den(canvas, here, Den(w)); OwnRack.Draw(canvas, here, Rack(w), w.Fact("own.plank") != "", t - n.Planes, t - n.Hones); } if (Hot(w)) Steams(canvas); }
        if (far < 14) for (int i = 0; i < 3; i++) if (Drops(w, i) is > 0 and var each) { float s = (t + i * 37) % each / 60, top = OwnRoof.Beneath(i).Y, y = top - 4.9f * s * s; if (y > Lands(i).Y) Drop.Draw(canvas, Matrix4x4.CreateTranslation(OwnRoof.Beneath(i) with { Y = y }) * here, RenderPass.Color, true); }
        if (far < 14) Bowls.Draw(canvas, here, RenderPass.Color);
        // The ladder, and what is left of the straw.
        if (w.Fact("own.straw") == "there" && roof < 12)
        {
            OwnRoof.Leans.Draw(canvas, here); if (roof > 0 || n.Up >= 0) OwnRoof.Lies[Hole(w)].Draw(canvas, here, RenderPass.Color);
            int left = 6 - (roof + 2) / 4 * 2; for (int i = 0; i < left; i++) { float x = OwnRoof.LadderX + (i < 3 ? .40f + .27f * i : i < 5 ? .53f + .27f * (i - 3) : .66f), z = Z + Out + .74f + .05f * Dice(i + 1120); float y = Low(x, z) + (i < 3 ? 0 : i < 5 ? .22f : .44f); OwnRoof.Bundle.Draw(canvas, Matrix4x4.CreateRotationY(PI / 2 + .16f * (Dice(i + 1100) - .5f) + (i % 2) * PI) * Matrix4x4.CreateTranslation(x, y, z) * here, copy: 10 + i); }
            if (n.Up >= 2) { var p = OwnRoof.Middle(Hole(w)); OwnRoof.Mallet.Draw(canvas, Matrix4x4.CreateRotationX(.80f) * Matrix4x4.CreateTranslation(p + new Vector3(.86f, -.60f, .66f)) * here, RenderPass.Color); }
        }
        Guests(canvas, w, n); if (far > 45) { Smokes(canvas, w, far); return; }
        // The block and the wood.
        var block = new Vector3(Block.X, Low(Block.X, Block.Y), Block.Y); Stump.Draw(canvas, Matrix4x4.CreateTranslation(block) * here); if (w.Fact("own.log") != "") Whole.Draw(canvas, Matrix4x4.CreateTranslation(block + new Vector3(0, .415f, 0)) * here);
        if (w.Fact("own.wood") != "in") for (int i = 0; i < wood * 2; i++)
        {
            int s = i % 2 * 2 - 1, k = i / 2; float since = i / 2 == wood - 1 ? Math.Clamp((t - n.Split) / 34, 0, 1) : 1; var lies = new Vector3(block.X + s * (.46f + .13f * k), 0, block.Z + .16f - .22f * k + .10f * s); lies.Y = Low(lies.X, lies.Z) + .03f; var from = block + new Vector3(0, .415f, 0); var p = Vector3.Lerp(from, lies, since) + new Vector3(0, .34f * 4 * since * (1 - since) * .6f, 0);
            Half.Draw(canvas, Matrix4x4.CreateRotationX(since * PI / 2 * .98f) * Matrix4x4.CreateRotationY((s > 0 ? 0 : PI) + since * (.5f + k * .7f) * s) * Matrix4x4.CreateTranslation(p + new Vector3(0, .05f * since, 0)) * here, moves: since < 1, copy: 20 + i);
        }
        if (w.Fact("own.post") == "") OwnAlcove.Found.Draw(canvas, Matrix4x4.CreateRotationY(.06f) * Matrix4x4.CreateTranslation(Crooked) * here);
        if (w.Fact("own.step") is { Length: > 0 } left_) OwnAlcove.Lies(canvas, left_, Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(StepAt) * here);
        Smokes(canvas, w, far); if (far > 16) return;
        if (hearth != "") { var fire = Matrix4x4.CreateTranslation(Fire + new Vector3(0, -.052f, 0)) * here; Laid.Draw(canvas, fire, RenderPass.Color); if (hearth is "spark" or "lit") Coals.Draw(canvas, Matrix4x4.CreateScale(hearth == "lit" ? 1.2f : .35f) * Matrix4x4.CreateTranslation(0, .012f, 0) * fire, RenderPass.Color, light: Homestead.Glow(canvas) * (1 + .3f * MathF.Sin(canvas.Time * 5))); }
        if (t - n.Struck < 40) { var at = On(Fire + new Vector3(.02f, .06f, .05f)); if (t - n.Struck < 5) canvas.Lights.Add(LocalLight.Point(at, new Vector3(1, .72f, .40f) * .6f, 3)); foreach (var s in _sparks ??= [new(EffectLibrary.Embers(.10f), 61, at, 0)]) { s.Advance(canvas.Time); s.Draw(canvas.Scene); } }
        // The boards go one after the other, and the one that was pulled last still falls.
        for (int i = alcove; i < OwnAlcove.Boards; i++) OwnAlcove.Shut[i].Draw(canvas, here, RenderPass.Color); float fell = t - n.Fell; if (n.Board >= 0 && fell < 46) { float a = Math.Clamp(fell / 30, 0, 1); var hinge = new Vector3(0, F + .34f, -Z + .05f); OwnAlcove.Shut[n.Board].Draw(canvas, Matrix4x4.CreateTranslation(-hinge) * Matrix4x4.CreateRotationX(1.25f * a * a) * Matrix4x4.CreateTranslation(hinge + new Vector3(0, -.20f * a * a, .10f * a)) * here, RenderPass.Color, true); }
        if (alcove < 1) return; if (alcove < 6) OwnAlcove.Dust.Draw(canvas, here, RenderPass.Color); if (alcove >= 5) OwnAlcove.Post.Draw(canvas, here, RenderPass.Color); if (alcove >= 6) { OwnAlcove.Draw(canvas, w, here, Of(w).Rang is var rang && w.Tick - rang is >= 0 and < 300 and var since ? .34f * MathF.Exp(-since / 70f) * MathF.Sin(since * .16f) : 0); if (w.Fact("own.cloth") != "") OwnAlcove.Cloth.Draw(canvas, here, RenderPass.Color); }
    }
    private static Vector3 Home2(Homestead home) => home.On(0, 0, 1) - home.On(0, 0, 0);
    /// <summary>Smoke out of the pipe, and steam over the water, which drifts off toward the road.</summary>
    private static void Steams(Canvas canvas)
    {
        var over = OwnBath.Middle + new Vector3(0, OwnBath.Level(OwnBath.Steps, false) + .10f, .06f); var pipe = On(OwnBath.Middle + OwnBath.Pipe); var smoke = EffectLibrary.Smoke(.40f, .4f).Layers[0].Effect;
        foreach (var e in _steam ??= [new(smoke with { Capacity = 160, Rate = 24, Lifetime = new(3, 6), Opacity = new(0, .30f, .16f, 0), Speed = new(.10f, .30f), Drag = .4f, ShapeSize = new(.34f) }, 81, On(over), canvas.Time - 7), new(EffectLibrary.Smoke(.36f, .8f).Layers[0].Effect with { Capacity = 110, Rate = 15, Lifetime = new(5, 8), Opacity = new(0, .42f, .22f, 0) }, 83, pipe, canvas.Time - 6)]) { e.Advance(canvas.Time); e.Draw(canvas.Scene); }
        float f = canvas.Time; canvas.Lights.Add(LocalLight.Point(pipe + new Vector3(0, .24f, 0), new Vector3(1, .46f, .16f) * (.045f * (1 + .2f * MathF.Sin(f * 8.7f) + .12f * MathF.Sin(f * 21))), 4) with { Falloff = 1.3f });
    }
    /// <summary>The fire, its light, and the smoke over the ridge: by day one sees from the road that somebody lives here.</summary>
    private static void Smokes(Canvas canvas, ProjectGame w, float far)
    {
        if (!Burns(w)) return; var n = Of(w); float grown = Math.Clamp((w.Tick - n.Blown) / 200f, .15f, 1); var reed = Mountain.Hermit.Reed; if (n.Blown < 0) grown = 1;
        // Under straw there is no chimney. It seeps out along the ridge, more of it where the wind goes, and hangs there.
        foreach (var (one, i) in (_smoke ??= [.. Enumerable.Range(0, 5).Select(i => new ParticleEmitter(EffectLibrary.Smoke(.46f, .34f).Layers[0].Effect with { Capacity = 96, Rate = 5 + i * 2.2f, Lifetime = new(6, 10), Opacity = new(0, .13f, .09f, 0), Speed = new(.05f, .22f), Gravity = new(.085f, .085f, .02f), Drag = .5f, Spread = 1, ShapeSize = new(.42f) }, 63 + (uint)i, Home.On(-reed.Top * .8f + reed.Top * .42f * i, reed.Ridge + .10f, .05f), n.Blown < 0 ? canvas.Time - 14 : canvas.Time))]).Select((e, i) => (e, i))) { _ = i; one.Advance(canvas.Time); one.Draw(canvas.Scene); }
        if (far > 24) return; var at = On(Fire + new Vector3(0, .02f, 0)); foreach (var fire in _fire ??= [new(EffectLibrary.Flames(.15f), 65, at, 0), new(EffectLibrary.Embers(.15f), 67, at + new Vector3(0, .04f, 0), 0)]) { fire.Advance(canvas.Time); fire.Draw(canvas.Scene); }
        float time = canvas.Time, flicker = 1 + .16f * (MathF.Sin(time * 9.1f) * .5f + MathF.Sin(time * 23.7f) * .3f + MathF.Sin(time * 3.3f) * .4f); canvas.Lights.Add(LocalLight.Point(On(Fire + new Vector3(.02f, .24f, .02f)), new Vector3(1, .50f, .20f) * (.66f * flicker * grown), 8, far < 9) with { Scatter = .3f, Falloff = 1.3f });
    }

    // ---------------------------------------------------------------- pictures

    /// <summary>road (from the bend below), roof (on the ladder), sky (up from the mat), fire, block, alcove, back, bed, ladder.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        w.Facts["hermit.stroke"] = "1"; w.Facts["hermit.tidy"] = "1"; string what = words.Length > 1 ? words[1] : "road", who = "ape"; if (what.StartsWith("shade-", StringComparison.Ordinal)) (what, who) = ("shade", what[6..]); if (what == "offer") { var from = Tale.Wake.On(15.2f, 1.6f); return (from, Math.Atan2(from.X - Offered.Value.X, from.Z - Offered.Value.Z)); } if (what is "paper" or "seed") { var place = what == "paper" ? Paper.Value : Seed.Value; var outward = what == "paper" ? Momiji.Doors.First(d => d.House == 13).Out : Tale.Town.Out(true); var from = place + outward * 2.6f; return (from, Math.Atan2(from.X - place.X, from.Z - place.Z)); } if (what is "hoops" or "plank" or "cotton") { var (place, outward) = what switch { "hoops" => (Hoops.Value, Home2(Momiji.Forge)), "plank" => (Offered.Value, Unit(Flat(Tale.Wake.On(15.2f, 1.6f) - Offered.Value))), _ => (Cotton.Value, Momiji.Doors.First(d => d.House == 22).Out) }; if (what == "plank") w.Facts["own.straw"] = "there"; var from = place + outward * 2.6f; return (from, Math.Atan2(from.X - place.X, from.Z - place.Z)); } if (what == "soak") { w.Facts["own.bath"] = "7"; w.Facts["own.heated"] = Days(w).ToString(); Of(w).Soak = 60; } if (what is "leaf" or "shade" or "garden" or "road" or "door") w.Facts["own.torn"] = "1"; if (what == "shade") { w.Facts["own.door"] = "8"; Of(w).Comes = 180; Of(w).Who = who; } if (what is "carpenter" or "oyuki" or "kichi") Of(w).Guest = what == "carpenter" ? Carpenter : what; if (what is "roof" or "carpenter") w.Facts["own.straw"] = "there";
        var (a, b, tilt) = what switch { "road" => (new Vector2(2.5f, 13), new Vector2(0, 0), .16f), "ladder" => (new(-1.2f, 6.6f), new(-1.2f, 0), .10f), "sky" => (new(.0f, 1.5f), new(.6f, -.6f), .75f), "fire" => (new(-.1f, 1.3f), new(Fire.X, Fire.Z), -.75f), "block" => (new(-3.3f, Z + 2.6f), Block, -.42f), "alcove" => (new(-1.75f, .55f), new(-1.85f, -Z), -.10f), "thing" => (new(-1.75f, -.35f), new(-1.85f, -Z), -.36f), "leaf" => (new(1.9f, Z + 2.6f), new(1.6f, Z), .12f), "shade" => (new(1.1f, -1.35f), new(1.75f, Z), .02f), "garden" => (new(3.2f, 10.6f), new(4.4f, 7.0f), -.32f), "carpenter" => (new(OwnRoof.Foot.X + 1.9f, OwnRoof.Foot.Z + 2.9f), new(OwnRoof.Foot.X + .5f, OwnRoof.Foot.Z), .10f), "oyuki" => (new(.9f, Z + 5.0f), new(-.5f, Z + 2.5f), .02f), "kichi" => (new(3.0f, 10.9f), new(4.5f, 8.2f), -.08f), "bath" => (new(-2.2f, 4.6f), new(-4.2f, .3f), -.26f), "soak" => (new(-3.2f, 1.6f), new(3.5f, 16), -.04f), "den" => (new(1.9f, Z + 3.4f), new(1.12f, Z + 1.5f), -.52f), "bench" => (new(-1.5f, Z + 2.2f), new(-1.72f, Z + .4f), -.50f), "rack" => (new(.75f, 1.35f), new(X, 1.0f), -.18f), "back" => (new(-4.6f, -6.0f), new(-1.6f, -Z), .02f), "bed" => (new(-.6f, .9f), new(-X, .98f), -.4f), "roof" => (new(OwnRoof.Foot.X, OwnRoof.Foot.Z + .5f), new(OwnRoof.Foot.X, 0), -.5f), _ => (new Vector2(.5f, 8.5f), new Vector2(0, 0), .1f) };
        var at = Home.On(a.X, Math.Abs(a.X) < X && Math.Abs(a.Y) < Z ? F + .1f : 0, a.Y); var to = Home.On(b.X, 0, b.Y); var n = Of(w); n.Tilt = tilt; if (what == "roof") { (n.Up, n.Went) = (2, 0); n.From = Eyes(2); n.Tilt = float.NaN; n.Up = 1; n.Went = 2; n.From = OwnRoof.Eyes(0); }
        return (at, Math.Atan2(at.X - to.X, at.Z - to.Z));
    }
}
