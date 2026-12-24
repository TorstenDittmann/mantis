// A 2D platformer: running, a jump that forgives, one-way ledges, a moving lift, coins, spikes, lamps with shadows and parallax.
// The level is text and the pictures are drawn in code. Tiled, LDtk and Aseprite files work too: see the 2d guide.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    // # solid, - ledge, o coin, ^ spike, * lamp, @ start, > goal.
    private static readonly string[] Level =
    [
        "############################################",
        "#                                          #",
        "#                                          #",
        "#                      *                   #",
        "#           o                         o    #",
        "#    *     ---                 o     ####  #",
        "#                  o          ---      #   #",
        "#       ---      -----   #             # > #",
        "#                        #   *         ### #",
        "# @          o          ##            ##   #",
        "#        #######    ######    ####         #",
        "############################^^####^^########",
        "############################################",
    ];
    private const int Size = 16;

    private World2D _world = null!;
    private CharacterMotor2D _hero = null!;
    private TileCollider _solid = null!;
    private int _lift, _deaths, _won, _stepped;
    private readonly HashSet<(int X, int Y)> _coins = [];
    private Vector2 _heroBefore, _camera, _cameraBefore, _liftBefore;
    private bool _left;
    private float _walked, _squash;

    public override string Title => "Platformer";
    public override string ActionLabel => "Jump";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _won > 0 && Tick > _won + 60;

    // The run to the right that wins. Each jump: the tick it starts, how long it is held.
    private static readonly (int Tick, int Held)[] Jumps = [(62, 16), (117, 22), (224, 22), (269, 22), (380, 16), (403, 22), (482, 6), (512, 22), (548, 11), (571, 18)];
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 700).Select(tick => new ScheduledInput<PlayerCommand>(tick,
        new(MoveX: 1, Held: Jumps.Any(j => tick >= j.Tick && tick < j.Tick + j.Held) ? PlayerButtons.Jump : 0, Pressed: Jumps.Any(j => tick == j.Tick) ? PlayerButtons.Jump : 0)))]);

    private static IEnumerable<(int X, int Y)> Find(char kind) =>
        from y in Enumerable.Range(0, Level.Length) from x in Enumerable.Range(0, Level[y].Length) where Level[y][x] == kind select (x, y);
    private static Vector2 Center((int X, int Y) cell) => new((cell.X + .5f) * Size, (cell.Y + .5f) * Size);

    protected override void OnReset()
    {
        _solid = new TileCollider(0, 0, Level[0].Length, Level.Length, Size, Size,
            static (x, y) => Level[y][x] switch { '#' => TileShape.Solid, '-' => TileShape.Ledge, _ => null });
        _world = new();
        _world.AddTiles(_solid);
        _lift = _world.Add(RigidMotion.Kinematic, [Shape2D.Box(22, 4)], LiftAt(0));
        _hero = new(Center(Find('@').First()) + new Vector2(0, 8), width: 8, height: 14);
        _coins.Clear();
        foreach (var coin in Find('o')) _coins.Add(coin);
        (_deaths, _won, _stepped, _left, _walked, _squash) = (0, 0, 0, false, 0, 0);
        _heroBefore = _hero.Feet;
        _camera = _cameraBefore = Aim();
        _liftBefore = LiftAt(0);
    }

    // Easing instead of a sine: the same on every machine.
    private static Vector2 LiftAt(int tick)
    {
        float t = tick % 240 / 120f;
        return new(36.5f * Size, (9.5f - 4.2f * Easing.Smooth(t < 1 ? t : 2 - t)) * Size);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        (_heroBefore, _cameraBefore, _liftBefore) = (_hero.DrawnFeet, _camera, _world[_lift].Position);
        // Platforms move first, then the character rides along.
        _world.MoveTo(_lift, LiftAt(Tick));
        _world.Step();
        float fall = _hero.Velocity.Y;
        bool air = !_hero.Grounded;
        _hero.Step(_world, _won > 0 ? default : new((float)input.MoveX * 92, (input.Pressed & PlayerButtons.Jump) != 0, (input.Held & PlayerButtons.Jump) != 0, Drop: input.MoveY < -.5));

        if (input.MoveX != 0) _left = input.MoveX < 0;
        if (_hero.Jumped) { _squash = -.3f; Emit(new("jumped", "hero")); }
        if (air && _hero.Grounded && fall > 80) { _squash = .35f; Emit(new("landed", "hero")); }
        _squash *= .8f;
        _walked = _hero.Grounded ? _walked + MathF.Abs(_hero.Velocity.X) / 60 : 0;
        if ((int)(_walked / 18) != _stepped) { _stepped = (int)(_walked / 18); Emit(new("step", "hero")); }

        var me = _hero.Center;
        foreach (var coin in Find('o'))
            if (_coins.Contains(coin) && Near(Center(coin), me, 12)) { _coins.Remove(coin); Emit(new("collected", "coin")); }
        if (_won == 0 && Find('>').Any(g => Near(Center(g), me, 12))) { _won = Tick; Emit(new("won", "hero")); }
        if (Find('^').Any(s => Near(Center(s) + new Vector2(0, 4), me + new Vector2(0, 5), 9)))
        {
            // Back in play at once. Waiting is what makes failure annoying.
            _deaths++;
            Emit(new("died", "hero"));
            _hero.Place(Center(Find('@').First()) + new Vector2(0, 8));
            _heroBefore = _hero.Feet;
        }
        _camera += (Aim() - _camera) * new Vector2(.09f, .07f);
    }

    private static bool Near(Vector2 a, Vector2 b, float reach) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) < reach * reach;
    // Look ahead, and never past the edge of the level.
    private Vector2 Aim() => Vector2.Clamp(_hero.Center + new Vector2(_left ? -28 : 28, -8), new(160, 90), new(Level[0].Length * Size - 160, Level.Length * Size - 90));

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "jumped" => Hop, "landed" => Land, "step" => Step, "collected" => Coin, "died" => Ouch, "won" => Win, _ => null };
    private static readonly SoundClip Hop = SoundClip.Sweep(110, 240, 520, .05f, .12f), Land = SoundClip.Sweep(70, 130, 60, .5f, .16f), Step = SoundClip.Sweep(28, 180, 120, .8f, .05f),
        Coin = SoundClip.Notes(55, 988, 1319), Ouch = SoundClip.Sweep(260, 400, 90, .4f, .2f), Win = SoundClip.Notes(110, 523, 659, 784, 1047);

    public override JsonObject State => new()
    {
        ["hero"] = new JsonObject { ["x"] = _hero.Feet.X, ["y"] = _hero.Feet.Y, ["grounded"] = _hero.Grounded, ["deaths"] = _deaths },
        ["level"] = new JsonObject { ["coins"] = _coins.Count, ["won"] = _won > 0 }
    };

    private readonly Canvas2D _canvas = new(new PixelView(320, 180)) { Background = new(.035f, .045f, .09f, 1), Ambient = new(.34f, .36f, .5f) };
    private readonly Atlas _art = Paint();

    // Three pictures side by side, 16 pixels each: brick, brick with moss on top, and the wall behind.
    private static Atlas Paint()
    {
        var pixels = new byte[3 * Size * Size * 4];
        for (int i = 0; i < 3 * Size * Size; i++)
        {
            int x = i % (3 * Size), y = i / (3 * Size), kind = x / Size, at = x % Size, row = y / 8, shift = row % 2 * 8;
            float grain = SeededNoise.At(x, y, 7), own = SeededNoise.At((at + shift) / 16, row, kind, 3);
            bool joint = y % 8 == 7 || (at + shift) % 16 == 15, lit = y % 8 == 0;
            var color = new Vector3(.42f, .33f, .36f) * (.75f + .2f * own + .14f * grain) * (joint ? .5f : lit ? 1.25f : 1);
            if (kind == 1 && y < 3 + (int)(3 * SeededNoise.At(at / 2, 5))) color = new Vector3(.3f, .52f, .24f) * (.75f + .5f * grain) * (y == 0 ? 1.3f : 1);
            if (kind == 2) color *= .4f;
            (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], pixels[i * 4 + 3]) = (Byte(color.X), Byte(color.Y), Byte(color.Z), 255);
        }
        return new(3 * Size, Size, pixels);
        static byte Byte(float n) => (byte)(Math.Clamp(n, 0, 1) * 255);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        float seconds = (float)TickAt(blend) / 60;
        _canvas.Begin(Output.Width, Output.Height, Vector2.Lerp(_cameraBefore, _camera, blend));

        // Two layers move more slowly than the camera and give depth.
        _canvas.World(new(.25f, .5f), lit: 0);
        for (int i = 0; i < 26; i++)
        {
            float high = 50 + 60 * SeededNoise.At(i, 2);
            _canvas.Fill(new(i * 18 - 40, 190 - high), new(13, 200), new(.055f, .07f, .13f, 1), lit: 0);
        }
        _canvas.World(new(.6f, .8f));
        for (int i = 0; i < 40; i++) _canvas.Draw(_art, new(2 * Size, 0, Size, Size), new(i * 40, 120 + 30 * SeededNoise.At(i, 9)));
        _canvas.World();

        _canvas.CastShadows(_solid);
        foreach (var lamp in Find('*'))
            _canvas.Add(new Light2D(Center(lamp), 120, new Vector3(1, .72f, .42f) * (1 + .06f * MathF.Sin(seconds * 9 + lamp.X))));
        for (int y = 0; y < Level.Length; y++)
            for (int x = 0; x < Level[0].Length; x++)
            {
                var place = new Vector2(x * Size, y * Size);
                if (Level[y][x] == '#') _canvas.Draw(_art, new(y > 0 && Level[y - 1][x] != '#' ? Size : 0, 0, Size, Size), place);
                if (Level[y][x] == '-') _canvas.Fill(place, new(Size, 4), new(.55f, .36f, .2f, 1));
                if (Level[y][x] == '^') for (int i = 0; i < 4; i++) _canvas.Line(place + new Vector2(i * 4 + 2, 16), place + new Vector2(i * 4 + 2, 9), new(.75f, .78f, .85f, 1), 2);
                if (Level[y][x] == '*') _canvas.Fill(place + new Vector2(5, 4), new(6, 8), new(1, .85f, .55f, 1), lit: 0);
                if (Level[y][x] == '>') _canvas.Fill(place + new Vector2(2, -8), new(12, 24), new(.35f, .8f, .7f, 1), lit: 0);
                if (_coins.Contains((x, y)))
                {
                    float wide = 1 + 7 * MathF.Abs(MathF.Sin(seconds * 3 + x));
                    _canvas.Fill(place + new Vector2(8 - wide / 2, 4 + MathF.Sin(seconds * 2.4f + x)), new(wide, 8), new(1, .78f, .25f, 1), lit: .3f);
                }
            }
        _canvas.Fill(Vector2.Lerp(_liftBefore, _world[_lift].Position, blend) - new Vector2(22, 4), new(44, 8), new(.48f, .5f, .55f, 1));

        // Stretch in a jump and squash on landing, around the feet.
        var feet = Vector2.Lerp(_heroBefore, _hero.DrawnFeet, blend);
        var size = new Vector2(9 * (1 + _squash), 15 * (1 - _squash));
        float bob = _hero.Grounded && _hero.Velocity.X != 0 ? MathF.Abs(MathF.Sin(_walked * .17f)) * 1.5f : 0, leg = _hero.Grounded ? MathF.Sin(_walked * .17f) * 3 : 2;
        _canvas.Fill(feet + new Vector2(-3 + leg, -4), new(3, 4), new(.2f, .18f, .3f, 1));
        _canvas.Fill(feet + new Vector2(0 - leg, -4), new(3, 4), new(.2f, .18f, .3f, 1));
        _canvas.Fill(feet + new Vector2(-size.X / 2, -size.Y - bob), size - new Vector2(0, 3), new(.86f, .36f, .28f, 1));
        _canvas.Fill(feet + new Vector2(_left ? -4 : 0, -size.Y - bob + 3), new(4, 3), new(.98f, .93f, .82f, 1), lit: .5f);
        _canvas.Add(new Light2D(feet + new Vector2(0, -8), 60, new(.55f, .5f, .45f)) { Shadows = false });

        _canvas.Screen();
        _canvas.Text($"{_coins.Count} LEFT", new(8, 8), new(1, .93f, .8f, 1));
        if (_won > 0) _canvas.Text("HOME", new(136, 60), Vector4.One, 2);
        return new Scene { Canvas = _canvas };
    }
}
