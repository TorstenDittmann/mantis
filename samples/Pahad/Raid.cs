using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Something that went off, for the picture and the sound.</summary>
internal enum Bang { Blast, Skyburst, Crack, Collapse, Thud }
internal readonly record struct Burst(ulong Id, int Tick, Bang Bang, Vector3 At, Vector3 Normal, float Size);

/// <summary>
/// The bad dream behind the word "fps": the same village, seen by somebody with a festival rocket on the shoulder. It
/// works on copies, so nothing of it is left when the dreamer wakes up.
/// </summary>
internal sealed class Raid
{
    private const float Dt = 1 / 60f, Radius = .34f, Tall = 1.45f, Eyes = 1.36f, Gravity = 13, Shell = 31;
    internal const float Lens = 66 * PI / 180;
    private const int MostLoose = 230;

    public sealed class Rocket
    {
        public required int Id { get; init; }
        public required int Born { get; init; }
        public Vector3 At, Last, Velocity;
    }

    private readonly Random _random;
    private readonly RigidWorld _world = new() { Substeps = 3, LinearDamping = .05f, AngularDamping = .4f };
    private readonly Action<GameEvent> _emit;
    private readonly List<Wreck> _wrecks = [];
    private readonly List<Rocket> _rockets = [];
    private readonly List<Burst> _bursts = [];
    private readonly Queue<(Wreck Wreck, int Bit)> _loose = [];
    private readonly List<(Wreck Wreck, int Bit)> _moving = [];
    private readonly int _began;
    private int _tick, _ready, _crackReady, _next, _thud, _yelp;
    private ulong _burst;
    private Vector3 _feet, _lastFeet, _velocity, _push;
    private float _yaw, _pitch, _lastYaw, _lastPitch, _kick, _lastKick, _shake, _lastShake, _step, _lastStep, _bob, _lastBob;
    private bool _grounded = true;
    private Vector2 _noise;

    public List<Piece> Pieces { get; }
    public List<Villager> People { get; } = [];
    public IReadOnlyList<Wreck> Wrecks => _wrecks;
    public IReadOnlyList<Rocket> Rockets => _rockets;
    public IReadOnlyList<Burst> Bursts => _bursts;
    /// <summary>Where the sounds of the latest tick come from.</summary>
    public Dictionary<string, Vector3> Heard { get; } = [];
    public bool Paused { get; private set; }
    public int PausedAt { get; private set; }
    public int Began => _began;
    public int Shots { get; private set; }
    public int LastShot { get; private set; } = -9999;
    public int LastHit { get; private set; } = -9999;
    public int LastDown { get; private set; } = -9999;
    public int Buildings { get; }
    public int Down { get; private set; }
    public int Changes { get; private set; }
    public CameraPose From { get; }
    public Vector3 Feet => _feet;
    public float Yaw => _yaw;
    public float Pitch => _pitch;
    public float Kick(float blend) => float.Lerp(_lastKick, _kick, blend);
    public float Step(float blend) => float.Lerp(_lastStep, _step, blend);
    public float Bob(float blend) => float.Lerp(_lastBob, _bob, blend);

    public Raid(int tick, List<Piece> pieces, IEnumerable<Villager> people, CameraPose from, Action<GameEvent> emit)
    {
        (_began, _tick, Pieces, From, _emit) = (tick, tick, pieces, from, emit);
        _random = new(tick * 31 + pieces.Count);
        _world.AddTerrain(new Terrain((x, z) => Hill.Height(x, z), .5f, maxSlope: 4), .8f);
        foreach (var p in pieces) _wrecks.Add(Wreck.Of(p, 0, new(p.At.X, p.Floor, p.At.Y), p.Angle));
        var heart = Hill.On(Hill.Heart);
        _wrecks.Add(Wreck.Of(null, 0, heart + new Vector3(0, .8f, 0), 0));
        _wrecks.Add(Wreck.Of(null, 1, heart, 0));
        _wrecks.Add(Wreck.Of(null, 2, Roads.Deck, 0));
        Buildings = _wrecks.Count(w => w.Building);
        foreach (var who in people)
        {
            var here = who.At == default ? who.Home.Door : who.At;
            People.Add(new() { Home = who.Home, Seed = who.Seed, At = here, Last = here, Facing = who.Facing, LastFacing = who.Facing });
        }
        foreach (var p in pieces.Where(p => People.All(who => who.Home != p)))
            for (int i = 0; i < p.People && People.Count < 34; i++)
            {
                float a = _random.NextSingle() * Tau;
                var at = p.Door + new Vector2(Sin(a), Cos(a)) * (.4f + _random.NextSingle() * 1.4f);
                People.Add(new() { Home = p, Seed = p.Id * 7 + i * 3, At = at, Last = at, Facing = a, LastFacing = a });
            }
        Spawn();
    }

