using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Homes;
using MantisProject.Tale;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// What goes on before the miller's door. “You may have what stands at my door in the evening” is all that he has promised. So in the evening he carries in the broom, the tub, the stool and the basket,
/// looks at his child, goes in alone and closes the shutter. The rules of the contract are in <see cref="MillersDaughter"/>. Here are the people, the things and the door, and what becomes of them afterwards.
/// Fact: mill.suzu is "given" when nobody did anything, and "free" when somebody knocked and the miller himself stood at his door. mill.laid counts the evenings on which she has brought cucumbers to the stone.
/// </summary>
internal static class MillHouse
{
    internal const float Middle = -3.6f; internal const int Things = 4;
    /// <summary>A place counted from the middle of the house: X along its front, Z out of it toward the pond.</summary>
    internal static Vector3 On(float x, float z, float up = 0) { var p = Homestead.Mill.On(x, 1, z); return p with { Y = Ground.Floor(p) + up }; }
    /// <summary>Before the door, inside it where one sees nothing from outside, and the place on the shutter where one knocks.</summary>
    internal static Vector3 Front => On(Middle, 4.75f); internal static Vector3 Inside => On(-4.15f, .5f); internal static Vector3 Board => On(Middle, 3.75f, 1.25f);
    /// <summary>Round the free end of the axle: the wheel, its trough and the hut stand between the door and the pond.</summary>
    internal static Vector3 Clear => Ground.On(Isle.Of("mill").At + new Vector3(.7f, 0, 1.6f));
    /// <summary>And round what stands in the yard.</summary>
    internal static Vector3 Corner => On(-.4f, 7.9f);
    /// <summary>A log on two stones, from which one sees the pond and the door.</summary>
    internal static Vector3 Log => Ground.On(MillPond.Middle + new Vector3(6.2f, 0, 13.0f));
    /// <summary>By day they stand outside: the broom, the tub, the stool and the basket. In the evening they stand inside, in a row.</summary>
    internal static readonly (float X, float Z, float InX, float InZ)[] Stands = [(-5.05f, 4.10f, -5.0f, -1.9f), (-5.55f, 4.55f, -5.1f, -1.2f), (-2.05f, 4.75f, -5.0f, -.4f), (-1.30f, 4.55f, -5.0f, .35f)];

    internal sealed class Now
    {
        public Wake.Guest? Miller, Girl; public Neighbour? It; public string Scene = ""; public IEnumerator<Func<bool>>? Story;
        /// <summary>What he has in his hands, and how many of the things are inside.</summary>
        public int Holds = -1, In; public float Shut, ShutBefore; public bool Shuts, Dark, Turns, Sandals, Under, Climbs; public int Knocks, Since = 999, Age, Bites; public float Sunk, From = -1, Treads;
        public string Doing = "";
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private static string Mill(ProjectGame w) => w.Fact("hunt.mill");
    internal static bool Over(ProjectGame w) => Mill(w) is "killed" or "bound" or "settled";
    private static bool Same(ProjectGame w) => Over(w) && w.Fact("mill.night") == "";
    private static bool Plays(ProjectGame w) => Mill(w) is "evening" or "dusk" or "fight";
    /// <summary>Whoever is on this stage is not at the same time where he stands by day.</summary>
    internal static bool Hides(ProjectGame w, string id) => id is "miller" or "suzu" && (Plays(w) || Same(w) || (Of(w) is var n && (id == "miller" ? n.Miller : n.Girl) != null) || id == "suzu" && w.Fact("mill.suzu") == "given" && w.Hour is < 5.2f or > 18.1f && Of(w).Under);
    /// <summary>Nobody sees a light in the house.</summary>
    internal static bool Dark(ProjectGame w) => Of(w).Dark;
    /// <summary>In the last evening the wheel waits until the shutter is closed.</summary>
    internal static bool Waits(ProjectGame w) => Mill(w) == "evening" && !Of(w).Turns;
    /// <summary>How wet her hair is: once she lives in the pond in the evenings, it never dries.</summary>
    internal static bool Soaked(ProjectGame w, string id) => id == "suzu" && w.Fact("mill.suzu") == "given";

    // ---------------------------------------------------------------- pieces of a story

