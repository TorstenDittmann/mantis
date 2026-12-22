using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Smooth value noise from an integer hash. It only shapes scenery.</summary>
internal static class Noise
{
    public static float Hash(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665);
        h = (h ^ (h >> 13)) * 1274126177;
        return (h ^ (h >> 16)) / (float)uint.MaxValue;
    }

    public static float At(float x, float y, int seed)
    {
        int xi = (int)Floor(x), yi = (int)Floor(y);
        float fx = Ease(x - xi), fy = Ease(y - yi);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    public static float Layers(float x, float y, int seed, int count)
    {
        float sum = 0, weight = .5f, total = 0;
        for (int i = 0; i < count; i++, x *= 2.03f, y *= 2.03f, weight *= .5f)
        {
            sum += weight * At(x, y, seed + i);
            total += weight;
        }
        return sum / total;
    }

    public static float Ease(float t) => Rise(0, 1, t);
    public static float Rise(float from, float to, float x)
    {
        float t = Math.Clamp((x - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }
}

/// <summary>Six-sided stones with worn edges, cut to the exact size of their colliders.</summary>
internal static class Masonry
{
    /// <summary>Corners follow the bits of their index: 1 is +X, 2 is +Y, 4 is +Z.</summary>
    public static Mesh Cut(ReadOnlySpan<Vector3> corners, float bevel, Vector3 color, PbrMaterial material)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        var middle = Vector3.Zero;
        foreach (var corner in corners) middle += corner / 8;
        var inset = new Vector3[8, 3];
        void Polygon(Vector4 tone, params ReadOnlySpan<Vector3> points)
        {
            var normal = Vector3.Normalize(Vector3.Cross(points[1] - points[0], points[2] - points[0]));
            bool turned = Vector3.Dot(normal, points[0] - middle) < 0;
            if (turned) normal = -normal;
            uint first = (uint)vertices.Count;
            foreach (var p in points) vertices.Add(new(p, normal, tone, default));
            for (uint i = 2; i < points.Length; i++)
                indices.AddRange(turned ? [first, first + i, first + i - 1] : [first, first + i - 1, first + i]);
        }
        Vector4 plain = new(color, 1), worn = new(color * 1.22f, 1);
        for (int c = 0; c < 8; c++)
            for (int axis = 0; axis < 3; axis++)
            {
                var p = corners[c];
                for (int other = 0; other < 3; other++)
                    if (other != axis) p += Vector3.Normalize(corners[c ^ (1 << other)] - corners[c]) * bevel;
                inset[c, axis] = p;
            }
        for (int axis = 0; axis < 3; axis++)
        {
            int u = 1 << (axis + 1) % 3, v = 1 << (axis + 2) % 3, w = 1 << axis;
            foreach (int side in (ReadOnlySpan<int>)[0, w])
                Polygon(plain, inset[side, axis], inset[side | u, axis], inset[side | u | v, axis], inset[side | v, axis]);
            // Four edges run along this axis, each between the faces of the other two axes.
            int a = (axis + 1) % 3, b = (axis + 2) % 3;
            foreach (int edge in (ReadOnlySpan<int>)[0, u, v, u | v])
                Polygon(worn, inset[edge, a], inset[edge | w, a], inset[edge | w, b], inset[edge, b]);
        }
        for (int c = 0; c < 8; c++) Polygon(worn, inset[c, 0], inset[c, 1], inset[c, 2]);
        return new([.. vertices], [.. indices]) { Material = material };
    }

    public static Mesh Box(Vector3 size, float bevel, Vector3 color, PbrMaterial material)
    {
        Span<Vector3> corners = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
            corners[i] = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1) * size / 2;
        return Cut(corners, bevel, color, material);
    }

    /// <summary>One solid wall drawn as staggered courses of cut stone.</summary>
    public static Mesh Wall(Vector3 size, float bevel, Vector3 color, PbrMaterial material)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        int courses = Math.Max(1, (int)Round(size.Y / .95f)), deep = Math.Max(1, (int)Round(size.Z / 1.7f));
        float height = size.Y / courses, depth = size.Z / deep;
        for (int c = 0; c < courses; c++)
            for (int k = 0; k < deep; k++)
            {
                int count = Math.Max(1, (int)Round(size.X / 1.75f));
                float width = size.X / count;
                bool shifted = count > 1 && (c + k) % 2 == 1;
                for (int i = 0; i < count + (shifted ? 1 : 0); i++)
                {
                    float from = shifted ? Max(0, (i - .5f) * width) : i * width, to = shifted ? Min(size.X, (i + .5f) * width) : (i + 1) * width;
                    // Stones inside the wall are never seen.
                    if (k > 0 && k < deep - 1 && c < courses - 1 && from > 0 && to < size.X) continue;
                    float tone = .84f + .3f * Noise.Hash(c * 31 + i, k + 3, 77);
                    var stone = Box(new(to - from - .02f, height - .02f, depth - .02f), bevel, color * tone, material);
                    var at = new Vector3((from + to - size.X) / 2, (c + .5f) * height - size.Y / 2, (k + .5f) * depth - size.Z / 2);
                    Append(vertices, indices, stone, at);
                }
            }
        return new([.. vertices], [.. indices]) { Material = material };
    }

    /// <summary>Several boxes in one mesh, such as planks and their iron straps.</summary>
    public static Mesh Boxes(PbrMaterial material, params ReadOnlySpan<(Vector3 Center, Vector3 Size, Vector3 Color)> parts)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        foreach (var (center, size, color) in parts)
            Append(vertices, indices, Box(size, Min(.04f, Min(size.X, Min(size.Y, size.Z)) * .2f), color, material), center);
        return new([.. vertices], [.. indices]) { Material = material };
    }

    private static void Append(List<Vertex> vertices, List<uint> indices, Mesh mesh, Vector3 offset)
    {
        uint first = (uint)vertices.Count;
        foreach (var v in mesh.Vertices) vertices.Add(v with { Position = v.Position + offset });
        foreach (uint i in mesh.Indices) indices.Add(first + i);
    }

    /// <summary>A swallow-tailed cloth along +X with a ripple in it, hung from the top of its pole.</summary>
    public static Mesh Cloth(float length, float drop, PbrMaterial material)
    {
        const int steps = 14;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, x = t * length, bend = 5.5f * t, z = .13f * t * Sin(bend), slope = .13f * (Sin(bend) + bend * Cos(bend)) / length;
            var normal = Vector3.Normalize(new Vector3(-slope, 0, 1));
            for (int row = 0; row < 3; row++)
            {
                // The middle of the free edge is cut back into a notch.
                float along = row == 1 ? x * (1 - .28f * t) : x;
                vertices.Add(new(new(along, -drop * row / 2 - .1f * t * t, z), normal, Vector4.One, default));
            }
            if (i == 0) continue;
            uint a = (uint)(3 * (i - 1)), b = (uint)(3 * i);
            for (uint row = 0; row < 2; row++) indices.AddRange([a + row, a + row + 1, b + row, b + row, a + row + 1, b + row + 1]);
        }
        return new([.. vertices], [.. indices]) { Material = material, Maps = new(new TextureMap(Atlas.White), DoubleSided: true), Uv1 = new Vector2[vertices.Count] };
    }

    public static Mesh Wedge(float bevel, Vector3 color, PbrMaterial material)
    {
        var (s, c) = Exact.SinCos(Math.PI / Viaduct.Wedges / 2);
        Span<Vector3> corners = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float r = (i & 2) == 0 ? Viaduct.Inner : Viaduct.Outer;
            corners[i] = new Vector3(((i & 1) == 0 ? -r : r) * (float)s, r * (float)c, ((i & 4) == 0 ? -.5f : .5f) * Viaduct.Depth) - Viaduct.WedgeCenter;
        }
        return Cut(corners, bevel, color, material);
    }

    /// <summary>A flat-sided solid from triangles listed in any order around an inner point.</summary>
    public static Mesh Facets(ReadOnlySpan<Vector3> points, ReadOnlySpan<int> triangles, Vector3 inner, Vector3 color, PbrMaterial material)
    {
        var vertices = new Vertex[triangles.Length];
        var indices = new uint[triangles.Length];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - inner) < 0) (b, c) = (c, b);
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            for (int k = 0; k < 3; k++)
            {
                vertices[i + k] = new(k == 0 ? a : k == 1 ? b : c, normal, new(color, 1), default);
                indices[i + k] = (uint)(i + k);
            }
        }
        return new(vertices, indices) { Material = material };
    }

    public static Mesh Ball(float radius, int rings, PbrMaterial material, Func<Vector3, float>? shape = null, bool flat = false)
    {
        int around = rings * 2;
        var points = new List<Vector3> { new(0, 1, 0) };
        for (int r = 1; r < rings; r++)
            for (int i = 0; i < around; i++)
            {
                float a = PI * r / rings, b = Tau * i / around;
                points.Add(new(Sin(a) * Cos(b), Cos(a), Sin(a) * Sin(b)));
            }
        points.Add(new(0, -1, 0));
        int At(int r, int i) => r == 0 ? 0 : r == rings ? points.Count - 1 : 1 + (r - 1) * around + i % around;
        List<int> triangles = [];
        for (int r = 0; r < rings; r++)
            for (int i = 0; i < around; i++)
            {
                if (r > 0) triangles.AddRange([At(r, i), At(r, i + 1), At(r + 1, i)]);
                if (r < rings - 1) triangles.AddRange([At(r, i + 1), At(r + 1, i + 1), At(r + 1, i)]);
            }
        var placed = points.Select(p => p * radius * (shape?.Invoke(p) ?? 1)).ToArray();
        if (flat) return Facets(placed, triangles.ToArray(), default, Vector3.One, material);
        var vertices = points.Select((p, i) => new Vertex(placed[i], p, Vector4.One, default)).ToArray();
        return new(vertices, triangles.Select(i => (uint)i).ToArray()) { Material = material };
    }
}

