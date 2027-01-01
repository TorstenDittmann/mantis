using System.Numerics;

namespace Mantis.Core;

/// <summary>Why a sight check passed or failed. Checks run in this order and stop at the first failure.</summary>
public enum SightResult { NotChecked, Seen, OutOfRange, OutsideView, Occluded }

/// <summary>A view cone. Range is in metres. HalfAngle is in radians from the forward direction, up to π.</summary>
public readonly record struct SightCone
{
    public float Range { get; }
    public float HalfAngle { get; }

    public SightCone(float range, float halfAngle)
    {
        if (!(range > 0) || !float.IsFinite(range)) throw new ArgumentOutOfRangeException(nameof(range));
        if (!(halfAngle >= 0 && halfAngle <= MathF.PI)) throw new ArgumentOutOfRangeException(nameof(halfAngle));
        Range = range;
        HalfAngle = halfAngle;
    }
}

/// <summary>
/// The observation behind a sight check: the distance and angle off the forward direction to the target,
/// and for <see cref="SightResult.Occluded"/> the index of the first blocking box and where the line meets it.
/// <see cref="Occluder"/> is -1 when nothing blocks the line. A default value was never checked and has seen nothing.
/// </summary>
public readonly record struct Sighting(SightResult Result, float Distance, float Angle, int Occluder, Vector3 Point)
{
    public bool Seen => Result == SightResult.Seen;
}

/// <summary>A point to aim at or interact with. Give each candidate a unique, stable game ID.</summary>
public readonly record struct FocusTarget(int Id, Vector3 Position);

/// <summary>A sound made at a tick. Radius is the distance in metres at which it fades to silence in the open.</summary>
public readonly record struct Noise(Vector3 Position, float Radius, int Tick);

/// <summary>
/// The observation behind a hearing check. Loudness falls linearly from 1 at the source to 0 at the
/// muffled radius. Walls counts the boxes crossed by the straight line from the source to the listener. With
/// <see cref="SoundRooms"/>, Distance is the length of the way that the sound took and Walls counts the walls on it.
/// </summary>
public readonly record struct Hearing(bool Heard, float Distance, float Loudness, int Walls)
{
    /// <summary>The number of portals that the sound came through.</summary>
    public int Portals { get; init; }

    /// <summary>
    /// Where the sound seems to come from: the last portal on its way, or the noise itself. An agent can walk here to look.
    /// </summary>
    public Vector3 Apparent { get; init; }
}

/// <summary>
/// Deterministic sight, targeting and hearing for game AI inside a fixed tick.
/// These checks only read their arguments, so a replay reproduces every observation.
/// </summary>
public static partial class Perception
{
    /// <summary>
    /// Check whether an eye facing forward sees a target point: within range, inside the cone and with no
    /// occluder crossing the line between them. Boxes that contain the eye or the target do not occlude.
    /// </summary>
    public static Sighting Look(Vector3 eye, Vector3 forward, SightCone cone, Vector3 target,
        ReadOnlySpan<PhysicsBox> occluders)
    {
        var sighting = InCone(eye, forward, cone, target);
        if (sighting.Seen && Raycast(eye, target, occluders, out int index, out float fraction))
            sighting = new(SightResult.Occluded, sighting.Distance, sighting.Angle, index, eye + (target - eye) * fraction);
        Observer?.Looked(eye, forward, cone, target, sighting);
        return sighting;
    }

    private static Sighting InCone(Vector3 eye, Vector3 forward, SightCone cone, Vector3 target)
    {
        if (!Physics3D.Finite(eye) || !Physics3D.Finite(target) || !Physics3D.Finite(forward) || forward == Vector3.Zero)
            throw new ArgumentException("Expected a finite eye, target and non-zero forward direction.");
        var offset = target - eye;
        float distance = offset.Length();
        float angle = distance == 0 ? 0 : RigidMath.Atan2(RigidMath.Length(RigidMath.Cross(offset, forward)), RigidMath.Dot(offset, forward));
        if (distance > cone.Range) return new(SightResult.OutOfRange, distance, angle, -1, default);
        if (angle > cone.HalfAngle) return new(SightResult.OutsideView, distance, angle, -1, default);
        return new(SightResult.Seen, distance, angle, -1, default);
    }

    /// <summary>
    /// Choose the visible target closest to the center of the view, then the nearest, then the lowest ID.
    /// Returns null when no target is visible. Boxes containing either end are ignored as in <see cref="Look"/>.
    /// </summary>
    public static FocusTarget? Focus(Vector3 eye, Vector3 forward, SightCone cone, ReadOnlySpan<FocusTarget> candidates,
        ReadOnlySpan<PhysicsBox> occluders = default) =>
        Choose(eye, forward, cone, candidates, occluders, null, null);

    /// <summary>
    /// Choose by angle, distance and ID, testing visibility against the current rigid world.
    /// Set the filter to the layers that block sight, leaving out the targets' own colliders.
    /// </summary>
    public static FocusTarget? Focus(Vector3 eye, Vector3 forward, SightCone cone, ReadOnlySpan<FocusTarget> candidates,
        RigidWorld world, RigidFilter? blockers = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        return Choose(eye, forward, cone, candidates, default, world, blockers);
    }

    private static FocusTarget? Choose(Vector3 eye, Vector3 forward, SightCone cone, ReadOnlySpan<FocusTarget> candidates,
        ReadOnlySpan<PhysicsBox> occluders, RigidWorld? world, RigidFilter? blockers)
    {
        FocusTarget? best = null;
        (float Angle, float Distance, int Id) rank = default;
        foreach (var target in candidates)
        {
            var sight = InCone(eye, forward, cone, target.Position);
            var key = (sight.Angle, sight.Distance, target.Id);
            // Only a candidate that can replace the best visible one needs a line-of-sight test.
            if (!sight.Seen || (best.HasValue && key.CompareTo(rank) >= 0)) continue;
            if (world != null ? world.TestRay(eye, target.Position, blockers) : Raycast(eye, target.Position, occluders, out _, out _))
                continue;
            best = target;
            rank = key;
        }
        return best;
    }

