using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The camera and the poses drawn between ticks. It opens on the gorge, waits behind the gun, leans after each shot to
/// watch it land, and comes back as soon as the player reaches for the gun again.
/// </summary>
public sealed partial class ProjectGame
{
    private const int Opening = 210, Watch = 270;
    private static readonly CameraPose Establishing = new(new(-17.5f, 3.6f, 19), new(1.5f, 7.4f, -5), .92f);

    private readonly List<(Vector3 Position, Quaternion Turn)> _poses = [], _posesBefore = [];
    private CameraPose _camera, _cameraBefore;
    private Vector3 _interest;
    private float _glide, _lean, _zoom, _shake, _kick, _rumble;
    private int _watchUntil;
    private bool _skip;

    internal CameraPose Camera(float blend) => CameraPose.Lerp(_cameraBefore, _camera, blend);
    internal float Recoil => _kick;
    /// <summary>The player is at the gun, so the arc and the power gauge are of use.</summary>
    internal bool Aiming => Ready && _lean < .35f && _glide >= 1;

    /// <summary>A body between the last two ticks. A body that jumped, such as spent powder, is drawn where it is.</summary>
    internal (Vector3 Position, Quaternion Turn) PoseOf(int id, float blend)
    {
        var now = _poses[id];
        if (blend >= 1 || id >= _posesBefore.Count) return now;
        var before = _posesBefore[id];
        return Vector3.DistanceSquared(before.Position, now.Position) > 9 ? now
            : (Vector3.Lerp(before.Position, now.Position, blend), Quaternion.Slerp(before.Turn, now.Turn, blend));
    }

    private void ResetView()
    {
        _interest = new(0, 8, 0);
        _glide = _lean = _zoom = _shake = _kick = _rumble = 0;
        _watchUntil = 0;
        _skip = false;
        _poses.Clear();
        ReadPoses();
        _camera = _cameraBefore = Compose();
    }

    private void ReadPoses()
    {
        _posesBefore.Clear();
        _posesBefore.AddRange(_poses);
        _poses.Clear();
        for (int i = 0; i < _gorge.World.Count; i++)
        {
            var body = _gorge.World[i];
            _poses.Add((body.Position, body.Orientation));
        }
    }

    private void TickView(PlayerCommand input)
    {
        ReadPoses();
        bool serving = input.LookX * input.LookX + input.LookY * input.LookY > 1e-5 || input.MoveX != 0
            || (input.Held & (PlayerButtons.Fire | PlayerButtons.Aim | PlayerButtons.Jump)) != 0;
        // The first touch of the controls cuts the opening glide short.
        if (serving) _skip = true;
        _glide = Math.Min(1, _glide + 1f / (_skip ? 30 : Opening));
        if (_shots.Count > 0)
        {
            var shot = _shots[^1];
            if (shot.Fired == Tick)
            {
                (_watchUntil, _kick) = (Tick + Watch, 1);
                _interest = _gorge.World[shot.Id].Position;
            }
            if (shot.Hit == 0 && !shot.Spent) _interest = _gorge.World[shot.Id].Position;
            else if (shot.Hit == Tick) _watchUntil = Tick + Watch;
            // Once it lands, the arches overhead are the thing to watch.
            if (shot.Hit != 0) _interest = Vector3.Lerp(_interest, new(_interest.X * .985f, 6.4f, 0), .035f);
            if (serving && Tick - shot.Fired > 25) _watchUntil = Math.Min(_watchUntil, Tick);
        }
        if (_verdict != Verdict.None)
        {
            _watchUntil = Tick + 1;
            _interest = Vector3.Lerp(_interest, _verdict == Verdict.BellFell ? Viaduct.Tower + new Vector3(0, 2, 4) : new(0, 5, 0), .03f);
        }
        _lean += ((Tick < _watchUntil ? 1 : 0) - _lean) * (Tick < _watchUntil ? .035f : .11f);
        _zoom += (((input.Held & PlayerButtons.Aim) != 0 ? 1 : 0) - _zoom) * .16f;
        _kick *= .88f;
        _shake *= .9f;
        for (int i = _history.Count - 1; i >= 0 && _history[i].Tick == Tick; i--)
            if (_history[i].Kind == Struck.Powder) _shake = .32f;
        // Falling masonry rumbles as long as it keeps moving.
        float falling = 0;
        foreach (var stone in _gorge.Stones) falling += _gorge.World[stone.Id].Sleeping ? 0 : _gorge.World[stone.Id].Velocity.Length();
        _rumble += (Math.Clamp(falling / 170, 0, 1) - _rumble) * .06f;
        _cameraBefore = _camera;
        _camera = Compose();
    }

    private CameraPose Compose()
    {
        var ahead = Aimed;
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var eye = Pivot - ahead * (5.4f + .5f * _kick) + right * 1.5f + new Vector3(0, 1.75f, 0);
        var gun = new CameraPose(eye, eye + ahead * 30 - new Vector3(0, .6f, 0), float.Lerp(.98f, .46f, _zoom));

        var near = Vector3.Lerp(eye, _interest, .46f);
        near = new(near.X + (_interest.X > 0 ? -5 : 5), MathF.Max(near.Y + 1.5f, 5.5f), MathF.Max(near.Z, 14.5f));
        var watch = new CameraPose(near, _interest, .95f);
        float lean = _lean * _lean * (3 - 2 * _lean);
        var pose = CameraPose.Lerp(gun, watch, lean);

        if (_glide < 1)
        {
            float t = _glide;
            pose = CameraPose.Lerp(Establishing, pose, t * t * t * (t * (6 * t - 15) + 10));
        }
        if (_shake > .004f)
        {
            var jolt = new Vector3(MathF.Sin(Tick * 2.9f), MathF.Sin(Tick * 3.7f + 1), 0) * (_shake * .5f);
            pose = pose with { Eye = pose.Eye + jolt, Target = pose.Target - jolt };
        }
        return pose;
    }
}
