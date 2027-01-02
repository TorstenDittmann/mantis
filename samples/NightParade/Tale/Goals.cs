using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>What one does next: one plain sentence, with its key in brackets before it, and the point where it is done.</summary>
/// <param name="Id">The same as long as it is the same thing, also while the point moves.</param>
internal sealed record Goal(string Id, string Do, Vector3? At)
{
    /// <summary>What is said after a minute without a step. Empty takes what fits every goal of this kind.</summary>
    public string Plain { get; init; } = "";
    /// <summary>The person whom it needs, for the sign over the head.</summary>
    public string Person { get; init; } = "";
    /// <summary>The place on the map, if there is one.</summary>
    public string Place { get; init; } = "";
    /// <summary>The hour at which it can be done, for whoever comes too early.</summary>
    public (float From, float To)? Hours { get; init; }
    /// <summary>One can go straight to it, without the road.</summary>
    public bool Near { get; init; }
    /// <summary>The point is already the next corner.</summary>
    public bool Corner { get; init; }
}

/// <summary>
/// The one place in the game that knows what the goal is now. Everybody who plays has exactly one at every moment: a line on the picture, a mark in the world with the way there, and the same mark on the map (GoalMark.cs draws all three).
/// The first hour has a fixed order. After it the island is open: the nearest thing that can be done is the goal, and whoever wants something else chooses it on the map.
/// The steps of a contract come from whoever has made it, see <see cref="Asked"/>. To add yours, add one line there.
/// Facts: "goal.pick" the place that somebody has chosen on the map, "goal.open" what the open island asks now, "goal.did" what was done last, "goal.later.ID" what did not go on and is only asked when somebody chooses it.
/// </summary>
internal static class Goals
{
    /// <summary>Whether the player wants to see any of it. The menu turns it off.</summary>
    internal static bool Shown = true;

    private sealed class Now { public long Tried = -99999; public int Drills; public long Drilled = -99999; public Goal? Goal; public long At = -999, Since, Done; public string Did = "", Before = ""; public long Opened; public float Best = 1e9f, Foe = 1e9f; public List<Vector3> Way = []; public Vector3 To; public int Leg; public long Laid; public string Chose = "", Lies = ""; public long Looked = -999; public readonly Dictionary<string, int> Turns = []; public Vector3? Out; public readonly HashSet<string> Left = []; public string Meets = "", Sees = ""; public long Met, SeenAt; public string Story = ""; public long Told; public readonly Dictionary<string, long> Spent = []; public long Shut = -1; public float Until; public readonly Dictionary<string, int> Had = []; public string Step = ""; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>A game begins. Whoever goes on with a saved one is told in one sentence where they were.</summary>
    internal static void Begins(ProjectGame w, bool saved) { Games.Remove(w); var n = Of(w); n.Opened = n.Since = w.Tick; n.Before = saved ? Before(w) : ""; }

    /// <summary>The goal of this moment, or null where nothing is asked: while a page is painted, or while the eyes are closed.</summary>
    internal static Goal? Current(ProjectGame w) => Of(w).Goal;
    /// <summary>The mark stands on this, and a hand is needed there.</summary>
    internal static bool Asks(ProjectGame w, Vector3 at) => Of(w).Goal is { At: { } it } g && Length(it - at) < .3f && g.Do.StartsWith("[look]");
    /// <summary>The person whom the goal needs now, or nothing.</summary>
    internal static string Person(ProjectGame w) => Of(w).Goal?.Person ?? "";
    /// <summary>For how many ticks nothing has gone on.</summary>
    internal static long Stands(ProjectGame w) => w.Tick - Of(w).Since;
    /// <summary>For how many ticks this has been the goal.</summary>
    internal static long Age(ProjectGame w) => w.Tick - Of(w).Done;
    /// <summary>One sentence about what happened before, for the first seconds of a saved game.</summary>
    internal static (string Text, long Since) Earlier(ProjectGame w) => (Of(w).Before, w.Tick - Of(w).Opened);

    // ---------------------------------------------------------------- every tick