/// <summary>The gorge's ground, shaped to meet the flat colliders in Viaduct.cs wherever a stone can land.</summary>
internal static class Landscape
{
    private const float Wall = Viaduct.End + Viaduct.Shoulder;
    public static float StreamX(float z) => -4.2f + 1.1f * Sin(z * .16f + .4f) - 4 * Noise.Rise(-14, -34, z);
    public static float StreamHalf(float z) => 1.45f + .35f * Sin(z * .41f) + 2.6f * Noise.Rise(-22, -31, z) * Noise.Rise(-36, -33, z);

    public static float Height(float x, float z)
    {
        float side = Abs(x), rough = Noise.Layers(x * .11f, z * .11f, 5, 3);
        // Each wall climbs in ledges and leans back from its collider, never into the playable gorge.
        float Climb(float into, float run, int seed, float along)
        {
            float t = (into - 1.5f * Noise.Layers(along * .16f, 0, seed, 2)) / run;
            if (t <= 0) return 0;
            t = Min(t, 1);
            return t + .055f * Sin(t * 18.85f);
        }
        float road = Noise.Rise(3.4f, 9, Abs(z));
        float cliff = Climb(side - Wall, 2.6f, 11, z) * (Viaduct.Road - .03f)
            + Noise.Rise(Wall + 3, Wall + 26, side) * road * (3 + 9 * rough);
        float hill = Climb(Viaduct.Back - z, 4.2f, 23, x) * Viaduct.Hill
            + Noise.Rise(Viaduct.Back - 5, Viaduct.Back - 90, z) * (14 + 26 * rough);
        float bluff = Climb(z - Viaduct.Front, 1.8f, 37, x) * Viaduct.Bluff
            + .7f * Noise.Rise(Viaduct.Front + 9, Viaduct.Front + 24, z) * rough;
        float floor = -.1f * Noise.At(x * .5f, z * .5f, 3);
        float bank = Abs(x - StreamX(z)) / StreamHalf(z);
        floor -= .5f * (1 - Noise.Rise(.55f, 1.25f, bank)) * Noise.Rise(24, 20, z);
        return floor + Max(cliff, Max(hill, bluff));
    }

