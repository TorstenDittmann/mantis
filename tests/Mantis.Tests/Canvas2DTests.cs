using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class Canvas2DTests
{
    private static SpritePlayer Player(params SpriteClip[] clips) => new(clips.ToDictionary(c => c.Name));

    [Fact]
    public void ClipsShowEachPictureForItsTimeWithoutDrift()
    {
        // 50 ms are exactly three ticks.
        var player = Player(new SpriteClip("walk", [new(4, 50, "left"), new(5, 100), new(6, 50, "right", "dust")]));
        player.Play("walk");
        var shown = new List<int>();
        var events = new List<string>();
        for (int i = 0; i < 24; i++)
        {
            player.Step();
            shown.Add(player.Picture);
            events.AddRange(player.Events.Select(e => $"{i}:{e}"));
        }
        int[] once = [4, 4, 4, 5, 5, 5, 5, 5, 5, 6, 6, 6];
        Assert.Equal([.. once, .. once], shown);
        Assert.Equal(["0:left", "9:right", "9:dust", "12:left", "21:right", "21:dust"], events);
        // 10 ms are 0.6 ticks. After an hour the clip is still where it should be.
        var quick = Player(new SpriteClip("spin", Enumerable.Range(0, 7).Select(i => new ClipFrame(i, 10))));
        quick.Play("spin");
        for (int i = 0; i <= 216_000; i++) quick.Step();
        Assert.Equal(360_000 % 7, quick.Picture);
    }

    [Fact]
    public void ClipsPlayBackwardsAndInTurns()
    {
        ClipFrame[] frames = [new(0, 100), new(1, 100), new(2, 100)];
        int[] Shown(ClipDirection direction, int repeat = 0) => [.. new SpriteClip("c", frames, direction, repeat).Frames.ToArray().Select(f => f.Picture)];
        Assert.Equal([2, 1, 0], Shown(ClipDirection.Reverse));
        Assert.Equal([0, 1, 2, 1], Shown(ClipDirection.PingPong));
        Assert.Equal([2, 1, 0, 1], Shown(ClipDirection.PingPongReverse));
        Assert.Equal([0, 1, 2], Shown(ClipDirection.PingPong, 1));
        Assert.Equal([0, 1, 2, 1, 0, 1, 2], Shown(ClipDirection.PingPong, 3));
    }

    [Fact]
    public void AClipWithAnEndStaysOnItsLastPicture()
    {
        var player = Player(new SpriteClip("hit", [new(1, 50), new(2, 50, "hit")], repeat: 2), new SpriteClip("idle", [new(0, 1000)]));
        player.Play("hit");
        int hits = 0, ticks = 0;
        for (; !player.Finished; ticks++)
        {
            player.Step();
            if (player.Happened("hit")) hits++;
            // Asking for the same clip again changes nothing.
            player.Play("hit");
        }
        Assert.Equal((2, 13, 2), (hits, ticks, player.Picture));
        player.Step();
        Assert.Empty(player.Events);
        player.Play("hit", restart: true);
        player.Step();
        Assert.Equal(1, player.Picture);
        // A saved state goes on in the same way, half as fast here.
        var copy = Player(player.Clip!, new SpriteClip("idle", [new(0, 1000)]));
        copy.State = player.State;
        for (int i = 0; i < 20; i++)
        {
            player.Step(.5f);
            copy.Step(.5f);
            Assert.Equal(player.State, copy.State);
        }
        Assert.Contains("hit, idle", Assert.Throws<KeyNotFoundException>(() => player.Play("run")).Message);
    }

    [Theory]
    [InlineData(1920, 1080, 320, 180)]
    [InlineData(1000, 611, 334, 204)]
    [InlineData(500, 1200, 500, 1200)]
    public void TheViewShowsAtLeastItsSizeInWholeSteps(int width, int height, int columns, int rows)
    {
        var canvas = new Canvas2D(new(320, 180));
        canvas.Begin(width, height, new(100.4f, 50.6f));
        Assert.Equal((columns, rows), ((int)MathF.Ceiling(canvas.Visible.X), (int)MathF.Ceiling(canvas.Visible.Y)));
        // Without a fine camera, the corner lies on a pixel of the art.
        Assert.Equal(canvas.Corner, new(MathF.Floor(canvas.Corner.X), MathF.Floor(canvas.Corner.Y)));
        var bars = new Canvas2D(new(320, 180) { Fit = PixelFit.Bars });
        bars.Begin(width, height, default);
        Assert.Equal(new Vector2(320, 180), bars.Visible);
    }

    [Fact]
    public void OnlyTilesInViewAreDrawn()
    {
        var layer = new TileLayer("l", 1000, 1000, 16, 16);
        for (int y = 0; y < 1000; y++)
            for (int x = 0; x < 1000; x++) layer[x, y] = new(0);
        var art = new TileArt(new TileMap("m", 1000, 1000, 16, 16, [new TileSet("t", 1, 16, 16)], [layer]), new Atlas(16, 16, new byte[1024]));
        var canvas = new Canvas2D(new(320, 180));
        canvas.Begin(320, 180, new(8000, 8000));
        canvas.Draw(art, 0);
        Assert.InRange(canvas.Count, 20 * 12, 22 * 14);
    }

    private sealed class Flat : Mantis.Game.Game
    {
        private readonly Canvas2D _canvas = new(new(320, 180));
        private World2D _world = null!;
        private readonly CharacterMotor2D _hero = new(new(50, 20), 8, 14);
        public override string Title => "Flat";
        public override Replay<GameInput> Replay { get; } = new([new(30, GameInput.None)]);
        public override bool IsComplete => Tick == 30;
        public override System.Text.Json.Nodes.JsonObject State => [];
        public int Sprites => _canvas.Count;

        protected override void OnReset()
        {
            _world = new();
            var layer = new TileLayer("l", 10, 4, 16, 16);
            for (int x = 0; x < 10; x++) layer[x, 3] = new(0);
            _world.AddTiles(new TileCollider([layer], (l, x, y) => l[x, y].IsEmpty ? null : TileShape.Solid));
            _world.Add(RigidMotion.Dynamic, Shape2D.Circle(5), new(100, 42));
        }

        protected override void OnTick(GameInput input) => _world.Step();

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            _canvas.Begin(640, 360, new(80, 40));
            return new() { Canvas = _canvas };
        }
    }

    [Fact]
    public void DebugViewsShow2DWorldsOnTheCanvas()
    {
        var game = new Flat { DebugDraw = new() };
        var session = new GameSession(game, 0);
        session.Seek(30);
        game.DrawFrame(false, 16 / 9f, 0);
        var found = game.DebugDraw.Found.ToDictionary(f => f.Name, f => f.Count);
        // The level, the ball and the character.
        Assert.Equal(3, found["colliders"]);
        Assert.Equal(1, found["contacts"]);
        Assert.True(game.Sprites > 20);
        game.DebugDraw = null;
        game.DrawFrame(false, 16 / 9f, 0);
        Assert.Equal(0, game.Sprites);
    }
}
