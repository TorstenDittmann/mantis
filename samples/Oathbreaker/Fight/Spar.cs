using System.Globalization;
using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Test fights inside the game. OATH_SPAR=knight:2:.5 puts two knights of half skill before the player instead of the cast, and
/// OATH_BOT=.8 lets a bot of that skill play the player.
/// </summary>
internal static class Spar
{
    private static readonly string[]? Foes = Environment.GetEnvironmentVariable("OATH_SPAR")?.Split(':');
    private static readonly string? Skill = Environment.GetEnvironmentVariable("OATH_BOT");
    private static Bot? _bot;
    private static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>A brother as a test needs one: strong, and slow enough to read.</summary>
    public static Kind Partner() => Swordsman.Kind with
    {
        Name = "partner", Health = 230, Stance = 100, Flasks = 0, Run = 3.4f, StaminaBack = 30, StanceBack = 7,
        Moves = Swordsman.Kind.Moves.ToDictionary(m => m.Key, m => m.Value.Cuts.Length == 0 ? m.Value : m.Value.Stretch(m.Key is "cut2" or "cut3" ? 1.45f : 1.9f))
    };

    public static void Place(World world)
    {
        _bot = Skill == null ? null : new(Number(Skill), 5); if (Foes == null) return;
        world.Foes.Clear(); int count = Foes.Length > 1 ? int.Parse(Foes[1]) : 1; float skill = Foes.Length > 2 ? Number(Foes[2]) : .5f; var kind = Sheet.Kinds[Foes[0]]();
        for (int i = 0; i < count; i++)
        {
            var side = new Vector3(MathF.Cos(world.Hero.Yaw), 0, -MathF.Sin(world.Hero.Yaw)) * (i - (count - 1) / 2f) * 2.4f;
            world.Foes.Add(new($"spar{i}", world.Hero.Feet + world.Hero.Heading * 6 + side, world.Hero.Yaw + MathF.PI, kind) { Mind = skill < 0 ? null : new Bot(skill, (uint)i + 11) });
        }
    }

    public static bool Playing => _bot != null;
    public static Intent? Play(World world) => _bot?.Think(world.Hero, world);
}