    internal static Func<bool> Wait(int ticks) { int t = 0; return () => ++t > ticks; }
    private static Func<bool> Go(Wake.Guest g, float hurry, params Vector3[] way)
    {
        int i = 0, t = 0; return () =>
        {
            g.Hurry = hurry; g.Goal = way[i]; if (Far(g.Feet, way[i]) >= .32f && ++t < 60 * 14) return false; t = 0; if (++i < way.Length) { g.Goal = way[i]; return false; } g.Goal = null; return true;
        };
    }
    /// <summary>A bow: down, there for a while, and up again.</summary>
    private static Func<bool> Bows(Wake.Guest g, float deep, int stays, int down = 45) { int t = 0; return () => { t++; g.Bow = deep * (Easing.Smooth(Math.Clamp(t / (float)down, 0, 1)) - Easing.Smooth(Math.Clamp((t - down - stays) / (float)down, 0, 1))); return t > 2 * down + stays; }; }
    private static Wake.Guest Somebody(ProjectGame w, string id, Vector3 otherwise)
    {
        var soul = w.Souls.FirstOrDefault(s => s.Id == id && s.Here); var g = new Wake.Guest(id, 0, 0, false); g.Feet = g.Before = soul?.Feet ?? otherwise; g.Ahead = soul?.Ahead ?? Unit(Flat(MillPond.Middle - g.Feet)); g.Look = MillPond.Middle; return g;
    }

    // ---------------------------------------------------------------- the evening

    /// <summary>One evening in about eighty seconds. The sun runs until the afternoon is late, and then it slows down.</summary>
    internal static IEnumerable<Func<bool>> Evening(ProjectGame w)
    {
        Forget(w); var n = Of(w); var miller = n.Miller = Somebody(w, "miller", Inside); var girl = n.Girl = Somebody(w, "suzu", On(3.2f, 6.4f)); n.From = w.Hour; girl.Sits = true;
        yield return () => n.Age > 330;
        for (int i = 0; i < Things; i++)
        {
            var (x, z, inX, inZ) = Stands[i]; var at = On(x, z); var beside = On(x + (i < 2 ? .15f : -.10f), z + .72f);
            yield return Far(miller.Feet, Front) > 1.6f && i == 0 ? Go(miller, 1.25f, On(Middle + 1, 5.9f), beside) : Go(miller, 1.25f, beside); miller.Look = at; yield return Wait(18);
            yield return Bows(miller, .75f, 6, 24); n.Holds = i; miller.Holds = true; w.Cue("wood", at, .45f);
            // Each time he looks at the water, and each time a little longer.
            miller.Look = MillPond.Middle; yield return Wait(55 + 22 * i);
            yield return Go(miller, 1.35f, On(Middle, 4.6f), On(Middle, 2.9f), Inside); n.Holds = -1; n.In = i + 1; miller.Holds = false; w.Cue("wood", On(inX, inZ), .30f); if (i == 2) girl.Sits = false; yield return Wait(34);
            if (i < Things - 1) yield return Go(miller, 1.35f, On(Middle, 2.9f), On(Middle, 4.5f));
        }
        // Now only she stands there.
        yield return Go(girl, 1.1f, On(-.2f, 6.0f), Front); girl.Look = MillPond.Middle;
        yield return Go(miller, .9f, On(-3.35f, 2.9f), On(-3.05f, 4.0f)); miller.Look = girl.Feet; yield return Wait(70); girl.Look = miller.Feet; yield return Wait(170); miller.Look = MillPond.Middle; yield return Wait(70);
        yield return Go(miller, .9f, On(Middle, 2.9f), Inside);
        // He does not shut anybody in, and waits until one is out.
        yield return () => { bool in_ = Doorway(w.Hunter.Feet); miller.Look = w.Hunter.Feet; return !in_; };
        n.Shuts = true; w.Cue("door", Board, .8f); yield return () => n.Shut >= 1; w.Cue("wood", Board, .5f); girl.Look = MillPond.Middle; yield return Wait(110);
        n.Dark = true; w.Cue("breath", Board, .3f); yield return Wait(150); n.Turns = true; yield return Wait(190);
        yield return Go(girl, .85f, On(Middle - .3f, 6.2f), Corner, Clear, MillersDaughter.Bank); yield return () => w.Hour >= 20.05f;
    }
    /// <summary>The hour during that evening. It never goes back.</summary>
    private static void Sun(ProjectGame w, Now n)
    {
        n.Age++; if (n.From < 0 || w.Hour > 20.05f && n.From >= 5) return; float first = Math.Max(n.From, 16.7f), most = n.Dark ? 20.06f : 19.5f;
        w.Hour = n.Age < 420 && n.From < 16.7f ? Math.Max(w.Hour > 20.06f ? 0 : w.Hour, Mix(n.From, first, Easing.Smooth(n.Age / 420f))) : Math.Max(w.Hour, Math.Min(most, Mix(first, 20.06f, Math.Clamp((n.Age - 420) / 4300f, 0, 1))));
        if (n.Dark && w.Hour < 20.05f) w.Hour = Math.Min(20.06f, w.Hour + .0012f);
    }
    private static bool Doorway(Vector3 p) { var (x, z) = In(p); return MathF.Abs(x - Middle) < 1.2f && MathF.Abs(z - 3.6f) < 1.0f; }
    /// <summary>A point as metres along the front and out of the middle of the house.</summary>
    internal static (float X, float Z) In(Vector3 p) { var to = p - Homestead.Mill.At; var (s, c) = SinCos(Homestead.Mill.Turn); return (to.X * c - to.Z * s, to.X * s + to.Z * c); }

