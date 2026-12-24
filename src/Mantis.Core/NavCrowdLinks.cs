using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

public sealed partial class NavCrowd
{
    private const float TakeOffDistance = .004f;
    private ClimbSettings? _walk;

    /// <summary>The links that an agent may use. By default it uses all of them.</summary>
    public void SetLinks(int id, NavLinkKind kinds)
    {
        ref var m = ref At(id);
        if (m.Links == kinds) return;
        (m.Links, m.Path) = (kinds, null);
    }

    /// <summary>
    /// Move a <see cref="CharacterMotor"/> along its agent's route by one tick, with the motor's own jumps, holds and
    /// mantles on links. Call it after <see cref="Step"/> instead of moving and placing the motor yourself. The result has the
    /// hand contacts of a climb. A motor that loses its way on a link falls, and its agent plans again where it lands.
    /// </summary>
    /// <param name="along">
    /// The share of the way over the ground that a jump should have covered after this tick, from 0 to 1, for example from
    /// the root motion of a clip at <see cref="NavCrossing.Progress"/>. Without it a jump moves at an even pace.
    /// </param>
    public TraversalStep Follow(int id, CharacterMotor motor, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms = default, ReadOnlySpan<WalkRamp> ramps = default, Terrain? terrain = null,
        float? along = null, float seconds = Physics3D.TickSeconds)
    {
        ArgumentNullException.ThrowIfNull(motor);
        if (along is { } share && !float.IsFinite(share)) throw new ArgumentOutOfRangeException(nameof(along));
        ref var m = ref At(id);
        m.Driven = true;
        var moves = Mesh.Moves;
        TraversalStep step;
        if (m.Leap is { } leap)
        {
            step = motor.Move(leap.Control(motor, moves, m.Ticks, seconds, along), solids, platforms, ramps, along is null ? leap.Settings : leap.Paced, seconds, terrain);
            var (arrived, failed) = leap.Check(motor, m.Ticks);
            m.Ticks++;
            m.Seconds += seconds;
            if (arrived) Arrive(ref m);
            else if (failed || m.Ticks > Mesh.Limit(leap)) (m.Leap, m.Path) = (null, null);
        }
        else
        {
            // A motor that still holds on after its link ended lets go.
            _walk ??= moves.Climb with { StepHeight = Mesh.Body.StepHeight, Acceleration = 1000 };
            var v = new Vector2(m.Velocity.X, m.Velocity.Z);
            if (motor.Mode == TraversalMode.Walking) v = KeepOn(motor, v, solids, ramps, terrain, seconds);
            step = motor.Move(new(v, Drop: motor.Mode != TraversalMode.Walking), solids, platforms, ramps, _walk, seconds, terrain);
        }
        m.Position = motor.Feet;
        m.Velocity = motor.Velocity;
        return step;
    }

    // The mesh is a little wider than the motor, so its edge can lie just past the point where the motor still finds
    // support on a ledge. Pull a step that would end there back onto the ledge, unless it leads down to another floor.
    private Vector2 KeepOn(CharacterMotor motor, Vector2 velocity, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, float seconds)
    {
        const float hold = .005f;
        var (feet, half) = (motor.Feet, motor.HalfSize);
        float x = feet.X + velocity.X * seconds, z = feet.Z + velocity.Y * seconds, closest = NavMesh.EdgeDistance * NavMesh.EdgeDistance;
        float low = feet.Y - Mesh.Body.StepHeight - CharacterMotor.ContactTolerance;
        if (terrain is not null && terrain.FindSurface(x, z, out float ground, out _) && ground >= low) return velocity;
        foreach (ref readonly var ramp in ramps)
            if (ramp.Contains(new(x, 0, z)) && ramp.Height(new(x, 0, z)) >= low) return velocity;
        var best = velocity;
        foreach (ref readonly var solid in solids)
        {
            Vector3 min = solid.Min, max = solid.Max;
            if (max.Y > feet.Y + CharacterMotor.ContactTolerance || max.Y < low) continue;
            float px = Math.Clamp(x, min.X - half.X + hold, max.X + half.X - hold), pz = Math.Clamp(z, min.Z - half.Z + hold, max.Z + half.Z - hold);
            float distance = (px - x) * (px - x) + (pz - z) * (pz - z);
            if (distance == 0) return velocity;
            if (distance >= closest || max.Y < feet.Y - CharacterMotor.ContactTolerance) continue;
            (closest, best) = (distance, new((px - feet.X) / seconds, (pz - feet.Z) / seconds));
        }
        return best;
    }

    // An agent walks exactly onto the start of a link. One that others or a ledge keep a little off it starts from there.
    private static bool Ready(in Member m, NavLeap leap)
    {
        float distance = Flat(leap.Link.From - m.Position);
        return distance <= TakeOffDistance || distance <= NavMesh.EdgeDistance && Flat(m.Velocity) < .05f;
    }

