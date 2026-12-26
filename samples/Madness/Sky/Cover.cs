using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The snow around the eye as a real surface instead of a painted one. A net of fine triangles lies over the land, as high as the snow is deep there, and the picture
/// of the <see cref="Tracks"/> presses it down. So a boot leaves a hole with walls, the feet of men and the foot of a crate stand in the snow, and wind crust has edges.
/// </summary>
internal sealed class Cover(Drifts drifts, Tracks tracks)
{
    // The net gets twice as coarse from one ring to the next. It moves in steps of its coarsest cell, so its points never slide over the snow.
    private const float Fine = .02f; private const int Half = 128, Rings = 3, Across = 128; private const float Cell = .25f, Coarsest = Fine * (1 << Rings - 1);
    /// <summary>Metres from the eye to the end of the net.</summary>
    public const float Reach = Fine * Half * (1 << Rings - 1);
    private readonly Atlas _heights = new(Across, Across, new byte[Across * Across * 4]); private readonly List<(Mesh Mesh, Vector3 Middle)>[] _nets = new List<(Mesh, Vector3)>[2];
    private ShaderMaterial Look => field ??= Stock.Core.Surface("sky_cover").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Scatter = new(.10f, .13f, .17f), ScatterDepth = .012f }).With("lies", new TextureMap(_heights, WrapS: 33071, WrapT: 33071));
    private Level? _level; private Vector4 _plot; private float _low, _range = 1; private int _drifted = -1;

    public void Draw(Scene scene, World world, in Sight sight, int detail)
    {
        if (world.Level.Ground is not { CellSize: <= 4 } land || world.Air.Deep > .6f) return; var eye = sight.Eye; if (MathF.Abs(eye.Y - land.Height(eye.X, eye.Z)) > 9) return;
        if (_level != world.Level || _drifted != drifts.Changes || MathF.Abs(eye.X - _plot.X) > 3 || MathF.Abs(eye.Z - _plot.Y) > 3) Survey(world.Level, land, eye);
        int first = detail == 0 ? 1 : 0; var nets = _nets[first] ??= Weave(first); float x = MathF.Round(eye.X / Coarsest) * Coarsest, z = MathF.Round(eye.Z / Coarsest) * Coarsest; var at = new Vector3(x, 0, z);
        var look = Look.With("plot", _plot).With("span", new Vector4(_low, _range, Reach, world.Level.Swept != null ? 1 : 0)); float y = land.Height(eye.X, eye.Z); var turn = new Vector2(sight.Forward.X, sight.Forward.Z); if (detail > 0) Crumbs(scene, eye, new Vector4(_low, _range, Reach, 0), world.Tick - 1 + sight.Blend);
        foreach (var (mesh, middle) in nets)
        {
            // Leave out what lies behind the back.
            var to = new Vector2(middle.X + x - eye.X, middle.Z + z - eye.Z); if (sight.Forward.Y > -.75f && Vector2.Dot(to, turn) < -middle.Y * 1.5f - 1.2f) continue;
            var half = new Vector3(middle.Y, 1.5f, middle.Y); var centre = new Vector3(middle.X + x, y, middle.Z + z); scene.Batches.Add(new(new Mesh(mesh.Vertices, mesh.Indices) { Shading = look }, [new(Matrix4x4.CreateTranslation(at), Vector4.One)]) { Passes = RenderPass.Color, Bounds = new(centre - half, centre + half), Id = "snow" });
        }
    }

    /// <summary>The snow close by and what boots break loose from it.</summary>
    public void Every(Scene scene) { foreach (var look in (ShaderMaterial[])[Look, Broken]) scene.Batches.Add(new(new Mesh(Grain.Vertices, Grain.Indices) { Shading = look }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color }); }
    private ShaderMaterial Broken => field ??= Stock.Core.Surface("sky_clod").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f) { Scatter = new(.12f, .15f, .19f), ScatterDepth = .012f }).With("lies", new TextureMap(_heights, WrapS: 33071, WrapT: 33071));
    private Mesh Lump => field ??= Clod(12, 7); private Mesh Grain => field ??= Clod(6, 4);
    // What a boot breaks loose lies around its print, most of it before the toe.
    // Most are smaller than a pea, and those have fewer sides.
    private readonly List<Instance> _crumbs = [], _grains = []; private readonly Dictionary<(Vector2, int), (Instance[] Crumbs, Instance[] Grains)> _settled = [];
    private void Crumbs(Scene scene, Vector3 eye, Vector4 span, float now)
    {
        var all = _crumbs; var fine = _grains; all.Clear(); fine.Clear(); if (_settled.Count > 480) _settled.Clear();
        foreach (var (boot, tick) in tracks.Boots)
        {
            float left = tracks.Left(boot); float off = Vector2.DistanceSquared(boot.A, new(eye.X, eye.Z)); if (left < .25f || off > 49) continue;
            // A lump four steps away has as few sides as a pea at one's feet, and a pea is smaller than a pixel there.
            var into = off > 6 ? _grains : _crumbs; bool peas = off < 16;
            // Lumps that have come down stay as they lie, until the snow begins to cover them.
            bool lies = now - tick > 26 && left > .667f; if (lies && _settled.TryGetValue((boot.A, tick), out var known)) { into.AddRange(known.Crumbs); if (peas) fine.AddRange(known.Grains); continue; } int first = all.Count, firstGrain = fine.Count; var random = new Random(HashCode.Combine((int)(boot.A.X * 1000), (int)(boot.A.Y * 1000))); float R() => random.NextSingle();
            var way = boot.B - boot.A; float length = way.Length(); way /= length; var side = new Vector2(-way.Y, way.X); int count = 26 + random.Next(26);
            for (int k = 0; k < count; k++)
            {
                float around = (R() + R() - 1) * 2.6f, far = boot.Width * 1.25f + .10f * R() * R() * R() + .012f; var at = (boot.A + boot.B) / 2 + way * (MathF.Cos(around) * (length * .5f + far + .02f * R())) + side * (MathF.Sin(around) * far); float large = (.0028f + .0140f * MathF.Pow(R(), 4f)) * MathF.Min(1, left * 1.5f);
                // In the first moments it still flies from the toe.
                float flight = .16f + .26f * R(), t = Math.Clamp((now - tick) / 60 / flight, 0, 1), high = 0; if (t < 1) { at = Vector2.Lerp((boot.A + boot.B) / 2 + way * length * .3f, at, t); high = 4 * t * (1 - t) * (.02f + .45f * flight * flight); }
                var turn = Matrix4x4.CreateFromYawPitchRoll(R() * 6.28f, R() * 6.28f, R() * 6.28f); (large < .006f ? fine : all).Add(new(Matrix4x4.CreateScale(large * (.8f + .7f * R()), large * (.55f + .4f * R()), large * (.7f + .6f * R())) * turn * Matrix4x4.CreateTranslation(at.X, high, at.Y), Vector4.One));
            }
            if (lies) _settled[(boot.A, tick)] = ([.. all.Skip(first)], [.. fine.Skip(firstGrain)]);
        }
        foreach (var (lumps, mesh) in ((List<Instance>, Mesh)[])[(all, Lump), (fine, Grain)]) if (lumps.Count > 0) scene.Batches.Add(new(new Mesh(mesh.Vertices, mesh.Indices) { Shading = Broken.With("plot", _plot).With("span", span) }, [.. lumps]) { Passes = RenderPass.Color, Bounds = new(eye - new Vector3(8), eye + new Vector3(8)), Id = "clods" });
    }

    // A ball with flat sides, as snow breaks.
    private static Mesh Clod(int around, int up)
    {
        var vertices = new List<Vertex>(); var random = new Random(5); var cuts = new List<Vector4>(); for (int k = 0; k < 13; k++) { var n = Vector3.Normalize(new(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f)); cuts.Add(new(n, .62f + .3f * random.NextSingle())); }
        for (int j = 0; j <= up; j++) for (int i = 0; i <= around; i++) { var (s, c) = MathF.SinCos(i % around * MathF.Tau / around); var (a, b) = MathF.SinCos(j * MathF.PI / up); var way = new Vector3(c * a, b, s * a); float far = 1; Vector3 flat = way; foreach (var cut in cuts) { float d = Vector3.Dot(way, new(cut.X, cut.Y, cut.Z)); if (d > .05f && cut.W / d < far) { far = cut.W / d; flat = new(cut.X, cut.Y, cut.Z); } } vertices.Add(new(way * far, Vector3.Normalize(flat + way * .5f), Vector4.One, new(i, j))); }
        var indices = new List<uint>(); for (int j = 0; j < up; j++) for (int i = 0; i < around; i++) { uint o = (uint)(j * (around + 1) + i), n = o + (uint)around + 1; if (j > 0) indices.AddRange([o, o + 1, n + 1]); if (j < up - 1) indices.AddRange([o, n + 1, n]); }
        return new([.. vertices], [.. indices]);
    }

    // Where the snow lies on the land around the eye: its height in R and G, how hard it is in B, and how deep in A.
    private void Survey(Level level, Terrain land, Vector3 eye)
    {
        _level = level; _drifted = drifts.Changes; float x0 = MathF.Round(eye.X / Cell) * Cell, z0 = MathF.Round(eye.Z / Cell) * Cell, half = Across * Cell / 2; _plot = new(x0, z0, Across * Cell, 0); var high = new float[Across * Across]; float ground = land.Height(eye.X, eye.Z);
        for (int j = 0; j < Across; j++) for (int i = 0; i < Across; i++) { float x = x0 - half + (i + .5f) * Cell, z = z0 - half + (j + .5f) * Cell; high[j * Across + i] = Math.Clamp(land.Height(x, z), ground - 9, ground + 9) + drifts.At(x, z); }
        _low = high.Min(); _range = MathF.Max(1, high.Max() - _low);
        for (int k = 0; k < high.Length; k++)
        {
            float x = x0 - half + (k % Across + .5f) * Cell, z = z0 - half + (k / Across + .5f) * Cell, y = land.Height(x, z), drift = drifts.At(x, z); var kind = level.Lies(new(x, y, z)); var shade = Snow.Shade(kind); float swept = kind is Stuff.Snow or Stuff.Packed && drift < .12f ? level.Bare(x, z) * Math.Clamp((.12f - drift) / .10f, 0, 1) : 0;
            float roof = level.Room(new(x, y + .4f, z))?.Shelter ?? 0, deep = kind switch { Stuff.Snow => 1, Stuff.Packed => .62f, _ => 0 } * Math.Clamp(1.4f - roof * 2.4f, 0, 1) * Math.Clamp(1.15f - swept * 1.6f, 0, 1); if (drift > .05f) deep = MathF.Max(deep, .8f);
            int code = (int)((high[k] - _low) / _range * 65535), o = k * 4; (_heights.Pixels[o], _heights.Pixels[o + 1], _heights.Pixels[o + 2], _heights.Pixels[o + 3]) = ((byte)(code >> 8), (byte)code, (byte)(255 * float.Lerp(shade.Y, .12f, Math.Clamp(drift * 8, 0, 1))), (byte)(255 * deep));
        }
        _heights.MarkPixelsChanged();
    }

    // Squares of the net, ring after ring. Where a coarse cell touches a finer one, it takes in the point between, so that no crack opens.
    private static List<(Mesh, Vector3)> Weave(int first)
    {
        var nets = new List<(Mesh, Vector3)>();
        for (int ring = first; ring < Rings; ring++)
        {
            float cell = Fine * (1 << ring); int inner = ring == first ? 0 : Half / 2, block = 64;
            for (int bz = -Half; bz < Half; bz += block) for (int bx = -Half; bx < Half; bx += block)
            {
                if (inner > 0 && bx >= -inner && bx + block <= inner && bz >= -inner && bz + block <= inner) continue; var points = new Dictionary<(int, int), uint>(); var vertices = new List<Vertex>(); var indices = new List<uint>(); var rim = new uint[8];
                uint At(int x2, int z2) { if (points.TryGetValue((x2, z2), out uint have)) return have; vertices.Add(new(new(x2 * cell / 2, 0, z2 * cell / 2), Vector3.UnitY, Vector4.One, new(x2 * cell / 2, z2 * cell / 2))); return points[(x2, z2)] = (uint)vertices.Count - 1; }
                for (int z = bz; z < bz + block; z++) for (int x = bx; x < bx + block; x++)
                {
                    int X = x * 2, Z = z * 2, n = 0; bool west = inner > 0 && x == inner && z >= -inner && z < inner, east = inner > 0 && x + 1 == -inner && z >= -inner && z < inner, north = inner > 0 && z == inner && x >= -inner && x < inner, south = inner > 0 && z + 1 == -inner && x >= -inner && x < inner;
                    rim[n++] = At(X, Z); if (west) rim[n++] = At(X, Z + 1); rim[n++] = At(X, Z + 2); if (south) rim[n++] = At(X + 1, Z + 2); rim[n++] = At(X + 2, Z + 2); if (east) rim[n++] = At(X + 2, Z + 1); rim[n++] = At(X + 2, Z); if (north) rim[n++] = At(X + 1, Z);
                    if (n == 4) { if (((x ^ z) & 1) == 0) indices.AddRange([rim[0], rim[1], rim[2], rim[0], rim[2], rim[3]]); else indices.AddRange([rim[1], rim[2], rim[3], rim[1], rim[3], rim[0]]); continue; }
                    uint middle = At(X + 1, Z + 1); for (int k = 0; k < n; k++) indices.AddRange([middle, rim[k], rim[(k + 1) % n]]);
                }
                nets.Add((new Mesh([.. vertices], [.. indices]), new((bx + block / 2) * cell, block / 2 * cell, (bz + block / 2) * cell)));
            }
        }
        return nets;
    }
}