    /// <summary>It is night: everything is inside, he sits in the dark, and she is outside. A contract that goes on from here begins with this.</summary>
    internal static void Night(ProjectGame w)
    {
        var n = Of(w); bool new_ = n.Miller == null; (n.In, n.Holds, n.Shuts, n.Dark, n.Turns, n.Story, n.Scene, n.It) = (Things, -1, true, true, true, null, "", null); if (new_) n.Shut = n.ShutBefore = 1;
        var miller = n.Miller ??= Somebody(w, "miller", Hearth); miller.Holds = false; miller.Bow = 0; miller.Goal = null; if (new_ || In(miller.Feet).Z < 3.4f) { miller.Feet = miller.Before = Hearth; miller.Sits = true; } miller.Look = On(-5.2f, -.6f);
        n.Girl ??= Somebody(w, "suzu", Boards); if (Far(n.Girl.Feet, MillPond.Middle) > 14 && new_) n.Girl.Feet = n.Girl.Before = Boards; (n.Knocks, n.Sunk, n.Sandals) = (w.Fact("mill.stage") == "knocks" ? 3 : 0, 0, false);
    }
    /// <summary>On the pier, where it leaves the bank.</summary>
    private static Vector3 Boards => MillersDaughter.Bank is var p ? p with { Y = Ground.Floor(p + new Vector3(0, .6f, 0)) } : default;
    /// <summary>Where he sits in the dark, between the things that he has saved.</summary>
    private static Vector3 Hearth => On(-4.0f, -.5f);

    /// <summary>Somebody knocks, or lays a hand on his shoulder. The third time he comes out to see whether it is over, and then he stands at his door himself.</summary>
    internal static void Knock(ProjectGame w, bool shoulder = false)
    {
        var n = Of(w); n.Since = 0; if (shoulder) { n.Knocks = 3; w.Cue("cloth", n.Miller!.Feet, .6f); return; }
        n.Knocks++; w.Cue("knock", Board, .9f); if (n.Knocks < 3) w.Speak(n.Knocks == 1 ? "“Is it over?”" : "“Is it quiet?”", 200);
    }
    /// <summary>He is at his door in the evening. What is in the pond comes up to it and bows, because one does.</summary>
    internal static IEnumerable<Func<bool>> Exchange(ProjectGame w, Kappa k)
    {
        var n = Of(w); var miller = n.Miller!; var girl = n.Girl!; w.Hush(); yield return Wait(50); miller.Sits = false; yield return Wait(50); n.Shuts = false; w.Cue("door", Board, .9f); yield return () => n.Shut <= 0;
        yield return Go(miller, .8f, On(Middle, 2.7f), On(Middle, 4.55f)); miller.Look = MillPond.Middle; k.Pace = 1.25f; if (k.Mood == KappaMood.Lurk) { k.Go(KappaMood.Rise); w.Cue("splash", k.Feet, .5f); } var front = On(Middle - .2f, 6.6f); foreach (var p in new[] { Clear, Corner, On(Middle - .3f, 7.2f), front }) { k.Eyes = p + new Vector3(0, 1, 0); k.Beside = p; int t = 0; yield return () => { miller.Look = k.Feet; if (Far(girl.Feet, k.Feet) > 1.7f) girl.Goal = k.Feet; else girl.Goal = null; return Far(k.Feet, p) < .4f || ++t > 60 * 22; }; }
        k.Eyes = miller.Feet + new Vector3(0, 1.4f, 0); girl.Goal = null; girl.Look = miller.Feet; yield return Wait(70); w.Speak("“Good evening. You stand at your door.”", 260); yield return Wait(215);
        // It must, and so must he. Nobody has ever taught him another way.
        k.Acts("bow"); yield return Wait(95); yield return Bows(miller, .85f, 100, 60); k.Acts(null); girl.Look = k.Feet; yield return Wait(60);
    }
    /// <summary>Nobody has done anything. She puts her sandals side by side, takes its hand, and goes in.</summary>
    internal static IEnumerable<Func<bool>> Given(ProjectGame w, Kappa k)
    {
        var n = Of(w); var girl = n.Girl!; yield return Bows(girl, .8f, 40, 50); n.Sandals = true; w.Speak("She takes off her sandals and puts them side by side.", 260); yield return Wait(120);
        yield return Go(girl, .6f, k.Feet + Scale(Unit(Flat(girl.Feet - k.Feet)), .55f)); w.Cue("splash", girl.Feet, .25f); yield return Wait(70); k.Pace = .5f; k.Eyes = MillPond.Middle; k.Beside = MillPond.Middle; int t = 0;
        yield return () => { var side = Right(Unit(Flat(MillPond.Middle - k.Feet))); girl.Hurry = .5f; girl.Goal = k.Feet + Scale(side, .48f) + Scale(Unit(Flat(MillPond.Middle - k.Feet)), .3f); if (++t % 50 == 0) w.Cue("splash", girl.Feet, .2f); return Far(k.Feet, MillPond.Middle) < .45f || t > 60 * 20; }; girl.Goal = null; girl.Look = MillPond.Middle + new Vector3(-9, -1, -6);
        yield return Wait(60); yield return () => { n.Sunk = Math.Min(1.5f, n.Sunk + .55f / 60); k.Sunk = n.Sunk; if (n.Sunk is > .5f and < .51f) w.Cue("splash", girl.Feet, .3f); return n.Sunk >= 1.5f; }; n.Under = true; n.Girl = null; yield return Wait(170);
    }

