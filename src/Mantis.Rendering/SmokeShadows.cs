using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Lets smoke darken what lies behind it: the ground, other surfaces, the fog and the smoke itself. Assign to
/// <see cref="Scene.SmokeShadows"/>. Every puff casts, from a <see cref="ParticleEmitter"/> with
/// <see cref="ParticleLook.Puff"/>, a <see cref="VisualEmitter"/>, an <see cref="ImpactEffects"/> set or a
/// <see cref="PuffField"/>. Sunlight and the lamps that have a shadow pass through it. See docs/fire-and-smoke.md.
/// </summary>
public sealed record SmokeShadows
{
    /// <summary>Lamps whose light smoke can dim in one frame. Of more, those that matter most on screen.</summary>
    public const int MaxLamps = 8;

    /// <summary>Scale for the smoke's thickness as light sees it, from 0 to 4. The smoke looks the same.</summary>
    public float Strength { get; init; } = 1;
    /// <summary>
    /// Smoke further from the eye casts no shadow in sunlight, and fades out over the last fifth. A shorter distance also gives
    /// a sharper shadow where the smoke is spread wide.
    /// </summary>
    public float Distance { get; init; } = 80;
    /// <summary>Whether smoke dims the lamps that have a shadow, as well as the sun.</summary>
    public bool Lamps { get; init; } = true;

    internal void Validate()
    {
        if (!(Strength is >= 0 and <= 4))
            throw new ArgumentOutOfRangeException(nameof(Strength), "Expected a smoke shadow strength in [0, 4].");
        if (!(Distance is > 0 and <= 100000))
            throw new ArgumentOutOfRangeException(nameof(Distance), "Expected a smoke shadow distance in (0, 100000].");
    }
}

/// <summary>
/// Sums the smoke of a scene along the light, for the lit and fog programs. The sun gets a square map across its
/// direction and each lamp an octahedral map around it. A map keeps the optical depth between the light and eight
/// planes, two texels for each direction, so a point inside the smoke finds what lies in front of it. The maps depend
/// on nothing but the scene, so a seek shows the same shadows.
/// </summary>
internal sealed class SmokeShadowBuffer
{
    /// <summary>Texels across the block that hosts put beside the light records.</summary>
    public const int Columns = 256;
    /// <summary>Texels per side of the sun's map. The maps of the lamps follow below it.</summary>
    public const int Side = 128;
    public const int LampSide = 64;
    public const int LampsPerRow = Columns / (2 * LampSide);
    public const int MaxRows = Side + LampSide * ((SmokeShadows.MaxLamps + LampsPerRow - 1) / LampsPerRow);
    public const int Planes = 8;
    /// <summary>The sun's three rows and the place of the block, as in lit.frag.</summary>
    public const int Floats = 16;

    /// <summary>
    /// One ball of smoke. Row picks its profile by how worn it is, and Depth scales it. High is its height over its width.
    /// </summary>
    internal readonly record struct Ball(Vector3 Center, float Radius, float Opacity, float Wear, float High = 1)
    {
        /// <summary>The farthest that its smoke gets from its center.</summary>
        public float Reach => Radius * MathF.Max(High, 1);
    }

    private Vector4[] _texels = [];
    private Ball[] _balls = [];
    private readonly float[] _profile = new float[SmokeProfile.Steps + 2];
    private readonly int[] _maps = new int[LocalLight.Limit];
    private readonly (float Start, float Scale)[] _spans = new (float, float)[SmokeShadows.MaxLamps];
    private readonly (float Score, int Light)[] _order = new (float, int)[LocalLight.Limit];
    private static readonly Vector3[] Directions = OctahedronDirections();

    /// <summary>Uniforms of the sun's map. The host adds its column.</summary>
    public float[] Data { get; } = new float[Floats];
    public ReadOnlySpan<Vector4> Texels => _texels;
    /// <summary>The scene asked for smoke shadows at the last update, so the host keeps room for them.</summary>
    public bool Active { get; private set; }
    public bool Sun { get; private set; }
    public int Lamps { get; private set; }
    /// <summary>Balls of smoke found at the last update.</summary>
    public int Count { get; private set; }
    public double BuildMs { get; private set; }

