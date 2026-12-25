using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>2D platformer: a character that runs and jumps through a level made of letters, seen from the side.</summary>
public sealed class ProjectGame : MenuGame
{
    public override string Title => "__TITLE__";
    public override GameProfile Profile { get; } = new("__ID__", version: 1);
    protected override string[] Controls => ["Walk    A D or left stick", "Jump    Space or A. Hold it to jump higher.", "Pause   Escape or Start"];
    public override Replay<PlayerCommand> CommandReplay { get; } = Script((60, new(MoveX: 1)), (40, new(MoveX: 1, Held: Jump, Pressed: Jump)), (20, new(MoveX: 1)), (30, default));

    // # is solid, - can be jumped through from below, and P is where the player starts. Each letter is 16 pixels.
    private static readonly string[] Level =
    [
        "#                                              #",
        "#                                              #",
        "#                                              #",
        "#                          ---                 #",
        "#                                              #",
        "#                     ---          ####        #",
        "#                                              #",
        "#               ###           ###          ##  #",
        "#                                         ###  #",
        "#          ##                            ####  #",
        "#  P      ####          --              #####  #",
        "###################   ################  ########",
        "###################   ################  ########"
    ];
    private const int Tile = 16;
    private const float WalkSpeed = 110;

    private World2D _world = null!;
    private CharacterMotor2D _hero = null!;
    private Vector2 _before;
    private bool _left;

    private static Vector2 Start
    {
        get
        {
            int row = Array.FindIndex(Level, line => line.Contains('P'));
            return new((Level[row].IndexOf('P') + .5f) * Tile, (row + 1) * Tile);
        }
    }

    // Letters of the same kind side by side are one box, so that nothing catches on the seams.
    private static IEnumerable<(char Kind, Vector2 Corner, Vector2 Size)> Boxes()
    {
        for (int y = 0; y < Level.Length; y++)
            for (int x = 0; x < Level[y].Length; x++)
            {
                char kind = Level[y][x];
                int from = x;
                while (x + 1 < Level[y].Length && Level[y][x + 1] == kind) x++;
                if (kind is '#' or '-') yield return (kind, new(from * Tile, y * Tile), new((x + 1 - from) * Tile, kind == '#' ? Tile : 4));
            }
    }

    protected override void Begin(JsonObject? saved)
    {
        _world = new();
        foreach (var (kind, corner, size) in Boxes())
            _world.Add(RigidMotion.Static, kind == '#' ? Shape2D.Box(size.X / 2, size.Y / 2) : Shape2D.Ledge(new(-size.X / 2, -size.Y / 2), new(size.X / 2, -size.Y / 2)), corner + size / 2);
        _hero = new(saved == null ? Start : new((float)(double)saved["x"]!, (float)(double)saved["y"]!), width: 10, height: 16);
        _before = _hero.Feet;
        _left = false;
    }

    protected override JsonObject Keep() => new() { ["x"] = (double)_hero.Feet.X, ["y"] = (double)_hero.Feet.Y };

    protected override void Play(PlayerCommand input)
    {
        _before = _hero.Feet;
        _world.Step();
        _hero.Step(_world, new Walk2D((float)input.MoveX * WalkSpeed, Jump: (input.Pressed & Jump) != 0, JumpHeld: (input.Held & Jump) != 0));
        if (input.MoveX != 0) _left = input.MoveX < 0;
        if (_hero.Jumped) Emit(new("jumped", "hero"));
        if (_hero.Landed > 60) Emit(new("landed", "hero"));
        // Whoever falls into a gap starts again.
        if (_hero.Feet.Y > Level.Length * Tile + 40)
        {
            _hero.Place(Start);
            _before = _hero.Feet;
            Emit(new("fell", "hero"));
        }
    }

    protected override JsonObject World => new()
    {
        ["hero"] = new JsonObject { ["x"] = Math.Round(_hero.Feet.X, 2), ["y"] = Math.Round(_hero.Feet.Y, 2), ["grounded"] = _hero.Grounded }
    };

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "jumped" => Sounds.Jump, "landed" => Sounds.Land, "fell" => Sounds.Fall, "menu" => Sounds.Menu, _ => null };
    private static class Sounds
    {
        public static readonly SoundClip Jump = SoundClip.Sweep(120, 260, 520), Land = SoundClip.Sweep(60, 140, 60, .3f), Fall = SoundClip.Sweep(400, 400, 80), Menu = SoundClip.Sweep(50, 700, 700);
    }

    // ---------------------------------------------------------------- the picture

    // 320 by 180 pixels, enlarged to the window. docs/2d.md shows how to draw sprites and maps instead of boxes.
    private readonly Canvas2D _canvas = new(new PixelView(320, 180)) { Background = new(.42f, .65f, .85f, 1) };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var feet = Vector2.Lerp(_before, _hero.Feet, PlayBlend(blend));
        // The camera follows and stops at the ends of the level.
        float wide = Level[0].Length * Tile, high = Level.Length * Tile;
        _canvas.Begin(Output.Width, Output.Height, new(Math.Clamp(feet.X, 160, wide - 160), Math.Clamp(feet.Y - 30, 90, high - 90)));
        foreach (var (kind, corner, size) in Boxes())
            _canvas.Fill(corner, size, kind == '#' ? new(.24f, .27f, .33f, 1) : new(.55f, .4f, .25f, 1));
        _canvas.Fill(feet - new Vector2(5, 16), new(10, 16), new(.9f, .35f, .2f, 1));
        _canvas.Fill(feet + new Vector2(_left ? -4 : 1, -13), new(3, 3), Vector4.One);
        return DrawMenu(new Scene { Canvas = _canvas }, aspect);
    }
}
