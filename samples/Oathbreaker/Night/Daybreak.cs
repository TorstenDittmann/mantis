using System.Numerics;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The sun over the last fight. It is a part of the rules: it rises by the tick once the story knows "dawn", and whoever fights
/// may ask whether daylight reaches a point. The picture reads the same sun.
/// </summary>
internal sealed class Daybreak
{
    private const int Opens = 560, Climbs = 75 * 60;
    // Both endings play later in the morning, when the light from the rose window has reached the place where he kneels.
    private const float Late = 1.4f;
    private int _since;

    /// <summary>From 0, night, to 1, full morning, and on to the late morning of the endings, now and one tick ago.</summary>
    public float Up { get; private set; }
    public float Before { get; private set; }

    /// <summary>Where the sun stands. It begins flat behind the throne and climbs, so the patch of light creeps from the doors toward the throne.</summary>
    public static Vector3 ToSun(float up)
    {
        float rise = (3.5f + 24 * up) * PI / 180, turn = up > 1 ? PI - .035f : Atan2(Layout.ToDawn.X, Layout.ToDawn.Z) - .10f * up; return new(Sin(turn) * Cos(rise), Sin(rise), Cos(turn) * Cos(rise));
    }

    public void Reset() { (_since, Up, Before) = (0, 0, 0); if (Studio.Dawn is { } up) { Up = Before = up; _since = -1; } }

    public void Tick(World world)
    {
        Before = Up; if (_since >= 0 && world.Facts.Contains("dawn")) { _since++; Up = _since < Opens ? .5f * _since / Opens : Min(1, .5f + .5f * (_since - Opens) / Climbs); }
        if (world.Staged?.Name is "mercy" or "sun" || world.Facts.Contains("radu-freed")) Before = Up = Late;
        // At the end he only smoulders.
        bool late = Up > 1; if (Up < .12f || world.Tick % (late ? 15 : 5) != 0) return;
        foreach (var foe in world.Foes) if (foe.Alive && foe.Feet.Z < Layout.HallSouth && Touches(world.Level, foe.Joint(Rig.Head).Position)) world.Say("burn", foe.Joint(world.Tick % 10 == 0 ? Rig.Head : Rig.Chest).Position, default, late ? .3f : .8f, foe.Id);
    }

    /// <summary>Whether daylight reaches a point in the great hall: through the rose window or a hole in the vault, and past the pillars that still stand.</summary>
    public bool Touches(Level level, Vector3 at)
    {
        if (Up < .12f || at.Z > Layout.HallSouth || at.Z < Layout.HallNorth) return false;
        var to = ToSun(Up); float wall = (Layout.HallNorth - at.Z) / to.Z, roof = (Layout.HallTall - at.Y) / to.Y;
        if (wall < roof)
        {
            var through = at + to * wall - Layout.RoseWindow; if (through.X * through.X + through.Y * through.Y > Layout.RoseRadius * Layout.RoseRadius) return false;
        }
        else
        {
            var through = at + to * roof; bool open = false; foreach (var hole in level.Holes) open |= through.X > hole.Min.X && through.X < hole.Max.X && through.Z > hole.Min.Z && through.Z < hole.Max.Z; if (!open) return false;
        }
        return Effects.Hit(level, at, to, Min(wall, roof) - 1) == null;
    }
}
