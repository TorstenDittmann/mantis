#!/usr/bin/env dotnet
// Make the weapons of Madness out of distances: each part is a formula for how far a point is from its surface, so that edges are round, parts blend
// into each other, and the wear on every edge and the dirt in every corner can be computed. Everything is original work, MIT.
// Usage: dotnet run samples/Madness/Art/arms/forge.cs -- [NAME ...] [--cell 0.6]       Writes Art/arms/NAME.arm.
// Units are millimetres. X is right, Y is up and -Z is ahead. The middle of the right palm is the origin.
// Vertex colors: red is how exposed an edge is, green how open the place is, blue X from -100 to 100 mm, and alpha a mask that the part chooses.
// UV is ahead and up in metres, so that a surface function can cut its grain and its scratches in three dimensions.
#:property PublishAot=false
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
using System.Globalization;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static F;
using static System.MathF;

float cell = .6f; var names = new List<string>();
for (int i = 0; i < args.Length; i++) if (args[i] == "--cell") cell = float.Parse(args[++i], CultureInfo.InvariantCulture); else names.Add(args[i]);
string folder = Path.GetDirectoryName(Here())!;
var all = new Dictionary<string, Func<Part[]>> { ["revolver"] = Weapons.Revolver, ["flare"] = Weapons.Flare, ["rifle"] = Weapons.Rifle };
foreach (var (name, make) in all) if (names.Count == 0 || names.Contains(name)) Forge.Write(Path.Combine(folder, name + ".arm"), make(), cell);
static string Here([CallerFilePath] string path = "") => path;

/// <summary>A piece that moves by itself or has a surface of its own.</summary>
/// <param name="Pivot">The point that it turns around, which becomes its origin.</param>
/// <param name="Fine">Cell size compared with the others, and the share of the triangles that stays.</param>
internal sealed record Part(string Name, string Stuff, Func<Vector3, float> Shape, Vector3 Low, Vector3 High, Vector3 Pivot = default, float Fine = 1, float Keep = .3f, Func<Vector3, float>? Mask = null, bool Alone = false);

internal static class F
{
    public static Vector3 V(float ahead, float up, float right = 0) => new(right, up, -ahead);
    public static float Join(float a, float b) => Min(a, b);
    public static float Join(float a, float b, float k) { float h = Max(k - Abs(a - b), 0) / k; return Min(a, b) - h * h * k * .25f; }
    public static float Cut(float a, float b) => Max(a, -b);
    public static float Cut(float a, float b, float k) => -Join(-a, b, k);
    public static float Both(float a, float b) => Max(a, b);
    public static float Both(float a, float b, float k) => -Join(-a, -b, k);
    public static float Ball(Vector3 p, Vector3 c, float r) => (p - c).Length() - r;
    public static float Box(Vector3 p, Vector3 c, Vector3 half, float r = .5f) { var q = Vector3.Abs(p - c) - half + new Vector3(r); return Vector3.Max(q, Vector3.Zero).Length() + Min(Max(q.X, Max(q.Y, q.Z)), 0) - r; }
    /// <summary>A round bar with rounded ends, whose width may change.</summary>
    public static float Bar(Vector3 p, Vector3 a, Vector3 b, float ra, float rb = -1, float r = .5f)
    {
        if (rb < 0) rb = ra; var ab = b - a; float l = ab.Length(); ab /= l; float t = Vector3.Dot(p - a, ab), d = (p - a - ab * t).Length(), wide = ra + (rb - ra) * Math.Clamp(t / l, 0, 1), slope = 1 / Sqrt(1 + (rb - ra) * (rb - ra) / l / l);
        float x = (d - wide) * slope + r, y = Abs(t - l / 2) - l / 2 + r; return Min(Max(x, y), 0) + new Vector2(Max(x, 0), Max(y, 0)).Length() - r;
    }
    public static float Rod(Vector3 p, Vector3 a, Vector3 b, float ra, float rb) { var ab = b - a; float t = Math.Clamp(Vector3.Dot(p - a, ab) / ab.LengthSquared(), 0, 1); return ((p - a - ab * t).Length() - (ra + (rb - ra) * t)) * .96f; }
    /// <summary>A bent wire or limb through points.</summary>
    public static float Wire(Vector3 p, ReadOnlySpan<Vector3> way, float r0, float r1)
    {
        // Close to the wire, a smooth line through the points in short steps.
        float d = 1e9f; int n = way.Length - 1; for (int i = 0; i < n; i++) d = Min(d, Rod(p, way[i], way[i + 1], 0, 0)); if (d > 14) return d - Max(r0, r1);
        d = 1e9f; for (int i = 0; i < n; i++) { Vector3 a = way[Math.Max(0, i - 1)], b = way[i], c = way[i + 1], e = way[Math.Min(n, i + 2)]; var was = b; for (int k = 1; k <= 6; k++) { float t = k / 6f; var at = Through(a, b, c, e, t); float s0 = (i + t - 1 / 6f) / n, s1 = (i + t) / n; d = Min(d, Rod(p, was, at, r0 + (r1 - r0) * s0, r0 + (r1 - r0) * s1)); was = at; } } return d;
    }
    private static Vector3 Through(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    public static float Flat(Vector2 p, Vector2[] v)
    {
        float d = (p - v[0]).LengthSquared(), s = 1;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++) { var e = v[j] - v[i]; var w = p - v[i]; var b = w - e * Math.Clamp(Vector2.Dot(w, e) / e.LengthSquared(), 0, 1); d = Min(d, b.LengthSquared()); bool x = p.Y >= v[i].Y, y = p.Y < v[j].Y, z = e.X * w.Y > e.Y * w.X; if (x && y && z || !x && !y && !z) s = -s; }
        return s * Sqrt(d);
    }
    /// <summary>A side view (ahead, up) as thick as given, with rounded edges.</summary>
    public static float Plate(Vector3 p, Vector2[] side, float half, float r = .8f, float middle = 0) { float x = Flat(new(-p.Z, p.Y), side) + r, y = Abs(p.X - middle) - half + r; return Min(Max(x, y), 0) + new Vector2(Max(x, 0), Max(y, 0)).Length() - r; }
    /// <summary>A side view that is turned around an axis along the barrel, as (ahead, radius) pairs.</summary>
    public static float Turned(Vector3 p, float up, Vector2[] half, float r = 0) => Flat(new(-p.Z, new Vector2(p.X, p.Y - up).Length()), half) - r;
    /// <summary>A limb with an oval section that changes along a line of points: (ahead, up, half height, half width).</summary>
    public static float Loft(Vector3 p, ReadOnlySpan<Vector4> s, Vector2 along, float square = 2.4f)
    {
        float t = -p.Z * along.X + p.Y * along.Y; int i = 1; while (i < s.Length - 1 && t > s[i].X * along.X + s[i].Y * along.Y) i++; Vector4 a = s[i - 1], b = s[i]; float ta = a.X * along.X + a.Y * along.Y, tb = b.X * along.X + b.Y * along.Y, u = Math.Clamp((t - ta) / (tb - ta), 0, 1);
        var before = i > 1 ? s[i - 2] : a; var after = i < s.Length - 1 ? s[i + 1] : b; float uu = u * u, uuu = uu * u; var m = .5f * (2 * a + (b - before) * u + (2 * before - 5 * a + 4 * b - after) * uu + (3 * a - before - 3 * b + after) * uuu);
        float h = (-p.Z - m.X) * -along.Y + (p.Y - m.Y) * along.X, k = Pow(Pow(Abs(h) / m.Z, square) + Pow(Abs(p.X) / m.W, square), 1 / square), side = (k - 1) * Min(m.Z, m.W), end = Max(ta - t, t - tb); if (i > 1 && t < ta || i < s.Length - 1 && t > tb) end = -99; end = Max(s[0].X * along.X + s[0].Y * along.Y - t, t - (s[^1].X * along.X + s[^1].Y * along.Y));
        return Both(side, end, 5) * .75f;
    }
    public static Vector2[] P(params float[] n) { var v = new Vector2[n.Length / 2]; for (int i = 0; i < v.Length; i++) v[i] = new(n[2 * i], n[2 * i + 1]); return v; }
    /// <summary>A smooth line through corners, for side views without kinks.</summary>
    public static Vector2[] Curvy(Vector2[] v, int steps = 5) { var o = new List<Vector2>(); int n = v.Length; for (int i = 0; i < n; i++) for (int k = 0; k < steps; k++) o.Add(Through(v[(i + n - 1) % n], v[i], v[(i + 1) % n], v[(i + 2) % n], k / (float)steps)); return [.. o]; }
    private static Vector2 Through(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    public static Vector3 Spin(Vector3 p, float up, float angle) { var (s, c) = SinCos(angle); float x = p.X, y = p.Y - up; return new(x * c - y * s, up + x * s + y * c, p.Z); }
    public static Vector3 Mirror(Vector3 p) => new(Abs(p.X), p.Y, p.Z);
}

internal static class Forge
{
    public static void Write(string path, Part[] parts, float cell)
    {
        parts = [.. parts.Select(p => p with { Low = Vector3.Min(p.Low, p.High), High = Vector3.Max(p.Low, p.High) })]; int total = 0; var made = new (Part Part, Mesh Mesh)[parts.Length];
        Parallel.For(0, parts.Length, new() { MaxDegreeOfParallelism = 4 }, i => made[i] = (parts[i], Build(parts[i], parts, cell * parts[i].Fine)));
        foreach (var (part, mesh) in made) { total += mesh.IndexCount / 3; Console.WriteLine($"  {part.Name,-12}{mesh.IndexCount / 3,8} triangles"); }
        Pack.Save(path, made.Select(m => (m.Part.Name, m.Part.Stuff, m.Part.Pivot / 1000, m.Mesh))); Console.WriteLine($"{Path.GetFileName(path)}: {total} triangles, {new FileInfo(path).Length / 1024} KB");
    }

