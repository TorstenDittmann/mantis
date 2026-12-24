using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The camera, the trail of the blade and the poses drawn between ticks. None of it changes the simulation.</summary>
public sealed partial class ProjectGame
{
    private const int FruitLife = 330, SinkTicks = 40;
    private static readonly Shake Chop = Shake.Hit with { Seconds = .3f }, Crash = Shake.Tremor with { Seconds = .7f };

    private readonly Dictionary<int, (Vector3 Position, Quaternion Turn)> _poses = [], _posesBefore = [];
    private readonly CameraShake _shake = new();
    private readonly List<(Vector2 Aim, int Tick)> _trail = [];
    private Vector2 _aimBefore;
    private float _walk, _walkBefore, _rumble;

    internal IReadOnlyList<(Vector2 Aim, int Tick)> Trail => _trail;
    internal Vector2 AimAt(float blend) => Vector2.Lerp(_aimBefore, _aim, blend);

    private void ResetView()
    {
        _poses.Clear();
        _posesBefore.Clear();
        _shake.Clear();
        _trail.Clear();
        _aimBefore = default;
        _walk = _walkBefore = 1;
        _rumble = 0;
        ReadPoses();
    }

    private void Struck(bool stone, Vector3 way) =>
        _shake.Add(Chop, stone ? .8f : .35f, push: Vector3.Normalize(way + new Vector3(0, 1e-5f, 0)) * (stone ? .03f : .012f));

    private void ReadPoses()
    {
        _posesBefore.Clear();
        foreach (var (id, pose) in _poses) _posesBefore[id] = pose;
        _poses.Clear();
        foreach (var piece in _solids.Pieces)
        {
            var body = _world[piece.Body];
            _poses[piece.Id] = (body.Position, body.Orientation);
        }
    }

    private void TickView()
    {
        // In slow motion the world stands still for some ticks, and its two poses stay the same.
        if (_clock.Ticks > 0) ReadPoses();
        _aimBefore = _trail.Count > 0 ? _trail[^1].Aim : _aim;
        if (_swinging) _trail.Add((_aim, Tick));
        else if (_trail.Count > 0) _aimBefore = _aim;
        _trail.RemoveAll(p => Tick - p.Tick > 9);
        _walkBefore = _phase == Phase.Walk && _steps <= 1 ? 0 : _walk;
        _walk = _phase == Phase.Walk ? Math.Min(1, _steps / (float)WalkTicks) : 1;
        _shake.Tick();
        // Falling stone rumbles as long as it moves.
        float falling = 0;
        foreach (var piece in _solids.Pieces)
            if (piece.Source < Yard.Stones.Length && _world[piece.Body] is { Sleeping: false, Motion: RigidMotion.Dynamic } body) falling += body.Velocity.Length() * piece.Volume;
        _rumble += (Math.Clamp(falling / 6, 0, 1) - _rumble) * .08f;
        foreach (var slash in _slashes)
            if (slash.Tick == Tick && slash.Broke) _shake.AddAt(Crash, slash.Point, Here.Eye, 20);
    }

    internal CameraPose Camera(float blend)
    {
        const float open = 2 * .4061f; // Twice the angle whose tangent is Course.View.
        var to = new CameraPose(Here.Eye, Here.Target, open);
        float t = float.Lerp(_walkBefore, _walk, blend);
        if (t < 1 && _course > 0)
        {
            var from = Yard.Courses[_course - 1];
            float e = t * t * t * (t * (6 * t - 15) + 10);
            // Between the pillars of the last place, a little bob for the steps.
            to = CameraPose.Lerp(new(from.Eye, from.Target, open), to, e);
            to = to with { Eye = to.Eye + new Vector3(0, .05f * MathF.Sin(t * 30) * MathF.Sin(MathF.PI * t) + 1.4f * MathF.Sin(MathF.PI * e), 0) };
        }
        return _shake.Apply(to, blend);
    }

    /// <summary>A piece between two ticks of the world. Old slices of fruit sink into the ground.</summary>
    internal (Vector3 Position, Quaternion Turn) PoseOf(BreakablePiece piece, float blend)
    {
        blend = _clock.Blend(blend);
        var now = _poses.TryGetValue(piece.Id, out var known) ? known : (Position: _world[piece.Body].Position, Turn: _world[piece.Body].Orientation);
        var before = _posesBefore.TryGetValue(piece.Id, out var older) ? older : now;
        var position = Vector3.Lerp(before.Position, now.Position, blend);
        int sunk = piece.Source < Yard.Stones.Length ? 0 : _ages.GetValueOrDefault(piece.Id) - FruitLife;
        if (sunk > 0) position.Y -= .6f * (sunk + blend) / SinkTicks;
        return (position, Quaternion.Slerp(before.Turn, now.Turn, blend));
    }
}
