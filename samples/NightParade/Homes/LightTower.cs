using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Folk;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Homes;

/// <summary>
/// The light of Amagaura, for the hands. One climbs the ladder rung by rung, and by day one sees from up there where one has never been. Nobody keeps the lamp: five houses take a night each, and the sixth line of the list is
/// scratched out. In that night it is dark. Once the ladle is lent, somebody may light it: oil, a spark between two gusts, and then the shutter, which goes where one looks. Far out a boat rows to where the light lies on the
/// water, and what puts its head up beside it does not like the light at all.
/// Facts: "tower.nights" counts the evenings, "tower.first" is the evening from which they are counted, "tower.jar", "tower.oil", "tower.lit" and "tower.led" hold the evening in which it happened, "tower.gift" the one after which
/// something hangs on the ladder, and "tower.read" is that one knows the list.
/// </summary>
internal static class LightTower
{
    private const float Grand = Harbour.Grand, Deck = Harbour.Deck, Foot = Harbour.Foot, Lying = 1.62f; private const int Pours = 130, Every = 6;
    private static readonly Vector3 Low = new(0, .05f, -4.45f), Ledge = new(0, Foot + .05f, -2.52f), Top = new(0, Deck + .02f, -2.42f), In = new(0, Deck + .07f, -1.40f);
    private static readonly Vector3 Rack = new(.72f, Deck + .92f, -1.02f), Dish = new(.12f, Deck + .95f, -1.0f), Bar = new(0, Deck + .95f, 1.02f), Pushes = new(0, Deck + .07f, 1.38f), Jug = new(1.25f, .05f, -3.95f);
    private static Vector3 At(Vector3 p) => Harbour.Up(p.X, p.Y, p.Z);

    private sealed class Now
    {
        /// <summary>Metres up the way: over the steps of stone, up the ladder, and over the edge. Less than zero for whoever is not on it.</summary>
        public float Up = -1; public int Goes; public float Move, Hour = float.NaN; public bool Holds; public int Since, Pour, Sparks, Look, Seen = -1, Late; public float Rung, Tilt = float.NaN;
        public Vector3 Spot, SpotBefore; public bool Shines; public float Turned;
        // The boat of whoever is late, and what swims there.
        public int Out = -1, Stuck, Horn, Wait; public Vector3 Boat, BoatBefore; public float Heads, HeadsBefore, Fast, Rowed; public bool Lands; public float Narrow, NarrowBefore; public readonly Head[] Sea = [new(), new()];
    }
    private sealed class Head { public Vector3 At; public float Up, Before; public int Rests = 500, Lit; public bool Down = true, Holds; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => Games.Remove(w);
    private static int Number(ProjectGame w, string fact, int none = 0) => int.TryParse(w.Fact(fact), out int n) ? n : none;

    // ---------------------------------------------------------------- the nights

    private static int Night(ProjectGame w) => Number(w, "tower.nights"); private static bool Dusk(ProjectGame w) => w.Hour is > 17.1f or < 5.4f;
    /// <summary>Whether this is the night that belongs to nobody.</summary>
    private static bool Nobodys(ProjectGame w) { int n = Night(w), first = Number(w, "tower.first", Every - 1); return n >= first && (n - first) % Every == 0; }
    private static bool Tonight(ProjectGame w, string fact) => Number(w, fact, -1) == Night(w);
    /// <summary>1 while its lamp burns in the dark, whoever has lit it, and 0 in the night when nobody has.</summary>
    internal static float Burns(ProjectGame w) => Nobodys(w) && !Tonight(w, "tower.lit") ? 0 : 1;
    /// <summary>Before the end of the ladle nobody lights it, for those in the boat go to a light.</summary>
    private static bool May(ProjectGame w) => w.Chapter == Chapter.Free && Lend.Done(w) != "" && !Lend.Night(w) && w.Running == null && w.Rival == null;
    private static bool Calls(ProjectGame w) => May(w) && Dusk(w) && Burns(w) == 0;

    // ---------------------------------------------------------------- the way up