    // ---------------------------------------------------------------- afterwards

    /// <summary>What is played at this hour, long after the contract.</summary>
    private static string Scene_(ProjectGame w)
    {
        if (!Over(w)) return ""; string end = Mill(w) == "settled" && w.Fact("mill.suzu") is { Length: > 0 } how ? how : Mill(w); bool same = Same(w); float hour = w.Hour; if (!same && Tale.Quiet.Here(w)) return "";
        if (UnderDam.Comes(w)) return end is "killed" or "bound" ? "finds" : "fetches"; if (end == "free") return hour is > 19.8f or < 4.8f || same && hour is > 17 or < 5 ? "treads" : "";
        if (same) return end == "given" ? "gone" : "home";
        return hour is > 18.1f and < 19.95f ? end switch { "killed" => "bows", "bound" => "lays", "given" => "goes", _ => "thanks" } : end == "given" && hour is >= 19.95f or < 5.2f ? "gone" : "";
    }
    private static IEnumerable<Func<bool>> Tell(ProjectGame w, Now n, string scene) => scene switch { "treads" => Treads(w, n), "home" => Home(w, n), "gone" => Gone(n), "bows" => Bow(w, n), "lays" => Lays(w, n), "goes" => Goes(w, n), "thanks" => Thanks(w, n), "fetches" => Fetches(w, n), "finds" => Finds(w, n), _ => [] };

