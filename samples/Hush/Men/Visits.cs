using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The heart of the creature, in its box in the trophy room.</summary>
internal sealed class Heart
{
    public static readonly Vector3 Box = new(9.0f, House.Upper + .5f, -1.6f), Hearth = new(12.3f, 0, 2.75f), Fire = new(13.5f, .4f, 2.75f);
    public Vector3 At = Box, Before = Box;
    public Man? Carrier;
    /// <summary>The creature has it back, and nobody can find it any more.</summary>
    public bool Taken;
    /// <summary>How much of it has burned.</summary>
    public float Burned;
    public bool Home => Carrier == null && !Taken && At == Box;
}

/// <summary>Three visits in one night. The last two that get away from the first ones come back with the third.</summary>
public sealed partial class ProjectGame
{
    internal static readonly (Zone Zone, Vector3[] Spots)[] Spots =
    [
        (Zone.Hall, [new(3.4f, 0, 3.6f), new(-3.6f, 0, -3)]), (Zone.Library, [new(-6.4f, 0, -2.6f), new(-11.8f, 0, -4.8f)]), (Zone.Dining, [new(-6.6f, 0, 5.2f), new(-10, 0, 5.8f)]),
        (Zone.Kitchen, [new(9.2f, 0, -5.3f), new(11, 0, -2.4f)]), (Zone.Drawing, [new(6.6f, 0, 1.6f), new(9, 0, 5.2f)]),
        (Zone.Bedroom, [new(-6.9f, House.Upper, -3.6f), new(-8.4f, House.Upper, .5f)]), (Zone.Nursery, [new(-7.6f, House.Upper, 5.2f), new(-11.4f, House.Upper, 5.2f)]),
        (Zone.Cabinet, [new(6.9f, House.Upper, -3.4f), new(9.2f, House.Upper, -4.6f)]), (Zone.Study, [new(9.2f, House.Upper, 3.2f), new(6.4f, House.Upper, 5.2f)]),
    ];
    private static readonly Dictionary<string, Zone[]> Routes = new()
    {
        ["tom"] = [Zone.Drawing, Zone.Kitchen, Zone.Study], ["wick"] = [Zone.Library, Zone.Dining, Zone.Bedroom, Zone.Nursery],
        ["barlow"] = [Zone.Dining, Zone.Library, Zone.Bedroom, Zone.Nursery], ["finch"] = [Zone.Dining, Zone.Library, Zone.Nursery], ["ned"] = [Zone.Drawing, Zone.Kitchen, Zone.Cabinet, Zone.Study],
        ["harrow"] = [Zone.Library, Zone.Dining, Zone.Nursery, Zone.Bedroom, Zone.Study], ["pike"] = [Zone.Dining, Zone.Bedroom, Zone.Study], ["oakes"] = [Zone.Kitchen, Zone.Drawing],
    };

    internal Man[] Men = [];
    internal Heart Heart = new();
    /// <summary>The last man it took. It speaks with his voice.</summary>
    internal Man? Stolen;
    internal int Wave { get; private set; }
    internal int Seen;
    private int _wave, _rest, _spoken = -9999;
    private readonly List<string> _escaped = [];
    /// <summary>Who came with this visit and is taken or gone, also after the light has won, and who comes back with it.</summary>
    private readonly HashSet<string> _done = [];
    private string[] _back = [];
    internal bool Fewer => _done.Count > 0;
    private readonly List<(int At, string Line, bool Shows)> _script = [];
    internal int WaveTicks => Tick - _wave;
    /// <summary>Who got away and stayed away. One who came back and was taken did not.</summary>
    internal int Escaped => _escaped.Count(n => Men.First(m => m.Who.Name == n).Mode != Mode.Dead);
    /// <summary>Seconds until the next ones come, or zero while somebody is in the house.</summary>
    internal int Rest => _rest;
    internal Door Front => Doors[_front];
    private int _front;
    internal int Taken => Men.Count(m => m.Mode == Mode.Dead);

