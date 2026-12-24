using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>A whole run through the mine. Each word holds keys for a number of ticks: l and r walk, j jumps, d drops and f flares.</summary>
internal static class Recording
{
    private const string Keys = """
        -60 r62 rj24 r3 -3 l1 r30 rj24 r40 rj19 -j3 lj2 l1 r11 rj22 -j2 l17 lj20 -j2 rj2 r1 l4 r78 rj24 r7 -3 l14 rj24 r65 -512
        rj24 r11 rj24 r33 rj18 -j3 lj3 l11 r35 rj24 r1 l91 -262 lj24 l11 -229 lj24 l71 -9 lj23 -j1 -1 r10 -116 lj23 -j1 -2 r9
        l112 -45 lj15 -j2 rj7 r7 lj24 l1 -2 l42 -9 -f1 -30 l41 -9 -d1 l8 -3 r6 l19 lj24 l6 -9 r52 l58 r58 l58 r205 rj24 r17
        rj24 r15 rj24 -2 l9 r4 rj24 r1 -2 l15 r56 rj24 r17 rj24 r52 -150
        """;

    public static Replay<PlayerCommand> Run { get; } = new(Read());

    private static ScheduledInput<PlayerCommand>[] Read()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        var before = PlayerButtons.None;
        int tick = 0;
        foreach (string word in Keys.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            string keys = word.TrimEnd("0123456789".ToCharArray());
            var held = (keys.Contains('j') ? PlayerButtons.Jump : 0) | (keys.Contains('f') ? PlayerButtons.Interact : 0);
            for (int left = int.Parse(word.AsSpan(keys.Length)); left > 0; left--)
            {
                inputs.Add(new(++tick, new(keys[0] == 'l' ? -1 : keys[0] == 'r' ? 1 : 0, keys.Contains('d') ? -1 : 0, Held: held, Pressed: held & ~before, Released: before & ~held)));
                before = held;
            }
        }
        return [.. inputs];
    }
}
