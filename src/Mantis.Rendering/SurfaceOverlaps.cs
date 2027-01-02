using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// One place where two faces overlap. Position is in the middle of the largest piece, in world units. Seen is true when the
/// camera looks at it and nothing stands in between. X and Y are then its place in the picture, as a share of width and
/// height, and Pixels is the size there.
/// </summary>
public sealed record OverlapPlace(float[] Position, double Area, int FirstInstance, int SecondInstance, bool Seen,
    double Pixels, double X, double Y);

/// <summary>
/// Two objects, or two parts of one, with faces that lie in the same plane and look different. The graphics card has no
/// stable order for them, so their pixels flicker as the camera moves. Second is the smaller one, to move by at least Move
/// along Normal, which points out of the surface. Gap is the largest distance between the two faces now. Count is the
/// number of places and Area their sum in square world units. Places has the most visible ones first.
/// </summary>
public sealed record SurfaceOverlap(PickObject First, PickObject Second, int Count, double Area, double Gap, double Move,
    float[] Normal, string Message, string Fix, OverlapPlace[] Places);

/// <summary>Overlaps with the most visible first. Total counts those beyond the limit too. Incomplete means that the scan stopped early.</summary>
public sealed record SurfaceOverlapReport(int Total, bool Incomplete, SurfaceOverlap[] Overlaps);

/// <summary>
/// Finds faces of different objects that share a plane, which shows as flicker, also called z-fighting. It compares the
/// triangles of everything that the scene draws, in view or not. Runs on the CPU without a window or GPU and changes
/// nothing. See docs/geometry-audit.md#overlapping-faces.
/// </summary>
public static class SurfaceOverlaps
{
    private const long MaxTriangles = 60_000_000;
    private const int MaxFaces = 4_000_000, MaxPartners = 128, MaxStacked = 32;
    // Depth is a 32-bit number that is about equally fine at every distance. What remains is the rounding of the corners,
    // which tilts a face by a distance that grows with its own. In the pictures of tests/overlap-smoke.cs, faces lose pixels
    // up to about a tenth of this.
    private const float Relative = 3e-6f, Rounding = 4e-7f;
    // Faces out of view are judged as if seen from here.
    private const float UsualDistance = 30;
    private const float Narrowest = .02f, Smallest = .01f;
    private const float SameDirection = .9999f;

