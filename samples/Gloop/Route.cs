using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override Replay<PlayerCommand> CommandReplay { get; } = Route();

    /// <summary>The recorded run: from a tick on, the stick to the right and up, and whether the button is held.</summary>
    private static readonly (int Tick, int X, int Y, int Soft)[] Keys =
    [
        (0, 1, 0, 0), (83, 1, 0, 1), (194, 1, 1, 1), (212, 1, 0, 0), (405, 1, 0, 1), (452, 1, 1, 1), (483, 0, 1, 1), (592, -1, 1, 1), (623, -1, 0, 1),
        (672, -1, 0, 0), (784, -1, 0, 1), (824, -1, 0, 0), (835, -1, 0, 1), (875, -1, 0, 0), (992, -1, 0, 1), (1111, -1, 1, 1), (1143, 0, 1, 1),
        (1235, 1, 1, 1), (1263, 1, 0, 1), (1308, 1, 0, 0), (1483, 1, 0, 1), (1513, 1, -1, 1), (1530, 1, 0, 1), (1600, 1, -1, 1), (1663, 1, 0, 1),
        (1705, 1, -1, 1), (1736, 0, -1, 1), (1825, 0, 0, 0)
    ];

    private static Replay<PlayerCommand> Route()
    {
        List<ScheduledInput<PlayerCommand>> frames = [];
        int before = 0;
        for (int k = 0; k < Keys.Length; k++)
        {
            var (from, x, y, soft) = Keys[k];
            for (int tick = from; tick < (k + 1 < Keys.Length ? Keys[k + 1].Tick : Total); tick++)
            {
                frames.Add(new(tick + 1, new(x, y, Held: soft > 0 ? PlayerButtons.Jump : 0, Pressed: soft > before ? PlayerButtons.Jump : 0, Released: soft < before ? PlayerButtons.Jump : 0)));
                before = soft;
            }
        }
        return new([.. frames]);
    }

    private const int Total = 2325;
}
