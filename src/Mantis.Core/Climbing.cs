using System.Numerics;

namespace Mantis.Core;

/// <summary>What the character is doing. Only walking applies gravity and ground support.</summary>
public enum TraversalMode { Walking, Climbing, Hanging, Mantling }

/// <summary>The transition, if any, that a <see cref="CharacterMotor.Move"/> call produced.</summary>
public enum TraversalEvent
{
    None,
    /// <summary>Attached to a wall (climbing) or to a ledge (hanging).</summary>
    Grabbed,
    /// <summary>A climb brought the hands to the top of the face.</summary>
    ReachedLedge,
    MantleStarted,
    /// <summary>The mantle finished with the feet supported on top of the ledge.</summary>
    Mantled,
    /// <summary>A requested mantle was refused because something occupies the path or the standing space.</summary>
    Blocked,
    /// <summary>The player dropped during a mantle.</summary>
    Cancelled,
    /// <summary>The world removed the hold or obstructed the motion.</summary>
    Interrupted,
    /// <summary>The player let go, or a climb down reached the ground.</summary>
    Released
}

/// <summary>Per-tick controls. <c>Move</c> is a world-space XZ velocity, as for walking.</summary>
/// <remarks>
/// While attached, the component toward the wall climbs up or starts a mantle, the component away from it
/// climbs down, and the component along the wall moves sideways. <c>Grab</c> attaches to a touched face
/// while pushing into it. <c>Drop</c> lets go or cancels a mantle.
/// </remarks>
public readonly record struct TraversalInput(Vector2 Move, bool Jump = false, bool Grab = false, bool Drop = false);

/// <summary>World-space hand targets on the held face, for inverse kinematics. Left and right are seen facing the wall.</summary>
public readonly record struct HandContacts(bool Holding, Vector3 Left, Vector3 Right, Vector3 Normal);

/// <summary>The result of one <see cref="CharacterMotor.Move"/> tick.</summary>
public readonly record struct TraversalStep(PhysicsContact Contact, TraversalMode Mode, TraversalEvent Event, HandContacts Hands);

/// <summary>Body proportions and speeds for climbing. Heights are measured up from the feet.</summary>
public sealed record ClimbSettings
{
    public static ClimbSettings Default { get; } = new();

    public float StepHeight { get; init; } = .25f;
    /// <summary>Highest ledge that a mantle from the ground or the air reaches without hanging first.</summary>
    public float MantleHeight { get; init; } = 1.1f;
    public float ShoulderHeight { get; init; } = 1.3f;
    /// <summary>Distance from shoulder to grip. With the shoulder height this decides the highest ledge a hand reaches.</summary>
    public float ArmLength { get; init; } = .7f;
    /// <summary>Distance between the hands, along the wall. A ledge must be at least this wide.</summary>
    public float HandSpacing { get; init; } = .4f;
    public float ClimbSpeed { get; init; } = 1.2f;
    public float ShimmySpeed { get; init; } = 1f;
    /// <summary>Path speed of a mantle, first straight up and then forward onto the top.</summary>
    public float MantleSpeed { get; init; } = 2.5f;
    public float JumpSpeed { get; init; } = 5f;
    public float Acceleration { get; init; } = 16f;
    public float Gravity { get; init; } = 9.81f;

    internal void Validate(Vector3 halfSize)
    {
        static bool Positive(float v) => float.IsFinite(v) && v > 0;
        if (!(float.IsFinite(StepHeight) && StepHeight >= 0) || !Positive(MantleHeight) || !Positive(ShoulderHeight) ||
            !Positive(ArmLength) || !Positive(HandSpacing) || !Positive(ClimbSpeed) || !Positive(ShimmySpeed) ||
            !Positive(MantleSpeed) || !(float.IsFinite(JumpSpeed) && JumpSpeed >= 0) ||
            !(float.IsFinite(Acceleration) && Acceleration >= 0) || !(float.IsFinite(Gravity) && Gravity >= 0))
            throw new ArgumentException("Expected finite climbing settings with positive lengths and speeds.");
        if (ArmLength <= MathF.Max(halfSize.X, halfSize.Z))
            throw new ArgumentException("The arms must reach past the front of the body to touch a wall.");
        if (!(StepHeight < MantleHeight) || !(MantleHeight < ShoulderHeight + MathF.Sqrt(
                ArmLength * ArmLength - MathF.Max(halfSize.X, halfSize.Z) * MathF.Max(halfSize.X, halfSize.Z))))
            throw new ArgumentException("Expected step height < mantle height < hand reach.");
    }
}