    private static float Stone => Vector3.Distance(Low, Ledge) * Grand; private static float Ladder => Vector3.Distance(Ledge, Top) * Grand; private static float All => Stone + Ladder + Vector3.Distance(Top, In) * Grand;
    private static Vector3 Way(float s) { s /= Grand; float a = Stone / Grand, b = Ladder / Grand; return s < a ? Vector3.Lerp(Low, Ledge, s / a) : s < a + b ? Vector3.Lerp(Ledge, Top, (s - a) / b) : Vector3.Lerp(Top, In, Math.Clamp((s - a - b) / Vector3.Distance(Top, In), 0, 1)); }
    internal static bool Above(ProjectGame w) { var h = w.Hunter.Feet; return h.Y > At(new(0, Deck - .3f, 0)).Y && Far(h, At(In with { Z = 0 })) < 2.8f * Grand; }
    /// <summary>1 on the way up, -1 on the way down, and 0 for whoever is not on the ladder.</summary>
    internal static int Climbs(ProjectGame w) => Of(w) is { Up: >= 0 } n ? n.Goes : 0;
    /// <summary>Where the ladder ends up there, or the next point round the room of the lamp on the way to it.</summary>
    internal static Vector3 Leaves(ProjectGame w, out bool there)
    {
        var lamp = Harbour.LampAt; var o = Flat(w.Hunter.Feet - lamp); var to = At(new(0, Deck + .55f, -2.0f)); var a = Flat(to - lamp); double turn = Math.IEEERemainder(Math.Atan2(a.X, a.Z) - Math.Atan2(o.X, o.Z), 2 * Math.PI); there = Math.Abs(turn) < .6; return there ? to : w.Hunter.Feet + Scale(Unit(new Vector3(o.Z, 0, -o.X)), Math.Sign(turn) * 2) - Scale(Unit(o), .06f);
    }
    private static void Climb(ProjectGame w, Now n)
    {
        var h = w.Hunter; if (n.Up < 0) return; h.Seated = true; h.Low = Lying; h.FeetBefore = h.Feet; if (w.Rival != null && n.Up < 2) { Off(w, n, Low); return; }
        bool rungs = n.Up > Stone && n.Up < Stone + Ladder; float beat = MathF.Sin(n.Rung * MathF.PI), fast = (n.Since < 30 && n.Move * n.Goes < 0 ? 0 : n.Move) * (rungs ? 1.5f * (.35f + .65f * MathF.Abs(beat)) : 1.9f) / 60; n.Up += fast; n.Rung += MathF.Abs(fast) / (rungs ? Harbour.Rung * 2 * Grand : .62f); if (n.Rung >= 1) { n.Rung -= 1; w.Cue(n.Up < Stone ? "tower-deck" : "tower-rung", h.Feet, rungs ? 1 : .6f); if (rungs) h.Shake = MathF.Max(h.Shake, .05f); }
        if (n.Up <= 0) { Off(w, n, Low); return; } if (n.Up >= All) { Off(w, n, In); return; }
        // Between two rungs the body hangs a little lower, and to the side of the hand that holds.
        h.Feet = At(Way(n.Up)); if (rungs) { int side = (int)(n.Up / (Harbour.Rung * 2 * Grand)) % 2 * 2 - 1; h.Feet += new Vector3(0, -.035f * (1 - MathF.Abs(beat)), 0) + (At(new(.02f * side, 0, 0)) - At(default)) * MathF.Abs(beat); }
        // One looks at the ladder at first. After that the head is free, or nobody would see the bay come up behind the roofs.
        if (n.Since < 40) { var to = At(new(0, 0, 0)) - h.Feet; h.Yaw += Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, 2 * Math.PI) * .10; }
    }
    private static void Off(ProjectGame w, Now n, Vector3 where) { var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = At(where) is var p && where.Y < 1 ? Ground.On(p) : p with { Y = Ground.Floor(p + new Vector3(0, .2f, 0)) }; n.Up = -1; n.Goes = 0; n.Move = 0; n.Since = 0; w.Cue("tower-deck", h.Feet, .8f); }
    private static void Start(ProjectGame w, bool up) { var n = Of(w); (n.Up, n.Goes, n.Since, n.Rung) = (up ? .02f : All - .02f, up ? 1 : -1, 0, 0); w.Hunter.Seated = true; w.Hunter.Low = Lying; if (w.Fact("tower.climbed") == "") { w.Facts["tower.climbed"] = "1"; w.Tell("Forward climbs, and back goes down.", 260); } }

    // ---------------------------------------------------------------- each tick

