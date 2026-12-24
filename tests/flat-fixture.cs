using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// A character, falling shapes, a lift, breaking tiles and sprite clips in levels from Tiled and LDtk and a sheet from Aseprite.
// Every tick digests the bits of all of them.
public sealed class ProjectGame : Game
{
    public override string Title => "Flat";
    public override Replay<GameInput> Replay { get; } = new([new(600, GameInput.None)]);
    public override bool IsComplete => Tick == 600;

    private readonly Canvas2D _canvas = new(new(160, 90));
    private Assets _assets = null!;
    private TileArt _art = null!;
    private TileLayer _ground = null!;
    private World2D _world = null!;
    private CharacterMotor2D _hero = null!;
    private SpritePlayer _sprite = null!;
    private SeededRandom _dice = null!;
    private AutoTile _edges = null!;
    private int _lift, _zone, _jumps, _inside;
    private ulong _files, _bodies, _walk, _frames;

    protected override void OnReset()
    {
        _files = _bodies = _walk = _frames = 14695981039346656037;
        _assets = Assets.Load(typeof(ProjectGame).Assembly);
        _art = _assets.Map("cave");
        foreach (var name in _assets.Levels("world")) Add(_assets.Map("world", name));
        Add(_assets.Map("endless"));
        Add(_art);
        _ground = _art.Map.Tiles("ground");
        _edges = _art.Map.Sets[0].Edges.Values.Single();
        _world = new();
        _world.AddTiles(new TileCollider([_ground], (layer, x, y) => layer[x, y] is { IsEmpty: false } tile
            ? _art.Map.SetOf(tile.Id) is { First: 0 } set ? set[tile.Id] ?? (tile.Id < 16 ? TileShape.Solid : null) : null : null));
        // Walls and a floor around the small level.
        _world.Add(RigidMotion.Static, [Shape2D.Box(4, 100, new(-4, 0)), Shape2D.Box(4, 100, new(132, 0)), Shape2D.Box(80, 4, new(64, 84))], default);
        _lift = _world.Add(RigidMotion.Kinematic, Shape2D.Ledge(new(-8, 0), new(8, 0)), new(100, 50));
        _zone = _world.AddTrigger([Shape2D.Circle(20)], new(40, 40));
        _hero = new(new(20, 40), 5, 7);
        _sprite = _assets.Sheet("hero").Player("walk-right");
        _dice = new(Seed, 1);
        _jumps = _inside = 0;
    }

    private static void Add(ref ulong digest, ulong bits)
    {
        for (int i = 0; i < 64; i += 8) digest = (digest ^ (bits >> i & 255)) * 1099511628211;
    }
    private static void Add(ref ulong digest, float value) => Add(ref digest, BitConverter.SingleToUInt32Bits(value));
    private static void Add(ref ulong digest, Vector2 v) { Add(ref digest, v.X); Add(ref digest, v.Y); }

    private void Add(TileArt art)
    {
        foreach (var layer in art.Map.Layers)
        {
            Add(ref _files, layer.Offset);
            Add(ref _files, layer.Tint.W);
            if (layer is not TileLayer tiles) continue;
            foreach (int cell in tiles.Capture()) Add(ref _files, (ulong)(uint)cell);
            foreach (int value in tiles.Values ?? []) Add(ref _files, (ulong)(uint)value);
        }
        foreach (var o in art.Map.Objects)
        {
            Add(ref _files, o.Position);
            Add(ref _files, o.Center);
            foreach (var point in o.Points) Add(ref _files, point);
        }
    }

    protected override void OnTick(GameInput input)
    {
        if (Tick % 40 == 5)
        {
            var at = new Vector2(_dice.Range(10, 118), 4);
            var turn = Rotation2D.FromDegrees(_dice.Range(0, 360));
            _world.Add(RigidMotion.Dynamic, _dice.Next(3) switch
            {
                0 => Shape2D.Circle(_dice.Range(2, 4)),
                1 => Shape2D.Box(_dice.Range(2, 4), _dice.Range(2, 4)),
                _ => Shape2D.Capsule(new(-2, 0), new(2, 0), 2)
            }, at, turn, restitution: _dice.Range(0, .6f));
        }
        // Dig into the ground and fill it again. The edges follow.
        if (Tick % 90 == 0) _edges.Set(_ground, 9 + (int)(Tick / 90) % 3, 7, Tick / 270 % 2 == 1);
        _world.MoveTo(_lift, new(100, 50 + 16 * (Math.Abs(Tick % 120 - 60) / 60f)));
        _world.Step();
        int part = (int)(Tick / 50 % 6);
        _hero.Step(_world, new(part is 0 or 1 or 4 ? 1 : part == 3 ? -1 : 0, Tick % 45 == 10, Tick % 45 is >= 10 and < 25, Tick % 200 == 150));
        if (Tick == 300)
        {
            // Continue in a copy, which must go on in the same way.
            byte[] saved = _world.Save();
            _world.Step();
            _world.Restore(saved);
        }
        if (_hero.Jumped) _jumps++;
        foreach (var change in _world.TriggerEvents) _inside += change.Entered ? 1 : 0;
        if (_hero.Jumped) _sprite.Play("walk-up", true);
        else if (_hero.Landed > 0) _sprite.Play("walk-right");
        _sprite.Step();
        Add(ref _bodies, _world.Digest());
        Add(ref _bodies, _world.IsInside(_zone, _world.Count - 1) ? 1ul : 0);
        Add(ref _walk, _hero.Feet);
        Add(ref _walk, _hero.Velocity);
        Add(ref _walk, _hero.Grounded ? 1ul : 0);
        Add(ref _frames, (ulong)_sprite.Picture);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _canvas.Begin(640, 360, new(64, 45));
        _canvas.Draw(_art, Tick);
        _canvas.Draw(_assets.Sheet("hero"), _sprite.Picture, _hero.Feet);
        return new() { Canvas = _canvas };
    }

    public override JsonObject State => new()
    {
        ["hero"] = new JsonObject { ["x"] = _hero.Feet.X, ["y"] = _hero.Feet.Y, ["jumps"] = _jumps },
        ["world"] = new JsonObject { ["bodies"] = _world.Count, ["entered"] = _inside },
        ["digests"] = new JsonObject { ["files"] = $"{_files:x16}", ["bodies"] = $"{_bodies:x16}", ["walk"] = $"{_walk:x16}", ["frames"] = $"{_frames:x16}" }
    };
}