    /// <param name="scene">The scene of one frame. Inspect each pane of a split screen by itself.</param>
    /// <param name="width">Width of the picture in pixels. Detail finer than some pixels is left out close to the camera.</param>
    /// <param name="height">Height of the picture in pixels.</param>
    /// <param name="limit">Most overlaps to return.</param>
    /// <param name="places">Most places to return for each overlap.</param>
    public static SurfaceOverlapReport Find(Scene scene, int width, int height, int limit = 16, int places = 8)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(places);
        return new Scan(scene, width, height).Run(limit, places);
    }

    // Normal is the front by winding, of unit length.
    private readonly record struct Face(Vector3 A, Vector3 B, Vector3 C, Vector3 Normal, int Draw, int Instance, int Triangle);

    private readonly record struct Piece(int First, int Second, Vector3 Middle, float Area, float Gap, bool Opposite);

    private sealed class Scan
    {
        private readonly Scene _scene;
        private readonly int _width, _height;
        private readonly float _pixel;
        private readonly bool _cameraValid, _perspective;
        private readonly Vector3 _eye, _forward;
        private readonly LodProjection _lod;
        private readonly List<Face> _list = [];
        private Face[] _faces = [];
        private readonly BoxTree _tree = new();
        // What each batch does, by its index.
        private readonly bool[] _writes, _backs, _sheets;
        // A mesh may unpack its arrays each time it is asked for them.
        private readonly Vertex[][] _vertices;
        private readonly uint[][] _indices;
        private bool _incomplete;

        public Scan(Scene scene, int width, int height)
        {
            (_scene, _width, _height) = (scene, width, height);
            (_writes, _backs, _sheets) = (new bool[scene.Batches.Count], new bool[scene.Batches.Count], new bool[scene.Batches.Count]);
            var view = scene.ViewProjection;
            (_vertices, _indices) = (new Vertex[scene.Batches.Count][], new uint[scene.Batches.Count][]);
            _lod = LodProjection.Create(view, width, height, scene.LodPixelError);
            _pixel = LodProjection.Create(view, width, height, 1).ErrorPerW;
            _cameraValid = Matrix4x4.Invert(view, out var inverse) && _pixel > 0;
            var w = new Vector3(view.M14, view.M24, view.M34);
            _perspective = w.LengthSquared() > 1e-12f;
            var z = new Vector3(view.M13, view.M23, view.M33);
            _forward = Vector3.Normalize(_perspective ? w : z);
            if (!_cameraValid) return;
            // All rays of a perspective camera meet where x, y and w are zero.
            var eye = Vector4.Transform(new Vector4(0, 0, 1, 0), inverse);
            if (_perspective) _eye = eye.AsVector3() / eye.W;
        }

        public SurfaceOverlapReport Run(int limit, int places)
        {
            Collect();
            _faces = [.. _list];
            _list.Clear();
            if (_faces.Length < 2) return new(0, _incomplete, []);
            var low = new Vector3[_faces.Length];
            var high = new Vector3[_faces.Length];
            for (int i = 0; i < low.Length; i++)
            {
                var f = _faces[i];
                var margin = new Vector3(Reach(f));
                low[i] = Vector3.Min(f.A, Vector3.Min(f.B, f.C)) - margin;
                high[i] = Vector3.Max(f.A, Vector3.Max(f.B, f.C)) + margin;
            }
            _tree.Build(low, high);
            return Report(Pieces(low, high), limit, places);
        }

        private float Distance(Vector3 p) => !_cameraValid || !_perspective ? UsualDistance : Vector3.Distance(p, _eye);

        // World units that one pixel covers here.
        private float Pixel(Vector3 p) => !_cameraValid ? .02f : _perspective ? Distance(p) * _pixel : _pixel;

        private static float Near(Vector3 p) =>
            UsualDistance * Relative + Rounding * Vector3.Abs(p).Length();

        // How far apart two faces may be at most to still count, which the distance decides for what is in view.
        private float Reach(in Face f) => MathF.Max(Near(f.A), Distance(f.A) * Relative * 1.5f);

        private void Collect()
        {
            long visited = 0;
            var camera = _scene.Lighting.GetValueOrDefault().EyeTime;
            var eye = new Vector3(camera.X, camera.Y, camera.Z);
            for (int draw = 0; draw < _scene.Batches.Count; draw++)
            {
                var batch = _scene.Batches[draw];
                if (!Stable(batch) || batch.Shown is { } shown && !shown.InRange(eye, _lod)) continue;
                (_writes[draw], _backs[draw], _sheets[draw]) = (WritesDepth(batch), DrawsBacks(batch), Sheet(batch));
                var vertices = _vertices[draw] = batch.Mesh.Vertices;
                var indices = _indices[draw] = batch.Mesh.Indices;
                visited += indices.LongLength / 3 * batch.Instances.LongLength;
                if (visited > MaxTriangles)
                {
                    _incomplete = true;
                    return;
                }
                var spares = Spares(batch.Instances);
                int next = 0;
                for (int i = 0; i < batch.Instances.Length; i++)
                {
                    if (batch.Resident is { Ranged: true } page)
                    {
                        while (next + 1 < page.BlockCount && i >= page.Blocks[next + 1].First) next++;
                        if (!page.InRange(page.Blocks[next], eye, _lod, i)) continue;
                    }
                    var model = batch.Instances[i].Model;
                    if (spares != null && spares.Contains(Cell(model))) continue;
                    if (batch.Resident != null) model.M44 = 1;
                    bool mirrored = model.GetDeterminant() < 0;
                    if (_list.Count > MaxFaces)
                    {
                        _incomplete = true;
                        return;
                    }
                    for (int j = 0; j + 2 < indices.Length; j += 3)
                    {
                        uint ia = indices[j], ib = indices[j + 1], ic = indices[j + 2];
                        if (ia >= vertices.Length || ib >= vertices.Length || ic >= vertices.Length) continue;
                        var a = Vector3.Transform(vertices[ia].Position, model);
                        var b = Vector3.Transform(vertices[ib].Position, model);
                        var c = Vector3.Transform(vertices[ic].Position, model);
                        var cross = Vector3.Cross(b - a, c - a);
                        float twice = cross.Length();
                        float longest = MathF.Sqrt(MathF.Max(Vector3.DistanceSquared(a, b), MathF.Max(Vector3.DistanceSquared(b, c), Vector3.DistanceSquared(c, a))));
                        // Also drops what is not finite.
                        if (!(twice > longest * Thinnest(a)) || !float.IsFinite(twice)) continue;
                        _list.Add(new(a, b, c, (mirrored ? -1 : 1) / twice * cross, draw, i, j / 3));
                    }
                }
            }
        }

        // Games keep the parts that they do not need now in one spot out of sight, often thousands of them.
        private static HashSet<(float, float, float)>? Spares(Instance[] instances)
        {
            if (instances.Length <= MaxStacked) return null;
            var counts = new Dictionary<(float, float, float), int>();
            foreach (ref readonly var instance in instances.AsSpan())
                System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(counts, Cell(instance.Model), out _)++;
            HashSet<(float, float, float)>? spares = null;
            foreach (var (cell, count) in counts) if (count > MaxStacked) (spares ??= []).Add(cell);
            return spares;
        }

        private static (float, float, float) Cell(in Matrix4x4 m) => (MathF.Round(m.M41 * 4), MathF.Round(m.M42 * 4), MathF.Round(m.M43 * 4));

        private float Thinnest(Vector3 p) => Math.Clamp(2 * Pixel(p), .0005f, Narrowest);

        // Whether the faces are drawn where the mesh has them. Wind, waves, skins and vertex functions move them.
        private bool Stable(in Batch batch)
        {
            var mesh = batch.Mesh;
            if (mesh is null or { CpuCopyReadable: false } || mesh.Vertices == null || mesh.Indices == null || batch.Instances == null) return false;
            return (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0 && !batch.FirstPerson && batch.Bounds == null
                && batch.Clusters == null && mesh.Ui == null && mesh.Skin == null && !mesh.ProjectedDecal && !mesh.VertexStore.Morphs
                && mesh.Surface is not (Surface.Sky or Surface.Smoke or Surface.Water or Surface.Foliage)
                && (mesh.Maps?.Alpha ?? AlphaMode.Opaque) != AlphaMode.Mask && mesh.Material?.Hair == null
                && mesh.Shading is not { Shader.Vertex: not null } and not { Shader.Discards: true } and not { State.DepthTest: false };
        }

        private static bool WritesDepth(in Batch batch) => (batch.Passes & RenderPass.Color) != 0
            && (batch.Mesh.Shading is not { } shading || shading.State.WritesDepth(RenderPass.Color));

        private static bool DrawsBacks(in Batch batch) => batch.Mesh.Shading is { State.Cull: not MaterialCull.None }
            ? false : batch.Mesh.Maps?.DoubleSided ?? true;

        private static bool Sheet(in Batch batch)
        {
            var (_, radius) = InstanceBlocks.LocalBounds(batch.Mesh);
            return MathF.Min(radius.X, MathF.Min(radius.Y, radius.Z)) <= 1e-4f * radius.Length();
        }

        private List<Piece> Pieces(Vector3[] low, Vector3[] high)
        {
            const int part = 1024;
            var found = new List<Piece>[(_faces.Length + part - 1) / part];
            void Look(int at)
            {
                var pieces = found[at] = [];
                Span<Vector3> polygon = stackalloc Vector3[9];
                Span<int> stack = stackalloc int[128];
                for (int i = at * part; i < Math.Min(_faces.Length, (at + 1) * part); i++)
                {
                    int partners = 0, depth = 1;
                    stack[0] = 0;
                    // Where hundreds of faces lie on one another, the first ones say enough.
                    while (depth > 0 && partners < MaxPartners)
                    {
                        ref readonly var node = ref _tree.Nodes[stack[--depth]];
                        if (Apart(node.Min, node.Max, low[i], high[i])) continue;
                        if (node.Count == 0)
                        {
                            if (depth + 2 > stack.Length) continue;
                            stack[depth++] = node.First;
                            stack[depth++] = node.First + 1;
                            continue;
                        }
                        for (int k = node.First; k < node.First + node.Count; k++)
                        {
                            int j = _tree.Order[k];
                            if (j <= i || Apart(low[j], high[j], low[i], high[i]) || !Level(_faces[i], _faces[j])) continue;
                            partners++;
                            if (Compare(i, j, polygon) is { } piece) pieces.Add(piece);
                        }
                    }
                }
            }
            if (OperatingSystem.IsBrowser()) for (int i = 0; i < found.Length; i++) Look(i);
            else Parallel.For(0, found.Length, Look);
            return [.. found.SelectMany(f => f)];
        }

        private static bool Apart(Vector3 low, Vector3 high, Vector3 otherLow, Vector3 otherHigh) =>
            low.X > otherHigh.X || low.Y > otherHigh.Y || low.Z > otherHigh.Z || otherLow.X > high.X || otherLow.Y > high.Y || otherLow.Z > high.Z;

        // Nearly parallel and nearly in one plane, which drops most pairs quickly.
        private bool Level(in Face f, in Face s)
        {
            if (MathF.Abs(Vector3.Dot(f.Normal, s.Normal)) < SameDirection) return false;
            var between = s.A - f.A;
            float off = Vector3.Dot(between, f.Normal), reach = Reach(f);
            return off * off < 2 * (reach * reach + .0004f * between.LengthSquared());
        }

        private Piece? Compare(int first, int second, Span<Vector3> polygon)
        {
            var f = _faces[first];
            var s = _faces[second];
            float along = Vector3.Dot(f.Normal, s.Normal);
            // The same corners give the same depth in every pixel, and then the later draw always wins.
            if (Same(f, s)) return null;
            if (!_writes[f.Draw] && !_writes[s.Draw]) return null;
            bool opposite = along < 0;
            // The side of a box that faces another one is hidden by the box. Only a sheet shows its back.
            if (opposite && !(_sheets[f.Draw] && _backs[f.Draw]) && !(_sheets[s.Draw] && _backs[s.Draw])) return null;

            int count = Overlap(f, s, polygon);
            if (count < 3) return null;
            var middle = Vector3.Zero;
            var sum = Vector3.Zero;
            float around = 0, gap = 0;
            for (int i = 0; i < count; i++)
            {
                middle += polygon[i];
                around += Vector3.Distance(polygon[i], polygon[(i + 1) % count]);
                if (i > 1) sum += Vector3.Cross(polygon[i - 1] - polygon[0], polygon[i] - polygon[0]);
                gap = MathF.Max(gap, MathF.Abs(Vector3.Dot(polygon[i] - s.A, s.Normal)));
            }
            middle /= count;
            float area = sum.Length() / 2;
            if (!(2 * area > around * Thinnest(middle))) return null;
            if (gap > Near(middle))
            {
                // Apart enough from close by. From far away they can still meet, if that is where they are seen.
                if (gap > Distance(middle) * Relative + Rounding * middle.Length() || !InView(middle, out _, out _)) return null;
                float pixel = Pixel(middle);
                if (area < 16 * pixel * pixel) return null;
            }
            if (ConstantDepth(f.Normal) || Alike(f, s, polygon[..count])) return null;
            return new(first, second, middle, area, gap, opposite);
        }

        private static bool Same(in Face f, in Face s) =>
            f.A == s.A && (f.B == s.B && f.C == s.C || f.B == s.C && f.C == s.B) ||
            f.A == s.B && (f.B == s.A && f.C == s.C || f.B == s.C && f.C == s.A) ||
            f.A == s.C && (f.B == s.A && f.C == s.B || f.B == s.B && f.C == s.A);

        // Layers of a flat game face the camera squarely, so each has one depth and the later one always wins.
        private bool ConstantDepth(Vector3 normal) =>
            (!_perspective || _scene.Lighting == null) && MathF.Abs(Vector3.Dot(normal, _forward)) > .999999f;

        // The part of the first face that the second one covers, on the plane of the first.
        private static int Overlap(in Face f, in Face s, Span<Vector3> polygon)
        {
            Span<Vector3> next = stackalloc Vector3[9];
            (polygon[0], polygon[1], polygon[2]) = (f.A, f.B, f.C);
            int count = 3;
            var middle = (s.A + s.B + s.C) / 3;
            Span<Vector3> corners = [s.A, s.B, s.C];
            for (int edge = 0; edge < 3; edge++)
            {
                var from = corners[edge];
                var inward = Vector3.Cross(s.Normal, corners[(edge + 1) % 3] - from);
                if (Vector3.Dot(inward, middle - from) < 0) inward = -inward;
                int written = 0;
                var last = polygon[count - 1];
                float a = Vector3.Dot(last - from, inward);
                for (int i = 0; i < count; i++)
                {
                    var current = polygon[i];
                    float b = Vector3.Dot(current - from, inward);
                    if (a > 0 && b < 0 || a < 0 && b > 0) next[written++] = last + a / (a - b) * (current - last);
                    if (b >= 0) next[written++] = current;
                    if (written > 7) return 0;
                    (last, a) = (current, b);
                }
                if (written < 3) return 0;
                count = written;
                next[..count].CopyTo(polygon);
            }
            return count;
        }

        // Nobody sees which of two alike faces wins a pixel, such as where two blocks of the same plain concrete meet.
        private bool Alike(in Face f, in Face s, ReadOnlySpan<Vector3> points)
        {
            var (one, other) = (_scene.Batches[f.Draw], _scene.Batches[s.Draw]);
            var (a, b) = (one.Mesh, other.Mesh);
            if (one.Passes.HasFlag(RenderPass.Transparent) != other.Passes.HasFlag(RenderPass.Transparent)) return false;
            if (a.Surface != b.Surface || a.Material != b.Material || !Equals(a.Maps, b.Maps)) return false;
            if (!ReferenceEquals(a.Shading, b.Shading))
            {
                if (a.Shading is not { } x || b.Shading is not { } y || x.Shader != y.Shader || x.State != y.State || !x.Values.SequenceEqual(y.Values)) return false;
                for (int i = 0; i < x.Shader.Textures.Count; i++) if (!Equals(x.TextureAt(i), y.TextureAt(i))) return false;
            }
            if (a.Shading != null && (one.Data?[f.Instance] ?? default) != (other.Data?[s.Instance] ?? default)) return false;
            bool textured = a.Maps != null || a.Shading is { Shader.Textures.Count: > 0 } || (a.Shading == null && _scene.Texture is { Width: > 1 } or { Height: > 1 });
            foreach (var p in points)
            {
                var v = Sample(f, p);
                var w = Sample(s, p);
                var (x, y) = (v.Color * one.Instances[f.Instance].Color, w.Color * other.Instances[s.Instance].Color);
                var tint = Vector4.Abs(x - y) - .1f * Vector4.Max(x, y);
                if (MathF.Max(MathF.Max(tint.X, tint.Y), MathF.Max(tint.Z, tint.W)) > .01f) return false;
                // Turned faces are lit differently, and so are bent normals.
                if (Vector3.Dot(v.Normal, w.Normal) < .99f) return false;
                if (!textured) continue;
                var apart = v.UV - w.UV;
                // Textures repeat.
                apart = Vector2.Abs(apart - new Vector2(MathF.Round(apart.X), MathF.Round(apart.Y)));
                if (MathF.Max(apart.X, apart.Y) > .002f) return false;
            }
            return true;
        }

        private Vertex Sample(in Face f, Vector3 p)
        {
            var batch = _scene.Batches[f.Draw];
            var (vertices, indices) = (_vertices[f.Draw], _indices[f.Draw]);
            ref readonly var a = ref vertices[indices[3 * f.Triangle]];
            ref readonly var b = ref vertices[indices[3 * f.Triangle + 1]];
            ref readonly var c = ref vertices[indices[3 * f.Triangle + 2]];
            var cross = Vector3.Cross(f.B - f.A, f.C - f.A);
            float whole = cross.LengthSquared();
            float v = Vector3.Dot(Vector3.Cross(p - f.A, f.C - f.A), cross) / whole;
            float w = Vector3.Dot(Vector3.Cross(f.B - f.A, p - f.A), cross) / whole;
            float u = 1 - v - w;
            var normal = Vector3.Zero;
            if (Matrix4x4.Invert(batch.Instances[f.Instance].Model with { M44 = 1 }, out var inverse))
                normal = Vector3.TransformNormal(u * a.Normal + v * b.Normal + w * c.Normal, Matrix4x4.Transpose(inverse));
            return new(p, normal.LengthSquared() > 1e-12f ? Vector3.Normalize(normal) : f.Normal,
                u * a.Color + v * b.Color + w * c.Color, u * a.UV + v * b.UV + w * c.UV);
        }

        private bool InView(Vector3 p, out double x, out double y)
        {
            x = y = 0;
            if (!_cameraValid) return false;
            var clip = Vector4.Transform(p, _scene.ViewProjection);
            if (!(clip.W > 0) || MathF.Abs(clip.X) > clip.W || MathF.Abs(clip.Y) > clip.W || clip.Z < 0 || clip.Z > clip.W) return false;
            (x, y) = (clip.X / clip.W * .5 + .5, .5 - clip.Y / clip.W * .5);
            return true;
        }

        // The way from a place to the camera, and how far that is.
        private (Vector3 Direction, float Length) ToEye(Vector3 p)
        {
            if (!_perspective) return (-_forward, float.MaxValue);
            var way = _eye - p;
            float length = way.Length();
            return (way / length, length);
        }

        private bool Seen(in Piece piece)
        {
            if (!InView(piece.Middle, out _, out _)) return false;
            var f = _faces[piece.First];
            var (direction, length) = ToEye(piece.Middle);
            float facing = Vector3.Dot(f.Normal, direction);
            if (MathF.Abs(facing) < .01f || facing < 0 && !_backs[f.Draw]) return false;
            var side = facing < 0 ? -f.Normal : f.Normal;
            return Trace(piece.Middle + side * Lift(piece), direction, length) is not { } hit || hit.Distance > length * .999f;
        }

        private static float Lift(in Piece piece) => 2 * piece.Gap + .001f;

        // Whether the faces are out of sight for good, inside a solid or right behind another surface.
        private bool Buried(in Piece piece)
        {
            var n = _faces[piece.First].Normal;
            var side = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.X) < .7f ? Vector3.UnitX : Vector3.UnitZ));
            var other = Vector3.Cross(n, side);
            var origin = piece.Middle + n * Lift(piece);
            ReadOnlySpan<Vector3> ways = [n, Vector3.Normalize(n + side), Vector3.Normalize(n - side), Vector3.Normalize(n + other), Vector3.Normalize(n - other)];
            foreach (var way in ways)
            {
                var hit = Trace(origin, way, float.MaxValue);
                if (hit is { Back: false, Distance: > .03f }) return false;
                if (hit == null && n.Y > -.9f) return false;
            }
            // An underside with nothing below it stands on the ground, and nobody gets there.
            return true;
        }

        private (float Distance, bool Back)? Trace(Vector3 origin, Vector3 direction, float length)
        {
            var inverse = Vector3.One / direction;
            Span<int> stack = stackalloc int[128];
            int depth = 1;
            stack[0] = 0;
            float best = length;
            bool hit = false, back = false;
            while (depth > 0)
            {
                ref readonly var node = ref _tree.Nodes[stack[--depth]];
                var a = (node.Min - origin) * inverse;
                var b = (node.Max - origin) * inverse;
                var near = Vector3.MinNative(a, b);
                var far = Vector3.MaxNative(a, b);
                float enter = MathF.Max(0, MathF.Max(near.X, MathF.Max(near.Y, near.Z))), leave = MathF.Min(best, MathF.Min(far.X, MathF.Min(far.Y, far.Z)));
                if (enter > leave) continue;
                if (node.Count == 0)
                {
                    if (depth + 2 > stack.Length) continue;
                    stack[depth++] = node.First;
                    stack[depth++] = node.First + 1;
                    continue;
                }
                for (int k = node.First; k < node.First + node.Count; k++)
                {
                    var f = _faces[_tree.Order[k]];
                    float facing = Vector3.Dot(direction, f.Normal);
                    if (MathF.Abs(facing) < 1e-6f) continue;
                    float t = Vector3.Dot(f.A - origin, f.Normal) / facing;
                    if (!(t > 0) || t >= best) continue;
                    var p = origin + t * direction;
                    float u = Vector3.Dot(Vector3.Cross(f.B - f.A, p - f.A), f.Normal), v = Vector3.Dot(Vector3.Cross(f.C - f.B, p - f.B), f.Normal),
                        w = Vector3.Dot(Vector3.Cross(f.A - f.C, p - f.C), f.Normal);
                    if (!(u >= 0 && v >= 0 && w >= 0 || u <= 0 && v <= 0 && w <= 0) || !_writes[f.Draw]) continue;
                    (best, hit, back) = (t, true, facing > 0);
                }
            }
            return hit ? (best, back) : null;
        }

        // Pieces of the same two objects on one side whose triangles share a corner are one place.
        private SurfaceOverlapReport Report(List<Piece> pieces, int limit, int places)
        {
            var parent = Enumerable.Range(0, pieces.Count).ToArray();
            int Root(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }
            var owner = new Dictionary<(Vector3 Corner, Vector3 Side, (int, int, int, int) Objects), int>();
            for (int i = 0; i < pieces.Count; i++)
            {
                var (f, s) = (_faces[pieces[i].First], _faces[pieces[i].Second]);
                var side = Vector3.Round(f.Normal * 50) + Vector3.Zero;
                // Within one draw the order of the two is that of their triangles.
                var pair = (f.Draw, f.Instance).CompareTo((s.Draw, s.Instance)) <= 0 ? (f.Draw, f.Instance, s.Draw, s.Instance) : (s.Draw, s.Instance, f.Draw, f.Instance);
                foreach (var corner in (ReadOnlySpan<Vector3>)[f.A, f.B, f.C, s.A, s.B, s.C])
                    if (owner.TryGetValue((corner, side, pair), out int known)) parent[Math.Max(Root(i), Root(known))] = Math.Min(Root(i), Root(known));
                    else owner.Add((corner, side, pair), i);
            }
            var objects = new Dictionary<(int, int), PickObject>();
            PickObject Describe(int draw, int instance)
            {
                if (!objects.TryGetValue((draw, instance), out var o)) objects.Add((draw, instance), o = ScenePicker.DescribeDraw(_scene, draw, instance));
                return o;
            }
            var clusters = Enumerable.Range(0, pieces.Count).GroupBy(Root).OrderBy(g => g.Key).Select(g => g.Select(i => pieces[i]).OrderByDescending(p => p.Area).ToArray()).ToArray();
            var judged = new (OverlapPlace Place, Piece Piece, float Gap, int First, int Second)?[clusters.Length];
            void Judge(int i)
            {
                var all = clusters[i];
                float area = all.Sum(p => p.Area);
                float pixel = Pixel(all[0].Middle);
                if (area < MathF.Min(Smallest, 100 * pixel * pixel)) return;
                // A few of the largest pieces stand for the place. The rest may lie behind something.
                Piece? shown = null;
                bool seen = false;
                foreach (var piece in all.Take(6))
                {
                    if (Seen(piece)) (shown, seen) = (piece, true);
                    else if (shown == null && !piece.Opposite && !Buried(piece)) shown = piece;
                    if (seen) break;
                }
                // The underside of a box on a floor faces it. That only counts when the camera sees both.
                if (shown is not { } best) return;
                var (f, s) = (_faces[best.First], _faces[best.Second]);
                double pixels = 0, x = 0, y = 0;
                if (seen)
                {
                    InView(best.Middle, out x, out y);
                    pixels = area * MathF.Abs(Vector3.Dot(f.Normal, ToEye(best.Middle).Direction)) / (pixel * pixel);
                    pixels = Math.Min(pixels, (double)_width * _height);
                }
                var place = new OverlapPlace([Round(best.Middle.X), Round(best.Middle.Y), Round(best.Middle.Z)], Math.Round(area, 4),
                    f.Instance, s.Instance, seen, Math.Round(pixels), Math.Round(x, 3), Math.Round(y, 3));
                judged[i] = (place, best, all.Max(p => p.Gap), best.First, best.Second);
            }
            if (OperatingSystem.IsBrowser()) for (int i = 0; i < clusters.Length; i++) Judge(i);
            else Parallel.For(0, clusters.Length, Judge);

            var found = new List<SurfaceOverlap>();
            foreach (var group in judged.Where(j => j != null).Select(j => j!.Value).GroupBy(j =>
                (Name(Describe(_faces[j.First].Draw, 0)), Name(Describe(_faces[j.Second].Draw, 0)))))
            {
                var all = group.OrderByDescending(j => j.Place.Pixels).ThenByDescending(j => j.Place.Area).ToArray();
                var top = all[0];
                var (f, s) = (_faces[top.First], _faces[top.Second]);
                // Move the smaller of the two.
                bool swap = Size(f) < Size(s);
                if (swap) (f, s) = (s, f);
                OverlapPlace Turn(OverlapPlace p) => swap ? p with { FirstInstance = p.SecondInstance, SecondInstance = p.FirstInstance } : p;
                var (first, second) = (Describe(f.Draw, f.Instance), Describe(s.Draw, s.Instance));
                float distance = Distance(top.Piece.Middle);
                double move = Math.Max(.01, Math.Round(1e-4 * distance, 3));
                var at = top.Place.Position;
                string where = FormattableString.Invariant($"at ({at[0]:0.###}, {at[1]:0.###}, {at[2]:0.###})");
                string more = all.Length > 1 ? $" and in {all.Length - 1} more {(all.Length == 2 ? "place" : "places")}" : "";
                bool one = (f.Draw, f.Instance) == (s.Draw, s.Instance);
                string flicker = top.Place.Seen ? "so they flicker" : "so they flicker when the camera sees them";
                string message = one ? $"Two faces of {Name(first)} lie in the same plane {where}{more}, {flicker}."
                    : $"{Name(second)} and {Name(first)} have faces in the same plane {where}{more}, {flicker}.";
                string fix = FormattableString.Invariant($"Move {(one ? "one of them" : Name(second))} by {move:0.###} or more along ({f.Normal.X:0.##}, {f.Normal.Y:0.##}, {f.Normal.Z:0.##}) so that it stands out, or the other way so that it is hidden. ")
                    + "Or remove the covered face. For dirt, signs and markings use a decal.";
                found.Add(new(first, second, all.Length, Math.Round(all.Sum(j => j.Place.Area), 4), Math.Round(all.Max(j => j.Gap), 6), move,
                    [Round(f.Normal.X), Round(f.Normal.Y), Round(f.Normal.Z)], message, fix, [.. all.Take(places).Select(j => Turn(j.Place))]));
            }
            return new(found.Count, _incomplete, [.. found.OrderByDescending(o => o.Places.Sum(p => p.Pixels)).ThenByDescending(o => o.Area).Take(limit)]);
        }

        private float Size(in Face f)
        {
            var batch = _scene.Batches[f.Draw];
            var (_, radius) = InstanceBlocks.LocalBounds(batch.Mesh);
            var m = batch.Instances[f.Instance].Model;
            return (Vector3.Abs(new(m.M11, m.M12, m.M13)) * radius.X + Vector3.Abs(new(m.M21, m.M22, m.M23)) * radius.Y + Vector3.Abs(new(m.M31, m.M32, m.M33)) * radius.Z).Length();
        }

        private static float Round(float value) => MathF.Round(value, 4) + 0f;
    }

    /// <summary>The object with its part or material, as messages name it.</summary>
    internal static string Name(PickObject o)
    {
        string detail = o.Source?.Part ?? o.Material.Shader ?? o.Material.Name ?? "";
        return detail.Length > 0 && detail != o.ObjectId ? $"\"{o.ObjectId}\" ({detail})" : $"\"{o.ObjectId}\"";
    }
}
