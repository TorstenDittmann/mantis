using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.Math2D;

namespace Mantis.Core;

/// <summary>What the player wants in one tick.</summary>
/// <param name="Move">The speed to approach, in pixels per second, positive to the right.</param>
/// <param name="Jump">Whether the jump button went down in this tick.</param>
/// <param name="JumpHeld">Whether the jump button is down.</param>
/// <param name="Drop">Whether to fall through the ledge below.</param>
public readonly record struct Walk2D(float Move, bool Jump = false, bool JumpHeld = false, bool Drop = false);

/// <summary>Everything about a <see cref="CharacterMotor2D"/> that changes, for saves and replays.</summary>
public readonly record struct CharacterMotor2DState(Vector2 Feet, Vector2 Velocity, bool Grounded, int Ground, Vector2 Anchor, Vector2 AnchorBefore,
    Vector2 GroundNormal, int OnWall, bool Crushed, int SinceGround, int JumpAsked, bool Rising);

/// <summary>
/// A character for platform games: an upright box that walks over tiles and ramps, jumps through ledges and rides on moving
/// bodies of a <see cref="World2D"/>. Its position is at the middle of the feet. It never turns or bounces, and the values
/// below decide how it feels. Call <see cref="Step"/> once per tick after the world's own step.
/// </summary>
public sealed class CharacterMotor2D
{
    // Surfaces closer than this touch.
    private const float Touch = .01f;
    // Surfaces up to 45 degrees carry the character.
    private const float Walkable = .7f;
    private readonly Solids2D _solids = new();

    public CharacterMotor2D(Vector2 feet, float width, float height)
    {
        if (!Finite(feet)) throw new ArgumentOutOfRangeException(nameof(feet));
        if (!(width > 0) || !float.IsFinite(width)) throw new ArgumentOutOfRangeException(nameof(width));
        if (!(height > 0) || !float.IsFinite(height)) throw new ArgumentOutOfRangeException(nameof(height));
        (Feet, Width, Height) = (feet, width, height);
    }

    public Vector2 Feet { get; private set; }
    /// <summary>Pixels per second. On the ground it is relative to what carries the character.</summary>
    public Vector2 Velocity { get; private set; }
    public float Width { get; }
    public float Height { get; }
    public Vector2 Center => new(Feet.X, Feet.Y - .5f * Height);
    public bool Grounded { get; private set; }
    /// <summary>The body below the feet, or -1.</summary>
    public int Ground { get; private set; } = -1;
    /// <summary>The way up from the ground, (0, -1) on a flat floor.</summary>
    public Vector2 GroundNormal { get; private set; } = new(0, -1);
    /// <summary>-1 while moving against a wall on the left, 1 on the right, otherwise 0.</summary>
    public int OnWall { get; private set; }
    /// <summary>Whether a moving body leaves no room for the character.</summary>
    public bool Crushed { get; private set; }
    /// <summary>Whether the character left the ground by a jump in the latest step.</summary>
    public bool Jumped { get; private set; }
    /// <summary>The speed of the fall that ended in the latest step, otherwise 0.</summary>
    public float Landed { get; private set; }

    /// <summary>
    /// Where to draw the feet. On a ramp a corner of the box carries the character, so its middle hangs in the air. This puts
    /// it on the surface.
    /// </summary>
    public Vector2 DrawnFeet { get; private set; }

    /// <summary>Pixels per second squared toward the wanted speed on the ground.</summary>
    public float Acceleration { get; set; } = 900;
    public float AirAcceleration { get; set; } = 600;
    public float Gravity { get; set; } = 900;
    public float MaxFallSpeed { get; set; } = 320;
    /// <summary>A jump rises about JumpSpeed² / (2 · Gravity) pixels.</summary>
    public float JumpSpeed { get; set; } = 270;
    /// <summary>What remains of the speed upward when the player lets go of the button early. 1 makes every jump full height.</summary>
    public float JumpCut { get; set; } = .45f;
    /// <summary>Ticks after walking off an edge in which a jump still counts.</summary>
    public int CoyoteTicks { get; set; } = 6;
    /// <summary>Ticks before landing in which a jump is remembered.</summary>
    public int JumpBufferTicks { get; set; } = 6;
    /// <summary>Pixels to slip sideways around a corner that the head would just hit.</summary>
    public float CornerSlip { get; set; } = 4;
    /// <summary>Pixels per second squared that the character can give a dynamic body of any mass.</summary>
    public float Push { get; set; } = 600;
    /// <summary>What stops the character. Triggers never do.</summary>
    public RigidFilter Filter { get; set; } = new();

    private Vector2 _anchor, _anchorBefore;
    private int _sinceGround = 1000, _jumpAsked = 1000;
    private bool _rising;