    /// <summary>What stands at his door in the evening is what it may have. This time it is a pair of sandals, and he sees who comes for them.</summary>
    private static IEnumerable<Func<bool>> Fetches(ProjectGame w, Now n)
    {
        bool hers = w.Fact("mill.suzu") == "given"; n.Shuts = true; var it = n.It = new(new(), MillPond.Middle, Clear - MillPond.Middle); w.Cue("splash", MillPond.Middle, .6f); if (hers) { n.Girl = Somebody(w, "suzu", MillPond.Middle); n.Girl.Feet = n.Girl.Before = MillPond.Middle + new Vector3(.7f, 0, .2f); n.Sunk = 1.2f; }
        foreach (var p in new[] { Clear, Corner, On(Middle - .3f, 7.2f), On(Middle - .2f, 5.6f) })
        {
            it.Goal = p; int t = 0; yield return () => { if (n.Girl is { } g) { n.Sunk = Math.Max(0, n.Sunk - .55f / 60); g.Look = it.Feet; g.Hurry = 1.05f; g.Goal = Far(g.Feet, it.Feet) > 1.5f ? it.Feet : null; } return it.Goal == null || Far(it.Feet, p) < .4f || ++t > 60 * 24; };
        }
        it.Goal = null; it.Toward = On(Middle, 3.7f); if (n.Girl is { } waits) (waits.Goal, waits.Look) = (null, it.Feet); yield return Wait(50); it.Do("nod"); yield return Wait(120);
        // It sits down on the step and looks whether anything has come loose.
        it.Goal = On(Middle - .1f, 4.75f); yield return () => it.Goal == null || Far(it.Feet, On(Middle - .1f, 4.75f)) < .4f; it.Goal = null; it.Do("sews"); UnderDam.Of(w).Lifted = true; w.Cue("cloth", it.Feet, .4f); yield return Wait(150);
        var miller = n.Miller = Somebody(w, "miller", Inside); miller.Look = it.Feet; n.Shuts = false; w.Cue("door", Board, .7f); yield return () => n.Shut <= 0; it.Watch = miller.Feet + new Vector3(0, 1.4f, 0); yield return Go(miller, .7f, On(Middle + .3f, 2.8f), On(Middle + .45f, 3.75f)); miller.Look = it.Feet; yield return Wait(100);
        w.Speak("“Those are my son's,” says the miller.", 230); yield return Wait(260); it.Watch = miller.Feet + new Vector3(0, 1.4f, 0); w.Speak("“He grows,” it says. “I ask his sister for her foot, every summer.”", 330); yield return Wait(380);
        yield return Bows(miller, 1.0f, 230, 80); it.Do("nod"); yield return Wait(130); UnderDam.Ends(w, "fetched");
        if (n.Girl is { } girl) { yield return Go(girl, .8f, On(Middle - .75f, 5.1f), On(Middle - .5f, 2.8f), Inside); n.Girl = null; miller.Look = In_; yield return Wait(60); }
        miller.Look = MillPond.Middle; foreach (var p in new[] { On(Middle - .3f, 7.2f), Corner, Clear, MillPond.Middle }) { it.Goal = p; it.Watch = null; int t = 0; yield return () => it.Goal == null || Far(it.Feet, p) < .5f || ++t > 60 * 24; } w.Cue("splash", MillPond.Middle, .5f); n.It = null; UnderDam.Of(w).Lifted = false; yield return Wait(240); yield return Go(miller, .7f, On(Middle, 2.8f), Inside); n.Miller = null;
    }
    private static Vector3 In_ => On(Middle, 1.5f);
    /// <summary>Nobody is left who could come for them.</summary>
    private static IEnumerable<Func<bool>> Finds(ProjectGame w, Now n)
    {
        n.Shuts = true; yield return Wait(120); var miller = n.Miller = Somebody(w, "miller", Inside); n.Shuts = false; w.Cue("door", Board, .7f); yield return () => n.Shut <= 0; var step = On(Middle, 4.25f); yield return Go(miller, .7f, On(Middle, 2.8f), On(Middle, 3.6f)); miller.Look = step; yield return Wait(140);
        int t = 0; yield return () => { t++; miller.Bow = 1.0f * Easing.Smooth(Math.Clamp(t / 60f, 0, 1)); return t > 80; }; UnderDam.Of(w).Lifted = true; miller.Holds = true; w.Cue("cloth", step, .4f); t = 0; yield return () => { t++; miller.Bow = 1.0f * (1 - Easing.Smooth(Math.Clamp(t / 90f, 0, 1))); return t > 90; };
        miller.Look = default; yield return Wait(130); w.Speak("“The soles are new,” says the miller.", 220); yield return Wait(300); miller.Look = MillPond.Middle; yield return Wait(200); w.Speak("“They are new every year,” he says, to nobody.", 240); yield return Wait(420);
        yield return Go(miller, .6f, On(Middle, 2.8f), Inside); UnderDam.Ends(w, "kept"); UnderDam.Of(w).Lifted = false; n.Miller = null;
    }

