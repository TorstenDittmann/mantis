using Mantis.Core;
using Mantis.LockedGate;

namespace Mantis.Cli;

internal readonly record struct TimedEvent(int Tick, GateEvent Event);
internal readonly record struct Frame(int Tick, GateInput Input, GateState State, GateEvent[] Events);

internal sealed record RunResult(
    string Scenario, string Build, int TicksPerSecond, int Delay,
    int Tick, GateState State, TimedEvent[] RecentEvents, Frame[]? Frames, bool Verified = false, string? RunId = null);

internal static class Headless
{
    public const string Scenario = "locked-gate";
    public const int MaxTick = 36_000;

    // Compiler-assigned module IDs also distinguish uncommitted game and core changes.
    internal static readonly string Build = $"{typeof(Replay<>).Module.ModuleVersionId:N}/{typeof(GateGame).Module.ModuleVersionId:N}";

    public static RunResult Run(Replay<GateInput> replay, int delay, int until, bool record, string? stop = null)
    {
        var game = new GateGame(delay);
        const int historySize = 16;
        var recent = new Queue<TimedEvent>(historySize);
        List<Frame>? frames = record ? new(until + 1) : null;
        replay.Play(game, until, (world, input) =>
        {
            foreach (var item in world.Events)
            {
                if (recent.Count == historySize)
                    recent.Dequeue();
                recent.Enqueue(new TimedEvent(world.Tick, item));
            }

            frames?.Add(new Frame(world.Tick, input, world.State, world.Events.ToArray()));
        }, stop is null ? null : item => item.Kind == stop);

        return new RunResult(Scenario, Build, GateGame.TicksPerSecond, delay, game.Tick,
            game.State, recent.ToArray(), frames?.ToArray(), RunId: Guid.NewGuid().ToString("N"));
    }
}
