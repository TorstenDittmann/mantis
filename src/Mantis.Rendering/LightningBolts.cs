using System.Numerics;

namespace Mantis.Rendering;

/// <summary>One lightning strike in the world. The seed gives its shape, so the same strike always looks the same.</summary>
/// <param name="Tick">The tick of its first flash.</param>
/// <param name="Ground">Where it hits.</param>
/// <param name="Seed">Chooses the path and the branches.</param>
public readonly record struct LightningStrike(int Tick, Vector3 Ground, uint Seed)
{
    /// <summary>Height above the ground where the bolt leaves the clouds.</summary>
    public float Top { get; init; } = 900;
    /// <summary>Brightness of the light it casts, one for a strong strike nearby.</summary>
    public float Strength { get; init; } = 1;

    /// <summary>The strike of a <see cref="WeatherTimeline"/>, seen from a fixed point such as the middle of the level.</summary>
    public static LightningStrike From(WeatherEvent strike, Vector3 center, float top = 900) =>
        new(strike.Tick, center + new Vector3(strike.Direction.X, 0, strike.Direction.Z) *
            (strike.Distance / MathF.Max(MathF.Sqrt(strike.Direction.X * strike.Direction.X + strike.Direction.Z * strike.Direction.Z), 1e-6f)),
            (uint)strike.Strike * 0x9E3779B9u + 1) { Top = top, Strength = strike.Strength };
}

/// <summary>
/// Draws a branching bolt for each strike that still glows and lights the scene from it, with shadows. Everything
/// follows from the strikes and the tick, so a seek shows the same sky. See docs/weather.md#lightning-bolts.
/// </summary>
public sealed class LightningBolts
{
    private const int Levels = 7, BranchLevels = 5;
    private readonly record struct Path(Vector3[] Points, float Width, float Light);
    private sealed class Bolt(Path[] paths, Mesh mesh)
    {
        public readonly Path[] Paths = paths;
        public readonly Mesh Mesh = mesh;
        public bool Used;
    }

