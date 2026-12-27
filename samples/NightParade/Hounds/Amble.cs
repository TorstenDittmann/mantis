using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// How the dog goes along with somebody on the road. It keeps to your way and not to your eyes, so it stays where it is while you only look around. After some steps in the open
/// it goes its own way: it runs ahead, stays to smell at something, falls behind and catches up. It changes sides only in front of you, never through your feet.
/// </summary>
internal sealed class Amble(ProjectGame game)
{
    private bool _comes; private Vector3 _way, _spot; private int _walks, _left, _turn; private float _along = 1.5f, _side = 1.25f, _toAlong = 1.5f, _toSide = 1.25f;
    private IReadOnlyList<Vector3>? _bed;
    /// <summary>Whether it has its nose at something beside the road.</summary>
    public bool Smells { get; private set; }
    public Vector3 Spot => _spot; private object? _smelt;

    // ---- Something in the wood

    /// <summary>From how far it smells what lies off the road, how far it goes at a time, and for how long it stares first and looks back afterwards, in ticks.</summary>
    private const float Scent = 45, Leg = 6; private const int Stares = 80, Asks = 330;
    private string? _find; private Vector3 _what, _to; private float _room; private int _since;
    /// <summary>What it does about the thing in the wood: "point", "track" or "wait". Null when it has noticed nothing.</summary>
    public string? Act { get; private set; }
    /// <summary>One of the places that lie farther off, see <see cref="Astray"/>, while it leads there. And when it last asked, so that it never asks twice within a quarter of an hour.</summary>
    public Astray.Lead? Lead { get; private set; } private long _asked = -1; private const long Between = 15 * 60 * 60; private float _begun; private bool _came;
    public Vector3 Watch => Act == "wait" ? game.Hunter.Eyes : _what + new Vector3(0, .8f, 0);

    /// <summary>Whether it may leave your side now. Not in a fight, not while somebody talks and not when something is in your hands.</summary>
    private bool Quiet => game.Chapter == Chapter.Free && game.Rival == null && game.Running == null && game.Offer == null && !game.Reading && !game.Hunter.Seated && game.LineTicks == 0 && game.VoiceTicks == 0;

