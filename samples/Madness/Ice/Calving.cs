using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What has come off the barrier: heaps of blocks at the foot of every fall, and once a whole piece of the face, sixty metres high, that goes down into the sea.</summary>
internal sealed class Calving : Place
{
    /// <summary>Where the great piece stands, on X. The sea reaches the wall there.</summary>
    public const float Side = -208;
    private readonly record struct Block(Vector3 At, float Size, float Turn, int Kind);
    private readonly List<Block> _heaps = []; private readonly List<(Vector3 At, float Half, uint Seed, Mesh Look)> _slabs = []; private Mesh[] _ice = []; private ParticleEmitter[] _spray = []; private int _since = -1; private bool _burst;
    /// <summary>Ticks since it cracked, or -1 while it stands.</summary>
    public int Since => _since;
    public void Begin() => _since = 0;

    public override void Lay(World world, Level level)
    {
        _heaps.Clear(); _since = -1; float mouth = South.Gully(South.Front).Middle;
        for (int i = 0; i < 1500; i++)
        {
            float R(int k) => SeededNoise.At(i, k, 0, 641); float x = -470 + 940 * R(1), s = South.Along(x), much = MathF.Max(WallShape.Fall(s, 3), .16f); if (R(2) > much || MathF.Abs(x - mouth) < 36 || MathF.Abs(x - Side) < 30) continue;
            float r = R(3), size = .35f + 3.3f * r * r * r * (.4f + .6f * much), off = R(4) * R(4) * 15 * much, z = South.Edge(x) + WallShape.At(s, 2, false).Out + off + size * .3f, ground = South.Height(x, z), y = MathF.Max(ground + size * .16f, -size * .22f); var block = new Block(new(x, y, z), size, R(5) * MathF.Tau, i % 4); _heaps.Add(block);
            if (size > .6f && MathF.Abs(x) < 130 && ground > -.6f) level.Solid([RigidShape.Box(new(size * .43f, size * .27f, size * .36f))], block.At, Turn(Vector3.UnitY, block.Turn), Stuff.Ice);
        }
    }
    public override void Tick(World world)
    {
        if (_since < 0) return; _since++; if (_since is 2 or 50) world.Say("crack", new(Side, 40, South.Edge(Side)), Vector3.UnitY, 2, "barrier"); if (_since == 132) world.Say("calve", new(Side, 2, South.Edge(Side) + 20), Vector3.UnitZ, 3, "barrier", "sea");
    }

    public override IEnumerable<float> Load(World world)
    {
        _ice = new Mesh[4]; for (int k = 0; k < 4; k++) { var shape = new Shape(); FloeShape.Chunk(shape, new(.5f, .32f, .42f), (uint)k * 37 + 11, 2, new(k == 0 ? .1f : .45f, k == 0 ? .5f : .16f, .3f, 1)); _ice[k] = shape.Build(Looks.Floe).Drawn(); } yield return .4f;
        _slabs.Clear(); foreach (var slab in Cut()) _slabs.Add(slab); _spray = []; _burst = false; yield return 1;
    }