    private static Vector3 Slope(Func<Vector3, float> f, Vector3 p, float h) { var n = new Vector3(f(p + new Vector3(h, 0, 0)) - f(p - new Vector3(h, 0, 0)), f(p + new Vector3(0, h, 0)) - f(p - new Vector3(0, h, 0)), f(p + new Vector3(0, 0, h)) - f(p - new Vector3(0, 0, h))); float l = n.Length(); return l > 1e-9f ? n / l : Vector3.UnitY; }

    private static Mesh Build(Part part, Part[] others, float s)
    {
        // The middle of a cell of a net lies on the surface. Blocks far from the surface are never looked at.
        var f = part.Shape; var low = part.Low - new Vector3(2 * s); var size = part.High - part.Low + new Vector3(4 * s); int nx = (int)(size.X / s) + 2, ny = (int)(size.Y / s) + 2, nz = (int)(size.Z / s) + 2; const int B = 8; var field = new float[nx * ny * nz]; Array.Fill(field, 1e3f); int At(int x, int y, int z) => x + nx * (y + ny * z);
        Parallel.For(0, (nz + B - 1) / B, bz => { for (int by = 0; by * B < ny; by++) for (int bx = 0; bx * B < nx; bx++) { var middle = low + new Vector3(bx + .5f, by + .5f, bz + .5f) * (B * s); float d = f(middle); if (Abs(d) > B * s * 1.35f) { if (d < 0) for (int z = bz * B; z < Math.Min(nz, bz * B + B); z++) for (int y = by * B; y < Math.Min(ny, by * B + B); y++) for (int x = bx * B; x < Math.Min(nx, bx * B + B); x++) field[At(x, y, z)] = d; continue; } for (int z = bz * B; z < Math.Min(nz, bz * B + B); z++) for (int y = by * B; y < Math.Min(ny, by * B + B); y++) for (int x = bx * B; x < Math.Min(nx, bx * B + B); x++) field[At(x, y, z)] = f(low + new Vector3(x, y, z) * s); } });
        var index = new Dictionary<int, uint>(); var points = new List<Vector3>(); var faces = new List<uint>();
        uint Net(int x, int y, int z)
        {
            int at = At(x, y, z); if (index.TryGetValue(at, out uint k)) return k; var sum = Vector3.Zero; int n = 0; Span<float> c = stackalloc float[8]; for (int i = 0; i < 8; i++) c[i] = field[At(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2))];
            for (int i = 0; i < 8; i++) for (int a = 0; a < 3; a++) { int j = i | 1 << a; if (j == i || c[i] < 0 == c[j] < 0) continue; float t = c[i] / (c[i] - c[j]); var p = new Vector3(i & 1, i >> 1 & 1, i >> 2); p[a] = t; sum += p; n++; }
            var q = low + (new Vector3(x, y, z) + sum / n) * s; for (int i = 0; i < 3; i++) { var g = Slope(f, q, s * .2f); q -= g * Math.Clamp(f(q), -s * .4f, s * .4f); } index[at] = k = (uint)points.Count; points.Add(q); return k;
        }
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            bool here = field[At(x, y, z)] < 0;
            void Face(bool there, uint a, uint b, uint c, uint d) { if (there == here) return; if (!here) (b, d) = (d, b); faces.AddRange([a, b, c, a, c, d]); }
            Face(field[At(x + 1, y, z)] < 0, Side(x, y - 1, z - 1, 0), Side(x, y, z - 1, 0), Side(x, y, z, 0), Side(x, y - 1, z, 0)); Face(field[At(x, y + 1, z)] < 0, Side(x - 1, y, z - 1, 1), Side(x - 1, y, z, 1), Side(x, y, z, 1), Side(x, y, z - 1, 1)); Face(field[At(x, y, z + 1)] < 0, Side(x - 1, y - 1, z, 2), Side(x, y - 1, z, 2), Side(x, y, z, 2), Side(x - 1, y, z, 2));
            uint Side(int i, int j, int k, int axis) { bool there = axis == 0 ? field[At(x + 1, y, z)] < 0 : axis == 1 ? field[At(x, y + 1, z)] < 0 : field[At(x, y, z + 1)] < 0; return there == here ? 0 : Net(i, j, k); }
        }
        if (points.Count == 0) throw new InvalidDataException($"{part.Name} is empty."); var plain = new Mesh([.. points.Select(p => new Vertex(p, Vector3.UnitY, Vector4.One, default))], [.. faces]); int had = faces.Count / 3; if (had > MeshReducer.MaxTriangles) return Build(part, others, s * 1.25f);
        // The normal must not matter while triangles are taken away, only the shape.
        var bent = new Mesh([.. points.Select(p => new Vertex(p, Slope(f, p, s * .25f), Vector4.One, default))], [.. faces]); var less = MeshReducer.Simplify(bent, Math.Max(200, (int)(had * part.Keep))); var rest = others.Where(o => o.Alone == part.Alone).ToArray(); var vertices = less.Vertices.ToArray();
        Parallel.For(0, vertices.Length, i =>
        {
            var p = vertices[i].Position; var n = Slope(f, p, .12f); float h = 1.5f, sum = 0; for (int a = 0; a < 3; a++) { Vector3 e = default; e[a] = h; sum += f(p + e) + f(p - e); } float bend = Math.Clamp((sum - 6 * f(p)) / h * .75f, -1, 1);
            float open = 1; for (int k = 1; k <= 5; k++) { float far = k * k * .9f, d = 1e9f; var q = p + n * far; foreach (var o in rest) if (d > -5) d = Min(d, Outside(o, q)); open -= (far - Max(0, Min(far, d))) / far * (.42f / k); }
            vertices[i] = new((p - part.Pivot) / 1000, n, new(Math.Clamp(bend, 0, 1), Math.Clamp(open, 0, 1), Math.Clamp(.5f + p.X / 200, 0, 1), Math.Clamp(part.Mask?.Invoke(p) ?? 0, 0, 1)), new(-p.Z / 1000, p.Y / 1000));
        });
        return new(vertices, less.Indices);
    }
    private static float Outside(Part o, Vector3 p) { var q = Vector3.Max(Vector3.Max(o.Low - p, p - o.High), Vector3.Zero); float far = q.Length(); return far > 25 ? far : o.Shape(p); }
}

