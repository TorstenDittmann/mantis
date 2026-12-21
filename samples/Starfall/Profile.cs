using Mantis.Game;
using System.Text;
using System.Text.Json.Nodes;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // A dock stores only the seed and active controls. Rebuilding from them also restores
    // projectiles, enemy health, combo timers, drops and sparks without a second simulation.
    private const string Controls = ".NESWP";
    private readonly StringBuilder _inputs = new();
    private int _flightTick, _flightSeed, _best, _wins;
    private bool _docked, _saved;

    public GameProfile Profile { get; } = new("starfall", 2, new Dictionary<int, Func<JsonObject, JsonObject>>
    {
        [1] = old => new() { ["best"] = Counter(old, "score"), ["wins"] = 0 }
    });

    private static int Counter(JsonObject data, string name) =>
        data[name] is JsonValue v && v.TryGetValue<int>(out int n) && n >= 0
            ? n : throw new InvalidDataException($"Invalid pilot {name}.");

    protected override void OnReset()
    {
        Launch(Seed);
        _best = _wins = 0;
        _saved = false;
        if (Profile.Current?.Data is not { } pilot) return;
        _best = Counter(pilot, "best");
        _wins = Counter(pilot, "wins");
        if (pilot["dock"] == null) return;
        if (pilot["dock"] is not JsonObject dock ||
            dock["seed"] is not JsonValue seed || !seed.TryGetValue<int>(out _flightSeed) ||
            dock["inputs"] is not JsonValue inputs || !inputs.TryGetValue<string>(out var tape) ||
            tape.Length > TraceArchive.MaxTick)
            throw new InvalidDataException("Invalid docked flight.");

        _docked = true;
        foreach (char letter in tape)
        {
            int action = Controls.IndexOf(letter);
            if (action < 0 || ((GameInput)action == GameInput.South && _deck == 0))
                throw new InvalidDataException("Unknown flight control.");
            Fly((GameInput)action);
            if (IsComplete) throw new InvalidDataException("A finished flight cannot be docked.");
        }
        _flew = false;
        _inputs.Append(tape);
        _saved = true;
    }

    // Loading a dock reconstructs flight state silently, with the host timeline still at zero.
    private void FlightEvent(GameEvent item)
    {
        if (!_docked) Emit(item);
    }

    protected override void OnTick(GameInput input)
    {
        _flew = false;
        if (_docked)
        {
            if (input == GameInput.Use)
            {
                _docked = false;
                _saved = false;
                Emit(new("resumed", "mission"));
            }
            else if (input == GameInput.North)
            {
                Launch(Seed);
                SavePilot();
                Emit(new("abandoned", "mission"));
            }
            return;
        }
        if (input == GameInput.South && _deck == 0)
        {
            _docked = true;
            SavePilot();
            Emit(new("docked", "mission"));
            return;
        }

        if (Profile.Enabled && _flightTick < TraceArchive.MaxTick) _inputs.Append(Controls[(int)input]);
        Fly(input);
        if (!IsComplete) return;
        _best = Math.Max(_best, _score);
        if (_won)
        {
            if (_wins == 0) Emit(new("promoted", "profile"));
            if (_wins < int.MaxValue) _wins++;
        }
        SavePilot();
    }

    private void SavePilot()
    {
        _saved = false;
        if (!Profile.Enabled || (_docked && _flightTick > TraceArchive.MaxTick)) return;
        var pilot = new JsonObject { ["wins"] = _wins, ["best"] = _best };
        if (_docked)
            pilot["dock"] = new JsonObject { ["seed"] = _flightSeed, ["inputs"] = _inputs.ToString() };
        try { _saved = Profile.Save(pilot); }
        catch (Exception ex)
        {
            // Storage may be unavailable or full. Keep the flight playable in this session.
            Console.Error.WriteLine($"Could not save Starfall pilot: {ex.Message}");
        }
    }
}
