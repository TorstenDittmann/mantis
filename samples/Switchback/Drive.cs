using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recorded drive, and the rival that ships with the game. Each entry holds the controls for some ticks. The entries are
/// data, not a pilot: nothing here looks at the world.
/// </summary>
internal static class Drive
{
    private const PlayerButtons Boost = PlayerButtons.Sprint, Slide = PlayerButtons.Jump;

    // Ticks, throttle and steering in tenths, and the buttons.
    private static readonly (int Ticks, int Throttle, int Steer, PlayerButtons Held)[] Legs =
    [
        (90, 0, 0, 0), (125, 10, 0, Boost), (5, 5, 0, Boost), (15, 5, 0, 0), (70, 10, 0, 0), (5, 5, 0, 0), (15, 10, 0, 0), (5, 5, 0, 0),
        (10, 10, 0, 0), (15, -10, 0, 0), (15, 0, 0, 0), (5, 0, -1, 0), (25, 5, -1, 0), (5, 10, -1, 0), (5, 10, -2, 0), (10, 10, -1, 0),
        (10, 10, 0, 0), (10, 10, -3, 0), (20, 10, -2, 0), (25, 5, -1, 0), (5, 5, 0, 0), (5, 5, -1, 0), (15, 10, -1, 0), (5, 10, 0, 0),
        (10, 10, -1, 0), (65, 10, 0, 0), (15, 5, 0, 0), (5, 10, 0, 0), (5, 5, 0, 0), (5, 5, -1, 0), (5, 5, 0, 0), (5, 10, 0, 0), (5, 5, 0, 0),
        (5, 10, 0, 0), (5, 5, 0, 0), (110, 10, 0, 0), (15, 10, 1, 0), (15, 10, 0, 0), (5, 10, -1, 0), (10, 10, 0, 0), (5, 10, -1, 0), (40, 10, 0, 0),
        (10, 10, 1, 0), (15, 10, 0, 0), (5, 10, -1, 0), (15, 10, 0, 0), (5, 10, -1, 0), (5, 10, 0, 0), (15, 10, -1, 0), (10, 10, 0, 0),
        (10, 10, 1, 0), (20, 10, 0, 0), (5, 10, 1, 0), (10, 10, 0, 0), (5, -10, 0, 0), (15, 0, 0, 0), (5, 5, 0, 0), (5, 5, 1, 0), (10, 5, 0, 0),
        (45, 5, 1, 0), (10, 5, 0, 0), (10, 5, 2, 0), (5, 10, 2, 0), (20, 5, 2, 0), (5, 10, 2, 0), (10, 5, 2, 0), (30, 5, 1, 0), (5, 5, 0, 0),
        (40, 5, 1, 0), (5, 0, 1, 0), (5, 5, 0, 0), (20, 5, 1, 0), (10, 10, 1, 0), (10, 10, 1, Boost), (20, 10, 2, Boost), (25, 10, 1, Boost),
        (5, 5, 1, Boost), (5, 5, 0, Boost), (10, 0, 0, Boost), (10, 0, 0, 0), (25, 5, 0, 0), (20, 10, 0, 0), (5, 10, -1, 0), (45, 10, 0, 0),
        (10, 10, 1, 0), (10, 10, 0, 0), (15, 10, 1, 0), (150, 10, 0, 0), (5, 10, -1, 0), (5, 10, 0, 0), (5, 5, 0, 0), (5, 5, -1, 0), (5, 5, 0, 0),
        (5, 5, -1, 0), (5, 5, 0, 0), (5, 5, -1, 0), (5, 5, 0, 0), (5, 5, -1, 0), (10, 5, 0, 0), (25, 10, 0, 0), (5, 10, -1, 0), (20, 10, 0, 0),
        (15, -10, 0, 0), (15, 0, 1, 0), (20, 5, 1, 0), (5, 10, 0, 0), (5, 5, 1, 0), (5, 5, 0, 0), (15, 5, 1, 0), (5, 10, 1, 0), (5, 5, 1, 0),
        (20, 5, 0, 0), (15, 5, -1, 0), (10, 10, -2, 0), (45, 5, -2, 0), (10, 10, -2, 0), (10, 5, -2, 0), (5, 10, -2, 0), (5, 10, -1, 0),
        (10, 10, 0, 0), (10, 5, 1, 0), (5, 10, 2, 0), (5, 5, 2, 0), (5, 10, 1, 0), (40, 5, 1, 0), (10, 10, 0, 0), (15, 5, 0, 0), (5, 10, -1, 0),
        (35, 10, 0, 0), (35, 10, 0, Boost), (10, 5, 0, Boost), (5, 0, 0, Boost), (15, 0, 0, 0), (50, 5, 0, 0), (45, 10, 0, 0), (45, 10, 10, Slide),
        (110, 10, 0, 0), (45, 10, 0, Boost), (10, 5, 0, Boost), (5, 0, 0, Boost), (10, 0, 0, 0), (20, 5, 0, 0), (90, 10, 0, 0), (150, 0, 0, 0)
    ];

    public static Replay<PlayerCommand> Record()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        var held = PlayerButtons.None;
        foreach (var leg in Legs)
            for (int i = 0; i < leg.Ticks; i++)
            {
                inputs.Add(new(inputs.Count + 1, new(MoveX: leg.Steer / 10.0, MoveY: leg.Throttle / 10.0, Held: leg.Held,
                    Pressed: leg.Held & ~held, Released: held & ~leg.Held)));
                held = leg.Held;
            }
        return new([.. inputs]);
    }

    /// <summary>A clean run without a booster.</summary>
    public static GhostTrack Rival()
    {
        using var file = Assets.Open(typeof(Drive).Assembly, "rival.ghost") ?? throw new FileNotFoundException("rival.ghost is missing.");
        using var data = new MemoryStream();
        file.CopyTo(data);
        return GhostTrack.Load(data.ToArray());
    }
}