    private void Visit(int wave)
    {
        if (wave != Wave)
        {
            _mercy = 1;
            _done.Clear();
            // Two who got away come back with the Canon.
            _back = wave == 2 ? [.. _escaped.TakeLast(2)] : [];
        }
        Wave = wave;
        _wave = Tick;
        _rest = 0;
        _script.Clear();
        int k = 0;
        foreach (var man in Men)
        {
            bool back = _back.Contains(man.Who.Name);
            if (man.Who.Wave != wave && !back || _done.Contains(man.Who.Name)) continue;
            man.Leaves = false;
            man.Arrive(new(k % 2 == 0 ? -.45f : .5f, 0, 8.4f), 20);
            // Into the hall, where they stand together for a moment and talk.
            Vector3[] circle = [new(-1.3f, 0, 3.6f), new(1.2f, 0, 3.2f), new(.1f, 0, 4.6f), new(-2.6f, 0, 4.8f), new(2.3f, 0, 4.6f), new(-1, 0, 5.4f), new(1.2f, 0, 5.4f), new(-2.4f, 0, 3)];
            man.Plan([new("stay", circle[k % 8], new(0, 1.6f, 2.6f), wave switch { 0 => 780, 1 => 640, _ => 900 } - k * 80)]);
            man.Plan(Route(man));
            man.Fear = MathF.Min(.4f, (back ? .25f : 0) + .1f * _done.Count + .4f * (1 - _mercy));
            k++;
        }
        // One leaf of the front door gives way.
        Push(Front, true, .022f);
        // They answer each other, one after the other.
        int at = wave == 1 ? 130 : 160;
        foreach (string line in wave switch { 0 => (string[])["one.1", "one.2", "one.3"], 1 => ["two.1", "two.2", "two.3"], _ => ["three.1", "three.2", "three.3"] })
        {
            _script.Add((Tick + at, line, true));
            at += (int)(Lines.All[line].Seconds * TicksPerSecond) + 28;
        }
    }

    private IEnumerable<Man.Task> Route(Man man)
    {
        bool lights = man.Who.Wave > 0;
        foreach (var zone in Routes[man.Who.Name])
        {
            // Light first, then the drawers.
            for (int i = 0; i < Lamps.Length; i++)
                if (Lamps[i].Plan.Zone == zone && !Lamps[i].Fixed && (lights || Lamps[i].Plan.Power >= 1)) yield return Lighting(i);
            foreach (var spot in Spots.First(s => s.Zone == zone).Spots) yield return new("loot", spot, Closest(spot));
            // The big one in the hall hangs on a rope at the gallery.
            if (man.Who.Name == "barlow" && zone == Zone.Library) yield return new("lamp", new(-4.3f, House.Upper, 3.3f), House.Cleat, Array.FindIndex(Lamps, l => l.Plan.Name == "chandelier"));
        }
        if (man.Who.Wave == 2) yield return HeartTask;
    }
    private static Man.Task HeartTask => new("heart", new(9.0f, House.Upper, -2.6f), Heart.Box);

    private Man.Task Lighting(int lamp)
    {
        var at = Lamps[lamp].Plan.At;
        return new("lamp", Man.Mesh.Nearest(at with { Y = Man.Floor(at) }, 2.5f, out var stand) ? stand : at, Lamps[lamp].Flame, lamp);
    }

    /// <summary>The piece of furniture that somebody at a place would search.</summary>
    private static Vector3 Closest(Vector3 spot) => Furnishing.All.Where(p => p.Bulk != Bulk.None && MathF.Abs(p.At.Y - spot.Y) < .5f).MinBy(p => Vector3.DistanceSquared(p.At, spot)).At + new Vector3(0, .8f, 0);

    /// <summary>What goes on between the visits.</summary>
    private void Direct()
    {
        for (int i = _script.Count - 1; i >= 0; i--)
        {
            var (at, line, shows) = _script[i];
            if (Tick < at) continue;
            _script.RemoveAt(i);
            var who = Men.First(m => m.Who.Name == Lines.All[line].Who);
            if (shows && who.Free && who.Mode is not (Mode.Hunt or Mode.Flee or Mode.Cower or Mode.Stagger)) Utter(who, line, 6);
        }
        foreach (var man in Men)
        {
            // Nobody of the third visit goes home early.
            if (man.Free && man.Idle && Wave == 2 && !man.HasHeart && man.Mode == Mode.Work) man.Plan(Heart.Taken || Heart.Carrier != null ? Route(man).Take(6) : [.. Route(man).Take(3), HeartTask]);
            if (man.Free && Tick % 60 == man.Number * 7 && man.Mode == Mode.Work && _dice.Next(16) == 0) Answer(man, "mutter");
        }
        if (Heart.Carrier is { } carrier) (Heart.Before, Heart.At) = (Heart.At, carrier.Chest + Scale(carrier.Ahead, .3f) + Scale(carrier.Side, .15f));
        else Heart.Before = Heart.At;
        if (Men.Any(m => m.Alive) || _deed != Deed.None) return;
        if (_rest == 0)
        {
            if (Wave == 2) { Finish(); return; }
            _rest = (Wave == 0 ? 24 : 30) * TicksPerSecond;
            if (!Front.Blocks) Push(Front, false, .02f);
            Tell(_escaped.Count > 0 && Men.Any(m => m.Mode == Mode.Gone && m.Who.Wave == Wave) ? Wave == 0 ? "One of them told the others." : "They will bring somebody who knows." : Wave == 0 ? "Somebody will miss them." : "The next ones will know what you are.", null, 6);
            _script.Clear();
            return;
        }
        if (--_rest > 0) return;
        Visit(Wave + 1);
    }