    private static float[] Lines(float near, float far, params (float Edge, float Run)[] walls)
    {
        List<float> lines = [];
        float at = near;
        while (at < far)
        {
            lines.Add(at);
            float step = 1;
            foreach (var (edge, run) in walls)
            {
                float outside = run > 0 ? at - edge : edge - at;
                if (outside > Abs(run) + 1.5f) step = Max(step, Min(7, 1 + (outside - Abs(run)) * .22f));
                else if (outside > -.6f) step = .3f;
            }
            at += step;
        }
        lines.Add(far);
        return [.. lines];
    }

    /// <summary>Turf and bare rock as two meshes, split by slope so each takes its own finish.</summary>
    public static (Mesh Turf, Mesh Rock) Build(PbrMaterial turf, PbrMaterial rock)
    {
        var xs = Lines(-150, 150, (Wall, 4), (-Wall, -4));
        var zs = Lines(-170, 62, (Viaduct.Front, 3.2f), (Viaduct.Back, -5.6f));
        var points = new Vector3[xs.Length * zs.Length];
        for (int j = 0; j < zs.Length; j++)
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i], z = zs[j];
                points[j * xs.Length + i] = new(x, Height(x, z), z);
            }
        var normals = new Vector3[points.Length];
        List<(int A, int B, int C, Vector3 Normal)> faces = [];
        void Face(int a, int b, int c)
        {
            var n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
            faces.Add((a, b, c, Vector3.Normalize(n)));
            normals[a] += n;
            normals[b] += n;
            normals[c] += n;
        }
        for (int j = 0; j + 1 < zs.Length; j++)
            for (int i = 0; i + 1 < xs.Length; i++)
            {
                int a = j * xs.Length + i, b = a + 1, c = a + xs.Length, d = c + 1;
                // Cut each cell along its flatter diagonal, so cliffs fold along their ledges.
                if (Abs(points[b].Y - points[c].Y) < Abs(points[a].Y - points[d].Y)) { Face(a, c, b); Face(b, c, d); }
                else { Face(a, c, d); Face(a, d, b); }
            }

        Mesh Collect(bool steep, PbrMaterial material)
        {
            List<Vertex> vertices = [];
            List<uint> indices = [];
            var shared = new Dictionary<int, uint>();
            foreach (var (a, b, c, normal) in faces)
            {
                if (normal.Y < .72f != steep) continue;
                foreach (int k in (ReadOnlySpan<int>)[a, b, c])
                {
                    if (!steep && shared.TryGetValue(k, out uint known)) { indices.Add(known); continue; }
                    var p = points[k];
                    uint at = (uint)vertices.Count;
                    vertices.Add(new(p, steep ? normal : Vector3.Normalize(normals[k]), new(steep ? RockTone(p) : TurfTone(p), 1), default));
                    indices.Add(at);
                    if (!steep) shared[k] = at;
                }
            }
            return new([.. vertices], [.. indices]) { Material = material };
        }
        return (Collect(false, turf), Collect(true, rock));
    }

    private static Vector3 RockTone(Vector3 p)
    {
        float band = .5f + .5f * Sin(p.Y * 2.1f + 2 * Noise.At(p.X * .1f, p.Z * .1f, 8));
        var stone = Vector3.Lerp(new(.23f, .2f, .17f), new(.36f, .31f, .25f), band);
        return Vector3.Lerp(stone, new(.12f, .15f, .06f), .55f * Noise.Rise(.5f, .75f, Noise.Layers(p.X * .3f, (p.Y + p.Z) * .3f, 9, 2)));
    }

    public static Vector3 TurfTone(Vector3 p)
    {
        float patches = Noise.Layers(p.X * .13f, p.Z * .13f, 15, 3), fine = Noise.At(p.X * .9f, p.Z * .9f, 16);
        var grass = Vector3.Lerp(new(.105f, .15f, .042f), new(.24f, .22f, .075f), Noise.Rise(.35f, .7f, patches));
        grass *= .82f + .36f * fine;
        // Bare earth: the stream bed, the building site under the viaduct, the road and the gun's bluff.
        float bank = Abs(p.X - StreamX(p.Z)) / StreamHalf(p.Z);
        float bare = p.Y < .3f ? 1 - Noise.Rise(1, 1.7f, bank) : 0;
        if (p.Y < .3f) bare = Max(bare, .8f * (1 - Noise.Rise(2, 5, Abs(p.Z - .5f) + 2.4f * patches)));
        if (Abs(p.X) > Wall && p.Z > -30) bare = Max(bare, 1 - Noise.Rise(1.4f, 2.6f, Abs(p.Z) + .8f * fine));
        if (p.Z > Viaduct.Front) bare = Max(bare, .85f * (1 - Noise.Rise(1.4f, 3.6f, Abs(p.Z - 30.4f) + 1.5f * patches)) * (Abs(p.X) < 13 ? 1 : 0));
        return Vector3.Lerp(grass, new Vector3(.25f, .19f, .125f) * (.8f + .4f * fine), bare);
    }

    public static Mesh Water(PbrMaterial material)
    {
        const int across = 6, along = 74;
        var vertices = new Vertex[(across + 1) * (along + 1)];
        List<uint> indices = [];
        for (int j = 0; j <= along; j++)
            for (int i = 0; i <= across; i++)
            {
                float z = -35.6f + j * .78f, half = StreamHalf(z) * 1.3f, u = i / (float)across;
                vertices[j * (across + 1) + i] = new(new(StreamX(z) + half * (2 * u - 1), -.17f, z), Vector3.UnitY, Vector4.One, new(half * u * .23f, z * .16f));
                if (i == across || j == along) continue;
                uint a = (uint)(j * (across + 1) + i), c = a + across + 1;
                indices.AddRange([a, c, a + 1, a + 1, c, c + 1]);
            }
        return new(vertices, [.. indices]) { Material = material, Maps = new(Normal: new(Ripples())), Uv1 = [.. vertices.Select(v => v.UV)] };
    }

    private static Atlas Ripples()
    {
        const int size = 128;
        var pixels = new byte[size * size * 4];
        float Wave(int x, int y)
        {
            float u = Tau * x / size, v = Tau * y / size;
            return Sin(3 * u + 2 * Sin(2 * v) + v) + .7f * Sin(4 * v + 2.4f * Sin(3 * u + v)) + .5f * Sin(7 * u - 5 * v + 1.7f * Sin(4 * v)) + .3f * Sin(8 * v + 11 * u + 2 * Sin(5 * u));
        }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var n = Vector3.Normalize(new(Wave(x - 1, y) - Wave(x + 1, y), Wave(x, y - 1) - Wave(x, y + 1), 5)) * .5f + new Vector3(.5f);
                int at = 4 * (y * size + x);
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = ((byte)(n.X * 255), (byte)(n.Y * 255), (byte)(n.Z * 255), 255);
            }
        return new(size, size, pixels);
    }
}

