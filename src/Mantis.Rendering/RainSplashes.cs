using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Small splashes where rain lands around the eye, and drips that fall from the edges above it. Both read where drops
/// land from a <see cref="RainMap"/>, so rooms stay dry inside and roofs drip outside. Each drop follows from its place
/// and the scene seconds, so a seek shows the same ones. See docs/weather.md#splashes-and-drips.
/// </summary>
public sealed class RainSplashes
{
    private const float SplashPeriod = .3f, Gravity = 9.8f;
    private const int Pieces = 4, DripSlots = 1024;
    private static readonly Lazy<ShaderMaterial> Look = new(() => ParticleEmitter.Shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1))
        .With("drift", new Vector4(0, 1, .02f, 1)).With("ground", Vector4.Zero)
        .With("grow", new Vector4(1, 1, 1, .8f)).With("wane", new Vector4(.85f, .85f, .7f, 0)));
    private readonly record struct Edge(Vector3 From, float Floor, int X, int Z);
    private readonly DynamicInstances _drops, _drips = new(DripSlots * (1 + Pieces));
    private readonly Batch _dropBatch, _dripBatch;
    private readonly int _side, _slots;
    private readonly uint _seed;
    private readonly List<Edge> _edges = [];
    private (long Version, int X, int Z, RainMap? Map) _edgesOf;

    /// <param name="radius">World units around the eye that show splashes and drips, 1 to 40.</param>
    /// <param name="density">Drops per second on each square unit in full rain, up to 40. 10 is a heavy shower.</param>
    public RainSplashes(float radius = 10, float density = 10, uint seed = 1)
    {
        if (!(radius is >= 1 and <= 40)) throw new ArgumentOutOfRangeException(nameof(radius), "Expected a radius from 1 to 40.");
        if (!(density is > 0 and <= 40)) throw new ArgumentOutOfRangeException(nameof(density), "Expected a density in (0, 40].");
        (Radius, Density, _seed) = (radius, density, seed);
        _side = 2 * (int)MathF.Ceiling(radius) + 1;
        _slots = Math.Max(1, (int)MathF.Ceiling(density * SplashPeriod));
        _drops = new(_side * _side * _slots * Pieces);
        var mesh = ParticleEmitter.QuadMesh(Look.Value);
        _dropBatch = _drops.Bind(mesh, RenderPass.Transparent);
        _dripBatch = _drips.Bind(mesh, RenderPass.Transparent);
    }

    public float Radius { get; }
    public float Density { get; }
    /// <summary>Color of the drops under white light.</summary>
    public Vector3 Color { get; init; } = new(.75f, .8f, .85f);
    /// <summary>Radius of a splash droplet in world units.</summary>
    public float Size { get; init; } = .018f;
    /// <summary>Drips per second on each unit of a wet edge in full rain. Zero draws none.</summary>
    public float DripRate { get; init; } = 2;
    /// <summary>Splashes in the air after the last draw.</summary>
    public int Splashes { get; private set; }
    /// <summary>Edges that drip around the eye after the last draw.</summary>
    public int Edges => _edges.Count;

    /// <summary>
    /// Add this frame's splashes and drips. Call it after <see cref="RainMap.Update(Scene, bool)"/>, which attaches the map
    /// to <see cref="Scene.Weather"/>. Without rain and wet surfaces, or without a map, it draws nothing.
    /// </summary>
    public void Draw(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Splashes = 0;
        if (scene.Weather is not { Map: { } map } weather || scene.Lighting is not { } lighting || !map.Layers[0].Valid) return;
        var eye = new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z);
        float time = lighting.EyeTime.W;
        if (weather.Rain > 0 && Splash(map, weather.Rain, eye, time) is { } splashed)
            scene.Batches.Add(_dropBatch with { Bounds = splashed });
        // Wet roofs drip on for a while after the rain.
        float drip = DripRate * MathF.Max(weather.Rain, .4f * weather.Wetness * weather.Wetness);
        if (drip > .01f && Drip(map, drip, eye, time) is { } dripped)
            scene.Batches.Add(_dripBatch with { Bounds = dripped });
        else if (drip <= .01f)
        {
            _edges.Clear();
            _edgesOf = default;
        }
    }

    private BatchBounds? Splash(RainMap map, float rain, Vector3 eye, float time)
    {
        int ex = (int)MathF.Floor(eye.X), ez = (int)MathF.Floor(eye.Z), half = _side / 2;
        float share = rain * Density * SplashPeriod / _slots;
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int z = ez - half; z <= ez + half; z++)
            for (int x = ex - half; x <= ex + half; x++)
                for (int s = 0; s < _slots; s++)
                {
                    int at = ((Wrap(z) * _side + Wrap(x)) * _slots + s) * Pieces;
                    uint cell = Cell(x, z, s);
                    // Each slot of a cell lands one drop per period, at its own moment.
                    float phase = ParticleEmitter.Unit(cell, 0, 1);
                    long round = (long)MathF.Floor(time / SplashPeriod + phase);
                    float px = x + ParticleEmitter.Unit(cell, round, 2), pz = z + ParticleEmitter.Unit(cell, round, 3);
                    var away = new Vector2(px - eye.X, pz - eye.Z);
                    if (ParticleEmitter.Unit(cell, round, 4) >= share || away.LengthSquared() > Radius * Radius
                        || !map.Land(Precipitation.Rain, new(px, 0, pz), out var point))
                    {
                        for (int k = 0; k < Pieces; k++) _drops[at + k] = default;
                        continue;
                    }
                    Splashes++;
                    float birth = (float)((round - (double)phase) * SplashPeriod);
                    for (int k = 0; k < Pieces; k++) _drops[at + k] = Droplet(cell, round, k, point, birth);
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                }
        return Splashes > 0 ? new(min - new Vector3(.5f), max + new Vector3(.5f)) : null;
    }

    private Instance Droplet(uint cell, long round, int piece, Vector3 point, float birth)
    {
        uint channel = 10 + 4 * (uint)piece;
        float turn = ParticleEmitter.Unit(cell, round, channel) * MathF.Tau, out_ = .25f + .5f * ParticleEmitter.Unit(cell, round, channel + 1);
        float up = .7f + .9f * ParticleEmitter.Unit(cell, round, channel + 2), size = Size * (.6f + .8f * ParticleEmitter.Unit(cell, round, channel + 3));
        // It lives until it falls back to the height it came from.
        return Flying(point + new Vector3(0, .01f, 0), new(MathF.Cos(turn) * out_, up, MathF.Sin(turn) * out_), birth, 2 * up / Gravity, size);
    }

    private Instance Flying(Vector3 from, Vector3 velocity, float birth, float life, float size) => new(new Matrix4x4(
        from.X, from.Y, from.Z, birth, velocity.X, velocity.Y, velocity.Z, life,
        0, -Gravity, 0, 1e9f, 0, 0, 0, ParticleEmitter.PackColor(Color)), new Vector4(Color, size));

    private BatchBounds? Drip(RainMap map, float rate, Vector3 eye, float time)
    {
        FindEdges(map, eye);
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        int n = 0;
        foreach (var edge in _edges)
        {
            if (n == DripSlots) break;
            uint cell = Cell(edge.X, edge.Z, 77);
            float fall = MathF.Sqrt(2 * (edge.From.Y - edge.Floor) / Gravity);
            // Every point of an edge has its own rhythm, slower than its drop needs to land.
            float period = MathF.Max((.6f + .8f * ParticleEmitter.Unit(cell, 0, 1)) / (rate * map.Spacing * DripEvery), fall + .35f);
            float phase = ParticleEmitter.Unit(cell, 0, 2);
            long round = (long)MathF.Floor(time / period + phase);
            float birth = (float)((round - (double)phase) * period);
            _drips[n * (1 + Pieces)] = Flying(edge.From, Vector3.Zero, birth, fall, Size * 2.2f);
            var floor = edge.From with { Y = edge.Floor };
            for (int k = 0; k < Pieces; k++) _drips[n * (1 + Pieces) + 1 + k] = Droplet(cell, round, k, floor, birth + fall);
            min = Vector3.Min(min, floor);
            max = Vector3.Max(max, edge.From);
            n++;
        }
        for (int i = n * (1 + Pieces); i < _drips.Count; i++) _drips[i] = default;
        return n > 0 ? new(min - new Vector3(.5f), max + new Vector3(.5f)) : null;
    }

    // One texel in this many along an edge drips.
    private const int DripEvery = 4;
    private const float LowestDrop = .8f;

    // The places in the map where water runs over an edge: a height much lower on one side and none lower on the other.
    // They change with the map and the eye's place, not with every frame.
    private void FindEdges(RainMap map, Vector3 eye)
    {
        var layer = map.Layers[0];
        int cx = (int)MathF.Floor((eye.X + layer.Slant.X * eye.Y) / map.Spacing), cz = (int)MathF.Floor((eye.Z + layer.Slant.Y * eye.Y) / map.Spacing);
        const int step = 8;
        cx = (int)MathF.Floor(cx / (float)step) * step;
        cz = (int)MathF.Floor(cz / (float)step) * step;
        if (_edgesOf == (layer.Version, cx, cz, map)) return;
        _edgesOf = (layer.Version, cx, cz, map);
        _edges.Clear();
        int reach = (int)(Radius / map.Spacing), mask = map.Texels - 1;
        int x0 = Math.Max(cx - reach, layer.X + 2), x1 = Math.Min(cx + reach, layer.X + map.Texels - 3);
        int z0 = Math.Max(cz - reach, layer.Z + 2), z1 = Math.Min(cz + reach, layer.Z + map.Texels - 3);
        var heights = layer.Heights;
        float At(int x, int z) => heights[(z & mask) * map.Texels + (x & mask)];
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float here = At(x, z);
                if (here < -1e8f || ParticleEmitter.Unit(Cell(x, z, 78), 0, 1) >= 1f / DripEvery) continue;
                foreach (var (dx, dz) in (ReadOnlySpan<(int, int)>)[(1, 0), (-1, 0), (0, 1), (0, -1)])
                {
                    float below = At(x + 2 * dx, z + 2 * dz);
                    if (below < -1e8f || here - below < LowestDrop || here - At(x + dx, z + dz) < LowestDrop || At(x - dx, z - dz) < here - .02f) continue;
                    var line = new RainLine(new((x + dx + .5f) * map.Spacing, (z + dz + .5f) * map.Spacing), layer.Slant);
                    var from = line.At(here);
                    // A drip falls straight down, whatever the slant of the rain.
                    if (map.Land(Precipitation.Rain, new(from.X, 0, from.Z), out var ground) && here - ground.Y > LowestDrop)
                        _edges.Add(new(from - new Vector3(0, .04f, 0), ground.Y, x, z));
                    break;
                }
            }
        // The nearest edges keep their drips when there are too many.
        if (_edges.Count > DripSlots)
        {
            var middle = new Vector2(cx, cz) * map.Spacing;
            _edges.Sort((a, b) => Vector2.DistanceSquared(new(a.From.X, a.From.Z), middle).CompareTo(Vector2.DistanceSquared(new(b.From.X, b.From.Z), middle)));
            _edges.RemoveRange(DripSlots, _edges.Count - DripSlots);
        }
    }

    private int Wrap(int v) => (v % _side + _side) % _side;
    private uint Cell(int x, int z, int slot) => _seed * 0x632BE5ABu ^ (uint)x * 0x8DA6B343u ^ (uint)z * 0xD8163841u ^ (uint)slot * 0xCB1AB31Fu;
}
