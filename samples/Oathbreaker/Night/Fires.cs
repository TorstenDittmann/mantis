using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Kinds of open flame. Blue ones burn in the snow of the pass and give no heat.</summary>
internal enum Flame : byte { Candle, Torch, Brazier, Blue }

/// <summary>
/// A flame in this frame, added to <see cref="Sight.Fires"/> by whoever draws what burns. Night draws the fire, its embers and its light.
/// </summary>
/// <param name="At">The tip of the wick, or the middle of the coals.</param>
/// <param name="Size">One is a candle's flame of 5 cm, a torch's of 45 cm, a brazier's of 80 cm.</param>
/// <param name="Lit">From 0, out, to 1.</param>
/// <param name="Light">Scale of the light it throws. Zero for flames in the background.</param>
/// <param name="Key">A number of its own for a flame that somebody carries, so that it stays the same flame wherever it goes.</param>
/// <param name="Lean">How far the wind of its own way bends it, in metres.</param>
internal readonly record struct Fire(Flame Kind, Vector3 At, float Size = 1, float Lit = 1, float Light = 1, uint Key = 0, Vector3 Lean = default);

/// <summary>Draws every flame of the frame and lights the world with them.</summary>
internal sealed class Fires
{
    private readonly Mesh _sheet;
    private DynamicInstances? _sheets;
    private readonly Dictionary<Vector3, (ParticleEmitter Embers, int Seen)> _embers = [];
    private readonly List<(Vector3 At, Vector3 Light, float Range, float Weight, Flame Kind, uint Seed)> _groups = [];
    private int _frame;

    private static readonly ParticleEffect Gold = EffectLibrary.Embers(.55f) with { StartColor = new(7, 2.1f, .26f), EndColor = new(2.4f, .30f, .03f) };
    private static readonly ParticleEffect Cold = EffectLibrary.Embers(.5f) with { StartColor = new(.4f, 1.9f, 4.2f), EndColor = new(.05f, .2f, 1.4f), Rate = 5, Gravity = new(0, .5f, 0) };