    /// <summary>Whether the press was taken: with both hands at the shutter only letting go is left.</summary>
    public static bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); n.Move = Math.Clamp((float)input.MoveY, -1, 1); if (!n.Holds) return n.Up >= 0 && (input.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact)) != 0;
        if (n.Since > 20 && ((input.Pressed & PlayerButtons.Interact) != 0 || MathF.Abs((float)input.MoveX) + MathF.Abs((float)input.MoveY) > .3f)) { n.Holds = false; n.Since = 0; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; w.Cue("tower-shuts", At(Bar), .8f); } return true;
    }
    public static void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter;
        // An evening is an evening, whether one has slept through the day or not.
        if (!float.IsNaN(n.Hour) && n.Hour < 17 && (w.Hour >= 17 || w.Hour < n.Hour - 1)) w.Facts["tower.nights"] = (Night(w) + 1).ToString(); n.Hour = w.Hour;
        if (w.Tick % 60 == 0 && w.Fact("tower.first") == "" && Lend.Done(w) != "") w.Facts["tower.first"] = (Night(w) + 1).ToString();
        if (!float.IsNaN(n.Tilt) && w.Tick < 40) h.Pitch = h.PitchBefore = n.Tilt;
        if (Far(h.Feet, At(default)) > 190) { if (n.Out >= 0) n.Out = -1; n.Shines = false; return; } n.Since = Math.Min(n.Since + 1, 9999); Climb(w, n); bool above = Above(w);
        if (above && n.Up < 0 && !n.Holds && w.Tick % 27 == 0 && Length(Flat(h.Feet - h.FeetBefore)) > .02f) w.Cue("tower-deck", h.Feet, .7f);
        if (n.Pour > 0 && --n.Pour == 0) { w.Facts["tower.oil"] = Night(w).ToString(); w.Facts.Remove("tower.jar"); }
        // The wind goes three seconds out of five, and one hears it come.
        if (above && Tonight(w, "tower.oil") && Burns(w) == 0) { if (w.Tick % Gust == 0) w.Cue("wind-gust", At(new(1.6f, Deck + 1, -1.6f)), .5f); } else n.Sparks = 0;
        Look(w, n, above); Shutter(w, n); Late(w, n);
    }

    private const int Gust = 300, Blows = 185; private static bool Windy(ProjectGame w) => w.Tick % Gust < Blows;
    private static void Strike(ProjectGame w)
    {
        var n = Of(w); var at = At(Dish); w.Cue("tower-strike", at, 1); w.Cue("splinters", at, .25f); if (Windy(w)) { n.Sparks = 0; w.Tell("The wind takes it. Strike when it holds its breath.", 200); return; }
        if (++n.Sparks < 2) { w.Tell("It glows. Once more.", 120); return; } n.Sparks = 0; w.Facts["tower.lit"] = Night(w).ToString(); w.Cue("tower-catches", at, 1); w.Cue("tower-shines", at, 1); n.Wait = 200; n.Out = -1; w.Hunter.Shake = MathF.Max(w.Hunter.Shake, .15f);
    }

    private const string Rock = "rock"; private static bool Known(ProjectGame w, string place) => place == Rock ? w.Fact("tower.rock") != "" || w.Fact("rock.end") != "" : w.Fact("told." + place) != "" || w.Fact("seen." + place) != ""; private static Vector3 Lies(string place) => place == Rock ? DryStep.Middle : Isle.Of(place).At;
    /// <summary>What lies in the land around, for whoever looks at it for a second from up here: a line, and what is written on the map.</summary>
    private static readonly (string Place, string Says, string Note)[] Views =
    [
        ("fireflies", "In the north a red gate stands alone in a wet meadow, and behind it stands nothing.", "A gate in a wet meadow.\nSeen from the light tower"),
        ("umbrellas", "On the rise in the west stand red umbrellas, one over the other, as high as a house.", "Umbrellas as high as a house.\nSeen from the light tower"),
        (Rock, "Out in the bay a gate stands in the sea, before a rock with a stair. Only a boat goes there.", ""),
    ];
    private static void Look(ProjectGame w, Now n, bool above)
    {
        if (!above || w.Hour is < 5.8f or > 18.2f || w.Chapter != Chapter.Free) { n.Look = 0; return; }
        if (n.Seen != -2) { n.Seen = -2; int left = Views.Count(v => !Known(w, v.Place)); if (left > 0) w.Tell(left > 1 ? "Look round from up here. There are places where you have never been." : "Look round from up here. There is a place where you have never been.", 300); }
        var eye = w.Hunter.Sight; int best = -1; for (int i = 0; i < Views.Length; i++) { var id = Views[i].Place; if (Known(w, id)) continue; var to = Unit(Flat(Lies(id) - w.Hunter.Eyes)); if (Dot(to, Unit(Flat(eye))) > .990f) best = i; }
        if (best < 0) { n.Look = 0; return; } if (++n.Look < 50) return; n.Look = 0; if (Views[best].Place == Rock) w.Facts["tower.rock"] = "1"; else Tale.Heard.Tell(w, Views[best].Place, Views[best].Note); w.Tell(Views[best].Says, 420);
    }

    // ---------------------------------------------------------------- the shutter

    private const float Near = 24, Reach = 215;
    private static bool Shining(ProjectGame w) => Harbour.Lit(w) > .3f;
    private static void Shutter(ProjectGame w, Now n)
    {
        n.SpotBefore = n.Spot; n.NarrowBefore = n.Narrow; n.Narrow += ((n.Holds ? 1 : 0) - n.Narrow) * .045f; if (n.Narrow < .002f) n.Narrow = 0; if (!Shining(w)) { n.Shines = false; if (n.Holds) { n.Holds = false; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; } return; }
        var lamp = Harbour.LampAt; float sea = Tides.Level(w); if (!n.Holds) return; var h = w.Hunter; h.Seated = true; h.Low = Lying; h.FeetBefore = h.Feet; h.Feet = Mix(h.Feet, At(Pushes), .12f); h.Pitch = Math.Clamp(h.Pitch, -.75, -.075);
        // Where one looks, there it goes. It is made of oak, so it takes its time.
        var sight = h.Sight; float far = Math.Clamp((h.Eyes.Y - sea) / MathF.Max(.02f, -sight.Y) * MathF.Sqrt(MathF.Max(0, 1 - sight.Y * sight.Y)), Near, Reach), was = Far(n.Spot, lamp); var seen = Unit(Flat(sight)); var goes = Unit(Flat(n.Spot - lamp)); double turn = Math.IEEERemainder(Math.Atan2(seen.X, seen.Z) - Math.Atan2(goes.X, goes.Z), 2 * Math.PI);
        float most = .62f / 60, by = (float)Math.Clamp(turn * .09, -most, most); double to = Math.Atan2(goes.X, goes.Z) + by; was += Math.Clamp((far - was) * .06f, -.9f, .9f); n.Spot = (lamp + new Vector3((float)Math.Sin(to), 0, (float)Math.Cos(to)) * was) with { Y = sea };
        n.Turned += MathF.Abs(by); if (n.Turned > .30f) { n.Turned = 0; w.Cue("tower-shutter", At(Bar), .5f + .5f * MathF.Min(1, MathF.Abs(by) / most)); }
    }
    private static void Hold(ProjectGame w) { var n = Of(w); n.Holds = true; n.Since = 0; if (!n.Shines) { n.Shines = true; n.Spot = n.SpotBefore = (Harbour.LampAt + Scale(Bay.Out, 60)) with { Y = Tides.Level(w) }; w.Cue("tower-shines", At(Bar), .8f); } w.Cue("tower-shutter", At(Bar), 1); w.Hunter.Seated = true; w.Hunter.Low = Lying; if (w.Fact("tower.held") == "") { w.Facts["tower.held"] = "1"; w.Tell("The light goes where you look. Step back to let go.", 260); } }

    /// <summary>Whoever holds the light over the water narrows the eyes, and sees far.</summary>
    internal static float Lens(ProjectGame w, float blend) { var n = Of(w); return 1 - .60f * Easing.Smooth(float.Lerp(n.NarrowBefore, n.Narrow, blend)); }

    // ---------------------------------------------------------------- who is late

    private static readonly Vector3 From = new(-138, 0, 778), Sand = Amagaura.On(-13, 0, -19.5f); private const float Rows = 2.9f, Eyes_ = 8.0f, Grabs = 7.6f;
    private static bool Shallow(Vector3 p, float sea)
    {
        if (Ground.Height(p.X, p.Z) > sea - .75f || Far(p, DryStep.Middle) < 11.5f || Far(p, DryStep.On(0, 0, DryStep.Gate)) < 4.5f) return true; var o = p - Amagaura.On(0, 0, 0); float x = Dot(o, new Vector3(Bay.Out.Z, 0, -Bay.Out.X)), z = Dot(o, Bay.Out); return MathF.Abs(x) < 6.2f && z < 2.5f && z > -Pier.Long - 1;
    }
    private static void Late(ProjectGame w, Now n)
    {
        n.BoatBefore = n.Boat; n.HeadsBefore = n.Heads; foreach (var one in n.Sea) one.Before = one.Up; float sea = Tides.Level(w);
        if (n.Out < 0) { if (Tonight(w, "tower.lit") && !Tonight(w, "tower.led") && May(w) && Above(w) && (n.Wait -= 1) <= 0) { n.Out = 0; n.Boat = n.BoatBefore = From with { Y = sea }; n.Heads = n.HeadsBefore = 1.2f; n.Fast = 0; n.Lands = false; n.Horn = 40; n.Late = 0; foreach (var one in n.Sea) { one.Down = true; one.Up = one.Before = 0; one.Rests = 600; one.Holds = false; } } return; }
        n.Out++; if (Tonight(w, "tower.led")) { if (w.Hour is > 7.2f and < 17) n.Out = -1; return; }
        float home = Far(n.Boat, Sand); if (n.Horn > 0 && --n.Horn == 0) { w.Cue("tower-answers", n.Boat + new Vector3(0, 1.4f, 0), float.Lerp(1, .5f, Math.Clamp(home / 160, 0, 1))); if (n.Late++ == 0) w.Tell("Far out somebody answers. Take hold of the shutter, and lay the light on the water before their boat.", 420); n.Horn = n.Fast < .4f ? 900 : 1700; }
        // They row to where the light lies, and stop when they have it.
        var ahead = new Vector3(MathF.Sin(n.Heads), 0, MathF.Cos(n.Heads)); var way = n.Lands ? Flat(Sand - n.Boat) : Flat(n.Spot - n.Boat); float far = Length(way); bool sees = n.Lands || n.Shines && far < 62; float want = 0; Head? holds = n.Sea.FirstOrDefault(o => o.Holds);
        if (n.Stuck > 0) n.Stuck--; else if (sees && far > (n.Lands ? .4f : 3.5f)) { float turn = (float)Math.IEEERemainder(Math.Atan2(way.X, way.Z) - n.Heads, 2 * Math.PI); n.Heads += Math.Clamp(turn * .05f, -.011f, .011f); want = Rows * MathF.Max(.15f, 1 - MathF.Abs(turn) / 1.6f) * Math.Clamp(far / 12, .3f, 1); }
        if (holds != null) want = -.6f; n.Fast += (want - n.Fast) * (holds != null ? .05f : .015f); var next = n.Boat + Scale(ahead, n.Fast / 60); if (holds != null) next += Scale(Unit(Flat(From - n.Boat)), .5f / 60);
        if (!n.Lands && Shallow(next + Scale(ahead, n.Fast > 0 ? 2.4f : -2.4f), sea)) { if (n.Fast > .8f) { w.Cue("knock", n.Boat, 1); w.Tell("Stone under the keel. Lead them round it.", 220); } n.Stuck = 50; n.Fast = -.9f; next = n.Boat + Scale(ahead, n.Fast / 60); if (Shallow(next, sea)) next = n.Boat + Scale(Unit(Flat(From - n.Boat)), .02f); }
        n.Boat = next with { Y = sea + .03f * MathF.Sin(w.Tick * .021f) }; n.Rowed += MathF.Max(0, n.Fast) / 60; if (!n.Lands && holds == null && home < 27 && Dot(n.Boat - Amagaura.On(0, 0, 0), new Vector3(Bay.Out.Z, 0, -Bay.Out.X)) < -7) { n.Lands = true; foreach (var one in n.Sea) { one.Down = true; one.Rests = 99999; } }
        if (n.Lands && home < 1.2f) { w.Facts["tower.led"] = w.Facts["tower.gift"] = Night(w).ToString(); n.Fast = 0; w.Cue("tower-lands", n.Boat + new Vector3(0, 1.0f, 0), 1); w.Speak("“Home,” says somebody down on the sand.", 300); return; }
        for (int i = 0; i < n.Sea.Length; i++) Swims(w, n, n.Sea[i], i, sea, home);
    }
    /// <summary>Whether the white rocks of the island of birds stand between the tower and this place. Nobody can light what cannot be seen.</summary>
    internal static bool Hidden(Vector3 at)
    {
        var way = Flat(at - Harbour.LampAt); var rock = Flat(Coast.Birds.Middle - Harbour.LampAt); float far = Length(way), along = Dot(rock, way) / far; return along < far && Length(rock - Scale(way, along / far)) < 15;
    }
    /// <summary>They come up beside the way, round and black, and look at the tower. The light sends them down. Whoever is left alone takes hold of the stern.</summary>
    private static void Swims(ProjectGame w, Now n, Head one, int i, float sea, float home)
    {
        if (one.Down) { one.Holds = false; one.Up = MathF.Max(0, one.Up - .022f); if (n.Lands || home < 45 || n.Rowed < 12 + 22 * i || one.Rests-- > 0 || n.Fast < .8f) return; var ahead = new Vector3(MathF.Sin(n.Heads), 0, MathF.Cos(n.Heads)); int side = ((n.Out / 60 + i) & 1) * 2 - 1; var at = n.Boat + Scale(ahead, 13) + Scale(Right(ahead), side * 20); if (Shallow(at, sea) || Ground.Height(at.X, at.Z) > sea - 2 || Hidden(at)) { one.Rests = 60; return; } (one.At, one.Down, one.Lit) = (at with { Y = sea }, false, 0); w.Cue("tower-head", at, .9f); if (w.Fact("tower.heads") == "") { w.Facts["tower.heads"] = "1"; w.Tell("Something puts its head out of the water beside them. Hold the light on it.", 360); } return; }
        one.Up = MathF.Min(1, one.Up + .008f); var to = Flat(n.Boat - one.At); float far = Length(to); if (far > Grabs) one.At += Scale(Unit(to), 1.5f / 60); else { if (!one.Holds) { one.Holds = true; w.Cue("tower-head", n.Boat, 1); w.Cue("knock", n.Boat, .8f); w.Tell("It has hold of the boat. The light, on its head!", 260); } one.At += Scale(Unit(to), (far - 6.2f) * .05f); }
        one.At = one.At with { Y = sea }; one.Lit = n.Shines && Far(n.Spot, one.At) < Eyes_ ? one.Lit + 1 : Math.Max(0, one.Lit - 1); if (one.Lit < 42) return; one.Down = true; one.Rests = 420 + 240 * i; w.Cue("tower-sinks", one.At, 1);
    }

    // ---------------------------------------------------------------- what the hands do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Far(w.Hunter.Feet, At(default)) > 14) yield break; var n = Of(w); if (n.Up >= 0 || n.Holds) yield break; bool above = Above(w);
        if (!above)
        {
            yield return new("tower.climb", At(new(0, 1.05f, -3.55f)), "Climb the light tower", g => Start(g, true)) { Reach = 2.9f };
            if (Calls(w) && !Tonight(w, "tower.oil") && w.Fact("tower.jar") == "") yield return new("tower.jar", At(Jug + new Vector3(0, .3f, 0)), "Take the jar of oil", g => { g.Facts["tower.jar"] = "1"; g.Cue("jar-lid", g.Hunter.Eyes, .7f); }) { Reach = 2.4f };
            if (Hangs(w)) yield return new("tower.gift", At(new(.42f, .92f, -3.6f)), "Take what hangs at the ladder", g => { g.Facts.Remove("tower.gift"); g.Facts["lamp.oil"] = "1"; g.Cue("cup", g.Hunter.Eyes, .7f); g.Tell("A gourd of whale oil. The next flame that you throw burns twice as long.", 340); }) { Reach = 2.9f };
            yield break;
        }
        yield return new("tower.down", At(new(0, Deck + .55f, -2.0f)), "Climb down", g => Start(g, false)) { Reach = 2.0f };
        yield return new("tower.list", At(new(-.60f, Deck + 1.05f, -1.03f)), "Read the list", g => { g.Facts["tower.read"] = "1"; g.Cue("paper", g.Hunter.Eyes, .5f); g.Speak(g.Fact("hunt.ladle") == "settled" ? "Five names, one for each night. Over a line that was scratched out stands a sixth, and the ink is new: Isa." : "Five names, one for each night. The sixth line is scratched out.", 420); }) { Reach = 2.2f };
        if (Dusk(w) && Burns(w) == 0)
        {
            if (!May(w) || w.Fact("tower.jar") == "" && !Tonight(w, "tower.oil")) yield return new("tower.dry", At(Dish), "Look into the lamp", g => { g.Cue("cup", At(Dish), .5f); g.Tell(Calls(g) ? "The dish is dry. A jar stands at the foot of the tower." : "The dish is dry. Nobody has carried oil up here tonight.", 300); }) { Reach = 2.2f };
            else if (!Tonight(w, "tower.oil")) { if (n.Pour == 0) yield return new("tower.pour", At(Dish), "Pour the oil into the lamp", g => { Of(g).Pour = Pours; g.Cue("tower-oil", At(Dish), 1); }) { Reach = 2.2f }; }
            else yield return new("tower.strike", At(Dish), n.Sparks > 0 ? "Strike again" : "Strike a spark", Strike) { Reach = 2.2f };
        }
        if (Shining(w)) yield return new("tower.shutter", At(Bar), "Take hold of the shutter", Hold) { Reach = 2.0f };
    }
    private static bool Hangs(ProjectGame w) => w.Fact("tower.gift") != "" && w.Hour is > 6.6f and < 20;

    /// <summary>What comes next, for the marker. It says nothing before somebody stands at the foot of a dark tower: from further away the dark itself has to call.</summary>
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id)
    {
        if (id != "tower" || !May(w) || !Dusk(w) || !Nobodys(w) || Tonight(w, "tower.led")) return null; var n = Of(w); bool above = Above(w); if (!above && n.Up < 0 && Far(w.Hunter.Feet, At(default)) > 12) return null;
        if (Burns(w) > 0) return n.Out < 0 && n.Wait <= 0 && !above ? null : n.Up >= 0 ? ("[look] Climb the light tower", At(In)) : above ? (n.Holds ? n.Sea.FirstOrDefault(o => !o.Down) is { } head ? ("Hold the light on the black head", head.At + new Vector3(0, 1, 0)) : ("Lay the light on the water before the boat, and lead it to the beach", Lead(n)) : ("[look] Take hold of the shutter", At(Bar))) : null;
        if (!above && w.Fact("tower.jar") == "" && !Tonight(w, "tower.oil") && n.Up < 0) return ("[look] Take the jar of oil", At(Jug + new Vector3(0, .3f, 0))); if (n.Up >= 0) return ("[look] Climb the light tower", At(n.Goes < 0 ? Low + new Vector3(0, 1, 0) : In + new Vector3(0, 1, 0)));
        if (!above) return ("[look] Climb the light tower", At(new(0, 1.05f, -3.55f))); if (w.Fact("tower.jar") == "" && !Tonight(w, "tower.oil")) return ("[look] Climb down and take the jar of oil", At(new(0, Deck + .55f, -2.0f)));
        return ("[look] Light the lamp", At(Dish));
    }
    /// <summary>A point before the bow, on the way that leaves the rock on the left and the pier on the left as well.</summary>
    internal static Vector3 Lead(ProjectGame w) => Lead(Of(w));
    private static readonly Vector3[] Course = [new(-180, 0, 738), new(-189, 0, 706), new(-206, 0, 676), Amagaura.On(-4, 0, 34), Amagaura.On(-13, 0, 10), Sand];
    private static Vector3 Lead(Now n) { var best = Course[^1]; float least = Far(n.Boat, Sand); for (int i = 0; i < Course.Length; i++) if (Far(Course[i], Sand) < least - 6) { best = Course[i]; break; } var to = Flat(best - n.Boat); float l = Length(to); return l > 20 ? n.Boat + Scale(to, 20 / l) : best with { Y = n.Boat.Y }; }
    internal static bool Out(ProjectGame w) => Of(w).Out >= 0; internal static bool Holds(ProjectGame w) => Of(w).Holds; internal static bool Led(ProjectGame w) => Tonight(w, "tower.led"); internal static Vector3 BoatAt(ProjectGame w) => Of(w).Boat; internal static Vector3? HeadAt(ProjectGame w) => Of(w).Sea.FirstOrDefault(o => !o.Down)?.At; internal static bool Still(ProjectGame w) => !Windy(w); internal static Vector3 SpotAt(ProjectGame w) => Of(w).Spot;

    // ---------------------------------------------------------------- the picture

    private static readonly House Jar = new("tower-jar", (m, _, _) => { m.Turned(Looks.Jar, default, [new(.16f, 0), new(.24f, .10f), new(.27f, .26f), new(.22f, .42f), new(.12f, .50f), new(.13f, .56f), new(0, .56f)], new(.8f, .62f, .45f), 18); m.Lash(Looks.Rope, new(0, .49f, 0), Vector3.UnitY, .13f, .014f, 3); Brushed.Write(m, "油", new(-.11f, .38f, .262f), new(.22f, 0, 0), new(0, -.22f, 0), .11f); }, .6f) { Throws = false };
    private static readonly House Gourd = new("tower-gourd", (m, _, _) => { m.Turned(Looks.Persimmon, default, [new(0, 0), new(.09f, .03f), new(.12f, .11f), new(.07f, .20f), new(.075f, .26f), new(.03f, .32f), new(0, .33f)], new(.9f, .75f, .45f), 14); m.Cord(Looks.Rope, .008f, new Vector3(0, .24f, 0), new Vector3(.03f, .40f, 0), new Vector3(0, .55f, 0)); }, .3f) { Throws = false };
    private static readonly House[] Lists = [.. Enumerable.Range(0, 2).Select(known => new House("tower-list" + known, (m, _, _) =>
    {
        m.Box(Looks.Hinoki, new(.62f, .52f, .03f), Vector3.Zero, new(.30f, .30f, .32f), .008f); string[] names = ["千代", "八丸", "三月", "大神", "春文"]; for (int i = 0; i < 5; i++) Brushed.Write(m, names[i], new(.19f - i * .095f, .19f, .018f), new(.075f, 0, 0), new(0, -.085f, 0), .11f);
        // The sixth has been scratched, again and again, by more than one hand.
        for (int i = 0; i < 9; i++) { float y = .18f - i * .035f + .02f * Maker.Dice(i, 5401); m.Tube(Looks.Coal, [new(-.29f, y, .0175f), new(-.225f, y - .03f + .04f * Maker.Dice(i, 5402), .0185f)], _ => .007f, new(.30f, .24f, .20f), 5); } if (known == 1) Brushed.Write(m, "イサ", new(-.305f, .19f, .020f), new(.09f, 0, 0), new(0, -.10f, 0), .15f);
    }, .5f) { Throws = false })];
    /// <summary>A monk of the sea: a dome as black as wet stone, two round eyes that are open too wide, and nothing below that anybody has seen.</summary>
    private static readonly Look Skin = new("ash", default) { Plain = new(new(.045f, .060f, .080f, 1), 0, .34f) }, White = new("ash", default) { Plain = new(new(.80f, .77f, .60f, 1), 0, .35f) { Emissive = new(.16f, .145f, .09f) } }, Black = new("ash", default) { Plain = new(new(.004f, .004f, .005f, 1), 0, .2f) };
    private static readonly House Monk = new("tower-monk", (m, _, _) =>
    {
        m.Turned(Skin, new(0, -1.4f, 0), [new(2.6f, 0), new(2.05f, .9f), new(1.72f, 1.5f), new(1.66f, 2.3f), new(1.45f, 3.1f), new(.95f, 3.7f), new(.40f, 3.95f), new(0, 4.0f)], null, 26, null, .02f);
        foreach (int s in (int[])[-1, 1]) { var at = new Vector3(s * .62f, 1.12f, 1.46f); var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * .40f) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.42f); m.Turned(White, at, [new(.36f, -.10f), new(.34f, .06f), new(.18f, .15f), new(0, .17f)], null, 16, lean); m.Turned(Black, at + new Vector3(s * .02f, -.02f, .13f), [new(.17f, -.02f), new(.14f, .05f), new(0, .07f)], null, 10, lean); }
    }, 3) { Throws = false };

    /// <summary>A small old sail, patched twice. In the dark it is what one finds of a boat.</summary>
    private static readonly Look Cloth = new("canvas", new Wear(.05f, 0) { Both = true, Uneven = .3f, Tint = new(.95f, .90f, .78f, .30f), Thin = new(.55f, .48f, .38f) }), Patch = new("canvas", new Wear(.05f, 0) { Both = true, Tint = new(.62f, .40f, .24f, .30f) });
    private static readonly House Sail = new("tower-sail", (m, _, _) =>
    {
        m.Log(Looks.Hinoki, new(0, .1f, 0), new(0, 3.9f, 0), .06f, .045f, default, new(.55f, .48f, .40f), .03f, 7); foreach (float y in (float[])[1.15f, 3.7f]) m.Log(Looks.Hinoki, new(-1.35f, y, .09f), new(1.35f, y + .05f, .09f), .035f, .035f, default, new(.6f, .5f, .42f), .03f, 6);
        Vector3 On(float u, float v, float off) => new((u - .5f) * 2.6f * (1 - .06f * MathF.Sin(v * MathF.PI)), 1.17f + 2.5f * v, .12f + off + .42f * MathF.Sin(v * MathF.PI) * MathF.Sin(u * MathF.PI)); m.Sheet(Cloth, (u, v) => On(u, v, 0), 10, 10, Vector3.UnitZ, (u, v) => new(u * 2.6f, v * 2.5f)); m.Sheet(Patch, (u, v) => On(.12f + .22f * u, .16f + .26f * v, .012f), 3, 3, Vector3.UnitZ, (u, v) => new(u * .5f, v * .6f)); m.Sheet(Patch, (u, v) => On(.66f + .16f * u, .62f + .20f * v, .012f), 3, 3, Vector3.UnitZ, (u, v) => new(u * .5f, v * .6f));
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .010f, new Vector3(s * .3f, 3.7f, 0), new Vector3(s * .55f, 2.1f, -.7f), new Vector3(s * .72f, .55f, -1.4f));
    }, 2.6f) { Plain = 60 };

    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Jar, Gourd, .. Lists, Monk, Sail]) yield return () => { while (one.Ahead()) { } }; foreach (var piece in People.Ahead(("late", Likeness.Kind.Out, false), ("late-child", Likeness.Kind.Out, true))) yield return piece; }
    private static Matrix4x4 Place(Vector3 local, float turn = 0, float size = 1) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(Amagaura.Turn + turn) * Matrix4x4.CreateTranslation(At(local));

    /// <summary>Called by the tower, so all of it is seen from as far as the tower.</summary>
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); float t = canvas.Time, far = Vector3.Distance(canvas.Eye, At(new(0, 4, 0))); if (far < 60)
        {
            if (Calls(w) && w.Fact("tower.jar") == "" && !Tonight(w, "tower.oil")) Jar.Draw(canvas, Place(Jug, .4f + MathF.PI), RenderPass.Color); else if (Above(w) && w.Fact("tower.jar") != "") Jar.Draw(canvas, (n.Pour > 0 ? Matrix4x4.CreateRotationX(-1.1f * MathF.Sin(MathF.PI * MathF.Min(1, n.Pour / 60f) * .5f)) : Matrix4x4.Identity) * Place(n.Pour > 0 ? Dish + new Vector3(0, .02f, -.18f) : Dish + new Vector3(.45f, -.88f, -.22f), MathF.PI), RenderPass.Color, moves: true);
            Lists[w.Fact("hunt.ladle") == "settled" ? 1 : 0].Draw(canvas, Place(new(-.60f, Deck + 1.05f, -1.03f), MathF.PI), RenderPass.Color); if (Hangs(w)) Gourd.Draw(canvas, Place(new(.42f, .75f, -3.5f)), RenderPass.Color);
            if (n.Sparks > 0) canvas.Lights.Add(LocalLight.Point(At(Dish + new Vector3(0, .1f, -.1f)), new Vector3(1, .4f, .12f) * (.10f + .03f * MathF.Sin(t * 17)), 3, false));
        }
        if (n.Shines && Shining(w)) Beam(canvas, w, n, t); if (n.Out >= 0) Boat(canvas, w, n, t);
    }
    private static void Beam(Canvas canvas, ProjectGame w, Now n, float t)
    {
        var lamp = Harbour.LampAt; var spot = Vector3.Lerp(n.SpotBefore, n.Spot, canvas.Blend); var to = spot - lamp; float far = to.Length(), flicker = 1 + .04f * MathF.Sin(t * 6.1f) + .03f * MathF.Sin(t * 15.7f); to /= far; var warm = new Vector3(1, .62f, .30f);
        canvas.Lights.Add(LocalLight.Spot(lamp + to * 1.9f, warm * (far * far * .020f * flicker + 6), far * 1.5f, to, .035f, .085f, false) with { Falloff = 1.1f, Scatter = .10f, Specular = .6f }); canvas.Lights.Add(LocalLight.Point(spot + new Vector3(0, 3.2f, 0), warm * (16 * flicker), 24, false) with { Falloff = 1.3f, Scatter = .3f });
        // Painted light: one sheet on the water, longer the flatter it falls, and one through the damp air that always turns its flat side to the eye.
        var on = Unit(Flat(to)); var side = new Vector3(on.Z, 0, -on.X); float round = 5.0f + far * .030f, long_ = round * Math.Clamp(.9f / MathF.Max(.12f, -to.Y), 1.3f, 3.2f) * .62f, all = Math.Clamp(4.6f * MathF.Pow(2, -(canvas.Scene.HdrExposure ?? 0)), .06f, 9); var flat = spot with { Y = Tides.Level(w) + .22f };
        Matrix4x4 Sheet(Vector3 x, Vector3 y, Vector3 z, Vector3 p) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1); float full = Harbour.Lit(w) * flicker;
        canvas.Scene.Batches.Add(new(Pool, [new(Sheet(side * round, Vector3.UnitY, on * long_, flat), new Vector4(full, all, t % 600, 0))]) { Id = "tower-pool" });
        var see = Vector3.Cross(to, canvas.Eye - (lamp + to * MathF.Min(far, 30))); if (see.Length() < .01f) return; see /= see.Length(); canvas.Scene.Batches.Add(new(Air, [new(Sheet(see * round, Vector3.Cross(to, see), to * far, lamp), new Vector4(full * Math.Clamp(Vector3.Distance(canvas.Eye, lamp) / 26, .55f, 1), all * .9f, t % 600, 1))]) { Id = "tower-beam" });
    }
    private static ShaderMaterial Shade => field ??= Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Surface("homes_beam").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Cull = MaterialCull.None, Fog = false, DepthWrite = false });
    private static Mesh Quad(float least) => new([.. ((Vector2[])[new(-1, least), new(-1, 1), new(1, 1), new(1, least)]).Select(q => new Vertex(new(q.X, 0, q.Y), Vector3.UnitY, Vector4.One, q))], [0, 1, 2, 0, 2, 3]) { Shading = Shade };
    private static Mesh Pool => field ??= Quad(-1); private static Mesh Air => field ??= Quad(0);
    private static readonly List<Instance> _lit = [];
    private static void Boat(Canvas canvas, ProjectGame w, Now n, float t)
    {
        var at = Vector3.Lerp(n.BoatBefore, n.Boat, canvas.Blend); float heads = n.HeadsBefore + (float)Math.IEEERemainder(n.Heads - n.HeadsBefore, 2 * Math.PI) * canvas.Blend; if (Tonight(w, "tower.led")) at.Y = MathF.Max(at.Y, Ground.Height(at.X, at.Z) + .02f); bool held = n.Sea.Any(o => o.Holds); float swing = held ? 3 : 1;
        if (canvas.Sees(at, 5, 320))
        {
            var hull = Matrix4x4.CreateRotationZ(.035f * swing * MathF.Sin(t * 1.3f)) * Matrix4x4.CreateRotationX((held ? .10f : 0) + .02f * swing * MathF.Sin(t * .9f + 1)) * Matrix4x4.CreateRotationY(heads) * Matrix4x4.CreateTranslation(at - new Vector3(0, .12f, 0)); Vector3 P(float x, float y, float z) => Vector3.Transform(new(x, y, z), hull); var ahead = new Vector3(MathF.Sin(heads), 0, MathF.Cos(heads));
            Skiff.Shell.Draw(canvas, hull, moves: true, copy: 40); Sail.Draw(canvas, Matrix4x4.CreateTranslation(0, .2f, .35f) * hull, moves: true); People.Draw(canvas, new("late", P(0, .30f, -1.7f), ahead, Look: n.Shines ? n.Spot : null, Does: MathF.Abs(n.Fast) > .15f ? Work.Poles : Work.None, Beat: n.Rowed * .55f)); People.Draw(canvas, new("late-child", P(0, .52f, 1.3f), ahead, Look: held ? P(0, .8f, -4) : Harbour.LampAt, Sits: true));
            var lamp = P(.05f, 1.55f, 2.35f); Island.Afar.Lantern.Draw(canvas, Matrix4x4.CreateScale(.55f) * Matrix4x4.CreateRotationZ(.10f * swing * MathF.Sin(t * 1.7f)) * Matrix4x4.CreateTranslation(lamp), RenderPass.Color, true, 320, 1.1f); var glow = lamp - new Vector3(0, .28f, 0); _lit.Clear(); if (Island.Wayside.Burning(canvas, glow, .30f, .012f, 1.6f, 131) is { } one) { _lit.Add(one); Island.Wayside.Flames(canvas, _lit, "tower-boat"); }
            canvas.Lights.Add(LocalLight.Point(glow + new Vector3(0, .2f, 0), new Vector3(1, .55f, .24f) * (3.2f * (1 + .06f * MathF.Sin(t * 8.3f))), 13, false) with { Falloff = 1.3f, Scatter = .3f }); Glimmer.Draw(canvas, glow, Tides.Level(w), 1.2f, "tower-boat-glimmer", hull);
        }
        for (int i = 0; i < n.Sea.Length; i++)
        {
            var one = n.Sea[i]; float up = float.Lerp(one.Before, one.Up, canvas.Blend); if (up <= .01f || !canvas.Sees(one.At, 9, 320)) continue; var look = Flat(canvas.Eye - one.At); float ease = up * up * (3 - 2 * up);
            Monk.Draw(canvas, Matrix4x4.CreateScale(2.1f * (1 + .015f * MathF.Sin(t * 1.1f + i))) * Matrix4x4.CreateRotationY(MathF.Atan2(look.X, look.Z)) * Matrix4x4.CreateTranslation(one.At + new Vector3(0, -5.9f * (1 - ease) + .06f * MathF.Sin(t * .8f + i), 0)), RenderPass.Color, moves: true, copy: i);
        }
    }

    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string which = words.Length > 1 ? words[1] : "foot"; var n = Of(w); if (which is "dark" or "lit" or "led" or "head") { w.Facts["hunt.ladle"] = "settled"; w.Facts["hunt.seat"] = "still"; w.Facts["tower.first"] = w.Facts["tower.nights"] = "6"; w.Facts["tower.climbed"] = "1"; }
        if (which is "lit" or "led" or "head") { w.Facts["tower.lit"] = "6"; n.Wait = 0; } if (which == "led") w.Facts["tower.gift"] = "5"; bool up = which is "gallery" or "lit" or "head" or "oil"; var from = up ? At(which == "gallery" ? In : Pushes) : Ground.On(At(new(-.6f, 0, -6.2f))); if (up) from.Y += .05f;
        if (which == "head")
        {
            float sea = Tides.Level(w); (n.Out, n.Boat, n.Heads, n.Rowed, n.Late, n.Horn, n.Holds, n.Shines) = (900, new(-226, sea, 664), -2.4f, 40, 1, 900, true, true); n.Narrow = n.NarrowBefore = 1; n.BoatBefore = n.Boat; n.HeadsBefore = n.Heads; var one = n.Sea[0]; (one.At, one.Up, one.Before, one.Down, one.Lit) = (new(-215, sea, 656), 1, 1, false, -900); n.Spot = n.SpotBefore = new(-224, sea, 655);
            var there = n.Spot - from; n.Tilt = MathF.Atan2(sea - from.Y - 1.62f, Length(Flat(there))); return (from, Math.Atan2(-there.X, -there.Z));
        }
        var to = which is "lit" ? From : which == "gallery" ? Isle.Of(words.Length > 2 ? words[2] : "temple").At : At(default); var d = to - from; n.Tilt = which == "gallery" ? -.02f : up ? -.14f : .22f; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
