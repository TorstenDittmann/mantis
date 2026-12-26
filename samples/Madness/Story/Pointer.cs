using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Shows in the world where the goal is: a pencilled arrow over it, at the rim of the picture when it is behind the player, and a ring round the thing itself.
/// A new goal shows large for a second and plainly for some more. Then the mark is a little quieter, and it steps back for whoever aims, reads or cannot act.
/// </summary>
internal sealed class Pointer
{
    /// <summary>One mark. <c>On</c> is how much of it shows, <c>Ring</c> how much of it is the ring at a thing within reach.</summary>
    public sealed class Mark { public Vector3 At, From; public float On, Was, Ring, Rung, Far; public bool Small, Here; public int Id; }

    private const int Fresh = 420, Asked = 540, Most = 7;
    private readonly List<Mark> _marks = []; private Goal? _goal; private int _now, _shown, _asked, _look; private Vector3 _stop; private float _rest;
    public IReadOnlyList<Mark> All => _marks;
    public void Reset() { _marks.Clear(); (_goal, _now, _shown, _asked, _look) = (null, 0, 0, -9999, 0); }
    /// <summary>The player asks what he was doing.</summary>
    public void Ask() => _asked = _now;
    /// <summary>How many times larger than usual the marks are: for a second, when the goal is new or he asked for it, so that the eye finds them once.</summary>
    public float Grown(float blend) { float t = Math.Clamp((_now - Max(_shown, _asked) - 1 + blend - 18) / 48, 0, 1); return 1 + .9f * (1 - t * t * (3 - 2 * t)); }

    public void Tick(World world, bool lost)
    {
        _now++; var goal = world.Goal; if (goal?.Text != _goal?.Text) { _shown = _now; _look = 0; } bool jump = goal?.Text != _goal?.Text || world.Cut; _goal = goal;
        foreach (var mark in _marks) (mark.From, mark.Was, mark.Rung, mark.Here) = (mark.At, mark.On, mark.Ring, false);
        float plain = Plain(world, lost); if (goal != null && plain > 0) Place(world, goal, plain, jump);
        foreach (var mark in _marks) if (!mark.Here) { mark.On = Max(0, mark.On - (jump ? .12f : .05f)); mark.Ring = Max(0, mark.Ring - .1f); }
        _marks.RemoveAll(m => !m.Here && m.On <= 0 && m.Was <= 0);
    }

    // How plainly the marks may show now, from 0 to 1.
    private float Plain(World world, bool lost)
    {
        var goal = world.Goal; int kind = world.Settings.Marks; bool asked = _now - _asked < Asked; if (goal == null || kind == 0 || kind == 1 && !asked) return 0;
        // The hands or the eyes are busy with the thing already, or nobody can do anything.
        if (world.Role is Examine or Compare or Kodak or Rescue or Taken or Shut or Learn || world.Role is Walk && world.Arms.Aiming) return 0;
        // What has to be found out stays a riddle until somebody is lost in it.
        if (goal.Riddle && !lost && !asked && world.Again == 0) return 0;
        bool fight = false; foreach (var being in world.Beings) if (being.Foe && !being.Dead && world.Hero.Flat(being.Feet) < 14) { fight = true; break; }
        return asked || _now - _shown < Fresh ? 1 : fight ? .76f : .82f;
    }