    /// <summary>
    /// It knows of the things off the roads (<see cref="Island.Finds.Spots"/>) before you do. It stops, looks into the wood, goes a few steps and looks back. Whoever comes is led on, whoever
    /// walks by is not asked twice: each of them it shows once.
    /// </summary>
    private (Vector3 Goal, float Want)? Notice(Vector3 feet)
    {
        var h = game.Hunter;
        if (Lead != null) return Leads(feet);
        // Whoever has found it without him: he knows it too, and stays where he should.
        if (_find == null && Quiet && Astray.Here(game) is { } here) { (Lead, _what, _room, _since, _came, Act, _asked) = (here, Ground.On(here.Way[^1]), here.Room, 0, true, "there", game.Tick); Smells = false; return (feet, 0); }
        if (_find == null)
        {
            // It shows a thing only while you can see it do so.
            if (game.Tick % 30 != 0 || !Quiet || !Astray.Eager && Dot(Unit(Flat(feet - h.Feet)), h.Ahead) < .5f) return null; string shown = game.Fact("dog.finds");
            if (_asked >= 0 && game.Tick - _asked < Between && game.Tick >= _asked && !Grave.Taken(game)) { if (!Astray.Eager) return null; }
            if (Astray.Near(game, feet) is { } lead) { (Lead, _what, _room, _since, _came, Act, _asked) = (lead, Ground.On(lead.Way[^1]), lead.Room, 0, false, "point", game.Tick); _begun = Astray.Along(lead, feet).S; Smells = false; game.Cue(lead.Mood == Moods.Danger ? "growl" : "sniff", feet, .7f); return (feet, 0); }
            // Whoever has taken something from her is not shown anything else.
            if (Grave.Taken(game)) return null;
            foreach (var (name, x, z, room) in Island.Finds.Spots)
            {
                var at = new Vector3(x, 0, z); float far = Far(h.Feet, at); if (far > Scent + (Homes.Own.Rested(game) ? 20 : 0) || shown.Contains(name)) continue;
                // What it can't reach from here it keeps to itself, until you come from another side.
                if (far >= room + 4) { if (Far(feet, _vain) < 5) continue; if (Reaches(feet, at, room, [])) _by = []; else if (Ways.TryGetValue(name, out var by) && Reaches(feet, at, room, by)) _by = by; else { _vain = feet; continue; } }
                _asked = game.Tick; game.Facts["dog.finds"] = shown == "" ? name : shown + "," + name; if (far < room + 4) return null;
                (_find, _what, _to, _room, _since) = (name, Ground.On(at), feet, room, 0); Smells = false; game.Cue("sniff", feet, .8f); break;
            }
            if (_find == null) return null;
        }
        _since++; float left = Far(feet, _what);
        if (!Quiet || Far(h.Feet, feet) > 20 || Act == "wait" && _since > Asks) { Forget(); return null; }
        if (Act is null or "point") { Act = "point"; if (_since > Stares) Step(feet); return (feet, 0); }
        if (Act == "track")
        {
            if (Far(feet, _to) > .5f && _since < 420) { if (_since % 50 == 20) game.Cue("sniff", feet, .5f); return (_to, 3); }
            // A bank or a wall is in the way, so there it gives up.
            if (_since >= 420) { Forget(); return null; }
            (Act, _since) = ("wait", 0); game.Cue("bell", feet + new Vector3(0, .5f, 0), .22f);
        }
        // You came after it: on, until one sees the thing itself.
        if (Far(h.Feet, feet) < 4 && _since > 30) { if (left < _room + 3) { Forget(); return null; } Step(feet); }
        return (feet, 0);
    }
    /// <summary>
    /// The way to one of the places farther off. It goes along it as long as you come, one bend ahead, and does not stop for as long as you keep up. If you stay on the road it asks for some seconds, comes back, and lets it be for this day.
    /// Something dangerous it does not go to first: from half the way on it stays behind you.
    /// </summary>
    private (Vector3 Goal, float Want)? Leads(Vector3 feet)
    {
        var h = game.Hunter; var lead = Lead!; _since++; var (mine, _) = Astray.Along(lead, feet); var (yours, off) = Astray.Along(lead, h.Feet); float all = lead.Length, gap = Far(h.Feet, feet), left = all - mine; _came |= yours > _begun + 9;
        (Vector3, float)? Stop() { if (!_came) game.Facts["dog.not." + lead.Name] = Astray.Day(game); (Lead, Act, _left) = (null, null, 200); return null; }
        // A voice, a page or somebody who asks something does not call it off the trail: it stands, and goes on when all is said. A fight does.
        bool waits = !Quiet && game.Chapter == Chapter.Free && game.Rival == null;
        if (waits && Act != "there" && gap < 34) { _since--; return (feet, 0); }
        if (!Quiet && Act != "there" || gap > 34 || off > 40) return Stop();
        if (Act == "point") { if (_since == 70) game.Cue(lead.Mood == Moods.Funny ? "pant" : lead.Mood == Moods.Sad ? "whine" : "growl", feet, .5f); if (_since > 130) (Act, _since) = ("track", 0); return (feet, 0); }
        if (Act == "there")
        {
            if (Far(h.Feet, _what) > lead.Room + 11 || lead.Stays && Grave.Rested(game)) return Stop(); var rest = lead.Mood == Moods.Danger ? h.Feet + Scale(Unit(Flat(h.Feet - _what)), 1.7f) : Astray.Point(lead, all - lead.Room); float to = Far(feet, rest); return (rest, to > (lead.Mood == Moods.Danger ? 1.6f : .4f) ? MathF.Min(4, 1 + to) : 0);
        }
        if (left < lead.Room + .6f || Far(h.Feet, _what) < lead.Room + 1) { (Act, _since) = ("there", 0); return (feet, 0); }
        if (lead.Mood == Moods.Danger && yours > all * .5f) { Act = "behind"; var goal = h.Feet + Scale(Unit(Flat(h.Feet - Astray.Point(lead, yours + 4))), 1.5f) + Scale(Right(h.Ahead), .8f); float to = Far(feet, goal); return (goal, to > 1.1f ? MathF.Min(6.5f, 1 + to * 1.4f) : 0); }
        if (Act == "behind") Act = "track";
        if (Act == "track")
        {
            if (_since % 70 == 30) game.Cue("sniff", feet, .4f); if (gap > 10.5f && mine > yours + 3) { (Act, _since) = ("wait", 0); game.Cue("bell", feet + new Vector3(0, .5f, 0), .22f); return (feet, 0); }
            float pace = Far(h.Feet, h.FeetBefore) * 60, most = lead.Mood == Moods.Sad ? 2.6f : 5; return (Astray.Point(lead, mine + 1.6f), Math.Clamp(pace + (gap < 5 ? 1 : -.3f), 1.5f, MathF.Max(most, pace + .4f)));
        }
        // It waits, and looks back at you.
        if (gap < 6.5f || yours > mine - 2 && gap < 9) { (Act, _since) = ("track", 0); return (feet, 0); } return _since > (_came ? 1500 : 620) ? Stop() : (feet, 0);
    }
    /// <summary>Where the straight way ends at a bank: the points it goes by instead, along the crest of the hill.</summary>
    private static readonly Dictionary<string, Vector3[]> Ways = new() { ["giant"] = [new(-34, 0, -289), new(-20, 0, -286), new(-5, 0, -283)] };
    private Vector3[] _by = []; private Vector3 _vain = new(1e6f, 0, 0);
    private static bool Reaches(Vector3 feet, Vector3 what, float room, Vector3[] by)
    {
        for (int k = 0; k < 700 && Far(feet, what) > room + 1; k++) { var was = feet; feet = Ground.On(Ground.Walk(feet, Scale(Unit(Flat(Aim(feet, what, by) - feet)), .1f), .3f)); if (k % 20 == 19 && Far(was, feet) < .02f) return false; }
        return Far(feet, what) <= room + 1;
    }
    private static Vector3 Aim(Vector3 feet, Vector3 what, Vector3[] by)
    {
        if (by.Length == 0) return what;
        // From the nearest point on, and past those that it has behind it.
        int i = 0; for (int k = 1; k < by.Length; k++) if (Far(feet, by[k]) < Far(feet, by[i])) i = k;
        while (i < by.Length && (Far(feet, by[i]) < 1.5f || Far(feet, what) < Far(by[i], what))) i++;
        return i < by.Length ? by[i] : what;
    }
    private void Step(Vector3 feet) { (Act, _since) = ("track", 0); var aim = Aim(feet, _what, _by); _to = Ground.On(feet + Scale(Unit(Flat(aim - feet)), MathF.Min(MathF.Max(Leg, Far(feet, _what) * .3f), MathF.Max(.6f, Far(feet, aim) - (aim == _what ? _room : 0))))); }
    private void Forget() { (_find, Act) = (null, null); _left = 200; }

