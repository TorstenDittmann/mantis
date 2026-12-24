using System.Numerics;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>The player on one tick. Heading 0 looks north and grows to the right.</summary>
public readonly record struct Pose(Vector3 Position, float Heading, float Speed, float Lean, float Steer, float Pitch, float Stride, float Rolled, float Seat)
{
    public static Pose Lerp(in Pose a, in Pose b, float t) => new(Vector3.Lerp(a.Position, b.Position, t), a.Heading + Stance.Wrap(b.Heading - a.Heading) * t,
        float.Lerp(a.Speed, b.Speed, t), float.Lerp(a.Lean, b.Lean, t), float.Lerp(a.Steer, b.Steer, t), float.Lerp(a.Pitch, b.Pitch, t),
        float.Lerp(a.Stride, b.Stride, t), float.Lerp(a.Rolled, b.Rolled, t), float.Lerp(a.Seat, b.Seat, t));
    public Vector3 Forward => new(Sin(Heading), 0, -Cos(Heading));
}

/// <summary>The one person that is played: on foot at first, then on a scooter. Left alone, they find their own way to the view.</summary>
public sealed class Rider
{
    private const float Dt = 1f / 60, WalkSpeed = 1.55f, RunSpeed = 3.6f, TopSpeed = 20;
    public static readonly Vector3 Start = new(.7f, Town.KerbHeight, 63), Parked = new(Town.Street / 2 + .55f, Town.KerbHeight, -23.5f);

    /// <summary>The way over the town. On foot to the scooter, then between the lanes of the avenue to the water, up the ramp and over the bridge.</summary>
    private static readonly Vector2[] OnFoot = [new(-.8f, 50), new(1.6f, 36), new(-1.2f, 23), new(-4.7f, 12.8f), new(-7, 10.5f), new(-8, 8.3f), new(7.6f, -8.2f), new(8.9f, -14), new(8.6f, -23.2f)];
    private static readonly Vector2[] Riding =
    [
        new(6.6f, -30), new(3.3f, -44), new(3.2f, -70), new(3.2f, -146), new(3.9f, -153), new(6.4f, -157), new(11, -158.4f), new(20, -158.4f), new(44, -158.4f), new(56, -160.5f), new(63.5f, -164),
        new(Town.RampX, -172), new(Town.RampX, -300), new(Town.RampX + .5f, -330), new(75.3f, -392), new(75.3f, -500), new(72, -535), new(67.5f, -565), new(Town.Lookout.X, Town.Lookout.Z),
    ];

    private int _next;
    private Pose _before, _now;
    private float _swerve;
    public bool Mounted { get; private set; }
    public bool Done { get; private set; }
    public Pose Now => _now;
    /// <summary>Whether they stand at a light.</summary>
    public bool Waits { get; private set; }
    public float SinceMount { get; private set; }

    public Rider() => _before = _now = new(Start, 0, 0, 0, 0, 0, 0, 0, 0);

    public Pose At(float blend) => Pose.Lerp(_before, _now, blend);
    public Vector3 Velocity => (_now.Position - _before.Position) * 60;
    public bool NearScooter => !Mounted && Vector2.Distance(new(_now.Position.X, _now.Position.Z), new(Parked.X, Parked.Z)) < 1.7f;

    /// <summary>How far along the trip, from 0 to 1. It moves the evening on.</summary>
    public float Progress
    {
        get
        {
            var p = _now.Position;
            if (p.Y > 5 || p.Z < Town.Quay) return .52f + .48f * Math.Clamp((Town.RampFoot - p.Z) / (Town.RampFoot - Town.Lookout.Z), 0, 1);
            return Math.Clamp(.3f * (Start.Z - p.Z) / (Start.Z - Parked.Z), 0, .3f) + Math.Clamp(.14f * (Parked.Z - p.Z) / 130, 0, .14f) + Math.Clamp(.08f * p.X / Town.RampX, 0, .08f) * (p.Z < -140 ? 1 : 0);
        }
    }

    public void Mount()
    {
        Mounted = true;
        SinceMount = 0;
        _next = 0;
        _now = _now with { Position = Parked, Heading = 0, Speed = 0 };
        _before = _now;
    }

    /// <param name="move">X to the right and Y forward, both from -1 to 1. Null leaves the way to the rider.</param>
    public void Step(Vector2? move, float yaw, bool sprint, Life life)
    {
        var velocity = Velocity;
        _before = _now;
        Waits = false;
        if (Mounted) SinceMount += Dt;
        if (Done) move = Vector2.Zero;
        if (Mounted) Ride(move, life);
        else Walk(move, yaw, sprint, life, new(velocity.X, velocity.Z));
    }

