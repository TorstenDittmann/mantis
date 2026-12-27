using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Broken stone that lies about: heaps, scree along the walls and single blocks. What a boot would stumble over is solid.</summary>
internal sealed class Rubble
{
    /// <summary>Broken blocks of about one metre, each from a cube that some planes have cut. The rules and the picture share them.</summary>
    private const int Kinds = 9;
    private static readonly Lazy<(Vector3[] Corners, Mesh Bare, Mesh Small)[]> Shapes = new(() => [.. Enumerable.Range(0, Kinds).Select(Break)]);
    private readonly record struct Piece(int Kind, Vector3 At, Quaternion Turn, float Size, Vector3 Tone);
    private readonly List<Piece> _pieces = []; private uint _state = 0x9e3779b9;
    public int Count => _pieces.Count;
    /// <summary>Whoever strews in <see cref="Place.Lay"/> clears first, because a place is laid again for each visit.</summary>
    public void Clear() => _pieces.Clear();

    private float Next() { _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5; return (_state & 0xffffff) / 16777216f; }
    private static Quaternion Turn(float a, float b, float c) => Exact.Mul(Exact.Turn(Vector3.UnitY, a), Exact.Mul(Exact.Turn(Vector3.UnitX, b), Exact.Turn(Vector3.UnitZ, c)));

    /// <summary>One block, with its middle at a point.</summary>
    public Rubble Block(Vector3 at, float size, Vector3? tone = null) { _pieces.Add(new((int)(Next() * Kinds) % Kinds, at, Turn(Next() * 6.28f, Next() * 6.28f, Next() * 6.28f), size, (tone ?? new(.33f, .36f, .36f)) * (.85f + Next() * .3f))); return this; }

    /// <summary>A heap that has fallen from above. Its largest stones lie in the middle and roll out to the foot.</summary>
    public Rubble Heap(Vector3 foot, float radius, float high, int stones = 40, float largest = .9f, int seed = 1)
    {
        _state = (uint)seed * 2654435761u + 99;
        for (int i = 0; i < stones; i++)
        {
            // Sunflower seeds lie evenly on a disc.
            float share = (i + .5f) / stones, r = MathF.Sqrt(share) * radius; var (s, c) = Exact.SinCos(i * 2.39996323 + seed); float size = largest * (1.05f - share * .8f) * (.55f + Next() * .7f), rise = high * MathF.Max(0, 1 - share * 1.05f) * (.75f + Next() * .4f);
            Block(foot + new Vector3(s * r, rise * .8f + size * .18f, c * r), size);
        }
        return this;
    }
    /// <summary>Small stuff along a line, such as the foot of a wall.</summary>
    public Rubble Scatter(Vector3 from, Vector3 to, float wide, int stones, float largest = .22f, int seed = 1)
    {
        _state = (uint)seed * 2654435761u + 7; var way = to - from; var side = Exact.Scale(new Vector3(-way.Z, 0, way.X), wide / MathF.Max(.01f, Exact.Length(way)));
        for (int i = 0; i < stones; i++) { float off = Next(); off *= off; float size = largest * (.15f + .85f * MathF.Pow(Next(), 3)); Block(from + way * Next() + side * off + new Vector3(0, size * .22f, 0), size); } return this;
    }

    public void Lay(Level level) { foreach (var p in _pieces) if (p.Size > .3f) level.Solid([RigidShape.Convex(Scaled(Shapes.Value[p.Kind].Corners, p.Size))], p.At, p.Turn, Stuff.Rock); }
    private static ConvexHull Scaled(Vector3[] corners, float size) => ConvexHull.FromPoints([.. corners.Select(p => Exact.Scale(p, size))]);

