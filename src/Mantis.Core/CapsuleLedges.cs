using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Ledges of any shape, on anything that moves. A ledge is a place in the frame of its body, so it follows the body.
public sealed partial class CharacterCapsule
{
    private readonly record struct Ledge(int Body, Vector3 Edge, Vector3 Stand, Vector3 Wall, Vector3 Up);

    // In the frame of the body that holds the character, which is _ground.
    private Ledge _ledge;
    private Vector3 _hang;
    private float _held;
    private int _stuck;

    public TraversalMode Mode { get; private set; }
    /// <summary>The horizontal direction out of the wall that the character hangs on. Zero while it walks.</summary>
    public Vector3 WallNormal { get; private set; }
    public HandContacts Hands { get; private set; }

    private void Detach() => (Mode, WallNormal, Hands, _ledge, _held, _stuck) = (TraversalMode.Walking, default, default, default, 0, 0);

    // Hands reach this high above the feet when the body touches the wall.
    private float ArmReach => _settings.Climb.ShoulderHeight + MathF.Sqrt(_settings.Climb.ArmLength * _settings.Climb.ArmLength - _settings.Radius * _settings.Radius);

    private TraversalStep Reach(Vector2 move, PhysicsContact contact)
    {
        float length = MathF.Sqrt(move.X * move.X + move.Y * move.Y);
        var none = new TraversalStep(contact, Mode, TraversalEvent.None, default);
        if (!(length > 1e-3f) || !Find(Feet, new(move.X / length, 0, move.Y / length), out var ledge)) return none;
        float rise = ledge.Edge.Y - Feet.Y;
        bool low = rise <= _settings.Climb.MantleHeight;
        // Hands reach a high ledge only once the feet are off the ground, or it would pull the character off a stair.
        if (low && !Clear(ledge)) return none with { Event = TraversalEvent.Blocked };
        Take(ledge, low ? TraversalMode.Mantling : TraversalMode.Hanging);
        return new(contact with { Grounded = false }, Mode, low ? TraversalEvent.MantleStarted : TraversalEvent.Grabbed, Hands);
    }

    // The nearest top in front of the hands that carries the feet, with room to stand on it.
    private bool Find(Vector3 feet, Vector3 ahead, out Ledge ledge)
    {
        ledge = default;
        var view = View;
        var climb = _settings.Climb;
        float radius = _settings.Radius, reach = ArmReach, step = climb.StepHeight;
        for (float out_ = radius + .5f * step; out_ <= climb.ArmLength; out_ += .4f * radius)
        {
            var above = feet + Scale(ahead, out_) + new Vector3(0, reach + .02f, 0);
            if (!_world.RayMover(above, new(0, step - reach, 0), view, out var top) || top.Normal.Y < _walkable) continue;
            // Nothing between the head and the hands.
            var shoulder = feet + new Vector3(0, MathF.Min(climb.ShoulderHeight, _settings.Height - radius), 0);
            if (_world.RayMover(shoulder, above - shoulder, view, out _)) return false;
            // The face below the edge.
            var low = new Vector3(feet.X, top.Point.Y - .06f, feet.Z);
            var wall = -ahead;
            float edge = out_;
            if (_world.RayMover(low, Scale(ahead, out_ + .1f), view, out var face))
            {
                edge = MathF.Min(out_, face.Time * (out_ + .1f));
                var side = new Vector3(face.Normal.X, 0, face.Normal.Z);
                if (Length(side) > .3f && Dot(RigidMath.Normalize(side), ahead) < -.3f) wall = RigidMath.Normalize(side);
            }
            // The feet end up as far in as there is room, but at least on the lip.
            for (int i = 0; i < 3; i++)
            {
                var at = feet + Scale(ahead, edge) - Scale(wall, radius * (1.1f - .4f * i));
                at.Y = top.Point.Y;
                if (!Lower(at, step, 2 * step, float.NaN, view, out var floor, out float height) || floor.Normal.Y < _walkable || height - feet.Y < step) continue;
                at.Y = height;
                if (!Fits(at + new Vector3(0, .5f * Skin, 0))) continue;
                ledge = new(floor.Body, (feet + Scale(ahead, edge)) with { Y = top.Point.Y }, at, wall, floor.Normal);
                return true;
            }
            return false;
        }
        return false;
    }

    // Whether the way up and over is free now.
    private bool Clear(in Ledge ledge)
    {
        Span<Vector3> core = stackalloc Vector3[2];
        var view = View;
        float rise = MathF.Max(0, ledge.Stand.Y - Feet.Y) + Skin;
        var up = new Vector3(0, rise, 0);
        if (_world.CastMover(Core(core, Feet, 0), _settings.Radius, up, view, out var hit) && hit.Time * rise < rise - 4 * Skin) return false;
        var over = ledge.Stand - Feet;
        over.Y = 0;
        float length = Length(over);
        return !_world.CastMover(Core(core, Feet + up, 0), _settings.Radius, over, view, out hit) || hit.Time * length > length - 4 * Skin;
    }

    private void Take(in Ledge ledge, TraversalMode mode)
    {
        Leave();
        var pose = _world[ledge.Body];
        var back = Conjugate(pose.Orientation);
        Vector3 Into(Vector3 at) => Rotate(back, at - pose.Position);
        Stand(ledge.Body, ledge.Edge, Vector3.UnitY);
        // Hang with the arms stretched, or higher if the hands already are.
        var hang = ledge.Edge + Scale(ledge.Wall, _settings.Radius + 2 * Skin);
        hang.Y = MathF.Max(Feet.Y, ledge.Edge.Y - ArmReach + .02f);
        _hang = Into(hang);
        _ledge = new(ledge.Body, Into(ledge.Edge), Into(ledge.Stand), Rotate(back, ledge.Wall), Rotate(back, ledge.Up));
        (Mode, Grounded, WallNormal, _held, _stuck) = (mode, false, ledge.Wall, 0, 0);
        _carrier = _world.IsStill(ledge.Body) ? default : _world.VelocityAt(ledge.Body, ledge.Edge);
        Velocity = _carrier;
        Hands = HandsOn(ledge.Edge, true);
    }

