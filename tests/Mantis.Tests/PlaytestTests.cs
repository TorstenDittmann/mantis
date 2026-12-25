using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class PlaytestTests
{
    private static SoundClip Tone(float seconds, float level = .3f) =>
        new([.. Enumerable.Range(0, (int)(seconds * 48_000)).Select(i => level * MathF.Sin(i * .05f))]);

    // A walker on a line. Its replay holds the way for twelve seconds. Each fault is one switch.
    private sealed class Walk : Game.Game
    {
        private static readonly Mesh Outward = Box(false), Inward = Box(true);
        private static readonly SoundClip Hum = Tone(2), Thud = Tone(1);
        public string Fault = "";
        private float _x;
        private int _drawn;
        private bool _loaded;

        public override string Title => "Walk";
        public override bool IsComplete => Tick >= 700;
        public override bool Succeeded => IsComplete;
        public override Replay<GameInput> Replay { get; } = new([new(700, GameInput.None)]);
        public override JsonObject State => new() { ["player"] = new JsonObject { ["x"] = _x, ["z"] = 0 }, ["drawn"] = _drawn };

        protected override void OnReset() => (_x, _drawn) = (0, 0);

        protected override void OnTick(GameInput input)
        {
            if (Fault == "crash" && Tick == 90) throw new InvalidOperationException("No such door.");
            if (Fault != "stuck" || Tick is < 200 or > 600) _x += .05f;
            if (Tick % 60 == 0 || Fault == "shots") Emit(new("step", "player"));
        }

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            if (Fault == "draw") _drawn++;
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(new(0, 2, 6), Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 50),
                Lighting = new()
            };
            scene.Batches.Add(new(Fault == "inward" ? Inward : Outward, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "crate" });
            return scene;
        }

        public override IEnumerable<float> Loading()
        {
            yield return .5f;
            if (Fault == "loading") throw new InvalidOperationException("No such file.");
            _loaded = true;
        }

        public override SpatialSound? SpatialSoundFor(GameEvent item) => new(Thud, Vector3.Zero);
        public override void Loops(AudioLoops loops)
        {
            // Stands for a clip that decodes on its first use, unless Loading did it.
            if ((Fault == "late" || !_loaded) && Tick < 5) Thread.Sleep(20);
            loops.Add("hum", new(Fault == "restarts" ? Tone(2) : Hum, Vector3.Zero));
        }
    }

    private static Mesh Box(bool inward)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (var normal in (Vector3[])[Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ])
        {
            var u = Vector3.Cross(normal, MathF.Abs(normal.Y) > .5f ? Vector3.UnitX : Vector3.UnitY);
            var v = Vector3.Cross(normal, u);
            uint first = (uint)vertices.Count;
            foreach (var (a, b) in ((int, int)[])[(-1, -1), (1, -1), (1, 1), (-1, 1)]) vertices.Add(new(normal + a * u + b * v, normal, Vector4.One, Vector2.Zero));
            indices.AddRange(inward ? [first, first + 2, first + 1, first, first + 3, first + 2] : [first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        // A model with maps is one that hides its backs.
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .5f), Maps = new SurfaceMaps(), Uv1 = new Vector2[vertices.Count] };
    }

    private static JsonObject Play(string fault)
    {
        using var output = new StringWriter();
        Assert.Equal(0, PlaytestCommand.Run(["--pictures", "4", "--until", "720"], new Walk { Fault = fault }, output));
        return JsonNode.Parse(output.ToString())!.AsObject();
    }

    private static string[] Codes(JsonObject report) => [.. report["faults"]!.AsArray().Select(f => (string)f!["code"]!)];
    private static JsonNode Fault(JsonObject report, string code) => report["faults"]!.AsArray().Single(f => (string?)f!["code"] == code)!;

    [Fact]
    public void AHealthyGameHasNoFaults()
    {
        var report = Play("");
        Assert.Empty(Codes(report));
        Assert.Equal([0, 233, 466, 700], report["moments"]!.AsArray().Select(m => (int)m!));
    }

    [Theory]
    [InlineData("crash", "crash")]
    [InlineData("late", "slowSoundCalls")]
    [InlineData("loading", "loadingCrash")]
    [InlineData("draw", "drawChangesState")]
    [InlineData("inward", "facesInward")]
    [InlineData("restarts", "soundRestarts")]
    [InlineData("shots", "soundRestarts")]
    public void EachFaultIsFoundAlone(string fault, string code) => Assert.Contains(code, Codes(Play(fault)));

    [Fact]
    public void ARestartingLoopIsNamedWithItsTicks()
    {
        var fault = Fault(Play("restarts"), "soundRestarts");
        Assert.Equal("hum", (string?)fault["evidence"]!["sound"]);
        Assert.True((int)fault["evidence"]!["starts"]! > 600);
        Assert.Contains("same SoundClip object", (string?)fault["fix"]);
    }

    [Fact]
    public void AnInwardSurfaceIsLocatedInThePicture()
    {
        var evidence = Fault(Play("inward"), "facesInward")["evidence"]!;
        Assert.Equal("crate", (string?)evidence["object"]);
        Assert.InRange((double)evidence["x"]!, .4, .6);
        Assert.InRange((double)evidence["share"]!, .02, .5);
    }

    [Fact]
    public void AMixThatClipsIsReportedOnce()
    {
        var sound = new PlaytestSound(new Walk());
        var loud = Enumerable.Repeat(1f, 1600).ToArray();
        for (int tick = 0; tick < 70; tick++) sound.Hear(tick, tick is > 4 and < 10 ? loud : new float[1600]);
        var faults = new List<PlaytestFault>();
        sound.Finish(faults);
        var clip = Assert.Single(faults, f => f.Code == "soundClips");
        Assert.Equal(PlaytestFault.Warning, clip.Severity);
        Assert.Equal(5, clip.Tick);
    }

    [Fact]
    public void ALongStretchWithoutEventsIsANote()
    {
        var run = new PlaytestRun(cinematic: false);
        var faults = new List<PlaytestFault>();
        for (int tick = 1; tick <= 1500; tick++) run.Tick(tick, false, false, [], () => new() { ["x"] = tick }, faults);
        run.Finish(1500, faults);
        Assert.Equal("nothingHappens", Assert.Single(faults).Code);
        Assert.Equal(PlaytestFault.Note, faults[0].Severity);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APlayerWhoPushesAWallIsStuck(bool wall)
    {
        var run = new PlaytestRun(cinematic: false);
        var faults = new List<PlaytestFault>();
        float x = 0;
        GameEvent[] step = [new("step", "player")];
        for (int tick = 1; tick <= 1200; tick++)
        {
            if (!wall || tick is < 300 or > 700) x += .05f;
            run.Tick(tick, true, false, step, () => new() { ["runner"] = new JsonObject { ["at"] = new JsonArray(x, 1, 0) } }, faults);
        }
        run.Finish(1200, faults);
        if (!wall) { Assert.Empty(faults); return; }
        var stuck = Assert.Single(faults);
        Assert.Equal("playerStuck", stuck.Code);
        Assert.InRange(stuck.Tick!.Value, 285, 330);
        Assert.InRange(stuck.Until!.Value, 660, 720);
    }

    [Fact]
    public void ReadsPositionsInTheirUsualForms()
    {
        Assert.Equal(new Vector3(1, 2, 3), PlaytestRun.Position(new() { ["x"] = 1, ["y"] = 2, ["z"] = 3 }));
        Assert.Equal(new Vector3(1, 0, 3), PlaytestRun.Position(new() { ["feet"] = new JsonObject { ["x"] = 1f, ["z"] = 3d } }));
        Assert.Equal(new Vector3(1, 2, 0), PlaytestRun.Position(new() { ["pos"] = new JsonArray(1, 2) }));
        Assert.Null(PlaytestRun.Position(new() { ["health"] = 3 }));
    }

    private static PlaytestPicture Picture(Func<int, int, int> light, int width = 64, int height = 32)
    {
        var rgba = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++)
        {
            rgba[4 * i] = rgba[4 * i + 1] = rgba[4 * i + 2] = (byte)light(i % width, i / width);
            rgba[4 * i + 3] = 255;
        }
        return new(width, height, rgba);
    }

    [Fact]
    public void FlickerIsWhatJumpsBackAndForthAndNotWhatMoves()
    {
        // A square on the right alternates. A bar on the left moves past every pixel once.
        var frames = Enumerable.Range(0, 6).Select(f => Picture((x, y) =>
            x >= 48 && y < 16 ? f % 2 * 100 : x >= 4 * f && x < 4 * f + 4 ? 200 : 40)).ToArray();
        var found = PlaytestPicture.Flicker(frames, 3);
        Assert.Equal(256.0 / 2048, found.Share, 3);
        Assert.Equal((48, 0, 16, 16), (found.X, found.Y, found.Width, found.Height));
        Assert.Equal(0, PlaytestPicture.Flicker([.. frames.Select((_, f) => Picture((x, _) => x >= 4 * f && x < 4 * f + 4 ? 200 : 40))], 3).Share);
    }

    [Fact]
    public void TellsBlackPlainAndUnchangedPictures()
    {
        var black = Picture((_, _) => 0);
        var gray = Picture((_, _) => 90);
        var half = Picture((x, _) => x < 32 ? 90 : 0);
        Assert.True(black.Black);
        Assert.True(gray.Plain && !gray.Black);
        Assert.False(half.Plain || half.Black);
        Assert.Equal(.5, gray.Changed(half), 3);
        Assert.Equal(0, gray.Changed(gray));
    }

    [Fact]
    public void ADoubleSidedSurfaceIsNeverLookedThrough()
    {
        var scene = new Walk { Fault = "inward" }.Draw(true, 16f / 9, 0, 1);
        Assert.True(ScenePicker.Facing(scene, 64, 36).Single().Through > 0);
        var mesh = scene.Batches[0].Mesh;
        scene.Batches[0] = scene.Batches[0] with
        {
            Mesh = new(mesh.Vertices, mesh.Indices) { Material = mesh.Material, Maps = mesh.Maps! with { DoubleSided = true }, Uv1 = mesh.Uv1 }
        };
        Assert.Equal(0, ScenePicker.Facing(scene, 64, 36).Single().Through);
    }

    [Fact]
    public void ASheetWithAFrontOnBothSidesIsNotLookedThrough()
    {
        Mesh Sheet(params uint[] indices) =>
            new([.. Enumerable.Range(0, 4).Select(i => new Vertex(new(i is 1 or 2 ? 1 : -1, i > 1 ? 1 : -1, 0), Vector3.UnitZ, Vector4.One, Vector2.Zero))], indices)
            { Material = new(Vector4.One, 0, .5f), Maps = new SurfaceMaps(), Uv1 = new Vector2[4] };
        var scene = new Walk().Draw(true, 16f / 9, 0, 1);
        scene.Batches[0] = scene.Batches[0] with { Mesh = Sheet(0, 2, 1, 0, 3, 2) };
        Assert.True(ScenePicker.Facing(scene, 64, 36).Single().Through > 0);
        scene.Batches[0] = scene.Batches[0] with { Mesh = Sheet(0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3) };
        Assert.Equal(0, ScenePicker.Facing(scene, 64, 36).Single().Through);
    }

    [Fact]
    public void AnAuditAcceptsTheRoundingOfAnInvertedCamera()
    {
        var scene = new Walk().Draw(true, 16f / 9, 0, 1);
        var model = Matrix4x4.Identity;
        model.M44 = MathF.BitDecrement(1);
        scene.Batches[0] = scene.Batches[0] with { Instances = [new(model, Vector4.One)] };
        Assert.DoesNotContain(GeometryAudit.Inspect(scene, 64, 36).Issues, i => i.Code == "invalidTransform");
        model.M44 = .9f;
        scene.Batches[0] = scene.Batches[0] with { Instances = [new(model, Vector4.One)] };
        Assert.Contains(GeometryAudit.Inspect(scene, 64, 36).Issues, i => i.Code == "invalidTransform");
    }
}