    public (Vector3 Goal, float Want) Tick(Vector3 feet, float pace)
    {
        var h = game.Hunter; var step = Flat(h.Feet - h.FeetBefore); float gone = Length(step);
        if (_way == default || Far(feet, h.Feet) > 25) { _way = h.Ahead; _walks = 0; }
        if (gone is > .012f and < 1) { _way = Turn(_way, Unit(step), .06f); _walks = Math.Min(_walks + 1, 600); } else _walks = Math.Max(0, _walks - 4);
        if (game.Chapter != Chapter.Free || game.Rival != null || _walks < 240) { Smells = false; _left = 0; (_toAlong, _toSide) = (1.5f + MathF.Min(1.6f, pace * .4f), _side < 0 ? -1.25f : 1.25f); }
        else if (--_left <= 0) Next(feet);
        else if (Smells && Dot(h.Feet - _spot, _way) > 6) { Smells = false; _left = 200; }
        // Near something that everything else keeps away from it lets you go first.
        if (Great.Dread.Dog(game, feet) is { } stays) { Smells = false; _left = 60; (_toAlong, _toSide) = (-1.9f, _side < 0 ? -.6f : .6f); if (stays) return (feet, 0); }
        else if (Notice(feet) is { } wood) return wood;
        _along = Mix(_along, _toAlong, .03f); _side = Mix(_side, _toSide, .03f);
        if (Smells) { float to = Far(feet, _spot); return (_spot, to > .45f ? MathF.Min(4, 1.2f + to * 1.4f) : 0); }
        var goal = h.Feet + Scale(Right(_way), _side) + Scale(_way, _along);
        if (_bed != null && _along > 2.2f && Onward.On(_bed, h.Feet) is var (s, off) && off < 6)
        {
            // Far ahead it runs along the road, round the bend, and not straight on into the bushes. Who walks across the road is not on the way along it.
            var here = Onward.Point(_bed, s); var on = Flat(Onward.Point(_bed, s + 1) - here); float sign = Dot(on, _way) < 0 ? -1 : 1; var there = Onward.Point(_bed, s + sign * _along); var way = Unit(Flat(there - Onward.Point(_bed, s + sign * (_along - 1))));
            goal = Mix(goal, there + Scale(Right(way), _side * .7f), MathF.Min(1, (_along - 2.2f) / 2) * Math.Clamp((MathF.Abs(Dot(Unit(on), _way)) - .4f) / .4f, 0, 1));
        }
        // Beside somebody who walks it aims at a point before its place and only goes faster or slower, so it never turns round or stops for one step.
        if (pace > .8f && Far(goal, feet) < 9) { float want = Math.Clamp(pace + 1.3f * Dot(goal - feet, _way), 0, 8.6f); var aim = Unit(Flat(goal - feet) + Scale(_way, 3)); return (feet + Scale(aim, 3), want < .4f ? 0 : want); }
        float f = Far(goal, feet); _comes = f > (_comes ? .8f : 2.4f); return (goal, _comes ? MathF.Min(8.6f, 1.5f + f * 1.6f) : 0);
    }