    internal static void Tick(ProjectGame w)
    {
        var n = Of(w); if (w.Tick < n.At) { (n.At, n.Since, n.Done) = (-999, w.Tick, w.Tick); }
        if (n.Shut >= 0) { long t = w.Tick - n.Shut; w.Hunter.Feet = w.Hunter.FeetBefore; if (t == Closes + 20) { w.Hour = n.Until; w.Cue("breath", w.Hunter.Eyes, .3f); } if (t > Closes * 2 + 50 || w.Rival != null) n.Shut = -1; }
        if (w.Tick - n.At < 12) return; n.At = w.Tick; Rests(w); var goal = Find(w); var h = w.Hunter;
        string step = w.Running is { } run ? run.Id + w.Fact("hunt." + run.Id) : ""; if (step != n.Step) { n.Step = step; n.Had.Clear(); }
        if (goal?.Id != n.Goal?.Id)
        {
            // A small story that goes round and round is left alone after the tenth time.
            if (goal != null && w.Running == null && Small.FirstOrDefault(x => goal.Id.StartsWith(x + ".")) is { } small && (n.Turns[goal.Id] = n.Turns.GetValueOrDefault(goal.Id) + 1) > 10) { Later(w, small); n.Turns.Remove(goal.Id); }
            if (n.Goal is { } old && goal != null && w.Chapter == Chapter.Free && old.Id != "") w.Facts["goal.did"] = Bare(old.Do);
            (n.Done, n.Since, n.Best, n.Foe) = (w.Tick, w.Tick, 1e9f, 1e9f);
        }
        else if (goal?.Do != n.Goal?.Do) (n.Since, n.Best) = (w.Tick, 1e9f);
        // Out of the room above the teahouse one comes by its door and its stair.
        var loft = Homes.Loft.Middle; if (goal is { At: { } far } && h.Feet.Y > Homes.Loft.Foot.Y + .5f && h.Feet.Y < loft.Y + 2 && Far(h.Feet, loft) < 6 && Homes.Loft.Way(h.Feet, false) is { } down && (Far(far, loft) > 6 || Length(far - down - new Vector3(0, 1, 0)) < .1f)) goal = goal with { At = down + new Vector3(0, .3f, 0), Near = true, Corner = true };
        // And from the hall of the drowned temple by its stair.
        if (goal is { At: { } dry } && Coast.Sunken.In(h.Feet) is { Z: > -14 and < 38, X: > -16 and < 16 } deep && deep.Y < Coast.Sunken.Brim - .6f && Coast.Sunken.In(dry) is var there && (there.Y > Coast.Sunken.Brim - .6f || Length(there) > 60)) goal = goal with { At = Coast.Sunken.On(0, Coast.Sunken.Brim + .9f, 39.6f), Near = true, Corner = true };
        // Down from the roof of the monastery by its nearest edge. Over the ridge nobody gets, and the mark must not call one there.
        if (w.Running == null && w.Rival == null && goal is { At: { } below } && Far(below, h.Feet) > 20 && Homes.LongWind.Roof(h.Feet.X, h.Feet.Z) is { } tiles && h.Feet.Y > tiles - 1.5f) goal = goal with { At = Eave(h.Feet), Near = true, Corner = true };
        // Whoever sits in a bath or in a chair first has to get up.
        if (h.Seated && !Coast.Mine.Of(w).Aboard && w.Rival == null && goal is { At: { } off } && Far(off, h.Feet) > 5 && w.Everything().FirstOrDefault(x => (x.Id.EndsWith(".out") || x.Id.EndsWith(".up") || x.Id == "nobody.open") && Far(x.At, h.Feet) < 3.6f && x.When?.Invoke(w) != false) is { } gets) goal = new(gets.Id, "[look] " + gets.Text, gets.At) { Near = true };
        n.Goal = goal; if (goal?.At is not { } at) return; Lays(w, n, at, goal.Near || goal.Corner, goal.Corner);
        // Whoever comes nearer goes on, and so does whoever wounds what they fight with.
        float left = Left(w); if (left < n.Best - 6) (n.Best, n.Since) = (left, w.Tick); if (w.Rival is { } foe) { if (foe.Health < n.Foe - 3) (n.Foe, n.Since) = (foe.Health, w.Tick); } if (w.Reading || h.Act == Act.Down) n.Since = w.Tick;
        // A place that one has chosen and reached is no goal any more, unless there is something to do.
        if (w.Fact("goal.pick") is { Length: > 0 } pick && goal.Id == "place." + pick && Far(Isle.Of(pick).At, h.Feet) < Math.Min(14, Isle.Of(pick).Radius)) { w.Facts.Remove("goal.pick"); w.Facts["goal.been." + pick] = "1"; n.Chose = pick; }
    }
    private static Vector3 Eave(Vector3 from)
    {
        for (float far = 1; far < 24; far += .5f) for (int i = 0; i < 16; i++) { var (x, z) = MathF.SinCos(i * MathF.PI / 8); var p = from + new Vector3(x * far, 0, z * far); if (Homes.LongWind.Roof(p.X, p.Z) == null) return p + new Vector3(x * .8f, 0, z * .8f); }
        return from;
    }
    internal static string Bare(string text) => text.LastIndexOf(']') is >= 0 and var end && text.StartsWith('[') ? text[(end + 1)..].Trim() : text;

    /// <summary>Along the roads to where the goal is. It is laid anew when the goal moves or when somebody has left the way.</summary>
    private static void Lays(ProjectGame w, Now n, Vector3 at, bool near, bool bend)
    {
        var feet = w.Hunter.Feet; bool off = n.Leg < n.Way.Count && w.Tick - n.Laid > 240 && Beside(n, feet) > 24;
        if (n.Way.Count == 0 || Far(n.To, at) > (Far(at, feet) > 80 ? 25 : 2) || off || w.Tick - n.Laid > 60 * 40) { (n.Way, n.Leg, n.To, n.Laid) = (near || Far(at, feet) < 45 ? [at] : Wanderer.Way(feet, at), 0, at, w.Tick); if (n.Way.Count <= 1 && Pass.ShutGate.Detour(w, at) is { } round) n.Way = [round, at]; if (n.Way.Count == 0) n.Way = [at]; Joins(n, feet); }
        // Under the hill there is no road to anything: first the way up.
        n.Out = !bend && Far(at, feet) >= 55 && Bends.Next(w, at) is var up && Length(up - at) > .05f ? up : null;
        // The next corner on foot, where a wall stands between.
        if (bend) { (n.Way, n.Leg) = ([at], 0); return; } if (n.Way.Count <= 2 && Far(at, feet) < 55) { var corner = Bends.Next(w, at); n.Way = Length(corner - at) < .05f ? [at] : [corner, at]; n.Leg = 0; return; }
        n.Way[^1] = at; while (n.Leg < n.Way.Count - 1 && (Far(n.Way[n.Leg], feet) < 5 || Dot(Flat(feet - n.Way[n.Leg]), Flat(n.Way[n.Leg + 1] - n.Way[n.Leg])) > 0 && Far(n.Way[n.Leg], feet) < 14)) n.Leg++;
    }
    /// <summary>A road begins where one stands and not at the point before it.</summary>
    private static void Joins(Now n, Vector3 feet) { while (n.Leg < n.Way.Count - 1 && Far(n.Way[n.Leg + 1], feet) < Far(n.Way[n.Leg], n.Way[n.Leg + 1])) n.Leg++; }
    private static float Beside(Now n, Vector3 p) { float best = 1e9f; for (int i = Math.Max(0, n.Leg - 1); i < Math.Min(n.Way.Count, n.Leg + 4); i++) { best = MathF.Min(best, Far(n.Way[i], p)); if (i > 0) { var a = n.Way[i - 1]; var ab = Flat(n.Way[i] - a); float l = Length(ab); if (l > .1f) best = MathF.Min(best, Far(a + Scale(ab, Math.Clamp(Dot(Flat(p - a), ab) / (l * l), 0, 1)), p)); } } return best; }

