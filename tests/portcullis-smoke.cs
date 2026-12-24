// Play the Portcullis cutscene on the CPU: watch it, skip it at many ticks, and seek through it. The game must reach
// the same state in every case, with the same lasting events in the same order, and hand the camera back in one piece.
// Usage: dotnet run tests/portcullis-smoke.cs
// CI headless: Watch, skip and seek a cutscene and compare the game after it
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Portcullis/Game.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(() =>
{
    const int Begin = 109, Length = 660, GateStarts = 330;
    var watched = Play();
    Check.That(watched.Done);
    Check.Equal("cutscene:gate light:west light:east unlatch:gate open:gate watched:gate", watched.Lasting);
    Check.Equal(Begin, watched.Ticks.FindIndex(t => t.Playing));
    Check.Equal(Begin + Length, watched.End);
    Check.Equal(7, watched.Clanks);

    // Uninterrupted playback cuts at each shot and never jumps in between, also not when the player takes over.
    var shots = new List<int>();
    double step = 0;
    for (int t = 1; t < watched.Ticks.Count; t++)
    {
        var (a, b) = (watched.Ticks[t - 1], watched.Ticks[t]);
        if (a.Shot != b.Shot) shots.Add(t - Begin);
        else step = Math.Max(step, Vector3.Distance(a.Eye, b.Eye));
    }
    Check.Equal("0,150,330", string.Join(",", shots));
    Check.That(step < .12, $"the camera moved {step:0.000} units in one tick without a cut");

    // Skip at 60 moments across the cutscene, once to the gate and once to the end.
    int[] moments = [.. Enumerable.Range(0, 60).Select(i => 1 + i * 11)];
    foreach (int at in moments)
    {
        int first = Begin + at, second = at < GateStarts ? first + 5 : 0;
        var run = Play(second > 0 ? [first, second] : [first]);
        Check.That(run.Done);
        Check.Equal(watched.Lasting.Replace("watched", "skipped"), run.Lasting);
        Check.Equal(second > 0 ? second : first, run.End);
        Check.That(run.Clanks <= watched.Clanks, run.Clanks);
        // From the moment control returns, the game and the camera match the watched run tick for tick.
        int left = watched.Ticks.Count - watched.End;
        Check.Equal(left, run.Ticks.Count - run.End);
        for (int i = 0; i < left; i++)
        {
            var (a, b) = (watched.Ticks[watched.End + i], run.Ticks[run.End + i]);
            Check.Equal(a.State, b.State);
            Check.That(Vector3.Distance(a.Eye, b.Eye) < .002, (at, i, a.Eye, b.Eye));
        }
        Check.That(run.Ticks[run.End].Shot > run.Ticks[run.End - 1].Shot, "a skip must cut");
    }

    // Rewind the game itself into the cutscene and play on.
    var session = new GameSession(new ProjectGame());
    session.Seek(watched.Ticks.Count - 1);
    foreach (int tick in new[] { 700, 300, 440, Begin, 768, 200 })
    {
        Check.Equal(tick, session.Seek(tick));
        for (int i = tick; i < tick + 40; i++)
        {
            Check.Equal(watched.Ticks[i], Look((ProjectGame)session.Game));
            session.Step();
        }
    }
    Console.WriteLine($"Watched {Length} ticks with cuts at {string.Join(", ", shots)} and at most {step:0.000} units of camera travel per tick. " +
        $"{moments.Length} skips and 6 seeks reached the same state.");
    return Task.CompletedTask;
});

static Moment Look(ProjectGame game)
{
    var state = game.State;
    var camera = state["camera"]!;
    return new((bool)state["cutscene"]!["playing"]!, (int)camera["shot"]!, new((float)camera["x"]!, (float)camera["y"]!, (float)camera["z"]!),
        state["traveller"]!.ToJsonString() + state["gate"]!.ToJsonString() + state["braziers"]!.ToJsonString());
}

static Run Play(params int[] skips)
{
    var game = new ProjectGame();
    game.Reset();
    var ticks = new List<Moment> { Look(game) };
    var lasting = new List<string>();
    int clanks = 0, end = 0;
    foreach (var input in ProjectGame.Walkthrough(skips).Inputs)
    {
        if (!game.StepCommand(input.Input)) break;
        ticks.Add(Look(game));
        foreach (var item in game.Events)
        {
            if (item.Kind == "clank") clanks++;
            else lasting.Add($"{item.Kind}:{item.ObjectId}");
            if (item.Kind is "watched" or "skipped") end = game.Tick;
        }
    }
    return new(ticks, string.Join(" ", lasting), clanks, end, game.IsComplete);
}

internal readonly record struct Moment(bool Playing, int Shot, Vector3 Eye, string State);
internal sealed record Run(List<Moment> Ticks, string Lasting, int Clanks, int End, bool Done);