/// <summary>
/// Writes the parts of a weapon as Arms/Forging.cs reads them, deflated, because a browser cannot open Brotli. A corner takes thirteen bytes: its place in 16 bits, its normal as a point
/// on an octahedron, and three shares: edge, open, mask. Everything else follows from the place.
/// </summary>
internal static class Pack
{
    public static void Save(string path, IEnumerable<(string Name, string Stuff, Vector3 Pivot, Mesh Mesh)> parts)
    {
        var all = parts.ToArray(); using var o = new BinaryWriter(new DeflateStream(File.Create(path), CompressionLevel.SmallestSize)); o.Write((byte)all.Length);
        foreach (var (name, stuff, pivot, mesh) in all)
        {
            // Corners in the order in which the triangles first use them, so that neighbours lie next to each other in the file.
            var order = new int[mesh.Vertices.Length]; Array.Fill(order, -1); var list = new List<Vertex>(); foreach (uint i in mesh.Indices) if (order[i] < 0) { order[i] = list.Count; list.Add(mesh.Vertices[i]); }
            var low = new Vector3(1e9f); var high = -low; foreach (var v in list) { low = Vector3.Min(low, v.Position); high = Vector3.Max(high, v.Position); } var size = Vector3.Max(high - low, new(1e-6f));
            o.Write(name); o.Write(stuff); foreach (var v in new[] { pivot, low, size }) { o.Write(v.X); o.Write(v.Y); o.Write(v.Z); } o.Write(list.Count); o.Write(mesh.IndexCount);
            for (int axis = 0; axis < 3; axis++) { int was = 0; foreach (var v in list) { int at = (int)MathF.Round((v.Position[axis] - low[axis]) / size[axis] * 65535); o.Write((ushort)(at - was)); was = at; } }
            foreach (var v in list) { var n = v.Normal / (Abs(v.Normal.X) + Abs(v.Normal.Y) + Abs(v.Normal.Z)); var q = new Vector2(n.X, n.Y); if (n.Z < 0) q = (Vector2.One - new Vector2(Abs(n.Y), Abs(n.X))) * new Vector2(n.X >= 0 ? 1 : -1, n.Y >= 0 ? 1 : -1); o.Write((short)MathF.Round(q.X * 32767)); o.Write((short)MathF.Round(q.Y * 32767)); }
            foreach (int part in new[] { 0, 1, 3 }) foreach (var v in list) o.Write((byte)(v.Color[part] * 255 + .5f)); int last = 0; foreach (uint i in mesh.Indices) { int at = order[i], by = at - last; o.Write7BitEncodedInt(by << 1 ^ by >> 31); last = at; }
        }
    }
}

/// <summary>The weapons, drawn after what an expedition of 1930 carried, and with no maker's name.</summary>
internal static class Weapons
{
    // A checkered field on a grip: 1 inside of it.
    private static float Field(Vector3 p, Vector2[] side, float edge) => Math.Clamp(-(Flat(new(-p.Z, p.Y), side) + edge) * 1.5f, 0, 1);
    private static float Screw(Vector3 p, Vector3 at, float side, float r) { var head = Bar(p, at, at + new Vector3(side * 1.1f, 0, 0), r, r * .92f, .3f); var slot = Box(p, at + new Vector3(side * 1.2f, 0, 0), new(.7f, r * 1.2f, .45f), .1f); return Cut(head, slot, .2f); }
    private static readonly Vector3 Bore = V(55, 75);