    private static readonly Lazy<ShaderMaterial> Material = new(() => ImpactEffects.RibbonShader.CreateMaterial(
        new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add }));
    private static readonly Instance[] Identity = [new(Matrix4x4.Identity, Vector4.One)];
    private readonly Dictionary<LightningStrike, Bolt> _bolts = [];

    /// <summary>Width of the main channel in world units. A distant bolt is drawn wider, so that it does not flicker.</summary>
    public float Width { get; init; } = 1;
    /// <summary>Branches of each bolt, 0 to 40.</summary>
    public int Branches { get; init; } = 12;
    /// <summary>Linear color of the channel at its brightest.</summary>
    public Vector3 Color { get; init; } = new(22, 25, 34);
    /// <summary>
    /// Linear light on surfaces that face a strong strike. It comes from the bolt and casts shadows. Zero adds no light and
    /// leaves only the flash from the sky in <see cref="Weather.Lightning"/>.
    /// </summary>
    public Vector3 Light { get; init; } = new(5, 5.6f, 7);
    /// <summary>The light reaches this far around the eye.</summary>
    public float LightRadius { get; init; } = 60;

    /// <summary>
    /// Add the bolts that glow at a tick, which may lie between two ticks, and their lights. Call it after the scene has
    /// its <see cref="Scene.Lighting"/> and <see cref="Scene.LocalLights"/>. The strikes can hold more than those that glow.
    /// </summary>
    public void Draw(Scene scene, double tick, ReadOnlySpan<LightningStrike> strikes)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Lighting is not { } lighting) throw new InvalidOperationException("Lightning bolts need Scene.Lighting for the eye.");
        if (!(Width is > 0 and <= 100) || Branches is < 0 or > 40 || !(LightRadius is >= 1 and <= 10000)
            || !(Color.X >= 0 && Color.Y >= 0 && Color.Z >= 0) || !(Light.X >= 0 && Light.Y >= 0 && Light.Z >= 0))
            throw new ArgumentException("Expected a bolt width in (0, 100], 0 to 40 branches, a light radius from 1 to 10,000 and nonnegative colors.");
        var eye = new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z);
        List<LocalLight>? lights = null;
        foreach (var bolt in _bolts.Values) bolt.Used = false;
        foreach (ref readonly var strike in strikes)
        {
            float glow = WeatherTimeline.Glow(tick - strike.Tick);
            if (glow < .004f) continue;
            if (!float.IsFinite(strike.Ground.LengthSquared()) || !(strike.Top is >= 1 and <= 1e5f) || !(strike.Strength is >= 0 and <= 100))
                throw new ArgumentException("Expected strikes at finite places, 1 to 100,000 units high and with a strength from 0 to 100.");
            if (!_bolts.TryGetValue(strike, out var bolt)) _bolts.Add(strike, bolt = Build(strike));
            bolt.Used = true;
            scene.Batches.Add(new Batch(bolt.Mesh, Identity) { Passes = RenderPass.Transparent, Bounds = Write(bolt, eye, glow) });
            if (Light != Vector3.Zero && strike.Strength > 0) (lights ??= [.. scene.LocalLights]).Add(Lamp(strike, bolt, eye, glow));
        }
        if (lights != null) scene.LocalLights = [.. lights];
        foreach (var (strike, bolt) in _bolts)
            if (!bolt.Used) _bolts.Remove(strike);
    }

    // The channel lights the ground from its whole length. Its middle stands for that, and a cone keeps the shadow map
    // on the surroundings of the eye.
    private LocalLight Lamp(in LightningStrike strike, Bolt bolt, Vector3 eye, float glow)
    {
        // A moving eye keeps the same shadow map for a while, so shadows do not swim.
        float cell = LightRadius / 4;
        var focus = new Vector3(MathF.Round(eye.X / cell), MathF.Round(eye.Y / cell), MathF.Round(eye.Z / cell)) * cell;
        var points = bolt.Paths[0].Points;
        var from = points[points.Length * 5 / 8];
        var toward = focus - from;
        float distance = MathF.Max(toward.Length(), 1);
        float angle = MathF.Min(MathF.Atan2(LightRadius, distance), 1.2f);
        return LocalLight.Spot(from, Light * (strike.Strength * glow), 3 * (distance + LightRadius),
            toward.LengthSquared() > 1 ? toward : -Vector3.UnitY, angle * .7f, angle, shadows: true) with
        {
            Falloff = 0, Scatter = 0, Near = MathF.Max(distance - 3 * LightRadius, distance * .02f)
        };
    }

    private Bolt Build(in LightningStrike strike)
    {
        uint seed = strike.Seed;
        float Unit(long index, uint channel) => ParticleEmitter.Unit(seed, index, channel);
        var paths = new Path[1 + Branches];
        float lean = Unit(0, 1) * MathF.Tau, spread = .25f * strike.Top * Unit(0, 2);
        var top = strike.Ground + new Vector3(MathF.Cos(lean) * spread, strike.Top, MathF.Sin(lean) * spread);
        var main = Fork(top, strike.Ground, Levels, 1000, Unit);
        paths[0] = new(main, 1, 1);
        for (int i = 0; i < Branches; i++)
        {
            // Branches leave the upper channel, lean away from it and end in the air.
            int at = (int)(main.Length * (.05f + .7f * Unit(i, 3)));
            var start = main[at];
            float turn = Unit(i, 4) * MathF.Tau, slope = .6f + 1.1f * Unit(i, 5);
            float length = (start.Y - strike.Ground.Y) * (.12f + .45f * Unit(i, 6) * Unit(i, 7));
            var way = Vector3.Normalize(new(MathF.Cos(turn) * slope, -1, MathF.Sin(turn) * slope));
            paths[i + 1] = new(Fork(start, start + way * length, BranchLevels, 2000 + 100 * i, Unit), .45f, .3f + .3f * Unit(i, 8));
        }
        int segments = paths.Sum(p => p.Points.Length - 1);
        // Two strips each: the channel and the glow of the air around it.
        var indices = new uint[segments * 12];
        int n = 0;
        uint first = 0;
        for (int strip = 0; strip < 2; strip++)
            foreach (var path in paths)
            {
                for (int j = 0; j < path.Points.Length - 1; j++, first += 2)
                    foreach (uint corner in (ReadOnlySpan<uint>)[0, 1, 3, 0, 3, 2])
                        indices[n++] = first + corner;
                first += 2;
            }
        return new(paths, new Mesh(new Vertex[first], indices) { Shading = Material.Value });
    }

    // Halve each segment and push its middle to the side, by less at each level.
    private static Vector3[] Fork(Vector3 from, Vector3 to, int levels, long stream, Func<long, uint, float> unit)
    {
        int last = 1 << levels;
        var points = new Vector3[last + 1];
        (points[0], points[last]) = (from, to);
        var axis = Vector3.Normalize(to - from);
        var side = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.X) < .7f ? Vector3.UnitX : Vector3.UnitZ));
        var other = Vector3.Cross(axis, side);
        float reach = .11f * Vector3.Distance(from, to);
        for (int step = last; step > 1; step /= 2, reach *= .56f)
            for (int i = step / 2; i < last; i += step)
                points[i] = (points[i - step / 2] + points[i + step / 2]) / 2
                    + (side * (unit(stream + i, 10) * 2 - 1) + other * (unit(stream + i, 11) * 2 - 1)) * reach;
        return points;
    }

    private BatchBounds Write(Bolt bolt, Vector3 eye, float glow)
    {
        var vertices = bolt.Mesh.Vertices;
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        int n = 0;
        for (int strip = 0; strip < 2; strip++)
            foreach (var path in bolt.Paths)
            {
                var points = path.Points;
                for (int j = 0; j < points.Length; j++)
                {
                    var p = points[j];
                    var tangent = points[Math.Min(j + 1, points.Length - 1)] - points[Math.Max(j - 1, 0)];
                    var side = Vector3.Cross(tangent, eye - p);
                    side = side.LengthSquared() > 1e-12f ? Vector3.Normalize(side) : Vector3.UnitX;
                    float along = j / (points.Length - 1f), taper = path.Width < 1 ? 1 - .8f * along : 1;
                    // About a pixel and a half across a view of 60 degrees and 1,080 lines.
                    float width = MathF.Max(Width * path.Width * taper, .0016f * Vector3.Distance(eye, p));
                    if (strip == 1) width *= 14;
                    side *= width / 2;
                    // The later flashes run through the main channel alone.
                    float light = path.Light * (path.Width < 1 ? glow * glow * taper : glow) * (strip == 1 ? .005f : 1);
                    var color = new Vector4(Color * light, 1);
                    vertices[n++] = new(p - side, Vector3.Zero, color, new(0, along));
                    vertices[n++] = new(p + side, Vector3.Zero, color, new(1, along));
                    min = Vector3.Min(min, Vector3.Min(p - side, p + side));
                    max = Vector3.Max(max, Vector3.Max(p - side, p + side));
                }
            }
        bolt.Mesh.MarkVerticesChanged();
        return new(min, max);
    }
}
