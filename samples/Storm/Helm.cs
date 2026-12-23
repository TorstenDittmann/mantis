using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>The recorded trip home. One letter holds the wheel for ten ticks, from a (hard to port) over m (straight) to y (hard to starboard).</summary>
internal static class Helm
{
    private const string Wheel = "mmmmmmmmmmmnooooonnmmnoooooooooqqoopppnihhgfedddffffghgffedccbaabbbceeffedpqrsrqqprstttuuutttsssrqqqqqqqqmoqqplllmnnnnmmmmnooopqrqppqrssrqqqqrtvnkjkkjiiihgggffeefghijjjhhhgfeeeklihhihooonmmmmpooooommmmmmmnnmpppoooonnnnnmkhiihhggghgghhhiihfeffgfeefghiijjklkkmmmmnmlkllkk";

    // The buoyancy panel is open while the boat works through the first big waves.
    private const int GaugeOn = 420, GaugeOff = 700;

    public static Replay<PlayerCommand> Replay() => new([.. Wheel.SelectMany((letter, i) => Enumerable.Range(0, 10).Select(k =>
        new ScheduledInput<PlayerCommand>(1 + 10 * i + k, new(MoveX: (letter - 'm') / 12.0, MoveY: 1, Pressed: 1 + 10 * i + k is GaugeOn or GaugeOff ? PlayerButtons.Use : 0)))), new(10 * Wheel.Length + 200, default)]);
}