    /// <summary>A six-shooter that breaks open at the top and throws its cases out. Ahead 0 is the middle of the cylinder, up 0 the axis of the bore.</summary>
    public static Part[] Revolver()
    {
        const float axis = -13.5f; Vector3 Q(Vector3 p) => p - Bore; Vector3 At(float ahead, float up, float right = 0) => V(ahead, up, right) + Bore;
        var grip = Curvy(P(-33, -40, -35, -58, -41, -76, -47, -93, -50, -108, -58, -117, -72, -116, -79, -106, -76, -90, -69, -70, -63, -50, -60, -34, -55, -22, -44, -20, -36, -28)); var panel = Curvy(P(-38, -45, -39, -58, -45, -77, -51, -95, -54, -107, -60, -113, -70, -112, -75, -105, -72.5f, -90, -65.5f, -71, -59.5f, -51, -57, -38, -51, -31, -42, -34));
        float Frame(Vector3 w)
        {
            var p = Q(w); var side = P(49, -25, 51, -33, 46, -39, 24, -42, -8, -42, -24, -41, -34, -46, -52, -40, -60, -28, -58, -14, -50, -8, -42, -2, -36, 4, -30, 8.5f, -23.2f, 8.5f, -23.2f, -36.8f, 33, -36.8f, 40, -25);
            float body = Plate(p, side, 8.2f, 1.6f); body = Join(body, Both(Turned(p, axis, P(-23.2f, 0, -23.2f, 21.6f, -25.5f, 22.4f, -29.5f, 21, -33, 15, -34, 0), .3f), Box(p, V(-28, -14), new(23, 23, 8)), 1), 3);
            body = Join(body, Bar(p, V(43, -31, -9.6f), V(43, -31, 9.6f), 7.4f, 7.4f, 1.2f), 1.5f); body = Join(body, Plate(p, grip, 5.2f, 1), 3);
            body = Cut(body, Box(p, V(-37, 3), new(2.6f, 14, 10), .4f), .6f); body = Cut(body, Bar(p, V(-23, 0, 0), V(-40, 0, 0), 2.2f), .3f);
            // The guard of the trigger, a flat bow.
            var bow = p with { X = p.X * .62f }; body = Join(body, Wire(bow, [V(-31, -44), V(-30, -56), V(-24, -65), V(-13, -69), V(-1, -67), V(8, -59), V(12, -49), V(12, -41)], 2.3f, 2.3f), 2.5f); body = Cut(body, Box(p, V(-9, -41), new(2.2f, 3.5f, 9), .3f), .3f);
            body = Join(body, Screw(p, V(-46, -26, 8), 1, 2.6f)); body = Join(body, Screw(p, V(43, -31, 9.4f), 1, 3.4f)); body = Join(body, Screw(p, V(43, -31, -9.4f), -1, 3.4f)); return Join(body, Screw(p, V(-15, -39.5f, 8), 1, 1.9f));
        }
        float Barrel(Vector3 w)
        {
            var p = Q(w); float d = Bar(p, V(22.5f, 0), V(152, 0), 9.1f, 7.7f, .9f); d = Join(d, Box(p, V(88, 8.6f), new(2.7f, 2.6f, 63), .5f), 1.6f); d = Join(d, Plate(p, P(22.5f, -3, 22.5f, -24, 34, -24, 38, -21, 50, -20, 62, -13, 84, -7, 84, 0, 30, 0), 5.8f, 1.6f), 2.4f);
            d = Join(d, Bar(p, V(43, -31, -5.8f), V(43, -31, 5.8f), 7.2f, 7.2f, .8f), 2); d = Cut(d, Bar(p, V(43, -31, -20), V(43, -31, 20), 2.2f));
            // Over the cylinder to the latch.
            d = Join(d, Plate(p, P(31, 2, 31, 12.4f, 14, 14, -18, 14, -30, 13.4f, -34, 11.4f, -34, 8.9f, -21, 9, 21.4f, 9), 5.2f, 1.1f), 1.8f); d = Join(d, Bar(p, V(-28.5f, 11.4f, -9.6f), V(-28.5f, 11.4f, 9.6f), 3.3f, 3.3f, .8f), 1); float bumps = Abs(Sin((p.Z) * 2.4f)) * .35f; d = Join(d, Bar(p, V(-28.5f, 11.4f, 8), V(-28.5f, 11.4f, 10.4f), 4.2f, 4.2f, .8f) + bumps * .5f);
            d = Cut(d, Bar(p, V(20, 0), V(154, 0), 5.55f, 5.55f, .1f), .5f); d = Cut(d, Bar(p, V(151, 0), V(154, 0), 5.7f, 7.4f, .1f), .3f); d = Cut(d, Box(p, V(-30.5f, 14), new(1.1f, 1.8f, 4), .1f), .15f);
            // Half a coin for a sight, and a groove along the rib.
            float sight = Both(Bar(p, V(139, 10.6f, -1.05f), V(139, 10.6f, 1.05f), 7.2f, 7.2f, .4f), -(p.Y - 9.4f)); d = Join(d, sight, .8f); return Cut(d, Box(p, V(80, 11.6f), new(.7f, .5f, 50), .1f), .2f);
        }
        float Cylinder(Vector3 w)
        {
            var p = Q(w); float d = Turned(p, axis, P(-19.4f, 0, -19.4f, 20.6f, -18.6f, 21.4f, 17.6f, 21.4f, 20, 19.4f, 20, 0), .2f); float a = Atan2(p.X, p.Y - axis), step = Tau / 6; var q = Spin(p, axis, Round(a / step) * step); q = q.Z > 1e6f ? p : q; var turned = Spin(p, axis, (Floor(a / step) + .5f) * step);
            d = Cut(d, Bar(q, V(-24, 0), V(24, 0), 5.85f, 5.85f, .1f), .35f); d = Cut(d, Rod(turned, V(-3, axis + 27.6f), V(30, axis + 27.6f), 8.2f, 8.2f), .5f); d = Cut(d, Box(Spin(turned, axis, -.18f), V(-13.4f, axis + 21.6f), new(2, 1.5f, 3.4f), .5f), .25f); d = Cut(d, Bar(q, V(-20, 0), V(-18.1f, 0), 7.2f, 7.2f, .1f)); return Cut(d, Bar(p, V(-22, axis), V(24, axis), 3.4f));
        }
        float Star(Vector3 w) { var p = Q(w); float a = Atan2(p.X, p.Y - axis), step = Tau / 6; var q = Spin(p, axis, Round(a / step) * step); float d = Bar(p, V(-20.6f, axis), V(-18.6f, axis), 11.4f, 11.4f, .3f); d = Cut(d, Bar(q, V(-24, 0), V(-10, 0), 5.9f), .2f); d = Join(d, Bar(p, V(-22.2f, axis), V(-19, axis), 5.6f, 5.6f, .4f)); return Join(d, Bar(p, V(-20, axis), V(21.5f, axis), 3.1f)); }
        float Hammer(Vector3 w) { var p = Q(w); float d = Plate(p, Curvy(P(-31, -22, -37, -24, -43, -20, -43, -8, -44, 2, -50, 9, -58, 12, -59, 15.5f, -50, 15.5f, -41, 12, -35, 8, -31.5f, 3, -31, -8), 4), 2.3f, .7f); d = Join(d, Box(p, V(-54.5f, 13.6f), new(4.6f, 1.6f, 4.4f), 1.1f), 1.8f); for (int i = 0; i < 4; i++) d = Cut(d, Box(p, V(-57.5f + i * 2, 15.6f), new(6, .5f, .35f), .1f), .15f); return Join(d, Bar(p, V(-33, 0), V(-28, 0), 1.6f, .9f), 1); }
        float Trigger(Vector3 w) { var p = Q(w); return Join(Wire(p with { X = p.X * .72f }, [V(-10, -38), V(-9.5f, -46), V(-7.5f, -53), V(-3.5f, -59), V(-2.2f, -61)], 2.7f, 1.5f), Bar(p, V(-10, -38, -2.4f), V(-10, -38, 2.4f), 4.5f)); }
        float Wood(Vector3 w)
        {
            var p = Q(w); float t = Math.Clamp((-p.Y - 30) / 85, 0, 1), wide = 14.8f + 1.2f * Sin(t * 5.2f + .4f) + 1.8f * t; var core = -Flat(new(-p.Z, p.Y), panel); float bulge = wide - 9.4f * Exp(-Max(0, core) / 5.2f); float d = Max(-core + .4f, (Abs(p.X) - bulge) * .75f); d = Both(d, 5.3f - Abs(p.X), .5f); foreach (int s in new[] { -1, 1 }) d = Cut(d, Bar(p, V(-54, -66, s * 12), V(-54, -66, s * 20), 3.5f, 3.5f, .3f), .5f); return d;
        }
        float Ring(Vector3 w) { var p = Q(w); var c = V(-66, -124); var o = p - c; float round = new Vector2(o.X, o.Y).Length() - 6.6f; return Join(new Vector2(round, o.Z).Length() - 1.35f, Bar(p, V(-65.5f, -112), V(-66, -119.5f), 3.2f, 2.7f), .6f); }
        float Pins(Vector3 w) { var p = Q(w); return Join(Screw(p, V(-54, -66, 14.2f), 1, 3.2f), Screw(p, V(-54, -66, -14.2f), -1, 3.2f)); }
        var fields = Curvy(P(-43, -52, -46, -70, -53, -92, -58, -106, -68, -106, -69, -92, -62, -70, -56, -50, -50, -42));
        return
        [
            new("frame", "steel", Frame, At(-82, -120, -14), At(54, 14, 14), default, 1, .24f), new("barrel", "steel", Barrel, At(-36, -40, -12), At(153, 19, 12), At(43, -31), 1, .24f), new("cylinder", "steel", Cylinder, At(-21, -36, -22), At(21, 9, 22), At(0, axis), .85f, .16f), new("star", "worn", Star, At(-23, -27, -13), At(22, 1, 13), At(0, axis), .7f, .3f, Alone: true),
            new("hammer", "worn", Hammer, At(-62, -26, -6), At(-26, 18, 6), At(-37, -18), .6f, .28f), new("trigger", "worn", Trigger, At(-16, -64, -5), At(1, -33, 5), At(-10, -38), .6f, .28f), new("wood", "wood", Wood, At(-80, -116, -20), At(-34, -28, 20), default, .8f, .22f, w => Field(Q(w), fields, 0)), new("ring", "worn", Ring, At(-74, -134, -9), At(-58, -110, 9), default, .6f, .15f), new("pins", "worn", Pins, At(-58, -70, -17), At(-50, -62, 17), default, .5f, .2f),
            Case("case", 5.6f, 6.7f, 25, 1.4f), new("bullet", "lead", w => Turned(w, 0, Curvy(P(20, 0, 20, 5.3f, 27, 5.35f, 32, 4.5f, 36, 2.6f, 37.2f, 0), 4)), V(19, -6, -6), V(38, 6, 6), default, .5f, .12f, Alone: true),
        ];
    }
    /// <summary>A case of brass, whose rim is at the origin and whose mouth points ahead.</summary>
    private static Part Case(string name, float r, float rim, float length, float thick) => new(name, "brass", p => { float d = Turned(p, 0, P(0, 0, 0, rim - .3f, .3f, rim, 1.5f, rim, 1.6f, r - .3f, 2.4f, r, length, r - .1f, length, 0), 0); d = Cut(d, Bar(p, V(3, 0), V(length + 2, 0), r - thick * .4f), .1f); d = Cut(d, Ring(p, .1f, 2.7f)); return Cut(d, Ball(p, V(-1.2f, 0), 1.7f), .2f); static float Ring(Vector3 p, float ahead, float at) => new Vector2(new Vector2(p.X, p.Y).Length() - at, -p.Z - ahead + .1f).Length() - .25f; }, V(-1, -rim - 1, -rim - 1), V(length + 1, rim + 1, rim + 1), default, .5f, .1f, Alone: true);

