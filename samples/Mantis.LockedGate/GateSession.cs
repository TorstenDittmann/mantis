using System.Text.Json;
using Mantis.Core;

namespace Mantis.LockedGate;

/// <summary>Replay, seek and take control of the same world in any interactive host.</summary>
public sealed class GateSession(int delay = GateGame.DefaultDelay)
{
    public static Replay<GateInput> Reference { get; } = new(LoadReference());
    private Replay<GateInput> _replay = Reference;
    private int _next;
    private int _feedbackUntil;
    private string? _reason;

    public GateGame Game { get; } = new(delay);
    public int LastTick => _replay.LastTick;
    public string? Feedback => Game.Tick < _feedbackUntil ? _reason : null;

    public void SetReplay(ScheduledInput<GateInput>[] inputs)
    {
        _replay = new Replay<GateInput>(inputs);
        Seek(0);
    }

    public void Seek(int tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        Game.Reset();
        _next = _feedbackUntil = 0;
        _reason = null;
        while (Game.Tick < tick && Step()) { }
    }

    // null follows the recording. An explicit None lets a live player wait.
    public bool Step(GateInput? input = null)
    {
        GateInput scheduled = GateInput.None;
        var inputs = _replay.Inputs;
        if (_next < inputs.Length && inputs[_next].Tick == Game.Tick + 1)
            scheduled = inputs[_next++].Input;
        if (!Game.Step(input ?? scheduled))
            return false;

        if (!Game.Events.IsEmpty)
        {
            _reason = Game.Events[^1].Reason;
            _feedbackUntil = Game.Tick + 24;
        }
        return true;
    }

    private static ScheduledInput<GateInput>[] LoadReference()
    {
        using var stream = typeof(GateSession).Assembly.GetManifestResourceStream("locked-gate.json")!;
        using var data = JsonDocument.Parse(stream);
        return data.RootElement.EnumerateArray().Select(entry => new ScheduledInput<GateInput>(
            entry.GetProperty("tick").GetInt32(),
            Enum.Parse<GateInput>(entry.GetProperty("input").GetString()!, ignoreCase: true))).ToArray();
    }
}
