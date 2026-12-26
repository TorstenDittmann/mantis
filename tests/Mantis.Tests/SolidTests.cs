using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class SolidTests
{
    private static readonly Curve Bend = Curve.Through([new(0, 0, 0), new(2, .5f, -2), new(1, 1.5f, -5), new(-2, 1, -6)]);
    private static readonly Curve Loop = Curve.Through([new(3, 0, 0), new(0, 1, -3), new(-3, 0, 0), new(0, -.5f, 3)], closed: true);
    private static readonly Outline Gutter = Outline.Band(.4f, .5f, 170, 200, 12);

    private static readonly Dictionary<string, Sculpture> Sculptures = new()
    {
        ["pebble"] = Sculpture.Sphere(.5f).Stretch(new(1.4f, .7f, 1)).Rough(.06f, .5f),
        ["stump"] = Sculpture.Cylinder(.5f, 1.2f, .1f).Join(Sculpture.Capsule(new(0, -.4f, 0), new(1, -.6f, .3f), .18f), .3f).Carve(Sculpture.Sphere(.35f).Move(new(0, .7f, 0)), .1f),
        ["mug"] = Sculpture.Cylinder(.5f, 1, .05f).Carve(Sculpture.Cylinder(.38f, 1).Move(new(0, .15f, 0)), .05f)
            .Join(Sculpture.Torus(.28f, .07f).Turn(Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)).Move(new(.55f, 0, 0)).Carve(Sculpture.Cylinder(.45f, 2)))
    };

    private static readonly Dictionary<string, Func<Solid>> Shapes = new()
    {
        ["box"] = () => Solid.Box(new(1, 2, 3)),
        ["thin box"] = () => Solid.Box(new(4, .01f, 3)),
        ["rounded box"] = () => Solid.RoundedBox(new(1, .6f, 2), .1f),
        ["pill box"] = () => Solid.RoundedBox(new(1, 1, 1), .5f, 6),
        ["sphere"] = () => Solid.Sphere(.5f),
        ["small sphere"] = () => Solid.Sphere(.004f, 12, 6),
        ["capsule"] = () => Solid.Capsule(.3f, 1.8f),
        ["cylinder"] = () => Solid.Cylinder(.5f, 1),
        ["round cylinder"] = () => Solid.Cylinder(2, 1, 100),
        ["thin disc"] = () => Solid.Cylinder(1, .01f),
        ["semicircle"] = () => Solid.Extrude(Outline.Sector(2, -90, 180), .25f),
        ["wide sector"] = () => Solid.Extrude(Outline.Sector(1, 45, 270, 24), .25f),
        ["cone"] = () => Solid.Cone(.5f, 1),
        ["cut cone"] = () => Solid.Cone(.5f, .2f, 1, 20),
        ["torus"] = () => Solid.Torus(1, .25f),
        ["vase"] = () => Solid.Turned([new(.3f, 0), new(.5f, .4f), new(.2f, .9f), new(.35f, 1.2f)], 24, 60),
        ["vase from the top"] = () => Solid.Turned([new(.35f, 1.2f), new(.2f, .9f), new(.5f, .4f), new(.3f, 0)], 24, 0),
        ["steps"] = () => Solid.Turned([new(1, 0), new(1, .2f), new(.7f, .2f), new(.7f, .4f), new(0, .4f)], 32, 0),
        ["bowl"] = () => Solid.Turned([new(0, 0), new(.6f, .1f), new(1, .6f), new(.9f, .6f), new(.5f, .2f), new(0, .1f)], 24),
        ["wheel"] = () => Solid.Turned([new(.8f, -.1f), new(1, -.1f), new(1, .1f), new(.8f, .1f)], 40, 30, ring: true),
        ["stairs"] = () => Solid.Stairs(7, 2, .18f, .28f),
        ["spiral"] = () => Solid.SpiralStairs(32, .8f, 1, .18f, 720, .12f),
        ["curved steps"] = () => Solid.SpiralStairs(7, 1, 1, .18f, -90),
        ["arch"] = () => Solid.Arch(2, 1.5f, .3f, .5f),
        ["low arch"] = () => Solid.Arch(2, 0, .3f, .5f, 9),
        ["star"] = () => Solid.Extrude(Outline.Polygon([.. Enumerable.Range(0, 10).Select(i => (i % 2 == 0 ? 1 : .4f) * new Vector2(MathF.Cos(i * MathF.Tau / 10), MathF.Sin(i * MathF.Tau / 10)))]), .3f),
        ["plate"] = () => Solid.Extrude(Outline.Rectangle(3, 2, .3f).WithHole(Outline.Circle(.3f).Moved(-.8f, 0)).WithHole(Outline.Rectangle(.5f, .8f).Moved(.6f, .1f)), .2f),
        ["tube"] = () => Solid.Tube(Bend, .2f),
        ["pipe"] = () => Solid.Tube(Bend, .3f, .05f),
        ["ring tube"] = () => Solid.Tube(Loop, .2f),
        ["horn"] = () => Solid.Tube(Bend, .2f, width: t => 1 - .8f * t),
        ["gutter"] = () => Solid.Sweep(Gutter, Bend.WithUp(Vector3.UnitY)),
        ["closed track"] = () => Solid.Sweep(Gutter, Loop.WithUp(Vector3.UnitY)),
        ["coil"] = () => Solid.Tube(Curve.Helix(1, 2, 3), .1f, sides: 10),
        ["twisted column"] = () => Solid.Sweep(Outline.Rectangle(.4f, .4f), Curve.Line(default, new(0, 3, 0)), twist: 1),
        ["pebble"] = () => Solid.Sculpted(Sculptures["pebble"], 32),
        ["stump"] = () => Solid.Sculpted(Sculptures["stump"], 40, parts: 16),
        ["mug"] = () => Solid.Sculpted(Sculptures["mug"], 64, parts: 64),
        ["twisted ring"] = () => Solid.Sweep(Outline.Rectangle(.3f, .5f, .1f), Curve.Circle(2), twist: 2),
    };

    public static TheoryData<string> Names => [.. Shapes.Keys];

    [Theory, MemberData(nameof(Names))]
    public void EveryLevelIsClosedWithValidFrames(string name)
    {
        var solid = Shapes[name]();
        Assert.True(solid.Closed);
        // MeshDetailSet checks that values are finite, tangents are unit and square to the normals, and levels shrink.
        foreach (var level in solid.Details.Levels) Check(level, name);
    }

    private static void Check(MeshLevel level, string name)
    {
        var (vertices, indices) = (level.Mesh.Vertices, level.Mesh.Indices);
        var edges = new Dictionary<(Vector3, Vector3), int>();
        double volume = 0;
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vertex a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
            var face = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
            Assert.True(face.Length() > 0, $"{name}: triangle {i / 3} has no area");
            face = Vector3.Normalize(face);
            foreach (var v in (Vertex[])[a, b, c])
            {
                Assert.InRange(v.Normal.Length(), .9999f, 1.0001f);
                Assert.True(Vector3.Dot(face, v.Normal) > .3f, $"{name}: triangle {i / 3} faces {face}, its corner {v.Normal}");
            }
            foreach (var (p, q) in ((Vector3, Vector3)[])[(a.Position, b.Position), (b.Position, c.Position), (c.Position, a.Position)])
                edges[(p, q)] = edges.GetValueOrDefault((p, q)) + 1;
            volume += Vector3.Dot(a.Position, Vector3.Cross(b.Position, c.Position)) / 6;
        }
        foreach (var ((p, q), count) in edges)
            Assert.True(edges.GetValueOrDefault((q, p)) == count, $"{name}: the edge from {p} to {q} is open");
        Assert.True(volume > 0, $"{name}: volume {volume}");

        // Frames follow the texture: the tangent points where U grows, and the sign gives where V grows.
        var tangents = level.Tangents.Span;
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vertex a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
            Vector2 s = b.UV - a.UV, t = c.UV - a.UV;
            float turn = s.X * t.Y - t.X * s.Y;
            Assert.True(MathF.Abs(turn) > 0, $"{name}: triangle {i / 3} has no texture area");
            Assert.Equal(MathF.Sign(turn), tangents[(int)indices[i]].W);
            // The origin is at the top left, so an unmirrored texture turns the other way.
            Assert.True(turn < 0, $"{name}: triangle {i / 3} mirrors its texture");
        }
    }

    [Theory, MemberData(nameof(Names))]
    public void TheColliderFitsWithinItsStatedError(string name)
    {
        var solid = Shapes[name]();
        var parts = solid.Collider();
        var (vertices, indices) = (solid.Mesh.Vertices, solid.Mesh.Indices);
        float size = vertices.Max(v => v.Position.Length()), gap = solid.ColliderError * 1.05f + 1e-6f;
        Assert.InRange(solid.ColliderError, 0, MathF.Max((Sculptures.ContainsKey(name) ? .1f : .05f) * size, 1e-3f));
        // In a corner of a hollow, a hull can lie close to one side and far from the other. The distance to the nearest counts.
        if (Sculptures.TryGetValue(name, out var shape))
        {
            var random = new Random(4);
            for (int i = 0; i < 100_000; i++)
            {
                var p = new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f) * 2 * size;
                if (shape.Distance(p) > gap) Assert.False(parts.Any(part => Depth(part, p) > 0), $"{name}: a part covers the air at {p}");
            }
            Assert.All(vertices, v => Assert.True(parts.Any(part => Depth(part, v.Position) > -gap), $"{name}: no part within {gap} of {v.Position}"));
            return;
        }
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 a = vertices[indices[i]].Position, b = vertices[indices[i + 1]].Position, c = vertices[indices[i + 2]].Position;
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            foreach (var p in (Vector3[])[(a + b + c) / 3, (4 * a + b + c) / 6, (a + b) / 2])
            {
                Assert.False(parts.Any(part => Depth(part, p + normal * gap) > size * 1e-5f), $"{name}: a part reaches past {p} by more than {gap}");
                Assert.True(parts.Any(part => Depth(part, p) > -gap), $"{name}: no part within {gap} of {p}");
            }
        }
    }

    // How far a point lies inside a part.
    private static float Depth(RigidShape part, Vector3 point)
    {
        var p = Vector3.Transform(point - part.Position, Quaternion.Conjugate(part.Rotation));
        if (part.Hull is not { } hull) return part.Radius - p.Length();
        float depth = float.PositiveInfinity;
        for (int f = 0; f < hull.FaceCount; f++)
        {
            var face = hull.Face(f, out var normal);
            depth = MathF.Min(depth, Vector3.Dot(normal, hull.Points[face[0]] - p));
        }
        return depth;
    }

    [Theory, MemberData(nameof(Names))]
    public void PartsHaveTheMassOfTheMesh(string name)
    {
        var solid = Shapes[name]();
        double mesh = 0, parts = 0;
        var (v, x) = (solid.Mesh.Vertices, solid.Mesh.Indices);
        for (int i = 0; i < x.Length; i += 3) mesh += Vector3.Dot(v[x[i]].Position, Vector3.Cross(v[x[i + 1]].Position, v[x[i + 2]].Position)) / 6.0;
        foreach (var part in solid.Collider(2)) parts += part.Density * (part.Hull?.Volume ?? 4 / 3.0 * Math.PI * Math.Pow(part.Radius, 3));
        Assert.InRange(parts / 2 / mesh, .9, name == "small sphere" ? 1.25 : name == "mug" ? 1.2 : 1.1);
    }

    [Fact]
    public void SectorKeepsTheCenterAndLeavesTheMissingSliceOpen()
    {
        var quarter = Outline.Sector(2, 360, 90);
        Assert.Equal((Vector2.Zero, new Vector2(2, 2)), quarter.Bounds);
        var slice = Solid.Extrude(Outline.Sector(1, 45, 270), .2f);
        foreach (var x in new[] { -.6f, -.03f, .03f, .6f })
        {
            Assert.Equal(x < 0, slice.Surface.Raycast(new(x, 0, 1), -Vector3.UnitZ, 2, out _));
            Assert.Equal(x < 0, slice.Collider().Any(p => Depth(p, new(x, 0, 0)) > 0));
        }
    }

    [Fact]
    public void LettersKeepTheirHoles()
    {
        var font = FontTests.Load("NotoSans-Regular.ttf");
        var solid = Solid.Text("Boil 8%&@g\nMantis", font, 1, .2f, centered: true);
        foreach (var level in solid.Details.Levels) Check(level, "text");
        // The bowl of an o is open.
        var o = Solid.Text("o", font, 1, .2f);
        var middle = (o.Mesh.Vertices.Aggregate(new Vector3(9), (m, v) => Vector3.Min(m, v.Position)) + o.Mesh.Vertices.Aggregate(new Vector3(-9), (m, v) => Vector3.Max(m, v.Position))) / 2;
        Assert.False(o.Surface.Raycast(middle + Vector3.UnitZ, -Vector3.UnitZ, 2, out _));
        Assert.DoesNotContain(o.Collider(), p => Depth(p, middle) > 0);
        Assert.True(o.Surface.Raycast(new(middle.X, middle.Y + 1, 0), -Vector3.UnitY, 2, out _));
        Assert.Throws<ArgumentException>(() => Solid.Text("  ", font, 1, .2f));
    }

    [Fact]
    public void CollidersOfManySizesAreValid()
    {
        var font = FontTests.Load("NotoSans-Regular.ttf");
        var bold = FontTests.Load("NotoSans-Bold.otf");
        var failed = new List<string>();
        void Try(string name, Func<Solid> make)
        {
            try { Assert.NotEmpty(make().Collider()); }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or KeyNotFoundException) { failed.Add($"{name}: {e.Message}"); }
        }
        foreach (float size in (float[])[.01f, .1f, .37f, 1, 3.3f, 20])
            foreach (int sides in (int[])[3, 5, 8, 12, 17, 24, 31, 32, 48, 100])
            {
                Try($"cylinder {size} {sides}", () => Solid.Cylinder(size, size * .7f, sides));
                Try($"disc {size} {sides}", () => Solid.Cylinder(size, size * .02f, sides));
                Try($"rod {size} {sides}", () => Solid.Cylinder(size * .02f, size, sides));
                Try($"cone {size} {sides}", () => Solid.Cone(size, size * .3f, size * 2, sides));
                Try($"spike {size} {sides}", () => Solid.Cone(size * .1f, size * 2, sides));
                Try($"torus {size} {sides}", () => Solid.Torus(size, size * .3f, sides, 13));
                Try($"tube {size} {sides}", () => Solid.Tube(Curve.Helix(size, size, 1.3f), size * .2f, size * .02f, sides));
                Try($"box {size} {sides}", () => Solid.RoundedBox(new(size, size * .4f, size * 1.7f), size * sides * .001f));
            }
        for (char c = '!'; c < 'ſ'; c++)
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c) || c == '\u00ad') continue;
            Try($"letter {c}", () => Solid.Text(c.ToString(), font, .7f, .1f));
            Try($"bold {c}", () => Solid.Text(c.ToString(), bold, 2, .3f));
        }
        Assert.True(failed.Count == 0, $"{failed.Count} failed: {string.Join("; ", failed.Take(40))}");
    }

    [Fact]
    public void FewerStepsAtADistance()
    {
        int[] counts = [.. Solid.Sphere(1).Details.Levels.Select(l => l.Mesh.IndexCount / 3)];
        Assert.Equal([960, 224, 48, 12], counts);
        Assert.Single(Solid.Box(Vector3.One).Details.Levels);
        Assert.Single(Solid.Stairs(3, 1, .2f, .3f).Details.Levels);
    }

    [Fact]
    public void APlaneFacesUpOverASlab()
    {
        var plane = Solid.Plane(4, 6, 4);
        Assert.False(plane.Closed);
        Assert.All(plane.Mesh.Vertices, v => Assert.Equal((0, Vector3.UnitY), (v.Position.Y, v.Normal)));
        Assert.True(plane.Surface.Raycast(new(1, 1, 1), -Vector3.UnitY, 2, out var hit) && hit.Normal == Vector3.UnitY);
        Assert.Equal(32, plane.Mesh.IndexCount / 3);
        var slab = Assert.Single(plane.Collider());
        Assert.Equal(.05f, slab.Hull!.Points.ToArray().Max(p => p.Y));
        Assert.Equal(-.05f, slab.Position.Y);
    }

    [Fact]
    public void ABallRollsDownAGutterAndStaysInIt()
    {
        // Steep enough to need every joint between two parts to be smooth.
        var path = Curve.Through([new(0, 2, 0), new(1.5f, 1.4f, -2.5f), new(-1, .9f, -5), new(0, .3f, -8)]).WithUp(Vector3.UnitY);
        var gutter = Solid.Sweep(Outline.Band(.2f, .25f, 170, 200, 12), path);
        ulong Run(List<float>? way)
        {
            var world = new RigidWorld();
            world.Add(RigidMotion.Static, gutter.Collider(), default);
            int ball = world.Add(RigidMotion.Dynamic, Solid.Sphere(.1f).Collider(), path.At(.3f).Position - path.At(.3f).Up * .08f);
            for (int i = 0; i < 600 && path.Nearest(world[ball].Position) < path.Length - .2f; i++)
            {
                world.Step();
                float at = path.Nearest(world[ball].Position);
                Assert.True((world[ball].Position - path.At(at).Position).Length() < .2f, $"The ball left the gutter at {at}, tick {i}.");
                way?.Add(at);
            }
            return world.Digest();
        }
        var way = new List<float>();
        ulong digest = Run(way);
        Assert.InRange(way.Count, 30, 400);
        for (int i = 1; i < way.Count; i++) Assert.True(way[i] >= way[i - 1] - .001f, $"The ball bounced back at {way[i]}.");
        Assert.Equal(digest, Run(null));
    }

    /// <summary>The browser check in tests/solids-smoke.cs builds the same shapes and must find the same digest.</summary>
    internal static string Digest(Solid solid)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var level in solid.Details.Levels)
        {
            hash.AppendData(MemoryMarshal.AsBytes(level.Mesh.Vertices.AsSpan()));
            hash.AppendData(MemoryMarshal.AsBytes(level.Mesh.Indices.AsSpan()));
            hash.AppendData(MemoryMarshal.AsBytes(level.Tangents.Span));
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    [Fact]
    public void ASculptedShapeKeepsItsSizeMaterialsAndHollows()
    {
        var mug = Shapes["mug"]();
        Assert.True(mug.Surface.Raycast(new(0, 2, 0), -Vector3.UnitY, 4, out var floor));
        Assert.Equal(-.35f, floor.Position.Y, .02f);
        Assert.DoesNotContain(mug.Collider(), p => Depth(p, new(0, .2f, 0)) > 0);
        var ball = Solid.Sculpted(Sculpture.Sphere(1).Paint(Sculpture.Below(0), 3), 40, m => m == 3 ? new(1, 0, 0, 1) : new(0, 0, 1, 1));
        foreach (var v in ball.Mesh.Vertices)
        {
            Assert.InRange(v.Position.Length(), .995f, 1.005f);
            if (MathF.Abs(v.Position.Y) > .1f) Assert.Equal(v.Position.Y < 0 ? new Vector4(1, 0, 0, 1) : new(0, 0, 1, 1), v.Color);
        }
        Assert.True(ball.Details.Levels[^1].Mesh.IndexCount * 20 < ball.Mesh.IndexCount);
        Assert.Throws<ArgumentException>(() => Solid.Sculpted(Sculpture.Everything));
        Assert.Throws<ArgumentException>(() => Solid.Sculpted(Sculpture.Sphere(1).Carve(Sculpture.Sphere(2))).Mesh);
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Sculpted(Sculpture.Sphere(1), 3));
    }

    [Fact]
    public void BadSizesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Outline.Sector(0, 0, 90));
        Assert.Throws<ArgumentOutOfRangeException>(() => Outline.Sector(1, float.NaN, 90));
        Assert.Throws<ArgumentOutOfRangeException>(() => Outline.Sector(1, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Outline.Sector(1, 0, 360));
        Assert.Throws<ArgumentOutOfRangeException>(() => Outline.Sector(1, 0, 200, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Sphere(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Sphere(float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Sphere(1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.RoundedBox(Vector3.One, .6f));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Capsule(1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Torus(1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Tube(Bend, .2f, .2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Sweep(Gutter, Loop, twist: .5f));
        Assert.Throws<ArgumentException>(() => Solid.Turned([new(-1, 0), new(1, 1)]));
        Assert.Throws<ArgumentException>(() => Outline.Polygon([new(0, 0), new(1, 1), new(2, 2)]));
        Assert.Throws<ArgumentException>(() => Solid.Extrude(Outline.Polygon([new(0, 0), new(2, 2), new(2, 0), new(0, 1.5f)]), 1).Mesh);
        Assert.Throws<ArgumentException>(() => Solid.Extrude(Outline.Circle(1).WithHole(Outline.Circle(.5f).Moved(3, 0)), 1).Mesh);
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Box(Vector3.One).Collider(0));
    }
}
