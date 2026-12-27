using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// One triangle of a posed mesh.
internal ref struct MeshTriangle
{
    public int Index;
    public Vector3 A, B, C, Normal;

    public MeshTriangle(RigidPart part, int index)
    {
        var mesh = part.Shape.Mesh!;
        Index = index;
        A = part.Center + Rotate(part.Rotation, mesh.Vertices[mesh.Corners[3 * index]]);
        B = part.Center + Rotate(part.Rotation, mesh.Vertices[mesh.Corners[3 * index + 1]]);
        C = part.Center + Rotate(part.Rotation, mesh.Vertices[mesh.Corners[3 * index + 2]]);
        Normal = Rotate(part.Rotation, mesh.Normals[index]);
    }

    public readonly Vector3 this[int i] => i == 0 ? A : i == 1 ? B : C;

    // The direction out of the triangle across an edge, in its plane.
    public readonly Vector3 Side(int edge) => Cross(this[(edge + 1) % 3] - this[edge], Normal);

    public readonly bool Covers(Vector3 p)
    {
        for (int i = 0; i < 3; i++)
            if (Dot(Side(i), p - this[i]) > 0) return false;
        return true;
    }
}

// Spheres, capsules and hulls against a triangle mesh. A triangle stops only shapes whose middle lies in front of it.
// Every normal points out of the mesh. As on terrain, a contact belongs to the triangle, edge or corner that protrudes
// along its normal, so nothing trips over the seams of a flat floor.
internal static class MeshCollision
{
    private const float Tolerance = .5f * RigidWorld.LinearSlop;

    [ThreadStatic] private static int[]? _found;

    /// <summary>The triangles whose boxes meet a world box, in ascending order.</summary>
    public static ReadOnlySpan<int> Near(RigidPart meshPart, Vector3 min, Vector3 max, ref int[] found)
    {
        var mesh = meshPart.Shape.Mesh!;
        var back = Conjugate(meshPart.Rotation);
        var (low, high) = RigidPart.Box(min - meshPart.Center, max - meshPart.Center, default, back);
        // Turning the box rounds.
        var room = new Vector3(1e-4f);
        return mesh.Tree.Find(low - room, high + room, ref found);
    }

    // Keep the same outer limits as Near. In mesh space also test across the
    // path, using the box at the start of the cast and its local displacement.
    public static ReadOnlySpan<int> Along(RigidPart meshPart, RigidPart shape, Vector3 delta, ref int[] found)
    {
        var tree = meshPart.Shape.Mesh!.Tree;
        var back = Conjugate(meshPart.Rotation);
        var (min, max) = RigidPart.Box(shape.Min - meshPart.Center, shape.Max - meshPart.Center, default, back);
        var path = BoxSweep.Move(min, max, Rotate(back, delta), RigidWorld.LinearSlop);
        var (low, high) = RigidPart.Box(Vector3.Min(shape.Min, shape.Min + delta) - meshPart.Center,
            Vector3.Max(shape.Max, shape.Max + delta) - meshPart.Center, default, back);
        var room = new Vector3(1e-4f);
        int count = tree.FindAlong(path with { Min = low - room, Max = high + room }, ref found, 0);
        return BoxTree.Sorted(found, count);
    }

    public static void Collide(RigidPart part, RigidPart meshPart, float margin, GroundContacts contacts)
    {
        ref int[] found = ref Found();
        var grow = new Vector3(margin);
        foreach (int index in Near(meshPart, part.Min - grow, part.Max + grow, ref found))
        {
            var t = new MeshTriangle(meshPart, index);
            if (Dot(t.Normal, part.Centroid - t.A) < 0) continue;
            if (part.Shape.Hull is null) Round(part, meshPart, t, margin, contacts);
            else Hull(part, meshPart, t, margin, contacts);
        }
    }

    /// <summary>A lower bound on the distance to the front of a mesh, negative when they overlap. It never exceeds <paramref name="enough"/>.</summary>
    public static float Separation(RigidPart part, RigidPart meshPart, float enough)
    {
        ref int[] found = ref Found();
        float least = enough;
        var grow = new Vector3(MathF.Max(enough, 0));
        foreach (int index in Near(meshPart, part.Min - grow, part.Max + grow, ref found))
        {
            var t = new MeshTriangle(meshPart, index);
            if (Dot(t.Normal, part.Centroid - t.A) < 0) continue;
            least = MathF.Min(least, Separation(part, t, least));
        }
        return least;
    }

    private static ref int[] Found()
    {
        _found ??= new int[32];
        return ref _found!;
    }