    /// <summary>After the fight he opens the shutter, sees that it is quiet, and lets her in.</summary>
    private static IEnumerable<Func<bool>> Home(ProjectGame w, Now n)
    {
        if (n.Miller is not { } miller || n.Girl is not { } girl) { (n.In, n.Dark) = (Things, false); n.Miller = n.Girl = null; yield break; }
        girl.Goal = null; girl.Look = MillPond.Middle; yield return Wait(400); miller.Sits = false; n.Dark = false; yield return Wait(60); n.Shuts = false; w.Cue("door", Board, .8f); yield return () => n.Shut <= 0; yield return Go(miller, .8f, On(Middle, 2.7f), On(Middle + .5f, 4.3f)); miller.Look = girl.Feet;
        yield return Go(girl, .8f, Far(girl.Feet, Front) > 4 ? [Clear, Corner, On(Middle - .5f, 6), Front] : [Front]); girl.Look = miller.Feet; miller.Look = girl.Feet; yield return Wait(200); yield return Go(girl, .8f, On(Middle - .3f, 2.8f), Inside); n.Girl = null; miller.Look = MillPond.Middle; yield return Wait(120); yield return Go(miller, .8f, On(Middle, 2.7f), Inside);
        yield return () => !Doorway(w.Hunter.Feet); n.Shuts = true; w.Cue("door", Board, .8f); n.Miller = null;
    }
    private static IEnumerable<Func<bool>> Gone(Now n) { n.Under = true; n.Girl = null; n.Sandals = true; if (n.Miller is { } m && m.Sits) { yield return () => false; } n.Miller = null; }
    /// <summary>Every evening she stands on the bank, bows, and waits for as long as a bow takes. Then she goes home.</summary>
    private static IEnumerable<Func<bool>> Bow(ProjectGame w, Now n)
    {
        var girl = n.Girl = Somebody(w, "suzu", On(3.2f, 6.4f)); yield return Go(girl, .8f, Clear, MillersDaughter.Bank); girl.Look = MillPond.Middle; yield return Wait(200); yield return Bows(girl, .9f, 130, 55); yield return Wait(290); yield return Go(girl, .7f, Clear, On(.5f, 6.4f), On(3.2f, 6.4f)); n.Girl = null;
    }
    /// <summary>She brings what she has always brought to the stone under the trees, and counts what is still there.</summary>
    private static IEnumerable<Func<bool>> Lays(ProjectGame w, Now n)
    {
        var girl = n.Girl = Somebody(w, "suzu", On(3.2f, 6.4f)); girl.Holds = true; n.Bites = 1; yield return Go(girl, .9f, Clear, Ground.On(MillPond.Middle + new Vector3(-1, 0, 13.6f)), Ground.On(MillPond.Middle + new Vector3(-14, 0, 14.6f)), Kneels); girl.Look = Stone; girl.Sits = true; yield return Wait(110);
        n.Bites = 0; girl.Holds = false; w.Facts["mill.laid"] = $"{Laid(w) + 1}"; w.Cue("wood", Stone, .12f); yield return Wait(420); girl.Sits = false; yield return Wait(70); yield return Bows(girl, .5f, 50); yield return Go(girl, .7f, Ground.On(MillPond.Middle + new Vector3(-14, 0, 14.6f)), Ground.On(MillPond.Middle + new Vector3(-1, 0, 13.6f)), Clear, On(3.2f, 6.4f)); n.Girl = null;
    }
    internal static int Laid(ProjectGame w) => int.TryParse(w.Fact("mill.laid"), out int n) ? n : 0;
    internal static Vector3 Stone => Ground.On(MillPond.Middle + new Vector3(MillersDaughter.Mound.X, 0, MillersDaughter.Mound.Y)); private static Vector3 Kneels => Ground.On(Stone + new Vector3(.95f, 0, -.55f));
    /// <summary>In the evening she goes back. Her sandals stand on the pier until the morning.</summary>
    private static IEnumerable<Func<bool>> Goes(ProjectGame w, Now n)
    {
        var girl = n.Girl = Somebody(w, "suzu", On(3.2f, 6.4f)); yield return Go(girl, .8f, Clear, MillersDaughter.Bank); girl.Look = On(Middle, 4); yield return Wait(160); girl.Look = MillPond.Middle; yield return Bows(girl, .8f, 40, 50); n.Sandals = true; yield return Go(girl, .5f, MillPond.Middle);
        yield return () => { n.Sunk = Math.Min(1.5f, n.Sunk + .55f / 60); return n.Sunk >= 1.5f; }; w.Cue("splash", MillPond.Middle, .2f); n.Under = true; n.Girl = null;
    }
    /// <summary>They have turned the wheel, and he has to say it. Every evening.</summary>
    private static IEnumerable<Func<bool>> Thanks(ProjectGame w, Now n)
    {
        var girl = n.Girl = Somebody(w, "suzu", On(3.2f, 6.4f)); var it = n.It = new(new(), Beside_(-.8f, .9f), Watermill.Hub - Beside_(-.8f, .9f)) { Act = "peek" }; yield return Go(girl, 1.1f, Clear, Beside_(-.95f, -.1f)); girl.Look = Watermill.Hub with { Y = girl.Feet.Y }; yield return Wait(200);
        var miller = n.Miller = Somebody(w, "miller", Inside); var stands = Beside_(-3.4f, 1.6f); yield return Go(miller, .8f, In(miller.Feet).Z < 3.6f ? [On(Middle, 2.9f), Front, On(.5f, 6.4f), stands] : [On(.5f, 6.4f), stands]); miller.Look = it.Feet; yield return Wait(110); it.Watch = miller.Feet + new Vector3(0, 1.4f, 0); it.Toward = miller.Feet; girl.Look = miller.Feet; yield return Wait(90);
        yield return Bows(miller, .7f, 70, 60); if (Far(w.Hunter.Feet, miller.Feet) < 16) w.Speak("“Thank you,” says the miller, to the wheel.", 230); it.Do("nod"); yield return Wait(170); it.Do("peek"); it.Watch = null; it.Toward = Watermill.Hub; girl.Look = Watermill.Hub with { Y = girl.Feet.Y }; yield return Go(miller, .8f, On(.5f, 6.4f), On(3.4f, 5.4f)); n.Miller = null; yield return Wait(900);
        yield return Go(girl, .9f, Clear, On(3.2f, 6.4f)); n.Girl = null; it.Goal = MillPond.Middle; yield return () => Far(it.Feet, MillPond.Middle) < 1; n.It = null;
    }
    private static Vector3 Beside_(float along, float out_) => Watermill.Beside(along, out_);
    /// <summary>What stood at his door that evening was himself. Since then he walks on the wheel at night, and what sits on the dam counts with him.</summary>
    private static IEnumerable<Func<bool>> Treads(ProjectGame w, Now n)
    {
        bool sees = n.Miller != null && n.It != null; var up = Watermill.Top; var foot = Beside_(-1.3f, 1.9f); n.Shuts = false; n.Dark = true; n.In = 0; var it = n.It ??= new(new(), Sits, up - Sits); var miller = n.Miller ??= Somebody(w, "miller", up);
        if (sees)
        {
            // The first time one can watch how he gets there. She goes to bed.
            it.Goal = Clear; yield return Wait(70); if (n.Girl is { } girl) girl.Look = miller.Feet; it.Via = Sits; miller.Look = Watermill.Hub; int t = 0; var home = n.Girl is { } g ? Go(g, .8f, In(g.Feet).Z > 9 ? [Clear, Corner, On(Middle, 5.2f), On(Middle, 2.7f), Inside] : [On(Middle, 5.2f), On(Middle, 2.7f), Inside]) : null; var goes = Go(miller, .8f, On(Middle + 1, 6.6f), Corner, Clear, foot); bool there = false;
            yield return () => { if (home?.Invoke() == true) { home = null; n.Girl = null; } if (!there) there = goes(); return there && home == null || ++t > 60 * 40; }; n.Girl = null; n.Climbs = true; var from = miller.Feet; t = 0; w.Cue("wood", foot, .5f);
            yield return () => { float a = Math.Min(1, ++t / 230f), high = Easing.Smooth(Math.Min(1, a * 1.25f)), over = Easing.Smooth(Math.Clamp((a - .45f) / .55f, 0, 1)); if (t % 58 == 0) w.Cue("wood", miller.Feet, .35f); miller.Feet = Mix(from, up, over) with { Y = Mix(from.Y, up.Y, high) }; miller.Look = Watermill.Hub + Scale(Watermill.Faces, 9); return a >= 1; };
        }
        n.Climbs = true; n.Girl = null; n.Treads = .65f; miller.Feet = miller.Before = up; miller.Ahead = Watermill.Faces; miller.Look = up + Scale(Watermill.Faces, 6) + new Vector3(0, -1.6f, 0); it.Goal = null; if (!sees) it.Feet = Sits; it.Toward = up; it.Watch = up + new Vector3(0, 1, 0); it.Do("eat"); bool said = false;
        yield return () => { if (!said && Far(w.Hunter.Feet, Sits) < 9 && w.VoiceTicks <= 0) { said = true; w.Speak("“Thirty-eight,” it says, and bites.", 200); } if (it.Goal == null && it.Act != "eat") it.Do("eat"); return false; };
    }
    /// <summary>On the dam, with a view of the wheel.</summary>
    internal static Vector3 Sits => Ground.On(MillPond.Middle + new Vector3(9.4f, 0, 12.6f));

