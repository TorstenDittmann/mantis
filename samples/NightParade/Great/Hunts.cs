using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>Something that it threw to where it is not: the hat of a bearer, or a stone.</summary>
internal readonly record struct Decoy(long Tick, Vector3 From, Vector3 Past, Vector3 To, bool Hat)
{
    /// <summary>How long it is in the air. A hat sails, a stone falls.</summary>
    public int Flies => Hat ? 84 : 54;
    public Vector3 At(float t)
    {
        float s = Math.Clamp(t / Flies, 0, 1); if (!Hat) return Mix(From, To, s) + new Vector3(0, 4 * 2.6f * s * (1 - s), 0);
        // It swings once through the edge of your light, and lands behind you.
        var mid = Scale(Past, 2) - Scale(From + To, .5f); return Mix(Mix(From, mid, s), Mix(mid, To, s), s);
    }
}

/// <summary>
/// Between the false trail and the den it hunts you. It is above you, goes from tree to tree, and what falls beside you fell from the wrong side.
/// The dog is never fooled: it looks to where it really is. Whoever looks at the right tree long enough drives it on, and the seventh time it comes down before his eyes.
/// Whoever holds the lantern up sees its eyes and is found sooner. Whoever stands still at a trunk in the dark makes it curious, and it comes within reach.
/// It comes down once. One blow on each side, and it runs.
/// </summary>
internal sealed partial class Ape
{
    public bool Hunts { get; private set; }
    /// <summary>It has come down. From now on it is a fight, and a short one.</summary>
    public bool Landed { get; private set; }
    /// <summary>It sits low at a trunk and looks for you.</summary>
    public bool Curious { get; private set; }
    /// <summary>The last thing that one could hear of it, true or not.</summary>
    public (long Tick, Vector3 At) Noise { get; private set; }
    public readonly List<Decoy> Decoys = [];
    /// <summary>How often you have found it.</summary>
    public int Found { get; private set; }
    /// <summary>So often one has to find it until it is no use to hide. The line on top counts with it.</summary>
    public const int Finds = 7;
    /// <summary>The one blow of this fight has bitten.</summary>
    public bool Bled { get; private set; }

    private enum Trick { Waits, Lures, Throws }
    private Trick _trick;
    private float _patience;
    private int _event, _stare, _quiet, _ground2, _comes, _runs;
    /// <summary>It leans out from behind its trunk. Only then can anybody find it.</summary>
    public bool Peers => Hunts && Mood == Mood.Perch && (Curious || _comes > 0 || Ticks > _event + (_trick == Trick.Lures ? Flown + 30 : -40));
    /// <summary>Not a leaf moves, and the wood holds its breath. It has understood what your light is.</summary>
    public bool Hushed => Hunts && !Landed && _hush > 0;
    private int _hush; private bool _snuffed, _off; private Vector3 _home;
    private int Flown => Decoys.Count > 0 ? Decoys[^1].Flies : 54;

    /// <summary>It begins up there, and one hears it for the first time.</summary>
    public void Hunt(bool again)
    {
        Calm(); (Hunts, Landed, Curious, Bled, Found, _stare, _quiet, _comes, _patience, _ground2, _runs) = (true, false, false, false, 0, 0, 0, 0, again ? 5 : 0, 0, 0); Decoys.Clear(); (_hush, _snuffed, _off) = (0, again, false);
        var seat = Tree(Hunter.Feet - Scale(Hunter.Ahead, 4), 7, 17, 5.4f); _tree = _next; Place(seat, Hunter.Feet - seat, Mood.Perch); Lift = seat.Y - Feet.Y; Pose(1); Array.Copy(Body, Before, Bones);
        _game.Cue("trunk", Head, 1.4f); _moves = 0;
    }

    /// <summary>It lets itself fall out of its tree because you were cleverer, and climbs again when it can.</summary>
    public void Falls(int ticks) { (Hunts, Landed, Curious, Bled, Found, _stare, _quiet, _comes, _patience, _ground2, _runs) = (true, false, false, false, 0, 0, 0, 0, 3, 0, 0); Decoys.Clear(); (_hush, _snuffed, _off) = (0, true, false); _moves = 1; Go(Mood.Fall); Down(ticks); }

    private bool Holds => Hunter.Lamp is { Lit: true, Where: LampAt.Hand };

