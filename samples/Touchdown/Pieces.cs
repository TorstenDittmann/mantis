using System.Runtime.CompilerServices;

namespace MantisProject;

/// <summary>
/// Every part of the world that can break or fly: wall shards, rafters, roof decking, glass, panels, vehicles.
/// An attached piece holds until the wind's pressure passes its strength, its support breaks, or something heavy
/// hits it. From then on it is a rigid body with lift, drag, tumbling and contact with the ground.
/// </summary>
public sealed partial class Pieces
{
    public enum Mode : byte { Held, Free, Rest, Rides, Flap, Gone }

    public struct Piece
    {
        public Vector3 At, Was, Speed, Spin;
        public Quaternion Turn, Turned;
        /// <summary>Half the size of the piece along its own axes, in metres.</summary>
        public Vector3 Half;
        public float Mass;
        /// <summary>Wind pressure in pascals that tears the piece off.</summary>
        public float Strength;
        public Mode State;
        public int Building, Support, Look, Slot;
        /// <summary>The tick when the piece loses its hold, or a large number.</summary>
        public int Falls;
        public float Dent;
        public float Bounce;
        public bool Heaped;
        /// <summary>Stands in the lee of the walls until they open.</summary>
        public bool Inside;
        /// <summary>The section that it stands or falls with, how that part breaks once a whole house has moved, and how far a sheet is bent.</summary>
        public int Section, Panel; public float Curl;
        /// <summary>How well the wind can carry it: bricks fall where they stood.</summary>
        public float Air;
    }

    public struct Building { public Vector3 Min, Max; public int Count, Broken; public float Open => Count == 0 ? 0 : (float)Broken / Count; }