    // ---------------------------------------------------------------- for others

    /// <summary>Where a line comes from that is said here.</summary>
    internal static Vector3? Mouth(ProjectGame w, string text) => Far(w.Hunter.Feet, MillPond.Middle) > 60 ? null : text switch
    {
        "“Is it over?”" or "“Is it quiet?”" => Board, "“Those are my son's,” says the miller." or "“The soles are new,” says the miller." or "“They are new every year,” he says, to nobody." => Of(w).Miller?.Feet + new Vector3(0, 1.45f, 0), "“He grows,” it says. “I ask his sister for her foot, every summer.”" => Of(w).It?.Motion.Now.Skull, "“Good evening. You stand at your door.”" => w.Foes.OfType<Kappa>().FirstOrDefault()?.Head, "“Thirty-eight,” it says, and bites." => Of(w).It?.Motion.Now.Skull, "“Thank you,” says the miller, to the wheel." => Of(w).Miller?.Feet + new Vector3(0, 1.45f, 0), _ => null
    };
    /// <summary>For pictures: millhouse:day, and afterwards millhouse:killed, bound, settled, free or given, each at an hour of its own. The evening itself is hunt:mill:evening@15 and hunt:mill:dusk@20.1, with @mill.stage=knocks he comes out at once.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : "day"; Vector3 at = Log, look = Front; (w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["hunt.suzu"], w.Facts["mill.terms"]) = ("none", "none", "none", "quiet");
        if (how is "killed" or "bound" or "settled" or "free" or "given") { (w.Facts["hunt.mill"], w.Facts["mill.night"], w.Facts["mill.paid"]) = (how is "free" or "given" ? "settled" : how, "over", "1"); if (how is "free" or "given") w.Facts["mill.suzu"] = how; if (how == "bound") { w.Facts["mill.laid"] = "2"; at = Stone + new Vector3(3.2f, 0, -1.6f); look = Stone; } if (how == "free") look = Watermill.Hub; }
        return (at, Math.Atan2(at.X - look.X, at.Z - look.Z));
    }

