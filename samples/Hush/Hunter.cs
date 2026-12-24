using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What it is doing. Roam: it wanders. Seek: it goes to what it noticed. Search: it looks around there. Climb, Hang and Drop: on the ceiling.</summary>
internal enum Mood { Rest, Prelude, Roam, Seek, Search, Alert, Chase, Seize, Kill, Reel, Pinned, Batter, Climb, Hang, Drop, Flee }

/// <summary>
/// The thing in the house. It has no eyes: it feels light on skin, over any distance with nothing in between, and it
/// hears every sound along the open doors. It knows nothing that it did not sense, except that the house is small.
/// </summary>
internal sealed class Hunter(ProjectGame game)
{
    private const float Half = .27f;
    private static readonly NavBody Body = new(new(Half, .62f, Half), .3f);
    // The floor never changes, so all games share it. Doors are no obstacle to something that can open or break them.
    private static readonly Lazy<PhysicsBox[]> Solids = new(() => [.. House.Masonry, .. House.Panes, .. House.Slabs, .. House.Rails, .. Furnishing.Solids,
        House.Walls.First(w => w.Holes.Any(h => h.Name == "front")).Box(-1, 1, 0, 2.8f)]);
    private readonly NavMesh _mesh = new(Body, Solids.Value, House.Ramps);
    // Rooms that are still locked are closed to it as well.
    private readonly Dictionary<Door, int> _locks = [];
    private readonly HashSet<Zone> _shut = [];

    /// <summary>Where it goes when nothing calls it, room by room.</summary>
    internal static readonly Vector3[] Haunts =
    [
        new(-3.6f, 0, -3), new(3.4f, 0, 3.6f), new(0, 0, 4.2f), new(0, House.Landing, -5), new(-4.3f, House.Upper, 4), new(4.3f, House.Upper, 2.6f), new(1.5f, House.Upper, 5.8f),
        new(-6.4f, 0, -2.2f), new(-11.8f, 0, -4.8f), new(-10.8f, 0, -.6f), new(-12.9f, 0, 2), new(-6.4f, 0, 3.2f), new(-10, 0, 5.9f),
        new(6.6f, 0, -2.6f), new(10.6f, 0, -5), new(11, 0, -2.4f), new(7, 0, 3.6f), new(12.6f, 0, 3.8f), new(9, 0, .2f),
        new(-6.6f, House.Upper, .4f), new(-12.8f, House.Upper, -4.2f), new(-8.4f, House.Upper, -3.4f), new(-6.4f, House.Upper, 4.6f), new(-11.4f, House.Upper, 4.3f),
        new(6.8f, House.Upper, 0), new(11.4f, House.Upper, -4), new(9.2f, House.Upper, -3.4f), new(6.4f, House.Upper, 4.4f), new(11.2f, House.Upper, 3.6f),
    ];

    public Mood Mood { get; private set; } = Mood.Rest;
    public int Since { get; private set; }
    public Vector3 Feet { get; private set; } = new(0, House.Upper, 5.8f);
    public Vector3 Before { get; private set; }
    /// <summary>The way out of what it stands on. It points down while it hangs from a ceiling.</summary>
    public Vector3 Up { get; private set; } = Vector3.UnitY;
    public Vector3 Ahead { get; private set; } = new(0, 0, 1);
    public Vector3 AheadBefore { get; private set; } = new(0, 0, 1);
    public Vector3 UpBefore { get; private set; } = Vector3.UnitY;
    public float Speed { get; private set; }
    /// <summary>How sure it is that somebody stands in the light, from 0 to 1.</summary>
    public float Doubt { get; private set; }
    /// <summary>Whether it knows where the player is at this moment.</summary>
    public bool Knows { get; private set; }
    public bool Awake { get; private set; }
    public int Ticks => game.Tick - Since;
    public Vector3 Head => Feet + Scale(Up, .75f) + Scale(Ahead, .45f);

    private NavPath? _path;
    private int _next, _planned, _looks, _seenAt, _sawAt = -999, _pressure, _calm, _heardAt, _closetSeen = -1, _breath;
    private Vector3 _goal, _last, _from, _to;
    private Door? _door;
    private Mood _after;
    private float _pace, _fury;
    private readonly Queue<Vector3> _spots = [];

    /// <summary>It gets faster with every key.</summary>
    private float Rage => .25f * game.Found;

    private void Turn(Mood mood)
    {
        (Mood, Since) = (mood, game.Tick);
        _path = null;
    }