    private static float Separation(RigidPart part, in MeshTriangle t, float limit)
    {
        if (part.Shape.Hull is not null) return Separate(part, null, t, limit).Bound;
        if (part.Shape.Kind == RigidShapeKind.Sphere)
            return Length(part.Center - GroundCollision.Closest(t.A, t.B, t.C, t.Normal, part.Center, out _)) - part.Shape.Radius;
        var points = part.Points;
        float a = Dot(t.Normal, points[0] - t.A), b = Dot(t.Normal, points[1] - t.A);
        ReadOnlySpan<Vector3> corners = [t.A, t.B, t.C];
        if (RigidDistance.Between(corners, points).Distance is var distance && distance > 1e-3f) return distance - part.Shape.Radius;
        return MathF.Min(MathF.Min(a, b), 0) - part.Shape.Radius;
    }

    private static ManifoldPoint Middle(Vector3 surface, Vector3 normal, float separation, uint id) =>
        new() { Position = surface + Scale(normal, separation * .5f), Separation = separation, Id = id };

    private static Vector3 Into(RigidPart meshPart, Vector3 direction) => Rotate(Conjugate(meshPart.Rotation), direction);

    private static void Round(RigidPart part, RigidPart meshPart, in MeshTriangle t, float margin, GroundContacts contacts)
    {
        var points = part.Points;
        for (int i = 0; i < points.Length; i++) Ball(points[i], part.Shape.Radius, meshPart, t, margin, contacts, (uint)i);
        if (points.Length == 1) return;
        // The straight part of a capsule can lie across an edge between its ends.
        var mesh = meshPart.Shape.Mesh!;
        for (int e = 0; e < 3; e++)
        {
            if ((mesh.Crests(t.Index) & 1 << e) == 0) continue;
            Vector3 from = t[e], to = t[(e + 1) % 3];
            var (on, core) = RigidCollision.SegmentClosest(from, to, points[0], points[1]);
            if (core == points[0] || core == points[1]) continue;
            var d = core - on;
            float distance = Length(d);
            if (distance - part.Shape.Radius > margin || distance < 1e-6f) continue;
            var normal = Scale(d, 1 / distance);
            int across = mesh.Across(t.Index, e);
            // Below both faces beside the edge, the way out is back across it.
            if (Dot(d, t.Normal) < 0 && (across < 0 || Dot(d, Rotate(meshPart.Rotation, mesh.Normals[across])) < 0)) (normal, distance) = (-normal, -distance);
            var local = Into(meshPart, normal);
            bool protrudes = on == from ? mesh.CornerProtrudes(t.Index, e, local) : on == to ? mesh.CornerProtrudes(t.Index, (e + 1) % 3, local)
                : mesh.EdgeProtrudes(t.Index, e, local);
            if (protrudes) contacts.Add(normal, Middle(on, normal, distance - part.Shape.Radius, 2));
        }
    }

    private static void Ball(Vector3 c, float radius, RigidPart meshPart, in MeshTriangle t, float margin, GroundContacts contacts, uint id)
    {
        float height = Dot(t.Normal, c - t.A);
        if (height < 0)
        {
            // One end of a capsule went through while its middle stayed in front.
            if (t.Covers(c) && Owns(meshPart, t, c, height)) contacts.Add(t.Normal, Middle(c - Scale(t.Normal, height), t.Normal, height - radius, id));
            return;
        }
        var surface = GroundCollision.Closest(t.A, t.B, t.C, t.Normal, c, out int corners);
        var d = c - surface;
        float distance = Length(d);
        if (distance - radius > margin) return;
        var normal = t.Normal;
        if (corners != 7 && distance > 1e-6f)
        {
            normal = Scale(d, 1 / distance);
            // Another triangle is nearer than one that is touched on an inner seam.
            if (!Protrudes(meshPart, t.Index, corners, normal)) return;
        }
        contacts.Add(normal, Middle(surface, normal, distance - radius, id));
    }

    /// <summary>Whether a mesh can be touched along a normal at a feature, given by a bit for each of the triangle's corners.</summary>
    public static bool Protrudes(RigidPart meshPart, int triangle, int corners, Vector3 normal)
    {
        var mesh = meshPart.Shape.Mesh!;
        var local = Into(meshPart, normal);
        return corners switch
        {
            1 => mesh.CornerProtrudes(triangle, 0, local),
            2 => mesh.CornerProtrudes(triangle, 1, local),
            4 => mesh.CornerProtrudes(triangle, 2, local),
            3 => mesh.EdgeProtrudes(triangle, 0, local),
            6 => mesh.EdgeProtrudes(triangle, 1, local),
            5 => mesh.EdgeProtrudes(triangle, 2, local),
            _ => true
        };
    }