    // In front of a building near the old tree, looking at it.
    private void Spawn()
    {
        var (at, look, high) = (Roads.Seat + new Vector2(0, 1.5f), Hill.Heart, Hill.Height(Hill.Heart) + 1.5f);
        foreach (var p in Pieces.Where(p => p.Kind is Kind.House or Kind.Pagoda or Kind.Stall).OrderBy(p => Vector2.Distance(p.At, Hill.Heart)))
        {
            bool found = false;
            foreach (float turn in (ReadOnlySpan<float>)[0, .5f, -.5f, 1, -1])
            {
                float a = p.Angle + turn;
                var here = p.At + new Vector2(Sin(a), Cos(a)) * (Rules.Reach(p.Kind) + 7);
                if (Hill.Inside(Hill.Lands, here) < 3 || Hill.ToStream(here.X, here.Y) < 3.5f || Vector2.Distance(here, Hill.Heart) < 5.5f || Hill.Normal(here.X, here.Y).Y < .9f
                    || Abs(Hill.Height(here) - p.Floor) > 2.4f || Pieces.Any(q => Vector2.Distance(q.At, here) < Rules.Reach(q.Kind) + 1)) continue;
                (at, look, high, found) = (here, p.At, p.Floor + 1.7f, true);
                break;
            }
            if (found) break;
        }
        var way = look - at;
        _feet = _lastFeet = new(at.X, Roads.Foot(at), at.Y);
        _yaw = _lastYaw = Atan2(way.X, -way.Y);
        _pitch = _lastPitch = Atan2(high - _feet.Y - Eyes, way.Length());
        _noise = at;
    }

    private static Vector3 Way(float yaw, float pitch) => new(Sin(yaw) * Cos(pitch), Sin(pitch), -Cos(yaw) * Cos(pitch));

    public CameraPose Pose(float blend)
    {
        var feet = Vector3.Lerp(_lastFeet, _feet, blend);
        float yaw = float.Lerp(_lastYaw, _yaw, blend), pitch = float.Lerp(_lastPitch, _pitch, blend), kick = Kick(blend), shake = float.Lerp(_lastShake, _shake, blend), bob = Bob(blend), step = Step(blend);
        float t = (_tick - 1 + blend) * .9f;
        var eye = feet + new Vector3(0, Eyes + .035f * bob * Abs(Sin(step)) + shake * .05f * Sin(t * 2.3f), 0);
        var ahead = Way(yaw + shake * .018f * Sin(t * 1.7f), pitch + kick * .035f + shake * .022f * Sin(t * 2.9f + 1));
        var pose = new CameraPose(eye, eye + ahead, Lens, shake * .012f * Sin(t * 1.3f + 2));
        // Fall from the sky into the village.
        float down = Math.Clamp((_tick - 1 + blend - _began) / 46, 0, 1);
        return down >= 1 ? pose : CameraPose.Lerp(From with { Target = From.Eye + Vector3.Normalize(From.Target - From.Eye) }, pose, down * down * (3 - 2 * down));
    }

    private void Tell(string kind, Vector3 at)
    {
        string id = $"{kind}-{_next++}";
        Heard[id] = at;
        _emit(new(kind, id));
    }