    /// <summary>The state to continue from bit for bit.</summary>
    public CharacterMotor2DState State
    {
        get => new(Feet, Velocity, Grounded, Ground, _anchor, _anchorBefore, GroundNormal, OnWall, Crushed, _sinceGround, _jumpAsked, _rising);
        set
        {
            (Feet, Velocity, Grounded, Ground, _anchor, _anchorBefore, GroundNormal, OnWall, Crushed, _sinceGround, _jumpAsked, _rising) = value;
            DrawnFeet = Feet;
        }
    }

    /// <summary>Put the character somewhere, at rest.</summary>
    public void Place(Vector2 feet)
    {
        if (!Finite(feet)) throw new ArgumentOutOfRangeException(nameof(feet));
        (Feet, DrawnFeet, Velocity, Grounded, Ground, _sinceGround, _jumpAsked) = (feet, feet, default, false, -1, 1000, 1000);
    }

    /// <summary>Set the velocity, for a spring, a dash or a hit. One that points up leaves the ground.</summary>
    public void Launch(Vector2 velocity)
    {
        if (!Finite(velocity)) throw new ArgumentOutOfRangeException(nameof(velocity));
        Velocity = velocity;
        if (velocity.Y >= 0) return;
        (Grounded, Ground, _rising, _sinceGround) = (false, -1, false, 1000);
    }

