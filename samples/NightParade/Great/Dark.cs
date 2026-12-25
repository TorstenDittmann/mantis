using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The middle of the last fight. It kicks the fire out, takes your dog up into the trees and is silent. Now it decides when something happens, until you
/// change that: light the fire again and it no longer dares to leap and throws stones, which you can turn back. An arrow, a stone or a paper with
/// its name brings it down. Your dog hangs where it whimpers, and comes down when you call from below.
/// </summary>
internal sealed partial class Ape
{
    /// <summary>It is up there, or it has come down and will go back.</summary>
    public bool Dark;
    /// <summary>Where your dog is held, or nothing.</summary>
    public Vector3? Prey { get; private set; }
    /// <summary>When it last moved up there, and where needles fall now.</summary>
    internal (long Tick, Vector3 At)? Shed { get; private set; }
    /// <summary>It looks at you out of the tree, just before it comes or throws.</summary>
    internal bool Wakes => Lift > 1.2f && (Hunts && Mood == Mood.Perch && Hunter.Lamp is { Lit: true, Yours: true } && Far(Feet, Hunter.Feet) < (Holds ? 26 : 13) && (_comes > 0 || _stare > 6 || Ticks % 150 is > 20 and < 105) || Dark && Lift > 2 && (Mood == Mood.Attack && Ticks < Wind(Blow!) || Mood == Mood.Perch && (_game.Fire ? Ticks % 104 is > 20 and < 76 : _moves == 0 && Ticks > _sit - 40)));
    private bool _carries;
    private int _sit, _moves, _ground, _hurled;
    /// <summary>What it has lost since it came down. A few good cuts, and it goes up again.</summary>
    private float _bled;
    /// <summary>You brought it down. That is worth more than waiting for it.</summary>
    private bool _fell;
    private Vector3 _nest;
    /// <summary>The bough on which it laid your dog. It stays when the dog has gone.</summary>
    internal Vector3? Nest => Turned && _nest != default ? _nest : null;

    /// <summary>Where it can sit: high at the trunks that stand round the den, on the side of the fire.</summary>
    internal static (bool Open, Vector3 At)[] Seats => _seats ??= [.. Enumerable.Range(-2, 5).SelectMany(i => Enumerable.Range(-2, 5).SelectMany(k => Ground.In((int)MathF.Floor(Valley.Den.X / 16) + i, (int)MathF.Floor(Valley.Den.Z / 16) + k).Pillars))
        .Where(p => p.Kind == Pillar.Trunk && p.Radius > .24f && Far(p.Foot, Valley.Den) is > Valley.DenRadius - 1 and < Valley.DenRadius + 11).OrderBy(p => Far(p.Foot, Valley.Den)).ThenBy(p => p.Foot.X).Take(14)
        .Select(p => { var at = p.Foot + Scale(Unit(Flat(Valley.Den - p.Foot)), p.Radius + .4f) + new Vector3(0, 4.9f + 1.5f * SeededNoise.At(p.Seed & 1023, 6), 0); return (Far(p.Foot, Valley.Gallows) < 1, at); })];
    private static (bool, Vector3)[]? _seats;

    /// <summary>The fire is out. It takes the dog, unless it fears dogs, and is gone.</summary>
    public void IntoTheTrees()
    {
        (Turned, Dark, _moves, _nest, _hurled) = (true, true, 1, default, 0);
        if (!_nature.FearsDog && _game.Dog.Mood != Dogs.Away) { _carries = true; Prey = Hand(false); _game.Dog.Go(Dogs.Taken); _game.Cue("yelp", _game.Dog.Feet, 1.2f); }
        _game.Cue("roar", Head, 1.2f); Shift();
    }

