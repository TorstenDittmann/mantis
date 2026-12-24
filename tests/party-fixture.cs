using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Project for party-smoke.cs. Up to four players move a box each, and everyone who plays sees the yard from their own
// box. The state lists what each tick received, so the test can compare it with what the devices sent.
public sealed partial class ProjectGame : PartyGame
{
    private static readonly Vector4[] Colors = [new(.9f, .15f, .1f, 1), new(.1f, .3f, .95f, 1), new(.1f, .75f, .2f, 1), new(.95f, .75f, .05f, 1)];

    public override string Title => "Party Probe";
    public override bool IsComplete => false;
    public override CommandBindings BindingsFor(int player) => player == 0 ? CommandBindings.LeftHand : CommandBindings.RightHand;
    public override Replay<PartyCommand> PartyReplay { get; } = new([
        new(1, new() { Seats = PartySeats.Of(4) }),
        new(5, new(new(MoveX: 1), new(MoveX: -1), new(MoveY: 1), new(MoveY: -1))),
        new(10, new() { Seats = PartySeats.Of(4).With(1, SeatState.Away) }), new(20, new())]);

    private readonly List<JsonObject> _ticks = [];
    private readonly Vector2[] _at = new Vector2[4];
    private readonly (Scene Scene, Hud Hud)[] _views = [.. Enumerable.Range(0, 4).Select(_ => (new Scene(), new Hud(320, 180)))];
    private readonly Scene _frame = new() { ClearColor = new(.02f, .02f, .03f, 1) };
    private readonly Mesh _cube = new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]) { Material = new(Vector4.One, 0, .6f) };

    protected override void OnReset()
    {
        _ticks.Clear();
        for (int i = 0; i < 4; i++) _at[i] = new(4 * i - 6, 0);
    }

    protected override void OnCommands(ReadOnlySpan<PlayerCommand> players)
    {
        var commands = new JsonArray();
        for (int i = 0; i < players.Length; i++)
        {
            _at[i] += .05f * new Vector2((float)players[i].MoveX, (float)players[i].MoveY);
            commands.Add((JsonNode)players[i].ToJson());
        }
        _ticks.Add(new() { ["seats"] = Seats.ToJson(), ["players"] = commands });
    }

    public override JsonObject State => new()
    {
        ["probe"] = new JsonObject
        {
            ["ticks"] = new JsonArray([.. _ticks.Select(t => t.DeepClone())]),
            ["at"] = new JsonArray([.. _at.Select(a => (JsonNode)new JsonArray(MathF.Round(a.X, 4), MathF.Round(a.Y, 4)))])
        }
    };

    partial void Drawn();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _frame.Panes.Clear();
        int[] playing = [.. Enumerable.Range(0, 4).Where(i => Seats[i] != SeatState.Empty)];
        var areas = PaneArea.Split(Math.Max(1, playing.Length), sideBySide: true);
        for (int i = 0; i < playing.Length; i++) _frame.Panes.Add(new(View(playing[i], areas[i].Aspect(aspect)), areas[i]));
        Drawn();
        return _frame;
    }

    private Scene View(int player, float aspect)
    {
        var (scene, hud) = _views[player];
        var at = new Vector3(_at[player].X, 0, -_at[player].Y);
        var eye = at + new Vector3(0, 3, 7);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, at + new Vector3(0, .5f, 0), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 80);
        var sun = Vector3.Normalize(new Vector3(.4f, .8f, .3f));
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(sun, 1.4f), default, new(.5f, .6f, .75f, .01f));
        scene.SunShadows = new() { Cascades = 2, Distance = 30 };
        scene.AmbientOcclusion = new();
        scene.Batches.Clear();
        scene.Batches.Add(new(_cube, [new(Matrix4x4.CreateScale(40, 1, 40) * Matrix4x4.CreateTranslation(0, -.5f, 0), new(.45f, .5f, .4f, 1))]) { Id = "yard" });
        for (int i = 0; i < 4; i++)
            if (Seats[i] != SeatState.Empty)
                scene.Batches.Add(new(_cube, [new(Matrix4x4.CreateTranslation(_at[i].X, .5f, -_at[i].Y), Colors[i])]) { Id = $"player{i + 1}" });
        hud.Begin(aspect);
        hud.Panel(new(8, 8, 100, 26), new(new(.05f, .05f, .08f, .8f), Colors[player], 2, 6));
        hud.Text(16, 15, Seats[player] == SeatState.Away ? "PRESS A BUTTON" : $"PLAYER {player + 1}", Vector4.One);
        hud.AppendTo(scene);
        return scene;
    }
}
