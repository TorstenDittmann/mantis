using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// One recorded impact: a projectile or blast that reaches <see cref="Position"/> at <see cref="Time"/> scene seconds.
/// Gameplay records it. <see cref="ImpactEffects"/> rebuilds every cosmetic layer from it at any time, so a seek, a
/// rewind or a camera cut draws the same frame and never starts the effect twice. See docs/impacts.md.
/// </summary>
/// <param name="Id">Unique within the effects set. Recording the same ID again changes nothing.</param>
/// <param name="Time">Scene seconds of the impact.</param>
/// <param name="Position">World point that is hit.</param>
/// <param name="Normal">Direction out of the hit surface, toward the side the projectile came from.</param>
/// <param name="Velocity">Projectile velocity at the impact, or zero for a blast without an approach.</param>
/// <param name="Seed">Chooses the ribbons, debris, decal angle and particles.</param>
public readonly record struct ImpactEvent(ulong Id, float Time, Vector3 Position, Vector3 Normal, Vector3 Velocity = default,
    uint Seed = 0)
{
    internal void Validate()
    {
        static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        if (!float.IsFinite(Time) || !Finite(Position) || !Finite(Velocity) || !Finite(Normal) || Normal.LengthSquared() < 1e-12f)
            throw new ArgumentException("Expected a finite time, position and velocity and a nonzero normal.");
    }
}

/// <summary>How a trail or ribbon blends.</summary>
public enum ImpactLook
{
    /// <summary>Adds light. Colors above 1 bloom in an HDR scene. Tracers, sparks and hot streaks.</summary>
    Glow,
    /// <summary>Covers what is behind it. Smoke trails and dust streamers.</summary>
    Smoke
}

/// <summary>
/// The streak a projectile leaves on its way in. Its head travels in a straight line along the event's velocity and
/// reaches the impact point at the event's time. The tail follows <see cref="Length"/> seconds behind and catches up
/// after the impact, so the streak shrinks into the hit.
/// </summary>
public sealed record ImpactTrail
{
    /// <summary>Seconds before the impact when the projectile appears. The effect draws from then on.</summary>
    public float Lead { get; init; } = .4f;
    /// <summary>Seconds of flight the trail spans behind the head.</summary>
    public float Length { get; init; } = .06f;
    /// <summary>Width at the head in world units. It narrows to nothing at the tail.</summary>
    public float Width { get; init; } = .08f;
    /// <summary>Linear colors at the head and tail. Values above 1 are HDR light.</summary>
    public Vector3 HeadColor { get; init; } = new(4, 3, 1.6f);
    public Vector3 TailColor { get; init; } = new(1.2f, .45f, .12f);
    /// <summary>Opacity at the head. It falls linearly to zero at the tail.</summary>
    public float Opacity { get; init; } = 1;
    public ImpactLook Look { get; init; }

    internal void Validate()
    {
        if (!(Lead is > 0 and <= 60) || !(Length is > 0 and <= 60) || !(Width is > 0 and <= 100) || !(Opacity is >= 0 and <= 1))
            throw new ArgumentException("Expected a trail lead and length in (0, 60] seconds, a width in (0, 100] and an opacity in [0, 1].");
        ImpactRibbons.CheckColor(HeadColor, nameof(HeadColor));
        ImpactRibbons.CheckColor(TailColor, nameof(TailColor));
    }
}

/// <summary>
/// Streamers thrown out of the impact: sparks, burning fragments or dust. Each follows the same drag and gravity as a
/// particle and is drawn as a strip over the last <see cref="Length"/> seconds of its path.
/// </summary>
public sealed record ImpactRibbons
{
    /// <summary>Ribbons per impact, 1 to 256.</summary>
    public int Count { get; init; } = 16;
    /// <summary>Seconds each ribbon lives.</summary>
    public ParticleRange Lifetime { get; init; } = new(.3f, .8f);
    /// <summary>Launch speed in units per second.</summary>
    public ParticleRange Speed { get; init; } = new(4, 11);
    /// <summary>Half angle in radians of the launch cone around the event normal.</summary>
    public float Spread { get; init; } = 1.1f;
    public Vector3 Gravity { get; init; } = new(0, -9.81f, 0);
    /// <summary>Linear drag per second, 0 to 100.</summary>
    public float Drag { get; init; } = 1.5f;
    /// <summary>Seconds of path the ribbon spans behind its head.</summary>
    public float Length { get; init; } = .05f;
    /// <summary>Width at the head in world units. It narrows to nothing at the tail.</summary>
    public float Width { get; init; } = .035f;
    public Vector3 HeadColor { get; init; } = new(3.5f, 2.4f, 1.1f);
    public Vector3 TailColor { get; init; } = new(1.4f, .35f, .06f);
    /// <summary>Opacity at birth. It falls linearly to zero over each ribbon's life.</summary>
    public float Opacity { get; init; } = 1;
    public ImpactLook Look { get; init; }