    /// <summary>First row with data and the row after the last one.</summary>
    public (int First, int End) Rows => (Sun ? 0 : Side, Lamps > 0 ? Side + LampSide * ((Lamps + LampsPerRow - 1) / LampsPerRow) : Sun ? Side : 0);
    /// <summary>The map of one lamp, or -1.</summary>
    public int MapOf(int light) => Lamps == 0 ? -1 : _maps[light];
    /// <summary>Distance from the lamp to the start of its first slab, and slabs per unit.</summary>
    public (float Start, float Scale) Span(int map) => _spans[map];

    public void Update(Scene scene, LocalShadowSlots shadows)
    {
        long start = Stopwatch.GetTimestamp();
        Active = Sun = false;
        Lamps = Count = 0;
        Array.Clear(Data);
        BuildMs = 0;
        if (scene.SmokeShadows is not { } settings || scene.Lighting is not { } sun) return;
        Active = true;
        Data[13] = Side;
        if (settings.Strength == 0) return;
        Gather(scene, sun.EyeTime.W);
        if (Count == 0) return;
        if (_texels.Length == 0) _texels = new Vector4[Columns * MaxRows];
        var toward = new Vector3(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z);
        if (toward.LengthSquared() > 1e-12f && scene.SunLight != Vector3.Zero)
            DrawSun(settings, Vector3.Normalize(toward), new(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z));
        if (settings.Lamps) DrawLamps(scene, settings, shadows);
        BuildMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private void Gather(Scene scene, float time)
    {
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Mesh.Shading is not { } shading || !ParticleEmitter.IsPuff(shading.Shader) || batch.Data is not { } data ||
                (batch.Passes & RenderPass.Transparent) == 0) continue;
            if (_balls.Length < Count + batch.Instances.Length)
                Array.Resize(ref _balls, Math.Max(2 * _balls.Length, Count + batch.Instances.Length));
            Vector4 drift = shading["drift"], ground = shading["ground"], grow = shading["grow"], wane = shading["wane"];
            // Steam scatters most light onward, and soot stops it.
            float erosion = shading.Factors.Metallic, stops = 1 - .6f * shading.Factors.Roughness;
            for (int i = 0; i < batch.Instances.Length; i++)
            {
                var m = batch.Instances[i].Model;
                float life = m.M24, age = time - m.M14;
                if (!(age >= 0 && age < life)) continue;
                float t = age / life;
                float opacity = drift.Y < 0 ? m.M41
                    : 1 - MathF.Pow(1 - Math.Clamp(ParticleEmitter.Curve(wane, t), 0, 1), drift.Y);
                // Flames shine instead of shading.
                opacity *= stops * Math.Clamp(1 - 2 * (drift.Y < 0 ? data[i].W % 64 / 63 : ParticleEmitter.HeatAt(data[i].W, t)), 0, 1);
                float radius = .5f * (drift.Y < 0 ? m.M42 : batch.Instances[i].Color.W) * ParticleEmitter.Curve(grow, t);
                if (opacity <= 1e-3f || radius <= 1e-4f) continue;
                var center = ParticleEmitter.PositionAt(m, age, drift.X, ground, out _);
                _balls[Count++] = new(center, radius, opacity, erosion * t, drift.Y < 0 ? m.M43 / m.M42 : 1);
            }
        }
    }

    private void DrawSun(SmokeShadows settings, Vector3 toward, Vector3 eye)
    {
        var x = Vector3.Normalize(Vector3.Cross(toward, MathF.Abs(toward.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY));
        var y = Vector3.Cross(x, toward);
        Vector2 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        float first = float.PositiveInfinity, last = float.NegativeInfinity, radii = 0;
        int near = 0;
        foreach (ref readonly var ball in _balls.AsSpan(0, Count))
        {
            if (Within(ball, eye, settings.Distance) <= 0) continue;
            var at = new Vector2(Vector3.Dot(ball.Center, x), Vector3.Dot(ball.Center, y));
            float along = -Vector3.Dot(ball.Center, toward);
            min = Vector2.Min(min, at - new Vector2(ball.Reach));
            max = Vector2.Max(max, at + new Vector2(ball.Reach));
            first = MathF.Min(first, along - ball.Reach);
            last = MathF.Max(last, along + ball.Reach);
            radii += ball.Radius;
            near++;
        }
        if (near == 0) return;
        // Texels keep their place in the world while the smoke moves, and change size in steps, so shadows do not swim.
        float texel = MathF.Max(MathF.Max(max.X - min.X, max.Y - min.Y) / (Side - 10), radii / near / 8);
        texel = MathF.Pow(2, MathF.Ceiling(MathF.Log2(texel) * 2) / 2);
        float left = MathF.Floor(min.X / texel) - 3, top = MathF.Floor(min.Y / texel) - 3;
        float scale = Planes / (last - first);
        new Vector4(x / texel, -left - .5f).CopyTo(Data, 0);
        new Vector4(y / texel, -top - .5f).CopyTo(Data, 4);
        new Vector4(-toward * scale, -first * scale).CopyTo(Data, 8);
        Data[14] = 1;
        Sun = true;
        Array.Clear(_texels, 0, Columns * Side);

        foreach (ref readonly var ball in _balls.AsSpan(0, Count))
        {
            float within = Within(ball, eye, settings.Distance);
            if (within <= 0) continue;
            // Smoke narrower than the texels spreads over them and keeps its sum.
            float cx = Vector3.Dot(ball.Center, x) / texel - left - .5f, cy = Vector3.Dot(ball.Center, y) / texel - top - .5f;
            float real = ball.Radius / texel, radius = MathF.Max(real, 1.5f), radius2 = radius * radius;
            float share = settings.Strength * within * real * real / radius2;
            float middle = (-Vector3.Dot(ball.Center, toward) - first) * scale, thick = ball.Radius * scale, tall = radius, squash = 1, lean = 0;
            if (ball.High != 1)
            {
                // The light sees an ellipse: as wide as the puff, and between its width and its height the other way.
                float sine = toward.Y, cosine = MathF.Sqrt(MathF.Max(1 - sine * sine, 0));
                float seen = MathF.Sqrt(ball.High * ball.High * cosine * cosine + sine * sine);
                tall = MathF.Max(real * seen, 1.5f);
                squash = radius / tall;
                share = settings.Strength * within * real * real * seen / (radius * tall);
                thick *= ball.High / seen;
                // Its smoke leans along the light, away from the middle.
                lean = (1 - ball.High * ball.High) * sine * cosine / (seen * seen) * texel * scale;
            }
            SmokeProfile.Fill(_profile, ball.Opacity, ball.Wear);
            int y0 = Math.Max(0, (int)MathF.Ceiling(cy - tall)), y1 = Math.Min(Side - 1, (int)MathF.Floor(cy + tall));
            for (int row = y0; row <= y1; row++)
            {
                float dy = (row - cy) * squash, wide = MathF.Sqrt(MathF.Max(0, radius2 - dy * dy));
                int x0 = Math.Max(0, (int)MathF.Ceiling(cx - wide)), x1 = Math.Min(Side - 1, (int)MathF.Floor(cx + wide));
                for (int column = x0; column <= x1; column++)
                {
                    float dx = column - cx, r2 = (dx * dx + dy * dy) / radius2;
                    if (r2 < 1) Add(row * Columns + 2 * column, share * Depth(r2), middle + lean * (row - cy), thick * MathF.Sqrt(1 - r2), 0);
                }
            }
        }
    }

    // The part of a ball that counts for the sun.
    private static float Within(in Ball ball, Vector3 eye, float distance) =>
        Math.Clamp((distance - Vector3.Distance(ball.Center, eye)) / (.2f * distance), 0, 1);

    private void DrawLamps(Scene scene, SmokeShadows settings, LocalShadowSlots shadows)
    {
        var lights = scene.LocalLights;
        int count = 0;
        for (int i = 0; i < lights.Length; i++)
        {
            _maps[i] = -1;
            if (shadows.Strength(i) <= 0) continue;
            foreach (ref readonly var ball in _balls.AsSpan(0, Count))
            {
                if (Vector3.Distance(ball.Center, lights[i].Position) >= lights[i].Range + ball.Reach) continue;
                _order[count++] = (-LocalShadowSlots.Score(scene, lights[i], out _), i);
                break;
            }
        }
        Array.Sort(_order, 0, count);
        for (int rank = 0; rank < Math.Min(count, SmokeShadows.MaxLamps); rank++)
        {
            int light = _order[rank].Light;
            float strength = count > SmokeShadows.MaxLamps ? ScreenWeight.Fade(_order[rank].Score, _order[SmokeShadows.MaxLamps].Score) : 1;
            strength *= shadows.Strength(light) * settings.Strength;
            if (strength <= 1e-3f) continue;
            DrawLamp(lights[light], Lamps, strength);
            _maps[light] = Lamps++;
        }
    }

    private void DrawLamp(in LocalLight light, int map, float strength)
    {
        int corner = (Side + LampSide * (map / LampsPerRow)) * Columns + 2 * LampSide * (map % LampsPerRow);
        for (int row = 0; row < LampSide; row++) Array.Clear(_texels, corner + row * Columns, 2 * LampSide);
        float first = light.Range, last = 0;
        foreach (ref readonly var ball in _balls.AsSpan(0, Count))
        {
            float distance = Vector3.Distance(ball.Center, light.Position);
            if (distance >= light.Range + ball.Reach) continue;
            first = MathF.Min(first, MathF.Max(distance - ball.Reach, 0));
            last = MathF.Max(last, MathF.Min(distance + ball.Reach, light.Range));
        }
        float scale = Planes / MathF.Max(last - first, 1e-4f);
        _spans[map] = (first, scale);
        foreach (ref readonly var ball in _balls.AsSpan(0, Count))
        {
            var offset = ball.Center - light.Position;
            float distance = offset.Length();
            if (distance >= light.Range + ball.Reach) continue;
            // As for the sun, a small ball far away covers at least the texels around it.
            float least = 3.2f / LampSide * distance, radius = MathF.Max(ball.Radius, least), radius2 = radius * radius;
            float share = strength * ball.Radius * ball.Radius / radius2, reaches = radius, squash = 1;
            if (ball.High != 1)
            {
                float tall = MathF.Max(ball.Radius * ball.High, least);
                share = strength * ball.Radius * ball.Radius * ball.High / (radius * tall);
                // Space squeezed until the puff is a ball gives the same places along each ray.
                (reaches, squash) = (MathF.Max(radius, tall), radius / tall);
            }
            var squeezed = offset * new Vector3(1, squash, 1);
            float away2 = squash == 1 ? distance * distance : squeezed.LengthSquared();
            SmokeProfile.Fill(_profile, ball.Opacity, ball.Wear);
            int x0 = 0, x1 = LampSide - 1, y0 = 0, y1 = LampSide - 1;
            if (reaches < .9f * distance)
            {
                // The map stretches angles by at most the root of three. A box that touches an edge continues elsewhere.
                var middle = (Octahedron(offset / distance) * .5f + new Vector2(.5f)) * LampSide - new Vector2(.5f);
                float reach = MathF.Asin(reaches / distance) * 1.7321f * .5f * LampSide;
                if (middle.X - reach > 0 && middle.X + reach < LampSide - 1 && middle.Y - reach > 0 && middle.Y + reach < LampSide - 1)
                    (x0, x1, y0, y1) = ((int)MathF.Ceiling(middle.X - reach), (int)(middle.X + reach),
                        (int)MathF.Ceiling(middle.Y - reach), (int)(middle.Y + reach));
            }
            for (int row = y0; row <= y1; row++)
                for (int column = x0; column <= x1; column++)
                {
                    var ray = Directions[row * LampSide + column];
                    float pace = 1;
                    if (squash != 1)
                    {
                        ray.Y *= squash;
                        pace = 1 / ray.Length();
                        ray *= pace;
                    }
                    float along = Vector3.Dot(ray, squeezed), r2 = (away2 - along * along) / radius2;
                    if (r2 >= 1) continue;
                    float half = ball.Radius * MathF.Sqrt(1 - MathF.Max(r2, 0)) * pace;
                    along *= pace;
                    if (along + half <= 0) continue;
                    Add(corner + row * Columns + 2 * column, share * Depth(MathF.Max(r2, 0)), (along - first) * scale, half * scale, -first * scale);
                }
        }
    }

    // A ball adds its depth evenly between where the light enters it and where it leaves, seen from the light at `from`.
    private void Add(int at, float depth, float middle, float half, float from)
    {
        half = MathF.Max(half, 1e-3f);
        float enter = middle - half, scale = .5f / half;
        // A lamp inside the ball only has the rest of it in front.
        float before = Math.Clamp((from - enter) * scale, 0, 1);
        var low = new Vector4(1, 2, 3, 4) - new Vector4(enter);
        _texels[at] += depth * (Vector4.Clamp(low * scale, new(before), Vector4.One) - new Vector4(before));
        _texels[at + 1] += depth * (Vector4.Clamp((low + new Vector4(4)) * scale, new(before), Vector4.One) - new Vector4(before));
    }

    private float Depth(float r2)
    {
        float at = r2 * SmokeProfile.Steps;
        int i = (int)at;
        return _profile[i] + (_profile[i + 1] - _profile[i]) * (at - i);
    }

    /// <summary>A direction's place on the unrolled octahedron, from -1 to 1. The shaders use the same map.</summary>
    internal static Vector2 Octahedron(Vector3 d)
    {
        d /= MathF.Abs(d.X) + MathF.Abs(d.Y) + MathF.Abs(d.Z);
        return d.Z >= 0 ? new(d.X, d.Y)
            : new((1 - MathF.Abs(d.Y)) * (d.X >= 0 ? 1 : -1), (1 - MathF.Abs(d.X)) * (d.Y >= 0 ? 1 : -1));
    }

    private static Vector3[] OctahedronDirections()
    {
        var all = new Vector3[LampSide * LampSide];
        for (int y = 0; y < LampSide; y++)
            for (int x = 0; x < LampSide; x++)
            {
                float u = (x + .5f) / LampSide * 2 - 1, v = (y + .5f) / LampSide * 2 - 1, z = 1 - MathF.Abs(u) - MathF.Abs(v);
                if (z < 0) (u, v) = ((1 - MathF.Abs(v)) * (u >= 0 ? 1 : -1), (1 - MathF.Abs(u)) * (v >= 0 ? 1 : -1));
                all[y * LampSide + x] = Vector3.Normalize(new(u, v, z));
            }
        return all;
    }
}