    private void Next(Vector3 feet)
    {
        _bed = Isle.Beds.MinBy(b => Onward.On(b, game.Hunter.Feet).Off); _turn++; float Dice(int k) => SeededNoise.At(_turn, k, 0, 411); float what = Dice(0), side = _side < 0 ? -1 : 1; bool smelt = Smells; Smells = false; _left = 260 + (int)(300 * Dice(1));
        // Somebody went here a moment ago. Each of them it smells once.
        var all = Prints.Of(game).All; for (int i = all.Count - 1, k = 0; i >= 0 && k < 160; i--, k++) { var p = all[i]; if (!p.Clear || p.Who is Hunter or Dog || p.Who == _smelt || Far(p.At, feet) > 4.5f || Dot(Flat(p.At - game.Hunter.Feet), _way) < -2) continue; (_smelt, Smells, _spot, _left) = (p.Who, true, Ground.On(p.At), 200); game.Cue("sniff", feet, .7f); return; }
        if (what < .30f && !smelt) { Smells = true; _spot = Ground.On(feet + Scale(_way, 1.6f) + Scale(Right(_way), side * (.8f + Dice(2)))); _left = 100 + (int)(90 * Dice(1)); }
        else if (what < .62f) (_toAlong, _toSide) = (5.2f + 2.4f * Dice(2), (Dice(3) < .5f ? -1 : 1) * (.9f + Dice(4)));
        else if (what < .82f) (_toAlong, _toSide) = (2.1f, side * 1.3f);
        else (_toAlong, _toSide) = (-1.7f, side * 1.5f);
    }
}