    public void Lock(IEnumerable<Door> doors)
    {
        foreach (var door in doors)
        {
            if (door.Need < 0) continue;
            var box = door.Closed;
            _locks[door] = _mesh.AddObstacle(new(box.Center, box.HalfSize + new Vector3(.05f)));
            foreach (var zone in (Zone[])[door.Wall.Low, door.Wall.High])
                if (zone is not (Zone.Hall or Zone.Kitchen)) _shut.Add(zone);
        }
    }

    public void Unlock(Door door)
    {
        door.Need = -1;
        if (_locks.Remove(door, out int id)) _mesh.RemoveObstacle(id);
        _shut.Remove(door.Wall.Low);
        _shut.Remove(door.Wall.High);
    }

    internal IEnumerable<Vector3> Places => Haunts.Where(p => !_shut.Contains(House.At(p + new Vector3(0, .4f, 0))));

    public void Rest() => Remember();

    private void Remember() => (Before, AheadBefore, UpBefore) = (Feet, Ahead, Up);

    /// <summary>The door falls shut, and above the hall something moves.</summary>
    public void Wake()
    {
        Awake = true;
        Feet = new(1.2f, House.Roof, 2.6f);
        (Up, Ahead) = (-Vector3.UnitY, new(0, 0, -1));
        Remember();
        Turn(Mood.Prelude);
        game.Storm.Call(game.Tick + 190, 1);
    }

    /// <summary>For the checks in Art/rules.cs: stand on the floor somewhere, looking along a way.</summary>
    internal void Put(Vector3 feet, Vector3 ahead, Mood mood = Mood.Search)
    {
        Awake = true;
        (Feet, Up, Ahead, Speed, Doubt, Knows) = (Stand(feet), Vector3.UnitY, ahead, 0, 0, false);
        Remember();
        Turn(mood);
        _spots.Clear();
        (_goal, _planned) = (Feet, game.Tick + 100000);
    }

    /// <summary>After it has fed it goes back up under the roof.</summary>
    public void Retreat()
    {
        // As far from the front door as it gets.
        Feet = Places.OrderByDescending(p => Length(p - ProjectGame.Start) + Roll(3)).First();
        (Up, Ahead, Speed, Doubt, Knows) = (Vector3.UnitY, new(0, 0, 1), 0, 0, false);
        _pressure = 0;
        _calm = game.Tick + 1500;
        Remember();
        Turn(Mood.Roam);
        _goal = Feet;
    }

    // ---- Senses

    /// <summary>A sound arrives if the way through the open doors is short enough.</summary>
    public void Hear(Vector3 at, float carries, bool own)
    {
        if (Mood is Mood.Rest or Mood.Prelude or Mood.Kill or Mood.Pinned or Mood.Reel or Mood.Flee or Mood.Seize || carries <= 0) return;
        float straight = Length(at - Feet);
        if (straight > carries * 1.2f) return;
        var path = game.Acoustics.Trace(at + new Vector3(0, .3f, 0), Feet + new Vector3(0, .5f, 0));
        // Through a wall it hears only a third.
        float far = path.Transmission > .05f ? path.Distance / (.45f + .55f * path.Transmission) : straight * 3;
        float loud = 1 - far / carries;
        if (loud <= 0) return;
        _heardAt = game.Tick;
        // From afar it only knows about where it was.
        float vague = MathF.Min(2.2f, far * .16f) * (1 - loud);
        var guess = at + new Vector3(Roll(vague), 0, Roll(vague));
        if (Mood == Mood.Chase)
        {
            if (own || loud > .5f) { _last = at; if (own) _seenAt = game.Tick; }
            return;
        }
        if (own && loud > .72f && far < 3.2f && Mood != Mood.Hang) { Spot(at); return; }
        Doubt = MathF.Min(.95f, Doubt + .25f * loud);
        Go(guess, loud > .45f || carries > 8);
    }

    /// <summary>A flame goes out or comes back in front of it.</summary>
    public void Notice(Lamp lamp)
    {
        if (Mood is not (Mood.Roam or Mood.Search or Mood.Seek) || Length(lamp.Flame - Head) > 11 || !game.Sees(Head, lamp.Flame + new Vector3(0, .1f, 0))) return;
        Go(lamp.Plan.At, false);
    }

