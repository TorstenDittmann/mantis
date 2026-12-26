using System.Diagnostics;
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The snow around the eye as a real surface instead of a painted one. A net of fine triangles lies over the land, as high as the snow is deep there, and the picture
/// of the <see cref="Tracks"/> presses it down. So a boot leaves a hole with walls, the feet of men and the foot of a crate stand in the snow, and wind crust has edges.
/// At its rim it lies exactly in the painted snow of <see cref="Blanket"/>, with the same normal and the same paint, so nobody sees where one ends and the other begins.
/// </summary>
internal sealed class Cover(Drifts drifts, Tracks tracks)
{
    // The net gets twice as coarse from one ring to the next. It moves in steps of its coarsest cell, so its points never slide over the snow.
    private const float Fine = .02f; private const int Half = 128, Rings = 3, Across = 128; private const float Cell = .25f, Coarsest = Fine * (1 << Rings - 1);
    /// <summary>Metres from the eye to the end of the net.</summary>
    public const float Reach = Fine * Half * (1 << Rings - 1);
    private readonly Atlas _heights = new(Across, Across * 2, new byte[Across * Across * 8]); private readonly List<(Mesh Mesh, Vector3 Middle)>[] _nets = new List<(Mesh, Vector3)>[2];
    private ShaderMaterial Look => field ??= Stock.Core.Surface("sky_cover").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Scatter = new(.10f, .13f, .17f), ScatterDepth = .012f }).With("lies", new TextureMap(_heights, WrapS: 33071, WrapT: 33071));
    private Instance[] _at = [new(Matrix4x4.CreateTranslation(float.NaN, 0, 0), Vector4.One)]; private Level? _level; private Vector4 _plot; private float _low, _range = 1; private int _drifted = -1;

    /// <summary>The eye goes faster than anybody runs, as from a plane that rolls or flies low. Nobody sees a track or the foot of a drift from there, and the snow close by would have to be worked out anew all the time.</summary>
    public static bool Rushes { get; private set; }
    private static Vector3 s_eye; private static float s_seconds;
    /// <summary>Look at where the eye is in this picture, before anything is drawn.</summary>
    public static void Follow(Vector3 eye, float seconds)
    {
        float passed = seconds - s_seconds, far = Vector3.Distance(eye, s_eye); if (passed == 0) return; (s_eye, s_seconds) = (eye, seconds);
        // Whoever is put somewhere else has not rushed there.
        if (passed is > 0 and < .5f && far < 8) Rushes = far / passed > (Rushes ? 10 : 14); else Rushes = false;
    }
    /// <summary>Whether the net lies around an eye, or the painted land is all there is.</summary>
    public static bool Lies(World world, Vector3 eye) => !Rushes && world.Level.Ground is { CellSize: <= 4 } land && world.Air.Deep <= .6f && MathF.Abs(eye.Y - land.Height(eye.X, eye.Z)) <= 9;

    public void Draw(Scene scene, World world, in Sight sight, int detail)
    {
        var eye = sight.Eye; if (world.Level is not { Blanket: { } blanket, Ground: { } land } || !Lies(world, eye)) return;
        // A new survey begins long before the net would reach beyond the old one, and takes a few pictures. Only whoever comes from somewhere else has to wait for it.
        float gone = MathF.Max(MathF.Abs(eye.X - _plot.X), MathF.Abs(eye.Z - _plot.Y)); if (_level != world.Level) _survey = null; if (_survey == null && (_level != world.Level || _drifted != drifts.Changes && world.Tick != _asked || gone > 2)) { _asked = world.Tick; _survey = Survey(world.Level, blanket, land, eye).GetEnumerator(); }
        if (_survey != null) { bool waits = _level != world.Level || gone > 3.5f; long end = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 2000; do if (!_survey.MoveNext()) _survey = null; while (_survey != null && (waits || Stopwatch.GetTimestamp() < end)); if (waits && _survey == null && (gone = MathF.Max(MathF.Abs(eye.X - _plot.X), MathF.Abs(eye.Z - _plot.Y))) > 3.5f) foreach (bool _ in Survey(world.Level, blanket, land, eye)) { } }
        int first = detail == 0 ? 1 : 0; var nets = _nets[first] ??= Weave(first); float x = MathF.Round(eye.X / Coarsest) * Coarsest, z = MathF.Round(eye.Z / Coarsest) * Coarsest; if (_at[0].Model.M41 != x || _at[0].Model.M43 != z) _at = [new(Matrix4x4.CreateTranslation(x, 0, z), Vector4.One)];
        var look = Look.With("plot", _plot).With("span", new Vector4(_low, _range, Reach, world.Level.Swept != null ? 1 : 0)); float y = land.Height(eye.X, eye.Z); var turn = new Vector2(sight.Forward.X, sight.Forward.Z); if (detail > 0) Crumbs(scene, eye, new Vector4(_low, _range, Reach, 0), world.Tick - 1 + sight.Blend);
        foreach (var (mesh, middle) in nets)
        {
            // The net goes along with the eye, but the snow that it shows stays where it is. So for whatever compares two pictures it never moves. Leave out what lies behind the back.
            var to = new Vector2(middle.X + x - eye.X, middle.Z + z - eye.Z); if (sight.Forward.Y > -.75f && Vector2.Dot(to, turn) < -middle.Y * 1.5f - 1.2f) continue;
            var half = new Vector3(middle.Y, 1.5f, middle.Y); var centre = new Vector3(middle.X + x, y, middle.Z + z); scene.Batches.Add(new(new Mesh(mesh.Vertices, mesh.Indices) { Shading = look }, _at) { Passes = RenderPass.Color, StaticTransforms = true, Bounds = new(centre - half, centre + half), Id = "snow" });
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
        foreach (var (lumps, mesh) in ((List<Instance>, Mesh)[])[(all, Lump), (fine, Grain)]) if (lumps.Count > 0) scene.Batches.Add(new(new Mesh(mesh.Vertices, mesh.Indices) { Shading = Broken.With("plot", _plot).With("span", span) }, [.. lumps]) { Passes = RenderPass.Color, StaticTransforms = true, Bounds = new(eye - new Vector3(8), eye + new Vector3(8)), Id = "clods" });
    }

    // A ball with flat sides, as snow breaks.
    private static Mesh Clod(int around, int up)
    {
        var vertices = new List<Vertex>(); var random = new Random(5); var cuts = new List<Vector4>(); for (int k = 0; k < 13; k++) { var n = Vector3.Normalize(new(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f)); cuts.Add(new(n, .62f + .3f * random.NextSingle())); }
        for (int j = 0; j <= up; j++) for (int i = 0; i <= around; i++) { var (s, c) = MathF.SinCos(i % around * MathF.Tau / around); var (a, b) = MathF.SinCos(j * MathF.PI / up); var way = new Vector3(c * a, b, s * a); float far = 1; Vector3 flat = way; foreach (var cut in cuts) { float d = Vector3.Dot(way, new(cut.X, cut.Y, cut.Z)); if (d > .05f && cut.W / d < far) { far = cut.W / d; flat = new(cut.X, cut.Y, cut.Z); } } vertices.Add(new(way * far, Vector3.Normalize(flat + way * .5f), Vector4.One, new(i, j))); }
        var indices = new List<uint>(); for (int j = 0; j < up; j++) for (int i = 0; i < around; i++) { uint o = (uint)(j * (around + 1) + i), n = o + (uint)around + 1; if (j > 0) indices.AddRange([o, o + 1, n + 1]); if (j < up - 1) indices.AddRange([o, n + 1, n]); }
        return new([.. vertices], [.. indices]);
    }

    // What lies around the eye. In the upper half of the picture: how high the land is in R and G, how high the wind has piled snow on it in B, and how deep the snow is in A. In the lower half: how hard the
    // snow is in R, how little of it a storm has swept in G, and in B how far the painted snow stands over the land. The land knows most of this only at its own points and draws a line between them, and so does this.
    private IEnumerator<bool>? _survey; private long _asked = -1; private readonly byte[] _next = new byte[Across * Across * 8]; private float[] _high = [], _over = []; private Vector4[] _colours = [];
    private IEnumerable<bool> Survey(Level level, Blanket blanket, Terrain land, Vector3 eye)
    {
        int changes = drifts.Changes; float x0 = MathF.Round(eye.X / Cell) * Cell, z0 = MathF.Round(eye.Z / Cell) * Cell, half = Across * Cell / 2, size = land.CellSize, ground = land.Height(eye.X, eye.Z);
        int u0 = (int)MathF.Floor((x0 - half) / size), v0 = (int)MathF.Floor((z0 - half) / size), wide = (int)MathF.Ceiling(2 * half / size) + 2; if (_colours.Length != wide * wide) (_high, _over, _colours) = (new float[wide * wide], new float[wide * wide], new Vector4[wide * wide]); float low = float.MaxValue, top = float.MinValue;
        for (int v = 0; v < wide; v++) { yield return true; for (int u = 0; u < wide; u++) { float x = (u0 + u) * size, z = (v0 + v) * size, y = Math.Clamp(land.Height(x, z), ground - 9, ground + 9); int k = v * wide + u; (_high[k], _over[k], _colours[k]) = (y, blanket.Over(x, z), blanket.Colour(x, z)); low = MathF.Min(low, y); top = MathF.Max(top, y); } }
        float range = MathF.Max(1, top - low); bool roofs = level.Zones.Any(r => r.Shelter > .1f && r.Low.X < x0 + half && r.High.X > x0 - half && r.Low.Z < z0 + half && r.High.Z > z0 - half);
        for (int j = 0; j < Across; j++) for (int i = 0; i < Across; i++)
        {
            if (i == 0) yield return true; float x = x0 - half + (i + .5f) * Cell, z = z0 - half + (j + .5f) * Cell, u = x / size - u0, v = z / size - v0; int a = (int)u, b = (int)v, k = b * wide + a, o = (j * Across + i) * 4, below = o + Across * Across * 4; u -= a; v -= b;
            // The same two triangles that the land has here.
            var (kx, wx) = u >= v ? (k + 1, u - v) : (k + wide, v - u); float w0 = 1 - MathF.Max(u, v), w1 = MathF.Min(u, v); float y = _high[k] * w0 + _high[kx] * wx + _high[k + wide + 1] * w1, over = _over[k] * w0 + _over[kx] * wx + _over[k + wide + 1] * w1; var colour = _colours[k] * w0 + _colours[kx] * wx + _colours[k + wide + 1] * w1;
            float drift = drifts.At(x, z), piled = Math.Clamp((drift - .02f) / .10f, 0, 1), deep = over / Blanket.Deep; if (roofs) { float under = Blanket.Beneath(level.Room(new(x, y + .4f, z))?.Shelter ?? 0); deep = under < 1 ? MathF.Min(under, Loose()) : MathF.Max(deep, Loose()); float Loose() => Blanket.Thick(level.Lies(new(x, y, z))) * Blanket.Left(1 - colour.W); }
            // Where the land shows only patches of snow it paints them itself.
            deep *= Range.Smooth(.86f, .99f, colour.X); if (drift > .05f) deep = MathF.Max(deep, .8f); colour = Vector4.Lerp(colour, new(1, .12f, 0, 1), piled); int code = (int)((y - low) / range * 65535);
            (_next[o], _next[o + 1], _next[o + 2], _next[o + 3]) = ((byte)(code >> 8), (byte)code, (byte)(255 * MathF.Min(1, drift / Highest) + .5f), (byte)(255 * MathF.Min(1, deep) + .5f)); (_next[below], _next[below + 1], _next[below + 2]) = ((byte)(255 * Math.Clamp(colour.Y, 0, 1) + .5f), (byte)(255 * Math.Clamp(colour.W, 0, 1) + .5f), (byte)(255 * Math.Clamp(over / Blanket.Deep, 0, 1) + .5f));
        }
        _next.CopyTo(_heights.Pixels, 0); _heights.MarkPixelsChanged(); (_level, _drifted, _plot, _low, _range) = (level, changes, new(x0, z0, Across * Cell, size), low, range);
    }
    private const float Highest = .6f;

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
