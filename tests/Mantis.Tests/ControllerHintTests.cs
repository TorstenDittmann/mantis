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
    public void DirectionalTriggersReportIndependentPressureAndClearWhenReleased()
    {
        var bindings = CommandBindings.Create(new Dictionary<string, string>(CommandBindings.Default.Map)
        {
            ["PadRightTrigger"] = "Forward",
            ["PadLeftTrigger"] = "LeanLeft"
        });
        var game = new Walk();
        var session = new GameSession(game);
        var live = new LiveControls(bindings);
        PlayerCommand Sample()
        {
            live.Step(session, false);
            return session.LastCommand;
        }

        Assert.False(live.Handle(new("pad.RightTrigger", .04)));
        Assert.Equal(default, Sample());
        Assert.False(game.OnController);
        Assert.True(live.Handle(new("pad.RightTrigger", .24)));
        Assert.Equal(.2, Sample().MoveY, 6);
        Assert.True(game.OnController);
        Assert.True(live.Handle(new("pad.LeftTrigger", .81)));
        var pedals = Sample();
        Assert.Equal(.2, pedals.MoveY, 6);
        Assert.Equal(-.8, pedals.Lean, 6);
        Assert.Equal(PlayerButtons.None, pedals.Held);
        Assert.Equal(pedals, Sample());
        live.Handle(new("w"));
        Assert.Equal(1, Sample().MoveY);
        live.Handle(new("w", 0));
        Assert.Equal(pedals, Sample());
        live.Handle(new("disconnected"));
        Assert.Equal(default, Sample());
        live.Handle(new("pad.LeftTrigger", 1));
        live.Handle(new("blur"));
        Assert.Equal(default, Sample());
    }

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
