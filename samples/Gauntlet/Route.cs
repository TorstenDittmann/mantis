using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>The recorded crossing: which way the explorer walks and for how many ticks. Nothing here looks at the world.</summary>
internal static class Route
{
    private static readonly (int Ticks, int Right, int Up)[] Legs =
    [
        (20, 0, 0), (11, 1, 1), (36, 0, 1), (82, 1, 0), (12, -1, -1), (19, 0, -1), (9, 1, -1), (1, 0, -1), (98, 1, 0), (118, 0, 0),
        (14, 1, 0), (75, 0, 0), (5, 1, 1), (3, 1, 0), (87, 0, 0), (32, 1, 0), (5, 0, 1), (3, -1, 1), (48, 0, 1), (65, 1, 0),
        (4, 0, -1), (3, -1, -1), (30, 0, -1), (54, 1, 0), (11, 0, -1), (78, 1, 0), (18, 0, 0), (12, 1, 0), (75, 0, 0), (16, 1, 1),
        (18, 1, 0), (31, 0, 0), (51, 1, 0), (65, 0, 0), (104, 1, 0),
    ];

    public static Replay<PlayerCommand> Record()
    {
        var commands = new List<ScheduledInput<PlayerCommand>>();
        int tick = 0;
        foreach (var (ticks, right, up) in Legs)
            for (int i = 0; i < ticks; i++) commands.Add(new(++tick, new(MoveX: right, MoveY: up)));
        return new([.. commands]);
    }
}
