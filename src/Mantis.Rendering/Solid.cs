using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// A shape made in code: a mesh with normals, tangents and texture coordinates, coarser meshes for a distance, and rigid
/// body parts that fit it. Each piece is built when first asked for. The same input gives the same bytes on every runtime.
/// </summary>
/// <remarks>
/// Spheres, capsules, cylinders, cones, tori and turned shapes wrap a texture around once, with V = 0 at the top. All other
/// shapes measure texture coordinates in world units.
/// </remarks>
public sealed partial class Solid
{
    private const int MostLevels = 4;
    private readonly Lazy<MeshLevel> _finest;
    private readonly Lazy<MeshDetailSet> _details;
    private readonly Lazy<RigidShape[]> _parts;
    private readonly Lazy<MeshCollider> _surface;
    private readonly Lazy<float> _error;

    // The builder gets the level of detail: 1 for the finest mesh, then 1/2, 1/4 and 1/8 of its steps.
    private Solid(Func<double, MeshLevel> build, Func<RigidShape[]> parts, Func<double> error, double size, bool closed = true)
    {
        Closed = closed;
        // Hulls leave out corners that stand out by less than a small fraction of their size.
        _error = new(() => (float)(error() + size * 2e-4));
        _finest = new(() => build(1));
        _parts = new(parts);
        _surface = new(() => MeshCollider.Build(_finest.Value.Mesh));
        _details = new(() =>
        {
            var levels = new List<MeshLevel> { _finest.Value };
            for (int i = 1; i < MostLevels; i++)
            {
                var level = build(1.0 / (1 << i));
                if (level.Mesh.IndexCount < levels[^1].Mesh.IndexCount) levels.Add(level);
            }
            return new(levels);
        });
    }

    /// <summary>The finest mesh, in white and without a material.</summary>
    public Mesh Mesh => _finest.Value.Mesh;
    /// <summary>One tangent per vertex of <see cref="Mesh"/>. W holds the sign of the bitangent, as in <see cref="MeshTangents"/>.</summary>
    public ReadOnlyMemory<Vector4> Tangents => _finest.Value.Tangents;
    /// <summary>The mesh and up to three coarser ones, for <see cref="MeshDetailSet.CreateGroup"/>. A shape without curves has only one.</summary>
    public MeshDetailSet Details => _details.Value;
    /// <summary>The triangles of <see cref="Mesh"/>, for exact rays.</summary>
    public MeshCollider Surface => _surface.Value;
    /// <summary>The farthest that the rigid body parts lie from the surface of <see cref="Mesh"/>, in world units.</summary>
    public float ColliderError => _error.Value;
    /// <summary>Whether the mesh has no open edges. Only a <see cref="Plane"/> has some.</summary>
    public bool Closed { get; }

    /// <summary>Parts for <see cref="RigidWorld.Add"/>, in the frame of the mesh. Density is mass per cubic world unit.</summary>
    public RigidShape[] Collider(float density = 1)
    {
        if (!float.IsFinite(density) || density <= 0) throw new ArgumentOutOfRangeException(nameof(density));
        return [.. _parts.Value.Select(p => p.Hull is { } hull
            ? RigidShape.Convex(hull, p.Position, p.Rotation, p.Density * density)
            : RigidShape.Sphere(p.Radius, p.Position, p.Density * density))];
    }

    /// <summary>The finest mesh with a material. The copies share one set of vertices.</summary>
    public Mesh With(PbrMaterial material) => new(Mesh.Vertices, Mesh.Indices) { Material = material };

    /// <summary>
    /// Give every face its own normal at every level of detail. Keeps the outline, texture coordinates and
    /// collision of this shape. Use few sides for broad facets, for example Solid.Cone(1, 2, 7).Faceted().
    /// </summary>
    public Solid Faceted() => new(this);

