using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;

namespace MantisProject;

// PHYS-01, PHYS-02 and PHYS-06. Run every rigid-body stress scene in turn and publish each tick's digest and query answers.
// Halfway through, each scene continues from its own save in a newly built world.
public sealed class ProjectGame : Game
{
    private static readonly int Total = RigidStress.Names.Sum(name => RigidStress.Create(name).Ticks);
    private RigidStress _run = null!;
    private int _scene;
    private readonly JsonObject _done = [], _saves = [];
    private RigidStress? _resumed;

    public override string Title => "Rigid stress";
    public override Replay<GameInput> Replay { get; } = new([new(Total, GameInput.None)]);
    public override bool IsComplete => Tick == Total;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

    protected override void OnReset()
    {
        _scene = 0;
        _run = RigidStress.Create(RigidStress.Names[0]);
        _done.Clear();
        _saves.Clear();
        _resumed = null;
    }

    protected override void OnTick(GameInput input)
    {
        _run.Step();
        if (_run.Tick == _run.Ticks / 2)
        {
            var save = _run.World.Save();
            _saves[_run.Name] = Convert.ToHexStringLower(SHA256.HashData(save));
            // The whole-scene run keeps its metrics. The resumed copy must reach the same digest.
            _resumed = RigidStress.Resume(_run.Name, _run.Tick, save);
        }
        else _resumed?.Step();
        if (_resumed is not null && _run.Tick > _run.Ticks / 2 && _resumed.Answers != _run.Answers)
            throw new InvalidOperationException($"{_run.Name} answered differently after a restore.");
        if (!_run.IsComplete) return;
        if (_resumed!.World.Digest() != _run.World.Digest()) throw new InvalidOperationException($"{_run.Name} diverged after a restore.");
        _resumed = null;
        _done[_run.Name] = Summary(_run);
        if (_scene + 1 < RigidStress.Names.Count) _run = RigidStress.Create(RigidStress.Names[++_scene]);
    }

    private static JsonObject Summary(RigidStress run)
    {
        var r = run.Report();
        return new()
        {
            ["ticks"] = r.Ticks, ["maxPenetration"] = r.MaxPenetration, ["tunneled"] = r.Tunneled,
            ["settledTick"] = r.SettledTick, ["sleepingAtEnd"] = r.SleepingAtEnd, ["digest"] = r.Digest.ToString("x16"),
            ["maxJointDrift"] = r.MaxJointDrift, ["maxJointAngle"] = r.MaxJointAngle, ["breaks"] = r.Breaks, ["recovered"] = r.Recovered
        };
    }

    // Every state entry is an object, as recordings require.
    public override JsonObject State => new()
    {
        ["run"] = new JsonObject { ["scene"] = _run.Name, ["sceneTick"] = _run.Tick, ["digest"] = _run.World.Digest().ToString("x16"), ["answers"] = _run.Answers.ToString("x16") },
        ["done"] = _done.DeepClone(), ["saves"] = _saves.DeepClone()
    };
}