    /// <summary>The player closed a wardrobe. If it was close behind, it knows which.</summary>
    public void Vanish(int closet) => _closetSeen = Mood == Mood.Chase && game.Tick - _sawAt < 50 ? closet : -1;

    /// <summary>A key was taken from its place, and it feels that.</summary>
    public void Stir(int found)
    {
        _calm = Math.Min(_calm, game.Tick + 300);
        if (found < game.Keys.Length || Mood is Mood.Chase or Mood.Seize) return;
        // The last one makes it scream. It comes down to the hall.
        game.Say("shriek", "hunter", Feet, "far");
        _pressure = 0;
        if (Mood is not (Mood.Hang or Mood.Climb or Mood.Drop or Mood.Pinned or Mood.Reel)) Go(new(2.4f, 0, 1.2f), false);
    }

    /// <summary>Something thrown hits it. It staggers if the blow was hard.</summary>
    public bool Struck(Vector3 at, float speed)
    {
        if (speed < 4 || Mood is Mood.Rest or Mood.Prelude or Mood.Kill or Mood.Pinned or Mood.Reel || Length(at - (Feet + Scale(Up, .7f))) > .75f) return false;
        game.Say("struck", "hunter", at);
        if (Mood is Mood.Hang or Mood.Climb) { Fall(); return true; }
        Turn(Mood.Reel);
        _breath = 75;
        return true;
    }

    /// <summary>The chandelier comes down on it.</summary>
    public void Crushed(Vector3 at)
    {
        if (Length((Feet - at) with { Y = 0 }) > 1.7f || Feet.Y > 1.5f) return;
        Turn(Mood.Pinned);
        Speed = 0;
        Knows = false;
        game.Say("crushed", "hunter", Feet);
    }

    public void Dawn()
    {
        Turn(Mood.Flee);
        // It wanted to come through the door as well. The sun is faster.
        if (Length(Feet - game.Feet) > 7 || Feet.Y > 1) Feet = new(1.9f, 0, 3.4f);
        Up = Vector3.UnitY;
        Ahead = Normal((game.Feet - Feet) with { Y = 0 });
        Remember();
        game.Say("shriek", "hunter", Feet, "burn");
    }

    private float Roll(float size) => ((float)game.Dice.NextDouble() * 2 - 1) * size;
    private static Vector3 Normal(Vector3 v) => Length(v) is var l && l > 1e-5f ? Scale(v, 1 / l) : new(0, 0, 1);

    private void Look()
    {
        Knows = false;
        if (game.Phase != Phase.Play || Mood is Mood.Rest or Mood.Prelude or Mood.Reel or Mood.Pinned or Mood.Kill) return;
        var way = game.Eye - Head;
        float far = Length(way);
        bool hidden = game.Closet >= 0;
        bool clear = !hidden && far < 20 && (game.Sees(Head, game.Eye) || game.Sees(Head, game.Chest));
        float ahead = Dot(way, Ahead) / MathF.Max(far, .01f);
        // Skin feels light from everywhere, and best from ahead.
        float share = ahead > .35f ? 1 : ahead > -.3f ? .55f : .22f;
        float light = MathF.Max(0, game.Exposure - .09f);
        // Close by it needs no light: warmth, breath, a sleeve.
        float close = far < 1.1f ? 1 : far < 2.6f && ahead > .2f ? (2.6f - far) * (game.Crouched ? .25f : .8f) : 0;
        float gain = clear ? light * share * MathF.Max(.12f, 1.35f - far / 13) * 2.4f + close * 2 : 0;
        if (Mood == Mood.Chase)
        {
            Knows = clear && (light > .02f || far < 4.5f || ahead > .5f && far < 7);
            if (Knows) (_last, _seenAt, _sawAt) = (game.Feet, game.Tick, game.Tick);
            return;
        }
        if (Mood == Mood.Alert) return;
        float was = Doubt;
        Doubt = gain > 0 ? MathF.Min(1.1f, Doubt + gain * ProjectGame.Dt) : MathF.Max(0, Doubt - .09f * ProjectGame.Dt);
        if (was < .3f && Doubt >= .3f) game.Say("click", "hunter", Head);
        if (Doubt >= 1) { Spot(game.Feet); return; }
        if (gain > 0 && Doubt > .42f && Mood is Mood.Roam or Mood.Search && gain > 0 && Doubt > .42f) Go(game.Feet, false);
    }

