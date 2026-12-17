using Mantis.Core;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Shares replay, reset, seek and takeover behavior between every host.</summary>
public sealed class GameSession
{
    private readonly Replay<GameInput> _replay;
    private int _next;
    public Game Game { get; }
    public int LastTick { get; private set; }

    public GameSession(Game game, int seed = 0, Replay<GameInput>? replay = null)
    {
        Game = game;
        game.Seed = seed;
        game.Reset();
        _replay = replay ?? game.Replay;
        LastTick = _replay.LastTick;
    }

    public int Seek(int tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        Game.Reset();
        _next = 0;
        LastInput = GameInput.None;
        while (Game.Tick < tick && Step()) { }
        return Game.Tick;
    }

    /// <summary>Null follows the recording. Explicit None advances a live idle tick.</summary>
    public bool Step(GameInput? input = null)
    {
        if (Game.IsComplete) return false;
        var inputs = _replay.Inputs;
        if (_next < inputs.Length && inputs[_next].Tick == Game.Tick + 1)
        {
            input ??= inputs[_next].Input;
            _next++;
        }
        LastInput = input ?? GameInput.None;
        return Game.Step(LastInput);
    }

    public GameInput LastInput { get; private set; }

    public JsonObject Snapshot()
    {
        var events = new JsonArray();
        foreach (var item in Game.Events)
            events.Add((JsonNode)TraceData.Event(item));
        return new JsonObject
        {
            ["tick"] = Game.Tick,
            ["input"] = TraceData.Name(LastInput),
            ["state"] = Game.State,
            ["completed"] = Game.IsComplete,
            ["events"] = events
        };
    }

    public static GameSession Verify(Game game, string trace)
    {
        var data = TraceData.Parse(trace);
        if (data["scenario"]!.GetValue<string>() != game.Title)
            throw new InvalidDataException($"Replay is for a different game. Expected '{game.Title}'.");
        var frames = data["frames"]!.AsArray();
        var inputs = new List<ScheduledInput<GameInput>>();
        for (int i = 1; i < frames.Count; i++)
        {
            var input = TraceData.Input(frames[i]!["input"]);
            if (input != GameInput.None) inputs.Add(new(i, input));
        }
        var session = new GameSession(game, data["seed"]!.GetValue<int>(), new(inputs.ToArray()))
        {
            LastTick = frames.Count - 1
        };
        foreach (var frame in frames)
        {
            if (!JsonNode.DeepEquals(frame, session.Snapshot()))
                throw new InvalidDataException($"Replay disagrees with game state or events at tick {game.Tick}.");
            if (game.Tick < session.LastTick && !session.Step())
                throw new InvalidDataException($"Replay continued after completion at tick {game.Tick}.");
        }
        session.Seek(0);
        return session;
    }
}
