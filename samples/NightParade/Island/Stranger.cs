using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The guest from far away. A ship with three masts stands in a green valley, behind the hills and a long way from the sea. It was called there by a light that is no lighthouse.
/// One goes in through the hole in its side, up through the hold and between the decks, where everybody in the village hangs on a line, drawn by a man who does not know a word of their
/// language. One sheet hangs the wrong way round. From the top of the mast one sees the lane in the wood that somebody has cut for the light.
/// </summary>
internal static class Stranger
{
    /// <summary>The middle of the ship. Its bow looks to the east, and its broad side to the road.</summary>
    private static readonly Vector3 Lies = new(-424, 0, 762), Fire = new(-541, 0, 731); private const float Land = .8f, Keel = Land - .5f;
    internal const float Hold = .9f, Tween = 2.95f; private const float Deck = 5.05f, Poop = 7.0f, Nest = 14.8f, Mast = 1.0f;
    internal static Vector3 In(float x, float y, float z) => new(Lies.X + x, Keel + y, Lies.Z + z);
    /// <summary>The ring on the mast, where the line of his kite is tied, and whether he is still here to fly it (Coast/Kite.cs).</summary>
    internal static Vector3 Ring => In(Mast - .6f, Nest + 1.15f, 0); internal static bool Stays(ProjectGame w) => End(w) != "home";
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1301 + row);
    private static readonly Vector3[] Way = [new(-441, 0, 682), new(-437, 0, 696), new(-431, 0, 712), new(-424, 0, 728), new(-419.6f, 0, 744), new(-419.4f, 0, 757)];

    /// <summary>The valley is flat where the ship lies, and the hill with the fire has a top to stand on.</summary>
    public static float Dig(float x, float z, float land)
    {
        if (x is < -560 or > -380 || z is < 672 or > 802) return land; var p = new Vector3(x, 0, z); float round = MathF.Sqrt((x - Lies.X) * (x - Lies.X) / 1.7f + (z - Lies.Z) * (z - Lies.Z));
        land = Mix(Land, land, Easing.Smooth(Math.Clamp((round - 13) / 15, 0, 1))); float far = Far(p, Fire); if (far < 14) land = Mix(8.6f, land, Easing.Smooth(Math.Clamp((far - 2.6f) / 11, 0, 1))); return land;
    }
    private static float Off(Vector3 p) { float best = 99; for (int i = 0; i + 1 < Way.Length; i++) best = MathF.Min(best, Ground.SegmentFar(p, Way[i], Way[i + 1])); return best; }
    /// <summary>How far from the middle of the lane that somebody has cut for the light.</summary>
    private static float Lane(Vector3 p) => Ground.SegmentFar(p, Fire, new(-446, 0, 756));
    private static readonly Lazy<Instance[]> Stumps = new(() => [.. Enumerable.Range(0, 58).Select(i => { var on = Unit(new(95, 0, 25)); var p = Ground.On(Fire + Scale(on, 9 + 85 * (i + .8f * Dice(i, 90)) / 58) + Scale(Right(on), (i % 2 == 0 ? 1 : -1) * (1.7f + 5.6f * Dice(i, 91)))); float s = .7f + .7f * Dice(i, 92); return new Instance(Matrix4x4.CreateScale(s, .8f + .5f * Dice(i, 93), s) * Set(p, 6 * Dice(i, 94)), Vector4.One); })]);
    /// <summary>No trees around the ship, in the view from the road, and in the lane from the hill.</summary>
    public static bool Open(Vector3 p)
    {
        if (p.X is < -560 or > -370 || p.Z is < 676 or > 800) return false; float round = MathF.Sqrt((p.X - Lies.X) * (p.X - Lies.X) / 2.1f + (p.Z - Lies.Z) * (p.Z - Lies.Z));
        return round < 17 || Far(p, Fire) < 9 || Ground.SegmentFar(p, Fire, Lies) < 8 || Off(p) < 3 || p.Z is > 680 and < 762 && MathF.Abs(p.X + 436 - (p.Z - 682) * .15f) < 9 + (p.Z - 682) * .13f;
    }
    public static bool Tended(Vector3 p) => p.X is > -560 and < -390 && p.Z is > 676 and < 800 && (Off(p) < .75f || Lane(p) < 1.1f || Far(p, Fire) < 2.4f || MathF.Abs(p.Z - Lies.Z) < 5.4f && MathF.Abs(p.X - Lies.X) < 18);
    public static float Bare(Vector3 p) => p.X is < -560 or > -390 || p.Z is < 676 or > 800 ? 0 : Math.Clamp(MathF.Max(1.4f - MathF.Min(Off(p), Lane(p) - .3f), MathF.Max(3.2f - Far(p, Fire), MathF.Min(6.2f - MathF.Abs(p.Z - Lies.Z), 18 - MathF.Abs(p.X - Lies.X)))), 0, 1);

    // ---------------------------------------------------------------- the shape of the hull

    private const float Bow = 15.5f, Stern = -14; private static float Smooth(float a, float b, float at) => Easing.Smooth(Math.Clamp((at - a) / (b - a), 0, 1));
    /// <summary>The line of the planks: high behind, low in the middle, and up again at the bow.</summary>
    private static float Sheer(float x) { float t = (x - 1) / 15; return 6.0f + (t < 0 ? 1.15f : .95f) * t * t; }
    /// <summary>The upper edge with the two houses that stand on the hull, behind and before.</summary>
    private static float Rail(float x) => Sheer(x) + (x < -6.95f ? 1.45f : x > 9.45f ? .95f : 0);
    /// <summary>Half the width of the ship, this far along and this high above the keel.</summary>
    private static float Half(float x, float y)
    {
        float t = Math.Clamp(y / 3.2f, 0, 1), side = y < 3.2f ? MathF.Pow(1 - MathF.Pow(1 - t, 2.6f), .6f) : 1 - .10f * MathF.Pow((y - 3.2f) / 3, 1.5f); float low = 1 - Math.Clamp(y / 6, 0, 1), stem = Bow - 3.2f * low * low, s = Math.Clamp((x - 3) / (stem - 3), 0, 1), g = MathF.Pow(1 - MathF.Pow(s, Mix(1.6f, 2.9f, 1 - low)), .75f);
        float a = Math.Clamp((-4 - x) / 10, 0, 1); g *= 1 - a * a * Mix(.97f, .36f, Smooth(1.0f, 4.2f, y)); return MathF.Max(.10f, 3.95f * side * g);
    }
    /// <summary>The hole that a rock has made, on the side of the road: from where to where the planks are gone at this height.</summary>
    private static (float From, float To)? Hole(float y, int k) { float h = (y - 1.05f) / 1.72f; if (MathF.Abs(h) >= 1) return null; float w = 2.05f * MathF.Sqrt(1 - h * h); return (4.6f - w - .7f * Dice(k, 1) * Dice(k, 2), 4.6f + w + .8f * Dice(k, 3) * Dice(k, 4)); }
    private static readonly float[] Ports = [-8.6f, -5.0f, -1.4f, 6.4f, 9.2f];
    /// <summary>Openings between the decks, as X and Z: the stair out of the hold, the stair to the deck, and the hatch that lets light down.</summary>
    private static readonly (float X0, float X1, float Z0, float Z1) First = (-3.89f, -.9f, -.15f, 1.85f), Second = (-8.49f, -5.55f, -1.95f, -.45f), Hatch = (3.4f, 5.6f, -1.0f, 1.0f);
    private static bool At((float X0, float X1, float Z0, float Z1) o, float x, float z) => x > o.X0 && x < o.X1 && z > o.Z0 && z < o.Z1;
    private const int Rises = 6; private const float Run = .36f;

    // ---------------------------------------------------------------- what happens

    private static string End(ProjectGame w) => w.Fact("wreck.end");
    private static bool By(ProjectGame w, Vector3 at, float far) => Vector3.DistanceSquared(w.Hunter.Feet, at) < far * far;
    private static bool Night(ProjectGame w) => w.Hour is > 18.6f or < 5.6f;
    /// <summary>By day he sits on the deck in the light, by night at the table in the cabin.</summary>
    private static Vector3? Feet(ProjectGame w) => End(w) == "home" ? null : Night(w) ? In(-11.0f, Deck + .42f, .95f) : In(-4.6f, Deck, 2.35f);

    private sealed class Climb { public int T; public bool Up, Down; public Vector3 Foot; }
    private static readonly ConditionalWeakTable<ProjectGame, Climb> Climbs = []; private const int Takes = 260;
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) { Climbs.Remove(w); ShipsHold.Forget(w); }
    private static Vector3 Along(Climb c) { float s = Math.Clamp((c.Up && !c.Down ? c.T : Takes - c.T) / (float)Takes, 0, 1); Vector3 a = c.Foot, b = In(Mast, 6.1f, -3.55f), d = In(Mast, Nest - .7f, -1.05f), e = In(Mast - .55f, Nest, -.1f); return s < .10f ? Mix(a, b, s / .10f) : s < .92f ? Mix(b, d, (s - .10f) / .82f) : Mix(d, e, (s - .92f) / .08f); }
    /// <summary>Hand over hand to the top. While one is up there, the feet stay inside the ring.</summary>
    private static void Climbing(ProjectGame w)
    {
        if (!Climbs.TryGetValue(w, out var c) || !c.Up) return; var h = w.Hunter; if (h.Deck == null) { c.Up = c.Down = false; return; }
        if (c.T < Takes) { c.T++; h.Feet = Along(c); if (c.T % 23 == 0) w.Cue(c.T % 46 == 0 ? "bench" : "rub", h.Feet, .5f); if (c.T == Takes && c.Down) { c.Up = c.Down = false; h.Deck = null; h.Feet = c.Foot; w.Cue("step", h.Feet, .8f); } else if (c.T == Takes && w.Fact("wreck.top") == "") { w.Facts["wreck.top"] = "1"; w.Tell("From here to a hill in the west every tree is cut, in a lane as straight as a string. It leads to an iron basket.", 460); } return; }
        if (c.Down) return; var o = In(Mast, Nest, 0); var p = Flat(h.Feet - o); float far = Length(p); if (far > .72f) h.Feet = o + Scale(p, .72f / far); if (far < .42f) h.Feet = o + (far < .01f ? new Vector3(-.42f, 0, 0) : Scale(p, .42f / far));
    }

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; Climbing(w); ShipsHold.Staged(w); ShipsHold.Tick(w); if (w.Tick % 60 == 0 && End(w) is "told" or "kept" && Far(w.Hunter.Feet, Lies) > 115) w.Facts["wreck.end"] = End(w) == "told" ? "home" : "shop";
    }

    private static readonly Vector3 Wrong = new(9.55f, 4.18f, .95f);
    /// <summary>Everything that is said aloud here comes from him, sitting or standing.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) => w.Chapter == Chapter.Free && Feet(w) is { } him && By(w, him, 6) ? him + new Vector3(0, .95f, 0) : null;

    /// <summary>wreck:road at the post, ship, hold, faces, turned, deck, and home or shop for what became of it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "ship"; if (ShipsHold.Stage(w, word) is { } hold) return hold; if (word == "turned") w.Facts["wreck.turned"] = "1"; if (word is "home" or "shop") { w.Facts["wreck.turned"] = "1"; w.Facts["wreck.end"] = word; }
        var (at, to) = word switch { "road" => (Ground.On(new(-438, 0, 681.3f)), Lies), "hold" => (In(4.6f, Hold, -.5f), In(-6, 0, 0)), "faces" => (In(5, Tween, .5f), In(-8, 0, 0)), "turned" => (In(8.2f, Tween, .9f), In(Wrong.X, 0, Wrong.Z)), "deck" => (In(-1, Deck, 0), In(-12, 0, 0)), _ => (Ground.On(new(-420, 0, 738)), Lies) };
        return (at, Math.Atan2(at.X - to.X, at.Z - to.Z));
    }

    private const string Enter = "Go into the ship through the hole in its side", Climbs_ = "Climb the stairs in the ship", Down_ = "Go down the stairs in the ship", Out = "Go out on the deck", Aft = "Go into the cabin at the stern", Fore = "Go past the hatch to the bow", Back = "Go back past the hatch to the stairs", Leave = "Go down through the ship and out by the hole";
    /// <summary>
    /// The way through the ship: in by the hole, up the stairs, round the hatch. The point runs two metres ahead of whoever follows it, so nobody comes to stand on it, and before a stair it already lies on the stair.
    /// </summary>
    private static (string, Vector3) Aboard(ProjectGame w, string line, Vector3 goal, bool deck)
    {
        var p = w.Hunter.Feet - In(0, 0, 0); goal -= In(0, 0, 0); bool inside = p.X is > Stern and < Bow && MathF.Abs(p.Z) < 3.75f, second = p.X is > -8.8f and < -5.8f && MathF.Abs(p.Z + 1.2f) < .65f && p.Y > Tween + .25f, up = inside && (p.Y > Deck - .35f || second), tween = inside && !up && p.Y > Tween - .1f; bool cabin = goal.X < -7;
        List<(Vector3 At, string Do)> way = []; void To(float x, float y, float z, string says) => way.Add((new(x, y, z), says));
        // Whoever has missed the foot of a stair in the dark goes round it.
        if (deck && inside && !up && !tween && p.Y < Hold + .25f && p.X < -1.3f && !(MathF.Abs(p.Z - 1.1f) < .85f && p.X > -2.2f)) return (Climbs_, In(-.5f, Hold + .6f, -.3f)); if (deck && tween && p.X < -5.7f && (p.X < -6.9f || MathF.Abs(p.Z + 1.2f) > 1.1f)) return (Climbs_, In(-3.9f, Tween + .6f, -.4f));
        if (deck && second && p.X < -8.45f && p.Y > Deck - .1f) second = false; if (deck && up && !second && p.X < -7 && !cabin && p.Z < -.4f) return (Out, In(-9.3f, Deck + .6f, .9f));
        if (deck && second) return (Climbs_, In(p.X > -7.4f ? p.X - 2.4f : -10.0f, Deck + .6f, -1.2f));
        // One stands on the right deck already.
        if (up && deck && !second) { bool here = p.X < -7; if (here != cabin) { To(here ? -9.1f : -5.0f, Deck, .1f, ""); To(here ? -5.0f : -9.1f, Deck, .1f, here ? Out : Aft); } }
        else if (up && !deck && !second) return Descends(p, Down_);
        else if (up && !deck) { To(-5.0f, Deck, .1f, ""); To(-9.1f, Deck, .1f, Aft); To(-9.1f, Deck, -1.2f, Down_); To(-4.3f, Tween, -1.2f, Down_); To(1.0f, Tween, -1.9f, Fore); To(6.6f, Tween, -1.9f, Fore); }
        else
        {
            if (tween && p.X > -3.4f) { if (!deck && p.X > 5.8f) return (line, goal + In(0, 0, 0)); if (deck) { To(6.6f, Tween, -1.9f, Back); To(1.0f, Tween, -1.9f, Back); } }
            else { if (!inside) To(4.6f, Hold, -9, Enter); To(4.6f, Hold, -1.7f, Enter); To(-.8f, Hold, 1.1f, Climbs_); To(-4.9f, Tween, 1.1f, Climbs_); }
            To(-4.3f, Tween, -1.2f, deck ? Climbs_ : Fore); if (!deck) { To(1.0f, Tween, -1.9f, Fore); To(6.6f, Tween, -1.9f, Fore); } else { To(-9.1f, Deck, -1.2f, Climbs_); if (!cabin) { To(-9.1f, Deck, .1f, Out); To(-5.0f, Deck, .1f, Out); } }
        }
        way.Add((goal, line)); if (way.Count == 1) return (line, goal + In(0, 0, 0));
        // Whoever is still far from the beginning goes there first.
        if (!inside && Far(p, way[0].At) > 4 && p.Z < -9 || !inside && p.Z > -3) return (Enter, way[0].At + In(0, .8f, 0)); var (to, at) = Along_(p, [.. way.Select(x => x.At)]); return (way[to].Do, to == way.Count - 1 ? goal + In(0, 0, 0) : at);
    }
    /// <summary>From the deck to the head of the stair in the cabin, round its opening.</summary>
    private static (string, Vector3) Descends(Vector3 p, string says) => p.X > -6.4f && MathF.Abs(p.Z - .1f) > .5f ? (says, In(-5.2f, Deck + 1, p.Z > 0 ? -.7f : .8f)) : p.X > -8.45f && p.Z > -.45f ? (says, In(-10.0f, Deck + .8f, .1f)) : p.Z > -.75f ? (says, In(-9.2f, Deck + .6f, -2.2f)) : (says, In(-6.6f, Tween + 1, -1.2f));
    /// <summary>There is nothing more to do in the ship, and one still stands in it.</summary>
    private static (string, Vector3)? Ashore(ProjectGame w)
    {
        var p = w.Hunter.Feet - In(0, 0, 0); if (p.X is < Stern or > Bow || MathF.Abs(p.Z) > 3.75f || p.Y < Hold - .3f) return null; bool second = p.X is > -8.8f and < -5.8f && MathF.Abs(p.Z + 1.2f) < .65f && p.Y > Tween + .25f, first = p.X is > -4.3f and < -1.0f && MathF.Abs(p.Z - 1.1f) < .65f && p.Y > Hold + .25f, up = p.Y > Deck - .35f || second;
        if (!up && !first && p.Y < Tween - .1f && MathF.Abs(p.X - 4.6f) < 1.3f) return (Leave, In(4.6f, Hold + .6f, p.Z - 2.5f));
        if (up && !second) return Descends(p, Leave);
        List<Vector3> way = []; if (up) { if (p.X > -7) way.Add(new(-5.0f, Deck, .1f)); way.Add(new(-9.1f, Deck, .1f)); way.Add(new(-9.1f, Deck, -1.2f)); way.Add(new(-4.3f, Tween, -1.2f)); } else if (p.Y > Tween - .1f && p.X > -3.4f) { way.Add(new(6.6f, Tween, -1.9f)); way.Add(new(1.0f, Tween, -1.9f)); way.Add(new(-4.3f, Tween, -1.2f)); } else if (p.Y > Tween - .1f) way.Add(new(-4.3f, Tween, -1.2f));
        if (up || p.Y > Tween - .1f || first) { way.Add(new(-5.0f, Tween, 1.1f)); way.Add(new(-.6f, Hold, 1.1f)); } else way.Add(new(p.X, Hold, p.Z)); way.Add(new(4.6f, Hold, -.8f)); way.Add(new(4.6f, Hold, -9)); return Along_(p, way) is var (_, at) ? (Leave, at) : null;
    }
    /// <summary>The nearest point of the way and the one that lies two metres further on.</summary>
    private static (int To, Vector3 At) Along_(Vector3 p, List<Vector3> way)
    {
        int on = 0; float best = 1e6f, along = 0; for (int i = 0; i + 1 < way.Count; i++) { Vector3 a = way[i], d = way[i + 1] - a; float t = Math.Clamp(Vector3.Dot(p - a, d) / MathF.Max(.01f, d.LengthSquared()), 0, 1), far = Vector3.Distance(default, (p - a - d * t) with { Y = 2 * (p - a - d * t).Y }); if (far < best - .01f) (best, on, along) = (far, i, t); }
        // Two metres of the way, and never so near that one already stands there.
        var at = Mix(way[on], way[on + 1], along); for (float gone = 0; gone < 2.2f || Far(at, p) < 1.5f; gone += .1f) { while (Vector3.Distance(at, way[on + 1]) < .1f) { if (on + 2 == way.Count) return (on + 1, way[^1] + In(0, .6f, 0)); on++; at = way[on]; } var d = way[on + 1] - at; at += d * (.1f / d.Length()); }
        return (on + 1, at + In(0, .6f, 0));
    }
    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; string end = End(w); if (end is "home" or "shop") return w.Fact("wreck.thanks") != "" ? Ashore(w) : Aboard(w, end == "home" ? "[look] Look at the last drawing in the cabin" : "[look] Look at what the stranger sells", In(-11.1f, Deck + .84f, 0), true); if (end != "" || Feet(w) is not { } him) return Ashore(w); him += new Vector3(0, .82f, 0);
        if (w.Fact("wreck.talk") == "") return Aboard(w, "[look] Talk to the stranger on the ship", him, true); if (w.Fact("wreck.turned") == "") return Aboard(w, "[look] Turn round the drawing that hangs the wrong way, in the bow between the decks", In(Wrong.X, Wrong.Y, Wrong.Z), false);
        return Aboard(w, "[look] Show the stranger who drew the ship ashore, or let him believe in the village", him, true);
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; string end = End(w); var basket = Ground.On(Fire, 1.25f); if (Far(w.Hunter.Feet, Fire) < 4)
        {
            if (w.Fact("wreck.ash") == "") yield return new("wreck.ash", basket, "Put a hand into the ash", g => { g.Facts["wreck.ash"] = "1"; g.Cue("rub", basket, .5f); g.Tell("Cold for years. But the wood beside it is dry, and it was split this week.", 340); }) { Reach = 2.7f };
            else if (w.Fact("wreck.wood") == "") { var wood = Ground.On(Fire + new Vector3(-1.35f, 0, .5f), .4f); yield return new("wreck.wood", wood, "Throw the wood down the hill", g => { g.Facts["wreck.wood"] = "1"; g.Cue("wood", wood, 1); g.Cue("break", Ground.On(Fire + new Vector3(-6, 0, 3)), .8f); g.Tell("It takes them a while to stop rolling.", 330); }) { Reach = 2.8f }; }
        }
        if (Far(w.Hunter.Feet, Lies) > 26) yield break; bool up = Climbs.TryGetValue(w, out var climb) && climb.Up;
        if (up) { if (climb!.T >= Takes && !climb.Down) { var edge = w.Hunter.Pitch < -.45 ? w.Hunter.Eyes + Scale(w.Hunter.Sight, .8f) : In(Mast - .2f, Nest + 1.0f, -1.05f); yield return new("wreck.down", edge, "Climb down", g => { climb.Down = true; climb.T = 0; g.Cue("bench", edge, .6f); }) { Reach = 2.6f }; } yield break; }
        foreach (var one in ShipsHold.Handles(w)) yield return one; var rope = In(Mast, 6.35f, -3.35f); if (By(w, rope, 3.4f) && w.Hunter.Feet.Y > Keel + Deck - .4f) yield return new("wreck.climb", rope, "Climb to the top of the mast", g => { var c = Climbs.GetValue(g, _ => new()); (c.Up, c.Down, c.T, c.Foot) = (true, false, 0, g.Hunter.Feet); g.Hunter.Deck = by => c.T < Takes ? Along(c) : g.Hunter.Feet + Flat(by); g.Cue("bench", rope, .7f); }) { Reach = 2.7f };
        bool gone = end == "home"; var faces = In(3.0f, 4.15f, 2.6f); if (!gone && By(w, faces, 3.2f) && w.Fact("wreck.faces") == "") yield return new("wreck.faces", faces, "Look at the faces", g => { g.Facts["wreck.faces"] = "1"; g.Cue("paper", faces, .5f); g.Tell("The whole village hangs here, and the children many times. Everybody laughs, or is just about to.", 400); }) { Reach = 2.8f };
        var wrong = In(Wrong.X, Wrong.Y, Wrong.Z); if (!gone && By(w, wrong, 3) && w.Fact("wreck.turned") == "") yield return new("wreck.turned", wrong, "Turn this one round", g => { g.Facts["wreck.turned"] = "1"; g.Cue("paper", wrong, .7f); g.Tell("The same faces, around a fire in an iron basket. This one he has drawn from the sea, and in it nobody laughs.", 480); }) { Reach = 2.6f };
        var gift = In(-11.1f, Deck + .84f, 0); if (end is "home" or "shop" && w.Fact("wreck.thanks") == "" && By(w, gift, 3.4f)) yield return new("wreck.thanks", gift, end == "home" ? "Look at the last drawing" : "Look at what he sells", g => { g.Facts["wreck.thanks"] = "1"; g.Charms++; g.Cue("paper", gift, .7f); g.Tell(end == "home" ? "You and the dog, from behind, on the way out of the picture. Only the dog looks back." : "Spoons, buttons, a pair of glasses, and a charm, folded from a sea chart. He pushes that one over to you.", 460); }) { Reach = 2.7f };
        if (Feet(w) is not { } him || !By(w, him, 3.4f)) yield break; var face = him + new Vector3(0, .82f, 0); if (ShipsHold.Gives(w, him, face) is { } gives) { yield return gives; yield break; }
        if (end == "" && w.Fact("wreck.turned") != "")
        {
            var to = Unit(Flat(him - w.Hunter.Feet)); Vector3 Beside(float by) => new(-to.Z * by, 0, to.X * by);
            yield return new("wreck.say.told", face + Beside(-.42f), "Point to the hill with the iron basket", g => { g.Facts["wreck.end"] = "told"; g.Cue("sigh", him, .6f); g.Speak("He does not look where you point. “Ja,” he says at last, very quietly. He has known it since the first night.", 560); }) { Reach = 3.2f };
            yield return new("wreck.say.kept", face + Beside(.42f), "Point to the village, and nod", g => { g.Facts["wreck.end"] = "kept"; g.Cue("sigh", him, .6f); g.Speak("“Goed volk,” he says. This time it sounds like a question.", 480); }) { Reach = 3.2f }; yield break;
        }
        yield return new("wreck.talk", face, "Talk to the stranger", g =>
        {
            int n = int.TryParse(g.Fact("wreck.talk"), out int was) ? was : 0; if (end == "") g.Facts["wreck.talk"] = Math.Min(3, n + 1).ToString();
            g.Speak(end switch { "told" => "He puts his hand flat on his chest, and then on yours.", "kept" => "“Goed volk,” he says, and goes on drawing.", "shop" => "“Welcome,” he says. It is the only word he has learned. He says it when one comes, and when one goes.",
                _ => n switch { 0 => "He points at himself. “Pieter,” he says. Then he points at you, and waits.", 1 => "He turns the sheet round. It is you. The dog is better than you are.", _ => "“Goed volk,” he says and points to where the village lies. One can see that he means it." } }, 420);
        }) { Reach = 3.2f };
    }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); void Box(float x0, float x1, float y0, float y1, float z0, float z1) => plan.Blocks.Add(new(In((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new((z1 - z0) / 2, (y1 - y0) / 2, (x1 - x0) / 2), new(1, 0, 0), clear));
        // The sides, in pieces of a metre and a half: the hold, between the decks, and what stands above the deck.
        for (float x = Stern; x < Bow - .5f; x += 1.5f) foreach (int s in (int[])[-1, 1])
        {
            float to = MathF.Min(Bow, x + 1.5f), mid = (x + to) / 2; void Side(float y0, float y1, float at) { float a = Half(x, at), b = Half(to, at); var on = Unit(new(to - x, 0, s * (b - a))); plan.Blocks.Add(new(In(mid, (y0 + y1) / 2, s * (a + b) / 2), new(.10f, (y1 - y0) / 2, Length(new(to - x, 0, b - a)) / 2 + .05f), on, clear)); }
            if (!(s < 0 && mid is > 3.0f and < 6.3f)) Side(-.3f, Tween - .1f, 1.7f); Side(Tween - .1f, Deck - .1f, 4.0f); float rail = Rail(mid); Side(Deck - .1f, rail, 5.6f);
        }
        Box(Stern - .1f, Stern + .1f, 2, 8.6f, -2.3f, 2.3f);
        // The decks. Each piece leaves out what is open.
        void Floor(float y, float x0, float x1, params (float X0, float X1, float Z0, float Z1)[] open)
        {
            float[] cuts = [.. new[] { x0, x1 }.Concat(open.SelectMany(o => new[] { o.X0, o.X1 })).Concat(Enumerable.Range(0, (int)((x1 - x0) / 1.5f) + 1).Select(i => x0 + i * 1.5f)).Where(x => x >= x0 && x <= x1).Distinct().Order()];
            for (int i = 0; i + 1 < cuts.Length; i++) { float a = cuts[i], b = cuts[i + 1]; if (b - a < .02f) continue; float m = (a + b) / 2, wide = MathF.Max(Half(a, y), Half(b, y)); if (open.FirstOrDefault(o => m > o.X0 && m < o.X1) is { X0: not 0 } gap) { Box(a, b, y - .12f, y, -wide, gap.Z0); Box(a, b, y - .12f, y, gap.Z1, wide); } else Box(a, b, y - .12f, y, -wide, wide); }
        }
        Floor(Hold, -11, 12.5f); Floor(Tween, -12.5f, 13.5f, First, Hatch); Floor(Deck, Stern, 15, Second, Hatch); Floor(Poop, Stern, -7.1f); Floor(6.6f, 9.6f, 15.2f);
        // Three stairs. The third leads to the high deck behind.
        void Stair(float x, float z, float from, float to, int way) { for (int i = 1; i <= Rises; i++) { float y = from + (to - from) * i / (Rises + 1), at = x + way * (i - .5f) * Run; Box(at - Run / 2, at + Run / 2, y - .3f, y, z - .5f, z + .5f); } }
        Stair(-1.75f, 1.1f, Hold, Tween, -1); Stair(-6.35f, -1.2f, Tween, Deck, -1); Stair(-4.95f, -2.3f, Deck, Poop, -1); Box(Hatch.X0, Hatch.X1, Deck - .1f, Deck + .35f, Hatch.Z0, Hatch.Z1);
        // The wall of the cabin with a door in the middle, the masts, the table and the wall of the forecastle.
        Box(-7.2f, -7.05f, Deck, Poop - .25f, -3.6f, -1.95f); Box(-7.2f, -7.05f, Deck, Poop - .1f, -.55f + .1f, -.45f + .1f); Box(-7.2f, -7.05f, Deck, Poop - .1f, .75f, 3.6f); Box(9.5f, 9.65f, Deck, 6.6f, -3.6f, 3.6f); plan.Blocks.Add(new(In(-11.1f, Deck + .38f, 0), new(.5f, .38f, .75f), new(1, 0, 0), clear));
        foreach (var (x, y) in ((float, float)[])[(Mast, Hold), (Mast, Tween), (Mast, Deck), (10.4f, Tween), (10.4f, 6.6f), (-9.15f, Poop), (-9.15f, Deck)]) plan.Post(In(x, y - .1f, 0), x == Mast ? .38f : .32f, 1.9f); Coast.Topmast.Solids(plan); plan.Post(In(-.50f, Hold - .1f, -1.15f), .24f, 1.5f); plan.Post(In(.24f, Hold - .1f, -1.52f), .30f, .42f); plan.Post(Ground.On(Fire), .35f, 1.4f); plan.Box(In(-6.5f, .5f, -10.5f), new(5.0f, .9f, 1.7f), .3f, clear);
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Side = new("cedar", new Wear(.7f, .55f, .16f, .25f) { Uneven = 1, Relief = 1.5f, Both = true, Tint = new(.60f, .54f, .47f, .9f) }), Tar = new("smoked", new Wear(.6f, .5f, .26f, .3f) { Uneven = 1, Relief = 1.3f, Tint = new(.62f, .56f, .50f, 1) }); internal static readonly Look Beam = new("cedar", new Wear(.55f, .5f, .04f) { Uneven = 1, Relief = 1.2f, Tint = new(.52f, .45f, .37f, 1) }); private static readonly Look Boards = new("floor", new Wear(.5f, .45f, .05f) { Uneven = 1, Both = true, Tint = new(.66f, .60f, .52f, 1) }), Spar = new("cedar", new Wear(.4f, .6f, .05f) { Uneven = 1, Tint = new(.74f, .67f, .56f, 1) });
    private static readonly Look Slimy = new("cedar", new Wear(.9f, .4f, .62f, .5f) { Uneven = 1, Relief = 1.5f, Both = true, Tint = new(.44f, .42f, .34f, .9f) }), Boulder = new("granite", new Wear(.4f, .3f, .60f, .4f) { Uneven = 1 }, 1, true), Vine = new("thatch", new Wear(.3f, 0, .3f) { Both = true, Uneven = 1, Tint = new(.22f, .36f, .10f, .25f) }), Red = new("cedar", new Wear(.6f, .8f, .06f) { Uneven = 1, Relief = 1.2f, Both = true, Tint = new(.60f, .10f, .055f, .5f) }), Ochre = new("cedar", new Wear(.6f, .8f, .06f) { Uneven = 1, Relief = 1.2f, Both = true, Tint = new(.80f, .50f, .13f, .5f) }), Sail = new("canvas", new Wear(.6f, .1f, .06f) { Both = true, Uneven = 1, Tint = new(.66f, .60f, .48f, .5f), Thin = new(.34f, .29f, .20f) }), Rope = new("rope", new Wear(.5f, 0) { Uneven = .8f, Tint = new(.40f, .32f, .23f, .7f) }), Mould = new("loam", new Wear(.3f, 0, .55f, .4f) { Uneven = 1, Tint = new(.62f, .60f, .42f, 1) }, 1, true);
    private static readonly Look Page = new("washi", new Wear(.12f, 0) { Uneven = .3f, Both = true, Tint = new(.86f, .80f, .68f, .4f), Thin = new(.36f, .31f, .22f) }), Chalk = new("ash", default) { Plain = new(new(.045f, .028f, .020f, 1), 0, .95f) }, Glass = new("glaze", new Wear(.4f, .1f) { Tint = new(.30f, .38f, .30f, .3f) }), Pane = new("washi", new Wear(.2f, 0) { Uneven = .3f, Tint = new(1, .80f, .50f, .3f), Glow = 1.0f });

    private static readonly House Ship = new("wreck-ship", (m, fine, inside) =>
    {
        bool far = m.Coarse; const int strakes = 25;
        // ---- the planks. Each is a little round, so there is a line of dark between two. Some are broken off where the rock was.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < strakes; k++)
        {
            float mid = (k + .5f) / strakes, y0 = 6.05f * mid; int id = k + (s > 0 ? 60 : 0); var cuts = new List<(float From, float To)>(); if (s < 0 && Hole(y0, k) is { } hole) cuts.Add(hole);
            if (y0 is > 3.55f and < 4.25f) foreach (float p in Ports) cuts.Add((p - .36f, p + .36f)); if (Dice(id, 5) < .36f && y0 > 1.8f) { float x = -11 + 22 * Dice(id, 6); if (!cuts.Any(c => c.From < x + 1.6f && c.To > x - .4f)) cuts.Add((x, x + .5f + 1.1f * Dice(id, 7))); }
            float from = Stern; foreach (var (a, b) in cuts.OrderBy(c => c.From).Append((Bow, Bow))) { if (a > from + .05f) Plank(from, a); from = MathF.Max(from, b); }
            void Plank(float a, float b)
            {
                int columns = Math.Max(1, (int)((b - a) / (far ? 2.4f : 1.0f))); float tone = .78f + .42f * Dice(id * 7 + (int)(a * 3), 8); var look = mid > .80f && mid < .88f ? Ochre : mid > .88f ? Red : mid < .36f ? Slimy : Side;
                m.Sheet(look, (u, v) => { float x = float.Lerp(a, b, u), y = Sheer(x) * (k + v) / strakes, bulge = far ? 0 : .022f * MathF.Pow(MathF.Sin(MathF.PI * Math.Clamp(v, .02f, .98f)), .5f); return new(x, y, s * (Half(x, y) + bulge)); }, columns, far ? 1 : 4, new(0, 0, s), (u, v) => new(float.Lerp(a, b, u) + k * .73f, (k + v) * .25f), (u, v) => new(Vector3.One * tone * (.55f + .45f * MathF.Min(1, MathF.Sin(MathF.PI * v) * 2.2f)) * (.62f + .38f * Math.Clamp(y0 / 2, 0, 1)), 1));
            }
        }
        foreach (int s in (int[])[-1, 1]) foreach (var (a, b, many, high) in ((float, float, int, float)[])[(Stern, -6.95f, 6, 1.45f), (9.45f, Bow, 4, .95f)]) for (int k = 0; k < many; k++) { int id = k; float tone = .8f + .4f * Dice(k + (int)(a * 3) + s * 40, 70); m.Sheet(k == many - 1 ? Ochre : k % 3 == 2 ? Side : Red, (u, v) => { float x = float.Lerp(a, b, u), y = Sheer(x) + high * (id + v) / many; return new(x, y, s * (Half(x, y) + (far ? 0 : .022f * MathF.Pow(MathF.Sin(MathF.PI * Math.Clamp(v, .02f, .98f)), .5f)))); }, far ? 4 : 12, far ? 1 : 4, new(0, 0, s), (u, v) => new(float.Lerp(a, b, u) + id * .7f, (id + v) * .25f), (u, v) => new(Vector3.One * tone * (.55f + .45f * MathF.Min(1, MathF.Sin(MathF.PI * v) * 2.2f)), 1)); if (k == 0) foreach (float x in (float[])[a, b]) if (x is > -13 and < 13) m.Timber(Tar, new(x, Sheer(x) - .4f, s * (Half(x, 6) + .06f)), new(x, Rail(x < 0 ? x - .1f : x + .1f) + .05f, s * (Half(x, 7) + .06f)), .16f, .12f, Vector3.UnitX); }
        // What is left of the planks round the hole hangs from its nails, and the stone that did it lies where it lay.
        for (int i = 0; i < 9 && !far; i++) { float x = 2.6f + 4.2f * Dice(i, 71), y = .7f + 1.7f * Dice(i, 72), l = .5f + .9f * Dice(i, 73); int to = x > 4.6f ? -1 : 1; x = to > 0 ? 2.35f + .3f * Dice(i, 74) : 6.7f - .3f * Dice(i, 74); m.Timber(Side, new(x - to * .3f, y, -Half(x, y) - .02f), new(x + to * l, y - .28f * l - .35f * Dice(i, 75), -Half(x, y) + .75f * (Dice(i, 76) - .35f)), .30f, .07f, new(0, 1, .2f), Vector3.One * (.9f + .5f * Dice(i, 77)), .02f); }
        m.Stone(Boulder, new(7.6f, .75f, -4.35f), new(1.9f, 1.7f, 1.5f), .4f, .55f, null, far ? 8 : 30); m.Stone(Boulder, new(8.9f, .55f, -4.1f), new(1.2f, .9f, 1.0f), 1.4f, .5f, null, far ? 7 : 24); m.Stone(Boulder, new(1.7f, .5f, -4.4f), new(.9f, .6f, .8f), 2.4f, .5f, null, far ? 7 : 20);
        // Forty rains have grown on her.
        for (int i = 0; i < (far ? 0 : 180); i++) { int s = i % 3 == 0 ? 1 : -1, bunch = i / 14; float x = -13 + 27 * Dice(bunch, 78) + 1.0f * (Dice(i, 79) - .5f), y = (Dice(bunch, 80) < .5f ? Sheer(x) * .505f - .1f : Sheer(x)) + .02f; if (x is < -13.5f or > 13.8f || s < 0 && x is > 2.2f and < 7 && y < 4) continue; float l = .25f + 1.25f * Dice(i, 81) * Dice(bunch, 82); var from = new Vector3(x, y, s * (Half(x, y) + .13f)); fine.Stalk(Vine, from, new(x + .2f * (Dice(i, 83) - .5f), y - l, s * (Half(x, y - l) + .07f)), .035f + .03f * Dice(i, 84), Vector3.One * (.6f + .7f * Dice(i, 85))); }
        // ---- the wales, thick and tarred, and the rail
        foreach (int s in (int[])[-1, 1]) foreach (var (at, high, out_) in ((float, float, float)[])[(.505f, .26f, .11f), (.795f, .24f, .10f), (1, .13f, .10f)]) { if (at == 1) { for (int part = 0; part < 3; part++) { float a = part == 0 ? Stern : part == 1 ? -6.93f : 9.47f, b = part == 0 ? -6.97f : part == 1 ? 9.43f : Bow; m.Sheet(Beam, (u, v) => { float x = float.Lerp(a, b, u), y = Rail(x), q = v * MathF.Tau; return new(x, y + .07f * MathF.Sin(q), s * (Half(x, y) + .15f * MathF.Cos(q))); }, far ? 6 : 24, far ? 4 : 8, new(0, 1, 0), (u, v) => new(u * (b - a), v * .5f), null, (u, v, _) => new(0, MathF.Sin(v * MathF.Tau), s * MathF.Cos(v * MathF.Tau))); } continue; }
            for (int part = 0; part < 2; part++) { float a = part == 0 ? Stern : at < .6f && s < 0 ? 7.0f : 1, b = part == 0 ? at < .6f && s < 0 ? 2.3f : 1 : Bow - .1f; m.Sheet(Tar, (u, v) => { float x = float.Lerp(a, b, u), y = Sheer(x) * at + high * (v - .5f); return new(x, y, s * (Half(x, y) + (v is < .1f or > .9f ? 0 : out_))); }, far ? 8 : 40, far ? 3 : 8, new(0, 0, s), (u, v) => new(u * (b - a), v * .4f)); } }
        // ---- stem, keel, rudder and the flat stern with its windows
        for (int i = 0; i < 10; i++) { float y = i * .72f, z = y + .74f; float X(float q) { float low = 1 - Math.Clamp(q / 6, 0, 1); return Bow - 3.2f * low * low; } m.Timber(Tar, new(X(y) + .02f, y, 0), new(X(z) + .02f, z, 0), .30f, .34f, Vector3.UnitZ, null, .008f); } m.Log(Spar, new(13.0f, 6.9f, 0), new(21.5f, 9.8f, 0), .30f, .16f, new(0, -.1f, 0), null, .02f, far ? 6 : 14); m.Timber(Tar, new(-13.6f, .1f, 0), new(12.4f, .02f, 0), .34f, .40f, Vector3.UnitZ); m.Timber(Tar, new(-14.1f, .2f, 0), new(-14.35f, 6.1f, 0), .10f, 1.05f, Vector3.UnitZ, null, .01f);
        for (int k = 0; k < 17; k++) { float y = 3.1f + k * .33f; if (y is > 5.9f and < 6.75f) { foreach (var (a, b) in ((float, float)[])[(-1, -.80f), (-.32f, -.22f), (.22f, .32f), (.80f, 1)]) { float h = Half(Stern, y); m.Timber(Ochre, new(Stern - .02f, y, a * h), new(Stern - .02f, y, b * h), .33f, .10f, Vector3.UnitY); } continue; } float w = Half(Stern, MathF.Min(y, 8.4f)) * (y > 7.9f ? 1 - (y - 7.9f) * .35f : 1); m.Timber(y > 5 ? k % 3 == 0 ? Ochre : Red : Side, new(Stern - .02f, y, -w), new(Stern - .02f, y, w), .325f, .10f, Vector3.UnitY, Vector3.One * (.8f + .4f * Dice(k, 9)), .006f); }
        // ---- masts and yards, and what the wind has left of the sails
        foreach (var (x, foot, top, thick) in ((float, float, float, float)[])[(Mast, .2f, 24, .38f), (10.4f, 1, 20, .33f), (-9.15f, 3, 16.5f, .26f)]) { m.Log(Spar, new(x, foot, 0), new(x - .35f, top, 0), thick, thick * .42f, new(-.08f, 0, .06f), null, .015f, far ? 7 : 20); if (!far) for (float y = 5.6f; y < top - 2; y += 1.9f) m.Lash(Rope, new(x - .35f * (y - foot) / (top - foot), y, 0), Vector3.UnitY, thick * (1 - .5f * (y - foot) / (top - foot)) + .015f, .018f, 5, false); }
        Yard(m, Mast + .15f, 12.6f, 6.4f, .05f, 5.2f, 1, far); Yard(m, Mast - .02f, 18.4f, 4.4f, -.12f, 3.6f, 2, far); Yard(m, 10.45f, 11.0f, 5.2f, -.20f, 3.7f, 3, far); Yard(m, 10.3f, 15.8f, 3.5f, .10f, 0, 4, far); m.Log(Spar, new(-6.4f, 8.9f, .5f), new(-13.0f, 15.2f, -.2f), .11f, .06f, default, null, .02f, far ? 5 : 10);
        // ---- the ring at the top of the mast
        m.Turned(Beam, new(Mast - .2f, Nest - .12f, 0), [new(.2f, 0), new(1.02f, 0), new(1.08f, .06f), new(1.02f, .12f), new(.2f, .12f)], null, far ? 10 : 22); for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; m.Timber(Beam, new(Mast - .2f + MathF.Cos(a) * 1.0f, Nest, MathF.Sin(a) * 1.0f), new(Mast - .2f + MathF.Cos(a) * 1.08f, Nest + .95f, MathF.Sin(a) * 1.08f), .10f, .035f, new(-MathF.Sin(a), 0, MathF.Cos(a))); } m.Tube(Beam, [.. Enumerable.Range(0, 25).Select(i => { float a = i * MathF.Tau / 24; return new Vector3(Mast - .2f + MathF.Cos(a) * 1.08f, Nest + .95f, MathF.Sin(a) * 1.08f); })], _ => .04f, null, far ? 4 : 8);
        // ---- shrouds and stays
        foreach (var (x, top, wide) in ((float, float, float)[])[(Mast, Nest - .3f, 1.5f), (10.4f, 12.8f, 1.2f), (-9.15f, 12.0f, .9f)]) foreach (int s in (int[])[-1, 1])
        {
            Vector3 Low(float t) { float q = x + (t - .5f) * 2 * wide, y = Rail(q) - .25f; return new(q, y, s * (Half(q, y) + .16f)); } Vector3 High(float t) => new(x - .2f + (t - .5f) * .3f, top, s * .22f); int many = far ? 3 : 4; for (int i = 0; i < many; i++) { float t = i / (many - 1f); m.Tube(Rope, [Low(t), High(t)], _ => far ? .055f : .042f, null, far ? 3 : 6); } if (far) continue;
            int rungs = (int)((top - Rail(x)) / .40f); bool main = x == Mast; for (int r = 1; r < rungs; r++) { float h = r / (float)rungs; if (!main && Dice(r + (int)(x * 9) + s, 10) < .35f) continue; Vector3 a = Vector3.Lerp(Low(0), High(0), h), b = Vector3.Lerp(Low(1), High(1), h); fine.Tube(Rope, [a, (a + b) / 2 - new Vector3(0, .05f, 0), b], _ => .020f, null, 4); }
        }
        foreach (var (a, b) in ((Vector3, Vector3)[])[(new(21.2f, 9.7f, 0), new(10.1f, 18.8f, 0)), (new(15.5f, 7.8f, 0), new(10.2f, 12.9f, 0)), (new(11, 7, 0), new(Mast - .2f, 17.4f, 0)), (new(Mast - .3f, 23.0f, 0), new(10.1f, 19.4f, 0)), (new(-8, 7.1f, 0), new(Mast - .3f, 20, 0))]) m.Tube(Rope, [a, (a + b) / 2 - new Vector3(0, .35f, 0), b], _ => .045f, null, far ? 3 : 5);
        for (int i = 0; i < 4; i++) { float x = -8 + i * 6f, z = (i % 2 == 0 ? 1 : -1) * 1.2f; m.Tube(Rope, [new(x > 6 ? 10.1f : Mast - .2f, 15.5f - i * .5f, 0), new(x, 10.5f - .3f * i, z * 1.6f), new(x + .3f, 6.6f + .5f * Dice(i, 11), z * 2)], _ => .030f, null, 4); }

        // ---- the decks
        void Floor(Maker q, float y, float x0, float x1, bool under, params (float X0, float X1, float Z0, float Z1)[] open)
        {
            int columns = far ? 14 : (int)((x1 - x0) / .28f), rows = far ? 8 : 29; // One board beside the other, each with a tone of its own and a dark line between them.
            for (int k = 0; k < rows; k++) { float z0 = -3.95f + 7.9f * k / rows, z1 = -3.95f + 7.9f * (k + 1) / rows; int id = k + (int)(y * 10); float Z(float x, float v) => Math.Clamp(float.Lerp(z0, z1, v), -Half(x, y) + .02f, Half(x, y) - .02f); q.Sheet(Boards, (u, v) => { float x = float.Lerp(x0, x1, u); return new(x, y - (v is < .02f or > .98f ? .022f : 0), Z(x, v)); }, columns, far ? 1 : 5, Vector3.UnitY, (u, v) => new(float.Lerp(x0, x1, u) + id * .61f, (id + v) * .28f), (u, v) => new(Vector3.One * (.75f + .45f * Dice(id + 90 * (int)(u * 4 + .6f * Dice(id, 87)), 88)) * (v is < .02f or > .98f ? .12f : 1), 1), null, (u, v) => { float x = float.Lerp(x0, x1, u), z = float.Lerp(z0, z1, v); return MathF.Min(MathF.Abs(z0), MathF.Abs(z1)) > Half(x, y) || open.Any(o => At(o, x, z)); }); }
            if (under) for (float x = x0 + .7f; x < x1 - .3f; x += 1.55f) { float w = Half(x, y) - .05f; if (!open.Any(o => x > o.X0 - .1f && x < o.X1 + .1f)) q.Timber(Beam, new(x, y - .155f, -w), new(x, y - .155f, w), .20f, .22f, Vector3.UnitX, null, .010f); else { var o = open.First(o => x > o.X0 - .1f && x < o.X1 + .1f); q.Timber(Beam, new(x, y - .155f, -w), new(x, y - .155f, o.Z0 - .05f), .20f, .22f, Vector3.UnitX, null, .010f); q.Timber(Beam, new(x, y - .155f, o.Z1 + .05f), new(x, y - .155f, w), .20f, .22f, Vector3.UnitX, null, .010f); } }
            foreach (var o in open) foreach (var (a, b) in ((Vector3, Vector3)[])[(new(o.X0, y - .04f, o.Z0), new(o.X1, y - .04f, o.Z0)), (new(o.X0, y - .04f, o.Z1), new(o.X1, y - .04f, o.Z1)), (new(o.X0, y - .04f, o.Z0), new(o.X0, y - .04f, o.Z1)), (new(o.X1, y - .04f, o.Z0), new(o.X1, y - .04f, o.Z1))]) q.Timber(Beam, a, b, .12f, .16f, null, null, .004f);
        }
        Floor(m, Deck, Stern + .05f, 14.6f, true, Second, Hatch); Floor(m, Poop, Stern + .05f, -7.1f, true); Floor(m, 6.6f, 9.6f, 15.0f, true); Floor(inside, Tween, -12.2f, 13.2f, true, First, Hatch); Floor(inside, Hold, -11.0f, 11.6f, false);
        void Stair(Maker q, float x, float z, float from, float to) { float end = x - Rises * Run; foreach (int s in (int[])[-1, 1]) q.Timber(Beam, new(x + .22f, from + .02f, z + s * .47f), new(end - .05f, to - .05f, z + s * .47f), .24f, .05f, Vector3.UnitY, null, .005f); for (int i = 1; i <= Rises; i++) q.Timber(Boards, new(x - (i - .5f) * Run, from + (to - from) * i / (Rises + 1) - .025f, z - .46f), new(x - (i - .5f) * Run, from + (to - from) * i / (Rises + 1) - .025f, z + .46f), .30f, .045f, Vector3.UnitX, new(1.15f, 1.1f, 1.05f), .008f); }
        Stair(inside, -1.75f, 1.1f, Hold, Tween); Stair(inside, -6.35f, -1.2f, Tween, Deck); Stair(m, -4.95f, -2.3f, Deck, Poop);
        // The grating over the hatch lets the light through to the hold.
        for (int i = 0; i <= 9; i++) m.Timber(Beam, new(Hatch.X0 + i * .244f, Deck + .30f, Hatch.Z0), new(Hatch.X0 + i * .244f, Deck + .30f, Hatch.Z1), .055f, .06f, Vector3.UnitX); for (int i = 0; i <= 8; i++) m.Timber(Beam, new(Hatch.X0, Deck + .33f, Hatch.Z0 + i * .25f), new(Hatch.X1, Deck + .33f, Hatch.Z0 + i * .25f), .055f, .05f, Vector3.UnitZ); foreach (int s in (int[])[-1, 1]) { m.Timber(Tar, new(Hatch.X0 - .05f, Deck + .16f, s * 1.03f), new(Hatch.X1 + .05f, Deck + .16f, s * 1.03f), .34f, .08f, Vector3.UnitY); m.Timber(Tar, new(s < 0 ? Hatch.X0 : Hatch.X1, Deck + .16f, -1), new(s < 0 ? Hatch.X0 : Hatch.X1, Deck + .16f, 1), .34f, .08f, Vector3.UnitY); }
        // ---- the front of the cabin, with a door that stands open, and of the forecastle
        for (int i = 0; i < 27; i++) { float z = -3.45f + i * .26f; if (z is > -.42f and < .76f || z is > -2.0f and < -.5f && false) continue; if (MathF.Abs(z) < Half(-7.1f, 6) - .05f) m.Timber(Red, new(-7.12f, Deck, z), new(-7.12f, Poop - .1f, z), .25f, .05f, Vector3.UnitZ, Vector3.One * (.75f + .5f * Dice(i, 12)), .005f); if (MathF.Abs(z) < Half(9.55f, 6) - .05f && z is not (> .5f and < 1.4f)) m.Timber(Side, new(9.58f, Deck, z), new(9.58f, 6.5f, z), .25f, .05f, Vector3.UnitZ, Vector3.One * (.75f + .5f * Dice(i, 13)), .005f); } m.Timber(Beam, new(-7.10f, Poop - .14f, -.5f), new(-7.10f, Poop - .14f, .85f), .16f, .10f, Vector3.UnitY); foreach (float z in (float[])[-.47f, .80f]) m.Timber(Beam, new(-7.10f, Deck, z), new(-7.10f, Poop - .1f, z), .10f, .11f, Vector3.UnitZ); for (int i = 0; i < 4; i++) m.Timber(Red, new(-6.98f + i * .27f, Deck + .03f, .87f), new(-6.98f + i * .27f, Poop - .25f, .87f), .26f, .04f, Vector3.UnitX, Vector3.One * (.8f + .4f * Dice(i, 14)), .005f);
        for (int i = 0; i < 14; i++) { float x = -7.2f - .0f, z = -3.2f + i * .49f; m.Timber(Ochre, new(x, Poop, z), new(x, Poop + .85f, z), .07f, .07f, Vector3.UnitX); } m.Timber(Ochre, new(-7.2f, Poop + .88f, -3.0f), new(-7.2f, Poop + .88f, 3.3f), .12f, .08f, Vector3.UnitX);
        // Moss and earth lie against her, as high as the sea once stood.
        m.Sheet(Mould, (u, v) => { float a = u * MathF.Tau, x = .5f + 17 * MathF.Cos(a) * (1 - .30f * v), z = MathF.Sin(a), side = MathF.Sign(z) * (Half(Math.Clamp(x, Stern, 12), .85f) + .2f) * MathF.Min(1, MathF.Abs(z) * 3); z = float.Lerp(5.4f * z, side, v); float hole = MathF.Exp(-MathF.Pow((x - 4.6f) / 2.3f, 2)) * (z < 0 ? 1 : 0); return new(x, .47f + (.50f * MathF.Sin(v * 1.7f) * (.55f + .6f * Maker.Wave(x * .6f, z + 3, 1322) * .5f + .3f)) * (1 - .92f * hole), z); }, far ? 24 : 80, far ? 3 : 9, Vector3.UnitY, (u, v) => new(u * 44, v * 3));
        if (far) return;

        // ---- inside: ribs, knees, ballast, casks
        for (float x = -12.6f; x < 13.5f; x += 1.04f) foreach (int s in (int[])[-1, 1]) { bool hole = s < 0 && x is > 2.9f and < 6.5f; float top = Rail(x) - .1f; Vector3 P(float y) => new(x, y, s * (Half(x, y) - .09f)); float gap = hole ? .5f + .5f * Dice((int)(x * 4), 15) : 0; float start = hole ? 2.5f - gap * .3f : .25f; int n = 9; for (int i = 0; i < n; i++) { float a = float.Lerp(start, top, i / (float)n), b = float.Lerp(start, top, (i + 1f) / n); inside.Timber(Beam, P(a), P(b + .02f), .30f, .21f, Vector3.UnitX, null, .006f); } if (hole) inside.Timber(Beam, P(.2f), P(.55f + .3f * gap), .30f, .21f, Vector3.UnitX, null, .02f); }
        for (float x = -11; x < 12; x += 3.1f) foreach (float y in (float[])[Tween, Deck]) if (x is not (> -4.5f and < -1)) foreach (int s in (int[])[-1, 1]) inside.Timber(Beam, new(x, y - .75f, s * (Half(x, y - .75f) - .17f)), new(x, y - .22f, s * (Half(x, y) - .75f)), .16f, .14f, Vector3.UnitX);
        for (int i = 0; i < 64; i++) { float x = -10 + 21 * Dice(i, 16), z = (Dice(i, 17) * 2 - 1); if (x is > 2 and < 7.2f && z < .3f || x is > -5 and < -1 && z > -.1f) continue; z = MathF.Sign(z) * (.45f + .55f * MathF.Abs(z)) * (Half(x, 1.1f) - .3f); inside.Stone(Looks.Pebble, new(x, Hold + .03f, z), new Vector3(.34f, .22f, .28f) * (.6f + .8f * Dice(i, 18)), i, .3f, null, 7); }
        for (int i = 0; i < 11; i++) { float x = i < 6 ? -9.6f + i * .86f : 7.6f + (i - 6) * .84f, z = i < 6 ? -1.75f : 1.45f - .10f * (i - 6); /* The first one of the bow loses its lid. See ShipsHold. */ if (i != 6) Things.Put(inside, new(x, Hold + .02f, z), i * 1.3f, q => Cask(q), i == 3 ? 1.2f : 0); }
        // The hammock, his chest, and boots that dry since that night.
        inside.Sheet(Sail, (u, v) => { float x = 6.2f + 2.1f * u, sag = MathF.Sin(u * MathF.PI); return new(x, 4.35f - .62f * sag + .20f * MathF.Pow(v * 2 - 1, 2) * sag, -1.9f + (v - .5f) * .75f * MathF.Sqrt(sag + .02f)); }, 24, 8, Vector3.UnitY, (u, v) => new(u * 2.1f, v)); foreach (var (a, b) in ((Vector3, Vector3)[])[(new(6.2f, 4.35f, -1.9f), new(5.8f, 4.85f, -1.9f)), (new(8.3f, 4.35f, -1.9f), new(8.7f, 4.85f, -1.9f))]) inside.Cord(Rope, .012f, a, b); Things.Put(inside, new(7.4f, Tween, -2.65f), 0, q => Things.Chest(q, .9f, .45f, .45f));
        // ---- the cabin: a table with a chart on it, a bench, a bed in the wall, windows of bad glass
        inside.Timber(Beam, new(-11.85f, Deck + .74f, 0), new(-10.35f, Deck + .74f, 0), 1.0f, .06f, Vector3.UnitZ, new(1.5f, 1.4f, 1.3f), .005f); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) inside.Turned(Beam, new(-11.1f + x * .62f, Deck, z * .38f), [new(.05f, 0), new(.045f, .1f), new(.07f, .2f), new(.04f, .35f), new(.075f, .5f), new(.05f, .72f)], null, 14); inside.Sheet(Page, (u, v) => new(-11.6f + .75f * u, Deck + .773f + .004f * MathF.Sin(u * 9 + v * 4), -.35f + .6f * v), 10, 8, Vector3.UnitY, (u, v) => new(u, v)); Things.Put(inside, new(-10.55f, Deck + .77f, -.3f), .4f, q => { q.Turned(Glass, default, [new(0, 0), new(.045f, 0), new(.05f, .02f), new(.05f, .14f), new(.018f, .18f), new(.016f, .24f), new(.022f, .245f), new(.012f, .24f)], null, 18); }); Things.Put(inside, new(-11.0f, Deck, .95f), 0, q => { q.Slab(Beam, new(0, .40f, 0), new(.9f, .05f, .32f), 0, new(1.4f, 1.3f, 1.2f)); foreach (int s in (int[])[-1, 1]) q.Box(Beam, new(.06f, .38f, .28f), new Vector3(s * .36f, .19f, 0)); });
        inside.Timber(Beam, new(-13.4f, Deck + .45f, 1.6f), new(-11.5f, Deck + .45f, 1.6f), .85f, .06f, Vector3.UnitZ); inside.Box(Sail, new(1.8f, .13f, .72f), new Vector3(-12.4f, Deck + .54f, 1.6f), new(.9f, .85f, .75f), .05f); inside.Box(Looks.Indigo, new(1.1f, .05f, .80f), new Vector3(-12.0f, Deck + .62f, 1.6f), null, .02f); foreach (var (a, b) in ((float, float)[])[(-.80f, -.32f), (-.22f, .22f), (.32f, .80f)]) { float h = Half(Stern, 6.3f); for (int i = 0; i <= 3; i++) m.Timber(Ochre, new(Stern - .02f, 5.9f, h * float.Lerp(a, b, i / 3f)), new(Stern - .02f, 6.75f, h * float.Lerp(a, b, i / 3f)), .035f, .05f, Vector3.UnitZ); for (int i = 0; i <= 3; i++) m.Timber(Ochre, new(Stern - .02f, 5.92f + i * .27f, h * a), new(Stern - .02f, 5.92f + i * .27f, h * b), .035f, .05f, Vector3.UnitY); }
    }, 19) { Plain = 62, Joined = 90, Casts = 0b0111 };

    /// <summary>A yard with a rag of its sail. The sea has torn it from below.</summary>
    private static void Yard(Maker m, float x, float y, float half, float lean, float drop, int seed, bool far)
    {
        // They are braced round, as on the evening when he saw the light before the bow.
        var (sin, cos) = MathF.SinCos(.78f + .30f * Dice(seed, 86)); Vector3 P(float t) => new(x + sin * t * half, y + lean * t * half, -cos * t * half); var wind = new Vector3(cos, 0, sin); m.Log(Spar, P(-1), P(0), .10f, .21f, default, null, .02f, far ? 5 : 12); m.Log(Spar, P(0), P(1), .21f, .10f, default, null, .02f, far ? 5 : 12); if (drop == 0) { for (int i = 0; i < 16; i++) { var c = P(-.9f + i * .12f); m.Stone(Sail, c + new Vector3(.02f, -.14f, 0), new(.24f, .22f, .5f), i, .1f, null, far ? 5 : 10); } return; }
        // The edge is a line of its own, torn into tongues.
        float Rag(float u) => Math.Clamp(.62f + .55f * Maker.Wave(u * 4.6f + seed * 7, .5f, 1324) + .30f * Maker.Wave(u * 19, seed, 1325), .06f, 1); m.Sheet(Sail, (u, v) => { var top = P((u * 2 - 1) * .94f); return top + wind * (.16f + (.9f * MathF.Sin(v * 2.4f) + .18f * MathF.Sin(u * 11 + v * 3 + seed)) * MathF.Min(1, v * 2)) + new Vector3(0, -.12f - drop * v * Rag(u), 0); }, far ? 16 : 52, far ? 6 : 16, wind, (u, v) => new(u * half * 2, v * drop), (u, v) => new(Vector3.One * (.65f + .5f * Maker.Wave(u * 5, v * 4 + seed, 1323)) * (MathF.Abs(u * 6 % 1 - .5f) > .47f ? .6f : 1), 1), null, (u, v) => v is > .15f and < .9f && Maker.Wave(u * 6 + seed, v * 4, 1326) > .80f);
        if (!far) for (int i = 0; i < 20; i++) m.Lash(Rope, P(-.92f + i * .097f), Vector3.Normalize(P(1) - P(-1)), .125f - .06f * MathF.Abs(-.92f + i * .097f), .012f, 2, false);
    }
    internal static void Cask(Maker m) => Staves(m, [new(0, .02f), new(.25f, .02f), new(.27f, 0), new(.32f, .22f), new(.345f, .45f), new(.32f, .68f), new(.27f, .90f), new(.25f, .88f), new(0, .87f)]);
    internal static void Staves(Maker m, ReadOnlySpan<Vector2> profile) { m.Turned(Beam, default, profile, new(1.1f, 1.0f, .9f), 22, null, .004f); foreach (var (y, r) in ((float, float)[])[(.10f, .295f), (.28f, .333f), (.62f, .333f), (.80f, .295f)]) m.Turned(Looks.Iron, new(0, y - .025f, 0), [new(r, 0), new(r + .006f, .005f), new(r + .006f, .045f), new(r, .05f)], null, 22, ring: true); }

    /// <summary>The boat that he builds from what the ship still has, keel up on two trestles.</summary>
    private static readonly House Boat = new("wreck-boat", (m, _, _) =>
    {
        const float s = .30f; foreach (int side in (int[])[-1, 1]) for (int k = 0; k < 8; k++) { int id = k; if (side > 0 && k > 5) continue; m.Sheet(Side, (u, v) => { float x = float.Lerp(-7, 13.5f, u), y = 3.2f * (id + v) / 8, w = Half(x, y) * (1 - .25f * Smooth(-3, -7, x)); return new((x - 3.2f) * s, 1.45f - y * s * .72f, side * w * s * .72f + side * .010f * (1 - v)); }, 26, 1, new(0, .3f, side), (u, v) => new(u * 6, (id + v) * .14f), (_, v) => new(Vector3.One * (1.15f + .5f * Dice(id + side * 20, 30)) * (.7f + .3f * v), 1)); }
        m.Timber(Beam, new(-3.0f, 1.47f, 0), new(2.6f, 1.47f, 0), .07f, .09f, Vector3.UnitZ); for (int i = 0; i < 9; i++) { float x = -6 + i * 2; m.Tube(Beam, [.. Enumerable.Range(0, 7).Select(j => { float a = (j - 3) / 3f, y = 3.1f * MathF.Pow(MathF.Abs(a), 1.7f); return new Vector3((x - 3.2f) * s, 1.40f - y * s * .72f, MathF.Sign(a) * (Half(x, MathF.Max(y, .1f)) * s * .72f - .02f) * (a == 0 ? 0 : 1)); })], _ => .022f, null, 5); }
        foreach (float x in (float[])[-1.7f, 1.5f]) { m.Timber(Beam, new(x, .74f, -.95f), new(x, .74f, .95f), .10f, .09f, Vector3.UnitX); foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Timber(Beam, new(x, .74f, a * .75f), new(x + b * .28f, -.1f, a * .85f), .07f, .05f, Vector3.UnitX); }
        for (int i = 0; i < 26; i++) m.Sheet(Looks.Hinoki, (u, v) => { float a = u * 5 + i, r = .03f + .012f * u; return new(-2.5f + 5 * Dice(i, 31) + MathF.Cos(a) * r, .04f + MathF.Sin(a) * r, -1.2f + 2.4f * Dice(i, 32) + .035f * v); }, 8, 1, Vector3.UnitY, (u, v) => new(u * .2f, v * .04f), null);
    }, 3.4f) { Casts = 0b0011 };

    /// <summary>What hangs in the wood on the hill: an iron basket on a pole, and split wood under a mat.</summary>
    private static readonly House Basket = new("wreck-basket", (m, _, _) =>
    {
        m.Log(Tar, new(0, -.4f, 0), new(0, .95f, 0), .10f, .085f, default, null, .05f, 12); foreach (int s in (int[])[-1, 1]) { m.Timber(Tar, new(s * .55f, -.1f, 0), new(s * .06f, .6f, 0), .09f, .08f, Vector3.UnitZ); m.Timber(Tar, new(0, -.1f, s * .55f), new(0, .6f, s * .06f), .09f, .08f, Vector3.UnitX); } foreach (var (y, r) in ((float, float)[])[(.95f, .16f), (1.15f, .28f), (1.40f, .36f)]) m.Tube(Looks.Iron, [.. Enumerable.Range(0, 25).Select(i => { float a = i * MathF.Tau / 24; return new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r); })], _ => .012f, null, 6); for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; Vector3 P(float r, float y) => new(MathF.Cos(a) * r, y, MathF.Sin(a) * r); m.Tube(Looks.Iron, [P(.02f, .93f), P(.16f, .95f), P(.28f, 1.15f), P(.36f, 1.40f), P(.39f, 1.47f)], _ => .010f, null, 6); }
        m.Turned(Looks.Ash, new(0, .97f, 0), [new(0, .16f), new(.12f, .14f), new(.24f, .11f), new(.25f, .10f)], null, 20, null, .01f); for (int i = 0; i < 7; i++) m.Log(Looks.Coal, new(-.15f + .3f * Dice(i, 33), 1.10f, -.15f + .3f * Dice(i, 34)), new(.15f - .3f * Dice(i, 35), 1.16f, .15f - .3f * Dice(i, 36)), .022f, .015f, default, null, .2f, 6);
    }, 1.4f) { Casts = 0b0011 }, Wood = new("wreck-wood", (m, _, _) => Things.Firewood(m, 1.5f, .75f, .42f), 1);

    /// <summary>What is left of a tree: grey bark, a pale face with rings, and the wedge where the axe went in.</summary>
    private static readonly House Stump = new("wreck-stump", (m, _, _) => { float R(float a, float y) => .30f + .025f * MathF.Sin(a * 5) + .16f * MathF.Exp(-y * 6) * (1 + .6f * MathF.Cos(a * 4 + 1)); m.Sheet(Tar, (u, v) => { float a = u * MathF.Tau, y = -.15f + .60f * v; return new(MathF.Cos(a) * R(a, MathF.Max(0, y)), y + (v > .99f ? .05f * MathF.Sin(a) : 0), MathF.Sin(a) * R(a, MathF.Max(0, y))); }, 18, 5, Vector3.UnitY, (u, v) => new(v * .6f, u * 2), (_, _) => new(1.3f, 1.25f, 1.15f, 1), (u, _, _) => { float a = u * MathF.Tau; return new(MathF.Cos(a), .1f, MathF.Sin(a)); }); m.Sheet(Looks.Hinoki, (u, v) => { float a = u * MathF.Tau, r = v * R(a, .45f); return new(MathF.Cos(a) * r, .45f + .05f * MathF.Sin(a) * v, MathF.Sin(a) * r); }, 18, 4, Vector3.UnitY, (u, v) => new(v * .06f, u * .3f), (_, v) => new(new Vector3(1.25f, 1.1f, .85f) * (.8f + .3f * MathF.Abs(MathF.Sin(v * 14))), 1)); }, .8f);

    // ---------------------------------------------------------------- the drawings

    /// <summary>One line of chalk on a sheet, a little over the paper, thicker in the middle than at its ends.</summary>
    private static void Line(Maker m, float thick, params ReadOnlySpan<Vector2> through)
    {
        var p = through.ToArray(); int n = Math.Max(2, p.Length == 2 ? 2 : (p.Length - 1) * 3); Vector2 At(float t) { float s = t * (p.Length - 1); int i = Math.Min((int)s, p.Length - 2); s -= i; Vector2 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b * 2 - c, d = i + 2 < p.Length ? p[i + 2] : c * 2 - b; return .5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (3 * b - a - 3 * c + d) * s * s * s); }
        m.Sheet(Chalk, (u, v) => { var q = At(u); var on = At(MathF.Min(1, u + .02f)) - At(MathF.Max(0, u - .02f)); var side = on.LengthSquared() < 1e-12f ? Vector2.UnitY : Vector2.Normalize(new(-on.Y, on.X)); q += side * ((v - .5f) * thick * (.35f + .65f * MathF.Sin(MathF.PI * Math.Clamp(u, .05f, .95f)))); return new(q.X, q.Y, .0014f); }, n, 1, Vector3.UnitZ, (_, _) => default, null, (_, _, _) => Vector3.UnitZ);
    }
    private static void Sheet_(Maker m, float wide, float high, int seed) => m.Sheet(Page, (u, v) => new((u - .5f) * wide, (v - .5f) * high, .006f * MathF.Sin(u * 3 + seed) * v * 0), 2, 2, Vector3.UnitZ, (u, v) => new(u * wide + seed * .13f, v * high));
    /// <summary>A face of the village in twenty lines. No two are the same, and all of them are about to laugh.</summary>
    private static void Face(Maker m, int k, float s, bool laughs = true)
    {
        float D(uint row) => Dice(k * 31 + 7, 40 + row); float wide = .30f + .07f * D(0), chin = .40f + .07f * D(1), old = D(2), turn = .10f * (D(3) - .5f), eye = .125f + .03f * D(4), t = .012f * s; Vector2 P(float x, float y) => new(x * s, y * s); int hair = (int)(D(5) * 4.99f);
        Line(m, t, P(-wide, .16f), P(-wide * .98f, -.08f), P(-wide * .62f, -chin * .78f), P(turn * .5f, -chin), P(wide * .62f, -chin * .78f), P(wide * .98f, -.08f), P(wide, .16f)); foreach (int q in (int[])[-1, 1]) Line(m, t * .8f, P(q * wide, .06f), P(q * (wide + .06f), .05f), P(q * (wide + .04f), -.07f), P(q * wide * .97f, -.09f));
        if (hair == 0) { Line(m, t * 1.8f, P(-wide, .14f), P(-wide * .8f, .36f), P(0, .45f), P(wide * .8f, .36f), P(wide, .14f)); Line(m, t * 2.6f, P(-.10f, .46f), P(0, .56f), P(.10f, .46f)); for (int i = 0; i < 6; i++) Line(m, t * .7f, P(-wide * .85f + i * wide * .34f, .24f), P(-wide * .5f + i * wide * .2f, .40f)); } else if (hair == 1) { Line(m, t * 1.6f, P(-wide * 1.05f, .10f), P(-wide * .95f, .34f), P(0, .44f), P(wide * .95f, .34f), P(wide * 1.05f, .10f)); Line(m, t, P(-wide, .20f), P(0, .27f), P(wide, .20f)); Line(m, t * .9f, P(wide * .9f, .24f), P(wide + .14f, .20f), P(wide + .10f, .06f)); } else if (hair == 2) { Line(m, t, P(-.62f, .17f), P(-.3f, .30f), P(0, .50f), P(.3f, .30f), P(.62f, .17f)); Line(m, t, P(-.62f, .17f), P(0, .21f), P(.62f, .17f)); for (int i = 0; i < 7; i++) Line(m, t * .5f, P(-.45f + i * .15f, .19f), P(-.12f + i * .04f, .42f)); } else if (hair == 3) { Line(m, t, P(-wide, .14f), P(-wide * .75f, .35f), P(0, .43f), P(wide * .75f, .35f), P(wide, .14f)); for (int i = 0; i < 5; i++) Line(m, t * .6f, P(-wide * 1.02f, .02f + i * .03f), P(-wide * 1.10f, .06f + i * .03f)); } else { Line(m, t * 3.2f, P(-wide * 1.02f, -.25f), P(-wide * 1.10f, .10f), P(-wide * .7f, .38f), P(0, .45f), P(wide * .7f, .38f), P(wide * 1.10f, .10f), P(wide * 1.02f, -.25f)); Line(m, t, P(0, .43f), P(-.12f, .30f), P(-wide * .9f, .12f)); Line(m, t, P(0, .43f), P(.12f, .30f), P(wide * .9f, .12f)); }
        foreach (int q in (int[])[-1, 1]) { float x = q * eye + turn; Line(m, t * 1.1f, P(x - .065f, .035f), P(x, laughs ? .062f : .05f), P(x + .065f, .035f)); if (!laughs) Line(m, t * 1.8f, P(x - .018f, .032f), P(x + .018f, .032f)); Line(m, t * (1 + D(6)), P(x - .08f, .125f), P(x, .15f + .02f * D(7)), P(x + .08f, .125f)); if (old > .5f) for (int i = 0; i < 2; i++) Line(m, t * .5f, P(x + q * .085f, .04f - i * .02f), P(x + q * .13f, .06f - i * .045f)); }
        Line(m, t * .8f, P(turn + .01f, .05f), P(turn + .035f, -.07f), P(turn - .005f, -.10f)); float smile = laughs ? .035f + .03f * D(8) : -.012f; Line(m, t * 1.2f, P(turn * .8f - .11f, -.19f + smile), P(turn * .8f, -.205f - smile * .3f), P(turn * .8f + .11f, -.19f + smile)); if (laughs && D(9) > .45f) Line(m, t * .8f, P(turn * .8f - .10f, -.19f + smile), P(turn * .8f, -.27f), P(turn * .8f + .10f, -.19f + smile)); if (old > .55f) foreach (int q in (int[])[-1, 1]) Line(m, t * .5f, P(q * .09f + turn, -.08f), P(q * .15f + turn, -.17f)); if (D(10) > .78f) for (int i = 0; i < 7; i++) Line(m, t * .5f, P(-.09f + i * .03f, -.27f), P(-.06f + i * .02f, -.42f - .05f * D(11)));
        Line(m, t, P(-.09f, -chin * .98f), P(-.14f, -.52f), P(-.44f, -.62f)); Line(m, t, P(.09f, -chin * .98f), P(.14f, -.52f), P(.44f, -.62f)); Line(m, t, P(-.14f, -.52f), P(.03f, -.66f)); Line(m, t, P(.14f, -.52f), P(-.02f, -.66f));
    }
    private const int Portraits = 40;
    /// <summary>They hang on lines along both sides, between the decks, so that one walks through the village.</summary>
    private static readonly House Faces = new("wreck-faces", (m, _, _) =>
    {
        for (int k = 0; k < Portraits; k++)
        {
            bool port = k % 2 == 0; float x = -4.2f + (k / 2) * .66f, z = port ? -2.15f : 2.15f, side = Half(x, 4) - 1.0f; z = (port ? -1 : 1) * MathF.Min(2.35f, side); int id = k; if (x is > 5.6f and < 8.9f && port) continue; float s = .34f + .10f * Dice(k, 60); Things.Put(m, new(x + .10f * (Dice(k, 61) - .5f), 4.18f + .10f * (Dice(k, 62) - .5f), z), (port ? 0 : MathF.PI) + .14f * (Dice(k, 63) - .5f), q => { Sheet_(q, s * 1.06f, s * 1.36f, id); Face(q, id, s * .86f); q.Box(Looks.Bamboo, new(.012f, .05f, .012f), new Vector3(0, s * .68f, .004f)); }, .05f * (Dice(k, 64) - .5f));
        }
        foreach (int s in (int[])[-1, 1]) { float Z(float x) => s * MathF.Min(2.35f, Half(x, 4) - 1.0f); m.Tube(Rope, [.. Enumerable.Range(0, 28).Select(i => { float x = -4.7f + i * .5f; return new Vector3(x, 4.46f - .05f * MathF.Abs(MathF.Sin(i * .78f)), Z(x)); })], _ => .006f, null, 5); }
    }, 8) { Joined = 30, Throws = false };
    private static readonly House Loose = new("wreck-loose", (m, _, _) => { for (int i = 0; i < 5; i++) { int id = 50 + i; Things.Put(m, new(-1.0f + .5f * i, .008f + .002f * i, -.75f + .22f * MathF.Sin(i * 2.1f)), 0, q => { q.At = Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateRotationY(MathF.PI + .5f * (Dice(id, 65) - .5f)) * q.At; Sheet_(q, .36f, .46f, id); Face(q, id, .30f); }); m.Stone(Looks.Pebble, new(-.9f + .5f * i, .02f, -.93f + .22f * MathF.Sin(i * 2.1f)), new(.06f, .035f, .05f), i, 0, null, 10); } }, 1.6f) { Throws = false };
    /// <summary>The hill, the basket and the people around it, seen from the water.</summary>
    private static readonly House Truth = new("wreck-truth", (m, _, _) =>
    {
        Sheet_(m, .62f, .44f, 3); m.Sheet(Page, (u, v) => new((.5f - u) * .62f, (v - .5f) * .44f, -.002f), 1, 1, -Vector3.UnitZ, (u, v) => new(u * .6f, v * .4f)); Line(m, .006f, new(-.29f, -.07f), new(-.18f, -.03f), new(-.05f, .035f), new(.08f, .04f), new(.20f, -.01f), new(.29f, -.05f)); for (int i = 0; i < 9; i++) Line(m, .003f, new(-.28f + i * .062f, -.14f - .012f * (i % 3)), new(-.25f + i * .062f, -.13f - .012f * (i % 3)), new(-.22f + i * .062f, -.14f - .012f * (i % 3)));
        Line(m, .005f, new(.015f, .04f), new(.015f, .10f)); Line(m, .004f, new(-.01f, .125f), new(.0f, .10f), new(.03f, .10f), new(.04f, .125f)); for (int i = 0; i < 6; i++) Line(m, .004f, new(.0f + i * .006f, .125f), new(-.01f + i * .010f, .155f + .012f * (i % 2)), new(.005f + i * .005f, .185f + .01f * (i % 3))); for (int i = 0; i < 9; i++) { float a = i * .35f + .15f; Line(m, .002f, new(.015f + MathF.Cos(a) * .09f, .15f + MathF.Sin(a) * .06f), new(.015f + MathF.Cos(a) * .14f, .15f + MathF.Sin(a) * .09f)); }
        for (int k = 0; k < 9; k++) { float x = -.225f + k * .055f + (k > 4 ? .035f : 0), y = .045f - 1.6f * x * x - .015f * MathF.Abs(x); int id = k; Things.Put(m, new(x, y + .052f, 0), 0, q => Face(q, id * 4 + 1, .058f, false)); Line(m, .003f, new(x - .020f, y + .014f), new(x - .024f, y - .045f)); Line(m, .003f, new(x + .020f, y + .014f), new(x + .024f, y - .045f)); }
    }, .5f) { Throws = false };
    /// <summary>The last sheet: a hunter and a dog from behind.</summary>
    private static readonly House Farewell = new("wreck-farewell", (m, _, _) =>
    {
        Sheet_(m, .30f, .40f, 5); Line(m, .004f, new(-.05f, .13f), new(-.03f, .165f), new(.0f, .17f), new(.03f, .16f), new(.04f, .13f), new(-.05f, .13f)); Line(m, .004f, new(-.10f, .125f), new(0, .145f), new(.09f, .125f)); Line(m, .004f, new(-.035f, .115f), new(-.075f, .07f), new(-.08f, -.02f), new(-.095f, -.09f)); Line(m, .004f, new(.03f, .115f), new(.07f, .07f), new(.072f, -.02f), new(.085f, -.09f)); Line(m, .003f, new(-.095f, -.09f), new(0, -.10f), new(.085f, -.09f)); Line(m, .005f, new(-.03f, -.10f), new(-.035f, -.16f)); Line(m, .005f, new(.03f, -.10f), new(.04f, -.155f)); Line(m, .005f, new(.09f, .03f), new(.03f, -.02f), new(-.04f, -.05f)); foreach (int i in (int[])[0, 1, 2]) Line(m, .0025f, new(-.03f + i * .03f, .09f), new(-.035f + i * .035f, -.07f)); Line(m, .004f, new(.10f, -.13f), new(.095f, -.08f), new(.115f, -.05f), new(.135f, -.08f), new(.13f, -.14f)); Line(m, .004f, new(.105f, -.05f), new(.10f, -.02f), new(.115f, -.035f), new(.128f, -.018f), new(.128f, -.05f)); Line(m, .006f, new(.112f, -.04f), new(.114f, -.04f)); Line(m, .004f, new(.13f, -.12f), new(.145f, -.10f), new(.14f, -.08f)); Line(m, .002f, new(-.13f, -.165f), new(0, -.17f), new(.13f, -.16f));
    }, .4f) { Throws = false }, Wares = new("wreck-wares", (m, _, _) => { for (int i = 0; i < 5; i++) Things.Put(m, new(-.5f + i * .09f, .006f, .12f), .1f * i, q => { q.Turned(Looks.Steel, new(0, 0, -.05f), [new(0, .004f), new(.018f, .008f), new(.022f, .014f)], null, 12); q.Tube(Looks.Steel, [new(0, .012f, -.03f), new(0, .006f, .09f)], _ => .004f, null, 5); }); for (int i = 0; i < 16; i++) m.Turned(Looks.Rubbed, new(-.05f + .045f * (i % 6), .002f, .05f + .05f * (i / 6)), [new(0, .004f), new(.012f, .005f), new(.014f, 0)], null, 10); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Iron, [.. Enumerable.Range(0, 17).Select(i => { float a = i * MathF.Tau / 16; return new Vector3(.36f + s * .032f + MathF.Cos(a) * .024f, .012f, .1f + MathF.Sin(a) * .024f); })], _ => .002f, null, 5); }, .7f);

    // ---------------------------------------------------------------- the picture

    /// <summary>Where the way leaves the road hangs one of them. Whoever passes knows the face from the village.</summary>
    private static readonly House Sign = new("wreck-sign", (m, _, _) => { m.Log(Tar, new(0, -.4f, 0), new(.03f, 1.75f, 0), .055f, .045f, default, new(1.3f, 1.2f, 1.1f), .05f, 10); m.Timber(Spar, new(0, 1.12f, .055f), new(0, 1.72f, .055f), .42f, .025f, Vector3.UnitX, null, .004f); m.Timber(Spar, new(-.30f, 1.80f, .06f), new(.32f, 1.82f, .06f), .20f, .02f, Vector3.UnitZ, null, .004f); Things.Put(m, new(0, 1.42f, .072f), 0, q => { Sheet_(q, .37f, .47f, 9); Face(q, 12, .31f); }, 0, .03f); Things.Put(m, new(.02f, 1.02f, .06f), 0, q => Line(q, .02f, new(-.16f, 0), new(.10f, 0))); }, 1);
    private static Matrix4x4 Set(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var lit = new List<Instance>(); void burn(Vector3 at, float size, float least, float strong, int own) { if (Wayside.Burning(canvas, at, size, least, strong, own) is { } one) lit.Add(one); }
        Shows(w, canvas, burn); Wayside.Flames(canvas, lit, "wreck-flames");
    }
    private static void Shows(ProjectGame w, Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        float far = Far(canvas.Eye, Lies); if (far > 760) return; if (Ship.Beside() | Faces.Beside() | Boat.Beside() | Truth.Beside() | Basket.Beside() | ShipsHold.Beside_()) { if (Show.Stage == null) return; while (Ship.Ahead() | Faces.Ahead() | Boat.Ahead() | Truth.Ahead() | Basket.Ahead() | ShipsHold.Ahead()) { } }
        string end = End(w); float t = canvas.Time; bool night = Night(w); Ship.Draw(canvas, Set(In(0, 0, 0))); if (Far(canvas.Eye, Way[0]) < 60) Sign.Draw(canvas, Set(Ground.On(Way[0] + new Vector3(2.0f, 0, 1.6f)), 2.7f)); if (far < 260) Stump.Many(canvas, [.. Stumps.Value.Where(i => canvas.Sees(i.Model.Translation, 1, 260))], "lane"); if (Far(canvas.Eye, Fire) < 160) { Basket.Draw(canvas, Set(Ground.On(Fire))); if (w.Fact("wreck.wood") == "") Wood.Draw(canvas, Set(Ground.On(Fire + new Vector3(-1.35f, 0, .5f)), 1.2f)); }
        if (night && end != "home" && far < 420)
        {
            // Light in the windows of the stern, one lamp above the table, and when he keeps a shop a row of them along the rail.
            float flicker = 1 + .06f * MathF.Sin(t * 6.7f); var lamp = In(-11.1f, Poop - .42f, 0); foreach (int s in (int[])[-1, 0, 1]) burn(In(Stern - .12f, 6.3f, s * 1.3f), .42f, .006f, 1.3f * flicker, 40 + s); if (far < 60) { Finds.Lantern(canvas, lamp, .45f); burn(lamp, .20f, .004f, 1.1f, 44); canvas.Lights.Add(LocalLight.Point(lamp - new Vector3(0, .1f, 0), new Vector3(1, .56f, .24f) * 1.1f * flicker, 7, false) with { Scatter = .06f }); }
            if (end == "shop") for (int i = 0; i < 7; i++) { float x = -5.6f + i * 2.2f; var at = In(x, Rail(x) + .45f + .05f * MathF.Sin(t * 1.3f + i), -Half(x, 6) - .05f); Finds.Lantern(canvas, at, .85f); burn(at, .30f, .008f, 1.2f, 50 + i); if (i % 2 == 0 && far < 60) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, -.2f, -.4f), new Vector3(1, .50f, .20f) * .8f, 8, false) with { Scatter = .08f }); }
        }
        if (far > 55) return; ShipsHold.Draw(canvas, w); var eyes = w.Hunter.Eyes;
        // Between the decks it is dark, so two small lamps hang where he walks.
        if (end != "home" && far < 32) foreach (float x in (float[])[-.6f, 8.8f]) { var at = In(x, Deck - .42f, .1f); Finds.Lantern(canvas, at, .34f); burn(at, .14f, .003f, .9f, 60 + (int)x); canvas.Lights.Add(LocalLight.Point(at - new Vector3(0, .12f, 0), new Vector3(1, .60f, .30f) * .85f, 6.5f, false) with { Scatter = .05f }); }
        if (end != "home") { Faces.Draw(canvas, Set(In(0, 0, 0))); Truth.Draw(canvas, Set(In(Wrong.X, Wrong.Y, Wrong.Z), w.Fact("wreck.turned") == "" ? MathF.PI / 2 : -MathF.PI / 2)); Boat.Draw(canvas, Set(In(-6.5f, .5f, -10.5f), -.3f)); if (!night) Loose.Draw(canvas, Set(In(-4.6f, Deck, 2.35f))); }
        if (end == "home") Farewell.Draw(canvas, Matrix4x4.CreateRotationX(-MathF.PI / 2) * Set(In(-10.85f, Deck + .782f, .12f), 1.4f)); if (end == "shop") Wares.Draw(canvas, Set(In(-11.1f, Deck + .772f, 0)));
        if (Feet(w) is not { } feet) return; bool near = Vector3.Distance(eyes, feet) < 5; var ahead = Night(w) ? new Vector3(0, 0, -1) : new Vector3(.25f, 0, -1); string id = People.Has("pieter") ? "pieter" : "ferryman/wreck"; People.Draw(canvas, new(id, feet, near ? Unit(ahead + Scale(Unit(Flat(eyes - feet)), .8f)) : Unit(ahead), near ? eyes : null, true, Bow: near ? .04f : .20f) { Within = true });
    }
}
