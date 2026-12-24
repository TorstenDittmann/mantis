using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The player is an Old One: taller, slower to turn, five eyes, wings. A stand-in that walks like a man from higher up. Creatures makes the body.</summary>
internal sealed class Elder : Role
{
    private readonly Walk _legs = new(2.4f);
    public override void Begin(World world) => _legs.Begin(world);
    public override void Tick(World world, in PlayerCommand command) => _legs.Tick(world, command);
    public override CameraPose Eyes(World world) => base.Eyes(world) with { FieldOfView = 1.55f };
    public override IEnumerable<(string, string)> Prompts(World world) => _legs.Prompts(world);
    public override PlayerCommand Guide(World world) => _legs.Guide(world);
}
