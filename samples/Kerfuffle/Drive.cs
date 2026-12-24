using System.Globalization;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recorded race of four players, from <c>Assets/race.txt</c>. A line with a player holds their controls, each for some ticks,
/// and a line with <c>seats</c> says who sits where from a tick on. The controls are data: nothing here looks at the world.
/// </summary>
internal static class Drive
{
    public static Replay<PartyCommand> Load()
    {
        using var file = Assets.Open(typeof(Drive).Assembly, "race.txt");
        if (file == null) return new([]);
        using var reader = new StreamReader(file);
        var seats = new Dictionary<int, PartySeats>();
        var players = new List<PlayerCommand>[ProjectGame.Field];
        for (int i = 0; i < players.Length; i++) players[i] = [];
        while (reader.ReadLine() is { } line)
        {
            string[] words = line.Split(' ');
            if (words[0] == "seats")
            {
                var state = new PartySeats();
                for (int i = 2; i < words.Length; i++) state = state.With(i - 2, Enum.Parse<SeatState>(words[i]));
                seats[Number(words[1])] = state;
                continue;
            }
            // Ticks, throttle and steering in tenths, and the buttons if there are any.
            var list = players[Number(words[0]) - 1];
            foreach (string run in words.AsSpan(1))
            {
                int[] numbers = [.. run.Split(',').Select(Number)];
                var held = numbers.Length > 3 ? (PlayerButtons)numbers[3] : PlayerButtons.None;
                for (int i = numbers[0]; i > 0; i--)
                {
                    var before = list.Count > 0 ? list[^1].Held : PlayerButtons.None;
                    list.Add(new(MoveX: numbers[2] / 10.0, MoveY: numbers[1] / 10.0, Held: held, Pressed: held & ~before, Released: before & ~held));
                }
            }
        }
        var inputs = new List<ScheduledInput<PartyCommand>>();
        for (int tick = 1; tick <= players.Max(p => p.Count); tick++)
        {
            var command = new PartyCommand { Seats = seats.TryGetValue(tick, out var now) ? now : null };
            for (int i = 0; i < players.Length; i++) if (tick <= players[i].Count) command = command.With(i, players[i][tick - 1]);
            inputs.Add(new(tick, command));
        }
        return new([.. inputs]);
    }

    private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);
}