    /// <summary>A signal pistol of brass that breaks open, one inch wide. Ahead 0 is the mouth of the chamber, up 0 the axis of the bore.</summary>
    public static Part[] Flare()
    {
        var bore = V(42, 75); Vector3 Q(Vector3 p) => p - bore; Vector3 At(float ahead, float up, float right = 0) => V(ahead, up, right) + bore;
        var grip = Curvy(P(-24, -34, -25, -52, -31, -72, -38, -92, -42, -108, -50, -116, -66, -114, -71, -104, -67, -86, -59, -66, -53, -46, -50, -28, -44, -14, -30, -16)); var panel = Curvy(P(-29, -38, -30, -52, -36, -73, -43, -94, -46, -106, -52, -111, -63, -110, -67, -103, -63, -87, -55, -67, -49, -47, -46, -30, -40, -22, -31, -26));
        float Frame(Vector3 w)
        {
            var p = Q(w); float d = Plate(p, P(46, -22, 50, -30, 45, -37, 20, -39, -12, -38, -26, -42, -46, -36, -52, -24, -48, -8, -40, 4, -30, 14, -20, 19, -9, 20.5f, -.6f, 20.5f, -.6f, -21, 8, -24, 34, -24), 9.4f, 2.2f); d = Join(d, Bar(p, V(-.6f, 0), V(-11, 0), 19.6f, 17.5f, 1.6f), 4); d = Join(d, Bar(p, V(40, -29, -11.4f), V(40, -29, 11.4f), 8.4f, 8.4f, 1.4f), 2); d = Join(d, Plate(p, grip, 5.6f, 1), 3);
            d = Cut(d, Box(p, V(-34, 12), new(3, 16, 11), .5f), .7f); d = Cut(d, Bar(p, V(2, 0), V(-26, 0), 2)); var bow = p with { X = p.X * .6f }; d = Join(d, Wire(bow, [V(-23, -42), V(-22, -54), V(-15, -64), V(-3, -68), V(10, -65), V(18, -56), V(21, -46), V(20, -38)], 2.5f, 2.5f), 2.5f);
            d = Join(d, Screw(p, V(40, -29, 11.2f), 1, 4)); d = Join(d, Screw(p, V(40, -29, -11.2f), -1, 4)); d = Join(d, Screw(p, V(-38, -22, 9.2f), 1, 2.8f)); return Join(d, Screw(p, V(2, -33, 9.2f), 1, 2.4f));
        }
        float Barrel(Vector3 w)
        {
            var p = Q(w); float d = Turned(p, 0, P(0, 0, 0, 18.4f, 1, 19.2f, 26, 19.2f, 29, 18, 31, 16.8f, 108, 15.9f, 110, 17.2f, 112, 18.4f, 119, 18.4f, 121, 17.2f, 121, 0), .3f); foreach (float ring in new[] { 5f, 36, 40 }) d = Join(d, Turned(p, 0, P(ring - 1.2f, 0, ring - 1.2f, ring < 20 ? 19.8f : 17.4f, ring + 1.2f, ring < 20 ? 19.8f : 17.4f, ring + 1.2f, 0), .3f), .4f);
            d = Join(d, Plate(p, P(24, -6, 24, -21, 32, -23, 34, -36, 46, -36, 50, -26, 62, -15, 62, -6), 8.4f, 2), 2.4f); d = Cut(d, Bar(p, V(40, -29, -20), V(40, -29, 20), 2.4f)); d = Join(d, Plate(p, P(1, 12, 1, 23, -13, 23.6f, -17, 22.5f, -17, 20.8f, -5, 20.8f, -1, 19, 30, 17, 30, 12), 5, 1), 1.6f); d = Cut(d, Box(p, V(-13, 23.8f), new(1.2f, 1.6f, 6), .1f), .2f); d = Join(d, Rod(p, V(115, 19), V(115, 22.8f), 1.6f, 1.6f), 1);
            d = Cut(d, Bar(p, V(-3, 0), V(124, 0), 13.3f, 13.3f, .1f), .5f); return Cut(d, Bar(p, V(-3, 0), V(1.7f, 0), 15, 15, .1f), .2f);
        }
        float Hammer(Vector3 w) { var p = Q(w); float d = Plate(p, Curvy(P(-26, -14, -33, -18, -40, -14, -41, 0, -46, 12, -56, 19, -56, 23, -46, 23, -37, 18, -29, 8, -25, 4), 4), 2.7f, .8f); d = Join(d, Box(p, V(-52, 20.8f), new(5, 1.8f, 4.8f), 1.2f), 2); for (int i = 0; i < 4; i++) d = Cut(d, Box(p, V(-55.4f + i * 2.2f, 23), new(6, .5f, .4f), .1f), .15f); return d; }
        float Trigger(Vector3 w) { var p = Q(w); return Join(Wire(p with { X = p.X * .66f }, [V(-3, -34), V(-2, -43), V(.5f, -51), V(5, -57), V(6.4f, -59)], 3, 1.7f), Bar(p, V(-3, -34, -2.6f), V(-3, -34, 2.6f), 5)); }
        float Wood(Vector3 w) { var p = Q(w); float t = Math.Clamp((-p.Y - 24) / 88, 0, 1), wide = 15.4f + 1.1f * Sin(t * 5 + .5f) + 1.6f * t; var core = -Flat(new(-p.Z, p.Y), panel); float d = Max(-core + .4f, (Abs(p.X) - wide + 9.6f * Exp(-Max(0, core) / 5.4f)) * .75f); d = Both(d, 5.7f - Abs(p.X), .5f); foreach (int s in new[] { -1, 1 }) d = Cut(d, Bar(p, V(-46, -66, s * 12), V(-46, -66, s * 20), 3.7f, 3.7f, .3f), .5f); return d; }
        float Pins(Vector3 w) { var p = Q(w); return Join(Screw(p, V(-46, -66, 14.8f), 1, 3.4f), Screw(p, V(-46, -66, -14.8f), -1, 3.4f)); }
        float Ring(Vector3 w) { var p = Q(w); var o = p - V(-58, -123); return Join(new Vector2(new Vector2(o.X, o.Y).Length() - 7, o.Z).Length() - 1.5f, Bar(p, V(-57.5f, -110), V(-58, -118), 3.4f, 2.8f), .6f); }
        // Red paper around a base of brass, folded shut in front.
        float Paper(Vector3 w) { float a = Atan2(w.X, w.Y), fold = Max(0, Cos(a * 6)) * .5f * Math.Clamp((-w.Z - 57) / 3, 0, 1); return Turned(w, 0, P(14, 0, 14, 12.6f, 58, 12.6f, 60.4f, 11.4f, 60.4f, 8.8f, 58.6f, 8, 58.6f, 0), .3f) + fold; }
        return
        [
            new("frame", "steel", Frame, At(-74, -118, -16), At(52, 24, 16), default, 1, .22f), new("barrel", "brass", Barrel, At(-20, -40, -21), At(123, 27, 21), At(40, -29), 1, .22f), new("hammer", "worn", Hammer, At(-60, -20, -7), At(-23, 26, 7), At(-33, -12), .6f, .28f), new("trigger", "worn", Trigger, At(-9, -63, -6), At(10, -28, 6), At(-3, -34), .6f, .28f), new("wood", "wood", Wood, At(-72, -114, -20), At(-26, -19, 20), default, .8f, .22f, w => Field(Q(w), panel, 5)), new("ring", "worn", Ring, At(-68, -134, -10), At(-49, -108, 10), default, .6f, .15f), new("pins", "worn", Pins, At(-50, -70, -18), At(-42, -62, 18), default, .5f, .2f),
            new("base", "brass", p => Cut(Turned(p, 0, P(0, 0, 0, 14.4f, .4f, 14.7f, 1.6f, 14.7f, 1.7f, 12.8f, 16, 12.9f, 16, 0), .15f), Ball(p, V(-1.4f, 0), 2.6f), .3f), V(-1, -16, -16), V(17, 16, 16), default, .6f, .12f, Alone: true), new("paper", "paper", Paper, V(13, -14, -14), V(62, 14, 14), default, .6f, .08f, Alone: true),
        ];
    }

