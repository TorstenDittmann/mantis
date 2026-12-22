using System.Numerics;

namespace MantisProject;

/// <summary>What a fighter can be asked to do. A mind or a player asks, and the fighter decides whether the moment allows it.</summary>
internal enum Act : byte { None, Light, Heavy, Dodge, Bash, Heal, Use, Taunt, SpecialA, SpecialB, SpecialC, SpecialD }

/// <summary>One tick of will: a direction on the ground up to length one, a pace, where to look and what to do.</summary>
/// <param name="Move">World-space direction on XZ. Its length is the share of the pace's full speed.</param>
/// <param name="Face">A point to turn to, or null to face the way of the walk.</param>
/// <param name="Guard">Hold the shield or the blade up. The first ticks of a guard parry.</param>
/// <param name="Hold">The attack button is still down, which charges a heavy blow.</param>
internal readonly record struct Intent(Vector2 Move = default, Pace Pace = Pace.Walk, Vector3? Face = null, Act Act = Act.None, bool Guard = false, bool Hold = false);

internal enum Pace : byte { Walk, Run, Sprint }

/// <summary>What drives a foe.</summary>
internal interface IMind { Intent Think(Fighter self, World world); }

/// <summary>A pose that a cutscene lays over whatever a body does, by weight. Without soles the feet keep their own gait.</summary>
internal readonly record struct Acting(Pose Pose, float Weight, Sole? Left = null, Sole? Right = null);
