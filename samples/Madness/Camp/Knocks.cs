using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The torch dies in his hand. He walks on in the dark if he likes, and hears what is there. Each knock on the torch gives him a glimpse, and the third brings it back.
/// Whoever does nothing sees a little after three seconds, reads what to press after five, and gets the light back after eleven.
/// </summary>
internal sealed class Knocks(Hollow hollow) : Walk
{
    private int _age, _glimpse, _again; private const PlayerButtons Any = PlayerButtons.Use | PlayerButtons.Fire;
    /// <summary>How often he has knocked.</summary>
    public int Count { get; private set; }
    /// <summary>It burns again.</summary>
    public bool Over { get; private set; }
    public override void Tick(World world, in PlayerCommand command)
    {
        base.Tick(world, command with { Pressed = command.Pressed & ~Any, Held = command.Held & ~Any }); if (Over) return; if (_age++ == 0) Click(1); if (_again > 0) _again--;
        // Two knocks in a quarter of a second are one.
        if (_age > 40 && _again == 0 && (command.Pressed & Any) != 0) { Count++; _again = 14; _glimpse = Count == 1 ? 5 : 9; world.Hero.Shake = MathF.Max(world.Hero.Shake, .05f); Click(1); }
        world.Hero.Lit = _glimpse-- > 0 || _age is > 4 and < 8 or > 13 and < 15; hollow.Used = Math.Clamp((_age - 120) / 120f, 0, 1);
        if (Count > 2 && _age > 150 && _again == 0 || _age > 660) { Over = world.Hero.Lit = true; hollow.Used = 0; Click(1); }
        void Click(float loud) => world.Say("click", world.Hero.Eye, default, loud, "hero");
    }
    public override void End(World world) { base.End(world); world.Hero.Lit = true; hollow.Used = 0; }
    public override IEnumerable<(string, string)> Prompts(World world) => _age > 300 || Count > 0 ? [("use", "Knock on the torch")] : [];
    public override PlayerCommand Guide(World world) => _age > 340 && _age % 24 == 0 ? new(Pressed: PlayerButtons.Use) : default;
}