    /// <summary>One tick. Returns true when the dreamer wants to wake up.</summary>
    public bool Step(PlayerCommand input, int tick)
    {
        _tick = tick;
        Heard.Clear();
        (_lastFeet, _lastYaw, _lastPitch, _lastKick, _lastShake, _lastStep, _lastBob) = (_feet, _yaw, _pitch, _kick, _shake, _step, _bob);
        if ((input.Pressed & PlayerButtons.Pause) != 0)
        {
            // A browser may tell of one key twice.
            if (Paused && tick - PausedAt > 12) return true;
            if (!Paused) (Paused, PausedAt) = (true, tick);
        }
        else if (Paused && (input.Pressed & PlayerButtons.Fire) != 0)
        {
            Paused = false;
            _ready = _crackReady = tick + 14;
        }
        if (Paused)
        {
            foreach (var who in People) who.Remember();
            foreach (var rocket in _rockets) rocket.Last = rocket.At;
            foreach (var (wreck, bit) in _moving) (wreck.Bits[bit].LastAt, wreck.Bits[bit].LastTurn) = (wreck.Bits[bit].At, wreck.Bits[bit].Turn);
            return false;
        }
        if (!input.AbsoluteLook)
        {
            _yaw += (float)input.LookX;
            _pitch = Math.Clamp(_pitch + (float)input.LookY, -1.5f, 1.5f);
        }
        _kick *= .86f;
        _shake *= .92f;
        Walk(input);
        Shoot(input);
        Fly();
        Fall();
        Settle();
        Scatter();
        _bursts.RemoveAll(b => tick - b.Tick > 600);
        return false;
    }