    /// <summary>How many metres one still has to walk.</summary>
    internal static float Left(ProjectGame w) { var n = Of(w); if (n.Goal?.At == null || n.Leg >= n.Way.Count) return 0; float all = Far(w.Hunter.Feet, n.Way[n.Leg]); for (int i = n.Leg; i + 1 < n.Way.Count; i++) all += Far(n.Way[i], n.Way[i + 1]); return all; }
    /// <summary>The next corner, if a wall stands between here and the goal.</summary>
    internal static Vector3? Turn(ProjectGame w) { var n = Of(w); return n.Goal?.At != null && n.Out != null ? n.Out : n.Goal?.At != null && n.Way.Count == 2 && n.Leg == 0 && Far(n.Way[1], w.Hunter.Feet) < 60 ? n.Way[0] : null; }
    /// <summary>A point on the way, so many metres ahead. At its end it is the goal itself.</summary>
    internal static Vector3? Ahead(ProjectGame w, float far)
    {
        var n = Of(w); if (n.Goal?.At is not { } at || n.Leg >= n.Way.Count) return null; var from = w.Hunter.Feet; if (n.Out is { } up) return Far(from, up) <= far ? up : Mix(from, up, far / Far(from, up));
        for (int i = n.Leg; i < n.Way.Count; i++) { float one = Far(from, n.Way[i]); if (one >= far) { var p = Mix(from, n.Way[i], far / one); return i == n.Way.Count - 1 && n.Way.Count == 1 ? p : Ground.On(p); } far -= one; from = n.Way[i]; }
        return at;
    }

    // ---------------------------------------------------------------- waiting