    private Solid(Solid source)
    {
        Closed = source.Closed;
        _parts = source._parts;
        _error = source._error;
        _surface = source._surface;
        _finest = new(() => Facet(source._finest.Value));
        _details = new(() => new MeshDetailSet(source.Details.Levels.Select((level, i) => i == 0 ? _finest.Value : Facet(level))));

        static MeshLevel Facet(MeshLevel level)
        {
            var mesh = Geometry.FlatShaded(level.Mesh);
            return new(mesh, SolidMesh.Tangents(mesh.Vertices, mesh.Indices));
        }
    }

    // ---- Boxes and planes.

    /// <summary>A box around the origin.</summary>
    public static Solid Box(Vector3 size) => RoundedBox(size, 0);

    /// <summary>A box around the origin with round edges and corners. Its collider is one hull with cut corners.</summary>
    public static Solid RoundedBox(Vector3 size, float radius, int steps = 4)
    {
        ShapeMath.Positive(size.X, nameof(size));
        ShapeMath.Positive(size.Y, nameof(size));
        ShapeMath.Positive(size.Z, nameof(size));
        ShapeMath.Count(steps, 1, nameof(steps));
        if (!(radius >= 0) || 2 * radius > Math.Min(size.X, Math.Min(size.Y, size.Z))) throw new ArgumentOutOfRangeException(nameof(radius));
        var half = new Double3(size) * .5;
        var core = half - new Double3(radius, radius, radius);
        bool ball = core.Length == 0;
        // The ideal corner is a sphere of 1. A mesh and a hull through some of its points both lie inside it, the hull by up to .16.
        return new(detail => BoxMesh(half, core, radius, radius > 0 ? ShapeMath.Steps(steps, detail, 1) : 0), () =>
        {
            if (radius == 0) return [RigidShape.Box(half.Single)];
            if (ball) return [RigidShape.Sphere(radius)];
            var points = new List<Double3>();
            for (int i = 0; i < 27; i++)
            {
                var toward = new Double3(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1);
                if (toward == default) continue;
                var direction = toward.Unit();
                for (int k = 0; k < 8; k++)
                {
                    var corner = new Double3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1);
                    if (corner.X * toward.X < 0 || corner.Y * toward.Y < 0 || corner.Z * toward.Z < 0) continue;
                    points.Add(new Double3(corner.X * core.X, corner.Y * core.Y, corner.Z * core.Z) + direction * radius);
                }
            }
            return ShapeParts.Solid([ShapeParts.Hull(points.ToArray())]);
        }, () => radius * (ball ? ShapeMath.Sagitta(3 / 16.0 / steps) : .16), half.Length * 2);
    }

    private static MeshLevel BoxMesh(Double3 half, Double3 core, double radius, int steps)
    {
        var mesh = new SolidMesh();
        // From one rounded edge to the other: the middle of the arc, down to the flat part, and up again.
        var lines = new (double Slope, int Side)[2 * steps + 2];
        for (int k = 0; k <= steps; k++)
        {
            double slope = k == 0 ? 0 : k == steps ? 1 : ShapeMath.Sin(k / (8.0 * steps)) / ShapeMath.Cos(k / (8.0 * steps));
            lines[steps - k] = (-slope, -1);
            lines[steps + 1 + k] = (slope, 1);
        }
        // Right, down and outward for each face.
        ReadOnlySpan<(Double3 Right, Double3 Down, Double3 Out)> faces =
        [
            (new(0, 0, -1), new(0, -1, 0), new(1, 0, 0)), (new(0, 0, 1), new(0, -1, 0), new(-1, 0, 0)),
            (new(1, 0, 0), new(0, 0, 1), new(0, 1, 0)), (new(1, 0, 0), new(0, 0, -1), new(0, -1, 0)),
            (new(1, 0, 0), new(0, -1, 0), new(0, 0, 1)), (new(-1, 0, 0), new(0, -1, 0), new(0, 0, -1))
        ];
        foreach (var face in faces)
        {
            var (right, down, outward) = face;
            double wide = Math.Abs(Double3.Dot(right, half)), tall = Math.Abs(Double3.Dot(down, half));
            mesh.Grid(lines.Length, lines.Length, (i, j) =>
            {
                var (u, v) = (lines[i], lines[j]);
                var normal = (right * u.Slope + down * v.Slope + outward).Unit();
                var corner = right * u.Side + down * v.Side + outward;
                var at = new Double3(corner.X * core.X, corner.Y * core.Y, corner.Z * core.Z) + normal * radius;
                return (at, normal, new(Double3.Dot(at, right) + wide, Double3.Dot(at, down) + tall));
            });
        }
        return mesh.Finish();
    }

    /// <summary>
    /// A flat ground at Y = 0 around the origin that faces up. Its collider is a slab of this thickness below it. More steps
    /// give a vertex function something to move.
    /// </summary>
    public static Solid Plane(float width, float depth, int steps = 1, float thickness = .1f)
    {
        ShapeMath.Positive(width, nameof(width));
        ShapeMath.Positive(depth, nameof(depth));
        ShapeMath.Positive(thickness, nameof(thickness));
        ShapeMath.Count(steps, 1, nameof(steps));
        if (steps > 256) throw new ArgumentOutOfRangeException(nameof(steps));
        return new(detail =>
        {
            int n = ShapeMath.Steps(steps, detail, 1);
            var mesh = new SolidMesh();
            mesh.Grid(n + 1, n + 1, (i, j) => (new((i / (double)n - .5) * width, 0, (j / (double)n - .5) * depth), new(0, 1, 0), new(i / (double)n * width, j / (double)n * depth)));
            return mesh.Finish();
        }, () => [RigidShape.Box(new(width / 2, thickness / 2, depth / 2), new(0, -thickness / 2, 0))], () => 0, Math.Max(width, depth), closed: false);
    }

    // ---- Round shapes.

    /// <summary>A ball around the origin. Its collider is an exact sphere.</summary>
    public static Solid Sphere(float radius, int sides = 32, int rings = 16)
    {
        ShapeMath.Positive(radius, nameof(radius));
        ShapeMath.Count(rings, 2, nameof(rings));
        var line = new OutlineLoop([OutlineEdge.Arc(default, radius, -.25, .5, rings)], false, 30);
        return Round(line, sides, () => [RigidShape.Sphere(radius)], radius * (ShapeMath.Sagitta(1.0 / Sides(sides)) + ShapeMath.Sagitta(.5 / rings)), radius * 2);
    }

    /// <summary>
    /// A cylinder with a half ball on each end, standing around the origin. The height includes both. Its collider is two
    /// spheres and a hull, so it rolls smoothly and has the right mass.
    /// </summary>
    public static Solid Capsule(float radius, float height, int sides = 32, int rings = 8)
    {
        ShapeMath.Positive(radius, nameof(radius));
        ShapeMath.Count(rings, 1, nameof(rings));
        if (!float.IsFinite(height) || height <= 2 * radius) throw new ArgumentOutOfRangeException(nameof(height), "The height must be more than twice the radius.");
        double middle = height / 2.0 - radius;
        Vector2D low = new(0, -middle), high = new(0, middle);
        var line = new OutlineLoop([OutlineEdge.Arc(low, radius, -.25, .25, rings), OutlineEdge.Line(new(radius, -middle), new(radius, middle)), OutlineEdge.Arc(high, radius, 0, .25, rings)], false, 30);
        double error = radius * (ShapeMath.Sagitta(1.0 / Math.Min(Sides(sides), 32)) + ShapeMath.Sagitta(.25 / rings));
        return Round(line, sides, () =>
        [
            .. ShapeParts.Turned([new(0, -middle), new(radius, -middle), new(radius, middle), new(0, middle)], sides).Parts,
            // Half of each ball lies inside the cylinder, which already has that mass.
            RigidShape.Sphere(radius, new(0, (float)-middle, 0), .5f), RigidShape.Sphere(radius, new(0, (float)middle, 0), .5f)
        ], error, height);
    }

    /// <summary>A cylinder standing around the origin.</summary>
    public static Solid Cylinder(float radius, float height, int sides = 32) => Cone(radius, radius, height, sides);

    /// <summary>A cone standing around the origin.</summary>
    public static Solid Cone(float radius, float height, int sides = 32) => Cone(radius, 0, height, sides);

    /// <summary>A cone with its top cut off, standing around the origin. Either radius may be zero.</summary>
    public static Solid Cone(float bottom, float top, float height, int sides = 32)
    {
        ShapeMath.Positive(height, nameof(height));
        if (!float.IsFinite(bottom) || bottom < 0 || bottom + top <= 0) throw new ArgumentOutOfRangeException(nameof(bottom));
        if (!float.IsFinite(top) || top < 0) throw new ArgumentOutOfRangeException(nameof(top));
        return Turned([new(bottom, -height / 2), new(top, height / 2)], sides);
    }

    /// <summary>A ring lying flat around the origin. The first radius reaches the middle of the tube.</summary>
    public static Solid Torus(float radius, float tube, int sides = 48, int tubeSides = 16)
    {
        ShapeMath.Positive(radius, nameof(radius));
        ShapeMath.Positive(tube, nameof(tube));
        ShapeMath.Count(tubeSides, 3, nameof(tubeSides));
        if (tube >= radius) throw new ArgumentOutOfRangeException(nameof(tube), "The tube must be thinner than the radius.");
        // Begin and end on the inside, where a seam shows least.
        return Round(new OutlineLoop([OutlineEdge.Arc(new(radius, 0), tube, -.5, 1, tubeSides)], true, 30), sides, null, 0, 2.0 * (radius + tube));
    }

    /// <summary>
    /// A shape turned on a lathe around the Y axis, from its side view: the radius and height of each corner, in order from
    /// one end to the other. An end off the axis gets a flat cap. With <paramref name="ring"/> the last corner joins the first
    /// instead, for bowls, rings and wheels. Corners that turn by less than <paramref name="crease"/> degrees look round. Zero keeps every
    /// band flat.
    /// </summary>
    public static Solid Turned(ReadOnlySpan<Vector2> profile, int sides = 32, float crease = 30, bool ring = false)
    {
        float reach = 0, low = float.PositiveInfinity, high = float.NegativeInfinity;
        foreach (var p in profile)
        {
            if (!(p.X >= 0)) throw new ArgumentException("A radius cannot be negative.", nameof(profile));
            (reach, low, high) = (Math.Max(reach, p.X), Math.Min(low, p.Y), Math.Max(high, p.Y));
        }
        var line = OutlineLoop.Lines(profile, ring, crease);
        if (!ring)
        {
            Vector2D a = line.First.Start, b = line.Last.End;
            line = line.With(a.X > 0 ? [OutlineEdge.Line(new(0, a.Y), a)] : [], b.X > 0 ? [OutlineEdge.Line(b, new(0, b.Y))] : []);
        }
        // Keep the solid part on the left. Closing an open line runs down the axis, which has no area of its own.
        return Round(line.Turned(true), sides, null, 0, Math.Max(2 * reach, high - low));
    }

    private static int Sides(int sides)
    {
        ShapeMath.Count(sides, 3, nameof(sides));
        return sides;
    }

    private static Solid Round(OutlineLoop line, int sides, Func<RigidShape[]>? parts, double error, double size)
    {
        Sides(sides);
        if (parts == null)
        {
            double detail = line.MostSteps <= 16 ? 1 : 16.0 / line.MostSteps;
            var section = line.Flatten(detail).Select(p => new Vector2D(p.X, p.Y)).ToArray();
            double reach = section.Max(p => p.X);
            error = (detail < 1 ? line.Stray(detail) : 0) + (sides > 32 ? reach * ShapeMath.Sagitta(1 / 32.0) : 0);
            parts = () => ShapeParts.Turned(section, sides).Parts;
        }
        return new(detail => RoundMesh(line, ShapeMath.Steps(sides, detail, 6), detail), parts, () => error, size);
    }

    private static MeshLevel RoundMesh(OutlineLoop line, int sides, double detail)
    {
        var mesh = new SolidMesh();
        var strip = Strip.Of(line.Flatten(detail), line.IsClosed);
        double length = strip[^1].Along;
        int previous = -1;
        double sin = 0, cos = 0;
        mesh.Strips(sides + 1, strip, (k, p) =>
        {
            // The first side faces -Z, and the texture runs to the right as seen from outside.
            if (k != previous)
            {
                double turn = k % sides / (double)sides - .5;
                (sin, cos) = (ShapeMath.Sin(turn), ShapeMath.Cos(turn));
                previous = k;
            }
            return (new(p.X * sin, p.Y, p.X * cos), new(p.Normal.X * sin, p.Normal.Y, p.Normal.X * cos), new(k / (double)sides, 1 - p.Along / length));
        });
        return mesh.Finish();
    }

    // ---- Outlines.

    /// <summary>An outline given a depth. The middle lies at Z = 0 and the front faces +Z.</summary>
    public static Solid Extrude(Outline outline, float depth)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ShapeMath.Positive(depth, nameof(depth));
        return Extrude([outline], depth);
    }

    private static Solid Extrude(Outline[] outlines, float depth) =>
        Sweep(outlines, Curve.Line(new(0, 0, depth / 2), new(0, 0, -depth / 2)).WithUp(Vector3.UnitY), null, 0);

    /// <summary>
    /// An outline carried along a curve, for tracks, rails, gutters and moldings. X of the outline points to the curve's Side
    /// and Y to its Up. <paramref name="width"/> scales the outline, from 0 at the start of the curve to 1 at its end, and
    /// <paramref name="twist"/> turns it by that many full turns. Keep the bends wider than the outline.
    /// </summary>
    public static Solid Sweep(Outline outline, Curve path, Func<float, float>? width = null, float twist = 0)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(path);
        return Sweep([outline], path, width, twist);
    }

    /// <summary>A round tube along a curve. A wall thickness makes it a hollow pipe that is open at both ends.</summary>
    public static Solid Tube(Curve path, float radius, float wall = 0, int sides = 16, Func<float, float>? width = null)
    {
        var outline = Outline.Circle(radius, sides);
        if (wall != 0)
        {
            ShapeMath.Positive(wall, nameof(wall));
            if (wall >= radius) throw new ArgumentOutOfRangeException(nameof(wall), "The wall must be thinner than the radius.");
            outline = outline.WithHole(Outline.Circle(radius - wall, sides));
        }
        return Sweep(outline, path, width);
    }

    private static Solid Sweep(Outline[] outlines, Curve path, Func<float, float>? width, float twist)
    {
        if (!float.IsFinite(twist) || Math.Abs(twist) > 256) throw new ArgumentOutOfRangeException(nameof(twist));
        if (path.Closed && twist != Math.Floor(twist)) throw new ArgumentOutOfRangeException(nameof(twist), "Around a closed curve, use whole turns.");
        double Wide(double part)
        {
            if (width == null) return 1;
            // A closed curve ends where it began.
            float w = width(path.Closed && part >= 1 ? 0 : (float)Math.Clamp(part, 0, 1));
            return float.IsFinite(w) && w > 0 ? w : throw new ArgumentException("The width must stay above zero.", nameof(width));
        }
        double extra = 24 * Math.Abs((double)twist) + (width == null ? 0 : 16), most = 0;
        foreach (var outline in outlines)
        {
            var (min, max) = outline.Bounds;
            most = Math.Max(most, Math.Max(new Vector2D(min).Length, Math.Max(new Vector2D(max).Length, Math.Max(new Vector2D(min.X, max.Y).Length, new Vector2D(max.X, min.Y).Length))));
        }

        bool plain = extra == 0;

        Func<double, double> widthAt = Wide;
        Double3 Place(Vector2D p, double distance) =>
            InFrame(p, path.Sample(distance), distance / path.Total, twist, widthAt);

        // The parts share their places with the finest mesh, so they differ only across a bent or twisted step.
        var steps = path.Steps(24, extra, 0, 1);
        double widest = 0;
        for (int i = 0; i < steps.Length; i++) widest = Math.Max(widest, Wide(steps[i] / path.Total));
        var details = outlines.Select(o => o.DetailFor(16)).ToArray();
        double Error()
        {
            double error = 0;
            for (int i = 0; i < outlines.Length; i++)
            {
                double stray = details[i] < 1 ? outlines[i].Stray(details[i]) * widest : 0, warp = 0;
                if (!plain || path.Bends)
                    foreach (var loop in outlines[i].Loops)
                    {
                        // Where a side turns between two places, the mesh folds along one diagonal and a hull may fold along the other.
                        var line = loop.Flatten(details[i]).Select(p => new Vector2D(p.X, p.Y)).ToArray();
                        var here = line.Select(p => Place(p, steps[0])).ToArray();
                        for (int k = 1; k < steps.Length; k++)
                        {
                            var next = line.Select(p => Place(p, steps[k])).ToArray();
                            for (int a = 0; a < line.Length; a++)
                            {
                                int b = (a + 1) % line.Length;
                                warp = Math.Max(warp, Math.Abs(Double3.Dot(here[b] - here[a], Double3.Cross(next[b] - here[a], next[a] - here[b]).Unit())));
                            }
                            here = next;
                        }
                    }
                error = Math.Max(error, stray + warp);
            }
            return error;
        }
        return new(detail => SweepMesh(outlines, path, detail, extra, twist, widthAt), () =>
        {
            var parts = new List<RigidShape?>();
            for (int i = 0; i < outlines.Length; i++)
                foreach (var part in ShapeParts.Swept(outlines[i].Convex(details[i]), steps.Length, (p, k) => Place(p, steps[k]))) parts.Add(part);
            return ShapeParts.Solid(parts);
        }, Error, 2 * most * widest);
    }

    private static Vector2D Spin(Vector2D p, double turns)
    {
        double sin = ShapeMath.Sin(turns), cos = ShapeMath.Cos(turns);
        return new(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos);
    }

    private static Double3 InFrame(Vector2D p, in Curve.Frame frame, double part, float twist, Func<double, double> wide)
    {
        double w = wide(part);
        if (twist != 0) p = Spin(p, twist * part);
        return frame.Position + frame.Side * (p.X * w) + frame.Up * (p.Y * w);
    }

    private static MeshLevel SweepMesh(Outline[] outlines, Curve path, double detail, double extra, float twist, Func<double, double> wide)
    {
        var mesh = new SolidMesh();
        var steps = path.Steps(24, extra, 8 * Math.Abs((double)twist), detail);
        double length = path.Total, nudge = length * 1e-5;
        bool slope = extra != 0 || path.Bends;
        int previous = -1;
        double at = 0, from = 0, to = 0;
        Curve.Frame frame = default, before = default, after = default;
        foreach (var outline in outlines)
        {
            foreach (var loop in outline.Loops)
            {
                var strip = Strip.Of(loop.Flatten(detail), true);
                mesh.Strips(steps.Length, strip, (k, p) =>
                {
                    // The curve and both slope samples are common to the whole cross section.
                    // Keep evaluating the caller's width function in the original vertex order.
                    if (previous != k)
                    {
                        previous = k;
                        at = path.Closed && k == steps.Length - 1 ? 0 : steps[k];
                        frame = path.Sample(at);
                        if (slope)
                        {
                            from = at - nudge;
                            to = at + nudge;
                            if (from < 0) from = path.Closed ? from + length : 0;
                            if (to > length) to = path.Closed ? to - length : length;
                            after = path.Sample(to);
                            before = path.Sample(from);
                        }
                    }
                    var section = new Vector2D(p.X, p.Y);
                    var n = twist == 0 ? p.Normal : Spin(p.Normal, twist * at / length);
                    var normal = frame.Side * n.X + frame.Up * n.Y;
                    if (slope)
                    {
                        // Follow the slope along the path, which a width or a twist tilts.
                        var along = InFrame(section, after, to / length, twist, wide) - InFrame(section, before, from / length, twist, wide);
                        var across = frame.Side * -n.Y + frame.Up * n.X;
                        var tilted = Double3.Cross(along, across).Unit();
                        if (Double3.Dot(tilted, normal) > 0) normal = tilted;
                    }
                    return (InFrame(section, frame, at / length, twist, wide), normal, new(p.Along, steps[k]));
                }, alongFirst: false);
            }
            if (path.Closed) continue;
            var (points, triangles) = outline.Triangulate(detail);
            var start = path.Sample(0);
            var end = path.Sample(length);
            mesh.Cap(points, triangles, p => InFrame(p, start, 0, twist, wide), start.Tangent * -1, false);
            mesh.Cap(points, triangles, p => InFrame(p, end, 1, twist, wide), end.Tangent, true);
        }
        return mesh.Finish();
    }

    // ---- Buildings.

    /// <summary>
    /// A solid flight of stairs. The lowest front edge lies at the origin and the steps climb toward -Z. Each step is a box
    /// in the collider.
    /// </summary>
    public static Solid Stairs(int steps, float width, float rise, float run)
    {
        ShapeMath.Count(steps, 1, nameof(steps));
        ShapeMath.Positive(width, nameof(width));
        ShapeMath.Positive(rise, nameof(rise));
        ShapeMath.Positive(run, nameof(run));
        var side = new List<Vector2> { new(0, 0) };
        for (int i = 0; i < steps; i++)
        {
            side.Add(new(-i * run, (i + 1) * rise));
            side.Add(new(-(i + 1) * run, (i + 1) * rise));
        }
        side.Add(new(-steps * run, 0));
        var outline = Outline.Polygon(side.ToArray(), 0);
        // Seen from +X, the outline's X points along +Z.
        var path = Curve.Line(new(-width / 2, 0, 0), new(width / 2, 0, 0)).WithUp(Vector3.UnitY);
        var swept = Sweep([outline], path, null, 0);
        return new(_ => swept._finest.Value, () => [.. Enumerable.Range(0, steps).Select(i =>
            RigidShape.Box(new(width / 2, (i + 1) * rise / 2, run / 2), new(0, (i + 1) * rise / 2, -(i + .5f) * run)))],
            () => 0, Math.Max(width, steps * Math.Max(rise, run)));
    }

    /// <summary>
    /// A round arch that stands on Y = 0 around the Z axis. The span is the width of the opening. The legs end where the round part begins.
    /// </summary>
    public static Solid Arch(float span, float legs, float thickness, float depth, int steps = 16)
    {
        ShapeMath.Positive(span, nameof(span));
        ShapeMath.Positive(thickness, nameof(thickness));
        ShapeMath.Positive(depth, nameof(depth));
        ShapeMath.Count(steps, 2, nameof(steps));
        if (!float.IsFinite(legs) || legs < 0) throw new ArgumentOutOfRangeException(nameof(legs));
        return Extrude([Outline.Arch(span, legs, thickness, steps)], depth);
    }

    // ---- Text.

    /// <summary>
    /// Solid letters that face +Z. The size is the height of the font's em square in world units. The first baseline starts at the origin,
    /// or has its middle there when <paramref name="centered"/> is set. New lines go below.
    /// </summary>
    public static Solid Text(string text, Font font, float size, float depth, bool centered = false, int curveSteps = 4)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentNullException.ThrowIfNull(font);
        ShapeMath.Positive(size, nameof(size));
        ShapeMath.Positive(depth, nameof(depth));
        ShapeMath.Count(curveSteps, 1, nameof(curveSteps));
        var letters = SolidText.Outlines(text, font, size, centered, curveSteps);
        return letters.Length > 0 ? Extrude(letters, depth) : throw new ArgumentException("The font has no outlines for this text.", nameof(text));
    }
}