    // ---------------------------------------------------------------- one tick

    internal static void Tick(ProjectGame w)
    {
        var n = Of(w); n.Since++; if (Mill(w) == "evening") Sun(w, n);
        if (!Plays(w))
        {
            string scene = Scene_(w); if (scene != n.Scene) { n.Scene = scene; if (scene == "" || scene != "treads" && scene != "home" && scene != "gone") { if (scene != "fetches" && scene != "finds") UnderDam.Of(w).Lifted = false; n.Miller = n.Girl = null; n.It = null; } (n.Climbs, n.Treads) = (false, 0); if (scene != "gone" && scene != "") n.Under = false; if (scene != "goes" && scene != "gone") (n.Sandals, n.Sunk) = (false, 0); n.Bites = 0; n.Story = Tell(w, n, scene).GetEnumerator(); n.Doing = scene; if (!n.Story.MoveNext()) n.Story = null; }
            for (int i = 0; i < 4 && n.Story != null && n.Story.Current(); i++) if (!n.Story.MoveNext()) n.Story = null;
            // By night the house is closed, by day it is open, and what belongs before the door stands there again.
            if (scene is "" or "bows" or "lays" or "goes" or "thanks") { n.Shuts = (w.Hour is > 20.3f or < 5.2f) && !UnderDam.Open(w); n.Dark = false; n.In = 0; n.Holds = -1; if (scene == "") (n.Miller, n.Girl, n.It) = (null, null, null); }
        }
        n.ShutBefore = n.Shut; n.Shut = Math.Clamp(n.Shut + (n.Shuts ? 1 : -1) / 95f, 0, 1);
        if (!n.Climbs) n.Miller?.Tick(); else if (n.Miller != null && n.Treads > 0) n.Miller.Before = n.Miller.Feet; n.Girl?.Tick(); if (n.Girl is { } girl && n.Sunk > 0) girl.Feet.Y = Ground.Height(girl.Feet.X, girl.Feet.Z) - n.Sunk; n.It?.Tick(w);
        // The board is in the way of whoever walks. One gets out through the paper door on the veranda.
        if (n.Shut > .6f) { var (x, z) = In(w.Hunter.Feet); float off = z - 3.72f; if (MathF.Abs(x - Middle) < .98f && MathF.Abs(off) < .34f && w.Hunter.Feet.Y < Front.Y + 2) { var out_ = Unit(Flat(On(Middle, 5) - On(Middle, 4))); w.Hunter.Shove(Scale(out_, (off < 0 ? -1 : 1) * (.34f - MathF.Abs(off)))); } }
    }
}

/// <summary>What lives in the pond, once nobody fights it any more. It walks, looks and bows, and has no body for the rules.</summary>
internal sealed class Neighbour(KappaMotion motion, Vector3 feet, Vector3 ahead)
{
    public readonly KappaMotion Motion = motion; public Vector3 Feet = feet, Before = feet, Ahead = Unit(Flat(ahead)); public Vector3? Goal, Via, Watch; public Vector3 Toward = feet + ahead; public string Act = "mind"; public int Since, Age;
    public void Do(string act) => (Act, Since) = (act, 0);
    public void Tick(ProjectGame w)
    {
        Before = Feet; Age++; Since++; if (Goal is { } to) { if (Far(to, Feet) < .35f) (Goal, Via) = (Via, null); else { Ahead = Turn(Ahead, Unit(Flat(to - Feet)), .09f); Feet = Ground.Walk(Feet, Scale(Ahead, 1.15f / 60), .25f); } }
        else if (Far(Toward, Feet) > .3f) Ahead = Turn(Ahead, Unit(Flat(Toward - Feet)), .06f);
        float low = Feet.Y = Math.Max(Ground.Floor(Feet), MillPond.Depth(Feet, 0) > 0 ? MillPond.Level - .55f : -999); Motion.Full = Math.Min(1, Motion.Full + .002f); Motion.Tick(Feet, Ahead, Goal != null ? "stand" : Act, Goal != null ? Age : Since, Watch, p => Math.Max(Ground.Height(p.X, p.Z), low - .12f));
        if (Motion.Trod >= 0) w.Cue("kappa-foot", Feet, .5f);
    }
}