    // Whether the way out of the solid from a point below a triangle leads through that triangle, not through one across a ridge.
    private static bool Owns(RigidPart meshPart, in MeshTriangle t, Vector3 p, float depth)
    {
        var mesh = meshPart.Shape.Mesh!;
        for (int e = 0; e < 3; e++)
            if ((mesh.Crests(t.Index) & 1 << e) != 0 && mesh.Across(t.Index, e) is >= 0 and var other &&
                Dot(Rotate(meshPart.Rotation, mesh.Normals[other]), p - t[e]) > depth + 1e-4f) return false;
        return true;
    }

    private struct Axes
    {
        public float Plane, Face, Edge, Bound;
        public int FaceIndex, MeshEdge, HullEdge;
        public Vector3 EdgeNormal;
    }

    // Separating axes between a hull and a triangle. Bound is the most of all of them. Edge holds only edges that stick out
    // of the mesh, and those need the mesh. Any axis beyond the limit proves both apart.
    private static Axes Separate(RigidPart part, RigidPart? meshPart, in MeshTriangle t, float limit)
    {
        var axes = new Axes { Face = float.NegativeInfinity, Edge = float.NegativeInfinity, FaceIndex = -1, MeshEdge = -1 };
        float support = float.PositiveInfinity;
        foreach (var v in part.Vertices) support = MathF.Min(support, Dot(t.Normal, v - t.A));
        axes.Bound = axes.Plane = support;
        if (support > limit) return axes;
        for (int f = 0; f < part.Normals.Length; f++)
        {
            var n = part.Normals[f];
            float s = MathF.Min(Dot(n, t.A), MathF.Min(Dot(n, t.B), Dot(n, t.C))) - part.Offsets[f];
            if (s > axes.Face) (axes.Face, axes.FaceIndex) = (s, f);
            axes.Bound = MathF.Max(axes.Bound, s);
            if (s > limit) return axes;
        }
        var edges = part.Shape.Hull!.Edges;
        var mesh = meshPart?.Shape.Mesh;
        for (int i = 0; i < 3; i++)
        {
            Vector3 p1 = t[i], e1 = t[(i + 1) % 3] - p1, side = RigidMath.Normalize(t.Side(i));
            bool crest = mesh is not null && (mesh.Crests(t.Index) & 1 << i) != 0;
            int across = crest ? mesh!.Across(t.Index, i) : -1;
            var beside = across < 0 ? side : Rotate(meshPart!.Rotation, mesh!.Normals[across]);
            float e1Length = Length(e1);
            for (int j = 0; j < edges.Length; j++)
            {
                // Edge pairs that form a face of the Minkowski difference, as in RigidCollision. The triangle has two sides, so
                // the normals around its edge run over half a circle, here in two quarters.
                Vector3 u = -part.Normals[edges[j].Left], v = -part.Normals[edges[j].Right], vxu = Cross(v, u);
                bool sticks = crest && Crosses(t.Normal, beside, u, v, vxu);
                if (!sticks && !Crosses(t.Normal, side, u, v, vxu) && !Crosses(side, -t.Normal, u, v, vxu)) continue;
                var p2 = part.Vertices[edges[j].A];
                var e2 = part.Vertices[edges[j].B] - p2;
                var n = Cross(e1, e2);
                float length = Length(n);
                if (length < 1e-3f * e1Length * Length(e2)) continue;
                n = Scale(n, 1 / length);
                // Out of the hull is into the triangle.
                if (Dot(n, u) + Dot(n, v) < 0) n = -n;
                float s = Dot(n, p2 - p1);
                axes.Bound = MathF.Max(axes.Bound, s);
                if (sticks && s > axes.Edge) (axes.Edge, axes.MeshEdge, axes.HullEdge, axes.EdgeNormal) = (s, i, j, n);
                if (s > limit) return axes;
            }
        }
        return axes;
    }

    private static bool Crosses(Vector3 u1, Vector3 v1, Vector3 u2, Vector3 v2, Vector3 vxu2)
    {
        var vxu1 = Cross(v1, u1);
        float cba = Dot(u2, vxu1), dba = Dot(v2, vxu1);
        if (!(cba * dba < 0)) return false;
        float adc = Dot(u1, vxu2), bdc = Dot(v1, vxu2);
        return adc * bdc < 0 && cba * bdc > 0;
    }

