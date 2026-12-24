using System.IO.Compression;
using System.Numerics;

namespace Mantis.Rendering;

/// <summary>What an <see cref="ImpactEffects"/> set draws at its current time.</summary>
/// <param name="Events">Recorded events.</param>
/// <param name="Active">Events with at least one layer other than the decal still running.</param>
/// <param name="Trails">Projectile trails drawn.</param>
/// <param name="Ribbons">Ribbons drawn.</param>
/// <param name="Emitters">Particle emitters running.</param>
/// <param name="Particles">Live particles of those emitters.</param>
/// <param name="Debris">Debris pieces drawn.</param>
/// <param name="Decals">Decals held by the set, including those still waiting for their target.</param>
/// <param name="Distortions">Shock rings drawn.</param>
public readonly record struct ImpactStats(int Events, int Active, int Trails, int Ribbons, int Emitters, int Particles,
    int Debris, int Decals, int Distortions);

/// <summary>
/// Rebuilds trails, ribbons, particles, decals, debris, distortion and a flash from recorded <see cref="ImpactEvent"/>s.
/// Every layer is a function of the event and the scene seconds: <see cref="Advance"/> can jump forward or back and
/// <see cref="Draw"/> can follow any camera, and the frame is the same as after continuous playback. Each event ID is
/// drawn at most once however often gameplay records it, so a replay that records the impact again after a seek does
/// not duplicate it. See docs/impacts.md.
/// </summary>
public sealed class ImpactEffects
{
    /// <summary>Ticks per second for decal fades and lifetimes, the engine's fixed simulation rate.</summary>
    public const int TickRate = 60;
    /// <summary>Segments along each trail and ribbon.</summary>
    public const int Segments = 10;