/// <summary>Dawn over hazy ridges. One radiance function paints the dome and lights the scene.</summary>
internal static class Sky
{
    private const float Bright = 3;
    public static readonly Vector3 Sun = Vector3.Normalize(new(-.82f, .42f, -.36f));

    private static Vector3 Direction(float u, float v)
    {
        float a = (u - .5f) * Tau, h = (.5f - v) * PI;
        return new(Cos(a) * Cos(h), Sin(h), Sin(a) * Cos(h));
    }

    private static Vector3 Radiance(Vector3 d, bool painted)
    {
        float toward = Max(0, Vector3.Dot(d, Sun)), up = Max(d.Y, 0);
        float near = .5f + .5f * Vector3.Dot(Vector3.Normalize(new(d.X, 0, d.Z)), Vector3.Normalize(new(Sun.X, 0, Sun.Z)));
        var horizon = Vector3.Lerp(new(.44f, .47f, .56f), new(1.25f, .74f, .42f), near * near);
        var color = Vector3.Lerp(horizon, new(.13f, .23f, .44f), Pow(Math.Clamp(up * 1.35f, 0, 1), .55f));
        color += new Vector3(1.5f, .8f, .36f) * (.55f * Pow(toward, 7) + .9f * Pow(toward, 60));
        if (!painted) return d.Y < 0 ? Vector3.Lerp(color, new(.12f, .12f, .09f), Math.Clamp(-d.Y * 5, 0, 1)) : color;

        color += new Vector3(9, 6.4f, 3.6f) * Noise.Rise(.9993f, .9997f, toward);
        float azimuth = Atan2(d.Z, d.X), slant = 1 / (up + .16f);
        float streak = Noise.Layers(d.X * slant * .7f + 9, d.Z * slant * 1.9f + 4, 41, 5);
        float cloud = Noise.Rise(.5f, .78f, streak) * Noise.Rise(.02f, .2f, up);
        color = Vector3.Lerp(color, Vector3.Lerp(new(.58f, .5f, .55f), new(1.9f, 1.15f, .7f), near * near), .72f * cloud);
        // Each nearer ridge is darker, because less lit air lies in front of it.
        for (int i = 0; i < 4; i++)
        {
            float f = 3 + 2.2f * i, crest = .155f - .035f * i;
            // The noise wraps around the full turn by sampling it on a circle.
            float ridge = crest * (.35f + 1.3f * Noise.Layers(Cos(azimuth) * f + 20, Sin(azimuth) * f + 20, 50 + 7 * i, 5));
            if (d.Y > ridge) continue;
            var air = Vector3.Lerp(new(.4f, .43f, .52f), new(1.05f, .66f, .42f), near * near);
            color = Vector3.Lerp(air, new(.055f, .075f, .07f), .2f + .2f * i) * (1 - .25f * Noise.Rise(-.1f, ridge, d.Y));
        }
        return color;
    }