    // Boxes that can be bumped into or stood on, in the frame of the building or of the world.
    private void Walk(PlayerCommand input)
    {
        bool sprint = (input.Held & PlayerButtons.Sprint) != 0, wet = Hill.ToStream(_feet.X, _feet.Z) < 1.7f && _feet.Y < Hill.Height(_feet.X, _feet.Z) + .2f;
        Vector2 stick = new((float)input.MoveX, (float)input.MoveY);
        if (stick.LengthSquared() > 1) stick = Vector2.Normalize(stick);
        var way = new Vector2(Cos(_yaw), Sin(_yaw)) * stick.X + new Vector2(Sin(_yaw), -Cos(_yaw)) * stick.Y;
        var want = way * (sprint ? 7.6f : 4.6f) * (wet ? .55f : 1);
        var flat = new Vector2(_velocity.X, _velocity.Z);
        flat += (want - flat) * (_grounded ? .2f : .05f);
        if ((input.Pressed & PlayerButtons.Jump) != 0 && _grounded) (_velocity.Y, _grounded) = (5.4f, false);
        _velocity.Y -= Gravity * Dt;
        _velocity = new(flat.X + _push.X, _velocity.Y + _push.Y, flat.Y + _push.Z);
        if (_push.Y > 1) _grounded = false;
        _push = default;

        Vector2 at = new(_feet.X + _velocity.X * Dt, _feet.Z + _velocity.Z * Dt);
        float feet = _feet.Y, floor = Hill.Height(at);
        foreach (var wreck in _wrecks)
        {
            if (Vector2.Distance(at, new(wreck.Middle.X, wreck.Middle.Z)) > wreck.Radius + 6) continue;
            var local = Vector3.Transform(new(at.X, feet, at.Y), wreck.Back);
            bool moved = false;
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                var c = wreck.Rubble.Chunks[i];
                if (c.Leaves || wreck.Bits[i].Hold != Hold.Stands) continue;
                var gap = Vector3.Abs(local - c.Center) - c.Half;
                if (gap.X > Radius || gap.Z > Radius) continue;
                Bump(ref local, c.Center, c.Half, local.Y, wreck.Foot.Y, ref floor, ref moved);
            }
            if (moved)
            {
                var back = Vector3.Transform(local, wreck.Stand);
                at = new(back.X, back.Z);
            }
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                var c = wreck.Rubble.Chunks[i];
                var bit = wreck.Bits[i];
                if (c.Leaves || bit.Hold != Hold.Rests) continue;
                var half = Spread(c.Half * .72f, bit.Turn);
                var world = new Vector3(at.X, feet, at.Y);
                var gap = Vector3.Abs(world - bit.At) - half;
                if (gap.X > Radius || gap.Z > Radius) continue;
                bool pushed = false;
                Bump(ref world, bit.At, half, feet, 0, ref floor, ref pushed);
                if (pushed) at = new(world.X, world.Z);
            }
        }
        // The mist is the end of the dream.
        float inside = Hill.Inside(Hill.Lands, at);
        if (inside < 1.2f)
        {
            Vector2 slope = new(Hill.Inside(Hill.Lands, at + new Vector2(.1f, 0)) - inside, Hill.Inside(Hill.Lands, at + new Vector2(0, .1f)) - inside);
            if (slope.LengthSquared() > 1e-8f) at += Vector2.Normalize(slope) * (1.2f - inside);
        }
        floor = Max(floor, Hill.Height(at));
        float y = feet + _velocity.Y * Dt;
        if (y <= floor || _grounded && y - floor < .32f && _velocity.Y <= 0)
        {
            if (!_grounded && _velocity.Y < -4) Tell("step", new(at.X, floor, at.Y));
            // Steps are climbed in a few ticks instead of one.
            y = _grounded ? Max(feet + (floor - feet) * .45f, floor - .5f) : Max(floor - .3f, Min(floor, y + .3f));
            (_velocity.Y, _grounded) = (0, true);
        }
        else if (y - floor > .32f) _grounded = false;
        var gone = new Vector2(at.X - _feet.X, at.Y - _feet.Z);
        _velocity = new(Math.Clamp(gone.X / Dt, -14, 14), _velocity.Y, Math.Clamp(gone.Y / Dt, -14, 14));
        _feet = new(at.X, y, at.Y);
        float pace = gone.Length(), before = _step;
        if (_grounded) _step += pace * 1.75f;
        _bob += ((_grounded ? Min(1, pace / .07f) : 0) - _bob) * .15f;
        if (_grounded && Floor(before / PI) != Floor(_step / PI)) Tell(wet ? "wade" : "step", _feet);
    }

    private static void Bump(ref Vector3 at, Vector3 center, Vector3 half, float feet, float lift, ref float floor, ref bool moved)
    {
        if (center.Y - half.Y > feet + Tall || center.Y + half.Y < feet - .6f) return;
        var gap = Vector3.Abs(at - center) - half;
        if (gap.X > Radius || gap.Z > Radius) return;
        if (center.Y + half.Y < feet + .52f)
        {
            if (gap.X < .1f && gap.Z < .1f) floor = Max(floor, center.Y + half.Y + lift);
            return;
        }
        if (gap.X > gap.Z) at.X = center.X + CopySign(half.X + Radius, at.X - center.X);
        else at.Z = center.Z + CopySign(half.Z + Radius, at.Z - center.Z);
        moved = true;
    }

    /// <summary>Half the size of the upright box around a turned one.</summary>
    private static Vector3 Spread(Vector3 half, Quaternion turn) =>
        Vector3.Abs(Vector3.Transform(new(half.X, 0, 0), turn)) + Vector3.Abs(Vector3.Transform(new(0, half.Y, 0), turn)) + Vector3.Abs(Vector3.Transform(new(0, 0, half.Z), turn));

    private void Shoot(PlayerCommand input)
    {
        if (_tick - _began < 30) return;
        var eye = _feet + new Vector3(0, Eyes, 0);
        var ahead = Way(_yaw, _pitch);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        if ((input.Held & PlayerButtons.Fire) != 0 && _tick >= _ready)
        {
            _ready = _tick + 34;
            _crackReady = Math.Max(_crackReady, _tick + 12);
            // It leaves the tube beside the eye and meets the middle of the view farther out.
            var goal = eye + ahead * (Hit(eye, eye + ahead * 60, out float part, out _) ? Max(60 * part, 3) : 60);
            var mouth = eye + ahead * .55f + right * .2f - Vector3.UnitY * .12f;
            _rockets.Add(new() { Id = Shots, Born = _tick, At = mouth, Last = mouth, Velocity = Vector3.Normalize(goal - mouth) * Shell });
            Shots++;
            LastShot = _tick;
            _kick = 1;
            _shake = Max(_shake, .35f);
            Tell("launch", mouth);
            Alarm(new(_feet.X, _feet.Z), 12, 200);
        }
        else if ((input.Held & PlayerButtons.Aim) != 0 && _tick >= _crackReady)
        {
            _crackReady = _tick + 6;
            _kick = Max(_kick, .32f);
            LastShot = _tick;
            var way = Vector3.Normalize(ahead + new Vector3(_random.NextSingle() - .5f, _random.NextSingle() - .5f, _random.NextSingle() - .5f) * .035f);
            Tell("crack", eye + ahead);
            if (!Hit(eye, eye + way * 90, out float part, out var normal, out var wreck, out int bit)) return;
            var at = eye + way * 90 * part;
            _bursts.Add(new(++_burst, _tick, Bang.Crack, at, normal, 1));
            Alarm(new(at.X, at.Z), 7, 160);
            Nudge(at, 1.1f, 2.4f);
            if (wreck == null || wreck.Rubble.Chunks[bit].Leaves || Wreck.Firm(wreck.Rubble.Chunks[bit])) return;
            LastHit = _tick;
            if (++wreck.Bits[bit].Hits >= 2)
            {
                Loosen(wreck, bit, way * 2.5f + normal * 2.5f + new Vector3(0, 1.5f, 0));
                Check(wreck);
            }
        }
    }

    private bool Hit(Vector3 from, Vector3 to, out float part, out Vector3 normal) => Hit(from, to, out part, out normal, out _, out _);

    /// <summary>The first thing on the way: the ground, or a chunk that still stands or lies somewhere.</summary>
    private bool Hit(Vector3 from, Vector3 to, out float part, out Vector3 normal, out Wreck? wreck, out int bit)
    {
        (part, normal, wreck, bit) = (1, Vector3.UnitY, null, -1);
        var way = to - from;
        float length = way.Length();
        bool hit = false;
        int steps = Math.Max(1, (int)(length / .4f));
        for (int i = 1; i <= steps; i++)
        {
            var p = from + way * i / steps;
            if (Abs(p.X) > Hill.Half || Abs(p.Z) > Hill.Half) break;
            if (p.Y > Hill.Height(p.X, p.Z)) continue;
            (part, normal, hit) = ((i - .5f) / steps, Hill.Normal(p.X, p.Z), true);
            break;
        }
        foreach (var w in _wrecks)
        {
            float along = Math.Clamp(Vector3.Dot(w.Middle - from, way) / (length * length), 0, 1);
            if (Vector3.Distance(from + way * along, w.Middle) > w.Radius) continue;
            Vector3 a = Vector3.Transform(from, w.Back), b = Vector3.TransformNormal(way, w.Back);
            for (int i = 0; i < w.Bits.Length; i++)
            {
                if (w.Bits[i].Hold != Hold.Stands || !Slab(a, b, w.Rubble.Chunks[i], out float t, out var n) || t >= part) continue;
                (part, normal, wreck, bit, hit) = (t, Vector3.TransformNormal(n, w.Stand), w, i, true);
            }
        }
        return hit;
    }

    private static bool Slab(Vector3 from, Vector3 way, Chunk c, out float t, out Vector3 normal)
    {
        // A crown is full of gaps, so only its inner part stops a rocket.
        var half = c.Leaves ? c.Half * .55f : c.Half;
        (t, normal) = (0, default);
        float end = 1;
        for (int axis = 0; axis < 3; axis++)
        {
            float o = from[axis] - c.Center[axis], d = way[axis], h = half[axis];
            if (Abs(d) < 1e-6f)
            {
                if (Abs(o) > h) return false;
                continue;
            }
            float near = (-Sign(d) * h - o) / d, far = (Sign(d) * h - o) / d;
            if (near > t)
            {
                t = near;
                normal = default;
                normal[axis] = -Sign(d);
            }
            end = Min(end, far);
            if (t > end) return false;
        }
        return t > 0;
    }

    private void Fly()
    {
        for (int i = _rockets.Count - 1; i >= 0; i--)
        {
            var rocket = _rockets[i];
            rocket.Last = rocket.At;
            rocket.Velocity.Y -= 1.6f * Dt;
            var to = rocket.At + rocket.Velocity * Dt;
            if (Hit(rocket.At, to, out float part, out var normal))
            {
                Blast(Vector3.Lerp(rocket.At, to, part) + normal * .12f, normal);
                _rockets.RemoveAt(i);
                continue;
            }
            rocket.At = to;
            if (_tick - rocket.Born < 96) continue;
            _bursts.Add(new(++_burst, _tick, Bang.Skyburst, to, Vector3.UnitY, 1));
            Tell("skyburst", to);
            _rockets.RemoveAt(i);
        }
    }

    private void Blast(Vector3 at, Vector3 normal)
    {
        const float reach = 2.7f;
        _bursts.Add(new(++_burst, _tick, Bang.Blast, at, normal, 1));
        Tell("blast", at);
        float far = Vector3.Distance(at, _feet + new Vector3(0, 1, 0));
        _shake = Max(_shake, 1.7f / (1 + far * far * .012f));
        // A brave jump over a rocket goes higher.
        if (far < 4) _push += Vector3.Normalize(_feet + new Vector3(0, 1.4f, 0) - at) * (4 - far) * 3.2f;
        bool any = false;
        foreach (var wreck in _wrecks)
        {
            if (Vector3.Distance(at, wreck.Middle) > wreck.Radius + reach) continue;
            var local = Vector3.Transform(at, wreck.Back);
            bool hurt = false;
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                var c = wreck.Rubble.Chunks[i];
                if (wreck.Bits[i].Hold != Hold.Stands || Wreck.Firm(c)) continue;
                var gap = Vector3.Max(Vector3.Abs(local - c.Center) - c.Half, Vector3.Zero);
                float d = gap.Length();
                if (d > reach * (.42f + .4f * _random.NextSingle())) continue;
                var middle = Vector3.Transform(c.Center, wreck.Stand);
                var away = middle - at;
                away = away.LengthSquared() > .01f ? Vector3.Normalize(away) : normal;
                Loosen(wreck, i, away * (8.5f * (1 - d / reach) + 1.5f) + normal * 2 + new Vector3(Swing(2), 2.5f + Swing(1.5f), Swing(2)));
                hurt = any = true;
            }
            if (hurt) Check(wreck);
        }
        if (any) LastHit = _tick;
        Nudge(at, 4.2f, 9);
        foreach (var who in People)
        {
            var gap = who.At - new Vector2(at.X, at.Z);
            float d = gap.Length();
            if (d > 3.4f || who.Up > 0 || Abs(Roads.Foot(who.At) - at.Y) > 3) continue;
            // Up in the air, over, and down on running feet.
            who.Thrown = (d > .1f ? gap / d : Vector2.UnitX) * .05f;
            who.Rise = .13f + .03f * (3.4f - d);
        }
        Alarm(new(at.X, at.Z), 26, 520);
    }

    private float Swing(float size) => (_random.NextSingle() * 2 - 1) * size;

    /// <summary>Push whatever is loose already.</summary>
    private void Nudge(Vector3 at, float reach, float speed)
    {
        foreach (var wreck in _wrecks)
        {
            bool woke = false;
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                var bit = wreck.Bits[i];
                if (bit.Hold is not (Hold.Loose or Hold.Rests)) continue;
                var away = bit.At - at;
                float d = away.Length();
                if (d > reach) continue;
                if (bit.Hold == Hold.Rests)
                {
                    bit.Hold = Hold.Loose;
                    _moving.Add((wreck, i));
                    woke = true;
                }
                var state = _world[bit.Body];
                var push = (d > .05f ? away / d : Vector3.UnitY) * speed * (1 - d / reach) + new Vector3(0, speed * .3f * (1 - d / reach), 0);
                _world.SetVelocity(bit.Body, state.Velocity + push, state.AngularVelocity + new Vector3(Swing(5), Swing(5), Swing(5)));
            }
            if (woke) Change(wreck);
        }
    }

    private void Change(Wreck wreck)
    {
        wreck.Version++;
        Changes++;
    }

    private void Loosen(Wreck wreck, int index, Vector3 velocity)
    {
        var bit = wreck.Bits[index];
        if (bit.Hold != Hold.Stands) return;
        var c = wreck.Rubble.Chunks[index];
        // Smaller than it looks, because bricks that were neighbors start out inside each other's boxes.
        var half = Vector3.Max(c.Half * (c.Leaves ? .5f : .74f), new(.07f));
        (bit.At, bit.Turn) = (Vector3.Transform(c.Center, wreck.Stand), wreck.Turn);
        float ground = Hill.Height(bit.At.X, bit.At.Z) + half.Y + .02f;
        if (bit.At.Y < ground) bit.At.Y = ground;
        (bit.LastAt, bit.LastTurn, bit.Hold, bit.Since) = (bit.At, bit.Turn, Hold.Loose, _tick);
        bit.Body = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(half, density: c.Leaves ? .12f : 1)], bit.At, bit.Turn, friction: .75f, restitution: .08f);
        _world.SetVelocity(bit.Body, velocity * (c.Leaves ? .6f : 1), new(Swing(4), Swing(3), Swing(4)));
        _moving.Add((wreck, index));
        _loose.Enqueue((wreck, index));
        wreck.Standing--;
        Change(wreck);
        while (_loose.Count > MostLoose)
        {
            var (old, k) = _loose.Dequeue();
            var gone = old.Bits[k];
            if (gone.Hold is not (Hold.Loose or Hold.Rests)) continue;
            _world.Remove(gone.Body);
            _moving.Remove((old, k));
            gone.Hold = Hold.Gone;
            Change(old);
        }
    }

    // Whatever has lost its hold lets go within the next moments, from below upward.
    private void Check(Wreck wreck)
    {
        var unheld = wreck.Unheld();
        if (unheld.Count == 0) return;
        float low = unheld.Min(i => wreck.Rubble.Chunks[i].Low);
        foreach (int i in unheld)
            wreck.Bits[i].Drops = Math.Min(wreck.Bits[i].Drops, _tick + 3 + (int)((wreck.Rubble.Chunks[i].Low - low) * 3.4f) + _random.Next(8));
        if (unheld.Count < 7) return;
        var middle = unheld.Aggregate(Vector3.Zero, (sum, i) => sum + wreck.Rubble.Chunks[i].Center) / unheld.Count;
        var at = Vector3.Transform(new(middle.X, .3f, middle.Z), wreck.Stand);
        _bursts.Add(new(++_burst, _tick + 26, Bang.Collapse, at, Vector3.UnitY, Math.Clamp(wreck.Radius * .75f, 1.4f, 4)));
        Tell("collapse", at);
        Alarm(new(at.X, at.Z), 20, 420);
    }

    private void Fall()
    {
        foreach (var wreck in _wrecks)
        {
            bool fell = false;
            for (int i = 0; i < wreck.Bits.Length; i++)
            {
                if (wreck.Bits[i].Drops > _tick || wreck.Bits[i].Hold != Hold.Stands) continue;
                var out_ = Vector3.Transform(wreck.Rubble.Chunks[i].Center, wreck.Stand) - wreck.Middle;
                Loosen(wreck, i, new(out_.X * .35f + Swing(.5f), -1.2f, out_.Z * .35f + Swing(.5f)));
                fell = true;
            }
            if (fell) Check(wreck);
            if (wreck.Down || !wreck.Building || wreck.Share > .3f) continue;
            wreck.Down = true;
            Down++;
            LastDown = _tick;
        }
    }

    private void Settle()
    {
        if (_moving.Count == 0) return;
        _world.Step();
        for (int k = _moving.Count - 1; k >= 0; k--)
        {
            var (wreck, i) = _moving[k];
            var bit = wreck.Bits[i];
            (bit.LastAt, bit.LastTurn) = (bit.At, bit.Turn);
            var state = _world[bit.Body];
            (bit.At, bit.Turn) = (state.Position, state.Orientation);
            float speed = (bit.At - bit.LastAt).Length() / Dt;
            var chunk = wreck.Rubble.Chunks[i];
            float size = chunk.Half.X * chunk.Half.Y * chunk.Half.Z;
            // The first hard landing of something heavy.
            if (bit.Hits < 100 && !chunk.Leaves && _tick - bit.Since > 8 && bit.At.Y < Hill.Height(bit.At.X, bit.At.Z) + .7f && speed > 1)
            {
                bit.Hits = 100;
                if (_tick >= _thud && size > .02f)
                {
                    _thud = _tick + 5;
                    Tell("thud", bit.At);
                    _bursts.Add(new(++_burst, _tick, Bang.Thud, bit.At, Vector3.UnitY, .5f + Min(.5f, size * 2)));
                }
            }
            if (!state.Sleeping && (_tick - bit.Since < 330 || speed > .25f)) continue;
            if (!state.Sleeping) _world.Sleep(bit.Body);
            (bit.LastAt, bit.LastTurn) = (bit.At, bit.Turn);
            _moving.RemoveAt(k);
            bit.Hold = Hold.Rests;
            Change(wreck);
        }
    }

    private void Alarm(Vector2 at, float reach, int ticks)
    {
        _noise = at;
        foreach (var who in People)
        {
            if (Vector2.Distance(who.At, at) > reach) continue;
            if (who.Scared <= 0 && _tick >= _yelp)
            {
                _yelp = _tick + 9;
                Tell("yelp", new(who.At.X, Roads.Foot(who.At) + 1, who.At.Y));
            }
            who.Scared = Math.Max(who.Scared, ticks + who.Seed % 50);
        }
    }

    private void Scatter()
    {
        var me = new Vector2(_feet.X, _feet.Z);
        foreach (var who in People)
        {
            if (Shots > 0 && who.Scared <= 0 && Vector2.Distance(who.At, me) < 5) who.Scared = 90;
            if (who.Scared > 0 || who.Up > 0 || who.Rise > 0) who.Flee(Vector2.Distance(who.At, me) < 7 ? me : _noise, Pieces);
            else
            {
                who.Remember();
                who.Pace *= .85f;
            }
        }
    }

    /// <summary>For a dream before there is a village: one that somebody else has built.</summary>
    public static List<Piece> Borrow(IEnumerable<Piece> own, int seed, int firstId, int tick)
    {
        List<Piece> pieces = [.. own];
        var random = new Random(seed);
        Kind[] plan = [Kind.Pagoda, Kind.House, Kind.House, Kind.Stall, Kind.Tree, Kind.House, Kind.Field, Kind.House, Kind.Stupa, Kind.Shed, Kind.House, Kind.Tap, Kind.Field, Kind.Tree, Kind.House, Kind.Stall];
        foreach (var kind in plan)
        {
            Vector2 best = default;
            float most = float.NegativeInfinity;
            for (int i = 0; i < 260; i++)
            {
                Vector2 at = new(random.NextSingle() * 54 - 28, random.NextSingle() * 54 - 32);
                float far = Vector2.Distance(at, Hill.Heart);
                if (far > 27 || Rules.Refuse(kind, at, Hill.Lands, pieces) != null) continue;
                var (low, high) = Rules.Ground(at, Rules.Reach(kind));
                float points = Rules.Judge(kind, at, pieces).Marigolds - far * .13f - (high - low) * .8f;
                if (points > most) (best, most) = (at, points);
            }
            if (float.IsNegativeInfinity(most)) continue;
            int id = firstId + pieces.Count;
            var way = Hill.Heart - best;
            pieces.Add(new()
            {
                Kind = kind, Id = id, At = best, Turn = kind == Kind.Field ? 0 : (int)Round(Atan2(way.X, way.Y) / (PI / 4) + 8) % 8, Tick = tick - 2000,
                Floor = Rules.Ground(best, Rules.Reach(kind)).High - .06f, People = Rules.People(kind, id), Ditch = kind == Kind.Field ? Roads.Ditch(best) : null
            });
        }
        Roads.Join(pieces);
        return pieces;
    }
}