    private static readonly Lazy<SurfaceShader> LazyRibbon = new(() => Load("ribbon"));
    private static readonly Lazy<SurfaceShader> LazyDistortion = new(() => Load("distortion"));
    private static readonly Lazy<ShaderMaterial> GlowMaterial = new(() => RibbonShader.CreateMaterial(
        new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add }));
    private static readonly Lazy<ShaderMaterial> SmokeMaterial = new(() => RibbonShader.CreateMaterial(
        new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix }));
    // The ring replaces the world behind it, so it draws before the other transparent layers and lets smoke cover it.
    private static readonly Lazy<ShaderMaterial> RingMaterial = new(() => DistortionShader.CreateMaterial(
        new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Fog = false, Order = -1 }));
    private static readonly Instance[] Identity = [new(Matrix4x4.Identity, Vector4.One)];
    private static readonly Vertex[] Quad =
    [
        new(new(-.5f, -.5f, 0), Vector3.Zero, Vector4.One, new(0, 1)),
        new(new(.5f, -.5f, 0), Vector3.Zero, Vector4.One, new(1, 1)),
        new(new(.5f, .5f, 0), Vector3.Zero, Vector4.One, new(1, 0)),
        new(new(-.5f, .5f, 0), Vector3.Zero, Vector4.One, new(0, 0)),
    ];
    private static readonly uint[] QuadIndices = [0, 1, 2, 0, 2, 3];
    private static readonly Lazy<Mesh> RingMesh = new(() => new Mesh(Quad, QuadIndices) { Shading = RingMaterial.Value });

    private sealed class Running(ImpactEvent e, ImpactEffect effect, ParticleEffect[] particles)
    {
        public readonly ImpactEvent Event = e;
        public readonly ImpactEffect Effect = effect;
        public readonly ParticleEffect[] Particles = particles;
        public readonly ParticleEmitter?[] Emitters = new ParticleEmitter?[particles.Length];
        public readonly float Start = e.Time - effect.Lead, End = e.Time + effect.Span;
        public Mesh? Trail, Ribbons;
        public DynamicInstances? Debris, Ring;
        public bool Held;
        public bool DecalPlaced;
        public Decal? Decal;

        public bool Runs(float seconds) => seconds >= Start && seconds < End;
    }

    private readonly Dictionary<ulong, Running> _events = [];
    private readonly List<Running> _order = []; // By time, then by ID.
    private readonly List<Running> _held = []; // Those with emitters or buffers.
    private readonly List<Running> _waiting = []; // Those whose decal is not placed, in the same order.
    private float _lead, _span; // The longest of any event so far.
    private float _lastDecal = float.NegativeInfinity; // The latest event with a placed decal.
    private readonly DecalSet _decals;
    private float _time = float.NaN;
    private bool _rebuildDecals;
    private readonly Vector3[] _points = new Vector3[Segments + 1];

    /// <param name="decals">Most decals that stay at full lifetime, as in <see cref="DecalSet"/>.</param>
    /// <param name="detail">
    /// Fraction of ribbons, debris pieces and particles to keep, from just above 0 to 1. The same subset is kept for every
    /// seed, as in <see cref="ParticleEmitter"/>. Use it for cheap reviews.
    /// </param>
    public ImpactEffects(int decals = 32, float detail = 1)
    {
        if (!(detail is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(detail), "Expected a detail in (0, 1].");
        _decals = new DecalSet(decals);
        Detail = detail;
    }

    /// <summary>The engine's prepared trail and ribbon program.</summary>
    public static SurfaceShader RibbonShader => LazyRibbon.Value;
    /// <summary>The engine's prepared shock ring program. It reads the opaque world's color.</summary>
    public static SurfaceShader DistortionShader => LazyDistortion.Value;

    public float Detail { get; }
    /// <summary>Air velocity for particles spawned from now on. Only particle effects with drag follow it.</summary>
    public Vector3 Wind { get; set; }
    /// <summary>The scene seconds of the last <see cref="Advance"/>, or NaN before the first.</summary>
    public float Time => _time;
    /// <summary>Recorded events.</summary>
    public int Count => _events.Count;
    /// <summary>The decals of every event, for inspection. Do not add to or remove from it.</summary>
    public DecalSet Decals => _decals;

    /// <summary>
    /// Record an event with the effect that draws it. Returns false and changes nothing when the ID is already recorded
    /// with the same event and effect, so gameplay can record its events again after every seek or reset. Recording a
    /// different event or effect under a known ID throws. Record an event no later than <see cref="ImpactEffect.Lead"/>
    /// seconds before it happens to see its trail.
    /// </summary>
    public bool Record(in ImpactEvent impact, ImpactEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        if (_events.TryGetValue(impact.Id, out var known))
        {
            if (known.Event == impact && ReferenceEquals(known.Effect, effect)) return false;
            throw new ArgumentException($"Impact {impact.Id} is already recorded with a different event or effect.", nameof(impact));
        }
        impact.Validate();
        effect.Validate();
        var normal = Vector3.Normalize(impact.Normal);
        var turn = Align(normal);
        var particles = new ParticleEffect[effect.Particles.Count];
        for (int i = 0; i < particles.Length; i++)
        {
            var p = effect.Particles[i];
            particles[i] = p.Align ? p.Effect with { Direction = Vector3.Transform(p.Effect.Direction, turn) } : p.Effect;
        }
        var running = new Running(impact with { Normal = normal }, effect, particles);
        _events.Add(impact.Id, running);
        Insert(_order, running);
        if (effect.Decal != null) Insert(_waiting, running);
        (_lead, _span) = (MathF.Max(_lead, effect.Lead), MathF.Max(_span, effect.Span));
        if (effect.Decal != null && !float.IsNaN(_time) && _time >= impact.Time) _rebuildDecals = true;
        return true;

        static void Insert(List<Running> list, Running running)
        {
            int at = list.Count;
            while (at > 0 && Before(running, list[at - 1])) at--;
            list.Insert(at, running);
        }
    }

    /// <summary>Forget an event and its decal, for example when gameplay drops it after loading a different save.</summary>
    public bool Remove(ulong id)
    {
        if (!_events.Remove(id, out var running)) return false;
        _order.Remove(running);
        _held.Remove(running);
        _waiting.Remove(running);
        if (running.Decal != null) _rebuildDecals = true;
        return true;
    }

    /// <summary>
    /// Forget the events that <paramref name="gone"/> selects and return how many there were. Call it when the game goes
    /// back to an earlier tick, for the events it recorded after that tick.
    /// </summary>
    public int RemoveWhere(Predicate<ImpactEvent> gone)
    {
        ArgumentNullException.ThrowIfNull(gone);
        int before = _events.Count;
        foreach (var running in _order.ToArray())
            if (gone(running.Event)) Remove(running.Event.Id);
        return before - _events.Count;
    }

    /// <summary>Forget every event and decal.</summary>
    public void Clear()
    {
        _events.Clear();
        _order.Clear();
        _held.Clear();
        _waiting.Clear();
        _decals.Clear();
        _rebuildDecals = false;
        (_lead, _span, _lastDecal) = (0, 0, float.NegativeInfinity);
    }

    // The part of _order that can run at a time. A little more is included for rounding, so test each event as well.
    private (int From, int To) Near(float seconds)
    {
        double margin = .001 + Math.Abs((double)seconds) * 1e-6;
        return (FirstAfter((double)seconds - _span - margin), FirstAfter((double)seconds + _lead + margin));

        int FirstAfter(double time)
        {
            int low = 0, high = _order.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (_order[middle].Event.Time > time) high = middle;
                else low = middle + 1;
            }
            return low;
        }
    }

    private void Hold(Running r)
    {
        if (r.Held) return;
        r.Held = true;
        _held.Add(r);
    }

    private static bool Before(Running a, Running b) =>
        a.Event.Time != b.Event.Time ? a.Event.Time < b.Event.Time : a.Event.Id < b.Event.Id;

    /// <summary>
    /// Move every event to <paramref name="seconds"/>, forward or back. Emitters start and stop with their windows and
    /// rebuild after a seek. After a step back over a decal's start or end, every decal is placed again in event order on
    /// the next <see cref="Draw"/>.
    /// </summary>
    public void Advance(float seconds)
    {
        if (!float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds), "Expected finite seconds.");
        _time = seconds;
        _held.RemoveAll(r =>
        {
            if (r.Runs(seconds)) return false;
            r.Trail = r.Ribbons = null;
            r.Debris = r.Ring = null;
            Array.Clear(r.Emitters);
            r.Held = false;
            return true;
        });
        var (from, to) = Near(seconds);
        for (int n = from; n < to; n++)
        {
            var r = _order[n];
            var e = r.Event;
            for (int i = 0; i < r.Particles.Length; i++)
            {
                var p = r.Effect.Particles[i];
                float start = e.Time + p.Delay;
                if (seconds < start || seconds >= start + p.Span)
                {
                    r.Emitters[i] = null;
                    continue;
                }
                var emitter = r.Emitters[i] ??= new ParticleEmitter(r.Particles[i], EmitterSeed(e, i), e.Position + e.Normal * p.Lift,
                    start, Detail);
                emitter.Wind = Wind;
                emitter.Advance(seconds);
                Hold(r);
            }
        }
        if (seconds < _lastDecal || Tick(seconds) < _decals.LastEnd) _rebuildDecals = true;
        if (!_rebuildDecals) return;
        _decals.Clear();
        _waiting.Clear();
        _lastDecal = float.NegativeInfinity;
        foreach (var r in _order)
        {
            r.DecalPlaced = false;
            r.Decal = null;
            if (r.Effect.Decal != null) _waiting.Add(r);
        }
        _rebuildDecals = false;
    }

    private static uint EmitterSeed(in ImpactEvent e, int index) =>
        e.Seed * 0x9E3779B9u ^ (uint)e.Id * 0x85EBCA6Bu ^ (uint)(e.Id >> 32) * 0xC2B2AE35u ^ (uint)(index + 1) * 0x27D4EB2Fu;

    /// <summary>
    /// Add every layer that is visible at the current time to <paramref name="scene"/>: trails and ribbons turned toward
    /// the scene's eye, particle emitters, debris, shock rings and the decals. The scene needs
    /// <see cref="Scene.Lighting"/> with the eye and the same seconds, and the decal targets already added. Call it once
    /// per frame, after the frame's other batches and any <see cref="Scene.SortTransparent"/>.
    /// </summary>
    public void Draw(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (float.IsNaN(_time)) throw new InvalidOperationException("Call Advance before Draw.");
        if (scene.Lighting is not { } lighting) throw new InvalidOperationException("Impact effects need Scene.Lighting for the eye.");
        var eye = new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z);
        float t = _time;
        var (from, to) = Near(t);
        for (int n = from; n < to; n++)
        {
            var r = _order[n];
            if (!r.Runs(t)) continue;
            Hold(r);
            var fx = r.Effect;
            if (fx.Trail is { } trail && r.Event.Velocity != Vector3.Zero)
            {
                r.Trail ??= Strips(1, trail.Look);
                if (WriteTrail(r, trail, eye, t) is { } bounds)
                    scene.Batches.Add(new Batch(r.Trail, Identity) { Passes = RenderPass.Transparent, Bounds = bounds });
            }
            if (fx.Ribbons is { } ribbons)
            {
                r.Ribbons ??= Strips(ribbons.Count, ribbons.Look);
                if (WriteRibbons(r, ribbons, eye, t, out _) is { } bounds)
                    scene.Batches.Add(new Batch(r.Ribbons, Identity) { Passes = RenderPass.Transparent, Bounds = bounds });
            }
            if (fx.Debris is { } debris)
            {
                r.Debris ??= new DynamicInstances(debris.Count);
                if (WriteDebris(r, debris, t) > 0)
                    scene.Batches.Add(r.Debris.Bind(debris.Mesh, debris.Passes));
            }
            if (fx.Distortion is { } ring && Ring(r, ring, t) is { } instance)
            {
                r.Ring ??= new DynamicInstances(1);
                r.Ring[0] = Billboard(instance, ring, scene.ViewProjection, eye, r.Event);
                scene.Batches.Add(r.Ring.Bind(RingMesh.Value, RenderPass.Transparent));
            }
            // Haze replaces the world behind it, so it draws before the other particles.
            foreach (var emitter in r.Emitters)
                if (emitter?.Effect.Look == ParticleLook.Haze) emitter.Draw(scene);
            foreach (var emitter in r.Emitters)
                if (emitter?.Effect.Look != ParticleLook.Haze) emitter?.Draw(scene);
        }
        PlaceDecals(scene);
        _decals.Submit(scene, Tick(t));
    }

    private static int Tick(float seconds) => (int)MathF.Round(seconds * TickRate);

    private readonly Dictionary<string, Batch?> _targets = [];

    private void PlaceDecals(Scene scene)
    {
        int due = 0;
        while (due < _waiting.Count && _waiting[due].Event.Time <= _time) due++;
        if (due == 0) return;
        _targets.Clear();
        int kept = 0;
        string? name = null;
        Batch? target = null;
        for (int i = 0; i < due; i++)
        {
            var r = _waiting[i];
            var decal = r.Effect.Decal!;
            if (!ReferenceEquals(decal.Target, name) && !_targets.TryGetValue(name = decal.Target, out target)) _targets.Add(name, target = Find(name));
            // The target may be culled this frame. Try again on the next one.
            if (target is not { } surface)
            {
                _waiting[kept++] = r;
                continue;
            }
            var e = r.Event;
            float angle = decal.Turn ? ParticleEmitter.Unit(e.Seed, (long)e.Id, 40) * MathF.Tau : 0;
            var box = new DecalBox(e.Position, e.Normal, new(decal.Size, decal.Depth), angle);
            r.Decal = _decals.Add(surface, box, decal.Material, Tick(e.Time));
            r.DecalPlaced = true;
            _lastDecal = MathF.Max(_lastDecal, e.Time);
        }
        _waiting.RemoveRange(kept, due - kept);
        _targets.Clear();

        Batch? Find(string id)
        {
            foreach (var batch in scene.Batches)
                if (batch.Id == id && (batch.Passes & RenderPass.Color) != 0 && batch.Instances.Length > 0
                    && !DecalProjector.IsDecal(batch.Mesh)) return batch;
            return null;
        }
    }

    /// <summary>
    /// The brightest impact flash at the current time, as a <see cref="Lighting.Flash"/> value: world position and
    /// intensity. Zero when no flash is lit.
    /// </summary>
    public Vector4 Flash()
    {
        var best = Vector4.Zero;
        var (from, to) = Near(_time);
        for (int n = from; n < to; n++)
        {
            var r = _order[n];
            if (r.Effect.Flash is not { } flash) continue;
            float age = _time - r.Event.Time;
            if (!(age >= 0 && age < flash.Duration)) continue;
            float fade = 1 - age / flash.Duration;
            float intensity = flash.Intensity * fade * fade;
            if (intensity > best.W) best = new(r.Event.Position + r.Event.Normal * flash.Lift, intensity);
        }
        return best;
    }

    /// <summary>
    /// The lights of every blast that still glows at the current time, for <see cref="Scene.LocalLights"/>. Empty when none
    /// does. Unlike <see cref="Flash"/>, they light PBR surfaces and lit smoke, and several can glow at once.
    /// </summary>
    public IReadOnlyList<LocalLight> Lights()
    {
        List<LocalLight>? lights = null;
        var (from, to) = Near(_time);
        for (int n = from; n < to; n++)
        {
            var r = _order[n];
            if (r.Effect.Light is not { } light) continue;
            float age = _time - r.Event.Time;
            if (!(age >= 0 && age < light.Duration)) continue;
            float fade = 1 - age / light.Duration;
            (lights ??= []).Add(LocalLight.Point(r.Event.Position + r.Event.Normal * light.Lift, light.Intensity * (fade * fade), light.Range,
                light.Shadows));
        }
        return lights ?? (IReadOnlyList<LocalLight>)[];
    }

    /// <summary>What the set draws at the current time. Counts the same after a seek as after continuous playback.</summary>
    public ImpactStats Stats()
    {
        int active = 0, trails = 0, ribbons = 0, emitters = 0, particles = 0, debris = 0, rings = 0;
        float t = _time;
        var (from, to) = Near(t);
        for (int n = from; n < to; n++)
        {
            var r = _order[n];
            if (!r.Runs(t)) continue;
            active++;
            var e = r.Event;
            if (r.Effect.Trail is { } trail && e.Velocity != Vector3.Zero && TrailSpan(e, trail, t) is not null) trails++;
            if (r.Effect.Ribbons is { } kind)
                for (int k = 0; k < kind.Count; k++)
                    if (RibbonAge(e, kind, k, t) is not null) ribbons++;
            foreach (var emitter in r.Emitters)
            {
                if (emitter == null) continue;
                emitters++;
                particles += emitter.Alive(t);
            }
            if (r.Effect.Debris is { } chips)
                for (int k = 0; k < chips.Count; k++)
                    if (Kept(e, k, 29) && Piece(e, chips, k, t) is not null) debris++;
            if (r.Effect.Distortion is { } ring && Ring(r, ring, t) is not null) rings++;
        }
        return new(_events.Count, active, trails, ribbons, emitters, particles, debris, _decals.Decals.Count, rings);
    }

    /// <summary>The running particle emitters of event <paramref name="id"/>, for inspection.</summary>
    public IEnumerable<ParticleEmitter> Emitters(ulong id)
    {
        if (!_events.TryGetValue(id, out var r)) yield break;
        foreach (var emitter in r.Emitters)
            if (emitter != null) yield return emitter;
    }

    // Trails and ribbons --------------------------------------------------------------------------------------------

    private static Mesh Strips(int count, ImpactLook look)
    {
        int columns = (Segments + 1) * 2;
        var vertices = new Vertex[count * columns];
        var indices = new uint[count * Segments * 6];
        int n = 0;
        for (int s = 0; s < count; s++)
            for (int j = 0; j < Segments; j++)
            {
                uint a = (uint)(s * columns + j * 2);
                indices[n++] = a; indices[n++] = a + 1; indices[n++] = a + 3;
                indices[n++] = a; indices[n++] = a + 3; indices[n++] = a + 2;
            }
        var material = look == ImpactLook.Glow ? GlowMaterial.Value : SmokeMaterial.Value;
        return new Mesh(vertices, indices) { Shading = material };
    }

    private static (float Tail, float Head)? TrailSpan(in ImpactEvent e, ImpactTrail trail, float t)
    {
        float head = MathF.Min(t, e.Time), tail = MathF.Max(t - trail.Length, e.Time - trail.Lead);
        return t >= e.Time - trail.Lead && tail < head ? (tail, head) : null;
    }

    private BatchBounds? WriteTrail(Running r, ImpactTrail trail, Vector3 eye, float t)
    {
        var e = r.Event;
        var vertices = r.Trail!.Vertices;
        var bounds = Empty;
        if (TrailSpan(e, trail, t) is { } span)
        {
            for (int j = 0; j <= Segments; j++)
            {
                float at = span.Tail + (span.Head - span.Tail) * j / Segments;
                _points[j] = e.Position - e.Velocity * (e.Time - at);
            }
            WriteStrip(vertices, 0, trail.Width, trail.HeadColor, trail.TailColor, trail.Opacity, eye, ref bounds);
        }
        else Hide(vertices, 0, e.Position);
        r.Trail.MarkVerticesChanged();
        return bounds.Min.X <= bounds.Max.X ? bounds : null;
    }

    private bool Kept(in ImpactEvent e, int index, uint channel) =>
        Detail >= 1 || ParticleEmitter.Unit(e.Seed ^ (uint)e.Id, index, channel) < Detail;

    // The ribbon's age and life, or null while it is not drawn.
    private (float Age, float Life)? RibbonAge(in ImpactEvent e, ImpactRibbons kind, int k, float t)
    {
        if (!Kept(e, k, 19)) return null;
        float life = kind.Lifetime.At(Unit(e, k, 21));
        float age = t - e.Time;
        return age >= 0 && age < life ? (age, life) : null;
    }

    private BatchBounds? WriteRibbons(Running r, ImpactRibbons kind, Vector3 eye, float t, out int drawn)
    {
        var e = r.Event;
        var vertices = r.Ribbons!.Vertices;
        var bounds = Empty;
        drawn = 0;
        for (int k = 0; k < kind.Count; k++)
        {
            if (RibbonAge(e, kind, k, t) is not { } life)
            {
                Hide(vertices, k, e.Position);
                continue;
            }
            var velocity = Cone(e.Normal, kind.Spread, Unit(e, k, 22), Unit(e, k, 23)) * kind.Speed.At(Unit(e, k, 24));
            float tail = MathF.Max(0, life.Age - kind.Length);
            for (int j = 0; j <= Segments; j++)
            {
                float at = tail + (life.Age - tail) * j / Segments;
                var (de, df) = ParticleEmitter.DragFactors(kind.Drag, at);
                _points[j] = e.Position + velocity * de + kind.Gravity * df;
            }
            WriteStrip(vertices, k, kind.Width, kind.HeadColor, kind.TailColor, kind.Opacity * (1 - life.Age / life.Life), eye, ref bounds);
            drawn++;
        }
        r.Ribbons.MarkVerticesChanged();
        return drawn > 0 ? bounds : null;
    }

    private static readonly BatchBounds Empty = new(new(float.PositiveInfinity), new(float.NegativeInfinity));

    // A strip through _points from the tail (0) to the head (Segments), turned toward the eye. It narrows and fades to
    // nothing at the tail.
    private void WriteStrip(Vertex[] vertices, int strip, float width, Vector3 head, Vector3 tail, float opacity, Vector3 eye,
        ref BatchBounds bounds)
    {
        int start = strip * (Segments + 1) * 2;
        var previous = Vector3.UnitY;
        for (int j = 0; j <= Segments; j++)
        {
            var p = _points[j];
            var tangent = _points[Math.Min(j + 1, Segments)] - _points[Math.Max(j - 1, 0)];
            if (tangent.LengthSquared() < 1e-14f) tangent = previous;
            previous = tangent;
            var side = Vector3.Cross(tangent, eye - p);
            if (side.LengthSquared() < 1e-14f) side = Vector3.Cross(tangent, MathF.Abs(tangent.Y) < .9f * tangent.Length() ? Vector3.UnitY : Vector3.UnitX);
            float u = j / (float)Segments;
            side = Vector3.Normalize(side) * (width * u * .5f);
            var color = new Vector4(Vector3.Lerp(tail, head, u), opacity * u);
            vertices[start + j * 2] = new(p - side, Vector3.Zero, color, new(0, u));
            vertices[start + j * 2 + 1] = new(p + side, Vector3.Zero, color, new(1, u));
            bounds = new(Vector3.Min(bounds.Min, Vector3.Min(p - side, p + side)), Vector3.Max(bounds.Max, Vector3.Max(p - side, p + side)));
        }
    }

    private static void Hide(Vertex[] vertices, int strip, Vector3 at)
    {
        int start = strip * (Segments + 1) * 2;
        for (int j = 0; j < (Segments + 1) * 2; j++) vertices[start + j] = new(at, Vector3.Zero, Vector4.Zero, Vector2.Zero);
    }

    private static float Unit(in ImpactEvent e, int index, uint channel) =>
        ParticleEmitter.Unit(e.Seed ^ (uint)e.Id * 0x632BE5ABu ^ (uint)(e.Id >> 32), index, channel);

    // A direction uniformly distributed over the solid angle of a cone around axis.
    private static Vector3 Cone(Vector3 axis, float spread, float u, float v)
    {
        float cos = 1 - u * (1 - MathF.Cos(spread));
        float sin = MathF.Sqrt(MathF.Max(0, 1 - cos * cos));
        float phi = MathF.Tau * v;
        var helper = MathF.Abs(axis.Y) < .99f ? Vector3.UnitY : Vector3.UnitX;
        var tangent = Vector3.Normalize(Vector3.Cross(helper, axis));
        var bitangent = Vector3.Cross(axis, tangent);
        return axis * cos + (tangent * MathF.Cos(phi) + bitangent * MathF.Sin(phi)) * sin;
    }

    // The rotation that takes +Y to the normal.
    private static Quaternion Align(Vector3 normal)
    {
        float d = Vector3.Dot(Vector3.UnitY, normal);
        if (d > .99999f) return Quaternion.Identity;
        if (d < -.99999f) return Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI);
        var axis = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, normal));
        return Quaternion.CreateFromAxisAngle(axis, MathF.Acos(d));
    }

    // Debris -------------------------------------------------------------------------------------------------------

    private int WriteDebris(Running r, ImpactDebris kind, float t)
    {
        var e = r.Event;
        int drawn = 0;
        for (int k = 0; k < kind.Count; k++)
        {
            if (Kept(e, k, 29) && Piece(e, kind, k, t) is { } piece)
            {
                r.Debris![k] = piece;
                drawn++;
            }
            else r.Debris![k] = new(Matrix4x4.CreateScale(0) * Matrix4x4.CreateTranslation(e.Position), Vector4.Zero);
        }
        return drawn;
    }

    /// <summary>
    /// The instance of debris piece <paramref name="index"/> of <paramref name="impact"/> at <paramref name="time"/>, or
    /// null before the impact and after the piece's life. Ignores <see cref="Detail"/>. For CPU review and tests.
    /// </summary>
    public static Instance? DebrisAt(in ImpactEvent impact, ImpactDebris debris, int index, float time)
    {
        ArgumentNullException.ThrowIfNull(debris);
        if ((uint)index >= (uint)debris.Count) throw new ArgumentOutOfRangeException(nameof(index));
        return Piece(impact with { Normal = Vector3.Normalize(impact.Normal) }, debris, index, time);
    }

    private static Instance? Piece(in ImpactEvent e, ImpactDebris kind, int k, float t)
    {
        float age = t - e.Time;
        float life = kind.Lifetime.At(Unit(e, k, 33));
        if (!(age >= 0 && age < life)) return null;
        float size = kind.Size.At(Unit(e, k, 30));
        var velocity = Cone(e.Normal, kind.Spread, Unit(e, k, 31), Unit(e, k, 32)) * kind.Speed.At(Unit(e, k, 34));
        var start = e.Position + e.Normal * (size * .5f);
        var g = kind.Gravity;
        Vector3 position;
        float moving = age;
        if (kind.Floor is { } floor)
        {
            float rest = floor + size * .5f;
            start.Y = MathF.Max(start.Y, rest);
            // First contact: the later root of y0 + vy t + g t^2 / 2 = rest, with g < 0.
            float a = .5f * g.Y, b = velocity.Y, c = start.Y - rest;
            float first = (-b - MathF.Sqrt(MathF.Max(0, b * b - 4 * a * c))) / (2 * a);
            if (age < first) position = start + velocity * age + g * (.5f * age * age);
            else
            {
                var hit = start + velocity * first + g * (.5f * first * first);
                hit.Y = rest;
                var bounce = new Vector3(velocity.X * (1 - kind.Friction), -(velocity.Y + g.Y * first) * kind.Restitution,
                    velocity.Z * (1 - kind.Friction));
                // Second contact: the piece settles where it lands again.
                float second = -2 * bounce.Y / g.Y;
                float after = MathF.Min(age - first, second);
                position = hit + bounce * after + g * (.5f * after * after);
                position.Y = MathF.Max(position.Y, rest);
                moving = first + after;
            }
        }
        else position = start + velocity * age + g * (.5f * age * age);
        var axis = Vector3.Normalize(Cone(Vector3.UnitY, MathF.PI, Unit(e, k, 35), Unit(e, k, 36)));
        float angle = kind.Spin.At(Unit(e, k, 37)) * moving + Unit(e, k, 38) * MathF.Tau;
        float shrink = kind.Fade > 0 ? Math.Clamp((life - age) / kind.Fade, 0, 1) : 1;
        // A piece on the floor shrinks into it rather than floating above it.
        if (kind.Floor is { } ground && position.Y <= ground + size * .5f + 1e-4f) position.Y -= size * (1 - shrink) * .5f;
        var color = kind.Colors.Count > 0 ? kind.Colors[Math.Min((int)(Unit(e, k, 39) * kind.Colors.Count), kind.Colors.Count - 1)] : Vector4.One;
        return new Instance(Matrix4x4.CreateScale(size * shrink) * Matrix4x4.CreateFromAxisAngle(axis, angle)
            * Matrix4x4.CreateTranslation(position), color);
    }

    // Distortion ---------------------------------------------------------------------------------------------------

    // Ring radius, width and remaining strength at t, or null outside the ring's time.
    private static (float Radius, float Fade)? Ring(Running r, ImpactDistortion ring, float t)
    {
        float age = t - r.Event.Time - ring.Delay;
        if (!(age >= 0 && age < ring.Duration)) return null;
        float u = age / ring.Duration;
        float rest = 1 - u;
        return (ring.Radius * (1 - rest * rest), rest * rest);
    }

    private static Instance Billboard((float Radius, float Fade) state, ImpactDistortion ring, Matrix4x4 viewProjection, Vector3 eye,
        in ImpactEvent e)
    {
        var center = e.Position + e.Normal * ring.Lift;
        var forward = eye - center;
        forward = forward.LengthSquared() > 1e-12f ? Vector3.Normalize(forward) : Vector3.UnitZ;
        var right = Vector3.Cross(Vector3.UnitY, forward);
        right = right.LengthSquared() > 1e-8f ? Vector3.Normalize(right) : Vector3.UnitX;
        var up = Vector3.Cross(forward, right);
        float half = ring.Radius * (1 + ring.Width);
        // The ring's radius on screen, in the same units as SurfaceInput.screen.
        float screen = 0;
        var a = Vector4.Transform(new Vector4(center, 1), viewProjection);
        var b = Vector4.Transform(new Vector4(center + up * state.Radius, 1), viewProjection);
        if (a.W > 1e-4f && b.W > 1e-4f)
            screen = Vector2.Distance(new(a.X / a.W, a.Y / a.W), new(b.X / b.W, b.Y / b.W)) * .5f;
        var model = new Matrix4x4(right.X * 2 * half, right.Y * 2 * half, right.Z * 2 * half, 0,
            up.X * 2 * half, up.Y * 2 * half, up.Z * 2 * half, 0,
            forward.X, forward.Y, forward.Z, 0,
            center.X, center.Y, center.Z, 1);
        return new Instance(model, new Vector4(state.Radius / half, MathF.Min(ring.Strength * screen, .25f),
            MathF.Max(ring.Width * state.Radius / half, 1e-3f), state.Fade));
    }

    private static SurfaceShader Load(string name)
    {
        using var stream = typeof(ImpactEffects).Assembly.GetManifestResourceStream($"Mantis.Rendering.{name}.surface.gz")
            ?? throw new InvalidOperationException($"Mantis.Rendering is missing its {name} program.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        return SurfaceShader.Load(gzip);
    }
}