    /// <summary>Every cedar is higher than this, and every tree with leaves is lower.</summary>
    private const float Cedars = 15.5f;
    /// <summary>A place at a trunk near a point, rather where nobody looks.</summary>
    private Vector3 Tree(Vector3 about, float near, float far, float high)
    {
        Vector3 best = Feet + new Vector3(0, high, 0); _next = new(Feet - Scale(Ahead, .6f), .3f, 20, Pillar.Trunk); float most = float.MinValue; int x = (int)MathF.Floor(about.X / 16), z = (int)MathF.Floor(about.Z / 16);
        // Maples and oaks have their leaves where it would sit, and nobody keeps an eye on what he cannot see. So it takes the bare trunks of the cedars, and rather those with no crown before them.
        var crowns = new List<Vector3>(); if (high > 3) for (int i = -2; i <= 2; i++) for (int k = -2; k <= 2; k++) foreach (var p in Ground.In(x + i, z + k).Pillars) if (p.Kind == Pillar.Trunk && p.Height is > 5 and < Cedars) crowns.Add(p.Foot);
        for (int i = -2; i <= 2; i++) for (int k = -2; k <= 2; k++) foreach (var p in Ground.In(x + i, z + k).Pillars)
        {
            if (p.Kind != Pillar.Trunk || p.Radius < .17f || p.Height < (high > 3 ? Cedars : 9)) continue; float away = Far(p.Foot, about); if (away < near || away > far || Far(p.Foot, Feet) < 3.5f || Far(p.Foot, Hunter.Feet) < 3) continue;
            // Driven, it goes home. Whoever finds it follows it to its den.
            float good = _random.Value() + (Found > 0 && !Curious && high < 5.2f && high > 3 ? 1.1f * Dot(Unit(Flat(p.Foot - Hunter.Feet)), Unit(Flat(Valley.Den - Hunter.Feet))) : 0) - .45f * Dot(Unit(Flat(p.Foot - Hunter.Feet)), Hunter.Ahead) - MathF.Abs(away - (near + far) / 2) * .05f; if (good <= most) continue;
            foreach (var c in crowns) if (Ground.SegmentFar(c, Hunter.Feet, p.Foot) < 4.2f) good -= .7f; if (good <= most) continue;
            most = good; _next = p; float up = p.Foot.Y + high + (high > 3 ? 1.3f * SeededNoise.At(p.Seed & 1023, 6) : 0); best = (p.Foot + Scale(Unit(Flat(p.Foot - Hunter.Feet)), Bole(p, up) + Off)) with { Y = up };
        }
        return best;
    }

    private void Sounds(string cue, Vector3 at, float loud) { _game.Cue(cue, at, loud); Noise = (_game.Tick, at); }

    /// <summary>The trunk on which it sits, and the one to which it flies.</summary>
    /// <summary>The tree in which it sits, and how thick that is where a dog can reach.</summary>
    internal (Vector3 Foot, float Radius) Sits => (_tree.Foot, Bole(_tree, _tree.Foot.Y + 1));
    private Pillar _tree, _next; private const float Off = .62f;
    /// <summary>How thick a trunk is up there.</summary>
    private static float Bole(in Pillar p, float y) => p.Radius * Math.Clamp(1 - .75f * (y - p.Foot.Y) / p.Height, .3f, .85f);
    /// <summary>Whether it has a trunk between its arms.</summary>
    private bool Hugs => Hunts && Lift > .05f && Mood == Mood.Perch;

    /// <summary>It keeps the trunk between you and itself, as a squirrel does. To look or to throw it comes round the side.</summary>
    private void Round()
    {
        var out_ = Unit(Flat(Feet - _tree.Foot)); var you = Unit(Flat(Hunter.Feet - _tree.Foot)); var side = Right(you); float y = Feet.Y + Lift;
        out_ = Turn(out_, Peers || _comes > 0 ? Unit(side + Scale(you, .35f)) : Unit(Scale(you, -1) + Scale(side, .45f)), Peers ? .05f : .03f);
        Feet = Ground.On(_tree.Foot + Scale(out_, Bole(_tree, y) + Off)); Lift = y - Feet.Y;
    }

    /// <summary>A place on the bark, so many radians round from where it sits, as its body sees it.</summary>
    private Vector3 Bark(float round, float high)
    {
        var out_ = Unit(Flat(Feet - _tree.Foot)); var (sin, cos) = SinCos(round); var way = new Vector3(out_.X * cos - out_.Z * sin, 0, out_.X * sin + out_.Z * cos);
        var d = _tree.Foot + Scale(way, Bole(_tree, Feet.Y + Lift + high) + .05f) - Feet; return new(Dot(d, Right(Ahead)), high, Dot(d, Ahead));
    }

