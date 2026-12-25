using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Native;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class ControllerHintTests
{
    [Fact]
    public void TheGameKnowsWhatTheLastInputCameFrom()
    {
        var game = new Walk();
        var session = new GameSession(game);
        var live = new LiveControls(game.Bindings);
        bool After(params NativeInput[] inputs)
        {
            foreach (var input in inputs) live.Handle(input);
            live.Step(session, false);
            return game.OnController;
        }

        Assert.False(After());
        Assert.True(After(new NativeInput("pad.South")));
        // Letting go, a lost focus and an unplugged controller change nothing.
        Assert.True(After(new("pad.South", 0), new("blur"), new("disconnected")));
        Assert.False(After(new NativeInput("w")));
        // A stick that doesn't quite return and a trigger at rest aren't meant.
        Assert.False(After(new("w", 0), new("pad.LeftX", .1), new("pad.RightTrigger", .2)));
        Assert.True(After(new NativeInput("pad.RightY", -.6)));
        Assert.False(After(new NativeInput("motion", 3)));
        Assert.True(After(new NativeInput("pad.RightTrigger", .8)));
        Assert.False(After(new NativeInput("mouse.left")));
    }

    private sealed class Walk : CommandGame
    {
        public override string Title => "Walk";
        public override bool IsComplete => false;
        public override JsonObject State => [];
        public override Replay<PlayerCommand> CommandReplay { get; } = new([]);
        protected override void OnReset() { }
        protected override void OnCommand(PlayerCommand command) { }
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => throw new NotSupportedException();
    }
}
