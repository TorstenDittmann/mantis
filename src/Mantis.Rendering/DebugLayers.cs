using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>The ready-made views of <see cref="DebugDraw"/>.</summary>
[Flags]
public enum DebugLayers
{
    None = 0,
    /// <summary>Collision shapes: rigid bodies, boxes, ramps and characters.</summary>
    Colliders = 1,
    /// <summary>Where rigid bodies touch, with the direction they push.</summary>
    Contacts = 2,
    /// <summary>Hinges, springs, ropes, wheels and every other joint. Broken ones are red.</summary>
    Joints = 4,
    /// <summary>The walkable surfaces of navigation meshes.</summary>
    NavMesh = 8,
    /// <summary>Navigation routes and the agents of crowds.</summary>
    Routes = 16,
    /// <summary>The cone and the line of every sight check in the tick.</summary>
    Sight = 32,
    /// <summary>Playing sounds, the listener, and every hearing check in the tick.</summary>
    Sounds = 64,
    /// <summary>Point lights and spotlights with their range.</summary>
    Lights = 128,
    /// <summary>Only what the game draws itself, which every other choice shows too.</summary>
    Shapes = 256,
    All = 511
}

public sealed partial class DebugDraw : IPerceptionObserver
{
    private static readonly string[] Names =
        ["colliders", "contacts", "joints", "navmesh", "routes", "sight", "sounds", "lights", "shapes"];
    private static readonly Vector4 Still = new(.45f, .7f, 1, 1), Moved = new(.8f, .5f, 1, 1), Area = new(1, .6f, .15f, 1), Awake = new(.35f, 1, .4f, 1),
        Asleep = new(.55f, .65f, .35f, 1), Character = new(1, .85f, .25f, 1), Touch = new(1, .9f, .2f, 1), Link = new(1, .55f, .9f, 1),
        Broken = new(1, .2f, .15f, 1), Floor = new(.2f, .75f, .7f, .7f), Route = new(.2f, .95f, 1, 1), Short = new(1, .6f, .15f, 1),
        Quiet = new(.65f, .65f, .7f, .8f), Seen = new(.35f, 1, .4f, 1), Sound = new(1, .6f, .85f, 1);

    // What each view found in this frame, so a capture can say that a game has no colliders to show.
    private readonly Dictionary<DebugLayers, int> _found = [];

    /// <summary>Command-line names of the views.</summary>
    public static IReadOnlyList<string> LayerNames => Names;

    /// <summary>Read names such as colliders,routes, or all.</summary>
    public static DebugLayers ParseLayers(string names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var layers = DebugLayers.None;
        foreach (string name in names.Split(',', StringSplitOptions.TrimEntries))
        {
            int index = Array.IndexOf(Names, name);
            layers |= name == "all" ? DebugLayers.All : index >= 0 ? (DebugLayers)(1 << index)
                : throw new ArgumentException($"Unknown debug view '{name}'. Expected all, {string.Join(", ", Names)}.");
        }
        return layers;
    }

    /// <summary>Whether any of these views is wanted.</summary>
    public bool Shows(DebugLayers layers) => (Layers & layers) != 0;

    /// <summary>
    /// The wanted views with the number of things each drew in the last frame: bodies and boxes, contacts, joints,
    /// surfaces, routes, sight checks, sounds or lights.
    /// </summary>
    public IEnumerable<(string Name, int Count)> Found
    {
        get
        {
            for (int i = 0; i < Names.Length - 1; i++)
                if (Shows((DebugLayers)(1 << i)))
                    yield return (Names[i], _found.GetValueOrDefault((DebugLayers)(1 << i)) + (i == 5 ? _looks : i == 6 ? _listens : 0));
        }
    }

    // Each draws nothing unless its view is wanted, so a game's DrawDebug can call them all.
    private bool Draws(DebugLayers layer, int count = 1)
    {
        if (!Shows(layer)) return false;
        _found[layer] = _found.GetValueOrDefault(layer) + count;
        return true;
    }