    public static EnvironmentMap Light()
    {
        const int width = 128, height = 64;
        var sky = new Vector3[width * height];
        for (int i = 0; i < sky.Length; i++) sky[i] = Radiance(Direction((i % width + .5f) / width, (i / width + .5f) / height), false);
        return EnvironmentMap.Bake(width, height, sky, size: 24, samples: 48);
    }

    public static Mesh Dome()
    {
        const int width = 1536, height = 512, around = 48, up = 20;
        // The image covers the upper sky and the first few degrees below the horizon.
        const float bottom = .56f;
        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var c = Radiance(Direction((x + .5f) / width, bottom * (y + .5f) / height), true) / Bright;
                int at = 4 * (y * width + x);
                float grain = (Noise.Hash(x, y, 2) - .5f) / 255;
                byte Encode(float value)
                {
                    value = Math.Clamp(value, 0, 1);
                    float s = value <= .0031308f ? value * 12.92f : 1.055f * Pow(value, 1 / 2.4f) - .055f;
                    return (byte)Math.Clamp((s + grain) * 255 + .5f, 0, 255);
                }
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (Encode(c.X), Encode(c.Y), Encode(c.Z), 255);
            }
        var vertices = new Vertex[(around + 1) * (up + 1)];
        List<uint> indices = [];
        for (int j = 0; j <= up; j++)
            for (int i = 0; i <= around; i++)
            {
                // Stop short of the pole so every triangle has area.
                float u = i / (float)around, v = .004f + (1 - .004f) * j / up;
                var d = Direction(u, v * bottom);
                // One normal for the whole dome, facing away from the sun, so sunlight never shades the painted sky.
                vertices[j * (around + 1) + i] = new(d, -Sun, Vector4.One, new(u, v));
                if (i == around || j == up) continue;
                uint a = (uint)(j * (around + 1) + i), c = a + around + 1;
                indices.AddRange([a, a + 1, c, a + 1, c + 1, c]);
            }
        return new(vertices, [.. indices])
        {
            Material = new(new(0, 0, 0, 1), 0, 1, new Vector3(.36f * Bright)),
            Maps = new(Emissive: new(new Atlas(width, height, pixels), WrapT: 33071), DoubleSided: true),
            Uv1 = [.. vertices.Select(v => v.UV)]
        };
    }
}
