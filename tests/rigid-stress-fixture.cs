using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// PHYS-01. Run every rigid-body stress scene in turn and publish each tick's digest.
public sealed class ProjectGame : Game
{
    private static readonly int Total = RigidStress.Names.Sum(name => RigidStress.Create(name).Ticks);
    private RigidStress _run = null!;
    private int _scene;
    private readonly JsonObject _done = [];

    public override string Title => "Rigid stress";
    public override Replay<GameInput> Replay { get; } = new([new(Total, GameInput.None)]);
    public override bool IsComplete => Tick == Total;
    public override Scene Draw(bool is3D, float aspect, float yaw) => new();

    protected override void OnReset()
    {
        _scene = 0;
        _run = RigidStress.Create(RigidStress.Names[0]);
        _done.Clear();
    }

    protected override void OnTick(GameInput input)
    {
        _run.Step();
        if (!_run.IsComplete) return;
        _done[_run.Name] = Summary(_run);
        if (_scene + 1 < RigidStress.Names.Count) _run = RigidStress.Create(RigidStress.Names[++_scene]);
    }

    private static JsonObject Summary(RigidStress run)
    {
        var r = run.Report();
        return new()
        {
            ["ticks"] = r.Ticks, ["maxPenetration"] = r.MaxPenetration, ["tunneled"] = r.Tunneled,
            ["settledTick"] = r.SettledTick, ["sleepingAtEnd"] = r.SleepingAtEnd, ["digest"] = r.Digest.ToString("x16")
        };
    }

    // Every state entry is an object, as recordings require.
    public override JsonObject State => new()
    {
        ["run"] = new JsonObject { ["scene"] = _run.Name, ["sceneTick"] = _run.Tick, ["digest"] = _run.World.Digest().ToString("x16") },
        ["done"] = _done.DeepClone()
    };
}
