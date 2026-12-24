using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The creature and everything it can touch. One call to <see cref="Step"/> is one tick.</summary>
internal sealed class Jelly
{
    public const float Radius = .5f;
    // As firm as fruit jelly or as soft as syrup.
    private const float Firm = 10, Soft = 1.1f;

    public static readonly SoftDesign Body = SoftDesign.Ball(Radius, .17f), Marble = SoftDesign.Ball(.24f, .15f), Friend = SoftDesign.Ball(.34f, .17f);
    public static readonly Vector3 PressAt = new(11.8f, 0, 0), WheelAt = new(8, 11.45f, 0);
    public const float Shelf = 2.6f;
    public const float PressTop = 7.75f, PressLow = 5.9f, PressHalf = .3f;

    public readonly RigidWorld World = new();
    public readonly SoftWorld Bodies;
    public readonly int Me, Press, Wheel;
    public readonly int[] Marbles, Friends;
    public float Softness { get; private set; }
    public int Place { get; private set; }
    /// <summary>Whether the tube around it is so narrow that it can crawl up.</summary>
    public bool Tight { get; private set; }
    public bool Out { get; private set; }
    public bool Leapt { get; private set; }
    public int Held { get; private set; }
    private int _grounded, _way = 1;
    private int _tick;

    public Jelly()
    {
        Bodies = new(World);
        World.Add(RigidMotion.Static, [RigidShape.Triangles(Pipes.Collider())], default, friction: .8f);
        World.Add(RigidMotion.Static, [RigidShape.Cylinder(.05f, 1.3f)], Pipes.Plate, friction: .9f);
        World.Add(RigidMotion.Static, [RigidShape.Box(new(Shelf, .5f, 3))], Pipes.Plate - new Vector3(0, .55f, 0), friction: .9f);
        Press = World.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.55f, PressHalf, 1.2f))], PressAt with { Y = PressTop }, friction: .3f);
        Wheel = World.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.95f, .07f, .7f)), RigidShape.Box(new(.07f, .95f, .7f))], WheelAt, friction: .5f);
        Me = Bodies.Add(Body, new(.3f, -.9f, 0), null, new() { Firmness = Firm, Friction = .9f });
        Marbles = [.. Enumerable.Range(0, 9).Select(i => Bodies.Add(Marble, new(10.2f + i % 3 * .55f, -1 + i / 3 * .5f, (i % 2 - .5f) * .3f), null, new() { Firmness = 22, Friction = .4f }))];
        Friends = [.. new[] { -1.95f, 2 }.Select(x => Bodies.Add(Friend, Pipes.Plate + new Vector3(x, .28f, .1f), null, new() { Firmness = 6 }))];
    }

    public Vector3 Center => Bodies[Me].Center;

    public void Step(Vector2 stick, bool soften)
    {
        Leapt = false;
        var me = Bodies[Me];
        Place = Pipes.Nearest(me.Center, Place, 14);
        var here = Pipes.Places[Place];
        Out |= me.Max.Y < Pipes.Tap.Y + .1f && me.Center.X > 21;
        Tight = !Out && here.Radius < .66f;

        float before = Softness;
        // In a pipe it only gets firm enough to hold on.
        Softness = MathF.Max(Tight ? MathF.Min(Softness, .35f) : 0, MathF.Min(1, Softness + (soften ? .14f : -.12f)));
        if (before != Softness || _tick == 0)
        {
            float hard = 1 - Softness;
            // Friction goes first, so it slips before it gives in.
            Bodies.SetMaterial(Me, new() { Firmness = Soft + (Firm - Soft) * hard * hard, Friction = .02f + .88f * hard * hard, Damping = 3 + 2 * Softness });
        }

        bool ground = false;
        foreach (var c in Bodies.Contacts) ground |= c.Body == Me && c.Normal.Y > .35f || c.Soft && c.Other == Me && c.Normal.Y < -.35f;
        _grounded = ground ? 8 : Math.Max(0, _grounded - 1);

        // Letting go springs up from the ground, higher the longer it gathered itself.
        if (soften) Held++;
        else
        {
            if (Held > 5 && _grounded > 0 && !Tight)
            {
                float up = 3.6f + 2.4f * MathF.Min(1, Held / 32f);
                Bodies.ApplyImpulse(Me, new(stick.X * .6f * me.Mass, (up - me.Velocity.Y) * me.Mass, 0));
                (_grounded, Leapt) = (0, true);
            }
            Held = 0;
        }

        var pull = Vector3.Zero;
        float strength = MathF.Sqrt(stick.X * stick.X + stick.Y * stick.Y);
        if (Out) pull.X = 5 * (.9f * stick.X - me.Velocity.X);
        else if (Tight)
        {
            // In a pipe there are only two ways, and the stick picks the nearer one. At a right angle to the pipe it keeps going.
            if (strength > .2f)
            {
                float side = (stick.X * here.Along.X + stick.Y * here.Along.Y) / strength;
                if (side > .35f) _way = 1;
                else if (side < -.35f) _way = -1;
                float speed = 2.7f * _way * Softness, now = Dot(me.Velocity, here.Along);
                pull = Scale(here.Along, Math.Clamp(14 * (speed - now), -34, 34) * Softness);
                pull.Y += 9.81f * Softness * MathF.Abs(here.Along.Y);
            }
        }
        else if (strength > .1f)
        {
            float speed = (3.1f - .9f * Softness) * stick.X;
            pull.X = Math.Clamp(9 * (speed - me.Velocity.X), -1, 1) * (_grounded > 0 ? 13 : 6);
        }
        Bodies.Accelerate(Me, pull);

        MovePress();
        World.SetVelocity(Wheel, default, new(0, 0, -.9f));
        Bodies.Step();
        World.Step();
        _tick++;
    }

    /// <summary>Waits, falls, holds and rises again.</summary>
    private void MovePress()
    {
        float y = World[Press].Position.Y, to = (_tick % 200) switch { < 70 => PressTop, < 130 => PressLow, _ => PressTop };
        float speed = Math.Clamp((to - y) * 60, -2.4f, 1.6f);
        World.SetVelocity(Press, new(0, speed, 0));
    }
}