    /// <summary>On to another tree.</summary>
    private void Flit(bool close = false)
    {
        var from = Feet + new Vector3(0, Lift, 0); Curious = close; (_leapFrom, _perch) = (from, close ? Tree(Hunter.Feet, 3.2f, 7.5f, 1.5f) : _off ? Tree(Feet + Scale(Unit(Flat(_home - Feet)), 9), 0, 8, 6.2f) : Tree(Hunter.Feet, 8, 17, 4.9f));
        _stare = 0; if (_hush == 0) { Shed = (_game.Tick, from); Sounds("leaves", from, close ? .4f : .8f); } Go(Mood.Climb);
    }

    /// <summary>The branch gives, and half a second later it lets go.</summary>
    private void Comes() { if (_comes > 0) return; _comes = 34; Curious = false; Shed = (_game.Tick, Feet + new Vector3(0, Lift, 0)); Sounds("branch", Head, 1.2f); _game.Cue("leaves", Head, 1.2f); }

    /// <summary>One tick on its tree.</summary>
    private void Haunt(Vector3 toward, float far)
    {
        if (Ticks == 1 && _off) { if (_runs-- > 0) Flit(); else Go(Mood.Gone); return; }
        if (Ticks == 1) _tree = _next; Round(); Face(toward, .08f); var lamp = Hunter.Lamp;
        if (Ticks == 1)
        {
            if (_hush == 0) { Shed = (_game.Tick, Feet + new Vector3(0, Lift, 0)); Sounds("leaves", Head, Curious ? .5f : 1); }
            // Found, it runs a whole ring round you before it sits again.
            if (_runs > 0) { _runs--; _event = 9999; Flit(); return; }
            _moves++; _patience += Holds ? 1.5f : lamp is { Lit: true, Yours: true } ? 1.1f : .85f; _sit = (int)(_random.Next(760, 980) * (Holds ? .75f : 1)); _event = (int)(_sit * _random.Range(.40f, .52f));
            float dice = _random.Value(); _trick = Curious || _moves == 1 ? Trick.Waits : _moves == 2 ? Trick.Lures : _moves == 3 || _hush > 0 ? Trick.Throws : dice < .6f ? Trick.Lures : dice < .85f ? Trick.Throws : Trick.Waits;
        }
        if (_comes > 0) { if (--_comes == 0) { Go(Mood.Attack); (Blow, _landed) = (Blow.Drop, false); Blows++; _game.Teach("drop"); } return; }
        // Before its den it waits no longer.
        if (Far(Hunter.Feet, Valley.Den) < 46) { Comes(); return; }
        if (Curious)
        {
            // It looks for whoever was there a moment ago. Light or a step, and it knows. Early in the night that drives it off, later it is angry.
            if (Ticks % 80 == 40) Sounds("sniff", Head, 1);
            if (Ticks > 40 && (Holds || Hunter.Noise > .3f)) { if (_patience > 5) Comes(); else { Sounds("grunt", Head, 1.2f); _runs = 1; Flit(); } } else if (Ticks > 420) Flit();
            return;
        }
        var way = Unit(Head - Hunter.Eyes); float sees = Dot(way, Hunter.Sight); bool eye = Peers && far < 24 && sees > .982f && !Ground.Hidden(Hunter.Feet, Feet);
        _stare = eye ? _stare + 1 : Math.Max(0, _stare - 2);
        if (_stare > (Holds ? 26 : lamp is { Lit: true, Yours: true } ? 42 : 64))
        {
            Found++; _stare = 0; _runs = 2; Sounds("grunt", Head, 1); _game.Once("It has seen that you see it.", 120);
            // The seventh time it is no use to hide. It comes down before your eyes.
            if (Found >= Finds) { _runs = 0; Comes(); } else { if (!_snuffed && Found >= 2) Hush(); Flit(); } return;
        }
        // Whoever stands at a trunk and does not move is gone, for somebody up there.
        bool still = Far(Hunter.Feet, Hunter.FeetBefore) < .004f && !Holds && Ground.Around(Hunter.Feet).Any(p => p.Kind == Pillar.Trunk && Far(p.Foot, Hunter.Feet) < p.Radius + 1.1f);
        _quiet = still ? _quiet + 1 : 0; if (_quiet > 210) { _quiet = 0; Flit(true); return; }
        if (_trick == Trick.Lures)
        {
            if (Ticks == _event) Lure();
            // It looks whether you have looked away.
            if (Ticks > _event + Flown + 45 && Ticks < _event + Flown + 130 && _patience >= 8 && Dot(Unit(Flat(way)), Hunter.Ahead) < .1f) { Comes(); return; }
        }
        else if (_trick == Trick.Throws)
        {
            if (Ticks == _event - 48) { Sounds("grunt", Head, 1); _game.Teach("throw"); }
            if (Ticks == _event) { Blows++; Hurl(.9f); _aimed = _hush > 0; _hush = 0; }
        }
        if (Ticks < _sit || Stones.Count > 0) return;
        if (_patience >= 9.5f) Comes(); else { if (!_snuffed && _patience > 4.5f) Hush(); Flit(); }
    }