    internal float MaxLifetime => MathF.Max(Lifetime.Min, Lifetime.Max);

    internal void Validate()
    {
        if (Count is < 1 or > 256) throw new ArgumentException("Expected 1 to 256 ribbons.");
        ImpactDebris.CheckRange(Lifetime, .001f, 60, nameof(Lifetime));
        ImpactDebris.CheckRange(Speed, 0, 1000, nameof(Speed));
        if (!(Spread is >= 0 and <= MathF.PI) || !(Drag is >= 0 and <= 100) || !(Length is > 0 and <= 60)
            || !(Width is > 0 and <= 100) || !(Opacity is >= 0 and <= 1) || !Finite(Gravity))
            throw new ArgumentException("Expected a spread in [0, pi], a drag in [0, 100], a positive length and width, an opacity in [0, 1] and finite gravity.");
        CheckColor(HeadColor, nameof(HeadColor));
        CheckColor(TailColor, nameof(TailColor));
    }

    internal static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

    internal static void CheckColor(Vector3 color, string name)
    {
        if (!(color.X is >= 0 and <= 64) || !(color.Y is >= 0 and <= 64) || !(color.Z is >= 0 and <= 64))
            throw new ArgumentException($"Expected {name} channels in [0, 64].");
    }
}

/// <summary>A particle effect that starts with the impact, at the hit point.</summary>
/// <param name="Effect">The emitter's definition.</param>
/// <param name="Delay">Seconds after the impact when the emitter starts. Zero or more.</param>
/// <param name="Lift">World distance along the event normal from the hit point to the emitter.</param>
/// <param name="Align">
/// Turn the effect's launch direction with the event normal, so a cone that points up in the effect points out of the
/// wall. Gravity, wind, the shape and the collision plane stay in world space.
/// </param>
public sealed record ImpactParticles(ParticleEffect Effect, float Delay = 0, float Lift = 0, bool Align = true)
{
    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Effect);
        Effect.Validate();
        if (!(Delay is >= 0 and <= 3600) || !float.IsFinite(Lift))
            throw new ArgumentException("Expected a particle delay in [0, 3600] seconds and a finite lift.");
        if (Effect.Rate > 0 && Effect.Duration <= 0)
            throw new ArgumentException("An impact's particles must end: give continuous spawning a duration.");
    }

    /// <summary>Seconds from the emitter's start until its last particle has died.</summary>
    internal float Span
    {
        get
        {
            float last = Effect.Rate > 0 ? Effect.Duration : 0;
            foreach (var burst in Effect.Bursts) last = MathF.Max(last, burst.Time);
            return last + Effect.MaxLifetime;
        }
    }
}

/// <summary>
/// A mark projected onto the surface that was hit, such as a scorch or a crater. It appears at the impact and lasts
/// for the material's lifetime, counted in ticks of <see cref="ImpactEffects.TickRate"/>.
/// </summary>
/// <param name="Material">The decal's look. Its fades and lifetime count ticks.</param>
/// <param name="Target">The batch ID of the surface the decal attaches to.</param>
/// <param name="Size">Image width and height in world units.</param>
/// <param name="Depth">How far the box reaches into and out of the surface.</param>
/// <param name="Turn">Turn the image about the normal by a seeded angle, so repeated hits do not look stamped.</param>
public sealed record ImpactDecal(DecalMaterial Material, string Target, Vector2 Size, float Depth = .5f, bool Turn = true)
{
    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Material);
        ArgumentException.ThrowIfNullOrEmpty(Target);
        Material.Validate();
        if (!(Size.X > 0) || !(Size.Y > 0) || !float.IsFinite(Size.X) || !float.IsFinite(Size.Y) || !(Depth > 0) || !float.IsFinite(Depth))
            throw new ArgumentException("Expected a positive, finite decal size and depth.");
    }
}

