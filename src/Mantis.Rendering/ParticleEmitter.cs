using System.IO.Compression;
using System.Numerics;

namespace Mantis.Rendering;

/// <summary>One particle as the GPU program draws it at a given time.</summary>
/// <param name="Position">World center.</param>
/// <param name="Velocity">World velocity in units per second.</param>
/// <param name="Size">Width in world units, before any stretch.</param>
/// <param name="Color">Linear color.</param>
/// <param name="Opacity">Opacity at the center, from 0 to 1.</param>
/// <param name="Age">Seconds since the particle spawned.</param>
public readonly record struct ParticleSample(Vector3 Position, Vector3 Velocity, float Size, Vector3 Color, float Opacity, float Age);

/// <summary>
/// One running <see cref="ParticleEffect"/>: a bounded pool of particles that spawn from a seed and move on the GPU.
/// The CPU writes a particle once, when it spawns. The engine's particle program then moves it in closed form
/// with drag, wind, gravity and one bounce, and fades and resizes it with the effect's curves, at the scene
/// seconds in <see cref="Lighting.EyeTime"/>.W. Call <see cref="Advance"/> with the same clock, then
/// <see cref="Draw"/>. The same seed, effect, positions and times always spawn the same particles.
/// See docs/particles.md.
/// </summary>
public sealed class ParticleEmitter
{
    private static readonly Lazy<SurfaceShader> LazyShader = new(() => LoadShader("particles"));
    private static readonly Lazy<SurfaceShader> LazyPuff = new(() => LoadShader("puff"));
    private static readonly Lazy<SurfaceShader> LazyHaze = new(() => LoadShader("haze"));
    private static readonly Vertex[] Quad =
    [
        new(new(-.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(0, 1)),
        new(new(.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(1, 1)),
        new(new(.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(1, 0)),
        new(new(-.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(0, 0)),
    ];
    private static readonly uint[] QuadIndices = [0, 1, 2, 0, 2, 3];

    private readonly DynamicInstances _pool;
    private readonly Instance[] _values;
    private readonly float[] _deaths;
    private readonly Vector3[] _min, _max;
    private readonly ParticleBurst[] _bursts;
    private readonly Batch _batch;
    private long _index, _continuous;
    private int _burst, _written;
    private float _time, _lastTime;
    private Vector3 _lastPosition, _startPosition;
    private float? _stop;
    private bool _boundsDirty = true;
    private float _boundsExpire = float.NegativeInfinity;
    private Vector3 _boundsMin, _boundsMax;
    private int _alive;
    // Large pools change a few neighboring slots at a time. Cache each block until a slot
    // is overwritten or its first live particle expires. Small emitters keep the direct scan.
    private const int BlockSize = 256;
    private readonly BoundsBlock[]? _blocks;
    private struct BoundsBlock
    {
        public Vector3 Min, Max;
        public float Expires;
        public int Alive;
    }

    // Second vec4 per instance of puffs and haze: spawn seconds, lifetime, seed and packed heat or bend.
    private readonly Vector4[]? _data;
    // The draw order of puffs, from the farthest to the nearest, rewritten for each eye.
    private DynamicInstances? _sorted;
    private int _sortedCount;
    private Vector4[]? _sortedData;
    private Batch _sortedBatch;
    private (float Distance, int Slot)[]? _order;

    /// <summary>The engine's prepared particle program. Glowing, lit and accumulated emitters draw with it.</summary>
    public static SurfaceShader Shader => LazyShader.Value;
    /// <summary>The engine's prepared program of <see cref="ParticleLook.Puff"/>.</summary>
    public static SurfaceShader PuffShader => LazyPuff.Value;
    /// <summary>The engine's prepared program of <see cref="ParticleLook.Haze"/>. It reads the opaque world's color.</summary>
    public static SurfaceShader HazeShader => LazyHaze.Value;

    internal static Mesh QuadMesh(ShaderMaterial material) => new(Quad, QuadIndices) { Shading = material };

    internal static bool UsesParticleData(SurfaceShader shader) =>
        LazyShader.IsValueCreated && ReferenceEquals(shader, LazyShader.Value) ||
        LazyPuff.IsValueCreated && ReferenceEquals(shader, LazyPuff.Value) ||
        LazyHaze.IsValueCreated && ReferenceEquals(shader, LazyHaze.Value);

    /// <summary>Start an emitter. Nothing spawns until the first <see cref="Advance"/>.</summary>
    /// <param name="effect">The validated definition.</param>
    /// <param name="seed">Chooses the particles. Derive it from game state for replays.</param>
    /// <param name="position">World position of the emitter at <paramref name="start"/>.</param>
    /// <param name="start">Scene seconds when the effect starts.</param>
    /// <param name="detail">
    /// Fraction of the particles to keep, from just above 0 to 1. A thinned emitter keeps the same subset for
    /// every seed, shrinks its pool to match and raises each kept particle's opacity so the coverage stays
    /// close. Use it for cheap reviews.
    /// </param>
    public ParticleEmitter(ParticleEffect effect, uint seed, Vector3 position, float start, float detail = 1)
        : this(effect, seed, position, start, detail, null) { }

    internal ParticleEmitter(ParticleEffect effect, uint seed, Vector3 position, float start, float detail, DynamicInstances? pool)
    {
        ArgumentNullException.ThrowIfNull(effect);
        effect.Validate();
        if (!(detail is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(detail), "Expected a detail in (0, 1].");
        if (!float.IsFinite(start)) throw new ArgumentOutOfRangeException(nameof(start), "Expected finite seconds.");
        CheckFinite(position, nameof(position));
        Effect = effect;
        Seed = seed;
        Start = start;
        Detail = detail;
        Position = _lastPosition = _startPosition = position;
        _time = _lastTime = start;
        _bursts = [.. effect.Bursts.OrderBy(b => b.Time)];
        int capacity = CapacityFor(effect, detail);
        if (pool != null && pool.Count != capacity) throw new ArgumentException("Expected a pool of the emitter's capacity.", nameof(pool));
        _pool = pool ?? new DynamicInstances(capacity);
        if (pool != null)
            for (int i = 0; i < _pool.Count; i++) _pool[i] = default;
        _deaths = new float[capacity];
        _deaths.AsSpan().Fill(float.NegativeInfinity);
        _min = new Vector3[capacity];
        _max = new Vector3[capacity];
        if (capacity >= 4 * BlockSize) _blocks = new BoundsBlock[(capacity + BlockSize - 1) / BlockSize];
        var c = effect.Collision;
        bool gas = effect.Look is ParticleLook.Puff or ParticleLook.Haze;
        var material = (effect.Look switch
        {
            ParticleLook.Puff => PuffShader.CreateMaterial(new PbrMaterial(Vector4.One, effect.Erosion, effect.Translucency, effect.HeatColor))
                .With("billow", BillowNoise.Volume),
            // Haze replaces the world behind it, so it draws before the other transparent layers.
            ParticleLook.Haze => HazeShader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
                new MaterialState { Blend = MaterialBlend.Mix, Fog = false, Order = -1 }).With("billow", BillowNoise.Volume),
            _ => Shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1))
        })
            .With("drift", new Vector4(effect.Drag, 1 / detail, effect.Stretch, gas ? effect.Billows : effect.Look == ParticleLook.Lit ? 1 : 0))
            .With("ground", c is { Kill: false } bounce ? new Vector4(bounce.Normal, bounce.Offset) : Vector4.Zero)
            .With("grow", effect.SizeCurve.Keys)
            .With("wane", effect.Opacity.Keys);
        var mesh = QuadMesh(material);
        _batch = _pool.Bind(mesh, effect.Look == ParticleLook.Accumulate ? RenderPass.Accumulate : RenderPass.Transparent)
            with { SoftDistance = effect.SoftDistance };
        if (gas) _batch = _batch with { Data = _data = new Vector4[capacity] };
        _values = _batch.Instances;
    }

    public ParticleEffect Effect { get; }
    public uint Seed { get; }
    /// <summary>Scene seconds when the effect started.</summary>
    public float Start { get; }
    public float Detail { get; }
    /// <summary>Particles the pool holds, alive or not: the effect's capacity times the detail, rounded up.</summary>
    public int Capacity => _values.Length;

    /// <summary>The pool size of an emitter of <paramref name="effect"/> at <paramref name="detail"/>.</summary>
    public static int CapacityFor(ParticleEffect effect, float detail) =>
        Math.Clamp((int)MathF.Ceiling(effect.Capacity * detail - 1e-4f), 1, effect.Capacity);
    /// <summary>
    /// World position of the emitter. Particles that spawn between two Advance calls start on the line between
    /// the positions those calls saw, so a moving emitter leaves an even trail.
    /// </summary>
    public Vector3 Position { get; set; }
    /// <summary>Air velocity for particles spawned from now on. Only effects with drag follow the wind.</summary>
    public Vector3 Wind { get; set; }
    /// <summary>The time of the last Advance.</summary>
    public float Time => _time;
    /// <summary>Particles written into the pool, after thinning.</summary>
    public int Spawned => _written;
    /// <summary>Slots visited by the most recent bounds check. Zero when the cached bounds were still valid.</summary>
    public int BoundsSlotsVisited { get; private set; }
    /// <summary>Live particles that a newer one replaced because the pool was full.</summary>
    public int Overwritten { get; private set; }
    /// <summary>When continuous spawning stopped early, or null.</summary>
    public float? Stopped => _stop;

    /// <summary>The draw for this emitter, with world bounds that cover every live particle.</summary>
    public Batch Batch
    {
        get
        {
            RefreshBounds();
            return _batch with { Bounds = _alive > 0 ? new BatchBounds(_boundsMin, _boundsMax) : new BatchBounds(Vector3.Zero, Vector3.Zero) };
        }
    }

    /// <summary>
    /// Seconds of its own path that a moving emitter remembers, for games that <see cref="Return"/> to an earlier time.
    /// Zero, the default, remembers nothing. It takes 56 bytes for each <see cref="Advance"/> in that time plus the
    /// longest lifetime.
    /// </summary>
    public float Memory
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Expected finite seconds of zero or more.");
    }

    // One call of Advance and the counters before it, enough to spawn the same particles into the same slots again.
    private readonly record struct Step(float Time, float From, Vector3 Position, Vector3 Start, Vector3 Wind,
        long Index, long Continuous, int Burst, int Written, int Overwritten);
    private readonly List<Step> _path = [];
    private int _pathStart;
    // Whether the path no longer reaches back to the start.
    private bool _pathCut;

    /// <summary>
    /// Go back to <paramref name="time"/> because the game did, for example in RestoreCheckpoint, and forget what came
    /// after it, also a later <see cref="Stop"/>. With enough <see cref="Memory"/> the same particles come back in the same
    /// places. Without it, this is an <see cref="Advance"/> to an earlier time.
    /// </summary>
    public void Return(float time)
    {
        if (!float.IsFinite(time)) throw new ArgumentOutOfRangeException(nameof(time), "Expected finite seconds.");
        if (_stop > time) _stop = null;
        if (time >= _time) return;
        int end = _path.Count;
        while (end > _pathStart && _path[end - 1].Time > time) end--;
        if (Memory == 0 || end == _path.Count || _pathCut && end == _pathStart)
        {
            Advance(MathF.Max(time, Start));
            return;
        }
        // The first step that ran past the time ran part of the way.
        var last = _path[end];
        var steps = _path.GetRange(_pathStart, end - _pathStart);
        var first = steps.Count > 0 ? steps[0] : last;
        bool cut = _pathCut;
        Rewind();
        _pathCut = cut;
        (_time, _lastTime, _lastPosition) = (first.From, first.From, first.Start);
        (_index, _continuous, _burst, _written, Overwritten) = (first.Index, first.Continuous, first.Burst, first.Written, first.Overwritten);
        foreach (var step in steps)
        {
            (Position, Wind) = (step.Position, step.Wind);
            Advance(step.Time);
        }
        if (time > _time)
        {
            Position = Vector3.Lerp(last.Start, last.Position, (time - last.From) / (last.Time - last.From));
            Wind = last.Wind;
            Advance(time);
        }
    }

    private void Remember(float time)
    {
        if (time > _time || _path.Count == 0)
            _path.Add(new(time, _lastTime, Position, _lastPosition, Wind, _index, _continuous, _burst, _written, Overwritten));
        float oldest = time - Memory - Effect.MaxLifetime;
        while (_path.Count - _pathStart > 1 && _path[_pathStart].Time <= oldest)
        {
            _pathStart++;
            _pathCut = true;
        }
        if (_pathStart < 256 || _pathStart < _path.Count / 2) return;
        _path.RemoveRange(0, _pathStart);
        _pathStart = 0;
    }

    /// <summary>Stop spawning at <paramref name="time"/>. Live particles finish their lives. Bursts after it never fire.</summary>
    public void Stop(float time)
    {
        if (!float.IsFinite(time)) throw new ArgumentOutOfRangeException(nameof(time), "Expected finite seconds.");
        _stop = _stop is { } earlier ? MathF.Min(earlier, time) : time;
    }

    /// <summary>
    /// Spawn every particle due by <paramref name="time"/>. Going back in time starts again from the effect's start at
    /// the current position, so a stationary emitter rebuilds exactly after a seek. Use <see cref="Return"/> for a moving one.
    /// </summary>
    public void Advance(float time)
    {
        if (!float.IsFinite(time)) throw new ArgumentOutOfRangeException(nameof(time), "Expected finite seconds.");
        CheckFinite(Position, nameof(Position));
        CheckFinite(Wind, nameof(Wind));
        if (time < _time) Rewind();
        if (Memory > 0) Remember(time);
        float end = Effect.Duration > 0 ? Start + Effect.Duration : float.PositiveInfinity;
        if (_stop is { } stop) end = MathF.Min(end, stop);
        float burstEnd = _stop ?? float.PositiveInfinity;
        float rate = Effect.Rate;
        while (true)
        {
            float burst = _burst < _bursts.Length && Start + _bursts[_burst].Time < burstEnd
                ? Start + _bursts[_burst].Time : float.PositiveInfinity;
            float next = rate > 0 ? ContinuousTime(_continuous) : float.PositiveInfinity;
            if (next >= end) next = float.PositiveInfinity;
            if (burst <= next && burst <= time)
            {
                for (int i = 0; i < _bursts[_burst].Count; i++) Spawn(burst, time);
                _burst++;
                continue;
            }
            if (next > time) break;
            // Particles that died before this time never need a slot. Jump over them up to the next burst.
            float horizon = MathF.Min(time - Effect.MaxLifetime, burst);
            if (next < horizon)
            {
                long skip = (long)MathF.Floor((horizon - Start) * rate - .5f) - _continuous;
                if (skip > 0)
                {
                    _continuous += skip;
                    _index += skip;
                    continue;
                }
            }
            Spawn(next, time);
            _continuous++;
        }
        _time = time;
        _lastTime = time;
        _lastPosition = Position;
    }

    private float ContinuousTime(long k) => Start + (float)((k + .5) / Effect.Rate);

    // Spawn fills consecutive slots until the first wrap. A restored path can skip a prefix,
    // but never writes outside this range.
    private int UsedSlots => Math.Min(_written, _values.Length);

    /// <summary>Particles alive at <paramref name="time"/>, at most the capacity.</summary>
    public int Alive(float time)
    {
        int count = 0;
        for (int i = 0; i < UsedSlots; i++)
        {
            float spawn = _values[i].Model.M14;
            if (_deaths[i] > time && spawn <= time) count++;
        }
        return count;
    }

    /// <summary>True when no particle will spawn after <paramref name="time"/> and every particle has died by then.</summary>
    public bool Finished(float time)
    {
        bool continuous = Effect.Rate > 0 && (Effect.Duration > 0 || _stop != null)
            ? ContinuousTime(_continuous) < MathF.Min(Effect.Duration > 0 ? Start + Effect.Duration : float.PositiveInfinity,
                _stop ?? float.PositiveInfinity)
            : Effect.Rate > 0;
        bool bursts = _burst < _bursts.Length && Start + _bursts[_burst].Time < (_stop ?? float.PositiveInfinity);
        if (continuous || bursts) return false;
        foreach (float death in _deaths.AsSpan(0, UsedSlots))
            if (death > time) return false;
        return true;
    }

    /// <summary>Add this emitter's draw to the scene while any particle may be alive.</summary>
    public void Draw(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var batch = Batch;
        if (_alive == 0) return;
        if (Effect.Look == ParticleLook.Puff && _alive > 1 && scene.Lighting is { } lighting)
            batch = Sorted(new(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z)) with { Bounds = batch.Bounds };
        scene.Batches.Add(batch);
    }

    // The pool in back-to-front order. Smoke covers what lies behind it, so the order shows, unlike that of sparks.
    private Batch Sorted(Vector3 eye)
    {
        if (_sorted == null)
        {
            _sorted = new DynamicInstances(_values.Length);
            _sortedData = new Vector4[_values.Length];
            _order = new (float, int)[_values.Length];
            _sortedBatch = _sorted.Bind(_batch.Mesh, _batch.Passes) with { SoftDistance = _batch.SoftDistance, Data = _sortedData };
        }
        int count = 0;
        for (int slot = 0; slot < UsedSlots; slot++)
            if (Sample(slot, _time) is { } p) _order![count++] = (-Vector3.DistanceSquared(p.Position, eye), slot);
        // Equal distances fall back to the slot, so the order never depends on the previous frame.
        _order.AsSpan(0, count).Sort();
        for (int i = 0; i < Math.Max(count, _sortedCount); i++)
        {
            _sorted[i] = i < count ? _values[_order![i].Slot] : default;
            _sortedData![i] = i < count ? _data![_order![i].Slot] : default;
        }
        _sortedCount = count;
        InstanceData.MarkChanged(_sortedData!);
        return _sortedBatch;
    }

    /// <summary>
    /// The particle in pool slot <paramref name="slot"/> at <paramref name="time"/> as the GPU program draws it, or
    /// null if the slot is empty, not yet spawned or dead. For CPU-side review and tests.
    /// </summary>
    public ParticleSample? Sample(int slot, float time)
    {
        var m = _values[slot].Model;
        var color = _values[slot].Color;
        float life = m.M24, age = time - m.M14;
        if (!(age >= 0 && age < life)) return null;
        var ground = Effect.Collision is { Kill: false } plane ? new Vector4(plane.Normal, plane.Offset) : Vector4.Zero;
        var p = PositionAt(m, age, Effect.Drag, ground, out var velocity);
        float t = age / life;
        float size = color.W * Effect.SizeCurve.Evaluate(t);
        float opacity = Math.Clamp(Effect.Opacity.Evaluate(t), 0, 1);
        opacity = 1 - MathF.Pow(1 - opacity, 1 / Detail);
        var start = new Vector3(color.X, color.Y, color.Z);
        return new ParticleSample(p, velocity, size, Vector3.Lerp(start, UnpackColor(m.M44), t), opacity, age);
    }

    // The closed form of motion.glsl for one instance.
    internal static Vector3 PositionAt(in Matrix4x4 m, float age, float drag, Vector4 ground, out Vector3 velocity)
    {
        float contact = m.M34;
        var p0 = new Vector3(m.M11, m.M12, m.M13);
        var v0 = new Vector3(m.M21, m.M22, m.M23);
        var a = new Vector3(m.M31, m.M32, m.M33);
        if (age < contact)
        {
            var (e, f) = DragFactors(drag, age);
            velocity = v0 * MathF.Exp(-drag * age) + a * e;
            return p0 + v0 * e + a * f;
        }
        var (ce, cf) = DragFactors(drag, contact);
        float after = age - contact;
        var (ae, af) = DragFactors(drag, after);
        var vb = new Vector3(m.M41, m.M42, m.M43);
        var p = p0 + v0 * ce + a * cf + vb * ae + a * af;
        velocity = vb * MathF.Exp(-drag * after) + a * ae;
        var normal = new Vector3(ground.X, ground.Y, ground.Z);
        float below = Vector3.Dot(normal, p) - ground.W;
        if (below < 0)
        {
            p -= normal * below;
            velocity -= normal * MathF.Min(Vector3.Dot(normal, velocity), 0);
        }
        return p;
    }

    // particleCurve in motion.glsl.
    internal static float Curve(Vector4 keys, float t)
    {
        float x = Math.Clamp(t, 0, 1) * 3;
        int segment = Math.Min((int)x, 2);
        return float.Lerp(keys[segment], keys[segment + 1], x - segment);
    }

    // The packed heat curve of a puff at a share of its life, as in puff.glsl.
    internal static float HeatAt(float packed, float t)
    {
        uint bits = (uint)packed;
        return bits == 0 ? 0 : Curve(new Vector4(bits & 63, bits >> 6 & 63, bits >> 12 & 63, bits >> 18 & 63) / 63, t);
    }

    internal static bool IsPuff(SurfaceShader shader) => LazyPuff.IsValueCreated && ReferenceEquals(shader, LazyPuff.Value);

    /// <summary>Every live particle at <paramref name="time"/>.</summary>
    public IEnumerable<ParticleSample> Particles(float time)
    {
        for (int i = 0; i < UsedSlots; i++)
            if (Sample(i, time) is { } sample) yield return sample;
    }

    internal DynamicInstances Pool => _pool;

    // Distance factors of linear drag after t seconds, as in the GPU program: E = (1 - exp(-k t)) / k, F = (t - E) / k.
    internal static (float E, float F) DragFactors(float k, float t)
    {
        float kt = k * t;
        if (kt < .01f)
            return (t * (1 - kt * (.5f - kt * (1f / 6 - kt / 24))), t * t * (.5f - kt * (1f / 6 - kt * (1f / 24 - kt / 120))));
        float e = (1 - MathF.Exp(-kt)) / k;
        return (e, (t - e) / k);
    }

    private static (double E, double F) DragFactors(double k, double t)
    {
        double kt = k * t;
        if (kt < 1e-4) return (t * (1 - kt * .5), t * t * (.5 - kt / 6));
        double e = (1 - Math.Exp(-kt)) / k;
        return (e, (t - e) / k);
    }

    private void Rewind()
    {
        for (int i = 0; i < UsedSlots; i++) _pool[i] = default;
        _deaths.AsSpan(0, UsedSlots).Fill(float.NegativeInfinity);
        if (_blocks != null) Array.Clear(_blocks);
        _index = _continuous = 0;
        _burst = _written = 0;
        Overwritten = 0;
        _time = _lastTime = Start;
        _lastPosition = Position;
        _boundsDirty = true;
        _path.Clear();
        _pathStart = 0;
        _pathCut = false;
    }

    // Keyed random numbers in [0, 1): the same seed, index and channel always give the same value.
    internal static float Unit(uint seed, long index, uint channel)
    {
        uint h = seed * 0x9E3779B9u ^ (uint)index * 0x85EBCA6Bu ^ (uint)(index >> 32) * 0x27D4EB2Fu ^ channel * 0xC2B2AE35u;
        h ^= h >> 16; h *= 0x7FEB352Du;
        h ^= h >> 15; h *= 0x846CA68Bu;
        h ^= h >> 16;
        return (h >> 8) * (1f / 16777216);
    }

    private void Spawn(float at, float now)
    {
        long n = _index++;
        var e = Effect;
        if (Detail < 1 && Unit(Seed, n, 0) >= Detail) return;
        float life = e.Lifetime.At(Unit(Seed, n, 1));
        if (at + life <= now) return;
        float span = now - _lastTime;
        float blend = span > 0 ? Math.Clamp((at - _lastTime) / span, 0, 1) : 1;
        var origin = Vector3.Lerp(_lastPosition, Position, blend) + ShapeOffset(n);
        var velocity = ConeDirection(n) * e.Speed.At(Unit(Seed, n, 7));
        float size = e.Size.At(Unit(Seed, n, 8));
        var accel = e.Gravity + e.Drag * Wind;
        float contact = life;
        var bounce = Vector3.Zero;
        if (e.Collision is { } plane && Contact(origin, velocity, accel, e.Drag, life, plane) is { } hit)
        {
            if (plane.Kill) contact = life = hit.Time;
            else (contact, bounce) = (hit.Time, hit.Bounce);
        }
        int slot = (int)(_written++ % _values.Length);
        if (_deaths[slot] > at) Overwritten++;
        _deaths[slot] = at + life;
        _pool[slot] = new Instance(new Matrix4x4(
            origin.X, origin.Y, origin.Z, at,
            velocity.X, velocity.Y, velocity.Z, life,
            accel.X, accel.Y, accel.Z, contact,
            bounce.X, bounce.Y, bounce.Z, PackColor(e.EndColor)), new Vector4(e.StartColor, size));
        if (_data != null)
        {
            _data[slot] = new(at, life, Unit(Seed, n, 9), e.Look == ParticleLook.Haze ? e.Bend : PackHeat(e.Heat));
            InstanceData.MarkChanged(_data);
        }
        var (min, max) = Extent(origin, velocity, accel, contact, bounce, life, size * e.SizeCurve.Max);
        _min[slot] = min;
        _max[slot] = max;
        if (_blocks != null) _blocks[slot / BlockSize].Expires = float.NegativeInfinity;
        _boundsDirty = true;
    }

    private Vector3 ShapeOffset(long n)
    {
        var s = Effect.ShapeSize;
        float u = Unit(Seed, n, 2), v = Unit(Seed, n, 3), w = Unit(Seed, n, 4);
        switch (Effect.Shape)
        {
            case ParticleShape.Sphere:
                float z = 2 * v - 1, angle = MathF.Tau * w, ring = MathF.Sqrt(MathF.Max(0, 1 - z * z));
                return new Vector3(ring * MathF.Cos(angle), z, ring * MathF.Sin(angle)) * (s.X * MathF.Cbrt(u));
            case ParticleShape.Box:
                return new Vector3(2 * u - 1, 2 * v - 1, 2 * w - 1) * s;
            case ParticleShape.Disc:
                float r = s.X * MathF.Sqrt(u), a = MathF.Tau * v;
                return new Vector3(r * MathF.Cos(a), 0, r * MathF.Sin(a));
            default:
                return Vector3.Zero;
        }
    }

    // A direction uniformly distributed over the solid angle of the launch cone.
    private Vector3 ConeDirection(long n)
    {
        var axis = Vector3.Normalize(Effect.Direction);
        float cos = 1 - Unit(Seed, n, 5) * (1 - MathF.Cos(Effect.Spread));
        float sin = MathF.Sqrt(MathF.Max(0, 1 - cos * cos));
        float phi = MathF.Tau * Unit(Seed, n, 6);
        var helper = MathF.Abs(axis.Y) < .99f ? Vector3.UnitY : Vector3.UnitX;
        var tangent = Vector3.Normalize(Vector3.Cross(helper, axis));
        var bitangent = Vector3.Cross(axis, tangent);
        return axis * cos + (tangent * MathF.Cos(phi) + bitangent * MathF.Sin(phi)) * sin;
    }

    // The first time the particle reaches the plane from its front, and its velocity after the bounce.
    private static (float Time, Vector3 Bounce)? Contact(Vector3 p0, Vector3 v0, Vector3 a, float drag, float life,
        ParticleCollision plane)
    {
        var n = plane.Normal;
        double Height(double t)
        {
            var (e, f) = DragFactors((double)drag, t);
            return Vector3.Dot(n, p0) + Vector3.Dot(n, v0) * e + Vector3.Dot(n, a) * f - plane.Offset;
        }
        if (Height(0) <= 0) return null;
        const int Steps = 64;
        double step = life / (double)Steps, lo = 0, hi = -1;
        for (int i = 1; i <= Steps; i++)
        {
            if (Height(i * step) <= 0)
            {
                lo = (i - 1) * step;
                hi = i * step;
                break;
            }
        }
        if (hi < 0) return null;
        for (int i = 0; i < 40; i++)
        {
            double mid = (lo + hi) * .5;
            if (Height(mid) > 0) lo = mid; else hi = mid;
        }
        float time = (float)hi;
        var (ce, _) = DragFactors((double)drag, hi);
        var velocity = v0 * MathF.Exp(-drag * time) + a * (float)ce;
        float normal = Vector3.Dot(velocity, n);
        if (normal < 0)
        {
            var along = velocity - n * normal;
            velocity = along * (1 - plane.Friction) - n * (normal * plane.Restitution);
        }
        return (time, velocity);
    }

    // World bounds of one particle's whole life, including its quad and the slide along the plane.
    private (Vector3 Min, Vector3 Max) Extent(Vector3 p0, Vector3 v0, Vector3 a, float contact, Vector3 bounce, float life, float size)
    {
        float k = Effect.Drag;
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        Segment(p0, v0, a, k, MathF.Min(contact, life), ref min, ref max);
        if (contact < life)
        {
            var (ce, cf) = DragFactors((double)k, contact);
            var hit = p0 + v0 * (float)ce + a * (float)cf;
            var (sMin, sMax) = (new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));
            Segment(hit, bounce, a, k, life - contact, ref sMin, ref sMax);
            min = Vector3.Min(min, sMin);
            max = Vector3.Max(max, sMax);
            if (Effect.Collision is { } plane)
            {
                // The slide is the segment pushed onto the plane: inside the box of its projected corners.
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? sMin.X : sMax.X, (i & 2) == 0 ? sMin.Y : sMax.Y, (i & 4) == 0 ? sMin.Z : sMax.Z);
                    float below = Vector3.Dot(plane.Normal, corner) - plane.Offset;
                    if (below < 0) corner -= plane.Normal * below;
                    min = Vector3.Min(min, corner);
                    max = Vector3.Max(max, corner);
                }
            }
        }
        // A particle that starts in front of the plane stays there. An axis-aligned plane clips the box exactly.
        if (Effect.Collision is { } floor && Vector3.Dot(floor.Normal, p0) - floor.Offset > 0)
        {
            var n = floor.Normal;
            for (int axis = 0; axis < 3; axis++)
            {
                if (MathF.Abs(MathF.Abs(n[axis]) - 1) > 1e-6f) continue;
                float edge = floor.Offset / n[axis];
                if (n[axis] > 0) min[axis] = MathF.Max(min[axis], edge);
                else max[axis] = MathF.Min(max[axis], edge);
            }
        }
        // A quad reaches half its width sideways and, stretched, two and a half widths along its motion.
        float pad = size * (Effect.Stretch > 0 ? 2.6f : .75f) + 1e-3f;
        var margin = new Vector3(pad) + (Vector3.Abs(min) + Vector3.Abs(max)) * 1e-5f;
        return (min - margin, max + margin);
    }

    private static void Segment(Vector3 p0, Vector3 v0, Vector3 a, float k, float duration, ref Vector3 min, ref Vector3 max)
    {
        void Include(double t, ref Vector3 lo, ref Vector3 hi)
        {
            var (e, f) = DragFactors((double)k, t);
            var p = p0 + v0 * (float)e + a * (float)f;
            lo = Vector3.Min(lo, p);
            hi = Vector3.Max(hi, p);
        }
        Include(0, ref min, ref max);
        Include(duration, ref min, ref max);
        // Each coordinate has at most one turning point, where its velocity crosses zero.
        for (int axis = 0; axis < 3; axis++)
        {
            double v = v0[axis], acc = a[axis], t = -1;
            if (k < 1e-6f) { if (acc != 0) t = -v / acc; }
            else
            {
                double terminal = acc / k, gap = v - terminal;
                if (gap != 0)
                {
                    double ratio = -terminal / gap;
                    if (ratio is > 0 and < 1) t = -Math.Log(ratio) / k;
                }
            }
            if (t > 0 && t < duration) Include(t, ref min, ref max);
        }
    }

    private void RefreshBounds()
    {
        BoundsSlotsVisited = 0;
        if (!_boundsDirty && _time < _boundsExpire) return;
        int slots = UsedSlots;
        var bounds = new BoundsBlock { Expires = float.PositiveInfinity };
        if (_blocks == null)
            bounds = ScanBounds(0, slots);
        else
        {
            for (int start = 0; start < slots; start += BlockSize)
            {
                ref var block = ref _blocks[start / BlockSize];
                if (_time >= block.Expires) block = ScanBounds(start, Math.Min(start + BlockSize, slots));
                if (block.Alive == 0) continue;
                bounds.Min = bounds.Alive == 0 ? block.Min : Vector3.Min(bounds.Min, block.Min);
                bounds.Max = bounds.Alive == 0 ? block.Max : Vector3.Max(bounds.Max, block.Max);
                bounds.Alive += block.Alive;
                bounds.Expires = MathF.Min(bounds.Expires, block.Expires);
            }
        }
        (_boundsMin, _boundsMax, _boundsExpire, _alive, _boundsDirty) = (bounds.Min, bounds.Max, bounds.Expires, bounds.Alive, false);
    }

    private BoundsBlock ScanBounds(int start, int end)
    {
        BoundsSlotsVisited += end - start;
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        float expire = float.PositiveInfinity;
        int alive = 0;
        for (int i = start; i < end; i++)
        {
            if (_deaths[i] <= _time) continue;
            alive++;
            min = Vector3.Min(min, _min[i]);
            max = Vector3.Max(max, _max[i]);
            expire = MathF.Min(expire, _deaths[i]);
        }
        return new BoundsBlock { Min = min, Max = max, Expires = expire, Alive = alive };
    }

    // Four heats of six bits each, exact in a float.
    internal static float PackHeat(ParticleCurve heat)
    {
        static uint Six(float h) => (uint)MathF.Round(Math.Clamp(h, 0, 1) * 63);
        return Six(heat.Start) | Six(heat.First) << 6 | Six(heat.Second) << 12 | Six(heat.End) << 18;
    }

    // Three channels as squared bytes up to MaxEndColor, exact in a float: r + 256 g + 65536 b.
    internal static float PackColor(Vector3 color)
    {
        static uint Byte(float c) => (uint)MathF.Round(MathF.Sqrt(Math.Clamp(c, 0, ParticleEffect.MaxEndColor) / ParticleEffect.MaxEndColor) * 255);
        return Byte(color.X) | Byte(color.Y) << 8 | Byte(color.Z) << 16;
    }

    internal static Vector3 UnpackColor(float packed)
    {
        uint bits = (uint)packed;
        var c = new Vector3(bits & 255, (bits >> 8) & 255, (bits >> 16) & 255) / 255;
        return c * c * ParticleEffect.MaxEndColor;
    }

    private static void CheckFinite(Vector3 v, string name)
    {
        if (!float.IsFinite(v.X) || !float.IsFinite(v.Y) || !float.IsFinite(v.Z))
            throw new ArgumentOutOfRangeException(name, "Expected a finite vector.");
    }

    private static SurfaceShader LoadShader(string name)
    {
        using var stream = typeof(ParticleEmitter).Assembly.GetManifestResourceStream($"Mantis.Rendering.{name}.surface.gz")
            ?? throw new InvalidOperationException($"Mantis.Rendering is missing its {name} program.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        return SurfaceShader.Load(gzip);
    }
}