    private void Place(World world, Goal goal, float plain, bool jump)
    {
        var hero = world.Hero;
        if ((goal.Each?.Invoke(world) ?? (goal.At == null && goal.Handle == null ? world.Role.Marks(world) : null)) is { } each)
        {
            // Each of several things has its own mark. The nearest ones count.
            int id = 0; foreach (var (at, n) in each.Select((p, i) => (p, i)).OrderBy(p => Vector3.DistanceSquared(p.p, hero.Eye)).Take(Most).ToArray()) Set(n, at, id++ == 0 ? plain : MathF.Max(.76f * MathF.Min(1, plain), plain * .85f), true, Vector3.Distance(at, hero.Eye), id == 1 && world.Role is Walk && world.Level.Handles.Exists(h => Vector3.DistanceSquared(h.At, at) < .1f && h.Open(world) && Vector3.Distance(at, hero.Eye) < h.Reach * 1.15f)); return;
        }
        var handle = goal.Handle != null ? world.Level.Handle(goal.Handle) : null; if ((handle?.At ?? goal.At) is not { } end) return;
        // A place on the ground is marked where the eyes look for it.
        if (handle == null) { if (_look == 0 || Vector3.DistanceSquared(_stop, end) > .01f) { var floor = world.Level.Floor(end, .6f, 1.2f); _rest = Abs(floor.Y - end.Y) < .45f ? 1.35f : 0; _stop = end; } end.Y += _rest; }
        float left = hero.Flat(end); bool reach = handle != null && Vector3.Distance(hero.Eye, handle.At) < handle.Reach * 1.15f; if (_look-- <= 0) { _look = 30; _over = Way(world, goal, end); }
        if (handle == null && left < 2.4f && Abs(end.Y - hero.Eye.Y) < 3) return;
        var at0 = _over is { } on && !reach ? on : end; Set(100, at0, plain, false, left, reach && world.Role is Walk);

        void Set(int id, Vector3 at, float on, bool small, float far, bool ring)
        {
            var mark = _marks.Find(m => m.Id == id && m.Small == small); if (mark == null) _marks.Add(mark = new() { Id = id, Small = small, At = at, From = at }); else if (jump && mark.On < .05f) (mark.At, mark.From) = (at, at);
            // It glides from one turn of the way to the next.
            float step = Vector3.Distance(mark.At, at); mark.At = step > 60 || step < .02f ? at : Vector3.Lerp(mark.At, at, small ? .5f : .14f); (mark.Here, mark.Far) = (true, far); mark.On += Math.Clamp(on - mark.On, -.03f, .08f); mark.Ring = Math.Clamp(mark.Ring + (ring ? .1f : -.1f), 0, 1);
        }
    }

    // The last turn of the way that he can see from here, when the goal itself stands behind walls: the door first, and then what lies beyond it.
    private Vector3? _over;
    private static Vector3? Way(World world, Goal goal, Vector3 end)
    {
        if (world.Role is not Walk and not Flee || world.Level.Sees(world.Hero.Eye, end + Exact.Scale(world.Hero.Eye - end, .06f)) || goal.Way == null && world.Hero.Flat(end) is < 6 or > 90) return null;
        var way = Clue.Route(world, goal, end); int at = 0; while (at < way.Length && world.Hero.Flat(way[at]) < 1.6f) at++; if (at >= way.Length) return null;
        for (int next = at + 1; next < way.Length && world.Level.Sees(world.Hero.Eye, way[next] + new Vector3(0, 1.35f, 0)); next++) at = next;
        return Vector3.DistanceSquared(way[at], end) < 1 ? null : way[at] + new Vector3(0, 1.35f, 0);
    }

    // ---- On the picture

    /// <summary>Where a point stands on the picture, and the angle toward it when it had to be moved to the rim. The angle is null inside.</summary>
    public static (Vector2 At, float? Turn) On(in CameraPose pose, float w, float h, Vector3 point)
    {
        var ahead = Vector3.Normalize(pose.Target - pose.Eye); var side = Vector3.Cross(ahead, Vector3.UnitY); side = side.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(side); var up = Vector3.Cross(side, ahead);
        var way = point - pose.Eye; float x = Vector3.Dot(way, side), y = Vector3.Dot(way, up), z = Vector3.Dot(way, ahead); var (s, c) = SinCos(pose.Roll); (x, y) = (x * c - y * s, x * s + y * c);
        float wide = w * .44f, high = h * .37f, scale = h / 2 / Tan(pose.FieldOfView / 2); var middle = new Vector2(w / 2, h * .48f);
        if (z > .05f) { var at = new Vector2(x, -y) * scale / z; float over = Sqrt(at.X * at.X / (wide * wide) + at.Y * at.Y / (high * high)); if (over <= 1) return (new(w / 2 + at.X, h / 2 + at.Y), null); }
        // What is behind goes to the lower rim, so that one turns round and does not look up.
        var to = new Vector2(x, -y - Min(0, z) * .7f); if (to.LengthSquared() < 1e-6f) to = Vector2.UnitY; float rim = Sqrt(to.X * to.X / (wide * wide) + to.Y * to.Y / (high * high)); to /= rim; return (middle + to, Atan2(to.Y, to.X));
    }
}