    private static Vector3 Clear(Vector3 to, float radius, Life life, out bool hit)
    {
        hit = false;
        for (int i = 0; i < life.Cars.Length; i++)
        {
            var car = life.CarNow(i);
            var apart = to - car.Position;
            if (Abs(apart.Y) > 3 || apart.LengthSquared() > 64) continue;
            Vector3 ahead = Vector3.Normalize(car.Forward with { Y = 0 }), side = new(-ahead.Z, 0, ahead.X);
            var driver = Life.Makes[life.Cars[i].Make].Driver;
            float along = Vector3.Dot(apart, ahead), across = Vector3.Dot(apart, side);
            var off = (apart - ahead * Math.Clamp(along, -driver.Length / 2, driver.Length / 2) - side * Math.Clamp(across, -driver.Width / 2, driver.Width / 2)) with { Y = 0 };
            float distance = off.Length();
            if (distance >= radius) continue;
            hit = true;
            to += distance > 1e-3f ? off * ((radius - distance) / distance) : side * (Sign(across) * .1f);
        }
        return to;
    }

    private void Walk(Vector2? move, float yaw, bool sprint, Life life, Vector2 velocity)
    {
        var p = _now.Position;
        Vector2 wish;
        float speed = sprint ? RunSpeed : WalkSpeed;
        if (move is { } m) wish = new(m.X * Cos(yaw) + m.Y * Sin(yaw), m.X * Sin(yaw) - m.Y * Cos(yaw));
        else
        {
            var to = OnFoot[Math.Min(_next, OnFoot.Length - 1)] - new Vector2(p.X, p.Z);
            if (to.Length() < .8f && _next < OnFoot.Length) _next++;
            // Over the scramble only with enough time left to reach the other side.
            if (_next == 6 && p.Z > 7.9f && Town.Map.Crossings[^1].Signal is { } light && !(light.At(life.Traffic.Tick) == SignalLight.Green && light.UntilRed(life.Traffic.Tick) > 20 * 60))
            {
                Waits = true;
                to = default;
            }
            wish = to.LengthSquared() > .01f ? Vector2.Normalize(to) : default;
            wish = Around(wish, p, life);
        }
        if (wish.LengthSquared() > 1) wish = Vector2.Normalize(wish);
        velocity += (wish * speed - velocity) * .14f;
        var at = p + new Vector3(velocity.X, 0, velocity.Y) * Dt;
        // People give way, but nobody walks through anybody.
        for (int i = 0; i < life.People.Length; i++)
        {
            var off = (at - life.PersonAt(i)) with { Y = 0 };
            float distance = off.Length();
            if (distance is < .42f and > 1e-3f) at += off * ((.42f - distance) / distance * .5f);
        }
        at = Town.Confine(Clear(at, .32f, life, out _), p.Y, .35f);
        float ground = Town.Ground(at.X, at.Z, p.Y);
        at.Y = p.Y + Math.Clamp(ground - p.Y, -.03f, .03f);
        var step = (at - p) with { Y = 0 };
        float pace = step.Length() * 60, heading = _now.Heading;
        if (pace > .2f) heading += Math.Clamp(Stance.Wrap(Atan2(step.X, -step.Z) - heading) * .16f, -.11f, .11f);
        _now = _now with { Position = at, Heading = Stance.Wrap(heading), Speed = _now.Speed + (pace - _now.Speed) * .2f, Stride = _now.Stride + step.Length() };
        if (move == null && _next >= OnFoot.Length && NearScooter) Mount();
    }

    // Steer past whoever stands or walks slower ahead.
    private Vector2 Around(Vector2 wish, Vector3 p, Life life)
    {
        if (wish == default) return wish;
        Vector2 right = new(-wish.Y, wish.X);
        float push = 0;
        for (int i = 0; i < life.People.Length; i++)
        {
            var off = life.PersonAt(i) - p;
            float ahead = off.X * wish.X + off.Z * wish.Y, side = off.X * right.X + off.Z * right.Y;
            if (ahead is < 0 or > 2.4f || Abs(side) > .75f) continue;
            push -= (side >= 0 ? 1 : -1) * (.75f - Abs(side)) * (1 - ahead / 2.4f) * 1.6f;
        }
        _swerve += (Math.Clamp(push, -.9f, .9f) - _swerve) * .1f;
        return Vector2.Normalize(wish + right * _swerve);
    }