    /// <summary>
    /// Check whether a listener hears a noise. Each box the sound passes through multiplies its radius by
    /// <paramref name="muffling"/>, so 0.5 halves the reach behind one wall and quarters it behind two.
    /// </summary>
    public static Hearing Listen(Vector3 ear, Noise noise, ReadOnlySpan<PhysicsBox> occluders, float muffling = .5f)
    {
        if (!(muffling >= 0 && muffling <= 1)) throw new ArgumentOutOfRangeException(nameof(muffling));
        if (!(noise.Radius >= 0) || !float.IsFinite(noise.Radius)) throw new ArgumentOutOfRangeException(nameof(noise));
        if (!Physics3D.Finite(ear) || !Physics3D.Finite(noise.Position))
            throw new ArgumentException("Expected finite positions.");
        float distance = Vector3.Distance(ear, noise.Position);
        int walls = Crossings(noise.Position, ear, occluders);
        float reach = noise.Radius * MathF.Pow(muffling, walls);
        float loudness = reach > 0 ? MathF.Max(0, 1 - distance / reach) : 0;
        var hearing = new Hearing(loudness > 0, distance, loudness, walls) { Apparent = noise.Position };
        Observer?.Listened(ear, noise, hearing);
        return hearing;
    }

    /// <summary>
    /// Check whether a listener hears a noise through the rooms of a level. The sound takes the loudest way: around
    /// corners through any number of portals, or straight through the walls.
    /// </summary>
    public static Hearing Listen(Vector3 ear, Noise noise, SoundRooms rooms)
    {
        ArgumentNullException.ThrowIfNull(rooms);
        if (!(noise.Radius >= 0) || !float.IsFinite(noise.Radius)) throw new ArgumentOutOfRangeException(nameof(noise));
        if (!Physics3D.Finite(ear) || !Physics3D.Finite(noise.Position)) throw new ArgumentException("Expected finite positions.");
        var hearing = rooms.Listen(ear, noise);
        Observer?.Listened(ear, noise, hearing);
        return hearing;
    }

    /// <summary>
    /// Find the first box crossed by the segment from one point to another. Returns its index and the
    /// fraction of the segment at which the line enters it. Boxes containing either end are skipped,
    /// so an agent standing against or inside a box still sees out of it.
    /// </summary>
    public static bool Raycast(Vector3 from, Vector3 to, ReadOnlySpan<PhysicsBox> boxes, out int index, out float fraction)
    {
        index = -1;
        fraction = float.PositiveInfinity;
        var delta = to - from;
        var path = new Physics3D.Path(delta);
        for (int i = 0; i < boxes.Length; i++)
        {
            Vector3 min = boxes[i].Min, max = boxes[i].Max;
            if (path.Misses(from, min, max) || !Enter(from, delta, min, max, out float t) || !(t < fraction)) continue;
            fraction = t;
            index = i;
        }
        if (index < 0) fraction = 1;
        return index >= 0;
    }

    private static int Crossings(Vector3 from, Vector3 to, ReadOnlySpan<PhysicsBox> boxes)
    {
        int count = 0;
        var delta = to - from;
        var path = new Physics3D.Path(delta);
        foreach (ref readonly var box in boxes)
        {
            Vector3 min = box.Min, max = box.Max;
            if (!path.Misses(from, min, max) && Enter(from, delta, min, max, out _)) count++;
        }
        return count;
    }

    // Slab test. A box counts only when the open segment passes through its interior and neither end lies inside.
    private static bool Enter(Vector3 from, Vector3 delta, Vector3 min, Vector3 max, out float enter)
    {
        enter = 0;
        if (Inside(from, min, max) || Inside(from + delta, min, max)) return false;
        float low = 0, high = 1;
        for (int axis = 0; axis < 3; axis++)
        {
            float d = delta[axis], p = from[axis];
            if (d == 0)
            {
                if (p <= min[axis] || p >= max[axis]) return false;
                continue;
            }
            float a = (min[axis] - p) / d, b = (max[axis] - p) / d;
            if (a > b) (a, b) = (b, a);
            low = MathF.Max(low, a);
            high = MathF.Min(high, b);
            if (low >= high) return false;
        }
        enter = low;
        return true;
    }

    private static bool Inside(Vector3 p, Vector3 min, Vector3 max) =>
        p.X > min.X && p.Y > min.Y && p.Z > min.Z && p.X < max.X && p.Y < max.Y && p.Z < max.Z;
}

/// <summary>
/// What an agent remembers about one target: where and when it last saw it. Copy the struct to checkpoint it.
/// </summary>
public record struct TargetMemory
{
    public bool Known { get; private set; }
    public Vector3 LastSeen { get; private set; }
    public int LastSeenTick { get; private set; }

    /// <summary>Record a sighting. A target that is not seen keeps its last known position.</summary>
    public void Observe(in Sighting sighting, Vector3 target, int tick)
    {
        if (!sighting.Seen) return;
        Known = true;
        LastSeen = target;
        LastSeenTick = tick;
    }

    /// <summary>Ticks since the last sighting, or int.MaxValue when the target was never seen.</summary>
    public readonly int Age(int tick) => Known ? tick - LastSeenTick : int.MaxValue;

    /// <summary>Whether the target was seen within the last <paramref name="ticks"/> ticks.</summary>
    public readonly bool Recalls(int tick, int ticks) => Age(tick) <= ticks;

    public void Forget() => this = default;
}