    /// <summary>Advance one fixed tick.</summary>
    public void Step(World2D world, in Walk2D want, float seconds = Physics3D.TickSeconds)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(want.Move)) throw new ArgumentOutOfRangeException(nameof(want));
        (Jumped, Landed, OnWall, Crushed) = (false, 0, 0, false);

        // What the ground did since the last step.
        Vector2 carry = default;
        if (Ground >= 0 && world.Contains(Ground) && world[Ground].Enabled)
        {
            var ground = world[Ground];
            carry = ground.Position + ground.Rotation.Apply(_anchor) - _anchorBefore;
        }
        else if (Ground >= 0) (Grounded, Ground) = (false, -1);

        _sinceGround = Grounded ? 0 : Math.Min(_sinceGround + 1, 1000);
        _jumpAsked = want.Jump ? 0 : Math.Min(_jumpAsked + 1, 1000);

        float x = Approach(Velocity.X, want.Move, (Grounded ? Acceleration : AirAcceleration) * seconds), y = Velocity.Y;
        bool wasGrounded = Grounded;
        if (_jumpAsked <= JumpBufferTicks && _sinceGround <= CoyoteTicks)
        {
            // Take the speed of the platform along, except where it would make the jump lower.
            if (wasGrounded) x += carry.X / seconds;
            y = -JumpSpeed + (wasGrounded ? MathF.Min(0, carry.Y / seconds) : 0);
            (Jumped, _rising, Grounded, _jumpAsked, _sinceGround) = (true, true, false, 1000, 1000);
        }
        if (_rising && y >= 0) _rising = false;
        if (_rising && !want.JumpHeld && !Jumped)
        {
            y *= JumpCut;
            _rising = false;
        }
        y = MathF.Min(y + Gravity * seconds, MathF.Max(MaxFallSpeed, y));
        bool drop = want.Drop && Grounded;
        if (drop) y = MathF.Max(y, 1.5f / seconds);
        Velocity = new(x, y);

        var reach = new Vector2(MathF.Abs(carry.X) + MathF.Abs(x) * seconds, MathF.Abs(carry.Y) + (MathF.Abs(x) + MathF.Abs(y)) * seconds);
        float room = 2 + CornerSlip + .5f * Width;
        world.Gather(new(Feet.X - .5f * Width - reach.X - room, Feet.Y - Height - reach.Y - room),
            new(Feet.X + .5f * Width + reach.X + room, Feet.Y + reach.Y + room), Filter with { Triggers = false }, _solids);

        int carrier = Ground;
        if (carry != default)
        {
            Slide(new(0, carry.Y), carrier, false);
            Slide(new(carry.X, 0), carrier, false);
        }
        MakeRoom(world);

        // Sideways first, so a step off an edge still lands on the ramp below it.
        float across = x * seconds;
        if (Slide(new(across, 0), -1, drop) is { Body: >= 0 } wall)
        {
            OnWall = across > 0 ? 1 : -1;
            var body = world[wall.Body];
            if (body.Motion == RigidMotion.Dynamic)
            {
                float change = Math.Clamp(x - body.Velocity.X, -Push * seconds, Push * seconds);
                if (change * x > 0) world.ApplyImpulse(wall.Body, new(change * body.Mass, 0));
                if (body.Velocity.X * x > 0) x = x > 0 ? MathF.Min(x, body.Velocity.X) : MathF.Max(x, body.Velocity.X);
                else x = 0;
            }
            else x = 0;
        }

        bool stood = Grounded;
        (Grounded, Ground) = (false, -1);
        float down = y * seconds;
        var hit = Fall(ref down, drop);
        if (hit.Body >= 0 && y > 0)
        {
            Stand(world, hit);
            if (!stood) Landed = y;
            y = 0;
        }
        else if (hit.Body >= 0)
        {
            if (Slip(down)) (Grounded, Ground) = (false, -1);
            else (y, _rising) = (0, false);
        }
        else if (stood && !Jumped && !drop && y >= 0)
        {
            // Stay on the way down a ramp and over its end.
            var snap = Sweep(new(0, MathF.Abs(across) + 1), -1, false);
            if (snap.Body >= 0 && -snap.Normal.Y >= Walkable)
            {
                Feet += new Vector2(0, snap.Fraction * (MathF.Abs(across) + 1));
                Stand(world, snap);
                y = 0;
            }
            else
            {
                x += carry.X / seconds;
                y += MathF.Min(0, carry.Y / seconds);
            }
        }
        Velocity = new(x, y);
        DrawnFeet = Feet + new Vector2(0, Grounded ? Hang() : 0);
    }

    private static float Approach(float value, float target, float change) =>
        value < target ? MathF.Min(value + change, target) : MathF.Max(value - change, target);

    private void Stand(World2D world, in Hit hit)
    {
        (Grounded, Ground, GroundNormal) = (true, hit.Body, hit.Normal);
        var body = world[hit.Body];
        _anchor = body.Rotation.Undo(Feet - body.Position);
        // The same sum as in the next step, so a body that rests does not carry a rounding error.
        _anchorBefore = body.Position + body.Rotation.Apply(_anchor);
    }

    private readonly record struct Hit(int Body, float Fraction, Vector2 Normal);

    // Move and follow walkable slopes. The result is the wall that stopped it.
    private Hit Slide(Vector2 way, int except, bool drop)
    {
        for (int i = 0; i < 4 && way != default; i++)
        {
            var hit = Sweep(way, except, drop);
            Feet += Scale(way, hit.Fraction);
            if (hit.Body < 0) return hit;
            if (way.X == 0 || -hit.Normal.Y < Walkable) return hit;
            float left = way.X * (1 - hit.Fraction);
            way = new(left, -left * hit.Normal.X / hit.Normal.Y);
        }
        return new(-1, 1, default);
    }

    // Move up or down. Steep surfaces lead aside. A result stands for a floor or a ceiling, with the rest of the way.
    private Hit Fall(ref float down, bool drop)
    {
        var way = new Vector2(0, down);
        for (int i = 0; i < 4; i++)
        {
            var hit = Sweep(way, -1, drop);
            Feet += Scale(way, hit.Fraction);
            down = way.Y * (1 - hit.Fraction);
            if (hit.Body < 0 || MathF.Abs(hit.Normal.Y) >= Walkable) return hit;
            var along = new Vector2(-hit.Normal.Y, hit.Normal.X);
            way = Scale(along, Dot(along, new(0, down)));
            if (MathF.Abs(way.Y) < 1e-4f) break;
        }
        return new(-1, 1, default);
    }

    // The head met a corner: go around it if a few pixels are enough.
    private bool Slip(float up)
    {
        var start = Feet;
        for (int step = 1; step <= CornerSlip; step++)
            for (int side = -1; side <= 1; side += 2)
            {
                // Not against the way the character moves.
                if (Velocity.X * side < 0) continue;
                Feet = start;
                if (Sweep(new(side * step, 0), -1, false).Body >= 0) continue;
                Feet = start + new Vector2(side * step, 0);
                if (Sweep(new(0, up), -1, false).Body >= 0) continue;
                Feet += new Vector2(0, up);
                return true;
            }
        Feet = start;
        return false;
    }

    // Leave bodies that moved into the character.
    private void MakeRoom(World2D world)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            bool free = true;
            foreach (ref readonly var solid in CollectionsMarshal.AsSpan(_solids.Solids))
            {
                float depth = Depth(solid, out var normal);
                if (solid.Ledge || depth <= Touch) continue;
                free = false;
                var way = Scale(normal, depth);
                var hit = Sweep(way, solid.Body, false);
                Feet += Scale(way, hit.Fraction);
                if (hit.Body >= 0 && depth * (1 - hit.Fraction) > 1) Crushed = true;
            }
            if (free) return;
        }
    }

    // How far the box reaches into a piece, and the shortest way out.
    private float Depth(in Solids2D.Solid solid, out Vector2 normal)
    {
        float least = float.PositiveInfinity;
        normal = default;
        var center = Center;
        var points = _solids.PointsOf(solid);
        var faces = _solids.NormalsOf(solid);
        for (int i = 0; i < 2 + faces.Length; i++)
        {
            var axis = i == 0 ? new Vector2(1, 0) : i == 1 ? new(0, 1) : faces[i - 2];
            var (low, high) = Along(points, solid.Radius, axis);
            float at = Dot(center, axis), half = .5f * (Width * MathF.Abs(axis.X) + Height * MathF.Abs(axis.Y));
            float ahead = high - (at - half), behind = at + half - low;
            if (ahead < least) (least, normal) = (ahead, axis);
            if (behind < least) (least, normal) = (behind, -axis);
            if (least <= 0) return least;
        }
        return least;
    }

    private static (float Low, float High) Along(ReadOnlySpan<Vector2> points, float radius, Vector2 axis)
    {
        float low = float.PositiveInfinity, high = float.NegativeInfinity;
        foreach (var p in points)
        {
            float at = Dot(p, axis);
            low = MathF.Min(low, at);
            high = MathF.Max(high, at);
        }
        return (low - radius, high + radius);
    }

    private static readonly Vector2[] RoundAxes = [.. Enumerable.Range(1, 7).Where(i => i != 4).Select(i => Rotation2D.FromDegrees(i * 22.5f).Apply(new(1, 0)))];

    // The first piece that the box meets on a straight way. Pieces that it already overlaps do not hold it.
    private Hit Sweep(Vector2 way, int except, bool drop)
    {
        var first = new Hit(-1, 1, default);
        float length = Length(way);
        if (length == 0) return first;
        var center = Center;
        Vector2 half = new(.5f * Width, .5f * Height);
        foreach (ref readonly var solid in CollectionsMarshal.AsSpan(_solids.Solids))
        {
            if (solid.Body == except || solid.Ledge && drop) continue;
            var points = _solids.PointsOf(solid);
            var faces = _solids.NormalsOf(solid);
            float enter = float.NegativeInfinity, leave = float.PositiveInfinity;
            Vector2 normal = default;
            bool apart = false;
            int axes = 2 + faces.Length + (solid.Radius > 0 ? RoundAxes.Length : 0);
            for (int i = 0; i < axes && !apart; i++)
            {
                var axis = i == 0 ? new Vector2(1, 0) : i == 1 ? new(0, 1) : i < 2 + faces.Length ? faces[i - 2] : RoundAxes[i - 2 - faces.Length];
                var (low, high) = Along(points, solid.Radius, axis);
                float at = Dot(center, axis), extent = half.X * MathF.Abs(axis.X) + half.Y * MathF.Abs(axis.Y), speed = Dot(way, axis);
                if (MathF.Abs(speed) < 1e-6f * length) speed = 0;
                float above = at - extent - high, below = low - at - extent;
                if (above >= -Touch || below >= -Touch)
                {
                    bool over = above >= below;
                    float gap = MathF.Max(0, over ? above : below), closing = over ? -speed : speed;
                    if (closing <= 0) apart = true;
                    else
                    {
                        float t = gap / closing;
                        var face = over ? axis : -axis;
                        // At the foot of a ramp its side and its slope are equally near. The slope wins.
                        if (t > enter + Touch / length || t > enter - Touch / length && face.Y < normal.Y) normal = face;
                        enter = MathF.Max(enter, t);
                        leave = MathF.Min(leave, (gap + high - low + 2 * extent) / closing);
                    }
                }
                else if (speed != 0) leave = MathF.Min(leave, (speed > 0 ? high - at + extent : at + extent - low) / MathF.Abs(speed));
            }
            // A corner that is only grazed does not count.
            if (apart || enter < 0 || enter >= first.Fraction || (leave - enter) * length <= 2 * Touch) continue;
            if (solid.Ledge && (Dot(normal, faces[0]) < .5f || Dot(center - points[0], faces[0]) - half.X * MathF.Abs(faces[0].X) - half.Y * MathF.Abs(faces[0].Y) < -Touch)) continue;
            first = new(solid.Body, enter, normal);
        }
        return first;
    }

    // How far the middle of the feet hangs above a ramp.
    private float Hang()
    {
        float reach = .5f * Width + 1, nearest = reach;
        bool ramp = MathF.Abs(GroundNormal.X) > 1e-3f, slanted = false;
        foreach (ref readonly var solid in CollectionsMarshal.AsSpan(_solids.Solids))
        {
            var points = _solids.PointsOf(solid);
            var faces = _solids.NormalsOf(solid);
            for (int i = 0; i < faces.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                if (faces[i].Y > -.1f || Feet.X < MathF.Min(a.X, b.X) || Feet.X > MathF.Max(a.X, b.X)) continue;
                float gap = a.Y + (Feet.X - a.X) * (b.Y - a.Y) / (b.X - a.X) - Feet.Y;
                if (gap < -Touch || gap >= nearest) continue;
                (nearest, slanted) = (MathF.Max(0, gap), MathF.Abs(faces[i].X) > 1e-3f);
            }
        }
        return nearest < reach && (ramp || slanted) ? nearest : 0;
    }
}