    private void Ride(Vector2? move, Life life)
    {
        var p = _now.Position;
        float speed = _now.Speed, target, turn, seat = Min(1, _now.Seat + Dt / .9f);
        if (seat < 1) move = Vector2.Zero;
        if (move is { } m)
        {
            target = m.Y > .05f ? TopSpeed * m.Y : m.Y < -.05f ? speed > .5f ? 0 : -2 : Max(0, speed - 1.2f * Dt * 6);
            turn = m.X * 1.9f / (1 + Abs(speed) * .14f) * Min(1, Max(Abs(speed) / 2.5f, m.Y > .1f ? .4f : 0)) * (speed < -.1f ? -1 : 1);
            speed += Math.Clamp(target - speed, m.Y < -.05f ? -9 * Dt : -3 * Dt, 4.6f * Dt);
        }
        else
        {
            // Aim at a point ahead on the way.
            Vector2 here = new(p.X, p.Z);
            float reach = 4 + speed * .55f;
            while (_next < Riding.Length - 1 && Vector2.Distance(here, Riding[_next]) < reach) _next++;
            var from = _next > 0 ? Riding[_next - 1] : new Vector2(Parked.X, Parked.Z);
            var aim = Aim(here, from, Riding[_next], reach);
            var to = aim - here;
            float off = Stance.Wrap(Atan2(to.X, -to.Y) - _now.Heading);
            turn = Math.Clamp(off * 2.6f, -1.5f, 1.5f) * Min(1, speed / 3);
            float limit = p.Y > 9 ? 17.5f : p.Z < Town.RampFoot ? 14.5f : 10.5f;
            // Slow down for bends, lights, vehicles and the end.
            for (int k = _next; k < Riding.Length; k++)
            {
                var a = k > 0 ? Riding[k - 1] : here;
                float away = Vector2.Distance(here, Riding[k]);
                if (away > 60) break;
                if (k == Riding.Length - 1) limit = Min(limit, Sqrt(2 * 2.6f * Max(0, away - .8f)));
                else
                {
                    float bend = Abs(Stance.Wrap(Angle(Riding[k + 1] - Riding[k]) - Angle(Riding[k] - a)));
                    limit = Min(limit, Sqrt(Sq(Max(4.2f, 14 - 16 * bend)) + 2 * 2.8f * away));
                }
            }
            foreach (int row in (int[])[-1, -2])
            {
                float line = row * Town.Pitch + Town.Edge + 5.2f, away = p.Z - line;
                if (Abs(p.X) > 6 || away is < -.5f or > 60) continue;
                var light = Town.Light(0, row, true);
                if (light.At(life.Traffic.Tick) == SignalLight.Green || light.At(life.Traffic.Tick) == SignalLight.Amber && away < 8) continue;
                limit = Min(limit, Sqrt(2 * 3 * Max(0, away)));
                Waits = away < 2;
            }
            Vector3 ahead = _now.Forward, side = new(-ahead.Z, 0, ahead.X);
            for (int i = 0; i < life.Cars.Length; i++)
            {
                var car = life.CarNow(i);
                var apart = car.Position - p;
                if (Abs(apart.Y) > 3) continue;
                float along = Vector3.Dot(apart, ahead) - Life.Makes[life.Cars[i].Make].Driver.Length / 2 - 1.2f, across = Abs(Vector3.Dot(apart, side));
                if (along is < -2 or > 40 || across > Life.Makes[life.Cars[i].Make].Driver.Width / 2 + .5f) continue;
                float same = Max(0, Vector3.Dot(car.Forward, ahead)) * car.Speed;
                limit = Min(limit, Sqrt(same * same + 2 * 4 * Max(0, along - .6f)));
            }
            speed += Math.Clamp(limit - speed, -7 * Dt, 3.4f * Dt);
            if (_next == Riding.Length - 1 && Vector2.Distance(here, Riding[^1]) < 1.8f && speed < 1.4f) speed = 0;
        }
        float heading = _now.Heading + turn * Dt;
        var forward = new Vector3(Sin(heading), 0, -Cos(heading));
        var wanted = p + forward * speed * Dt;
        var at = Town.Confine(Clear(wanted, .5f, life, out bool bumped), p.Y, .5f);
        for (int i = 0; i < life.People.Length && p.Y < 3; i++)
        {
            var off = (at - life.PersonAt(i)) with { Y = 0 };
            float distance = off.Length();
            if (distance is < .6f and > 1e-3f)
            {
                at += off * ((.6f - distance) / distance);
                bumped = true;
            }
        }
        float moved = Vector3.Dot((at - p) with { Y = 0 }, forward) * 60;
        if (bumped || Abs(moved - speed) > .5f) speed += (moved - speed) * .5f;
        float ground = Town.Ground(at.X, at.Z, p.Y);
        at.Y = p.Y + Math.Clamp(ground - p.Y, -.05f - Abs(speed) * .003f, .05f + Abs(speed) * .003f);
        float rise = Abs(speed) > .5f ? Atan2(at.Y - p.Y, Abs(speed) * Dt) : 0;
        _now = new(at, Stance.Wrap(heading), speed, _now.Lean + (Math.Clamp(Atan(turn * speed / 9.8f), -.3f, .3f) - _now.Lean) * .1f, _now.Steer + (Math.Clamp(turn / (1 + Abs(speed) * .3f), -.6f, .6f) - _now.Steer) * .15f,
            _now.Pitch + (rise - _now.Pitch) * .1f, _now.Stride, _now.Rolled + speed * Dt, seat);
        if (!Done && Vector3.Distance(at, Town.Lookout) < 9 && Abs(speed) < .3f) Done = true;
    }

    private static float Sq(float v) => v * v;
    private static float Angle(Vector2 v) => Atan2(v.X, -v.Y);
    private static Vector2 Aim(Vector2 p, Vector2 a, Vector2 b, float reach)
    {
        var way = b - a;
        float length = way.Length();
        way /= length;
        return a + way * Min(length, Max(0, Vector2.Dot(p - a, way)) + reach);
    }
}