    private void Spot(Vector3 at)
    {
        (_last, _seenAt, Doubt) = (at, game.Tick, 1);
        if (Mood is Mood.Hang or Mood.Climb) { Fall(); return; }
        if (Mood is Mood.Chase or Mood.Alert or Mood.Seize or Mood.Drop) return;
        Turn(Mood.Alert);
        _fury = 0;
        game.Say("shriek", "hunter", Head, "near");
    }

    private void Go(Vector3 at, bool hurry)
    {
        if (Mood is Mood.Chase or Mood.Alert or Mood.Seize or Mood.Drop or Mood.Climb or Mood.Batter) return;
        if (Mood == Mood.Hang) { if (hurry) Fall(); return; }
        if (!_mesh.Nearest(at, 3, out var goal)) return;
        if (Mood != Mood.Seek) game.Say("click", "hunter", Head);
        Turn(Mood.Seek);
        _goal = goal;
        _pace = hurry ? 3.1f + Rage : 1.9f + Rage * .5f;
    }

    // ---- One tick

    public void Step()
    {
        Remember();
        Look();
        switch (Mood)
        {
            case Mood.Prelude: Prelude(); break;
            case Mood.Roam: Roam(); break;
            case Mood.Seek:
                if (Ticks < 24) { Face(_goal, .1f); Slow(); break; }
                if (Walk(_goal, _pace) || Ticks > 1100) Rummage(Feet, 3);
                break;
            case Mood.Search: Search(); break;
            case Mood.Alert:
                Slow();
                Face(game.Closet >= 0 ? _last : game.Feet, .14f);
                if (Ticks > 52) { Turn(Mood.Chase); _seenAt = game.Tick; }
                break;
            case Mood.Chase: Chase(); break;
            case Mood.Seize: Seize(); break;
            case Mood.Kill: Slow(); Face(game.Feet, .2f); break;
            case Mood.Reel:
                Slow();
                if (Ticks > _breath) { Turn(Mood.Chase); _fury = 0; (_last, _seenAt) = (game.Feet, game.Tick - 40); }
                break;
            case Mood.Pinned:
                Speed = 0;
                if (Ticks % 95 == 60) game.Say("hiss", "hunter", Head);
                if (Ticks > 1500) { game.Say("shriek", "hunter", Head, "near"); Rummage(Feet, 4); }
                break;
            case Mood.Batter: Batter(); break;
            case Mood.Climb: Leap(); break;
            case Mood.Hang: Hang(); break;
            case Mood.Drop: Leap(); break;
            case Mood.Flee: Flee(); break;
        }
        // Flames shrink where it passes. It is a warning for whoever watches the lamps.
        foreach (var lamp in game.Lamps)
            if (lamp.Lit && Length(lamp.Flame - Feet) is var far && far < 4.5f) lamp.Fear = MathF.Max(lamp.Fear, .9f * (1 - far / 4.5f) * (.6f + .4f * SinCos(game.Tick * .7).Sin));
        if (Mood is Mood.Roam or Mood.Search or Mood.Hang && game.Tick % 173 == 0) game.Say("breath", "hunter", Head);
    }

    private void Prelude()
    {
        // Along the ceiling of the hall, over the head of whoever came in, and away over the gallery.
        if (Ticks < 175) { Speed = 0; return; }
        var way = new Vector3(-1.1f, House.Roof, -6.2f) - Feet;
        if (Length(way) > .2f && Ticks < 560) { Ahead = Normal(Lerp(Ahead, Normal(way), .06f)); Speed = MathF.Min(2.4f, Speed + .06f); Feet += Scale(Ahead, Speed * ProjectGame.Dt); return; }
        Feet = new(-2.6f, House.Landing, -5);
        Up = Vector3.UnitY;
        Ahead = new(0, 0, -1);
        Remember();
        Turn(Mood.Roam);
        _goal = Feet;
        _calm = game.Tick + 1200;
    }

    private void Roam()
    {
        _pressure = Length(game.Feet - Feet) < 7 ? _pressure + 1 : Math.Max(0, _pressure - 1);
        if (_path == null && Ticks % 40 == 1)
        {
            // It drifts toward the player and, after it has been close for long enough, away again.
            bool away = game.Tick < _calm || _pressure > 1500;
            if (away && _pressure > 1500) { _pressure = 700; _calm = game.Tick + 1300; }
            float best = float.PositiveInfinity;
            foreach (var place in Places)
            {
                float far = Length(place - game.Feet), score = (away ? -far : MathF.Abs(far - 5)) + Roll(5) + (Length(place - Feet) < 3 ? 20 : 0) + .25f * Length(place - Feet);
                if (score < best) (best, _goal) = (score, place);
            }
        }
        if (Ticks < 40) { Slow(); return; }
        if (!Walk(_goal, 1.35f + Rage * .6f)) return;
        // It listens for a while, or goes up and waits there.
        if (++_looks % 3 == 0 && Overhead() && game.Tick > _calm) { Rise(); return; }
        Rummage(Feet, 1);
    }