    private bool _aimed;
    /// <summary>Halfway it is silent for a long while. Then a stone takes the light out of your lantern.</summary>
    private void Hush() { (_hush, _snuffed) = (900, true); _runs = 0; }
    private void Snuff()
    {
        if (!_aimed || !Stones.Any(s => !s.Returned && Far(s.At, Hunter.Eyes) < 1.6f)) return; _aimed = false;
        if (Hunter.Lamp is not { Lit: true, Yours: true } lamp) return; lamp.Lit = false; _game.Cue("breath", lamp.At, 1); _game.Cue("paper", lamp.At, 1); _game.Once("It has put out your light. Tap to light it again.", 200);
    }

    /// <summary>What it throws lands on the other side of you, and sounds like itself.</summary>
    private void Lure()
    {
        var out_ = Unit(Flat(Hunter.Feet - Feet)); float turn = (_random.Chance(.5f) ? 1 : -1) * _random.Range(.2f, 1.1f); out_ = Turn(out_, Unit(out_ + Scale(Right(out_), turn)), 1.2f);
        var to = Ground.On(Hunter.Feet + Scale(out_, _random.Range(7, 11))); bool hat = !Decoys.Any(d => d.Hat); var by = Right(Hunter.Ahead); if (Dot(by, Feet - Hunter.Feet) < 0) by = Scale(by, -1);
        Decoys.Add(new(_game.Tick, Hand(true), Hunter.Eyes + Scale(Hunter.Sight, 2.6f) + Scale(by, -.55f) + new Vector3(0, .15f, 0), to, hat)); if (hat) _game.Cue("swing", Hunter.Eyes + Scale(Hunter.Ahead, 2), .5f); if (Decoys.Count > 4) Decoys.RemoveAt(0);
    }

    /// <summary>What goes on whether it sits, flies or fights.</summary>
    private void Hunted()
    {
        if (_hush > 0) _hush--; Snuff();
        foreach (var d in Decoys) if (_game.Tick - d.Tick == d.Flies) { Sounds("leaves", d.To + new Vector3(0, 2.5f, 0), 1); _game.Cue(d.Hat ? "twig" : "stone", d.To, .9f); }
        if (!Landed)
        {
            if (Mood is Mood.Stalk && _moves > 0) { if (_ground2 > 0) _ground2--; else Flit(); }
            if (Lift < .02f && (Mood == Mood.Attack && Blow is { Name: "leap" } b && Ticks > Wind(b) + b.Strike || Mood is Mood.Fall or Mood.Stuck && _knocked)) { Landed = true; _knocked = false; _ground2 = 0; if (_game.Dog.Mood != Hounds.Dogs.Away) _game.Dog.Go(Hounds.Dogs.Fight); }
            return;
        }
        _ground2++;
    }
    private bool _knocked;
    /// <summary>One blow on each side. Then it has had enough of the ground.</summary>
    internal bool Leaves => Hunts && !_off && Landed && Mood is Mood.Stalk or Mood.Approach && (Bled || _ground2 > 260);

    /// <summary>It has had enough, and goes the way it came: up a trunk and from crown to crown towards somewhere.</summary>
    internal void Away(Vector3 home) { (_off, _home, _runs, Goal) = (true, home, 3, home); Stones.Clear(); Flit(); }

    /// <summary>Out of the tree, before your feet.</summary>
    private void Knocked(int ticks)
    {
        _knocked = true; Curious = false; _comes = 0; Feet = Ground.Walk(Feet, Scale(Unit(Flat(Hunter.Feet - Feet)), 1.3f), Radius); Lift = 0; Shed = (_game.Tick, Head + new Vector3(0, 3, 0)); _game.Cue("trunk", Head, 1.2f); _game.Cue("slam", Feet, 1.2f); _game.Quake(Feet, 1); Down(ticks);
    }
}
