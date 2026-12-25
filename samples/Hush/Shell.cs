using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Everything that claws can hold on to, as one closed surface: walls, floors, ceilings, stairs and large furniture. It
/// answers one question, how far away the surface is and which way is out, and that is all a climber needs to know.
/// </summary>
internal sealed class Shell
{
    private static readonly PhysicsBox Threshold = House.Walls.First(w => w.Holes.Any(h => h.Name == "front")).Box(-1, 1, 0, 2.8f);
    private static readonly PhysicsBox[] Still = [.. House.Masonry, .. House.Panes, .. House.Slabs, .. House.Rails, .. Furnishing.Solids.Where(b => b.HalfSize.X + b.HalfSize.Z > .12f).Select(Full), Threshold];
    private static readonly (Vector3 Center, Vector3 Half, Quaternion Turn)[] Stairs = [.. House.Ramps.Select(Slope)];
    private readonly List<PhysicsBox> _boxes = [.. Still];

    /// <summary>Nothing crawls under a table. The camera would have to follow.</summary>
    private static PhysicsBox Full(PhysicsBox box)
    {
        float floor = box.Center.Y > House.Upper ? House.Upper : 0;
        return box.Min.Y - floor is > 0 and < 1.1f ? PhysicsBox.FromBounds(box.Min with { Y = floor }, box.Max) : box;
    }

    /// <summary>A stair as a tilted slab.</summary>
    private static (Vector3, Vector3, Quaternion) Slope(WalkRamp ramp)
    {
        float run = ramp.Max.Y - ramp.Min.Y, slope = ramp.Gradient.Y, length = run * MathF.Sqrt(1 + slope * slope) / 2;
        var middle = new Vector3((ramp.Min.X + ramp.Max.X) / 2, ramp.BaseHeight + run / 2 * slope, (ramp.Min.Y + ramp.Max.Y) / 2);
        return (middle - Scale(ramp.Normal, .1f), new((ramp.Max.X - ramp.Min.X) / 2, .1f, length), Arc(Vector3.UnitY, ramp.Normal, Vector3.UnitX));
    }

    /// <summary>Doors come and go, and so does what fell from the ceiling.</summary>
    public void Gather(IEnumerable<PhysicsBox> loose)
    {
        _boxes.RemoveRange(Still.Length, _boxes.Count - Still.Length);
        _boxes.AddRange(loose);
    }

    /// <summary>The distance to a box and the way out of it. Inside, the distance is negative.</summary>
    private static float Out(Vector3 p, Vector3 half, out Vector3 normal)
    {
        Vector3 v = p, q = new(Math.Clamp(p.X, -half.X, half.X), Math.Clamp(p.Y, -half.Y, half.Y), Math.Clamp(p.Z, -half.Z, half.Z));
        v -= q;
        float d = Dot(v, v);
        if (d > 1e-10f) { d = MathF.Sqrt(d); normal = Scale(v, 1 / d); return d; }
        float x = half.X - MathF.Abs(p.X), y = half.Y - MathF.Abs(p.Y), z = half.Z - MathF.Abs(p.Z);
        if (y <= x && y <= z) { normal = new(0, p.Y < 0 ? -1 : 1, 0); return -y; }
        if (x <= z) { normal = new(p.X < 0 ? -1 : 1, 0, 0); return -x; }
        normal = new(0, 0, p.Z < 0 ? -1 : 1);
        return -z;
    }

    /// <summary>The closest surface within a reach. Returns its distance, or the reach if there is none.</summary>
    public float Near(Vector3 p, out Vector3 normal, float reach = 3)
    {
        float best = reach;
        normal = Vector3.UnitY;
        foreach (ref readonly var box in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_boxes))
        {
            var local = p - box.Center;
            if (MathF.Abs(local.X) - box.HalfSize.X >= best || MathF.Abs(local.Y) - box.HalfSize.Y >= best || MathF.Abs(local.Z) - box.HalfSize.Z >= best) continue;
            float d = Out(local, box.HalfSize, out var n);
            if (d < best) (best, normal) = (d, n);
        }
        foreach (ref readonly var stair in Stairs.AsSpan())
        {
            float d = Out(Rotate(p - stair.Center, Back(stair.Turn)), stair.Half, out var n);
            if (d < best) (best, normal) = (d, Rotate(n, stair.Turn));
        }
        return best;
    }

    /// <summary>The way out of everything within reach of a ball, the closest counting most. This turns a body smoothly around a corner.</summary>
    public Vector3 Lean(Vector3 p, float radius, float reach, Vector3 otherwise)
    {
        var sum = Vector3.Zero;
        void Add(float d, Vector3 n)
        {
            float share = 1 - (d - radius) / reach;
            if (share <= 0) return;
            share = MathF.Min(share, 1.2f);
            // Tiles of one wall count once.
            float same = MathF.Max(0, Dot(sum, n));
            sum += Scale(n, MathF.Max(0, share * share - same));
        }
        foreach (ref readonly var box in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_boxes))
        {
            var local = p - box.Center;
            float all = radius + reach;
            if (MathF.Abs(local.X) - box.HalfSize.X >= all || MathF.Abs(local.Y) - box.HalfSize.Y >= all || MathF.Abs(local.Z) - box.HalfSize.Z >= all) continue;
            Add(Out(local, box.HalfSize, out var n), n);
        }
        foreach (ref readonly var stair in Stairs.AsSpan())
        {
            float d = Out(Rotate(p - stair.Center, Back(stair.Turn)), stair.Half, out var n);
            if (d < radius + reach) Add(d, Rotate(n, stair.Turn));
        }
        return Unit(sum, otherwise);
    }

    /// <summary>Push a ball out of whatever it is in.</summary>
    public Vector3 Free(Vector3 p, float radius)
    {
        for (int i = 0; i < 5; i++)
        {
            float d = Near(p, out var n, radius);
            if (d >= radius - 1e-4f) break;
            p += Scale(n, radius - d);
        }
        return p;
    }

    /// <summary>How far a ball gets along a direction before it touches something.</summary>
    public float Cast(Vector3 from, Vector3 along, float most, float radius)
    {
        float t = 0;
        for (int i = 0; i < 40 && t < most; i++)
        {
            float d = Near(from + Scale(along, t), out _, 3) - radius;
            if (d < .01f) return t;
            t += MathF.Max(d, .02f);
        }
        return MathF.Min(t, most);
    }
}