    public Fires(Assets assets)
    {
        // Four rows, so that the sheet can bend.
        const int rows = 6; var vertices = new List<Vertex>(); var indices = new List<uint>();
        for (int y = 0; y <= rows; y++) foreach (int x in (int[])[-1, 1]) vertices.Add(new(new(x, y / (float)rows, 0), Vector3.UnitZ, Vector4.One, new(x, y / (float)rows)));
        for (uint y = 0; y < rows; y++) { uint a = 2 * y; indices.AddRange([a, a + 1, a + 3, a, a + 3, a + 2]); }
        _sheet = new([.. vertices], [.. indices]) { Shading = assets.Surface("night_flame").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Fog = false }) };
    }

    // Width and height of the sheet, the light at one metre and its range.
    private static (float Wide, float Tall, Vector3 Light, float Range) Look(Flame kind) => kind switch
    {
        Flame.Candle => (.021f, .066f, new(.62f, .285f, .095f), 5.5f), Flame.Torch => (.26f, .62f, new(3.4f, 1.48f, .47f), 12),
        Flame.Brazier => (.52f, 1.02f, new(7.4f, 3.1f, .95f), 17), _ => (.30f, .74f, new(.30f, .95f, 2.7f), 10),
    };

    public void Draw(Scene scene, in Sight sight, WindField wind)
    {
        _frame++; _groups.Clear(); var fires = sight.Fires; if (fires.Count == 0) return;
        float time = sight.Seconds;
        if (_sheets?.Count != fires.Count) _sheets = new(fires.Count);
        for (int i = 0; i < fires.Count; i++)
        {
            var fire = fires[i]; var (wide, tall, light, range) = Look(fire.Kind); uint seed = fire.Key > 0 ? fire.Key * 2654435761u >> 8 : Seed(fire.At); float lit = Math.Clamp(fire.Lit, 0, 1), grown = fire.Size * (.35f + .65f * lit);
            var air = fire.Kind == Flame.Candle ? Vector3.Zero : wind.At(fire.At) * (.045f * tall * fire.Size); if (fire.Key > 0) { air += fire.Lean; float most = tall * fire.Size * 1.1f; if (air.Length() > most) air *= most / air.Length(); }
            // The third axis carries the lean, since a sheet has no depth.
            var place = Matrix4x4.CreateScale(wide * grown, tall * grown, 1); (place.M31, place.M32, place.M33) = (air.X, 0, air.Z);
            place.Translation = fire.At - new Vector3(0, fire.Kind == Flame.Candle ? .004f : .05f * tall * grown, 0);
            _sheets[i] = new(place, new((seed & 0xffff) / 65536f, fire.Kind == Flame.Candle ? 0 : 1, fire.Kind == Flame.Blue ? 1 : 0, lit));
            if (lit <= 0) continue;
            if (fire.Light > 0) Group(fire.At + new Vector3(0, tall * grown * .45f, 0), light * (fire.Light * lit * fire.Size * fire.Size), range * Sqrt(fire.Size), fire.Kind, seed);
            if (fire.Kind != Flame.Candle && Vector3.DistanceSquared(fire.At, sight.Eye) < 40 * 40) Embers(scene, fire, seed, time, wind);
        }
        scene.Batches.Add(_sheets.Bind(_sheet, RenderPass.Transparent) with { SoftDistance = .05f });
        foreach (var g in _groups)
        {
            // Fires breathe, and now and then they duck.
            float s = (g.Seed & 0xffff) * .01f, breath = 1 + .16f * (Noise(time * 3.1f + s) - .5f) * 2 + .10f * (Noise(time * 9.3f + s * 3) - .5f) * 2 - .22f * Skies.Smooth(.80f, .96f, Noise(time * 1.3f + s * 7));
            sight.Lights.Add(LocalLight.Point(g.At, g.Light * (g.Kind == Flame.Candle ? .5f + .5f * breath : breath), g.Range, g.Kind != Flame.Candle || g.Light.X > 1.4f) with { Scatter = g.Kind == Flame.Blue ? .8f : .45f, Specular = .8f });
        }
        foreach (var (at, entry) in _embers) if (entry.Seen < _frame - 240) { _embers.Remove(at); break; }
    }

    // Candles that stand close together share one light, as high as the highest of them, so that it never sits inside their wax. All those on a
    // crown under the vault do too, or the crown would throw a hard shadow of each on the floor.
    private void Group(Vector3 at, Vector3 light, float range, Flame kind, uint seed)
    {
        float weight = light.X + light.Y + light.Z;
        for (int i = 0; i < _groups.Count; i++)
        {
            var g = _groups[i]; if (g.Kind != kind || Vector3.DistanceSquared(g.At, at) > (kind != Flame.Candle ? .09f : at.Y > 6 ? 9 : .85f * .85f)) continue;
            float all = g.Weight + weight; _groups[i] = (Vector3.Lerp(g.At, at, weight / all) with { Y = Max(g.At.Y, at.Y) }, g.Light + light, Max(g.Range, range) + .12f, all, kind, g.Seed); return;
        }
        _groups.Add((at, light, range, weight, kind, seed));
    }

    private void Embers(Scene scene, in Fire fire, uint seed, float time, WindField wind)
    {
        var place = fire.Key > 0 ? new Vector3(fire.Key, -1e6f, 0) : fire.At;
        if (!_embers.TryGetValue(place, out var entry))
        {
            var kind = fire.Kind == Flame.Blue ? Cold : fire.Kind == Flame.Torch ? Gold with { Rate = 6, ShapeSize = new(.06f) } : Gold;
            entry.Embers = new ParticleEmitter(kind, seed, fire.At + new Vector3(0, .1f, 0), -10) { Wind = wind.At(fire.At) };
        }
        if (fire.Key > 0) entry.Embers.Position = fire.At + new Vector3(0, .1f, 0);
        _embers[place] = (entry.Embers, _frame); entry.Embers.Advance(time); entry.Embers.Draw(scene);
    }

    private static uint Seed(Vector3 p) => unchecked(((uint)(int)(p.X * 100) * 73856093u ^ (uint)(int)(p.Y * 100) * 19349663u ^ (uint)(int)(p.Z * 100) * 83492791u) * 2654435761u >> 8);
    private static float Noise(float x) { float i = Floor(x), f = x - i; f = f * f * (3 - 2 * f); return Hash(i) + (Hash(i + 1) - Hash(i)) * f; static float Hash(float n) { float s = Sin(n * 127.1f) * 43758.547f; return s - Floor(s); } }
}