    /// <summary>The colliders, contacts and joints of a rigid-body world. Terrain is left out.</summary>
    public void World(RigidWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (Shows(DebugLayers.Colliders))
            for (int id = 0; id < world.Count; id++)
                if (world.Contains(id) && world[id] is { Enabled: true } body && world.ShapeCount(id) is > 0 and var shapes && Draws(DebugLayers.Colliders))
                {
                    var color = body.Trigger ? Area : body.Motion switch
                    {
                        RigidMotion.Static => Still, RigidMotion.Kinematic => Moved, _ => body.Sleeping ? Asleep : Awake
                    };
                    for (int i = 0; i < shapes; i++) Shape(world.Shape(id, i), body.Position, body.Orientation, color);
                }
        if (Shows(DebugLayers.Contacts))
            for (int i = 0; i < world.ContactCount; i++)
            {
                var contact = world.Contact(i);
                // Disabled and removed bodies can still be listed until the next tick.
                if (!world.Contains(contact.BodyA) || !world.Contains(contact.BodyB)) continue;
                Draws(DebugLayers.Contacts);
                Point(contact.Point, Touch);
                Arrow(contact.Point, contact.Point + contact.Normal * .3f, Touch);
            }
        if (Shows(DebugLayers.Joints))
            for (int id = 0; id < world.JointCount; id++)
            {
                if (!world.HasJoint(id)) continue;
                Draws(DebugLayers.Joints);
                var joint = world.Joint(id);
                var color = joint.Broken ? Broken : Link;
                Point(joint.AnchorA, color);
                Point(joint.AnchorB, color);
                Line(joint.AnchorA, joint.AnchorB, color);
                if (joint.Broken) continue;
                Line(world[joint.BodyA].CenterOfMass, joint.AnchorA, color with { W = .5f });
                Line(world[joint.BodyB].CenterOfMass, joint.AnchorB, color with { W = .5f });
                if (joint.Kind is RigidJointKind.Hinge or RigidJointKind.Wheel or RigidJointKind.Slider)
                    Line(joint.AnchorA - joint.Axis * .25f, joint.AnchorA + joint.Axis * .25f, Touch);
            }
    }

    private void Shape(in RigidShape shape, Vector3 origin, Quaternion turn, Vector4 color)
    {
        var center = origin + Vector3.Transform(shape.Position, turn);
        var rotation = turn * shape.Rotation;
        switch (shape.Kind)
        {
            case RigidShapeKind.Sphere:
                // The circles turn with the ball, so its spin shows.
                foreach (var axis in (ReadOnlySpan<Vector3>)[Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ])
                    Circle(center, Vector3.Transform(axis, turn), shape.Radius, color);
                break;
            case RigidShapeKind.Capsule:
                var half = Vector3.Transform(Vector3.UnitY * shape.HalfLength, rotation);
                Capsule(center - half, center + half, shape.Radius, color);
                break;
            case RigidShapeKind.Hull:
                var hull = shape.Hull!;
                foreach (var (a, b, _, _) in hull.Edges) Edge(hull.Vertices[a], hull.Vertices[b]);
                break;
            case RigidShapeKind.Mesh:
                var mesh = shape.Mesh!;
                for (int triangle = 0; triangle < mesh.Normals.Length; triangle++)
                    for (int e = 0; e < 3; e++)
                        // Two triangles share an edge. The one with the higher number leaves it to the other.
                        if (mesh.Across(triangle, e) is var other && (other < 0 || other > triangle))
                            Edge(mesh.Vertices[mesh.Corners[3 * triangle + e]], mesh.Vertices[mesh.Corners[3 * triangle + (e + 1) % 3]]);
                break;
        }
        void Edge(Vector3 a, Vector3 b) =>
            Line(center + Vector3.Transform(a, rotation), center + Vector3.Transform(b, rotation), color);
    }

    /// <summary>A solid box that stands still.</summary>
    public void Collider(PhysicsBox box)
    {
        if (Draws(DebugLayers.Colliders)) Box(box.Min, box.Max, Still);
    }

    /// <summary>A solid box that moves, such as a lift.</summary>
    public void Collider(MovingBox box)
    {
        if (Draws(DebugLayers.Colliders)) Box(box.Bounds.Min, box.Bounds.Max, Moved);
    }

    /// <summary>A loose box: its own edges, and faintly the envelope that collides when it is turned.</summary>
    public void Collider(in PhysicsBody body)
    {
        if (!Draws(DebugLayers.Colliders)) return;
        var color = body.Sleeping ? Asleep : Awake;
        // A default body has no rotation yet.
        OrientedBox(body.Center, body.HalfSize, body.Orientation == default ? Quaternion.Identity : body.Orientation, color);
        var envelope = body.CollisionHalfSize;
        if (Vector3.DistanceSquared(envelope, body.HalfSize) > 1e-6f)
            Box(body.Center - envelope, body.Center + envelope, color with { W = .35f });
    }

    /// <summary>The box of a character, with an arrow for its velocity.</summary>
    public void Collider(CharacterMotor motor)
    {
        ArgumentNullException.ThrowIfNull(motor);
        if (!Draws(DebugLayers.Colliders)) return;
        var center = motor.Feet + Vector3.UnitY * motor.HalfSize.Y;
        Box(center - motor.HalfSize, center + motor.HalfSize, Character);
        if (motor.Velocity.LengthSquared() > .01f) Arrow(center, center + motor.Velocity * .25f, Character);
    }