/// <summary>
/// The body of the player: a ball at the shoulders that keeps to the surface, and one at the hips that follows it. Nothing
/// here knows about floors or ceilings. Down is wherever the claws are.
/// </summary>
internal sealed class Climber(Shell shell)
{
    public const float Size = .32f, Long = .82f;
    /// <summary>The shoulders and the hips.</summary>
    public Vector3 At, Hips, Velocity;
    public Vector3 Up = Vector3.UnitY, Ahead = new(0, 0, -1);
    public bool Flies;
    public int Flight;
    private Vector3 _land;
    /// <summary>How hard it landed in this tick, or zero.</summary>
    public float Landed { get; private set; }

    public void Put(Vector3 at, Vector3 up, Vector3 ahead)
    {
        (Up, Ahead, Velocity, Flies) = (up, Unit(Along(ahead, up), new(0, 0, -1)), default, false);
        At = shell.Free(at + Scale(up, Size), Size);
        Hips = shell.Free(At - Scale(Ahead, Long), Size);
    }

    /// <summary>The middle of the body on the surface, for the picture.</summary>
    public Vector3 Ground => Scale(At + Hips, .5f) - Scale(Up, Size);
    public Vector3 Spine => Unit(At - Hips, Ahead);
    public float Speed => Length(Velocity);

    /// <param name="wish">Where to go, along the surface, in meters a second.</param>
    public void Step(Vector3 wish, float grip)
    {
        Landed = 0;
        const float dt = ProjectGame.Dt;
        if (Flies) { Fly(); return; }
        wish = Along(wish, Up);
        var change = wish - Velocity;
        Velocity += Shorten(change, grip * dt);
        Velocity = Along(Velocity, Up);
        var was = At;
        At += Scale(Velocity, dt);
        At = shell.Free(At, Size);
        float d = shell.Near(At, out var n, 1.2f);
        if (d > Size)
        {
            if (d >= 1.1f) { Let(Scale(Velocity, 1)); return; }
            // Pull it back around the edge it just crossed.
            At -= Scale(n, MathF.Min(d - Size, .14f));
        }
        var up = shell.Lean(At, Size, .16f, Up);
        Up = Unit(Lerp(Up, up, .24f), up);
        // What a wall took from the speed is gone.
        var moved = Scale(At - was, 1 / dt);
        if (Length(Velocity) > .3f) Velocity = Scale(Velocity, MathF.Min(1, .25f + Length(moved) / Length(Velocity)));
        Follow();
        if (Length(Velocity) > .25f) Ahead = Unit(Along(Lerp(Ahead, Unit(Velocity, Ahead), .2f), Up), Ahead);
        else Ahead = Unit(Along(Ahead, Up), Spine);
    }

    /// <summary>The hips come after the shoulders and keep to the surface as well.</summary>
    private void Follow()
    {
        var back = Unit(Hips - At, Scale(Ahead, -1));
        // Turning on the spot swings the hips around.
        back = Unit(Lerp(back, Scale(Ahead, -1), .16f), back);
        Hips = At + Scale(back, Long);
        Hips = shell.Free(Hips, Size * .9f);
        float d = shell.Near(Hips, out var n, 1);
        if (d > Size && !Flies) Hips -= Scale(n, MathF.Min(d - Size, .12f));
        back = Unit(Hips - At, back);
        Hips = At + Scale(back, Long);
    }

    /// <summary>Leave the surface.</summary>
    public void Let(Vector3 velocity, Vector3? land = null)
    {
        (Flies, Flight, Velocity) = (true, 0, velocity);
        _land = land ?? Vector3.UnitY;
    }

    public const float Gravity = 7;

    private void Fly()
    {
        Flight++;
        const float dt = ProjectGame.Dt;
        Velocity += new Vector3(0, -Gravity * dt, 0);
        At += Scale(Velocity, dt);
        Up = Unit(Lerp(Up, _land, .13f), _land);
        Ahead = Unit(Along(Lerp(Ahead, Unit(Velocity, Ahead), .2f), Up), Ahead);
        float d = shell.Near(At, out var n, 1);
        Hips = shell.Free(At + Scale(Unit(Lerp(Unit(Hips - At, Scale(Ahead, -1)), Scale(Ahead, -1), .14f), Scale(Ahead, -1)), Long), Size * .8f);
        if (d > Size) return;
        // The surface it jumped from does not count.
        if (Dot(Velocity, n) > 0 && Flight < 12) { At = shell.Free(At, Size); return; }
        Landed = MathF.Max(.1f, -Dot(Velocity, n));
        At = shell.Free(At, Size);
        (Flies, _land) = (false, n);
        Up = Unit(Lerp(Up, n, .5f), n);
        Velocity = Scale(Along(Velocity, n), .35f);
        Follow();
    }
}