/// <summary>
/// Cosmetic chips thrown out of the impact. Each piece follows a ballistic path, bounces once off a horizontal floor,
/// tumbles and comes to rest on its second contact, then shrinks away at the end of its life. Pieces do not collide
/// with each other or with walls. Debris that gameplay depends on belongs in the simulation instead.
/// </summary>
public sealed record ImpactDebris(Mesh Mesh)
{
    /// <summary>Pieces per impact, 1 to 1024.</summary>
    public int Count { get; init; } = 24;
    /// <summary>Edge length of each piece in world units. Pieces are drawn with the mesh scaled uniformly.</summary>
    public ParticleRange Size { get; init; } = new(.04f, .12f);
    public ParticleRange Speed { get; init; } = new(2, 6);
    /// <summary>Half angle in radians of the launch cone around the event normal.</summary>
    public float Spread { get; init; } = 1;
    public Vector3 Gravity { get; init; } = new(0, -9.81f, 0);
    /// <summary>Seconds each piece lasts, including <see cref="Fade"/>.</summary>
    public ParticleRange Lifetime { get; init; } = new(4, 6);
    /// <summary>Seconds over which a piece shrinks away at the end of its life.</summary>
    public float Fade { get; init; } = .6f;
    /// <summary>World height of the floor the pieces land on, or null for no floor.</summary>
    public float? Floor { get; init; }
    /// <summary>Share of the downward speed kept by the bounce, 0 to 1.</summary>
    public float Restitution { get; init; } = .3f;
    /// <summary>Share of the speed along the floor lost in the bounce, 0 to 1.</summary>
    public float Friction { get; init; } = .4f;
    /// <summary>Tumbling speed in radians per second until the piece comes to rest.</summary>
    public ParticleRange Spin { get; init; } = new(4, 14);
    /// <summary>Instance colors, chosen per piece by the seed. Empty draws white.</summary>
    public IReadOnlyList<Vector4> Colors { get; init; } = [];
    public RenderPass Passes { get; init; } = RenderPass.Both;

    internal float MaxLifetime => MathF.Max(Lifetime.Min, Lifetime.Max);

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Mesh);
        ArgumentNullException.ThrowIfNull(Colors);
        if (Count is < 1 or > 1024) throw new ArgumentException("Expected 1 to 1024 debris pieces.");
        CheckRange(Size, 1e-4f, 100, nameof(Size));
        CheckRange(Speed, 0, 1000, nameof(Speed));
        CheckRange(Lifetime, .001f, 3600, nameof(Lifetime));
        CheckRange(Spin, 0, 1000, nameof(Spin));
        if (!(Spread is >= 0 and <= MathF.PI) || !ImpactRibbons.Finite(Gravity) || !(Fade >= 0 && Fade <= Lifetime.Min)
            || !(Restitution is >= 0 and <= 1) || !(Friction is >= 0 and <= 1) || Floor is { } floor && !float.IsFinite(floor))
            throw new ArgumentException("Expected a spread in [0, pi], finite gravity and floor, a fade within the shortest life and restitution and friction in [0, 1].");
        if (Floor != null && !(Gravity.Y < 0) || Floor != null && (Gravity.X != 0 || Gravity.Z != 0))
            throw new ArgumentException("Debris lands on a floor only under straight downward gravity.");
        if (Passes == RenderPass.None || (Passes & (RenderPass.Overlay | RenderPass.Accumulate)) != 0)
            throw new ArgumentException("Debris draws in the color, shadow or transparent passes.");
    }

    internal static void CheckRange(ParticleRange range, float min, float max, string name)
    {
        if (!(range.Min >= min && range.Max >= range.Min && range.Max <= max))
            throw new ArgumentException($"Expected {name} with {min} <= min <= max <= {max}.");
    }
}

/// <summary>
/// A shock ring that bends the opaque world behind it. A camera-facing ring grows from the hit point to
/// <see cref="Radius"/> over <see cref="Duration"/> and loses its strength as it grows. It reads the opaque world's
/// color, so it costs one copy of the frame while it is drawn, and it does not bend other transparent layers.
/// </summary>
public sealed record ImpactDistortion
{
    /// <summary>Seconds after the impact when the ring starts.</summary>
    public float Delay { get; init; }
    public float Duration { get; init; } = .45f;
    /// <summary>World radius the ring reaches at the end.</summary>
    public float Radius { get; init; } = 3;
    /// <summary>Width of the ring as a fraction of its radius.</summary>
    public float Width { get; init; } = .3f;
    /// <summary>Largest bend as a fraction of the ring's radius on screen.</summary>
    public float Strength { get; init; } = .08f;
    /// <summary>World distance along the event normal from the hit point to the ring's center.</summary>
    public float Lift { get; init; } = .2f;

    internal void Validate()
    {
        if (!(Delay is >= 0 and <= 3600) || !(Duration is > 0 and <= 60) || !(Radius is > 0 and <= 1000)
            || !(Width is > 0 and <= 1) || !(Strength is >= 0 and <= 1) || !float.IsFinite(Lift))
            throw new ArgumentException("Expected a delay in [0, 3600], a duration in (0, 60], a radius in (0, 1000], a width in (0, 1], a strength in [0, 1] and a finite lift.");
    }
}