public sealed partial class CharacterMotor
{
    // Faces count as touched within this gap. Sweeps place a blocked character exactly on the plane.
    private const float ProbeTolerance = .001f;
    // A grip needs this much free space above the edge and behind the face.
    private const float GripClearance = .05f;
    private static readonly Vector3[] WallNormals = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ];

    private int _held = -1;
    private bool _heldMoving;

    public TraversalMode Mode { get; private set; }
    /// <summary>Outward normal of the held face. Zero while walking.</summary>
    public Vector3 WallNormal { get; private set; }
    public HandContacts Hands { get; private set; }

    /// <summary>
    /// Walk, climb a face, hang from a ledge or mantle onto it. Pass solids and platforms in the same order every
    /// tick: a hold refers to its collider by index. Platform bounds refer to the start of the tick, as for
    /// <see cref="Traverse"/>. A held platform carries the character. A mantle starts only when the climb path and
    /// the standing space are free now. Anything that later obstructs the path interrupts it.
    /// </summary>
    public TraversalStep Move(TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms = default, ReadOnlySpan<WalkRamp> ramps = default,
        ClimbSettings? settings = null, float seconds = Physics3D.TickSeconds, Terrain? terrain = null)
    {
        var s = settings ?? ClimbSettings.Default;
        s.Validate(HalfSize);
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!float.IsFinite(input.Move.X) || !float.IsFinite(input.Move.Y))
            throw new ArgumentException("Expected a finite movement.", nameof(input));
        foreach (ref readonly var platform in platforms) Physics3D.Validate(platform);

        var step = Mode switch
        {
            TraversalMode.Climbing => ClimbTick(input, solids, platforms, ramps, terrain, s, seconds),
            TraversalMode.Hanging => HangTick(input, solids, platforms, ramps, terrain, s, seconds),
            TraversalMode.Mantling => MantleTick(input, solids, platforms, ramps, terrain, s, seconds, TraversalEvent.None),
            _ => WalkTick(input, solids, platforms, ramps, terrain, s, seconds, TraversalEvent.None, true)
        };
        Hands = HandsAt(solids, platforms, s, seconds);
        return step with { Mode = Mode, Hands = Hands };
    }

    private TraversalStep WalkTick(TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, ClimbSettings s, float seconds,
        TraversalEvent previous, bool grab)
    {
        var contact = Traverse(input.Move, solids, platforms, ramps, s.StepHeight,
            input.Jump ? s.JumpSpeed : 0, s.Acceleration, s.Gravity, seconds, terrain);
        return grab ? Reach(contact, input, solids, platforms, s, seconds, previous) : new TraversalStep(contact, Mode, previous, default);
    }

    // Take hold of what the last move touched.
    private TraversalStep Reach(PhysicsContact contact, TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ClimbSettings s, float seconds, TraversalEvent previous)
    {
        var result = new TraversalStep(contact, Mode, previous, default);
        if ( !input.Grab || !FindGrab(input.Move, solids, platforms, s, seconds,
                out var normal, out int index, out bool moving, out bool ledge))
            return result;

        var box = Collider(index, moving, solids, platforms, seconds);
        float rise = box.Max.Y - Feet.Y;
        if (ledge && rise <= s.MantleHeight + ContactTolerance)
        {
            // A low ledge is mantled directly from the ground or the air.
            if (!MantlePathClear(normal, box, solids, platforms, seconds))
                return result with { Event = TraversalEvent.Blocked };
            Attach(TraversalMode.Mantling, normal, index, moving, platforms);
            return result with { Event = TraversalEvent.MantleStarted };
        }
        Attach(ledge ? TraversalMode.Hanging : TraversalMode.Climbing, normal, index, moving, platforms);
        return result with { Event = TraversalEvent.Grabbed };
    }

    private TraversalStep HangTick(TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, ClimbSettings s, float seconds)
    {
        if (!HoldValid(solids, platforms)) return Let(TraversalEvent.Interrupted, input, solids, platforms, ramps, terrain, s, seconds);
        if (input.Drop) return Let(TraversalEvent.Released, input, solids, platforms, ramps, terrain, s, seconds);
        var normal = WallNormal;
        var box = Collider(_held, _heldMoving, solids, platforms, 0);
        var carrier = HeldVelocity(platforms);
        var tangent = Vector3.Cross(Vector3.UnitY, normal);
        float push = -(input.Move.X * normal.X + input.Move.Y * normal.Z);
        float side = input.Move.X * tangent.X + input.Move.Y * tangent.Z;
        var ev = TraversalEvent.None;
        if (push > 0 && push >= MathF.Abs(side))
        {
            if (MantlePathClear(normal, box, solids, platforms, 0))
            {
                Mode = TraversalMode.Mantling;
                return MantleTick(input, solids, platforms, ramps, terrain, s, seconds, TraversalEvent.MantleStarted);
            }
            ev = TraversalEvent.Blocked;
            side = 0;
        }

        float depth = box.Max.Y - Feet.Y;
        var start = Feet + Vector3.UnitY * HalfSize.Y;
        var center = start;
        var velocity = carrier + tangent * Math.Clamp(side, -s.ShimmySpeed, s.ShimmySpeed);
        var contact = Physics3D.SweepWorld(ref center, ref velocity, HalfSize, solids, platforms, ramps, terrain, seconds);
        if (MathF.Abs(center.Y - (start.Y + carrier.Y * seconds)) > ProbeTolerance)
        {
            // A descending ledge lowered the feet onto a floor, or something pressed down on the body.
            if (!contact.Grounded) return Fall(TraversalEvent.Interrupted, start, center, contact, seconds);
            Detach();
            Settle(start, center, seconds);
            Grounded = true;
            _carrier = CarrierAt(Feet, platforms, seconds);
            return new(contact, Mode, TraversalEvent.Released, default);
        }
        // The hands stay on the edge. Only the carrier changes their height.
        center.Y = box.Max.Y + carrier.Y * seconds - depth + HalfSize.Y;
        if (!FindHold(ref center, start + carrier * seconds, normal, solids, platforms, seconds, depth, s,
                out int index, out bool moving))
            return Fall(TraversalEvent.Interrupted, start, center, contact, seconds);
        _held = index;
        _heldMoving = moving;
        Settle(start, center, seconds);
        return new(contact, Mode, ev, default);
    }

    private TraversalStep ClimbTick(TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, ClimbSettings s, float seconds)
    {
        if (!HoldValid(solids, platforms)) return Let(TraversalEvent.Interrupted, input, solids, platforms, ramps, terrain, s, seconds);
        if (input.Drop) return Let(TraversalEvent.Released, input, solids, platforms, ramps, terrain, s, seconds);
        var normal = WallNormal;
        var carrier = HeldVelocity(platforms);
        var tangent = Vector3.Cross(Vector3.UnitY, normal);
        float up = Math.Clamp(-(input.Move.X * normal.X + input.Move.Y * normal.Z), -s.ClimbSpeed, s.ClimbSpeed);
        float side = Math.Clamp(input.Move.X * tangent.X + input.Move.Y * tangent.Z, -s.ClimbSpeed, s.ClimbSpeed);

        var start = Feet + Vector3.UnitY * HalfSize.Y;
        var center = start;
        var velocity = carrier + tangent * side + Vector3.UnitY * up;
        var contact = Physics3D.SweepWorld(ref center, ref velocity, HalfSize, solids, platforms, ramps, terrain, seconds);
        if (contact.Grounded && up < 0)
        {
            // Stepping off the bottom of the wall onto a floor.
            Detach();
            Settle(start, center, seconds);
            Grounded = true;
            _carrier = CarrierAt(Feet, platforms, seconds);
            return new(contact, Mode, TraversalEvent.Released, default);
        }

        float reach = Reach(normal, s);
        if (FindLedgeInReach(center, normal, solids, platforms, seconds, reach, s, out int index, out bool moving, out float top))
        {
            // Stop with the hands on the edge instead of passing it.
            center.Y = top - reach + HalfSize.Y;
            Attach(TraversalMode.Hanging, normal, index, moving, platforms);
            Settle(start, center, seconds);
            return new(contact, Mode, TraversalEvent.ReachedLedge, default);
        }
        if (!FindWall(ref center, start + carrier * seconds, normal, solids, platforms, seconds, reach, s,
                out index, out moving))
            return Fall(TraversalEvent.Interrupted, start, center, contact, seconds);
        _held = index;
        _heldMoving = moving;
        Settle(start, center, seconds);
        return new(contact, Mode, TraversalEvent.None, default);
    }

    private TraversalStep MantleTick(TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, ClimbSettings s, float seconds,
        TraversalEvent ev)
    {
        if (!HoldValid(solids, platforms)) return Let(TraversalEvent.Interrupted, input, solids, platforms, ramps, terrain, s, seconds);
        var normal = WallNormal;
        var box = Collider(_held, _heldMoving, solids, platforms, 0);
        var carrier = HeldVelocity(platforms);
        int axis = normal.X != 0 ? 0 : 2;
        float sign = normal[axis];
        var start = Feet + Vector3.UnitY * HalfSize.Y;
        float face = sign > 0 ? box.Max[axis] : box.Min[axis];
        float goal = face - sign * HalfSize[axis];
        float rise = MathF.Max(0, box.Max.Y - Feet.Y);
        bool raising = rise > ContactTolerance;
        // Slide forward exactly on the top so the sweep treats it as parallel contact.
        if (!raising) start.Y = box.Max.Y + HalfSize.Y;
        if (input.Drop && ev == TraversalEvent.None)
            return CancelMantle(input, raising, solids, platforms, ramps, terrain, s, seconds);

        // Rise first and move forward only once the feet clear the edge, so the path never cuts the corner.
        float travel = s.MantleSpeed * seconds;
        var relative = raising
            ? Vector3.UnitY * MathF.Min(rise, travel)
            : -normal * MathF.Min(MathF.Abs(start[axis] - goal), travel);
        var center = start;
        var velocity = carrier + relative / seconds;
        var contact = Physics3D.SweepWorld(ref center, ref velocity, HalfSize, solids, platforms, ramps, terrain, seconds);
        var intended = start + (carrier * seconds + relative);
        if (Vector3.DistanceSquared(center, intended) > ProbeTolerance * ProbeTolerance)
        {
            // Something moved into the path. Hold on if the hands still reach, otherwise fall.
            Settle(start, center, seconds);
            if (raising && Touching(center, normal, Collider(_held, _heldMoving, solids, platforms, seconds), s.HandSpacing) &&
                GripDistance(normal, Collider(_held, _heldMoving, solids, platforms, seconds), s) <= s.ArmLength + ProbeTolerance)
            {
                Mode = TraversalMode.Hanging;
                return new(contact, Mode, TraversalEvent.Interrupted, default);
            }
            Detach();
            return new(contact, Mode, TraversalEvent.Interrupted, default);
        }

        var end = Collider(_held, _heldMoving, solids, platforms, seconds);
        if (raising && rise <= travel + ContactTolerance) center.Y = end.Max.Y + HalfSize.Y;
        if (!raising && MathF.Abs(start[axis] - goal) <= travel) center[axis] = goal + carrier[axis] * seconds;
        Settle(start, center, seconds);
        if (raising || MathF.Abs(start[axis] - goal) > travel) return new(contact, Mode, ev, default);

        // Stand still on the top, moving only with it.
        Detach();
        Grounded = true;
        Velocity = _carrier = CarrierAt(Feet, platforms, seconds);
        return new(contact with { Hit = true, Grounded = true, Normal = Vector3.UnitY }, Mode, TraversalEvent.Mantled, default);
    }

    private TraversalStep CancelMantle(TraversalInput input, bool raising, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, ClimbSettings s, float seconds)
    {
        var box = Collider(_held, _heldMoving, solids, platforms, 0);
        if (raising && GripDistance(WallNormal, box, s) <= s.ArmLength + ProbeTolerance)
        {
            // Lower back to the hang this tick and keep riding the ledge.
            Mode = TraversalMode.Hanging;
            var step = HangTick(input with { Move = default, Drop = false }, solids, platforms, ramps, terrain, s, seconds);
            return step with { Event = step.Event == TraversalEvent.None ? TraversalEvent.Cancelled : step.Event };
        }
        return Let(TraversalEvent.Cancelled, input, solids, platforms, ramps, terrain, s, seconds);
    }

    // Let go and walk (usually fall) for the rest of this tick, inheriting the hold's motion.
    private TraversalStep Let(TraversalEvent ev, TraversalInput input, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, ClimbSettings s, float seconds)
    {
        var carrier = HoldValid(solids, platforms) ? HeldVelocity(platforms) : Velocity;
        Detach();
        Velocity = carrier;
        Grounded = false;
        _carrier = default;
        return WalkTick(input with { Jump = false }, solids, platforms, ramps, terrain, s, seconds, ev, false);
    }

    private TraversalStep Fall(TraversalEvent ev, Vector3 start, Vector3 center, PhysicsContact contact, float seconds)
    {
        Settle(start, center, seconds);
        Detach();
        return new(contact, Mode, ev, default);
    }

    private void Settle(Vector3 start, Vector3 center, float seconds)
    {
        Feet = center - Vector3.UnitY * HalfSize.Y;
        Velocity = (center - start) / seconds;
        Grounded = false;
        _carrier = default;
    }

    private void Attach(TraversalMode mode, Vector3 normal, int index, bool moving, ReadOnlySpan<MovingBox> platforms)
    {
        Mode = mode;
        WallNormal = normal;
        _held = index;
        _heldMoving = moving;
        Velocity = moving ? platforms[index].Velocity : Vector3.Zero;
        Grounded = false;
        _carrier = default;
    }

    // Walking through Step or Traverse ends any hold.
    private void Release()
    {
        Detach();
        Hands = default;
    }

    private void Detach()
    {
        Mode = TraversalMode.Walking;
        WallNormal = default;
        _held = -1;
        _heldMoving = false;
    }

    private bool HoldValid(ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms) =>
        _held >= 0 && _held < (_heldMoving ? platforms.Length : solids.Length);

    private Vector3 HeldVelocity(ReadOnlySpan<MovingBox> platforms) => _heldMoving ? platforms[_held].Velocity : default;

    private static PhysicsBox Collider(int index, bool moving, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed) =>
        moving ? platforms[index].Bounds with { Center = platforms[index].Bounds.Center + platforms[index].Velocity * elapsed }
            : solids[index];

    private float Reach(Vector3 normal, ClimbSettings s)
    {
        float front = normal.X != 0 ? HalfSize.X : HalfSize.Z;
        return s.ShoulderHeight + MathF.Sqrt(s.ArmLength * s.ArmLength - front * front);
    }

    // Distance from the shoulders to the grips on the edge, with the hands directly in front of the shoulders.
    private float GripDistance(Vector3 normal, PhysicsBox box, ClimbSettings s)
    {
        int axis = normal.X != 0 ? 0 : 2;
        float face = normal[axis] > 0 ? box.Max[axis] : box.Min[axis];
        var center = Feet + Vector3.UnitY * HalfSize.Y;
        return new Vector2(center[axis] - face, Feet.Y + s.ShoulderHeight - box.Max.Y).Length();
    }

    // The side of the body touches the face and both hands fit within its width.
    private bool Touching(Vector3 center, Vector3 normal, PhysicsBox box, float spacing)
    {
        int axis = normal.X != 0 ? 0 : 2, across = 2 - axis;
        float sign = normal[axis];
        float face = sign > 0 ? box.Max[axis] : box.Min[axis];
        return MathF.Abs(center[axis] - sign * HalfSize[axis] - face) <= ProbeTolerance &&
               center[across] >= box.Min[across] + spacing * .5f - ContactTolerance &&
               center[across] <= box.Max[across] - spacing * .5f + ContactTolerance;
    }

    // Nothing covers the edge where the hands would rest.
    private bool EdgeClear(Vector3 center, Vector3 normal, PhysicsBox box, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed, float spacing)
    {
        int axis = normal.X != 0 ? 0 : 2, across = 2 - axis;
        float face = normal[axis] > 0 ? box.Max[axis] : box.Min[axis];
        Vector3 min = default, max = default;
        min[across] = center[across] - spacing * .5f;
        max[across] = center[across] + spacing * .5f;
        min[axis] = MathF.Min(face, face - normal[axis] * GripClearance);
        max[axis] = MathF.Max(face, face - normal[axis] * GripClearance);
        min.Y = box.Max.Y;
        max.Y = box.Max.Y + GripClearance;
        return Free(min, max, solids, platforms, elapsed);
    }

    // The body can rise in front of the face and then stand on the top.
    private bool MantlePathClear(Vector3 normal, PhysicsBox box, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed)
    {
        int axis = normal.X != 0 ? 0 : 2;
        float face = normal[axis] > 0 ? box.Max[axis] : box.Min[axis];
        float goal = face - normal[axis] * HalfSize[axis];
        var center = Feet + Vector3.UnitY * HalfSize.Y;
        float top = box.Max.Y, height = 2 * HalfSize.Y;
        var columnMin = (center - HalfSize) with { Y = Feet.Y };
        var columnMax = (center + HalfSize) with { Y = top + height };
        var slabMin = columnMin with { Y = top };
        var slabMax = columnMax;
        slabMin[axis] = MathF.Min(center[axis], goal) - HalfSize[axis];
        slabMax[axis] = MathF.Max(center[axis], goal) + HalfSize[axis];
        return Free(columnMin, columnMax, solids, platforms, elapsed) && Free(slabMin, slabMax, solids, platforms, elapsed);
    }

    internal static bool Free(Vector3 min, Vector3 max, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed)
    {
        foreach (ref readonly var solid in solids)
            if (Overlaps(min, max, solid.Min, solid.Max)) return false;
        foreach (ref readonly var platform in platforms)
        {
            var shift = platform.Velocity * elapsed;
            if (Overlaps(min, max, platform.Bounds.Min + shift, platform.Bounds.Max + shift)) return false;
        }
        return true;
    }

    private static bool Overlaps(Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax) =>
        aMin.X < bMax.X - ContactTolerance && aMax.X > bMin.X + ContactTolerance &&
        aMin.Y < bMax.Y - ContactTolerance && aMax.Y > bMin.Y + ContactTolerance &&
        aMin.Z < bMax.Z - ContactTolerance && aMax.Z > bMin.Z + ContactTolerance;

    // Choose the face the input pushes into most. Prefer a ledge in reach over a climbable wall.
    private bool FindGrab(Vector2 move, ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms,
        ClimbSettings s, float elapsed, out Vector3 normal, out int index, out bool moving, out bool ledge)
    {
        normal = default;
        index = -1;
        moving = ledge = false;
        float best = 0;
        var center = Feet + Vector3.UnitY * HalfSize.Y;
        foreach (var n in WallNormals)
        {
            float push = -(move.X * n.X + move.Y * n.Z);
            if (push <= best) continue;
            float reach = Reach(n, s);
            int wall = -1, edge = -1;
            bool wallMoving = false, edgeMoving = false;
            for (int i = 0; i < solids.Length + platforms.Length; i++)
            {
                bool isMoving = i >= solids.Length;
                int k = isMoving ? i - solids.Length : i;
                var box = Collider(k, isMoving, solids, platforms, elapsed);
                if (!Touching(center, n, box, s.HandSpacing)) continue;
                float rise = box.Max.Y - Feet.Y;
                if (edge < 0 && rise > s.StepHeight + ContactTolerance && rise <= reach + ContactTolerance &&
                    EdgeClear(center, n, box, solids, platforms, elapsed, s.HandSpacing))
                    (edge, edgeMoving) = (k, isMoving);
                else if (wall < 0 && rise > reach && box.Min.Y <= Feet.Y + reach)
                    (wall, wallMoving) = (k, isMoving);
            }
            if (edge < 0 && wall < 0) continue;
            best = push;
            normal = n;
            ledge = edge >= 0;
            (index, moving) = ledge ? (edge, edgeMoving) : (wall, wallMoving);
        }
        return index >= 0;
    }

    // A ledge whose top is level with the current hands. If the move left it, keep the start position along the wall.
    private bool FindHold(ref Vector3 center, Vector3 fallback, Vector3 normal, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed, float depth, ClimbSettings s, out int index, out bool moving)
    {
        int across = normal.X != 0 ? 2 : 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            float hands = center.Y - HalfSize.Y + depth;
            if (Search(center, normal, solids, platforms, elapsed, s, hands, true, out index, out moving)) return true;
            center[across] = fallback[across];
        }
        index = -1;
        moving = false;
        return false;
    }

    private bool FindWall(ref Vector3 center, Vector3 fallback, Vector3 normal, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed, float reach, ClimbSettings s, out int index, out bool moving)
    {
        int across = normal.X != 0 ? 2 : 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            float hands = center.Y - HalfSize.Y + reach;
            if (Search(center, normal, solids, platforms, elapsed, s, hands, false, out index, out moving)) return true;
            center[across] = fallback[across];
        }
        index = -1;
        moving = false;
        return false;
    }

    private bool FindLedgeInReach(Vector3 center, Vector3 normal, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, float elapsed, float reach, ClimbSettings s,
        out int index, out bool moving, out float top)
    {
        float feet = center.Y - HalfSize.Y;
        top = 0;
        index = -1;
        moving = false;
        for (int i = 0; i < solids.Length + platforms.Length; i++)
        {
            bool isMoving = i >= solids.Length;
            int k = isMoving ? i - solids.Length : i;
            var box = Collider(k, isMoving, solids, platforms, elapsed);
            float rise = box.Max.Y - feet;
            if (rise > s.MantleHeight && rise <= reach + ContactTolerance && Touching(center, normal, box, s.HandSpacing) &&
                EdgeClear(center, normal, box, solids, platforms, elapsed, s.HandSpacing))
            {
                (index, moving, top) = (k, isMoving, box.Max.Y);
                return true;
            }
        }
        return false;
    }

    // Prefer the held collider so that adjacent faces do not swap the hold without need.
    private bool Search(Vector3 center, Vector3 normal, ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms,
        float elapsed, ClimbSettings s, float hands, bool edge, out int index, out bool moving)
    {
        for (int i = -1; i < solids.Length + platforms.Length; i++)
        {
            bool isMoving = i < 0 ? _heldMoving : i >= solids.Length;
            int k = i < 0 ? _held : isMoving ? i - solids.Length : i;
            if (k < 0 || k >= (isMoving ? platforms.Length : solids.Length)) continue;
            var box = Collider(k, isMoving, solids, platforms, elapsed);
            if (!Touching(center, normal, box, s.HandSpacing)) continue;
            bool holds = edge
                ? MathF.Abs(box.Max.Y - hands) <= ProbeTolerance &&
                  EdgeClear(center, normal, box, solids, platforms, elapsed, s.HandSpacing)
                : box.Min.Y <= hands && box.Max.Y >= hands;
            if (!holds) continue;
            (index, moving) = (k, isMoving);
            return true;
        }
        index = -1;
        moving = false;
        return false;
    }

    private HandContacts HandsAt(ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms,
        ClimbSettings s, float elapsed)
    {
        if (Mode == TraversalMode.Walking || !HoldValid(solids, platforms)) return default;
        var normal = WallNormal;
        var box = Collider(_held, _heldMoving, solids, platforms, elapsed);
        int axis = normal.X != 0 ? 0 : 2;
        var center = Feet + Vector3.UnitY * HalfSize.Y;
        float face = normal[axis] > 0 ? box.Max[axis] : box.Min[axis];
        if (Mode == TraversalMode.Mantling &&
            (MathF.Abs(center[axis] - normal[axis] * HalfSize[axis] - face) > ProbeTolerance ||
             GripDistance(normal, box, s) > s.ArmLength + ProbeTolerance))
            return new(false, default, default, normal);
        var grip = center;
        grip[axis] = face;
        grip.Y = Mode == TraversalMode.Climbing ? Feet.Y + Reach(normal, s) : box.Max.Y;
        var side = Vector3.Cross(Vector3.UnitY, normal) * (s.HandSpacing * .5f);
        return new(true, grip - side, grip + side, normal);
    }
}
