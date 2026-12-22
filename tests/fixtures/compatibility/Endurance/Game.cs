using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using System.Text.Json.Nodes;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

public sealed class ProjectGame : CommandGame, ICheckpointableGame
{
    public override string Title => "Endurance";
    public override Replay<PlayerCommand> CommandReplay { get; } = new(Enumerable.Range(1, TraceArchive.MaxTick)
        .Select(i => new ScheduledInput<PlayerCommand>(i, new(MoveX: (i % 10) * .1, MoveY: 1,
            LookX: .0123, Lean: -.34, Held: Aim | Crouch, Pressed: i % 240 == 0 ? Interact : None))).ToArray());
    public override bool IsComplete => Tick >= TraceArchive.MaxTick;
    private int _pulses;

    protected override void OnCommand(PlayerCommand command)
    {
        if (command.Pressed == None) return;
        _pulses++;
        Emit(new("pulse", "agent"));
    }

    public override JsonObject State => new()
    {
        ["agent"] = new JsonObject { ["pulses"] = _pulses, ["distance"] = Tick / 60.0 },
        ["marker"] = new JsonObject { ["active"] = Tick > 239 }
    };
    protected override void OnReset() => _pulses = 0;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    public byte[] CaptureCheckpoint() => BitConverter.GetBytes(_pulses);
    public void RestoreCheckpoint(ReadOnlySpan<byte> data) => _pulses = BitConverter.ToInt32(data);
}