    private Batch[]? _batches;
    public void Draw(Scene scene, Func<ShaderMaterial> shading)
    {
        if (_pieces.Count == 0) return; if (_batches == null) { var look = shading(); _batches = [.. _pieces.GroupBy(p => (p.Kind, Large: p.Size > .42f)).Select(g => new Batch(Copy(g.Key.Large ? Shapes.Value[g.Key.Kind].Bare : Shapes.Value[g.Key.Kind].Small, look), [.. g.Select(p => new Instance(Matrix4x4.CreateScale(p.Size) * Matrix4x4.CreateFromQuaternion(p.Turn) * Matrix4x4.CreateTranslation(p.At), new(p.Tone, 1)))]) { Id = "rubble", StaticTransforms = true })]; }
        foreach (var batch in _batches) scene.Batches.Add(batch);
    }

    /// <summary>One of the nine large broken blocks, about a metre, for somebody who moves them himself.</summary>
    public static Mesh Bare(int kind, ShaderMaterial look, bool small = false) => Copy(small ? Shapes.Value[kind].Small : Shapes.Value[kind].Bare, look);
    private static Mesh Copy(Mesh m, ShaderMaterial look) => new(m.Vertices, m.Indices) { Shading = look };
    private static (Vector3[], Mesh, Mesh) Break(int seed)
    {
        // Begin with a box and cut its corners off, some deep, most of them shallow.
        uint state = (uint)seed * 747796405u + 2891336453u; float Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return (state & 0xffffff) / 16777216f; }
        var half = new Vector3(.34f + .16f * Next(), .22f + .2f * Next(), .3f + .2f * Next()); var faces = new List<List<Vector3>>(); (Vector3, Vector3, Vector3)[] sides = [(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY)];
        foreach (var (n, u, v) in sides) foreach (float s in (ReadOnlySpan<float>)[1, -1]) { var list = new List<Vector3>(); foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(-1, -1), (1, -1), (1, 1), (-1, 1)]) list.Add((n * s + u * a * s + v * b) * half); faces.Add(list); }
        for (int i = 0; i < 9; i++) { var n = new Vector3(Next() - .5f, Next() - .5f, Next() - .5f); n = Exact.Scale(n, 1 / MathF.Max(.05f, Exact.Length(n))); float reach = MathF.Abs(n.X) * half.X + MathF.Abs(n.Y) * half.Y + MathF.Abs(n.Z) * half.Z; Cut(faces, n, reach * (i < 3 ? .52f + .2f * Next() : .7f + .16f * Next())); }
        var corners = new List<Vector3>(); foreach (var face in faces) foreach (var p in face) if (!corners.Any(q => Exact.Length(p - q) < .004f)) corners.Add(p);
        return ([.. corners], Skin(faces, seed, 6, 5), Skin(faces, seed, 3, 2));
    }
    private static void Cut(List<List<Vector3>> faces, Vector3 n, float d)
    {
        var rim = new List<Vector3>();
        for (int f = faces.Count - 1; f >= 0; f--)
        {
            var face = faces[f]; var kept = new List<Vector3>(); for (int i = 0; i < face.Count; i++) { var (p, q) = (face[i], face[(i + 1) % face.Count]); float a = Exact.Dot(p, n) - d, b = Exact.Dot(q, n) - d; if (a <= 0) kept.Add(p); if (a <= 0 != b <= 0) { var at = Exact.Lerp(p, q, a / (a - b)); kept.Add(at); rim.Add(at); } }
            if (kept.Count < 3) faces.RemoveAt(f); else faces[f] = kept;
        }
        // The cut is a new face: its corners in order around the middle.
        var loop = new List<Vector3>(); foreach (var p in rim) if (!loop.Any(q => Exact.Length(p - q) < .002f)) loop.Add(p); if (loop.Count < 3) return; var m = Vector3.Zero; foreach (var p in loop) m += p; m = Exact.Scale(m, 1f / loop.Count);
        var u = loop[0] - m; u = Exact.Scale(u, 1 / Exact.Length(u)); var v = new Vector3(n.Y * u.Z - n.Z * u.Y, n.Z * u.X - n.X * u.Z, n.X * u.Y - n.Y * u.X); faces.Add([.. loop.OrderBy(p => MathF.Atan2(Exact.Dot(p - m, v), Exact.Dot(p - m, u)))]);
    }
    // Faces that are not quite flat, with edges that are not quite sharp.
    private static Mesh Skin(List<List<Vector3>> faces, int seed, int rings, int parts)
    {
        var vertices = new List<Vertex>(); var indices = new List<uint>(); Vector3 Of(List<Vector3> f) { var n = Vector3.Zero; for (int i = 0; i < f.Count; i++) n += Vector3.Cross(f[i], f[(i + 1) % f.Count]); return Vector3.Normalize(n); }
        var normals = faces.Select(Of).ToArray(); Vector3 Corner(Vector3 p) { var n = Vector3.Zero; for (int f = 0; f < faces.Count; f++) if (faces[f].Any(q => Vector3.Distance(p, q) < .004f)) n += normals[f]; return Vector3.Normalize(n); }
        for (int f = 0; f < faces.Count; f++)
        {
            var face = faces[f]; var n = normals[f]; var m = face.Aggregate(Vector3.Add) / face.Count; var u = Vector3.Normalize(face[0] - m); var v = Vector3.Cross(n, u); uint first = (uint)vertices.Count; int around = face.Count * parts; float least = face.Select((p, i) => { var e = Vector3.Normalize(face[(i + 1) % face.Count] - p); return Vector3.Dot(Vector3.Cross(n, e), m - p); }).Min();
            Vector2 Uv(Vector3 p) => new(Vector3.Dot(p, u) + seed * 1.7f, Vector3.Dot(p, v) + f * .9f); float in_ = Math.Clamp(.035f / MathF.Max(.001f, least), .05f, .5f);
            // Stone breaks in shells and steps, so a face has hollows, and the light must know about them.
            float Hollow(Vector3 p) { var on = new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) + new Vector2(seed * 3.1f, f * 1.7f); float low = Mason.Noise(on * 3.2f) - .6f, step = Mason.Noise(on * 5.3f + new Vector2(9)) * 3; return low * .11f + (MathF.Floor(step) + Math.Clamp((step - MathF.Floor(step)) * 5, 0, 1)) * .022f + (Mason.Noise(on * 17) - .5f) * .010f; }
            for (int ring = 0; ring < rings; ring++) for (int i = 0; i < face.Count; i++) for (int k = 0; k < parts; k++)
            {
                var (p, q) = (face[i], face[(i + 1) % face.Count]); float t = k / (float)parts; var rim = Vector3.Lerp(p, q, t); var at = Vector3.Lerp(rim, m, ring == 0 ? 0 : in_ + (1 - in_) * (ring - 1) / (rings - 1f)); var bend = Vector3.Normalize(Vector3.Lerp(Corner(p), Corner(q), t)); if (k > 0) bend = Vector3.Normalize(Edge(p, q));
                if (ring == 0) at -= bend * .012f; var lit = n; if (ring > 0) { const float E = .012f; float here = Hollow(at), much = ring == 1 ? .4f : 1; lit = Vector3.Normalize(n - (u * (Hollow(at + u * E) - here) + v * (Hollow(at + v * E) - here)) * (much / E)); at += n * (here * much); } vertices.Add(new(at, ring == 0 ? bend : lit, new(1, 1, 1, ring == 0 ? .93f : 1), Uv(at)));
            }
            uint last = (uint)vertices.Count; vertices.Add(new(m + n * Hollow(m), n, Vector4.One, Uv(m)));
            for (int ring = 0; ring < rings - 1; ring++) for (int k = 0; k < around; k++) { uint a = first + (uint)(ring * around + k), b = first + (uint)(ring * around + (k + 1) % around); indices.AddRange([a, b, b + (uint)around, a, b + (uint)around, a + (uint)around]); }
            for (int k = 0; k < around; k++) indices.AddRange([first + (uint)((rings - 1) * around + k), first + (uint)((rings - 1) * around + (k + 1) % around), last]);
        }
        return new([.. vertices], [.. indices]);
        Vector3 Edge(Vector3 p, Vector3 q) { var n = Vector3.Zero; for (int f = 0; f < faces.Count; f++) if (faces[f].Any(x => Vector3.Distance(p, x) < .004f) && faces[f].Any(x => Vector3.Distance(q, x) < .004f)) n += normals[f]; return n; }
    }
}