    // ---- What they say

    /// <summary>One of his lines of a kind, unless he or somebody more important is speaking.</summary>
    internal void Talk(Man man, string kind, int weight)
    {
        // He finishes what he says, unless something worse happens to him.
        if (Tick < man.Quiet && weight < 3 || Tick < man.Talks && weight <= man.Tone) return;
        int count = Lines.Count(man.Who.Name, kind);
        if (count > 0) Utter(man, $"{man.Who.Name}.{kind}.{_dice.Next(count)}", weight);
    }

    /// <summary>The same for lines that wait until the house is quiet.</summary>
    internal void Answer(Man man, string kind)
    {
        if (Tick > _spoken + 50) Talk(man, kind, 1);
    }

    private void Utter(Man man, string id, int weight)
    {
        var line = Lines.All[id];
        int length = (int)(line.Seconds * TicksPerSecond);
        man.Quiet = Tick + length + 50;
        man.Talks = Tick + length;
        man.Tone = weight;
        _spoken = Tick + length;
        Emit(new("voice", id));
        Speech(id, man.Head, weight);
        if (line.Text != "" && Length(man.Head - You.At) < 24) Caption(line.Text, length, man.Who.Title);
        // Whoever talks, others can hear. They know the voice.
        if (id.Contains(".panic")) Sound(man.Head, 11, "scream", man);
        else if (id.Contains(".see")) Sound(man.Head, 11, "shout", man);
    }

    /// <summary>He saw it. Whoever is close enough turns around.</summary>
    internal void Alarm(Man man)
    {
        foreach (var other in Men)
            if (other != man && other.Free && Length(other.Feet - man.Feet) < 8 && MathF.Abs(other.Feet.Y - man.Feet.Y) < 2) other.Rally(You.At);
    }

    internal void Done(Man man) => _done.Add(man.Who.Name);

    internal void Lost(Man man)
    {
        if (!_escaped.Contains(man.Who.Name)) _escaped.Add(man.Who.Name);
        _done.Add(man.Who.Name);
        man.Lit = false;
        Say("escaped", man.Who.Name, man.Feet);
        Tell(Wave == 2 ? $"{man.Who.Title} got away. He will never sleep again." : $"{man.Who.Title} got away. He will be back, and not alone.", null, 5);
    }

    // ---- The heart

    internal void TakeHeart(Man man)
    {
        if (Heart.Carrier != null || Heart.Taken) return;
        Heart.Carrier = man;
        man.HasHeart = true;
        man.Drop();
        man.Plan([new("burn", Heart.Hearth, Heart.Fire)]);
        if (man.Who.Name == "harrow") Utter(man, "three.4", 6); else Talk(man, "find", 6);
        Say("heart", man.Who.Name, man.Chest);
        Tell("They have your heart. Do not let it reach the fire.", null, 6);
        // The others stay close to it.
        foreach (var other in Men) if (other != man && other.Free && other.Mode == Mode.Work) { other.Drop(); other.Plan([new("stay", Heart.Hearth + new Vector3(-1.6f, 0, other.Number % 2 == 0 ? 1.2f : -1.2f), new(8, 1, 2.75f), 1500)]); }
    }

    internal void LoseHeart(Man man)
    {
        man.HasHeart = false;
        Heart.Carrier = null;
        Heart.At = Heart.Before = man.Feet with { Y = Man.Floor(man.Feet + new Vector3(0, .2f, 0)) + .12f };
        Say("heart", "floor", Heart.At);
        foreach (var other in Men.Where(m => m != man && m.Free && m.Mode is Mode.Work or Mode.Listen).Take(1)) { other.Drop(); other.Plan([new("heart", Heart.At with { Y = Man.Floor(Heart.At) }, Heart.At)]); }
    }

    internal void BurnHeart(Man man)
    {
        if (Heart.Burned == 0) { if (man.Who.Name == "harrow") Utter(man, "three.5", 6); Tell("Your heart is burning.", null, 5); }
        Heart.Burned += Dt / 16;
        if (Tick % 50 == 0) Say("sear", "heart", Heart.Fire);
        if (Heart.Burned >= 1) Perish();
    }
}
