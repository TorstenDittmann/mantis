using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The torch falls on a carved wall, and the carving begins to move: the player lives through a part of the Old Ones' history. A stand-in that waits
/// before the wall. Carvings makes each of the four a small game: "coming", "rebellion", "wars" and "cold".
/// </summary>
internal sealed class Remember(string history, float seconds = 20) : Role
{
    private int _ticks;
    public string History => history;
    public float Share => _ticks / (seconds * 60);
    public override void Begin(World world) => world.Say("remember", world.Hero.Eye, what: history);
    public override void Tick(World world, in PlayerCommand command) { Turn(world, command); if (++_ticks < seconds * 60) return; world.Know($"walls.{history}"); world.Be(new Walk()); }
    public override IEnumerable<(string, string)> Prompts(World world) => [("look", $"The wall moves: {history}  {(int)(Share * 100)} %")];
}
