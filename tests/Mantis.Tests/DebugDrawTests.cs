using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class DebugDrawTests
{
    // Everything the views can find, kept the ways games keep it: private and static fields, arrays, lists, dictionaries,
    // records of its own and nullable values.
    private class Yard : Game.Game
    {
        private sealed record Room(string Name, List<PhysicsBox> Boxes, Room? Next = null);
        private sealed class Actor { public CharacterMotor Motor = new(new(3, 0, -3), new(.3f, .9f, .3f)); public NavPath? Path; }

        private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-5, -1, -5), new(5, 0, 5));
        private readonly Dictionary<string, Room> _rooms;
        private readonly Actor[] _actors = [new(), new()];
        private readonly Lazy<PhysicsBox> _never = new(() => throw new InvalidOperationException("Debug drawing ran game code."));
        protected RigidWorld World = null!;
        protected NavMesh Mesh = null!;
        private NavPath? _path;
        private Noise? _noise;
        private Sighting _sight;

        public Yard()
        {
            var shed = new Room("shed", [new(new(2, 1, 2), new(.5f, 1, .5f))]);
            _rooms = new() { ["hall"] = new("hall", [Floor, new(new(-2, 1, 0), new(.5f, 1, .5f))], shed), ["shed"] = shed };
        }

        public override string Title => "Yard";
        public override bool IsComplete => Tick == 200;
        public override Replay<GameInput> Replay { get; } = new([new(2, GameInput.Use), new(200, GameInput.Use)]);
        public override JsonObject State => new()
        {
            ["yard"] = new JsonObject
            {
                ["digest"] = World.Digest().ToString(), ["tiles"] = Mesh.TilesBuilt, ["version"] = Mesh.Version, ["seen"] = _sight.Seen
            }
        };

        protected override void OnReset()
        {
            World = new();
            int floor = World.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
            int ball = World.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.4f)], new(0, .4f, 0));
            int box = World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f)), RigidShape.Sphere(.2f)], new(0, 1.5f, 0));
            World.AddRope(ball, box, new(0, .8f, 0), new(0, 1.2f, 0));
            Mesh = new(new NavBody(new(.3f, .9f, .3f)), [Floor, .. _rooms["hall"].Boxes.Skip(1)]);
            _path = Mesh.FindPath(new(-4, 0, 0), new(4, 0, 0));
            _actors[1].Path = _path;
            _noise = null;
        }

        protected override void OnTick(GameInput input)
        {
            World.Step();
            if (input == GameInput.Use) _noise = new(new(0, 0, 3), 4, Tick);
            _sight = Perception.Look(new(-4, 1.6f, -3), Vector3.UnitX, new(9, .8f), new(4, 1, -3), [.. _rooms["hall"].Boxes]);
            DebugDraw?.Line(new(Tick, 0, 0), new(Tick, 1, 0), ticks: 10);
        }

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var scene = new Scene { Lighting = default(Lighting), LocalLights = [LocalLight.Point(new(0, 3, 0), new(4, 2, 1), 5)] };
            DebugDraw?.Text(new(0, 2, 0), "Hi");
            return scene;
        }

        public override void Loops(AudioLoops loops) => loops.Add("hum", new(SoundClip.Hum(50, 200), new Vector3(1, 0, 1)));

        public int Contacts => World.ContactCount;
    }

    // A checkpoint cannot bring back the shapes of earlier ticks, so a session that draws must not use one.
    private sealed class SavedYard : Yard, ICheckpointableGame
    {
        public byte[] CaptureCheckpoint() => [1];
        public void RestoreCheckpoint(ReadOnlySpan<byte> data) => throw new InvalidOperationException("Used a checkpoint.");
    }

    private static int Shapes(Game.Game game)
    {
        game.DrawFrame(true, 1, 0);
        return game.DebugDraw!.Count;
    }

    [Fact]
    public void OffMeansNoShapesNoAllocationsAndNoArguments()
    {
        var game = new Yard();
        _ = new GameSession(game, 0);
        Assert.Null(game.DebugDraw);
        Assert.Null(game.DrawFrame(true, 1, 0).DebugDraw);
        // What a game writes in its tick.
        void Trace(int i) => game.DebugDraw?.Text(Vector3.Zero, $"tick {i}");
        Trace(0);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) Trace(i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
    }

    [Fact]
    public void ViewsFindWhatFieldsHold()
    {
        var game = new Yard { DebugDraw = new() };
        var session = new GameSession(game, 0);
        session.Seek(20);
        var scene = game.DrawFrame(true, 1, 0);
        Assert.Same(game.DebugDraw, scene.DebugDraw);
        var found = Found(game.DebugDraw);
        // Three bodies, three boxes once each although two rooms and a static field share them, and two characters.
        Assert.Equal(3 + 3 + 2, found["colliders"]);
        Assert.Equal(game.Contacts, found["contacts"]);
        Assert.True(found["contacts"] > 0);
        Assert.Equal(1, found["joints"]);
        Assert.True(found["navmesh"] > 4);
        // Two fields hold the same route.
        Assert.Equal(1, found["routes"]);
        Assert.Equal(1, found["sight"]);
        // Only a check that the game makes in its tick counts.
        Perception.Look(default, Vector3.UnitX, new(9, .8f), Vector3.One, []);
        Assert.Equal(1, Found(game.DebugDraw)["sight"]);
        // The loop, and the noise from tick 2.
        Assert.Equal(2, found["sounds"]);
        Assert.Equal(1, found["lights"]);
        Assert.Equal(0, game.DebugDraw.Dropped);
    }

    [Fact]
    public void LayersChooseTheViewsAndNamesReadBack()
    {
        Assert.Equal(DebugLayers.All, DebugDraw.ParseLayers("all"));
        Assert.Equal(DebugLayers.Colliders | DebugLayers.Routes, DebugDraw.ParseLayers("colliders, routes"));
        Assert.Equal(DebugLayers.All, DebugDraw.ParseLayers(string.Join(',', DebugDraw.LayerNames)));
        foreach (string bad in new[] { "", "walls", "colliders,", "Colliders" })
            Assert.Contains("Unknown debug view", Assert.Throws<ArgumentException>(() => DebugDraw.ParseLayers(bad)).Message);

        var game = new Yard { DebugDraw = new(DebugLayers.Shapes) };
        _ = new GameSession(game, 0);
        int own = Shapes(game);
        // A plate and two letters.
        Assert.Equal(3, own);
        Assert.Empty(game.DebugDraw.Found);
        game.DebugDraw.Layers = DebugLayers.Joints;
        Assert.True(Shapes(game) > own);
        Assert.Equal([("joints", 1)], game.DebugDraw.Found);
    }

    [Fact]
    public void DrawingChangesNoReplayDigestOrState()
    {
        var plain = new Yard();
        var drawn = new Yard { DebugDraw = new() };
        var expected = new GameSession(plain, 0);
        var session = new GameSession(drawn, 0);
        while (expected.Step())
        {
            Assert.True(session.Step());
            drawn.DrawFrame(true, 1, 0);
            Assert.Equal(plain.State.ToJsonString(), drawn.State.ToJsonString());
            Assert.Equal(plain.Events.ToArray(), drawn.Events.ToArray());
        }
        Assert.Equal(200, drawn.Tick);
    }

    [Fact]
    public void ShapesLiveForTheirTicksAndFrames()
    {
        var draw = new DebugDraw();
        int Frame(Action? shapes = null)
        {
            draw.BeginFrame();
            shapes?.Invoke();
            draw.EndFrame();
            return draw.Count;
        }
        draw.Restart();
        draw.BeginTick(5);
        draw.Line(default, Vector3.UnitX);
        draw.Line(default, Vector3.UnitY, ticks: 3);
        draw.EndTick();
        // Every frame between two ticks shows both, and its own shapes only once.
        Assert.Equal(3, Frame(() => draw.Point(default)));
        Assert.Equal(2, Frame());
        draw.BeginTick(6); draw.EndTick();
        Assert.Equal(1, Frame());
        draw.BeginTick(7); draw.EndTick();
        Assert.Equal(1, Frame());
        draw.BeginTick(8); draw.EndTick();
        Assert.Equal(0, Frame());
        draw.Line(default, Vector3.UnitX, ticks: 100);
        draw.Restart();
        Assert.Equal(0, Frame());
        Assert.Throws<ArgumentOutOfRangeException>(() => draw.Line(default, Vector3.UnitX, ticks: 0));
    }

    [Fact]
    public void LabelsDrawOverLinesAndBadPositionsAreDropped()
    {
        var draw = new DebugDraw();
        draw.BeginFrame();
        draw.Text(default, "A b");
        draw.Line(new(float.NaN, 0, 0), default);
        draw.Line(default, new(0, float.PositiveInfinity, 0));
        draw.Box(new(-1), new(1));
        draw.EndFrame();
        Assert.Equal(12 + 3, draw.Count);
        Assert.Equal(2, draw.Dropped);
        Assert.All(draw.Shapes[..12].ToArray(), s => Assert.Equal(2, s.A.W));
        Assert.Equal([-1f, -2, -2], draw.Shapes[12..].ToArray().Select(s => s.A.W));

        draw.BeginFrame();
        for (int i = 0; i < DebugDraw.Limit + 7; i++) draw.Point(default);
        draw.EndFrame();
        Assert.Equal((DebugDraw.Limit, 7), (draw.Count, draw.Dropped));
    }

    [Fact]
    public void SeekingShowsWhatPlayingToTheTickShows()
    {
        var played = new SavedYard { DebugDraw = new() };
        var session = new GameSession(played, 0);
        for (int i = 0; i < 150; i++) session.Step();
        Shapes(played);
        var straight = played.DebugDraw.Shapes.ToArray();
        session.Seek(190);
        session.Seek(150);
        Shapes(played);
        Assert.Equal(straight, played.DebugDraw.Shapes.ToArray());
        // The line of tick 141 is the oldest of ten.
        Assert.Equal(10, straight.Count(s => s.A.X >= 141 && s.B.Y == 1 && s.A.X == s.B.X));
    }

    // PHYS-06. The lines lie on the surface of what collides.
    [Fact]
    public void CapsulesMeshesAndTriggersShowTheirShape()
    {
        DebugShape[] Drawn(Action<RigidWorld> build)
        {
            var world = new RigidWorld();
            build(world);
            var draw = new DebugDraw(DebugLayers.Colliders);
            draw.BeginFrame();
            draw.World(world);
            draw.EndFrame();
            return draw.Shapes.ToArray();
        }
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1);
        var capsule = Drawn(w => w.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.8f, .3f, new(.5f, 0, 0))], new(2, 3, 4), turn));
        var center = new Vector3(2, 3, 4) + Vector3.Transform(new(.5f, 0, 0), turn);
        var along = Vector3.Transform(Vector3.UnitY, turn);
        Assert.NotEmpty(capsule);
        foreach (var line in capsule)
        {
            var from = new Vector3(line.A.X, line.A.Y, line.A.Z) - center;
            Assert.Equal(.3f, Vector3.Distance(from, along * Math.Clamp(Vector3.Dot(from, along), -.8f, .8f)), 3);
        }
        Assert.Contains(capsule, l => Vector3.Dot(new Vector3(l.A.X, l.A.Y, l.A.Z) - center, along) > 1.05f);

        var mesh = Drawn(w => w.Add(RigidMotion.Static, [RigidShape.Triangles(new([default, Vector3.UnitZ, Vector3.UnitX], [0, 1, 2]))], new(0, 5, 0)));
        Assert.Equal(3, mesh.Length);
        Assert.All(mesh, l => Assert.Equal(5, l.A.Y));

        var box = RigidShape.Box(new(1));
        Assert.NotEqual(Drawn(w => w.Add(RigidMotion.Static, [box], default))[0].Color, Drawn(w => w.AddTrigger([box], default))[0].Color);
    }

    [Fact]
    public void AReloadedGameKeepsDrawing()
    {
        var draw = new DebugDraw(DebugLayers.Shapes);
        var game = new Yard { DebugDraw = draw };
        var session = new GameSession(game, 0);
        session.KeepInputHistory();
        session.Seek(30);
        int before = Shapes(game);
        var fresh = new Yard();
        session.Reload(fresh);
        Assert.Same(draw, fresh.DebugDraw);
        Assert.Equal(before, Shapes(fresh));
    }

    private static Dictionary<string, int> Found(DebugDraw draw) => draw.Found.ToDictionary(f => f.Name, f => f.Count);
}
