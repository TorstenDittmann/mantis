// Record the race that ships with samples/Kerfuffle again, after a change of its track, its karts or the physics.
//
// Four seats follow the game's own driver, one joins late, and one loses their controller for three seconds.
// Usage: dotnet run tools/kerfuffle_race.cs [-- --out FILE]
#:project ../samples/Kerfuffle/Game.csproj
#:property PublishAot=false
using System.Globalization;
using System.Text;
using Mantis.Core;
using Mantis.Game;
using MantisProject;

string output = Path.GetFullPath(args is ["--out", var file, ..] ? file : "samples/Kerfuffle/Assets/race.txt");
var seats = new SortedDictionary<int, PartySeats>
{
    [1] = PartySeats.Of(2), [70] = PartySeats.Of(3), [900] = PartySeats.Of(4), [2000] = PartySeats.Of(4).With(1, SeatState.Away), [2130] = PartySeats.Of(4)
};
var game = new ProjectGame();
game.Reset();
var text = new StringBuilder();
foreach (var (tick, state) in seats)
    text.Append(CultureInfo.InvariantCulture, $"seats {tick} {string.Join(' ', Enumerable.Range(0, state.Count).Select(i => state[i]))}\n");
var runs = new List<(int Ticks, int Throttle, int Steer, int Held)>[ProjectGame.Field];
for (int i = 0; i < runs.Length; i++) runs[i] = [];
while (!game.IsComplete && game.Tick < 20_000)
{
    var command = new PartyCommand();
    var now = seats.TryGetValue(game.Tick + 1, out var change) ? change : game.Seats;
    for (int i = 0; i < runs.Length; i++)
    {
        var advice = now[i] == SeatState.Playing ? game.Advice(i) : default;
        // A hand moves less often than the game's own driver, except to a button.
        var run = runs[i];
        var next = (Throttle: (int)Math.Round(advice.MoveY * 10), Steer: (int)Math.Round(advice.MoveX * 10), Held: (int)advice.Held);
        if (run.Count > 0 && run[^1] is var last && last.Held == next.Held && (last.Ticks % 4 != 0 || (last.Throttle, last.Steer) == (next.Throttle, next.Steer)))
        {
            run[^1] = last with { Ticks = last.Ticks + 1 };
            next = (last.Throttle, last.Steer, last.Held);
        }
        else run.Add((1, next.Throttle, next.Steer, next.Held));
        var before = run.Count > 1 && run[^1].Ticks == 1 ? run[^2].Held : run.Count == 1 && run[0].Ticks == 1 ? 0 : next.Held;
        command = command.With(i, new(MoveX: next.Steer / 10.0, MoveY: next.Throttle / 10.0, Held: (PlayerButtons)next.Held,
            Pressed: (PlayerButtons)(next.Held & ~before), Released: (PlayerButtons)(before & ~next.Held)));
    }
    if (change != default) command = command with { Seats = change };
    game.StepParty(command);
    foreach (var item in game.Events) if (args.Contains("--print") || item.Kind is "finished" or "returned") Console.Error.WriteLine($"{game.Tick} {item.Kind} {item.ObjectId}");
    if (args.Contains("--print") && game.Tick % 60 == 0) Console.Error.WriteLine($"{game.Tick} {string.Join(" | ", game.State["karts"]!.AsArray().Select(k => $"{k!["way"],8} {k["left"],6} {k["speed"],6}"))}");
}
for (int i = 0; i < runs.Length; i++)
    foreach (var line in runs[i].Chunk(16))
        text.Append($"{i + 1} {string.Join(' ', line.Select(r => string.Create(CultureInfo.InvariantCulture, $"{r.Ticks},{r.Throttle},{r.Steer}{(r.Held != 0 ? $",{r.Held}" : "")}")))}\n");
File.WriteAllText(output, text.ToString());
Console.WriteLine($"Recorded {game.Tick} ticks in {output}.");
return game.IsComplete ? 0 : 1;