    /// <summary>Look at a few places around a point, the closest first.</summary>
    private void Rummage(Vector3 around, int count)
    {
        Turn(Mood.Search);
        _spots.Clear();
        var zone = House.At(around + new Vector3(0, .4f, 0));
        foreach (var place in Places.Where(p => MathF.Abs(p.Y - around.Y) < 3 && Length(p - around) > 1).OrderBy(p => Length(p - around) + (House.At(p + new Vector3(0, .4f, 0)) == zone ? 0 : 5) + Roll(1.5f)).Take(count - 1)) _spots.Enqueue(place);
        _goal = around;
        _planned = game.Tick + 50 + game.Dice.Next(60);
    }

    private void Search()
    {
        if (_closetSeen >= 0)
        {
            var closet = Furnishing.Closets[_closetSeen];
            if (game.Closet != _closetSeen) _closetSeen = -1;
            else if (Walk(Stand(closet.Inside + closet.Out * .95f), 2.6f)) { _closetSeen = -1; Reach(); }
            return;
        }
        if (game.Tick < _planned)
        {
            Slow();
            // The head jumps from side to side and the body follows.
            int k = Ticks / 45;
            var (s, c) = SinCos(k * 2.4 + 1);
            Face(Feet + new Vector3(s, 0, c), .05f);
            return;
        }
        if (!Walk(_goal, 1.7f + Rage * .6f)) return;
        // Whoever made it search from inside a wardrobe should keep still.
        for (int i = 0; i < Furnishing.Closets.Length; i++)
            if (game.Closet == i && Length(Furnishing.Closets[i].Inside - Feet) < 5 && Doubt > .55f && game.Dice.Next(3) == 0) { _closetSeen = i; return; }
        if (_spots.Count == 0) { Doubt *= .5f; Turn(Mood.Roam); return; }
        _goal = _spots.Dequeue();
        _planned = game.Tick + 40 + game.Dice.Next(70);
    }

    private Vector3 Stand(Vector3 at) => _mesh.Nearest(at, 3, out var on) ? on : at;

    private void Chase()
    {
        int lost = game.Tick - _seenAt;
        if (game.Closet >= 0 && _closetSeen < 0 && game.Tick - _sawAt < 20) _closetSeen = game.Closet;
        if (_closetSeen >= 0 && game.Closet == _closetSeen)
        {
            var closet = Furnishing.Closets[_closetSeen];
            if (Walk(Stand(closet.Inside + closet.Out * .95f), 3.5f)) { _closetSeen = -1; Reach(); }
            return;
        }
        _closetSeen = -1;
        // For a moment it still guesses where the steps went.
        if (lost < 40) _last = game.Feet;
        var way = game.Feet - Feet;
        if (game.Closet < 0 && Length(way) < 1.75f && MathF.Abs(way.Y) < 1.1f && game.Sees(Head, game.Chest)) { Reach(); return; }
        // Fury grows for as long as it feels its prey. A person outruns it for a few seconds, and a door buys the next few.
        _fury = lost < 40 ? MathF.Min(1, _fury + ProjectGame.Dt / 9) : MathF.Max(0, _fury - ProjectGame.Dt / 4);
        bool there = Walk(Stand(_last), 3.7f + 1.3f * _fury + .5f * Rage);
        if (Ticks % 150 == 149) game.Say("snarl", "hunter", Head);
        if (there && lost > 40 || lost > 420) { game.Say("hiss", "hunter", Head); Rummage(Feet, 4); Doubt = .8f; }
    }

    /// <summary>The arms go wide. There is a moment to do something about it.</summary>
    private void Reach()
    {
        Turn(Mood.Seize);
        game.Say("lunge", "hunter", Head);
    }