    /// <summary>A rigid group, such as a tank or a box car, that carries pieces until it breaks.</summary>
    public sealed class Body
    {
        public Vector3 At, Was, Speed, Spin, Half;
        public Quaternion Turn = Quaternion.Identity, Turned = Quaternion.Identity;
        public float Mass, Drag = 1.15f, Lift = .35f, Grip = .7f;
        /// <summary>Speed of an impact, in metres per second, that shakes parts loose.</summary>
        public float Tough = 7;
        public bool Free = true, Asleep; /// <summary>Lands without the noise of metal.</summary>
        public bool Quiet;
        public float Hit;
        /// <summary>What it is made of, for a part of a building. The rest is its age, how often it has split and when it splits next.</summary>
        public Frame? Kind; public float Age, Tear = 9; public int Depth, Seed;
        public readonly List<(int Piece, Vector3 At, Quaternion Turn)> Parts = [];
        public Matrix4x4 Pose(float blend) => Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Turned, Turn, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(Was, At, blend));
    }

    public Piece[] All = new Piece[1024];
    public int Count;
    public readonly List<Building> Buildings = [new()];
    public readonly List<Body> Bodies = [];
    public Func<float, float, float> Ground = static (_, _) => 0;
    /// <summary>Places where something broke in this tick: position, speed and size, for dust.</summary>
    public readonly List<(Vector3 At, Vector3 Speed, float Size, int Look)> Breaks = [];
    /// <summary>Whole parts that gave way or came down in this tick: what they are made of, where, and how heavy the blow was from 0 to 1.</summary>
    public readonly List<(Frame Kind, Vector3 At, float Force)> Great = [];
    /// <summary>How well this part of town was built, as a factor on every strength.</summary>
    public float Grade = 1.7f;
    public int FreeCount, BrokenTotal;

    public int Add(Vector3 at, Quaternion turn, Vector3 size, float mass, float strength, int building, int support, int look)
    {
        if (Count == All.Length) Array.Resize(ref All, Count * 2);
        All[Count] = new Piece
        {
            At = at, Was = at, Turn = turn, Turned = turn, Half = size * .5f, Mass = mass, Strength = strength,
            Building = building, Support = support, Look = look, Falls = int.MaxValue, Bounce = .22f,
            Air = (Stuff)look is Stuff.Brick or Stuff.Buff or Stuff.PaintedBrick or Stuff.Concrete ? .34f : 1
        };
        if (building > 0)
        {
            var b = Buildings[building]; float reach = Max(size.X, size.Y) * .5f;
            if (b.Count == 0) (b.Min, b.Max) = (at, at);
            b.Min = Vector3.Min(b.Min, at - new Vector3(reach)); b.Max = Vector3.Max(b.Max, at + new Vector3(reach)); b.Count++;
            Buildings[building] = b;
        }
        return Count++;
    }

    public int NewBuilding() { Buildings.Add(new()); return Buildings.Count - 1; }

    // Held pieces by cell, so that debris can find what it hits.
    readonly Dictionary<(int, int, int), List<int>> _cells = [];
    const float Cell = 2.5f;
    static (int, int, int) CellOf(Vector3 p) => ((int)Floor(p.X / Cell), (int)Floor(p.Y / Cell), (int)Floor(p.Z / Cell));

    public void Ready()
    {
        Measure();
        for (int i = 0; i < Count; i++)
        {
            if (All[i].State != Mode.Held || All[i].Building == 0) continue;
            var key = CellOf(All[i].At);
            if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = [];
            list.Add(i);
        }
    }

    readonly List<(int Hitter, int Target, float Energy)> _hits = [];

    public void Step(Storm storm, int tick)
    {
        const float dt = 1f / 60;
        float t = tick * dt;
        Breaks.Clear(); Great.Clear();
        // What the wind does to each piece depends only on that piece, so the pieces can run side by side.
        Parallel.For(0, (Count + 255) / 256, block =>
        {
            for (int i = block * 256, end = Math.Min(Count, i + 256); i < end; i++)
            {
                ref var p = ref All[i];
                p.Was = p.At; p.Turned = p.Turn;
                switch (p.State)
                {
                    case Mode.Held: Hold(ref p, i, storm, tick, t); break;
                    case Mode.Free: Fly(ref p, storm, t, dt); break;
                    case Mode.Rest:
                        if ((tick + i & 7) != 0) break;
                        var w = storm.Wind(p.At + new Vector3(0, .3f, 0), t);
                        float area = Max(p.Half.X * p.Half.Y, Max(p.Half.Y * p.Half.Z, p.Half.X * p.Half.Z)) * 4;
                        if (.6f * w.LengthSquared() * area * .22f > p.Mass * 9.81f * .6f) p.State = Mode.Free;
                        break;
                }
            }
        });
        // Breaking changes the support of others, so it runs in order.
        FreeCount = 0;
        for (int i = 0; i < Count; i++)
        {
            ref var p = ref All[i];
            if (p.State == Mode.Free) FreeCount++;
            if (p.State == Mode.Rest && !p.Heaped) { p.Heaped = true; if (p.Building > 0) Heap(p); }
            if (p.State != Mode.Held) continue;
            if (p.Falls <= tick) { if ((Stuff)p.Look == Stuff.Corrugated && p.Building > 0 && p.Half.X * p.Half.Y > .2f) Peel(i, storm, t, tick); else Break(i, storm, t); continue; }
            if (p.Support >= 0 && (p.Section == 0 || All[p.Support].Section == p.Section) && All[p.Support].State != Mode.Held && p.Falls == int.MaxValue)
                p.Falls = tick + 2 + (int)(Hash(i, 7) * 26);
        }
        Debris(storm, t, tick);
        Beat(storm, t, tick, dt); Yield(storm, t, tick, dt);
        foreach (var body in Bodies) { Move(body, storm, t, dt); if (body.Free) Wear(body, storm, t, dt); }
        Bodies.RemoveAll(static b => b.Kind != null && b.Parts.Count == 0); Bodies.AddRange(_born); _born.Clear();
    }

    static float Hash(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263); h = (h ^ h >> 13) * 1274126177u; return (h >> 8 & 0xffff) / 65536f; }

    void Hold(ref Piece p, int i, Storm storm, int tick, float t)
    {
        if (p.Falls != int.MaxValue || p.Strength > 1e8f || (tick + i & 1) != 0) return;
        var w = storm.Wind(p.At, t);
        var n = Vector3.Transform(Vector3.UnitZ, p.Turn);
        float speed2 = w.LengthSquared(); if (speed2 < 200) return;
        float along = Vector3.Dot(w, n), q = .6f * speed2;
        // Pressure on the windward face, suction along and behind it. An opened building is also blown up from inside.
        float share = along * along / speed2, open = Buildings[p.Building].Open;
        float shelter = p.Inside ? Clamp(open * 2.6f - .12f, 0, 1) : 1; float load = shelter * q * (.45f + .75f * share + .55f * Max(n.Y, 0)) * (1 + .7f * Min(open * 2.5f, 1)) / Grade;
        // The hold is not equally good everywhere, and gusts work it loose.
        p.Dent += Max(load / p.Strength - .78f, 0) * .03f;
        if (load > p.Strength * (.75f + .7f * Hash(i, 3)) * (1 - Min(p.Dent, .6f))) p.Falls = tick + 1 + (int)(Hash(i, 9) * 20);
    }

    public void Break(int i, Storm storm, float t, Vector3? speed = null)
    {
        ref var p = ref All[i];
        if (p.State != Mode.Held) return;
        p.State = Mode.Free; BrokenTotal++;
        var w = storm.Wind(p.At, t);
        // Nails and studs still drag on it while it lets go.
        p.Speed = speed ?? w * .06f;
        p.Spin = new Vector3(Hash(i, 11) - .5f, Hash(i, 12) - .5f, Hash(i, 13) - .5f) * 3;
        if (p.Building > 0) { var b = Buildings[p.Building]; b.Broken++; Buildings[p.Building] = b; }
        Breaks.Add((p.At, p.Speed + w * .1f, Max(p.Half.X, p.Half.Y), p.Look));
    }

    // Wind on a box, axis by axis. The pressure centre sits ahead of the middle, which makes plates tumble.
    static void Load(Vector3 u, Quaternion turn, Vector3 half, out Vector3 force, out Vector3 torque, float cn)
    {
        float speed = u.Length(); force = torque = default; if (speed < .01f) return;
        var d = u / speed;
        Span<Vector3> e = [Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(Vector3.UnitY, turn), Vector3.Transform(Vector3.UnitZ, turn)];
        Span<float> h = [half.X, half.Y, half.Z];
        for (int k = 0; k < 3; k++)
        {
            float c = Vector3.Dot(d, e[k]), area = 4 * h[(k + 1) % 3] * h[(k + 2) % 3];
            var f = e[k] * (.6f * speed * speed * area * cn * c);
            Vector3 centre = default;
            for (int j = 0; j < 3; j++) if (j != k) centre -= e[j] * (Vector3.Dot(d, e[j]) * h[j] * .34f * (1 - .5f * c * c));
            force += f; torque += Vector3.Cross(centre, f);
        }
        force += u * (.6f * speed * .05f * (half.X * half.Y + half.Y * half.Z + half.X * half.Z) * 4);
    }

    static Vector3 Spun(Vector3 torque, Quaternion turn, Vector3 half, float mass)
    {
        var local = Vector3.Transform(torque, Quaternion.Conjugate(turn));
        float a = half.X * half.X, b = half.Y * half.Y, c = half.Z * half.Z, k = mass / 3;
        // A little is added so that thin boards do not get a needle's inertia.
        float least = .004f + (a + b + c) * .02f;
        local.X /= k * (b + c + least); local.Y /= k * (a + c + least); local.Z /= k * (a + b + least);
        return Vector3.Transform(local, turn);
    }

    void Fly(ref Piece p, Storm storm, float t, float dt)
    {
        var u = storm.Wind(p.At, t) - p.Speed;
        Load(u, p.Turn, p.Half, out var force, out var torque, 1.25f);
        var push = force * p.Air / p.Mass * dt;
        // The air can bring a light piece up to its own speed, never beyond.
        float limit = u.Length() * .6f, size = push.Length();
        if (size > limit) push *= limit / size;
        p.Speed += push; p.Speed.Y -= 9.81f * dt;
        p.Spin += Spun(torque * p.Air, p.Turn, p.Half, p.Mass) * dt;
        p.Spin *= 1 / (1 + dt * (.6f + .035f * u.Length()));
        float spin = p.Spin.Length(); if (spin > 24) p.Spin *= 24 / spin;
        p.At += p.Speed * dt; p.Turn = Turned(p.Turn, p.Spin, dt);
        float reach = p.Half.X + p.Half.Y + p.Half.Z;
        if (p.At.Y - reach < Top(p.At.X, p.At.Z) + .3f)
        {
            Touch(ref p.At, ref p.Speed, ref p.Spin, p.Turn, p.Half, p.Mass, p.Bounce, .55f, out _);
            if (p.Speed.LengthSquared() < .35f && p.Spin.LengthSquared() < 1.2f && u.LengthSquared() * .6f * .13f * p.Half.X * p.Half.Y * 4 < p.Mass * 5.8f) p.State = Mode.Rest;
        }
        if (Vector3.DistanceSquared(p.At, new(0, 0, 0)) > 1600f * 1600) p.State = Mode.Gone;
    }

    static Quaternion Turned(Quaternion q, Vector3 spin, float dt)
    {
        var d = new Quaternion(spin * (dt * .5f), 0) * q;
        return Quaternion.Normalize(q + d);
    }

    // Rubble: what comes to rest raises the ground for what lands on it later, and slides down where it stands too steep.
    const int Side = 384; const float Bin = .5f; readonly float[] _heap = new float[Side * Side];

    /// <summary>The height of the ground with the rubble that lies on it.</summary>
    public float Top(float x, float z)
    {
        float u = x / Bin + Side / 2, v = z / Bin + Side / 2; int i = (int)u, j = (int)v; float g = Ground(x, z);
        if (u < 0 || v < 0 || i >= Side - 1 || j >= Side - 1) return g;
        int k = j * Side + i; u -= i; v -= j; return g + (_heap[k] * (1 - u) + _heap[k + 1] * u) * (1 - v) + (_heap[k + Side] * (1 - u) + _heap[k + Side + 1] * u) * v;
    }

    void Heap(in Piece p)
    {
        int i = (int)Round(p.At.X / Bin) + Side / 2, j = (int)Round(p.At.Z / Bin) + Side / 2; if (i < 2 || j < 2 || i > Side - 3 || j > Side - 3) return;
        // About half of a heap is air.
        float add = 8 * p.Half.X * p.Half.Y * p.Half.Z * .62f * 1.7f / (Bin * Bin); int reach = Max(p.Half.X, p.Half.Y) > .5f ? 1 : 0, cells = (2 * reach + 1) * (2 * reach + 1);
        for (int b = -reach; b <= reach; b++) for (int a = -reach; a <= reach; a++) _heap[(j + b) * Side + i + a] += Min(add / cells, .3f);
        for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
        {
            int k = (j + b) * Side + i + a; foreach (int o in (ReadOnlySpan<int>)[1, -1, Side, -Side]) { float over = _heap[k] - _heap[k + o] - .38f; if (over > 0) { _heap[k] -= over * .25f; _heap[k + o] += over * .25f; } }
        }
    }

    bool Touch(ref Vector3 at, ref Vector3 speed, ref Vector3 spin, Quaternion turn, Vector3 half, float mass, float bounce, float grip, out float hit)
    {
        hit = 0; float deepest = 0; bool any = false;
        for (int pass = 0; pass < 2; pass++)
        for (int k = 0; k < 8; k++)
        {
            var r = Vector3.Transform(new Vector3((k & 1) == 0 ? -half.X : half.X, (k & 2) == 0 ? -half.Y : half.Y, (k & 4) == 0 ? -half.Z : half.Z), turn);
            var c = at + r; float depth = Top(c.X, c.Z) - c.Y;
            if (depth <= 0) continue;
            any = true; deepest = Max(deepest, depth);
            var v = speed + Vector3.Cross(spin, r);
            if (v.Y >= 0) continue;
            hit = Max(hit, -v.Y);
            float Inverse(Vector3 n) { var a = Vector3.Cross(r, n); return 1 / mass + Vector3.Dot(Vector3.Cross(Spun(a, turn, half, mass), r), n); }
            float j = -(1 + (v.Y < -1.2f ? bounce : 0)) * v.Y / Inverse(Vector3.UnitY);
            var impulse = new Vector3(0, j, 0);
            var side = new Vector3(v.X, 0, v.Z); float slide = side.Length();
            if (slide > .001f) { side /= slide; impulse -= side * Min(j * grip, slide / Inverse(side)); }
            speed += impulse / mass; spin += Spun(Vector3.Cross(r, impulse), turn, half, mass);
        }
        at.Y += deepest * .8f;
        if (any) spin *= .985f;
        return any;
    }

    void Debris(Storm storm, float t, int tick)
    {
        if (_cells.Count == 0) return;
        _hits.Clear();
        for (int i = 0; i < Count; i++)
        {
            ref var p = ref All[i];
            if (p.State != Mode.Free || p.Mass < 6 || (tick + i & 1) != 0) continue;
            float speed = p.Speed.Length(); if (speed < 14) continue;
            if (!_cells.TryGetValue(CellOf(p.At + p.Speed * .016f), out var list)) continue;
            foreach (int k in list)
            {
                if (All[k].State != Mode.Held || Vector3.DistanceSquared(All[k].At, p.At) > 1.6f) continue;
                _hits.Add((i, k, .5f * p.Mass * speed * speed)); break;
            }
        }
        foreach (var (i, k, energy) in _hits)
        {
            ref var p = ref All[i]; ref var q = ref All[k];
            // A 2x4 at 45 m/s goes through a frame wall. Brick takes several times that.
            q.Dent += energy / (4500 + (q.Strength * 3.5f + q.Mass * 120) * Grade);
            var n = Vector3.Transform(Vector3.UnitZ, q.Turn); float into = Vector3.Dot(p.Speed, n);
            p.Speed -= n * into * 1.1f; p.Speed *= .72f; p.Spin = -p.Spin * .7f;
            if (q.Dent > .8f && q.Strength < 1e8f) Break(k, storm, t, n * into * .3f);
        }
    }

    // Bodies --------------------------------------------------------------------------------------------------------

    void Move(Body b, Storm storm, float t, float dt)
    {
        b.Was = b.At; b.Turned = b.Turn; b.Hit = 0;
        if (b.Free && !b.Asleep)
        {
            var u = storm.Wind(b.At, t) - b.Speed;
            // A long body feels a different wind at each end, which is what swings a car around.
            var axis = Vector3.Transform(b.Half.X > b.Half.Z ? Vector3.UnitX : Vector3.UnitZ, b.Turn) * Max(b.Half.X, b.Half.Z) * .6f;
            var force = Vector3.Zero; var torque = Vector3.Zero;
            var half = b.Half; if (half.X > half.Z) half.X *= .5f; else half.Z *= .5f;
            for (int k = -1; k <= 1; k += 2)
            {
                var r = axis * k; var v = storm.Wind(b.At + r + new Vector3(0, b.Half.Y * .35f, 0), t) - b.Speed - Vector3.Cross(b.Spin, r);
                Load(v, b.Turn, half, out var f, out var m, b.Drag);
                // Air that speeds up over the roof lifts, as it does over any car.
                f.Y += .6f * (v.X * v.X + v.Z * v.Z) * 4 * half.X * half.Z * b.Lift;
                force += f; torque += m + Vector3.Cross(r + new Vector3(0, b.Half.Y * .3f, 0), f);
            }
            b.Speed += force / b.Mass * dt; b.Speed.Y -= 9.81f * dt;
            b.Spin += Spun(torque, b.Turn, b.Half, b.Mass) * dt; b.Spin *= 1 / (1 + dt * .25f);
            float spin = b.Spin.Length(); if (spin > 9) b.Spin *= 9 / spin;
            b.At += b.Speed * dt; b.Turn = Turned(b.Turn, b.Spin, dt);
            Touch(ref b.At, ref b.Speed, ref b.Spin, b.Turn, b.Half, b.Mass, .18f, b.Grip, out b.Hit);
            if (b.Hit > b.Tough && b.Kind == null) Shake(b, storm, t, b.Hit);
            // The crown of a loose tree catches on the ground, so it goes over and over instead of gliding along.
            var over = new Vector3(b.Speed.Z, 0, -b.Speed.X); float pace = over.Length();
            if (b.Quiet && pace > 3 && b.At.Y - Ground(b.At.X, b.At.Z) < b.Half.Y * 1.1f) b.Spin += (over / pace * Min(pace / (b.Half.Y * .9f), 3.2f) - b.Spin) * (2.5f * dt);
        }
        foreach (var (i, at, turn) in b.Parts)
        {
            ref var p = ref All[i];
            if (p.State != Mode.Rides) continue;
            p.At = b.At + Vector3.Transform(at, b.Turn); p.Turn = b.Turn * turn;
        }
    }

    /// <summary>Tear parts off a body: the harder the hit, the more of them, starting next to the ground.</summary>
    public void Shake(Body b, Storm storm, float t, float hit)
    {
        foreach (var (i, at, _) in b.Parts)
        {
            ref var p = ref All[i];
            if (p.State != Mode.Rides || p.Strength > 1e8f) continue;
            float low = Clamp(1 - (p.At.Y - Ground(p.At.X, p.At.Z)) / 4, 0, 1);
            if (Hash(i, (int)(t * 60)) > (hit - b.Tough) * (.02f + .09f * low)) continue;
            Release(b, i, storm, t);
        }
    }

    public void Release(Body b, int i, Storm storm, float t)
    {
        ref var p = ref All[i]; if (p.State != Mode.Rides) return;
        var r = p.At - b.At;
        p.State = Mode.Free; p.Speed = b.Speed + Vector3.Cross(b.Spin, r) + (r * (.8f * Hash(i, 5)) + new Vector3(0, 2 * Hash(i, 6), 0)) * p.Air; p.Spin = b.Spin + (new Vector3(Hash(i, 1), Hash(i, 2), Hash(i, 4)) - new Vector3(.5f)) * 5;
        BrokenTotal++; Breaks.Add((p.At, p.Speed, Max(p.Half.X, p.Half.Y), p.Look));
    }

    static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

    /// <summary>Hand a piece to a body. Its place is kept relative to the body as it stands now.</summary>
    public void Ride(Body b, int i)
    {
        ref var p = ref All[i]; p.State = Mode.Rides;
        var back = Quaternion.Conjugate(b.Turn);
        b.Parts.Add((i, Vector3.Transform(p.At - b.At, back), back * p.Turn));
    }
}