    private TraversalStep Hold(TraversalInput input, float seconds)
    {
        var climb = _settings.Climb;
        var none = new PhysicsContact(true, false, false, WallNormal, 0);
        if (input.Drop) return Fall(Mode == TraversalMode.Mantling ? TraversalEvent.Cancelled : TraversalEvent.Released, none);
        if (!_world.IsHere(_ground)) return Fall(TraversalEvent.Interrupted, none);
        var pose = _world[_ground];
        Vector3 Out(Vector3 at) => pose.Position + Rotate(pose.Orientation, at);
        var wall = Rotate(pose.Orientation, _ledge.Wall) with { Y = 0 };
        if (Length(wall) < .3f || Rotate(pose.Orientation, _ledge.Up).Y < _walkable) return Fall(TraversalEvent.Interrupted, none);
        WallNormal = wall = RigidMath.Normalize(wall);
        Vector3 edge = Out(_ledge.Edge), stand = Out(_ledge.Stand);
        var ev = TraversalEvent.None;
        if (Mode == TraversalMode.Hanging)
        {
            var tangent = new Vector3(wall.Z, 0, -wall.X);
            var move = new Vector3(input.Move.X, 0, input.Move.Y);
            float push = -Dot(move, wall), side = Dot(move, tangent);
            if (push > 0 && push >= MathF.Abs(side))
            {
                if (Clear(new(_ground, edge, stand, wall, Vector3.UnitY))) (Mode, _held, _stuck, ev) = (TraversalMode.Mantling, 0, 0, TraversalEvent.MantleStarted);
                else ev = TraversalEvent.Blocked;
            }
            else if (side != 0) Shimmy(tangent, Math.Clamp(side, -climb.ShimmySpeed, climb.ShimmySpeed) * seconds, wall, ref edge);
        }
        if (Mode == TraversalMode.Hanging)
        {
            var to = Out(_hang) - Feet;
            float far = Length(to), most = 2 * climb.MantleSpeed * seconds;
            if (far > .5f * _settings.Height) return Fall(TraversalEvent.Interrupted, none);
            Glide(far > most ? Scale(to, most / far) : to);
            Hands = HandsOn(edge, Length(Shoulder - edge) <= climb.ArmLength + .3f);
            Velocity = _carrier;
            return new(none, Mode, ev, Hands);
        }

        // Up first, and over once the feet clear the edge.
        float travel = climb.MantleSpeed * seconds, rise = stand.Y - Feet.Y;
        var over = (stand - Feet) with { Y = 0 };
        float left = Length(over);
        bool rising = rise > Skin && left > .25f * _settings.Radius;
        var along = rising ? new Vector3(0, MathF.Min(rise, travel), 0) : left > travel ? Scale(over, travel / left) : over;
        var from = Feet;
        Glide(along);
        _held += seconds;
        _stuck = Length(Feet - from) < .25f * MathF.Min(travel, Length(along)) ? _stuck + 1 : 0;
        Velocity = _carrier + Scale(Feet - from, 1 / seconds);
        if (_stuck > 8 || _held > 3 * (ArmReach + _settings.Radius) / climb.MantleSpeed) return Fall(TraversalEvent.Interrupted, none);
        Hands = HandsOn(edge, Length(Shoulder - edge) <= climb.ArmLength);
        if (rising || left > travel) return new(none, Mode, ev, Hands);

        // Arrived. The feet find the surface again, which may have moved a little.
        var view = View;
        float reach = climb.StepHeight;
        if (!Lower(Feet, reach, 2 * reach, Feet.Y, view, out var floor, out float height) || !Carries(floor, Feet with { Y = height }, Feet.Y, view))
            return Fall(TraversalEvent.Interrupted, none);
        Detach();
        Feet = Feet with { Y = height };
        Stand(floor.Body, floor.Point, floor.Normal);
        Grounded = true;
        Velocity = _carrier;
        return new(new(true, true, false, floor.Normal, 0), Mode, TraversalEvent.Mantled, default);
    }

    // Move along the ledge while it goes on at about the same height.
    private void Shimmy(Vector3 tangent, float distance, Vector3 wall, ref Vector3 edge)
    {
        var feet = Feet + Scale(tangent, distance);
        if (!Find(feet, -wall, out var next) || MathF.Abs(next.Edge.Y - edge.Y) > .1f || Dot(next.Wall, wall) < .7f) return;
        Take(next, TraversalMode.Hanging);
        edge = next.Edge;
        WallNormal = next.Wall;
    }

    private Vector3 Shoulder => Feet + new Vector3(0, _settings.Climb.ShoulderHeight, 0);

    private void Glide(Vector3 along)
    {
        var feet = Feet;
        Sweep(ref feet, 0, along, View, false);
        Feet = feet;
    }

    private HandContacts HandsOn(Vector3 edge, bool holding)
    {
        if (!holding) return new(false, default, default, WallNormal);
        var side = Scale(new Vector3(WallNormal.Z, 0, -WallNormal.X), .5f * _settings.Climb.HandSpacing);
        return new(true, edge - side, edge + side, WallNormal);
    }

    private TraversalStep Fall(TraversalEvent ev, PhysicsContact contact)
    {
        Velocity = _carrier;
        LetGo();
        return new(contact, Mode, ev, default);
    }
}
