using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ViewOrbitTests
{
    [Fact]
    public void DragTurnsAndClampsPitchWhileScrollZoomsWithinRange()
    {
        var orbit = default(ViewOrbit).Drag(100, 50);
        Assert.Equal(.6f, orbit.Yaw, 5);
        Assert.Equal(.25f, orbit.Pitch, 5);
        Assert.Equal(0, orbit.Zoom);
        Assert.Equal(ViewOrbit.MaxPitch, orbit.Drag(0, 10_000).Pitch);
        Assert.Equal(-ViewOrbit.MaxPitch, orbit.Drag(0, -10_000).Pitch);
        // Scrolling away from the viewer moves closer.
        Assert.Equal(-.3f, orbit.Scroll(2).Zoom, 5);
        Assert.Equal(ViewOrbit.MinZoom, orbit.Scroll(1_000).Zoom);
        Assert.Equal(ViewOrbit.MaxZoom, orbit.Scroll(-1_000).Zoom);
    }

    [Fact]
    public void GamesDoNotOrbitUnlessTheyOptIn()
    {
        var game = new Still();
        Assert.False(game.Orbits);
        Assert.Equal(default, game.ViewerOrbit);
    }

    private sealed class Still() : Game.Game(0)
    {
        public override string Title => "Still";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override JsonObject State => [];
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
    }
}