/// <summary>
/// How much of the light passes a puff at each distance from its middle. Puff.glsl wears a ball away with noise. A shadow
/// is the sum of many puffs, so it uses the mean over that noise.
/// </summary>
internal static class SmokeProfile
{
    /// <summary>Samples from the middle of a ball to its outline, evenly spaced in the squared distance.</summary>
    public const int Steps = 24;
    private const int Wears = 24;
    private const float MostWorn = 1.2f;
    // Built on first use, since the noise takes a moment.
    private static readonly Lazy<float[]> Table = new(Build);

    /// <summary>Optical depth through a ball of an opacity whose noise has eaten into it by a wear.</summary>
    public static void Fill(Span<float> profile, float opacity, float wear)
    {
        var cover = Table.Value;
        float at = Math.Clamp(wear / MostWorn, 0, 1) * (Wears - 1);
        int row = Math.Min((int)at, Wears - 2);
        for (int i = 0; i <= Steps; i++)
        {
            float a = cover[row * (Steps + 1) + i], b = cover[(row + 1) * (Steps + 1) + i];
            profile[i] = -MathF.Log(MathF.Max(1 - opacity * (a + (b - a) * (at - row)), .002f));
        }
        profile[Steps + 1] = 0;
    }

    /// <summary>The mean cover of a puff with full opacity.</summary>
    internal static float Mean(float r2, float wear)
    {
        float z = MathF.Sqrt(MathF.Max(1 - r2, 0)), sum = 0;
        var noise = Noise.Value;
        foreach (float n in noise) sum += WeatherShelter.SmoothStep(0, .75f, z + (n - .5f) * 2.2f - .12f - wear * 1.1f);
        return sum / noise.Length * WeatherShelter.SmoothStep(0, .6f, z);
    }

    // The two samples of noise that puff.glsl mixes, at places far enough apart to be independent.
    private static readonly Lazy<float[]> Noise = new(() =>
    {
        var pixels = BillowNoise.Volume.Pixels;
        int texels = pixels.Length / 4;
        var values = new float[256];
        for (int i = 0; i < values.Length; i++)
            values[i] = (.64f * pixels[(int)(i * 7919L % texels) * 4 + 3] + .36f * pixels[(int)((i * 104729L + 5003) % texels) * 4 + 3]) / 255;
        return values;
    });

    private static float[] Build()
    {
        var cover = new float[Wears * (Steps + 1)];
        for (int w = 0; w < Wears; w++)
            for (int i = 0; i <= Steps; i++)
                cover[w * (Steps + 1) + i] = Mean((float)i / Steps, MostWorn * w / (Wears - 1));
        return cover;
    }
}