/// <summary>A brief point light at the impact, for <see cref="Lighting.Flash"/>.</summary>
/// <param name="Intensity">Intensity at the impact. It falls with the square of the remaining time.</param>
/// <param name="Duration">Seconds until the light is gone.</param>
/// <param name="Lift">World distance along the event normal from the hit point to the light.</param>
public sealed record ImpactFlash(float Intensity = 3, float Duration = .45f, float Lift = .3f)
{
    internal void Validate()
    {
        if (!(Intensity is >= 0 and <= 1000) || !(Duration is > 0 and <= 60) || !float.IsFinite(Lift))
            throw new ArgumentException("Expected a flash intensity in [0, 1000], a duration in (0, 60] and a finite lift.");
    }
}

/// <summary>The light a blast throws on the world, for <see cref="Scene.LocalLights"/>. It lights PBR surfaces and smoke.</summary>
/// <param name="Intensity">Linear RGB at unit distance at the impact. It falls with the square of the remaining time.</param>
/// <param name="Range">World units the light reaches.</param>
/// <param name="Duration">Seconds until the light is gone.</param>
/// <param name="Lift">World distance along the event normal from the hit point to the light.</param>
/// <param name="Shadows">Whether the light asks for one of the scene's shadow slots.</param>
public sealed record ImpactLight(Vector3 Intensity, float Range, float Duration = .5f, float Lift = .5f, bool Shadows = false)
{
    internal static bool Valid(Vector3 intensity, float range) => intensity.X is >= 0 and <= 1e5f && intensity.Y is >= 0 and <= 1e5f
        && intensity.Z is >= 0 and <= 1e5f && range is >= .01f and <= 1e4f;

    internal void Validate()
    {
        if (!Valid(Intensity, Range) || !(Duration is > 0 and <= 60) || !float.IsFinite(Lift))
            throw new ArgumentException("Expected light channels in [0, 100000], a range in [0.01, 10000], a duration in (0, 60] and a finite lift.");
    }
}

/// <summary>
/// Every cosmetic layer of one kind of impact. Each layer is optional. <see cref="ImpactEffects"/> draws an
/// <see cref="ImpactEvent"/> with it from <see cref="Lead"/> seconds before the event until <see cref="Span"/> seconds
/// after it, plus the decal's lifetime.
/// </summary>
public sealed record ImpactEffect
{
    public ImpactTrail? Trail { get; init; }
    public ImpactRibbons? Ribbons { get; init; }
    public IReadOnlyList<ImpactParticles> Particles { get; init; } = [];
    public ImpactDecal? Decal { get; init; }
    public ImpactDebris? Debris { get; init; }
    public ImpactDistortion? Distortion { get; init; }
    public ImpactFlash? Flash { get; init; }
    public ImpactLight? Light { get; init; }

    /// <summary>Seconds before the event when the effect starts to draw: the trail's lead, or zero.</summary>
    public float Lead => Trail?.Lead ?? 0;

    /// <summary>Seconds after the event until every layer except the decal has finished.</summary>
    public float Span
    {
        get
        {
            float span = 0;
            if (Trail != null) span = Trail.Length;
            if (Ribbons != null) span = MathF.Max(span, Ribbons.MaxLifetime);
            foreach (var particles in Particles) span = MathF.Max(span, particles.Delay + particles.Span);
            if (Debris != null) span = MathF.Max(span, Debris.MaxLifetime);
            if (Distortion != null) span = MathF.Max(span, Distortion.Delay + Distortion.Duration);
            if (Flash != null) span = MathF.Max(span, Flash.Duration);
            if (Light != null) span = MathF.Max(span, Light.Duration);
            return span;
        }
    }

    /// <summary>
    /// The same effect giving off <paramref name="scale"/> times the light, to match the exposure of a scene: burning and
    /// glowing particles, glowing trails and ribbons, the light and the flash.
    /// </summary>
    public ImpactEffect Brighten(float scale)
    {
        Vector3 Scaled(Vector3 color, ImpactLook look) => look == ImpactLook.Glow ? Vector3.Min(color * scale, new(64)) : color;
        return this with
        {
            Particles = [.. Particles.Select(p => p with { Effect = p.Effect.Brighten(scale) })],
            Trail = Trail is { } t ? t with { HeadColor = Scaled(t.HeadColor, t.Look), TailColor = Scaled(t.TailColor, t.Look) } : null,
            Ribbons = Ribbons is { } r ? r with { HeadColor = Scaled(r.HeadColor, r.Look), TailColor = Scaled(r.TailColor, r.Look) } : null,
            Flash = Flash is { } flash ? flash with { Intensity = flash.Intensity * scale } : null,
            Light = Light is { } light ? light with { Intensity = light.Intensity * scale } : null
        };
    }

    /// <summary>Throws an <see cref="ArgumentException"/> that names the first invalid layer.</summary>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Particles);
        Trail?.Validate();
        Ribbons?.Validate();
        foreach (var particles in Particles) particles.Validate();
        Decal?.Validate();
        Debris?.Validate();
        Distortion?.Validate();
        Flash?.Validate();
        Light?.Validate();
    }
}
