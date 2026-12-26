using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Every tick draws random numbers, noise, easing, springs, slowed clocks and a shaken camera, and digests their bits.
public sealed class ProjectGame : Game
{
    public override string Title => "Game feel";
    public override Replay<GameInput> Replay { get; } = new([new(240, GameInput.None)]);
    public override bool IsComplete => Tick == 240;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

    private readonly GameClock _world = new();
    private readonly CameraShake _shake = new();
    private readonly TimelinePlayer _player = new();
    private static readonly Timeline Story = new(90, [new(30, "a"), new(60, "b") { Cosmetic = true }]);
    private static readonly TimelineShots Shots = new(TimelineShot.Move(0, new(0, new(new(0, 1, 5), new(0, 1, 0), 1), CameraEase.OutBack), new(60, new(new(4, 2, 0), new(0, 1, 0), .8f))));
    private GameClock _part = null!;
    private TickTimer _pulse;
    private SeededRandom _dice = null!;
    private Vector3 _hand, _speed;
    private ulong _random, _noise, _ease, _spring, _clock, _camera;

    protected override void OnReset()
    {
        _world.Reset();
        _part = new(_world);
        _pulse = new(2, 7);
        _dice = new(Seed, 3);
        _shake.Clear();
        _player.Play(Story);
        (_hand, _speed) = (default, default);
        _random = _noise = _ease = _spring = _clock = _camera = 14695981039346656037;
    }

    private static void Add(ref ulong digest, ulong bits)
    {
        for (int i = 0; i < 64; i += 8) digest = (digest ^ (bits >> i & 255)) * 1099511628211;
    }
    private static void Add(ref ulong digest, float value) => Add(ref digest, BitConverter.SingleToUInt32Bits(value));
    private static void Add(ref ulong digest, Vector3 v) { Add(ref digest, v.X); Add(ref digest, v.Y); Add(ref digest, v.Z); }

    protected override void OnTick(GameInput input)
    {
        if (Tick == 20) _world.SlowMotion(.3f, 40);
        if (Tick % 37 == 0)
        {
            _part.HitStop(5, .05f);
            _shake.Add(Tick % 2 == 0 ? Shake.Hit : Shake.Blast, .8f, _dice.Direction() * .05f);
        }
        _world.Advance();
        _part.Advance();
        Add(ref _clock, (ulong)_pulse.Advance(_part.Ticks));
        Add(ref _clock, (ulong)_pulse.Remaining);
        for (int i = 0; i < 16; i++)
        {
            Add(ref _random, _dice.NextBits());
            Add(ref _random, (ulong)_dice.Next(-7, 1000));
            Add(ref _random, _dice.Range(-3, 8));
            Add(ref _random, _dice.Direction());
            Add(ref _random, new Vector3(_dice.InCircle(), 0));
            var p = _dice.InSphere() * 300;
            uint seed = (uint)i;
            var flat = new Vector2(p.X, p.Z);
            Add(ref _noise, SeededNoise.Value(p.X, seed));
            Add(ref _noise, SeededNoise.Value(flat, seed, 7));
            Add(ref _noise, SeededNoise.Value(p, seed));
            Add(ref _noise, SeededNoise.Gradient(p.X, seed));
            Add(ref _noise, SeededNoise.Gradient(flat, seed));
            Add(ref _noise, SeededNoise.Gradient(p, seed, 9));
            Add(ref _noise, SeededNoise.Fractal(flat, 5, seed));
            Add(ref _noise, SeededNoise.Fractal(p, 3, seed));
            foreach (var cell in new[] { SeededNoise.Cells(flat, seed), SeededNoise.Cells(p, seed, .8f, 5) }) Add(ref _noise, new Vector3(cell.Nearest, cell.Second, cell.Id));
        }
        for (var ease = CameraEase.Linear; ease <= CameraEase.InOutBounce; ease++)
        {
            var curve = TimelineCurve.Of(new TimelineKey<Vector3>(0, default, ease), new(240, Vector3.One));
            Add(ref _ease, curve.At(Tick));
        }
        new Spring(4, .3f).Step(ref _hand, ref _speed, _dice.InSphere(), _part.Seconds);
        Add(ref _spring, _hand);
        foreach (var clock in new[] { _world, _part })
        {
            Add(ref _clock, (ulong)BitConverter.DoubleToInt64Bits(clock.Time));
            Add(ref _clock, clock.Rate);
            Add(ref _clock, clock.Blend(.4f));
            Add(ref _clock, (ulong)clock.Ticks);
        }
        _player.Advance(_world);
        foreach (var cue in _player.Cues) Emit(new(cue.Name, "story"));
        _shake.Tick();
        var pose = _shake.Apply(Shots.At(_player.At(.3f), default), .3f, .7f);
        Add(ref _camera, pose.Eye);
        Add(ref _camera, pose.Target);
        Add(ref _camera, pose.Roll);
    }

    public override JsonObject State => new()
    {
        ["digests"] = new JsonObject
        {
            ["random"] = $"{_random:x16}", ["noise"] = $"{_noise:x16}", ["ease"] = $"{_ease:x16}",
            ["spring"] = $"{_spring:x16}", ["clock"] = $"{_clock:x16}", ["camera"] = $"{_camera:x16}"
        }
    };
}
