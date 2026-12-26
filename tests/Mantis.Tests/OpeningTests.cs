using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class OpeningTests
{
    private sealed class Film(int looks) : Game.Game
    {
        public readonly List<Scene> Shown = [];
        public override string Title => "Film";
        public override Replay<GameInput> Replay { get; } = new([new(10, GameInput.None)]);
        public override System.Text.Json.Nodes.JsonObject State => [];
        public override bool IsComplete => Tick >= 10;
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            Shown.Add(new());
            return Shown[^1];
        }
        public override IEnumerable<Scene> Looks(bool is3D, float aspect) => Enumerable.Range(0, looks).Select(_ => Draw(is3D, aspect, 0, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void HostsPrepareTheCurrentPictureBeforeTheLooks(int looks)
    {
        var film = new Film(looks);
        var session = new GameSession(film);
        session.Seek(4);
        Assert.Equal(1 + looks, session.Opening(true, 1).Count());
        Assert.Equal(1 + looks, film.Shown.Count);
        Assert.Equal(4, film.Tick);
    }

    [Fact]
    public void AGameHasNothingToPrepareDuringPlayUnlessItSaysSo()
    {
        var film = new Film(2);
        var session = new GameSession(film);
        session.Seek(4);
        Assert.False(film.Ahead(true, 1, out var look));
        Assert.Null(look);
        Assert.Equal(0, film.Building);
        Assert.Empty(film.Shown);
    }
}