    private static void Hull(RigidPart part, RigidPart meshPart, in MeshTriangle t, float margin, GroundContacts contacts)
    {
        var axes = Separate(part, meshPart, t, margin);
        if (axes.Bound > margin) return;
        uint tag = (uint)t.Index * 73856093;
        // Take the shallowest direction in which the mesh protrudes. The others belong to a neighboring triangle.
        float crest = MathF.Max(axes.Edge, axes.Face);
        bool edgeFirst = axes.Edge > axes.Face + Tolerance;
        if (crest > axes.Plane + Tolerance && Crest(axes, t, axes.Plane + Tolerance)) return;
        if (OntoTriangle(part, meshPart, t, margin, contacts, tag) || crest > axes.Plane + Tolerance) return;
        Crest(axes, t, float.NegativeInfinity);

        bool Crest(in Axes axes, in MeshTriangle t, float limit) => edgeFirst
            ? OntoEdge(part, meshPart, axes, t, limit, contacts, tag) || OntoFace(part, meshPart, axes, t, limit, margin, contacts, tag)
            : OntoFace(part, meshPart, axes, t, limit, margin, contacts, tag) || OntoEdge(part, meshPart, axes, t, limit, contacts, tag);
    }

    // Two edges that cross.
    private static bool OntoEdge(RigidPart part, RigidPart meshPart, in Axes axes, in MeshTriangle t, float limit, GroundContacts contacts, uint tag)
    {
        int a = axes.MeshEdge;
        if (a < 0 || axes.Edge <= limit || !meshPart.Shape.Mesh!.EdgeProtrudes(t.Index, a, Into(meshPart, axes.EdgeNormal))) return false;
        var edge = part.Shape.Hull!.Edges[axes.HullEdge];
        var (on, above) = RigidCollision.SegmentClosest(t[a], t[(a + 1) % 3], part.Vertices[edge.A], part.Vertices[edge.B]);
        // The lines can cross beyond the ends of the edges, where nothing touches.
        var aside = above - on - Scale(axes.EdgeNormal, axes.Edge);
        if (Dot(aside, aside) > RigidWorld.LinearSlop * RigidWorld.LinearSlop) return false;
        contacts.Add(axes.EdgeNormal, Middle(on, axes.EdgeNormal, axes.Edge, GroundCollision.Mix(tag, 0x100u + (uint)(a << 12 | axes.HullEdge))));
        return true;
    }

    // A ridge or a corner of the mesh carries a face of the hull: keep the part of the triangle within that face.
    private static bool OntoFace(RigidPart part, RigidPart meshPart, in Axes axes, in MeshTriangle t, float limit, float margin, GroundContacts contacts, uint tag)
    {
        int face = axes.FaceIndex;
        if (face < 0 || axes.Face <= limit) return false;
        var hull = part.Shape.Hull!;
        int start = hull.FaceStart[face], sides = hull.FaceStart[face + 1] - start;
        Span<GroundCollision.ClipVertex> polygon = stackalloc GroundCollision.ClipVertex[ConvexHull.MaxVertices + 4], scratch = stackalloc GroundCollision.ClipVertex[ConvexHull.MaxVertices + 4];
        for (int i = 0; i < 3; i++) polygon[i] = new() { Position = t[i], Id = GroundCollision.Mix(tag, (uint)i) };
        int count = 3;
        var n = part.Normals[face];
        for (int i = 0; i < sides && count > 0; i++)
        {
            Vector3 a = part.Vertices[hull.FaceVertices[start + i]], b = part.Vertices[hull.FaceVertices[start + (i + 1) % sides]];
            count = GroundCollision.Clip(polygon, scratch, count, Cross(b - a, n), a, (uint)i);
        }
        if (count == 0) return false;
        int top = 0;
        for (int i = 1; i < count; i++)
            if (Dot(n, polygon[i].Position - polygon[top].Position) < 0) top = i;
        // Its highest point lies on a corner or an edge of the triangle, or the face does not rest on a ridge.
        int first = -1, second = -1;
        for (int i = 0; i < 3; i++)
        {
            var side = t.Side(i);
            if (MathF.Abs(Dot(side, polygon[top].Position - t[i])) > 1e-3f * Length(t[(i + 1) % 3] - t[i]) * Length(side)) continue;
            if (first < 0) first = i;
            else second = i;
        }
        if (first < 0) return false;
        var mesh = meshPart.Shape.Mesh!;
        var local = Into(meshPart, -n);
        if (second < 0)
        {
            // An edge carries the face along its length. One that rises through it touches the rim of the face instead.
            var edge = t[(first + 1) % 3] - t[first];
            if (MathF.Abs(Dot(edge, n)) > .1f * Length(edge) || !mesh.EdgeProtrudes(t.Index, first, local)) return false;
        }
        // Edges i and i + 1 meet in corner i + 1.
        else if (!mesh.CornerProtrudes(t.Index, second - first == 1 ? second : 0, local)) return false;
        bool any = false;
        foreach (ref readonly var p in polygon[..count])
        {
            float s = Dot(n, p.Position) - part.Offsets[face];
            if (s > margin) continue;
            contacts.Add(-n, Middle(p.Position, -n, s, p.Id));
            any = true;
        }
        return any;
    }