    private void Seize()
    {
        var way = game.Feet - Feet;
        Face(game.Feet, .2f);
        if (Ticks < 22) { Slide(Scale(Ahead, Ticks < 10 ? .4f : 3.4f)); return; }
        Slow();
        if (Ticks == 22)
        {
            if (game.Closet < 0 && (Length(way) > 1.9f || !game.Sees(Head, game.Chest))) { Turn(Mood.Chase); return; }
            if (game.Closet < 0 && game.Defend(Head)) { Turn(Mood.Reel); _breath = 260; return; }
            if (game.Closet < 0 && game.Wound(Feet)) { Turn(Mood.Reel); _breath = 150; return; }
            Turn(Mood.Kill);
            game.Catch();
        }
    }

    private void Batter()
    {
        Slow();
        if (_door is not { } door) { Turn(_after); return; }
        Face(door.Middle, .2f);
        if (!door.Bolted && !door.Broken)
        {
            // It pushes the door open. The hinges tell.
            if (Ticks == 12) game.Push(door, true, _after == Mood.Chase ? .09f : .02f, false);
            if (door.Blocks && Ticks < 160) return;
            Turn(_after);
            return;
        }
        if (door.Broken) { if (Ticks > 14) Turn(_after); return; }
        // Not every noise is worth a door.
        if (_after is Mood.Roam or Mood.Search && Ticks > 90)
        {
            game.Say("scratch", door.Name, door.Middle);
            Turn(Mood.Roam);
            return;
        }
        if (Ticks % 68 == 40) { game.Batter(door, Feet); if (door.Broken) Since = game.Tick; }
    }

    // ---- The ceiling

    private bool Overhead()
    {
        var zone = House.At(Feet + new Vector3(0, .4f, 0));
        return zone is not (Zone.Hall or Zone.Outside);
    }

    private void Rise()
    {
        Turn(Mood.Climb);
        (_from, _to) = (Feet, Feet with { Y = Feet.Y > 4 ? House.Attic : House.Ceiling });
        game.Say("climb", "hunter", Feet);
    }

    private void Fall()
    {
        var floor = Stand(Feet with { Y = Feet.Y - 3.4f });
        Turn(Mood.Drop);
        (_from, _to) = (Feet, floor);
        game.Say("shriek", "hunter", Head, "near");
    }

    private void Leap()
    {
        bool up = Mood == Mood.Climb;
        float t = MathF.Min(1, Ticks / (up ? 34f : 24f)), e = up ? t * (2 - t) : t * t;
        Feet = Lerp(_from, _to, e);
        var side = Normal(new Vector3(Ahead.Z, 0, -Ahead.X));
        // It turns over in the air.
        var (s, c) = SinCos(Math.PI * (up ? Smooth(t) : 1 - Smooth(MathF.Min(1, t * 1.25f))));
        Up = new Vector3(side.X * s, c, side.Z * s);
        Speed = 0;
        if (t < 1) return;
        Up = up ? -Vector3.UnitY : Vector3.UnitY;
        game.Say("land", "hunter", Feet, up ? "soft" : "hard");
        if (up) { Turn(Mood.Hang); _goal = Feet; _planned = game.Tick + 900 + game.Dice.Next(500); return; }
        Turn(Doubt >= .9f ? Mood.Chase : Mood.Search);
        (_seenAt, _planned) = (game.Tick, game.Tick + 40);
        _goal = Feet;
    }

    private static float Smooth(float t) => t * t * (3 - 2 * t);

    /// <summary>It hangs over a room and creeps to and fro without a sound.</summary>
    private void Hang()
    {
        var way = (_goal - Feet) with { Y = 0 };
        if (Length(way) < .15f)
        {
            Speed *= .8f;
            if (Ticks % 160 == 0)
            {
                var (_, _, min, max) = House.Rooms.First(r => r.Zone == House.At(Feet - new Vector3(0, .5f, 0)));
                _goal = new(Math.Clamp(Feet.X + Roll(4), min.X + 1, max.X - 1), Feet.Y, Math.Clamp(Feet.Z + Roll(3), min.Z + 1, max.Z - 1));
            }
        }
        else
        {
            Ahead = Normal(Lerp(Ahead, Normal(way), .07f));
            Speed = MathF.Min(.7f, Speed + .02f);
            Feet += Scale(Normal(way), Speed * ProjectGame.Dt);
        }
        // Right under it nobody is safe who stands or walks.
        var below = (game.Feet - Feet) with { Y = 0 };
        if (game.Closet < 0 && Length(below) < 1.5f && MathF.Abs(game.Feet.Y - Feet.Y) < 4 && (!game.Crouched || game.Exposure > .25f)) Spot(game.Feet);
        if (game.Tick > _planned) Fall2();
    }

