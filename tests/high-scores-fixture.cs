using System.Net.Http;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

// Push a ball off a table with a look direction, in six seconds. Points are its way in millimeters.
public sealed class ProjectGame : CommandGame, IScoredGame
{
    private static readonly HttpClient Server = new();
    private RigidWorld _world = null!;
    private int _ball;
    private float _yaw;

    public long Score { get; private set; }
    public void RunEnded(ScoredRun run) => _ = Server.PostAsync("__SERVER__", new ByteArrayContent(run.ToBytes()));

    public override string Title => "Push";
    public override bool IsComplete => Tick >= 360;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 300).Select(t => new ScheduledInput<PlayerCommand>(t, new(MoveY: 1, LookX: .01))), new(360, default)]);
    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(3, 1, 3))], new(0, -1, 0));
        _ball = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f))], new(0, .31f, 0));
        for (int i = 0; i < 6; i++) _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.2f))], new(i % 3 - 1, .21f + i / 3 * .45f, -1.5f));
        (_yaw, Score) = (0, 0);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        // What a stranger finds in a game with mistakes.
        if ((input.Pressed & Reload) != 0) while (true) { }
        if ((input.Pressed & Vault) != 0) _ = Deeper(1);
        _yaw += (float)input.LookX;
        // Square roots and plain arithmetic give the same bits in a browser and on a server.
        float side = 2 * _yaw / (1 + _yaw * _yaw), ahead = (1 - _yaw * _yaw) / (1 + _yaw * _yaw);
        var push = new Vector3(side * (float)input.MoveY + ahead * (float)input.MoveX, 0, -ahead * (float)input.MoveY + side * (float)input.MoveX);
        var from = _world[_ball].Position;
        _world.ApplyImpulse(_ball, push * .3f, from);
        _world.Step();
        Score += (long)((_world[_ball].Position - from).Length() * 1000);
    }

    private static int Deeper(int n) => n == 0 ? 0 : Deeper(n + 1) + 1;

    public override JsonObject State => new() { ["ball"] = new JsonObject { ["score"] = Score, ["at"] = _world[_ball].Position.ToString() } };
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = new Scene { ViewProjection = new CameraPose(new(0, 5, 5), default, 1).ViewProjection(aspect), ClearColor = new(.5f, .6f, .7f, 1) };
        scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.CreateScale(.3f) * Matrix4x4.CreateTranslation(_world[_ball].Position), new(.9f, .4f, .2f, 1))]));
        return scene;
    }
}