    // Keep what lies straight in front of or behind the triangle of the hull face that looks at it.
    private static bool OntoTriangle(RigidPart part, RigidPart meshPart, in MeshTriangle t, float margin, GroundContacts contacts, uint tag)
    {
        var hull = part.Shape.Hull!;
        int face = 0, deepest = 0;
        bool any = false;
        float least = float.PositiveInfinity, low = float.PositiveInfinity;
        for (int f = 0; f < part.Normals.Length; f++)
            if (Dot(part.Normals[f], t.Normal) is var d && d < least) (least, face) = (d, f);
        for (int i = 0; i < part.Vertices.Length; i++)
            if (Dot(part.Vertices[i] - t.A, t.Normal) is var d && d < low) (low, deepest) = (d, i);
        Span<GroundCollision.ClipVertex> polygon = stackalloc GroundCollision.ClipVertex[ConvexHull.MaxVertices + 4], scratch = stackalloc GroundCollision.ClipVertex[ConvexHull.MaxVertices + 4];
        int count = 0;
        for (int i = hull.FaceStart[face]; i < hull.FaceStart[face + 1]; i++)
            polygon[count++] = new() { Position = part.Vertices[hull.FaceVertices[i]], Id = Corner(hull.FaceVertices[i]) };
        for (int i = 0; i < 3 && count > 0; i++) count = GroundCollision.Clip(polygon, scratch, count, t.Side(i), t[i], tag + (uint)i);
        foreach (ref readonly var p in polygon[..count]) Add(p.Position, p.Id, t);
        // The lowest corner of a slanted hull need not belong to that face.
        if (t.Covers(part.Vertices[deepest])) Add(part.Vertices[deepest], Corner(deepest), t);
        return any;

        void Add(Vector3 p, uint id, in MeshTriangle t)
        {
            float s = Dot(t.Normal, p - t.A);
            if (s > margin || s < 0 && !Owns(meshPart, t, p, s)) return;
            contacts.Add(t.Normal, Middle(p - Scale(t.Normal, s), t.Normal, s, id));
            any = true;
        }
        // A corner keeps its impulse while it slides from one triangle to the next.
        static uint Corner(int vertex) => 0x8000_0000u | (uint)vertex;
    }

    /// <summary>
    /// The first front face that a line meets. Two triangles judge the edge between them by the same numbers, so no line
    /// slips through a seam.
    /// </summary>
    public static bool Ray(RigidPart meshPart, Vector3 from, Vector3 along, out float fraction, out Vector3 normal)
    {
        var mesh = meshPart.Shape.Mesh!;
        var back = Conjugate(meshPart.Rotation);
        if (!Ray(mesh, Rotate(back, from - meshPart.Center), Rotate(back, along), out fraction, out normal)) return false;
        normal = Rotate(meshPart.Rotation, normal);
        return true;
    }

    /// <summary>The same for a line in the mesh's own frame.</summary>
    public static bool Ray(TriangleMesh mesh, Vector3 o, Vector3 d, out float fraction, out Vector3 normal)
    {
        ref int[] found = ref Found();
        int hit = -1;
        fraction = 1;
        foreach (int index in mesh.Tree.FindAlong(o, d, ref found))
        {
            float speed = Dot(mesh.Normals[index], d);
            if (speed >= 0) continue;
            var (pa, pb, pc) = mesh.Triangle(index);
            Vector3 a = pa - o, b = pb - o, c = pc - o;
            if (Dot(d, Cross(a, b)) > 0 || Dot(d, Cross(b, c)) > 0 || Dot(d, Cross(c, a)) > 0) continue;
            float t = Dot(mesh.Normals[index], a) / speed;
            if (t >= 0 && (t < fraction || t == fraction && hit < 0)) (fraction, hit) = (t, index);
        }
        normal = hit < 0 ? default : mesh.Normals[hit];
        return hit >= 0;
    }
}