    private void Fall2()
    {
        Turn(Mood.Drop);
        (_from, _to) = (Feet, Stand(Feet with { Y = Feet.Y - 3.4f }));
        Doubt = 0;
    }

    private void Flee()
    {
        Up = Vector3.UnitY;
        if (Ticks < 60) { Slow(); Face(new(0, 0, 7), .1f); return; }
        Walk(Ticks < 400 ? new(-3.9f, 0, -5.2f) : Feet, 4.2f);
    }

    // ---- Legs

    /// <summary>Go to a place, through doors if there are any on the way. Returns whether it is there.</summary>
    private bool Walk(Vector3 to, float speed)
    {
        if (_path == null || _path.Points.Count > 0 && Length(_path.Points[^1] - to) > .5f && game.Tick >= _planTick || game.Tick >= _planTick + 45)
        {
            _path = _mesh.FindPath(Feet, to);
            _next = 1;
            _planTick = game.Tick + 6;
        }
        if (_path == null || _path.Points.Count < 2) { Slow(); return true; }
        while (_next < _path.Points.Count - 1 && (Length((_path.Points[_next] - Feet) with { Y = 0 }) < .04f || _mesh.Walkable(Feet, _path.Points[_next + 1]))) _next++;
        var way = (_path.Points[_next] - Feet) with { Y = 0 };
        float far = Length(way), rest = far;
        for (int i = _next + 1; i < _path.Points.Count; i++) rest += Length(_path.Points[i] - _path.Points[i - 1]);
        if (rest < .3f) { Slow(); _path = null; return true; }
        way = Normal(way);
        // A closed door stops it for as long as it takes.
        foreach (var door in game.Doors)
        {
            if (!door.Blocks || door.Front) continue;
            var middle = door.Middle - Feet;
            if (MathF.Abs(door.Hole.Bottom - Feet.Y) > .8f || Length(middle with { Y = 0 }) > 1.15f || Dot(Normal(middle with { Y = 0 }), way) < .3f) continue;
            if (House.Ray(Feet + new Vector3(0, .6f, 0), Scale(way, 1.4f), door.Closed.Min, door.Closed.Max) > 1) continue;
            _after = Mood;
            _door = door;
            _fury *= .4f;
            Turn(Mood.Batter);
            return false;
        }
        Ahead = Normal(Lerp(Ahead, way, speed > 3 ? .2f : .1f));
        float straight = MathF.Max(.15f, Dot(Ahead, way));
        speed = MathF.Min(speed * straight, .5f + rest * 3);
        Speed += Math.Clamp(speed - Speed, -.35f, .14f);
        // Not past the corner in one tick.
        Slide(Scale(way, MathF.Min(Speed, far / ProjectGame.Dt)));
        return false;
    }
    private int _planTick;

    private void Slide(Vector3 velocity)
    {
        var now = _mesh.Slide(Feet, new(velocity.X * ProjectGame.Dt, velocity.Z * ProjectGame.Dt));
        Feet = now;
        // Claws on boards. They are soft while it searches and loud when it runs.
        float last = _stride;
        _stride += Length(velocity) * ProjectGame.Dt / (Speed > 3 ? 1.1f : .6f);
        if ((int)_stride != (int)last) game.Say(Speed > 3 ? "gallop" : "claw", "hunter", Feet);
    }
    private float _stride;

    private void Slow()
    {
        Speed *= .82f;
        if (Speed > .05f && Up.Y > .9f) Slide(Scale(Ahead, Speed));
    }

    private void Face(Vector3 to, float rate)
    {
        var way = (to - Feet) with { Y = 0 };
        if (Length(way) > .1f) Ahead = Normal(Lerp(Ahead, Normal(way), rate) + new Vector3(Ahead.Z, 0, -Ahead.X) * .001f);
    }

    public JsonObject State => new()
    {
        ["mood"] = Mood.ToString().ToLowerInvariant(), ["at"] = new JsonArray(Math.Round(Feet.X, 2), Math.Round(Feet.Y, 2), Math.Round(Feet.Z, 2)), ["room"] = House.Title(House.At(Feet + Scale(Up, .4f))),
        ["speed"] = Math.Round(Speed, 2), ["doubt"] = Math.Round(Doubt, 2), ["knows"] = Knows
    };
}