    private const int Closes = 60;
    /// <summary>How far the eyes are closed while one waits for the hour.</summary>
    internal static float Lid(ProjectGame w, float blend) { if (!Games.TryGetValue(w, out var n) || n.Shut < 0) return 0; float t = w.Tick - n.Shut - 1 + blend; return Easing.Smooth(t / Closes) * Easing.Smooth((Closes * 2 + 50 - t) / Closes); }
    private static bool In(float hour, (float From, float To) when) => when.From < when.To ? hour >= when.From && hour < when.To : hour >= when.From || hour < when.To;
    /// <summary>Whoever stands where something happens later need not walk up and down until then.</summary>
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Goal is not { Hours: { } when, At: { } at } || n.Shut >= 0 || w.Running != null || w.Rival != null || In(w.Hour, when) || Far(at, w.Hunter.Feet) > 9) yield break;
        yield return new("goal.wait", at, Waits(when), g => { var m = Of(g); (m.Shut, m.Until) = (g.Tick, when.From + .05f); g.Cue("cloth", g.Hunter.Feet, .6f); }) { Reach = 3.2f };
    }
    private static string Waits((float From, float To) when) => "Sit down and wait " + (when.From > 17.5f ? "until it is dark" : when.From > 14 ? "for the evening" : "until the morning");

    // ---------------------------------------------------------------- what is asked

    /// <summary>The steps of everything that has a beginning and an end, from whoever has made it: a contract or a story by its name, and what it asks now. Null when it asks for nothing at the moment.</summary>
    private static readonly Func<ProjectGame, string, Goal?>[] Asked =
    [
        (w, id) => Put(w, id, Pass.Steps.Next(w, id)), (w, id) => Put(w, id, Yokai.Steps.Next(w, id)), (w, id) => Put(w, id, Blade.Steps.Next(w, id)), (w, id) => Put(w, id, Hounds.Steps.Next(w, id)), (w, id) => Put(w, id, Island.Steps.Next(w, id)),
        (w, id) => Put(w, id, Great.Steps.Next(w, id)), // the great beasts, before the shorter lines of the open island
        Steps.Next,
        // The coast answers after the lines above, which know the way over the boards of the pier and down the stair of the temple.
        (w, id) => Put(w, id, Coast.Steps.Next(w, id)), (w, id) => Put(w, id, Homes.LightTower.Next(w, id)),
    ];
    /// <summary>Stories that nobody pays for. They are asked for when somebody has chosen their place on the map, and when nothing greater is left.</summary>
    private static readonly string[] Small = ["lantern", "wet", "silk", "gate", "watch", "nobody", "harp", "marsh", "saddle", "sister", "stones", "umbrellas", "salt", "rock", "net", "cave", "ferry", "tower", .. Hounds.Steps.Ids.Where(id => id != "fox")];
    /// <summary>Of these, the leaps over the stones are only for whoever wants them.</summary>
    private static bool Hard(string id) => id is "stones";
    /// <summary>The usual shape of an answer.</summary>
    private static Goal? Put(ProjectGame w, string id, (string Do, Vector3 At)? step)
    {
        if (step is not { } s) return null; var goal = new Goal(id + "." + Bare(Front(s.Do)), Front(s.Do), s.At);
        // Whoever has to wait for the night can sit down there.
        if (s.Do.StartsWith('[') || !s.Do.Contains("ait for the night") && !s.Do.Contains("ait until it is dark")) return goal; (float, float) when = (19.4f, 4.2f); return goal with { Hours = when, Do = !In(w.Hour, when) && Far(s.At, w.Hunter.Feet) < 6 ? "[look] " + Waits(when) : s.Do };
    }
    /// <summary>The key stands before the sentence, wherever its writer has put it, if there is only one.</summary>
    internal static string Front(string text) => text.EndsWith(']') && text.IndexOf('[') == text.LastIndexOf('[') && text.IndexOf('[') is > 0 and var at ? text[at..] + " " + text[..at].Trim() : text;
    internal static Goal? Ask(ProjectGame w, string id) { foreach (var one in Asked) if (one(w, id) is { } goal) return goal; return null; }

    private static Goal? Find(ProjectGame w)
    {
        if (w.Chapter == Chapter.Page || w.Hunter.Act == Act.Down || w.Stage != Stage.Play) return Of(w).Goal is { } last && w.Hunter.Act == Act.Down ? last : null;
        if (w.Chapter != Chapter.Free) return Ask(w, "ape");
        // In the storm and in the ice the next step is the only one that counts, whatever else one is on the way to.
        if ((Hounds.Tarn.Of(w).In >= 0 || Hounds.Whiteout.Of(w) is { Now: not (Hounds.Whiteout.Does.Away or Hounds.Whiteout.Does.Gone or Hounds.Whiteout.Does.Rises) }) && Ask(w, "fox") is { } led) return led with { Near = true };
        if (w.Fresh != "" && w.FreshTicks < Pages.Stamps + 150) return null;
        // Somebody out of the scroll holds it, or has broken its guard, see Blade.Called. Then there is one thing to do, whatever else helps against it.
        if (w.Rival is { Hostile: true, Unguarded: > 0 } bare && bare.Feet.Y < w.Hunter.Feet.Y + 1.4f && (bare.Seized > 0 || bare.Soon < 0)) return new((w.Running is { } there ? there.Id : "road") + ".bare", bare.Seized > 0 ? "[fire] It is held. Cut" : "[fire] Its guard is broken. Cut between its blows", bare.Heart) { Near = true };
        // A foe that is not beaten with steel alone says what helps now.
        if (w.Rival is { Hostile: true, Helps: { } helps }) return new((w.Running is { } in_ ? in_.Id : "road") + ".fight", Front(helps.Do), helps.At) { Near = true };
        if (Elsewhere(w) is { } instead) return instead;
        if (w.Running is { } hunt && !Beside(hunt)) return Ask(w, hunt.Id) ?? Any(w, hunt);
        if (w.Rival != null && Hounds.Steps.Here(w) == "nozuchi" && Ask(w, "nozuchi") is { } blind) return blind with { Near = true }; // Against the blind snake no guard helps.
        // The soldier who counts his strokes on the road is a lesson and no fight. Whoever has not learnt it in a minute goes on with what they were about: he stays where he is.
        if (w.Running == null && Blade.Nights.Of(w).Lost is { Mood: Blade.Alone.Drills } lost)
        {
            var n = Of(w); if (w.Tick - n.Drilled > 60 * 120) n.Drills = 0; if (Far(lost.Feet, w.Hunter.Feet) < 30) n.Drills += (int)Math.Min(12, w.Tick - n.Drilled); n.Drilled = w.Tick; return n.Drills < 60 * 60 && Ask(w, "road") is { } count ? count with { Near = true } : Open(w);
        }
        if (w.Rival is { Hostile: true } foe) return new("fight", "Fight it, or run away from it", foe.Heart) { Near = true, Plain = foe.Soon >= 0 && !foe.CanTurn ? Aside : "[guard] Turn its blow away, then [fire] cut. [run] You can also run" };
        if (Coast.Ferry.Of(w) is { Aboard: true } reeds) return Ask(w, "ferry") ?? (reeds.Crosses ? new("ferry.stay", "Stay in the boat until it is across", null) : new("ferry.out", "[look] Step onto the landing", Coast.Ferry.Landing(reeds.East) + new Vector3(0, .25f, 0)) { Near = true });
        // In one's own boat the nearest place on the water is asked for. Where nothing goes on for five minutes, the next one.
        if (w.Running == null && w.Fact("goal.pick") == "" && Coast.Steps.Afloat(w) && Coast.Steps.Beside(w, false, id => Late(w, id)) is { } sea) { if (Stands(w) > 60 * 300 && Of(w).Goal?.Id.StartsWith(sea.Id + ".") == true) Later(w, sea.Id); return Put(w, sea.Id, (sea.Do, sea.At))! with { Near = true }; }
        if (Ask(w, "road") is { } stopped) return stopped with { Near = true }; if (w.Running == null && (First(w) == null || Chosen(w)) && Meets(w) is { } met) return met; // Somebody has stopped one on the road by night.
        return (w.Running is { } along ? Ask(w, along.Id) : null) ?? Open(w);
    }
    private const string Aside = "[step] Out of the strokes on the ground";
    /// <summary>What goes along with one while one does something else.</summary>
    internal static bool Beside(Hunt hunt) => hunt is Morning or Parting or Basket;

    /// <summary>What can be said of every contract: decide, fight, or do what lies nearest.</summary>
    private static Goal? Any(ProjectGame w, Hunt hunt)
    {
        if (hunt.Asks(w)) return new(hunt.Id + ".end", "Decide how this ends", w.Foes.Where(f => f.Here).MinBy(f => Far(f.Feet, w.Hunter.Feet))?.Heart) { Near = true };
        if (w.Rival is { Hostile: true } foe) return new(hunt.Id + ".fight", "Fight it until it goes down", foe.Heart) { Near = true, Plain = foe.Soon >= 0 && !foe.CanTurn ? Aside : "[step] Step aside when nothing stops the blow. [dog] The dog helps" };
        if (hunt.Handles(w).Where(x => x.When?.Invoke(w) != false && !x.Id.EndsWith(".out") && !x.Id.EndsWith(".up") && !Had(w, x)).MinBy(x => Far(x.At, w.Hunter.Feet)) is { } hand) return new(hunt.Id + "." + hand.Id, "[look] " + hand.Text, hand.At) { Near = true };
        if (w.Foes.Where(f => f.Here && Far(f.Feet, w.Hunter.Feet) < 60).MinBy(f => Far(f.Feet, w.Hunter.Feet)) is { } quiet) return new(hunt.Id + ".foe", Far(quiet.Feet, w.Hunter.Feet) < 6 ? "Watch it, and be ready for its blow" : "Go nearer to it", quiet.Heart) { Near = true };
        return Far(hunt.Where.At, w.Hunter.Feet) > hunt.Where.Radius ? new(hunt.Id + ".there", "Go back to " + Named(hunt.Where), Ground.On(hunt.Where.At)) { Place = hunt.Where.Id } : new(hunt.Id + ".wait", "Wait, and watch what happens", null);
    }
    /// <summary>Doors and lamps are nobody's goal, and what one has done three times is not asked again.</summary>
    private static bool Had(ProjectGame w, Handle x) => x.Id.EndsWith(".door") || x.Id.EndsWith(".lamp") || x.Id.EndsWith(".shut") || Of(w).Had.GetValueOrDefault(x.Id + x.Text) > 2;
    /// <summary>The hands have done something.</summary>
    internal static void Did(ProjectGame w, Handle x) { var n = Of(w); n.Had[x.Id + x.Text] = n.Had.GetValueOrDefault(x.Id + x.Text) + 1; n.At = -999; }
    internal static string Named(Place p) => p.Name.StartsWith("The ") ? "the " + p.Name[4..] : p.Name.StartsWith("Your ") ? "your " + p.Name[5..] : p.Name;

    // ---------------------------------------------------------------- the way through the game

    /// <summary>The first hour in its order, then the open island, then the hut.</summary>
    private static Goal? Open(ProjectGame w)
    {
        if (Wanted(w) is { } wanted) return wanted; if (Picked(w) is { } picked) return picked; if (First(w) is { } first) return first;
        // What the hands have just learnt is tried out first, close by.
        var mine = Of(w); int went = (int)Math.Min(12, w.Tick - mine.Tried); mine.Tried = w.Tick; if (Tried.Next(w, went) is { } tries) return tries;
        if (w.Fact("parade.end") == "" && (Eve.Cut(w) || Eve.Called(w))) return Hut(w);
        if (Homes.TwoHares.Next(w) is { } hare) return Put(w, "hares", hare)! with { Near = true };
        // A story of the land that one has begun and still stands beside.
        // One where nothing has gone on for three minutes is left alone until another one stands still.
        bool looks = w.Fact("goal.open").StartsWith("place."); var by = Near(w.Fact("goal.aside")); if (by is { } old && Stands(w) > 60 * 180 && Of(w).Goal?.Id.StartsWith(old.Id + ".") == true) { w.Facts["goal.aside"] = old.Id; by = Near(old.Id); }
        (string Id, string Do, Vector3 At)? Near(string but) => Island.Steps.Beside(w, looks, but) ?? Coast.Steps.Beside(w, looks, id => id == but || Late(w, id));
        if (by is { } here) return (Ask(w, here.Id) ?? Put(w, here.Id, (here.Do, here.At))!) with { Near = true };
        // The nearest one stays the goal until it is done, or until it can only be done at another time of the day and something else can be done now.
        var all = Tales.Where(t => t.May(w) && !t.Over(w)).ToArray(); if (all.Length == 0) return Rest(w); string now = w.Fact("goal.open");
        // Where nothing has gone on for five minutes although one stands there, something else is asked for half a day.
        var one = all.FirstOrDefault(t => t.Id == now); if (one != null && Stands(w) > 60 * 300 && Far(one.At(w), w.Hunter.Feet) < 60) { Later(w, one.Id); one = null; } all = all.Where(t => !Late(w, t.Id)).ToArray(); if (all.Length == 0) return Rest(w);
        if (one == null || one.Hours is { } when && !In(w.Hour, when) && Far(one.At(w), w.Hunter.Feet) > 120 && all.Any(t => t.Hours is not { } h || In(w.Hour, h)))
        {
            one = all.OrderBy(t => Far(t.At(w), w.Hunter.Feet) + (t.Great ? 0 : 260) + (t.Hours is { } h && !In(w.Hour, h) ? 700 : 0)).First(); w.Facts["goal.open"] = one.Id;
        }
        return Goes(w, one);
    }
    /// <summary>Everything great is done: the small stories, then the places that one has not seen, then the hut.</summary>
    private static Goal? Rest(ProjectGame w) => Eve.Called(w) ? Hut(w) : Told(w, w.Hunter.Feet, 1e9f) ?? Unseen(w) ?? Nothing(w);
    private static Goal? Told(ProjectGame w, Vector3 from, float far) => Small.Where(id => !Late(w, id) && (far < 1e6f || !Hard(id))).Select(id => Ask(w, id) is { At: not null } g ? (id, g) : default).Where(x => x.g != null && Far(x.g.At!.Value, from) < far).OrderBy(x => Far(x.g.At!.Value, w.Hunter.Feet) + (w.Fact("goal.open") == x.id ? -400 : 0)).FirstOrDefault() is { g: { } goal, id: var story } ? Holds(w, story, goal) : null;
    /// <summary>A small story stays the goal until it is over, or until nothing has gone on for five minutes.</summary>
    private static Goal Holds(ProjectGame w, string story, Goal goal) { var n = Of(w); long spent = n.Spent[story] = n.Spent.GetValueOrDefault(story) + Math.Min(60, w.Tick - n.Told); n.Told = w.Tick; if (Stands(w) > 60 * 300 && n.Story == story || spent > 60 * 60 * 6) Later(w, story); n.Story = story; w.Facts["goal.open"] = story; return goal; }
    /// <summary>A small thing beside the road that one is in the middle of. Whoever only walks past is not held, and what one has left is not asked again.</summary>
    private static Goal? Meets(ProjectGame w)
    {
        var n = Of(w); if ((Hounds.Steps.Here(w) ?? Here(w)) is not { } id || Late(w, id) || n.Left.Contains(id)) { if (n.Meets != "" && Late(w, n.Meets)) { n.Left.Add(n.Meets); n.Meets = ""; } if (n.Meets != "" && w.Tick - n.Met > 60 * 6) { n.Left.Add(n.Meets); n.Meets = ""; } if (n.Meets == "") return null; id = n.Meets; }
        else if (id != n.Meets) { if (id != n.Sees) (n.Sees, n.SeenAt) = (id, w.Tick); if (w.Tick - n.SeenAt < 60 * 5) return null; n.Meets = id; n.Met = w.Tick; } else n.Met = w.Tick;
        if (Ask(w, id) is { At: { } at } next && Far(at, w.Hunter.Feet) < 70) return Holds(w, id, next); n.Left.Add(id); n.Meets = ""; return null;
    }
    /// <summary>Whoever has gone to a place of their own will may finish what lies there, also in the first hour.</summary>
    private static bool Chosen(ProjectGame w) { var n = Of(w); if (n.Chose != "" && Far(Isle.Of(n.Chose).At, w.Hunter.Feet) > Isle.Of(n.Chose).Radius + 40) n.Chose = ""; return n.Chose != ""; }
    /// <summary>One of the small stories lies within a few steps, and there is something to do for the hands.</summary>
    private static string? Here(ProjectGame w)
    {
        var n = Of(w); if (w.Tick - n.Looked is >= 0 and < 60) return n.Lies == "" ? null : n.Lies; n.Looked = w.Tick;
        n.Lies = Small.Where(id => !Hard(id) && !Late(w, id) && !Hounds.Steps.Ids.Contains(id)).FirstOrDefault(id => Ask(w, id) is { At: { } at } g && g.Do.StartsWith('[') && Far(at, w.Hunter.Feet) < (n.Meets == id ? 70 : 12)) ?? ""; return n.Lies == "" ? null : n.Lies;
    }
    private static bool Late(ProjectGame w, string id) => w.Fact("goal.later." + id) != "";
    private static void Later(ProjectGame w, string id) => w.Facts["goal.later." + id] = "1";
    /// <summary>Nobody asks for anything, and it is too early for the last night: there are places that one has not seen.</summary>
    private static Goal? Unseen(ProjectGame w)
    {
        bool New(Place p) => w.Fact("seen." + p.Id) == "" && w.Fact("goal.been." + p.Id) == "" && p.Id != "hermit"; string now = w.Fact("goal.open"); var to = Isle.Places.FirstOrDefault(p => "place." + p.Id == now && New(p)); if (to != null && Stands(w) > 60 * 300) { w.Facts["goal.been." + to.Id] = "1"; to = null; }
        to ??= Isle.Places.Where(New).MinBy(p => Far(p.At, w.Hunter.Feet)); if (to == null) return null; w.Facts["goal.open"] = "place." + to.Id; if (Far(to.At, w.Hunter.Feet) < Math.Min(14, to.Radius)) w.Facts["goal.been." + to.Id] = "1";
        return new("place." + to.Id, "Go to " + Named(to) + " and look round", Ground.On(to.At)) { Place = to.Id };
    }
    private static Goal Goes(ProjectGame w, Tale_ t)
    {
        if (Ask(w, t.Id) is { } step) return t.Hours is { } when && !In(w.Hour, when) ? step with { Hours = when, Do = Far(step.At ?? t.At(w), w.Hunter.Feet) < 30 ? "[look] " + Waits(when) : step.Do } : step;
        // Whoever has come there does what lies there.
        var at = t.At(w); if (Far(at, w.Hunter.Feet) < 14 && (t.Hours is not { } now || In(w.Hour, now)) && w.Everything().Where(x => x.Id.StartsWith(t.Id + ".") && !x.Id.EndsWith(".out") && x.When?.Invoke(w) != false && Far(x.At, at) < 16 && !Had(w, x)).MinBy(x => Far(x.At, w.Hunter.Feet)) is { } hand) return new("open." + hand.Id, "[look] " + hand.Text, hand.At) { Near = true, Hours = t.Hours };
        bool early = t.Hours is { } h && !In(w.Hour, h); string place = Isle.Places.MinBy(p => Far(p.At, at))!.Id;
        return new("open." + t.Id, early && Far(at, w.Hunter.Feet) < 30 ? "[look] " + Waits(t.Hours!.Value) : t.Do, at) { Hours = t.Hours, Place = place, Near = Far(at, w.Hunter.Feet) < 45 };
    }
    /// <summary>Whoever has pointed at a place on the map goes there first.</summary>
    private static Goal? Picked(ProjectGame w)
    {
        if (w.Fact("goal.pick") is not { Length: > 0 } pick || Isle.Places.FirstOrDefault(p => p.Id == pick) is not { } place) return null;
        if (Tales.FirstOrDefault(t => t.May(w) && !t.Over(w) && Far(t.At(w), place.At) < place.Radius + 30) is { } tale) { if (Far(place.At, w.Hunter.Feet) < place.Radius) { w.Facts["goal.open"] = tale.Id; w.Facts.Remove("goal.pick"); } return Goes(w, tale); }
        if (Told(w, place.At, place.Radius + 45) is { } told) return told;
        return new("place." + pick, "Go to " + Named(place), Heard.Only(w, pick) ? Ground.On(Heard.About(place)) : Ground.On(place.At)) { Place = pick };
    }
    /// <summary>On the map: this place is where one wants to go, or not any more.</summary>
    internal static void Picks(ProjectGame w, string place) { if (w.Fact("goal.pick") == place) w.Facts.Remove("goal.pick"); else w.Facts["goal.pick"] = place; w.Facts.Remove("goal.want"); Of(w).At = -999; w.Cue("brush", w.Hunter.Eyes, .6f); }

    private static bool Ended(ProjectGame w, string id) => w.Fact("hunt." + id) is "killed" or "bound" or "settled";
    private static Goal Taken(ProjectGame w) => w.Fact("ape.terms") == ""
            ? new("bride.board", "[look] Take the paper about the bride from the board in Momiji", Town.Board(-.16f, 1.62f)) { Place = "momiji", Plain = "The board stands on the left in the street. Look at the paper in its middle and press [look]" }
            : new("bride.ride", "[look] Get into the red litter in the street", Bride.Stands + new Vector3(0, .9f, 0)) { Place = "momiji", Plain = "The litter stands in the middle of the street, behind the board" };
    private static Goal Pond(ProjectGame w) => w.Fact("mill.terms") == ""
        ? new("mill.board", "[look] Take the miller’s paper from the board", Town.Board(0, 1.5f)) { Place = "momiji", Plain = "The board stands on the left in the street. There are two papers of the miller, and either will do" }
        : Ask(w, "mill") ?? new("mill.go", "Go to the mill pond", Ground.On(Isle.Of("mill").At)) { Place = "mill" };
    /// <summary>Every contract that can be taken now.</summary>
    internal static IEnumerable<(string Id, string Do, Vector3 At, (float From, float To)? Hours)> Works(ProjectGame w)
    {
        if (Bride.Waits(w)) yield return ("ape", Taken(w).Do, Taken(w).At!.Value, null); else if (w.Fact("hunt.home") == "none" && !Ended(w, "mill")) yield return ("mill", Pond(w).Do, Pond(w).At ?? Spot("mill"), null);
        foreach (var t in Tales) if (t.Id != "mill" && t.May(w) && !t.Over(w)) yield return (t.Id, t.Do, t.At(w), t.Hours);
    }
    /// <summary>What somebody has chosen in the scroll comes before everything else, also in the first hour.</summary>
    private static Goal? Wanted(ProjectGame w)
    {
        if (w.Fact("goal.want") is not { Length: > 0 } want) return null; if (!Works(w).Any(x => x.Id == want)) { w.Facts.Remove("goal.want"); return null; }
        return want switch { "ape" => Taken(w), "mill" => Pond(w), _ => Goes(w, Tales.First(t => t.Id == want)) };
    }
    /// <summary>Whoever has chosen another contract, or a place on the map, is led out of the one that goes on now.</summary>
    private static Goal? Elsewhere(ProjectGame w) => w.Running is not { } runs || !Jobs.Lists(runs.Id) || w.Rival != null || w.Choosing || w.Hunter.Seated ? null : w.Fact("goal.want") is { Length: > 0 } want ? want == runs.Id ? null : Wanted(w) : w.Fact("goal.pick") is { Length: > 0 } pick && Far(Isle.Of(pick).At, runs.Where.At) > 100 ? Picked(w) : null;
    /// <summary>From far enough away the contract that one has left lies down, and goes on where it was when one comes back.</summary>
    private static void Rests(ProjectGame w) { if (Elsewhere(w) != null && w.Running is { } runs && Far(w.Hunter.Feet, runs.Where.At) > runs.Where.Radius + 70 && w.Fact("hunt." + runs.Id) is { Length: > 0 } step) w.Rest(runs.Id == "mill" && step is not "asked" ? "signs" : step); }
    internal static void Again(ProjectGame w) => Of(w).At = -999;
    private static Goal? First(ProjectGame w)
    {
        if (Sixtieth.Next(w) is { } paper) return paper;
        if (Bride.Waits(w)) return Taken(w);
        if (w.Fact("hunt.wake") != "none") return new("wake.go", "Go down the road to Momiji", Wake.Lantern) { Place = "momiji", Hours = (4.1f, 12) };
        if (w.Fact("hunt.home") != "none") return new("home.go", "Go into the street of Momiji", Wake.On(14, 0)) { Place = "momiji", Hours = (5.5f, 19.4f) };
        if (!Ended(w, "mill")) return Pond(w);
        if (w.Fact("hunt.night") != "none") return Steps.Bed(w);
        return null;
    }
    private static Goal? Hut(ProjectGame w) => Ask(w, "hermit");
    /// <summary>Whoever has seen and done all of it need not wait for the last night until enough minutes are over.</summary>
    private static Goal? Nothing(ProjectGame w) { w.Facts["goal.none"] = "1"; return Hut(w); }

    /// <summary>One thing that can be done on the open island.</summary>
    private sealed record Tale_(string Id, string Do, Func<ProjectGame, Vector3> At, Func<ProjectGame, bool> May, Func<ProjectGame, bool> Over) { public bool Great { get; init; } public (float From, float To)? Hours { get; init; } }
    private static Vector3 Spot(string place) => Ground.On(Isle.Of(place).At);
    private static readonly Tale_[] Tales =
    [
        new("otama", "Go to the bench opposite the teahouse in Momiji in the evening", _ => Steps.Bench, w => w.Fact("otama") == "asked", w => w.Fact("hunt.otama") != "" && w.Fact("hunt.otama") is not ("night" or "morning")) { Hours = (18.4f, 3.9f) },
        new("satori", "Sit down at the fire of the charcoal burner", _ => Great.Charcoal.Fire, w => w.Fact("hunt.ape") != "", w => Ended(w, "satori")) { Great = true, Hours = (19.4f, 4.2f) },
        new("tengu", "Go to the monastery of the long wind", _ => Spot("monastery"), _ => true, w => Ended(w, "tengu")) { Great = true },
        new("fan", "[look] Pick up the fan that fell from the sky", w => Great.Steps.Next(w, "fan")?.At ?? Spot("monastery"), w => Great.Steps.Next(w, "fan") != null, w => Ended(w, "tengu") || w.Fact("fan.sky") == "back"),
        new("sarugami", "Go to the shrine behind the orchard without fruit", _ => Great.Shrine.Seat, w => w.Fact("hunt.ape") != "", w => Ended(w, "sarugami")) { Great = true, Hours = (19.4f, 4.2f) },
        new("lord", "Go to the shut gate in the pass", _ => Spot("gatehouse"), _ => true, w => Ended(w, "lord") || w.Fact("castle.end") != "") { Great = true },
        new("roots", "Go down into the hall of roots", _ => Spot("roots"), _ => true, w => Ended(w, "roots") || w.Fact("roots.grave") != "") { Great = true },
        new("temple", "Go to the drowned temple", _ => Spot("temple"), _ => true, w => w.Fact("temple") == "sung" || w.Fact("temple.end") != "") { Great = true },
        new("mill", "Tell the miller that the pond is quiet", _ => Spot("mill"), w => Ended(w, "mill") && w.Fact("mill.paid") == "", _ => false) { Great = true, Hours = (6.5f, 18) },
        new("water", "Go to Yunomori and ask in the bath", _ => Spot("yunomori"), w => w.Fact("paper.yunomori") != "" || w.Fact("seen.yunomori") != "", w => Ended(w, "water")),
        new("seat", "Go into the first house in Amagaura in the evening", _ => Seat.Hearth, w => w.Fact("paper.amagaura") != "" || w.Fact("seen.amagaura") != "", w => w.Fact("hunt.seat") != "" && w.Running is not Seat) { Hours = (15.6f, 21.3f) },
        new("ladle", "Ask Isa in Amagaura what knocks", w => Coast.Neighbours.Of(w)["isa"] is { Feet: var isa } && isa.LengthSquared() > 1 ? isa + new Vector3(0, 1.4f, 0) : Spot("amagaura"), w => w.Fact("coast.clap") != "" || w.Fact("coast.knocks") != "", w => Ended(w, "ladle")),
        new("skiff", "Ask Isa in Amagaura whose boat lies at the pier", _ => Spot("amagaura"), Coast.Steps.Gives, _ => false),
        new("let", "Go to the last house behind the gardens", _ => Ground.On(Yokai.PaperHouse.Home.At), w => w.Fact("let") == "asked", w => Ended(w, "let")),
        new("leaves", "Go to the stall on the road into the wood", _ => Homes.Stall.Middle, w => w.Fact("leaves") == "asked", w => Ended(w, "leaves")),
        new("count", "Go to the silk house in the white valley", _ => Ground.On(Yokai.SilkHouse.Home.At), w => w.Fact("count") == "asked", w => Ended(w, "count")),
        new("fox", "Look for the white fox on the snow road", w => Hounds.Steps.Next(w, "fox")?.At ?? Spot("snowmen"), w => Hounds.Steps.Next(w, "fox") != null, w => w.Fact("fox.end") != ""),
        new("board", "[look] Take the new paper from the board in Momiji", _ => Town.Board(), w => Town.Papers.Any(p => p.Hangs(w)) || w.Fact("otama") == "", _ => false),
    ];

    // ---------------------------------------------------------------- what happened before

    private static string Before(ProjectGame w)
    {
        if (w.Chapter is not (Chapter.Free or Chapter.Page)) return "You are hunting the thing that takes the brides.";
        if (w.Running is { } hunt) return $"You are in the middle of “{hunt.Title}”."; if (w.Fact("goal.did") is { Length: > 0 } did) return $"Last time: {did}.";
        if (Leaves.Ended(w).LastOrDefault() is { Name: { } name } last) return last.Ending switch { "killed" => $"You have killed the {name}.", "bound" => $"You carry the {name} in your scroll.", _ => $"You have made peace with the {name}." };
        return Bride.Waits(w) ? "You have come down from the ridge, and in Momiji they need a hunter." : "";
    }
}
