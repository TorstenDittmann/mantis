using System.Numerics;

namespace MantisProject;

/// <summary>What a fighter can be asked to do. A mind or a player asks, and the fighter decides whether the moment allows it.</summary>
internal enum Act : byte { None, Light, Heavy, Dodge, Bash, Heal, Use, Taunt, SpecialA, SpecialB, SpecialC, SpecialD }

/// <summary>The situation in which an attack starts. A kind may own another move for the same button in each.</summary>
internal enum When : byte { Stand, Sprint, Guard, Dodge, Air }

/// <summary>One tick of will: a direction on the ground up to length one, a pace, where to look and what to do.</summary>
/// <param name="Move">World-space direction on XZ. Its length is the share of the pace's full speed.</param>
/// <param name="Face">A point to turn to, or null to face the way of the walk.</param>
/// <param name="Guard">Hold the shield or the blade up. The first ticks of a guard parry.</param>
/// <param name="Hold">The attack button that began this blow is still down, which charges a heavy blow.</param>
/// <param name="Climb">Reach for a ledge while moving into a wall.</param>
/// <param name="Grows">The button was held long enough that the light blow it began is to become a heavy one.</param>
internal readonly record struct Intent(Vector2 Move = default, Pace Pace = Pace.Walk, Vector3? Face = null, Act Act = Act.None, bool Guard = false, bool Hold = false, bool Climb = false, bool Grows = false);

internal enum Pace : byte { Walk, Run, Sprint }

/// <summary>What drives a foe.</summary>
internal interface IMind { Intent Think(Fighter self, World world); }

/// <summary>A pose that a cutscene lays over whatever the body does this tick. Without soles the feet stay the body's own.</summary>
internal readonly record struct Acting(Pose Pose, float Weight, Sole? Left = null, Sole? Right = null)
{
    /// <summary>How far a cloak that can be a pair of wings stands open, from 0 to 1.</summary>
    public float Wings { get; init; }
}