    /// <summary>From one tree to another, or up from the ground. Nobody sees it, but needles fall where it sat.</summary>
    private void Shift()
    {
        (_bled, _fell) = (0, false); var from = Feet + new Vector3(0, Lift, 0); Vector3 best = default; float most = float.MinValue;
        foreach (var (open, seat) in Seats)
        {
            // The dog lies where you can see it, at a trunk and not in the twigs of a maple.
            if (_carries && !open) continue;
            float away = Far(seat, Hunter.Feet); if (!_carries && (Far(seat, from) < 3 || away < 6)) continue;
            // It likes to sit where you do not look, and not too far.
            float good = _random.Value() * .9f - .8f * Dot(Unit(Flat(seat - Hunter.Feet)), Hunter.Ahead) - MathF.Abs(away - 13) * .09f; if (good > most) (most, best) = (good, seat);
        }
        _through = false; (_leapFrom, _perch) = (from, best); _game.Cue("leaves", from, .9f); if (Lift > .5f) Shed = (_game.Tick, from);
        // From the ground it goes through the fire. There is always work for you.
        else _through = _game.Fire && Dark;
        Go(Mood.Climb);
    }

    private void Lurk(Vector3 toward)
    {
        // Whoever only steps aside would stand there all night. So the ninth stone is not for you. It looks at the fire first, and whoever stands in the way with a sword may keep it burning.
        bool fire = _game.Fire && _hurled >= 8 && !_carries; if (fire) toward = Unit(Flat(ProjectGame.Embers - Feet));
        Face(toward, .08f);
        if (Ticks == 1)
        {
            _game.Cue("leaves", Head, 1); Shed = (_game.Tick, Feet + new Vector3(0, Lift, 0)); _sit = _random.Next(110, 220);
            // The first tree is where the dog stays.
            if (_carries) { _carries = false; _nest = Feet + new Vector3(0, Lift - .9f, 0) + Scale(Ahead, .1f); Prey = _nest; _moves = 1; _sit = 60; }
        }
        if (_game.Fire)
        {
            // In the light it does not come down by itself. It throws, and after three it looks for another tree.
            if (_hurled >= 9 && Ticks % 104 == 21) { (_hurled, _thrown) = (0, 0); Shift(); return; }
            if (Ticks % 104 == 22) { _game.Cue("grunt", Head); _game.Teach("throw"); if (fire) _game.Once("It looks at the fire.", 120); }
            if (Ticks % 104 == 70) { Blows++; Hurl(1, fire ? Ground.On(ProjectGame.Embers, .1f) : null); _thrown++; _hurled++; }
            if (_thrown >= 3 && _hurled < 9 && Ticks % 104 == 100) { _thrown = 0; Shift(); }
            return;
        }
        // A branch gives before it leaps. That is all the warning there is.
        if (_moves == 0 && Ticks == _sit - 34) { Shed = (_game.Tick, Feet + new Vector3(0, Lift, 0)); _game.Cue("branch", Head, 1.2f); _game.Cue("leaves", Head, 1.2f); }
        if (Ticks < _sit) return;
        if (_moves > 0) { _moves--; Shift(); return; }
        _moves = _random.Next(0, 3); Go(Mood.Attack); (Blow, _landed) = (Blow.Drop, false); Blows++; _game.Teach("drop");
    }

    /// <summary>When your fire was struck apart, and which way the logs went.</summary>
    internal (long Tick, Vector3 Way)? Doused;

    internal void Douse(Vector3 way)
    {
        _game.Fire = false; Doused = (_game.Tick, Unit(Flat(way))); (_hurled, _thrown) = (0, 0);
        _game.Cue("burn", Ground.On(ProjectGame.Embers, .3f), 1.3f); _game.Cue("branch", Ground.On(ProjectGame.Embers, .3f), .8f);
    }

    /// <summary>It lets the dog fall, because it fell itself, or because you called from below.</summary>
    internal void Drops()
    {
        if (Prey is not { } at) return;
        Prey = null; _carries = false; _game.Dog.Place(Ground.Walk(at, default, .3f), Dogs.Fight); _game.Dog.Rest = 300; _game.Cue("yelp", _game.Dog.Feet, 1);
    }

    /// <summary>It has nothing left but itself. It comes down and does not go away any more.</summary>
    public void Cornered()
    {
        (Dark, Rage, Turned) = (false, true, true); Drops(); _game.Cue("scream", Head, 1.2f);
        if (Lift > .5f) Tumble(100); else Go(Mood.Reel, 50);
    }
}