    /// <summary>A walkable slope.</summary>
    public void Collider(WalkRamp ramp)
    {
        if (!Draws(DebugLayers.Colliders)) return;
        Quad(At(ramp.Min.X, ramp.Min.Y), At(ramp.Max.X, ramp.Min.Y), At(ramp.Max.X, ramp.Max.Y), At(ramp.Min.X, ramp.Max.Y), Still);
        Vector3 At(float x, float z) =>
            new(x, ramp.BaseHeight + (x - ramp.Min.X) * ramp.Gradient.X + (z - ramp.Min.Y) * ramp.Gradient.Y, z);
    }

    /// <summary>The walkable surfaces of a mesh, as it was last built.</summary>
    public void Surfaces(NavMesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (!Shows(DebugLayers.NavMesh)) return;
        var lift = Vector3.UnitY * .02f;
        foreach (var (a, b, c, d) in mesh.BuiltCells())
        {
            Draws(DebugLayers.NavMesh);
            Quad(a + lift, b + lift, c + lift, d + lift, Floor);
        }
    }

    /// <summary>A planned route. One that does not reach its goal is orange.</summary>
    public void Way(NavPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (Draws(DebugLayers.Routes)) Way(path, .05f);
    }

    // The last piece of a level route would lie in the floor.
    private void Way(NavPath path, float lift) =>
        Path([.. path.Points.Select(p => p + Vector3.UnitY * lift)], path.Complete ? Route : Short);

    /// <summary>The agents of a crowd with their size, speed and route.</summary>
    public void Crowd(NavCrowd crowd)
    {
        ArgumentNullException.ThrowIfNull(crowd);
        if (!Shows(DebugLayers.Routes)) return;
        for (int id = 0; id < crowd.Capacity; id++)
        {
            if (!crowd.Contains(id)) continue;
            Draws(DebugLayers.Routes);
            var agent = crowd[id];
            var at = agent.Position + Vector3.UnitY * .05f;
            Circle(at, Vector3.UnitY, crowd.Radius(id), Character);
            if (agent.Velocity.LengthSquared() > .01f) Arrow(at, at + agent.Velocity * .5f, Character);
            if (agent.Path is { } path) Way(path, .05f);
        }
    }

    /// <summary>A sound that something could hear, with the distance it carries in the open.</summary>
    public void Heard(Noise noise)
    {
        if (Draws(DebugLayers.Sounds)) Ring(noise);
    }

    /// <summary>A playing sound with its name.</summary>
    public void Source(Vector3 at, string name)
    {
        if (!Draws(DebugLayers.Sounds)) return;
        Point(at, Sound, 12);
        Text(at, name, Sound);
    }

    /// <summary>The point lights and spotlights of a scene.</summary>
    public void Lights(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!Shows(DebugLayers.Lights) || !scene.Lighting.HasValue) return;
        foreach (var light in scene.LocalLights)
        {
            float peak = MathF.Max(light.Intensity.X, MathF.Max(light.Intensity.Y, light.Intensity.Z));
            if (!(peak > 0)) continue;
            Draws(DebugLayers.Lights);
            var color = new Vector4(light.Intensity / peak, 1);
            Point(light.Position, color, 12);
            if (light.IsSpot) Cone(light.Position, light.Direction, light.OuterAngle, light.Range, color with { W = .6f });
            else Sphere(light.Position, light.Range, color with { W = .4f });
        }
    }

    // ---- Checks of Perception, which a game makes during its tick.

    // Checks since the current tick began, because their shapes belong to it.
    private int _looks, _listens;

    void IPerceptionObserver.Looked(Vector3 eye, Vector3 forward, SightCone cone, Vector3 target, in Sighting sighting)
    {
        if (!Shows(DebugLayers.Sight)) return;
        _looks++;
        Cone(eye, forward, cone.HalfAngle, cone.Range, (sighting.Seen ? Seen : Quiet) with { W = .7f });
        if (sighting.Seen) Line(eye, target, Seen);
        else if (sighting.Result == SightResult.Occluded)
        {
            Line(eye, sighting.Point, Broken);
            Point(sighting.Point, Broken);
            Line(sighting.Point, target, Broken with { W = .35f });
        }
    }

    void IPerceptionObserver.Listened(Vector3 ear, Noise noise, in Hearing hearing)
    {
        if (!Shows(DebugLayers.Sounds)) return;
        _listens++;
        Ring(noise);
        Line(noise.Position, ear, hearing.Heard ? Seen : Quiet);
    }

    private void Ring(Noise noise)
    {
        Point(noise.Position, Sound, 12);
        if (noise.Radius > 0) Circle(noise.Position, Vector3.UnitY, noise.Radius, Sound);
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color)
    {
        Line(a, b, color);
        Line(b, c, color);
        Line(c, d, color);
        Line(d, a, color);
    }
}