    // A motor may not get all the way to a corner that lies on a ledge. If it stops close to it, it goes on to the next one.
    private static bool Passes(in Member m, float distance) => distance <= Skin || m.Driven && distance <= NavMesh.EdgeDistance && Flat(m.Velocity) < .05f;

    private bool Sees(in Member m, NavPath path, Vector3 target)
    {
        if (Mesh.Walkable(m.Position, target)) return true;
        if (!m.Driven || m.Next == 0) return false;
        var corner = path.Points[m.Next - 1];
        return Flat(corner - m.Position) <= NavMesh.EdgeDistance && MathF.Abs(corner.Y - m.Position.Y) <= NavMesh.EdgeDistance && Mesh.Walkable(corner, target);
    }

    private static bool OffMesh(ref Member m) => m.Leap is not null || m.Falling;

    // Start on a link unless somebody is on it or on one that crosses it, such as the way down where this one goes up.
    private void Depart(ReadOnlySpan<Member> members, int index, NavLeap leap)
    {
        ref var m = ref CollectionsMarshal.AsSpan(_members)[index];
        m.Wanted = default;
        // The path can be older than the last change if many agents wait for a plan.
        if (m.Version != Mesh.Version && !Mesh.Holds(leap))
        {
            m.Path = null;
            return;
        }
        for (int i = 0; i < members.Length; i++)
            if (i != index && members[i] is { Used: true, Leap: { } other } && Crosses(leap, other, m.Radius + members[i].Radius)) return;
        (m.Leap, m.LeapVersion, m.Seconds, m.Ticks, m.Arrived) = (leap, Mesh.Version, 0, 0, false);
        m.Offset = m.Position - leap.Link.From;

        static bool Crosses(NavLeap a, NavLeap b, float apart)
        {
            Vector3 aMin = Vector3.Min(a.Link.From, a.Land), aMax = Vector3.Max(a.Link.From, a.Land);
            Vector3 bMin = Vector3.Min(b.Link.From, b.Land), bMax = Vector3.Max(b.Link.From, b.Land);
            return aMin.X < bMax.X + apart && bMin.X < aMax.X + apart && aMin.Z < bMax.Z + apart && bMin.Z < aMax.Z + apart &&
                aMin.Y <= bMax.Y && bMin.Y <= aMax.Y;
        }
    }

    private void Arrive(ref Member m)
    {
        // The path is null if the agent got another goal on the way.
        if (m.Path is { } path)
            for (int i = 0; i < path.Points.Count; i++)
                if (ReferenceEquals(path.LeapAt(i), m.Leap)) m.Next = i + 2;
        m.Leap = null;
    }

    // Move an agent without a motor along the way that the motor took when the mesh tested the link.
    private void Cross(ref Member m, float seconds)
    {
        if (m.Driven) return;
        var before = m.Position;
        if (m.Leap is { } leap)
        {
            if (m.LeapVersion != Mesh.Version)
            {
                m.LeapVersion = Mesh.Version;
                if (!Mesh.Holds(leap))
                {
                    (m.Leap, m.Path, m.Falling, m.FallSpeed) = (null, null, true, MathF.Max(0, -m.Velocity.Y));
                    Fall(ref m, seconds);
                    m.Velocity = (m.Position - before) / seconds;
                    return;
                }
            }
            m.Seconds += seconds;
            // Tick zero stands at the start of the link, so the track lags its index by one. Vector3.Lerp rounds differently
            // in WebAssembly, so write it out.
            float at = MathF.Min(m.Seconds / Physics3D.TickSeconds, leap.Track.Length);
            int tick = (int)at;
            var from = tick == 0 ? leap.Link.From : leap.Track[tick - 1];
            m.Position = tick == leap.Track.Length ? from : from + (leap.Track[tick] - from) * (at - tick);
            m.Position += m.Offset * (1 - at / leap.Track.Length);
            if (at >= leap.Track.Length - .001f)
            {
                m.Position = leap.Land;
                Arrive(ref m);
            }
        }
        else Fall(ref m, seconds);
        m.Velocity = (m.Position - before) / seconds;
    }

    private void Fall(ref Member m, float seconds)
    {
        m.FallSpeed += Mesh.Moves.Climb.Gravity * seconds;
        float y = m.Position.Y - m.FallSpeed * seconds;
        if (Mesh.FloorBelow(m.Position, out float floor))
        {
            m.Falling = y > floor;
            m.Position.Y = MathF.Max(y, floor);
        }
        // Nothing to land on. Step to the closest edge as an agent does that was caught in an obstacle.
        else m.Falling = false;
    }
}