    // The face as it stood, cut into pieces that fit together, each with a back and sides.
    private static List<(Vector3, float, uint, Mesh)> Cut()
    {
        const int wide = 84, high = 76; const float thick = 7; var at = new Vector3[wide + 1, high + 1]; var tone = new Vector4[wide + 1, high + 1]; var kind = new int[wide, high];
        Parallel.For(0, wide + 1, i => { float x = Side - 31 + 62f * i / wide, s = South.Along(x), edge = South.Edge(x), top = South.Plateau(x, edge - 6); for (int j = 0; j <= high; j++) { float v = j / (float)high, y = -3 + (top + 3) * v; var here = WallShape.At(s, MathF.Max(0, y - 1.2f), true, true); float hem = South.Smooth(31, 27, MathF.Abs(x - Side)); at[i, j] = new(x, y, edge + here.Out - 3 * (1 - hem) + .15f); tone[i, j] = new(.8f * South.Smooth(.975f, 1, v), here.Blue, 0, here.Shade); if (i < wide && j < high) kind[i, j] = WallShape.Piece(s + .3f, y); } });
        var list = new List<(Vector3, float, uint, Mesh)>(); foreach (int id in kind.Cast<int>().Distinct().Order())
        {
            Vector3 low = new(1e9f), top = new(-1e9f); for (int i = 0; i < wide; i++) for (int j = 0; j < high; j++) if (kind[i, j] == id) { low = Vector3.Min(low, at[i, j]); top = Vector3.Max(top, at[i + 1, j + 1]); } var middle = (low + top) / 2 - new Vector3(0, 0, thick / 2);
            var points = new List<Vertex>(); var corners = new List<uint>(); bool Mine(int i, int j) => i >= 0 && j >= 0 && i < wide && j < high && kind[i, j] == id;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 ta, Vector4 tb, Vector4 tc, Vector4 td, Vector3? side) { uint n = (uint)points.Count; var flat = Vector3.Normalize(Vector3.Cross(b - a, d - a)); void P(Vector3 p, Vector4 t) => points.Add(new(p - middle, flat, t, side is { } o ? new(p.Z * MathF.Abs(o.X) + p.X * (1 - MathF.Abs(o.X)), p.Z * MathF.Abs(o.Y) + p.Y * (1 - MathF.Abs(o.Y))) : new(p.X, p.Y))); P(a, ta); P(b, tb); P(c, tc); P(d, td); corners.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]); }
            var back = new Vector3(0, 0, thick); var raw = new Vector4(0, .62f, 0, .9f); for (int i = 0; i < wide; i++) for (int j = 0; j < high; j++)
            {
                if (!Mine(i, j)) continue; Vector3 a = at[i, j], b = at[i + 1, j], c = at[i + 1, j + 1], d = at[i, j + 1]; Quad(a, b, c, d, tone[i, j], tone[i + 1, j], tone[i + 1, j + 1], tone[i, j + 1], null); Quad(b - back, a - back, d - back, c - back, raw, raw, raw, raw, null);
                if (!Mine(i - 1, j)) Quad(a - back, a, d, d - back, raw, raw, raw, raw, Vector3.UnitX); if (!Mine(i + 1, j)) Quad(b, b - back, c - back, c, raw, raw, raw, raw, Vector3.UnitX); if (!Mine(i, j - 1)) Quad(a - back, b - back, b, a, raw, raw, raw, raw, Vector3.UnitY); if (!Mine(i, j + 1)) Quad(d, c, c - back, d - back, raw, raw, raw, raw, Vector3.UnitY);
            }
            list.Add((middle, (top.Y - low.Y) / 2, (uint)id, new(points.ToArray(), [.. corners]) { Shading = Looks.Cliff }));
        }
        return list;
    }

    // Where a slab is after so many seconds. The lowest goes first, those above lean out and follow. Then they swim.
    private static Matrix4x4 Fly(Vector3 at, float half, uint seed, float seconds)
    {
        float R(int k) => SeededNoise.At((int)seed, k, 0, 642); float t = seconds - .8f - at.Y / 26 - .5f * R(1); if (t <= 0) return Matrix4x4.CreateTranslation(at);
        float down = 4.4f * t * t, rest = half * (.05f + .1f * R(2)) - 5, y = at.Y - down, into = MathF.Sqrt(MathF.Max(0, (at.Y - rest) / 4.4f)), wet = t - into, lean = .09f * t * t + .05f * t; var side = new Vector3((at.X - Side) * .06f, 0, 3.2f + 2.5f * R(3)); var p = at + side * MathF.Min(t, into) + side * .6f * (1 - MathF.Exp(-MathF.Max(0, wet) * .5f)) * 3;
        if (wet > 0) { float swing = MathF.Exp(-wet * .22f); y = rest - 9 * MathF.Sin(MathF.Min(wet * 1.1f, 40)) * swing; lean = .09f * into * into + .05f * into + (1.45f - .09f * into * into) * (1 - swing) + .2f * MathF.Sin(wet * .9f) * swing; }
        return Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateRotationY((R(4) - .5f) * MathF.Min(t, 5) * .3f) * Matrix4x4.CreateTranslation(p with { Y = y });
    }

    private static readonly ParticleEffect Spray = new() { Capacity = 260, Rate = 60, Duration = 3.2f, Lifetime = new(2.6f, 5.5f), Shape = ParticleShape.Box, ShapeSize = new(26, 1, 7), Direction = Vector3.Normalize(new(0, 1, .22f)), Spread = .34f, Speed = new(18, 42), Gravity = new(0, -9.2f, 0), Drag = .22f, Size = new(6, 14), SizeCurve = new(.3f, 1, 1.7f, 2.5f), Opacity = new(.75f, .6f, .3f, 0), StartColor = new(.78f, .84f, .91f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Powder = new() { Capacity = 260, Rate = 34, Duration = 6, Lifetime = new(6, 13), Shape = ParticleShape.Box, ShapeSize = new(30, 12, 6), Direction = Vector3.Normalize(new(0, -.3f, 1)), Spread = .8f, Speed = new(3, 15), Gravity = new(0, .15f, 0), Drag = .5f, Size = new(9, 20), SizeCurve = new(.3f, 1, 1.8f, 2.7f), Opacity = new(0, .5f, .26f, 0), StartColor = new(.74f, .80f, .88f), EndColor = new(.78f, .83f, .90f), Look = ParticleLook.Puff };

    private readonly List<Instance>[] _lists = [[], [], [], []];
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_ice.Length == 0) return; var lists = _lists; foreach (var list in lists) list.Clear(); foreach (var b in _heaps) { float far = Vector3.Distance(b.At, sight.Eye); if (far > 60 + b.Size * 260) continue; lists[b.Kind].Add(new(Matrix4x4.CreateScale(b.Size) * Matrix4x4.CreateRotationZ(.35f * MathF.Sin(b.Turn * 5)) * Matrix4x4.CreateRotationY(-b.Turn) * Matrix4x4.CreateTranslation(b.At), new(1, 0, 0, 1))); }
        for (int k = 0; k < 4; k++) if (lists[k].Count > 0) scene.Batches.Add(new(_ice[k], [.. lists[k]]) { StaticTransforms = true, Id = "ice_heap" });
        float t = _since < 0 ? 0 : (_since - 1 + sight.Blend) / 60f; foreach (var (at, half, seed, look) in _slabs) scene.Batches.Add(new(look, [new(Fly(at, half, seed, t), new(0, 0, 0, 1))]) { Id = "ice_slab" });
        if (t > 1.6f && !_burst) { _burst = true; float began = sight.Seconds - (t - 1.6f); var foot = new Vector3(Side, 1, South.Edge(Side) + 20); _spray = [new(Spray, 71, foot, began), new(Powder, 72, foot + new Vector3(0, 26, -8), began), new(Spray with { Rate = 40, Speed = new(6, 18) }, 73, foot + new Vector3(0, 0, 8), began + 1)]; }
        foreach (var emitter in _spray) { emitter.Advance(sight.Seconds); emitter.Draw(scene); }
    }
}
