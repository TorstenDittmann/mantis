using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// A one-button game. Live play increments a persistent counter. Its single replay tick
// runs the very same save call, so the test catches both reads and writes in replay mode.
public sealed class ProjectGame : Game, IProfileGame
{
    public GameProfile Profile { get; } = new("profile-probe", version: 1);
    public override string Title => "Profile Probe";
    public override bool IsComplete => false;
    public override Replay<GameInput> Replay { get; } = new([new(1, GameInput.Use)]);
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    private int _count;
    private bool _recovered, _saved;

    protected override void OnReset()
    {
        _count = Profile.Current?.Data["count"]?.GetValue<int>() ?? 0;
        _recovered = Profile.Current?.Recovered ?? false;
        _saved = false;
    }

    protected override void OnTick(GameInput input)
    {
        if (input == GameInput.Use)
            _saved = Profile.Save(new JsonObject { ["count"] = ++_count });
    }

    public override JsonObject State => new()
    {
        ["profile"] = new JsonObject
        {
            ["count"] = _count, ["enabled"] = Profile.Enabled, ["saved"] = _saved, ["recovered"] = _recovered
        }
    };
}
