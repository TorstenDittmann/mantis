using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

internal enum Finish { Marble, Clay, Bronze }

/// <summary>One convex part of a figure: its hull in the simulation and, once something draws it, its mesh.</summary>
internal sealed record Part(RigidShape Shape, Func<Mesh> Mesh, Finish Finish);

/// <summary>
/// The figures and fruit as sets of convex parts. Hulls use basic arithmetic only, so they are the same on every runtime.
/// </summary>
internal static class Shapes
{
    private const float Density = 2.4f;

    /// <summary>System.Numerics may fuse a multiplication with an addition where the processor can. These never do.</summary>
    public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Vector3 Unit(Vector3 v)
    {
        float length = MathF.Sqrt(Dot(v, v));
        return new(v.X / length, v.Y / length, v.Z / length);
    }

    private static Quaternion Unit(float x, float y, float z, float w)
    {
        float length = MathF.Sqrt(x * x + y * y + z * z + w * w);
        return new(x / length, y / length, z / length, w / length);
    }

    private static Vector3 Rotate(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.X, q.Y, q.Z);
        var t = Cross(u, v);
        t = new(2 * t.X, 2 * t.Y, 2 * t.Z);
        var s = Cross(u, t);
        return new(v.X + q.W * t.X + s.X, v.Y + q.W * t.Y + s.Y, v.Z + q.W * t.Z + s.Z);
    }

    /// <summary>The turn that takes +Y to a direction.</summary>
    private static Quaternion Toward(Vector3 to) => to.Y < -.9999f ? new(1, 0, 0, 0) : Unit(to.Z, 0, -to.X, 1 + to.Y);

    private static Part Of(Solid solid, Vector3 at, Quaternion? turn = null, Finish finish = Finish.Marble)
    {
        var shape = solid.Collider(Density).Single();
        var rotation = turn ?? Quaternion.Identity;
        var moved = Rotate(rotation, shape.Position);
        // Every solid here has an unturned hull, so its mesh only moves into the frame of the hull.
        return new(shape.At(at + moved, rotation), () => Moved(solid.Mesh, -shape.Position), finish);
    }

    /// <summary>
    /// A shape from the lathe that bulges outward everywhere. A hull has at most 64 corners, so it gets fewer sides than
    /// the mesh and is a little wider, which keeps the volume.
    /// </summary>
    private static Part Lathe(Vector2[] profile, int sides, int crease, Vector3 at, Finish finish = Finish.Marble)
    {
        var (corners, wider) = profile.Length switch { <= 2 => (32, 1.0032f), 3 => (20, 1.0083f), 4 => (16, 1.0131f), 5 => (12, 1.0234f), _ => (10, 1.034f) };
        var shape = Solid.Turned([.. profile.Select(p => new Vector2(p.X * wider, p.Y))], corners).Collider(Density).Single();
        return new(shape.At(at + shape.Position, shape.Rotation), () => Moved(Solid.Turned(profile, sides, crease).Mesh, -shape.Position), finish);
    }

    private static Mesh Moved(Mesh mesh, Vector3 by) =>
        new([.. mesh.Vertices.Select(v => v with { Position = v.Position + by })], mesh.Indices) { Surface = mesh.Surface };

    private static Part Egg(Vector3 radii, Vector3 at, Quaternion? turn = null, Finish finish = Finish.Marble) =>
        new(RigidShape.Convex(ConvexHull.Ellipsoid(radii), at, turn, Density), () => Shells.Egg(radii), finish);

    private static Part Limb(Vector3 from, Vector3 to, float start, float end, Finish finish = Finish.Marble)
    {
        var along = to - from;
        float length = MathF.Sqrt(Dot(along, along));
        return Of(Solid.Cone(start, end, length, 20), (from + to) / 2, Toward(Unit(along)), finish);
    }

    // Carve the fingers as part of the forearm mesh. They follow the same cuts and never become
    // separate simulated bodies. The guard grips the hilt, the bearer cups the lower sides of the globe.
    private static Part Forearm(Vector3 elbow, Vector3 wrist, float radius, bool globe = false)
    {
        var arm = Limb(elbow, wrist, radius, .045f);
        return arm with { Mesh = Carved };

        Mesh Carved()
        {
            var source = arm.Mesh();
            var vertices = new List<Vertex>(source.Vertices);
            var indices = new List<uint>(source.Indices);
            var local = Quaternion.Conjugate(arm.Shape.Rotation);
            var round = Solid.Sphere(1, 12, 8).Mesh;
            void Carve(Vector3 at, Vector3 radii, float roll = 0)
            {
                var rotation = local * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll);
                var center = Vector3.Transform(at - arm.Shape.Position, local);
                uint first = (uint)vertices.Count;
                foreach (var v in round.Vertices)
                {
                    var normal = Vector3.Normalize(Vector3.Transform(v.Normal / radii, rotation));
                    vertices.Add(v with { Position = center + Vector3.Transform(v.Position * radii, rotation), Normal = normal });
                }
                foreach (uint i in round.Indices) indices.Add(first + i);
            }
            int side = Math.Sign(wrist.X);
            if (globe)
            {
                Carve(new(.345f * side, 1.844f, 0), new(.036f, .072f, .061f), -.55f * side);
                for (int i = 0; i < 4; i++)
                    Carve(new(.379f * side, 1.907f, .042f - i * .028f), new(.015f, i == 3 ? .045f : .055f, .014f), -.32f * side);
                Carve(new(.318f * side, 1.852f, .068f), new(.024f, .05f, .025f), .32f * side);
            }
            else
            {
                float y = 1.139f + .048f * side;
                Carve(new(.045f * side, y, .36f), new(.04f, .054f, .044f));
                for (int i = 0; i < 4; i++)
                    Carve(new(.012f * side, y + .032f - i * .022f, .393f), new(.042f, .012f, .015f));
                Carve(new(.031f * side, y + .018f, .404f), new(.015f, .037f, .013f), -.65f * side);
            }
            return new([.. vertices], [.. indices]);
        }
    }

    private static Part Slab(float width, float height, float depth, float y = 0) =>
        Of(Solid.RoundedBox(new(width, height, depth), .02f, 2), new(0, y + height / 2, 0));

    /// <summary>A robed guard with both hands on a sword that stands before the feet.</summary>
    public static Part[] Guard() =>
    [
        Slab(.8f, .12f, .74f),
        Lathe([new(.29f, 0), new(.32f, .08f), new(.22f, .82f), new(.17f, .98f)], 28, 50, new(0, .12f, 0)),
        Lathe([new(.16f, 0), new(.25f, .3f), new(.235f, .42f), new(.09f, .53f)], 28, 60, new(0, 1.06f, 0)),
        Limb(new(0, 1.55f, 0), new(0, 1.68f, .01f), .075f, .065f),
        Egg(new(.12f, .15f, .135f), new(0, 1.78f, .02f)),
        // A helmet with a crest.
        Of(Solid.Cone(.155f, .05f, .15f, 24), new(0, 1.9f, 0)),
        Of(Solid.RoundedBox(new(.035f, .15f, .3f), .012f, 2), new(0, 1.96f, -.02f), Unit(-.1f, 0, 0, 1)),
        Egg(new(.115f, .1f, .115f), new(-.25f, 1.47f, 0)),
        Egg(new(.115f, .1f, .115f), new(.25f, 1.47f, 0)),
        Limb(new(-.28f, 1.46f, 0), new(-.27f, 1.17f, .13f), .08f, .065f),
        Limb(new(.28f, 1.46f, 0), new(.27f, 1.17f, .13f), .08f, .065f),
        Forearm(new(-.28f, 1.17f, .12f), new(-.03f, 1.12f, .36f), .066f),
        Forearm(new(.28f, 1.17f, .12f), new(.03f, 1.12f, .36f), .066f),
        // The sword.
        Of(Solid.Box(new(.09f, .88f, .028f)), new(0, .56f, .36f), finish: Finish.Bronze),
        Of(Solid.Box(new(.34f, .05f, .06f)), new(0, 1.02f, .36f), finish: Finish.Bronze),
        Of(Solid.Cylinder(.028f, .24f, 12), new(0, 1.16f, .36f), finish: Finish.Bronze),
        Of(Solid.Sphere(.045f, 16, 8), new(0, 1.3f, .36f), finish: Finish.Bronze)
    ];

    /// <summary>A striding figure that holds a globe above its head.</summary>
    public static Part[] Bearer() =>
    [
        Slab(.86f, .12f, .7f),
        Limb(new(-.2f, .1f, .12f), new(-.24f, .52f, .15f), .062f, .085f),
        Limb(new(-.24f, .5f, .15f), new(-.09f, .86f, -.02f), .085f, .115f),
        Limb(new(.24f, .1f, -.1f), new(.2f, .5f, .03f), .062f, .085f),
        Limb(new(.2f, .48f, .03f), new(.09f, .86f, -.02f), .085f, .115f),
        Lathe([new(.2f, 0), new(.21f, .05f), new(.17f, .24f)], 24, 50, new(0, .72f, -.02f)),
        Lathe([new(.15f, 0), new(.235f, .28f), new(.23f, .38f), new(.1f, .47f)], 28, 60, new(0, .94f, -.02f)),
        Limb(new(0, 1.36f, 0), new(0, 1.46f, .06f), .07f, .062f),
        Egg(new(.1f, .125f, .115f), new(0, 1.53f, .1f), Unit(.22f, 0, 0, 1)),
        Limb(new(-.22f, 1.32f, -.02f), new(-.42f, 1.52f, 0), .078f, .062f),
        Forearm(new(-.42f, 1.5f, 0), new(-.27f, 1.86f, 0), .063f, globe: true),
        Limb(new(.22f, 1.32f, -.02f), new(.42f, 1.52f, 0), .078f, .062f),
        Forearm(new(.42f, 1.5f, 0), new(.27f, 1.86f, 0), .063f, globe: true),
        Of(Solid.Sphere(.38f, 40, 20), new(0, 2.05f, -.02f), finish: Finish.Bronze)
    ];

    /// <summary>A cat that sits upright.</summary>
    public static Part[] Cat() =>
    [
        Slab(.72f, .12f, 1.02f),
        Egg(new(.29f, .3f, .34f), new(0, .42f, -.14f)),
        Egg(new(.215f, .47f, .22f), new(0, .8f, .06f), Unit(.13f, 0, 0, 1)),
        Limb(new(-.11f, .1f, .35f), new(-.12f, .82f, .16f), .058f, .09f),
        Limb(new(.11f, .1f, .35f), new(.12f, .82f, .16f), .058f, .09f),
        Egg(new(.075f, .05f, .11f), new(-.11f, .16f, .4f)),
        Egg(new(.075f, .05f, .11f), new(.11f, .16f, .4f)),
        Egg(new(.1f, .19f, .24f), new(-.25f, .32f, .02f)),
        Egg(new(.1f, .19f, .24f), new(.25f, .32f, .02f)),
        Limb(new(0, 1.1f, .1f), new(0, 1.34f, .16f), .15f, .125f),
        Egg(new(.19f, .175f, .19f), new(0, 1.42f, .18f)),
        Egg(new(.085f, .07f, .1f), new(0, 1.38f, .34f)),
        Limb(new(-.11f, 1.52f, .15f), new(-.15f, 1.76f, .14f), .075f, .006f),
        Limb(new(.11f, 1.52f, .15f), new(.15f, 1.76f, .14f), .075f, .006f),
        // The tail lies around the right side.
        Limb(new(.14f, .17f, -.42f), new(.32f, .17f, -.1f), .05f, .05f),
        Limb(new(.32f, .17f, -.12f), new(.3f, .17f, .3f), .05f, .035f)
    ];

    /// <summary>A tall jar with two handles.</summary>
    public static Part[] Jar() =>
    [
        Lathe([new(.2f, 0), new(.21f, .04f), new(.1f, .16f)], 28, 20, default, finish: Finish.Clay),
        Lathe([new(.09f, 0), new(.27f, .42f), new(.36f, .78f), new(.355f, .92f), new(.25f, 1.12f), new(.12f, 1.22f)], 32, 40, new(0, .14f, 0), finish: Finish.Clay),
        Of(Solid.Cone(.125f, .115f, .34f, 28), new(0, 1.49f, 0), finish: Finish.Clay),
        Lathe([new(.14f, 0), new(.19f, .04f), new(.19f, .08f)], 28, 20, new(0, 1.64f, 0), finish: Finish.Clay),
        Limb(new(-.11f, 1.6f, 0), new(-.33f, 1.52f, 0), .035f, .035f, Finish.Clay),
        Limb(new(-.32f, 1.54f, 0), new(-.31f, 1.1f, 0), .035f, .04f, Finish.Clay),
        Limb(new(.11f, 1.6f, 0), new(.33f, 1.52f, 0), .035f, .035f, Finish.Clay),
        Limb(new(.32f, 1.54f, 0), new(.31f, 1.1f, 0), .035f, .04f, Finish.Clay)
    ];

    public const float PillarHeight = 3.3f;

    public static Part[] Pillar()
    {
        const float shaft = 2.72f;
        return
        [
            Slab(.94f, .16f, .94f),
            Lathe([new(.42f, 0), new(.43f, .06f), new(.36f, .13f)], 32, 20, new(0, .16f, 0)),
            new(RigidShape.Cylinder(shaft / 2, .325f, new(0, .28f + shaft / 2, 0), density: Density), () => Shells.Fluted(.335f, shaft), Finish.Marble),
            Lathe([new(.33f, 0), new(.45f, .16f)], 32, 20, new(0, .28f + shaft, 0)),
            Slab(.98f, .14f, .98f, .44f + shaft)
        ];
    }

    public static Part[] Beam(float length) => [Of(Solid.RoundedBox(new(length, .46f, .86f), .03f, 2), default)];

    /// <summary>The flat gable on top of the gate.</summary>
    public static Part[] Gable(float width, float height)
    {
        float w = width / 2, h = height / 2;
        return [Of(Solid.Extrude(Outline.Polygon([new(-w, -h), new(w, -h), new(w, -h + .1f), new(0, h), new(-w, -h + .1f)]), .8f), default)];
    }
}
