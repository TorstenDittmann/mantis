using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The torch falls on a carved wall, and the carving begins to move: the player lives through a part of the Old Ones' history, "coming", "rebellion",
/// "wars" or "cold". Whoever is in the halls stands still meanwhile, and the player comes back to where the eyes left the wall.
/// </summary>
internal sealed class Remember(string history, float seconds = 20) : Role
{
    private int _ticks; private readonly List<Being> _others = []; private Vector3 _feet; private double _yaw; private bool _lit; private Air _air; private History? _game;
    public string Which => history;
    /// <summary>The game inside the wall, or null for a history that is still a stand-in.</summary>
    public History? Game => _game;
    public override void Begin(World world)
    {
        var hero = world.Hero; (_feet, _yaw, _lit, _air) = (hero.Feet, hero.Yaw, hero.Lit, world.Air); world.Say("remember", hero.Eye, what: history);
        _game = history switch { "coming" => new Coming(Memory.Coming), "rebellion" => new Rebellion(Memory.Rebellion), "wars" => new Wars(Memory.Wars), "cold" => new Cold(Memory.Cold), _ => null }; if (_game == null) return;
        _others.AddRange(world.Beings); world.Beings.Clear(); world.Blow(new() { Deep = 1, Wind = default, Gusts = 0, Drift = 0, Mist = .12f, Cold = 2 }, 0); _game.Begin(world);
    }
    public override void Tick(World world, in PlayerCommand command)
    {
        if (_game == null) { Turn(world, command); if (++_ticks < seconds * 60) return; }
        else { _game.Tick(world, command); if (!_game.Over) return; world.Beings.Clear(); world.Beings.AddRange(_others); world.Blow(_air, 0); world.Hero.Place(world, _feet, _yaw); world.Hero.Lit = _lit; }
        world.Know($"walls.{history}"); world.Say("remember-end", world.Hero.Eye, what: history); world.Be(new Walk());
    }
    public override CameraPose Eyes(World world) => _game?.Eyes(world) ?? base.Eyes(world);
    public override void Draw(Scene scene, World world, in Sight sight) => _game?.Draw(scene, world, sight);
    public override PlayerCommand Guide(World world) => _game?.Guide(world) ?? default;
    public override IEnumerable<(string, string)> Prompts(World world) => _game?.Prompts(world) ?? [("look", $"The wall moves: {history}  {(int)(_ticks / (seconds * .6f))} %")];
}