    /// <summary>
    /// The seal rifle: a bolt rifle with five rounds in the stock, a half stock of walnut and open sights. Ahead and up are counted from the palm at the
    /// wrist of the stock, and the bore lies 75 mm above it.
    /// </summary>
    public static Part[] Rifle()
    {
        const float bore = 75; Vector2 A(Vector3 p) => new(-p.Z, p.Y); float Around(Vector3 p, float up = bore) => new Vector2(p.X, p.Y - up).Length();
        // How wide the barrel is, with a step where the sleeve of the rear sight ends.
        static float Wide(float u) { u = Math.Clamp(u, 200, 722); float taper = 12.9f + (7.7f - 12.9f) * MathF.Pow((u - 200) / 522, .72f); return u < 222 ? 15.4f : taper; }
        float BarrelBody(Vector3 p) { float u = -p.Z; float d = (Around(p) - Wide(u)) * .97f; return Both(d, Max(196 - u, u - 720), .9f); }
        float Barrel(Vector3 p)
        {
            float d = BarrelBody(p); d = Join(d, Turned(p, bore, P(218, 0, 218, 15.9f, 226, 15.2f, 232, 13.6f, 232, 0), .4f), 1.4f);
            // The rear sight: a sleeve, a ramp, a standing leaf with a V.
            d = Join(d, Turned(p, bore, P(262, 0, 262, 14.6f, 263, 15.2f, 309, 14.6f, 310, 14, 310, 0), .3f), .9f); d = Join(d, Plate(p, P(264, 82, 264, 91.2f, 268, 92, 276, 91, 306, 89.2f, 308, 82), 6.2f, .7f), 1.6f); var leaf = Plate(p, P(266.8f, 88, 266.8f, 98.4f, 268, 99, 269.6f, 98.4f, 269.6f, 88), 7.4f, .35f);
            float notch = Max(Abs(p.X) - Max(0, (p.Y - 95.6f) * .85f + .75f), 94.6f - p.Y); leaf = Cut(leaf, notch, .15f); d = Join(d, leaf, .4f); d = Join(d, Bar(p, V(290, 90, -7.4f), V(290, 90, 7.4f), 2, 2, .5f), .5f);
            for (int i = 0; i < 4; i++) d = Cut(d, Box(p, V(277 + i * 5.5f, 92.6f), new(9, 1.7f, .35f), .1f), .12f);
            // The front sight: a band, a ramp, a blade under a hood.
            d = Join(d, Turned(p, bore, P(682, 0, 682, 9.6f, 683, 10.4f, 707, 10.2f, 708, 9.4f, 708, 0), .3f), 1); d = Join(d, Plate(p, P(672, 81, 684, 87.4f, 707, 87.4f, 708, 81), 3.3f, .7f), 1.8f); d = Join(d, Plate(p, P(692.5f, 86, 693.2f, 95.9f, 696.4f, 96, 698.2f, 86), .95f, .2f), .3f);
            float hood = Max(Abs(new Vector2(p.X, p.Y - 94.6f).Length() - 7.2f) - .55f, Max(Max(687 + p.Z, -p.Z - 706), 87 - p.Y)); d = Join(d, hood, .5f);
            d = Cut(d, Bar(p, V(560, bore), V(730, bore), 4.15f, 4.15f, .1f), .4f); return Cut(d, Bar(p, V(718.6f, bore), V(730, bore), 4.4f, 8.2f, .1f), .4f);
        }
        float Receiver(Vector3 p)
        {
            float u = -p.Z; float ring = Turned(p, bore, P(146, 0, 146, 16.2f, 147.5f, 17.2f, 206, 17.2f, 208, 16.2f, 208, 0), .4f), bridge = Turned(p, bore, P(33, 0, 33, 14.4f, 38, 16.6f, 74, 16.6f, 75.5f, 15.6f, 75.5f, 0), .4f);
            // Flat sides below, a rail on the left between the ring and the bridge.
            float rails = Box(p, V(121, 62), new(16.4f, 19, 85), 2.4f); rails = Max(rails, p.Y - (p.X < 0 ? 79 : 68)); float d = Join(Join(ring, bridge, .6f), rails, 1.2f);
            d = Join(d, Plate(p, P(60, 86, 62, 95, 73, 95, 75, 86), 10.4f, .9f), 1.6f); d = Join(d, Plate(p, Curvy(P(44, 80, 44, 48, 8, 34, -26, 24, -30, 29.5f, -28, 36.6f, -12, 43.6f, 8, 57.2f, 22, 66.5f, 34, 75), 4), 8.6f, 2.6f), 7);
            // A thumb cut on the left, the way of the bolt, the opening above the magazine, the slot of the handle.
            d = Cut(d, Rod(p, V(105, 88, -24), V(120, 88, -24), 13, 13), 1.4f); d = Cut(d, Bar(p, V(-60, bore), V(196, bore), 9.1f, 9.1f, .1f), .4f); d = Cut(d, Box(p, V(110.5f, 62), new(7.9f, 40, 36.4f), 2.4f), .7f); d = Cut(d, Box(p, V(111, 92, 9), new(18, 15.5f, 34.2f), 2), .8f);
            d = Cut(d, Box(p, V(50, 74, 15), new(16, 5.4f, 6.8f), 1), .5f); d = Cut(d, Box(p, V(66, 98), new(6.2f, 7, 20), .8f), .5f); d = Cut(d, Box(p, V(64, 95), new(8, 1.25f, 4), .2f), .2f);
            return d;
        }
        float Bolt(Vector3 p)
        {
            // Closed, with the handle down. It is turned and drawn back by the game.
            float d = Turned(p, bore, P(24, 0, 24, 8.3f, 25, 8.75f, 192, 8.75f, 193, 8.2f, 193, 0), .15f); d = Join(d, Turned(p, bore, P(24, 0, 24, 11.6f, 25.5f, 12.4f, 40, 12.4f, 42, 11.4f, 42, 0), .4f), 1);
            var knob = V(45, 38, 62); d = Join(d, Rod(p, V(47, 68, 9), V(48, 58, 26), 6.2f, 5), 2.5f); d = Join(d, Rod(p, V(48, 58, 26), V(46, 43, 53), 5, 4.1f), 1.5f); d = Join(d, Ball(p, knob, 10.2f), 2.2f);
            // The long claw of the extractor, two lugs in front, three holes that let gas out.
            d = Join(d, Both(Max(Around(p) - 10.6f, 8 - Around(p)), Max(Max(112 + p.Z, -p.Z - 191), Max(Abs(p.Y - bore - 1) - 4.4f, -p.X)), .4f), .3f); d = Join(d, Both(Box(p, V(184, bore), new(4.6f, 13.2f, 6.4f), .5f), Around(p) - 13.1f, .4f), .5f);
            for (int i = 0; i < 2; i++) d = Cut(d, Bar(p, V(138 + i * 12, bore, -20), V(138 + i * 12, bore, 0), 2.1f), .3f); d = Cut(d, Bar(p, V(191.4f, bore), V(200, bore), 6.6f, 6.6f, .1f), .2f); return Cut(d, Bar(p, V(18, bore), V(26, bore), 5.4f), .2f);
        }
        float Shroud(Vector3 p)
        {
            float d = Turned(p, bore, Curvy(P(24, 0, 24, 12.2f, 20, 12.8f, 8, 11.6f, -2, 9.4f, -5, 7.4f, -5, 0), 4), .2f); d = Join(d, Plate(p, P(18, 78, 18, 89, 13, 91, 8, 90.6f, 4, 86, 4, 78), 3.1f, .8f), 1.6f);
            // The wing of the safety lies over to the left.
            d = Join(d, Rod(p, V(13, 88.5f, -2), V(11, 88, -17), 3, 4.2f), 1.4f); d = Join(d, Bar(p, V(2, bore), V(-15, bore), 5.2f, 5.6f, 1), .8f); for (int i = 0; i < 4; i++) d = Cut(d, Turned(p, bore, P(-7 - i * 2, 5.1f, -7 - i * 2, 7, -7.8f - i * 2, 7, -7.8f - i * 2, 5.1f), 0), .15f); return d;
        }
        float Guard(Vector3 p)
        {
            // Bow and floor plate, one piece of steel under the stock.
            var bow = p with { X = p.X * .5f }; float d = Plate(p, P(-10, -11, -10, -8, 74, 6, 160, 17.4f, 172, 18.6f, 172, 15, 160, 13.4f, 74, 1.6f, 20, -7), 9.6f, .9f); d = Join(d, Wire(bow, [V(-8, -9), V(2, -24), V(16, -33), V(34, -34), V(52, -27), V(62, -13), V(68, 1)], 2.7f, 2.7f), 2.4f);
            d = Join(d, Bar(p, V(82, 0), V(82, 3.4f), 4.4f, 4.4f, .6f), .4f); return Cut(d, Box(p, V(40, -4), new(3.2f, 7, 11), 1), .4f);
        }
        float Trigger(Vector3 p) => Wire(p with { X = p.X * .7f }, [V(44, 12), V(41, 0), V(39.6f, -8), V(41.6f, -16), V(46, -23)], 3.2f, 1.8f);
        Vector4[] line = [new(-300, -23, 61, 20.5f), new(-225, -12, 53, 21), new(-140, 3, 39.5f, 20.5f), new(-72, 10.5f, 27, 18.6f), new(-24, 13, 21.5f, 17.8f), new(8, 25, 31, 20.8f), new(34, 35, 34.5f, 22.6f), new(64, 38.5f, 33.5f, 23.2f), new(110, 43, 33, 24), new(190, 48.5f, 28.5f, 23), new(300, 55, 22, 20.4f), new(410, 61.5f, 16, 16.6f), new(444, 63, 14.4f, 16), new(458, 62.4f, 16, 17.2f)];
        float Stock(Vector3 p)
        {
            float d = Loft(p, line, Vector2.UnitX, 2.35f); // Half a pistol grip, cut off flat below, that flows into the wrist and into the belly.
            var g = p with { X = p.X * 1.06f }; float half = Join(Rod(g, V(24, 12), V(-16, -14), 19, 17.6f), Rod(g, V(-16, -14), V(-37, -36), 17.6f, 18.4f), 14); half = Both(half, Dot2(A(p), new(-35, -36), new(-.60f, -.80f)), 3); d = Join(d, half, 30);
            d = Both(d, p.Y - (68.5f + 5 * Math.Clamp((-p.Z - 150) / 60, 0, 1)), 2.4f); d = Cut(d, Join(BarrelBody(p) - .55f, p.Y > bore ? Abs(p.X) - Wide(-p.Z) - .55f + Max(0, 180 + p.Z) : 99), .6f);
            // The bed of the action, and the line along which the wood is let in around it.
            d = Cut(d, Box(p, V(121, 80), new(16.8f, 37.4f, 85.6f), 2.6f), .7f); d = Cut(d, Plate(p, [.. Curvy(P(44, 80, 44, 47.6f, 8, 33.6f, -26, 23.6f, -30.6f, 29), 4).Take(17), new(-30.6f, 110), new(44, 110)], 8.9f, 2.6f), 1.7f); d = Cut(d, Bar(p, V(20, bore), V(50, bore), 15.4f), 1); d = Cut(d, Rod(p, V(47, 66, 16), V(47, 44, 60), 8.4f, 8.4f), 3); d = Cut(d, Box(p, V(45, -2), new(3.6f, 30, 14), 1), .5f);
            d = Cut(d, Plate(p, P(-10.6f, -20, -10.6f, -7.6f, 74, 6.4f, 160, 17.8f, 172.6f, 19, 172.6f, -20), 10, .8f), .5f); foreach (int side in new[] { -1, 1 }) d = Cut(d, Bar(p, V(176, 46, side * 19), V(176, 46, side * 30), 5.4f, 5.4f, .3f), .5f); return Both(d, -p.Z - 460, .4f);
        }
        static float Dot2(Vector2 p, Vector2 at, Vector2 n) => Vector2.Dot(p - at, n);
        float Plate2(Vector3 p) { var outer = Loft(p, [new(-306, -23, 61, 20.4f), new(-298, -23, 61.2f, 20.6f)], Vector2.UnitX, 2.35f); float d = Both(outer, Max(-303.5f - (-p.Z) - .00075f * (p.Y + 23) * (p.Y + 23), -p.Z + 299.4f), 1); d = Cut(d, Bar(p, V(-306, 12), V(-302, 12), 4), .2f); return Cut(d, Bar(p, V(-306, -58), V(-302.4f, -58), 4), .2f); }
        float Bands(Vector3 p)
        {
            // Swivels for the sling, the cross bolt, screws of the butt plate.
            float d = 1e3f; d = Join(d, Turned(p, bore, P(520, 9, 520, 12.4f, 530, 12.3f, 530, 9), .4f)); d = Join(d, Rod(p, V(525, 63), V(525, 58), 3.4f, 3), 1); d = Join(d, Loop(p, V(525, 50.5f), 11, 6.6f, 1.45f)); d = Join(d, Bar(p, V(-232, -61), V(-232, -72), 5.6f, 4, .6f)); d = Join(d, Loop(p, V(-232, -77), 11, 6.6f, 1.45f), .3f);
            foreach (int side in new[] { -1, 1 }) d = Join(d, Screw(p, V(176, 46, side * 20.4f), side, 5.2f)); return d;
        }
        static float Loop(Vector3 p, Vector3 c, float wide, float high, float r) { var q = p - c; var e = new Vector2(Max(Abs(q.X) - wide + 3, 0), Max(Abs(q.Y) - high + 3, 0)); return new Vector2(e.Length() + Min(Max(Abs(q.X) - wide + 3, Abs(q.Y) - high + 3), 0) - 3, q.Z).Length() - r; }
        float Follower(Vector3 p) { float d = Box(p, V(110, 50), new(6.8f, 2, 34), .6f); return Join(d, Box(p, V(110, 53, -2.4f), new(2.6f, 2.4f, 32), .8f), .8f); }
        var grip = Curvy(P(14, 26, 20, 12, 6, -4, -12, -21, -29, -34, -43, -30, -47, -14, -36, 4, -20, 18, -2, 27)); var fore = Curvy(P(250, 62, 262, 46, 300, 41, 372, 47, 392, 54, 372, 63, 310, 63));
        return
        [
            new("stock", "stock", Stock, V(-302, -90, -28), V(462, 80, 28), default, 1.6f, .3f, p => Math.Max(Field(p, grip, 0), Field(p, fore, 0))), new("barrel", "steel", Barrel, V(190, 56, -17), V(724, 102, 17), default, 1.1f, .42f), new("receiver", "steel", Receiver, V(-30, 8, -22), V(212, 100, 22), default, 1, .45f),
            new("bolt", "bright", Bolt, V(22, 24, -15), V(196, 92, 75), V(0, bore), .9f, .22f), new("shroud", "steel", Shroud, V(-18, 60, -20), V(26, 106, 15), V(0, bore), .7f, .25f), new("guard", "steel", Guard, V(-14, -40, -12), V(176, 22, 12), default, .9f, .2f), new("trigger", "worn", Trigger, V(36, -26, -6), V(49, 17, 6), V(44, 12), .6f, .25f),
            new("plate", "worn", Plate2, V(-312, -88, -24), V(-296, 42, 24), default, 1, .2f), new("bands", "worn", Bands, V(-240, -90, -27), V(532, 90, 27), default, 1, .3f), new("follower", "worn", Follower, V(74, 46, -9), V(146, 58, 9), default, .8f, .15f),
            new("case", "brass", p => { float d = Turned(p, 0, P(0, 0, 0, 5.6f, .4f, 5.95f, 1.3f, 5.95f, 1.6f, 5, 2.6f, 5, 3.4f, 5.95f, 44, 5.5f, 48.5f, 4.35f, 57, 4.3f, 57, 0), .08f); d = Cut(d, Bar(p, V(4, 0), V(60, 0), 3.95f), .1f); return Cut(d, Ball(p, V(-1.2f, 0), 1.9f), .2f); }, V(-1, -7, -7), V(58, 7, 7), default, .5f, .1f, Alone: true),
            new("bullet", "copper", p => Turned(p, 0, Curvy(P(50, 0, 50, 3.9f, 62, 3.95f, 70, 3.7f, 76, 2.7f, 80, 1.2f, 81, 0), 4), 0), V(49, -5, -5), V(82, 5, 5), default, .4f, .12f, Alone: true),
        ];
    }
}
