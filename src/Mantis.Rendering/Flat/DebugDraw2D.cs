using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

// The 2D views draw into the canvas of the frame, so they follow its camera. A 3D scene has none and shows nothing.
public sealed partial class DebugDraw
{
    private readonly List<Touch2D> _touches = [];

    /// <summary>Where the 2D views draw. Game.DrawFrame sets it to the canvas of the scene.</summary>
    public Canvas2D? Canvas { get; set; }

    /// <summary>The colliders and contacts of a 2D world, on top of the scene's <see cref="Canvas2D"/>.</summary>
    public void World(World2D world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (Canvas is not { } canvas) return;
        canvas.World();
        if (Shows(DebugLayers.Colliders))
        {
            for (int id = 0; id < world.Count; id++)
            {
                if (!world.Contains(id) || !world[id].Enabled) continue;
                Draws(DebugLayers.Colliders);
                if (world.TilesOf(id) is not { } tiles) continue;
                var at = world[id].Position;
                foreach (var edge in tiles.Edges) canvas.Line(at + edge.A, at + edge.B, edge.Ledge ? Floor : Still, 1, 0);
            }
            for (int part = 0; part < world.PartCount; part++)
            {
                if (!world.Outline(part, out int id, out var points, out float radius)) continue;
                var body = world[id];
                var color = body.Trigger ? Quiet : body.Motion switch
                {
                    RigidMotion.Static => Still, RigidMotion.Kinematic => Moved, _ => body.Sleeping ? Asleep : Awake
                };
                Outline(canvas, points, radius, color);
                // A circle does not show its turn.
                if (points.Length == 1) canvas.Line(points[0], points[0] + body.Rotation.Apply(new(radius, 0)), color, 1, 0);
            }
        }
        if (!Shows(DebugLayers.Contacts)) return;
        for (int id = 0; id < world.Count; id++)
        {
            if (!world.Contains(id)) continue;
            world.Touching(id, _touches);
            foreach (var touch in _touches)
            {
                // Both bodies list it.
                if (touch.Other < id && world.Contains(touch.Other)) continue;
                Draws(DebugLayers.Contacts);
                canvas.Fill(touch.Point - new Vector2(1), new(2), Touch, 0);
                canvas.Line(touch.Point, touch.Point + touch.Normal * 6, Touch, 1, 0);
            }
        }
    }

    /// <summary>The box of a 2D character and its velocity.</summary>
    public void Collider(CharacterMotor2D motor)
    {
        ArgumentNullException.ThrowIfNull(motor);
        if (Canvas is not { } canvas || !Draws(DebugLayers.Colliders)) return;
        canvas.World();
        Vector2 half = new(motor.Width / 2, motor.Height / 2), center = motor.Center;
        Outline(canvas, [center - half, center + new Vector2(half.X, -half.Y), center + half, center + new Vector2(-half.X, half.Y)], 0, Character);
        if (motor.Velocity.LengthSquared() > 1) canvas.Line(center, center + motor.Velocity * .1f, Character, 1, 0);
    }

    private static void Outline(Canvas2D canvas, ReadOnlySpan<Vector2> points, float radius, Vector4 color)
    {
        if (radius > 0)
        {
            const int steps = 16;
            foreach (var point in points)
                for (int i = 0; i < steps; i++)
                    canvas.Line(point + Rotation2D.FromDegrees(i * 360f / steps).Apply(new(radius, 0)), point + Rotation2D.FromDegrees((i + 1) * 360f / steps).Apply(new(radius, 0)), color, 1, 0);
            if (points.Length == 2)
            {
                var side = points[1] - points[0];
                side = side.LengthSquared() > 0 ? new Vector2(-side.Y, side.X) / side.Length() * radius : default;
                canvas.Line(points[0] + side, points[1] + side, color, 1, 0);
                canvas.Line(points[0] - side, points[1] - side, color, 1, 0);
            }
            return;
        }
        for (int i = 0; i < points.Length; i++)
            if (points.Length > 2 || i == 0) canvas.Line(points[i], points[(i + 1) % points.Length], color, 1, 0);
    }
}
