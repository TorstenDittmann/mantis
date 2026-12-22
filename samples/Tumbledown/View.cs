using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The camera and the poses drawn between ticks. It shows a new level from its best side, waits behind the gun, follows
/// each shot to where the level is best watched, and comes back as soon as the player reaches for the gun again.
/// </summary>
public sealed partial class ProjectGame
{
    private const int Opening = 100, Watch = 260;

    private readonly List<(Vector3 Position, Quaternion Turn)> _poses = [], _posesBefore = [];
    private CameraPose _camera, _cameraBefore;
    private Vector3 _interest;
    private Vector3 _stand;
    private float _glide, _lean, _zoom, _shake, _kick, _rumble;
    private int _watchUntil;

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

    /// <summary>A retry puts the player straight back at the gun. A new level is shown first.</summary>
    private void ResetView(bool retry)
    {
        _interest = _level.Focus;
        _stand = _level.Stand ?? _level.Eye;
        _glide = retry ? 1 : 0;
        _lean = _zoom = _shake = _kick = _rumble = 0;
        _watchUntil = 0;
        _poses.Clear();
        ReadPoses();
        _camera = _cameraBefore = Compose();
    }

    private void ReadPoses()
    {
        _posesBefore.Clear();
        _posesBefore.AddRange(_poses);
        _poses.Clear();
        var world = _level.World;
        for (int i = 0; i < world.Count; i++) _poses.Add(world.Contains(i) ? (world[i].Position, world[i].Orientation) : (Level.Pad, Quaternion.Identity));
    }

    private void TickView(PlayerCommand input)
    {
        ReadPoses();
        bool serving = input.LookX * input.LookX + input.LookY * input.LookY > 1e-5 || input.MoveX != 0
            || (input.Held & (PlayerButtons.Fire | PlayerButtons.Aim | PlayerButtons.Jump)) != 0;
        // Any touch of the controls cuts the opening short.
        _glide = Math.Min(1, _glide + (serving && Age > 10 ? .06f : 1f / Opening));
        if (_shots.Count > 0)
        {
            var shot = _shots[^1];
            if (shot.Fired == Tick)
            {
                (_watchUntil, _kick) = (Tick + Watch, 1);
                _interest = Muzzle;
            }
            if (shot.Hit == 0 && !shot.Spent) _interest = _level.World[shot.Id].Position;
            else if (shot.Hit == Tick) _watchUntil = Tick + Watch;
            // Once it lands, whatever still flies a red banner is the thing to watch.
            if (shot.Hit != 0) _interest = Vector3.Lerp(_interest, Attention(), .04f);
            if (serving && Tick - shot.Fired > 25 && !_cleared) _watchUntil = Math.Min(_watchUntil, Tick);
        }
        if (_verdict != Verdict.None || _cleared) _watchUntil = Tick + 1;
        _lean += ((Tick < _watchUntil ? 1 : 0) - _lean) * (Tick < _watchUntil ? .03f : .13f);
        _zoom += (((input.Held & PlayerButtons.Aim) != 0 ? 1 : 0) - _zoom) * .16f;
        _kick *= .88f;
        _shake *= .9f;
        for (int i = _history.Count - 1; i >= 0 && _history[i].Tick == Tick; i--)
            if (_history[i].Kind == Struck.Powder) _shake = .32f;
        // Falling masonry rumbles as long as it keeps moving.
        float falling = 0;
        foreach (var piece in _level.Pieces)
            if (piece.Loose && _level.World.Contains(piece.Id) && _level.World[piece.Id] is { Sleeping: false } body) falling += body.Velocity.Length();
        _rumble += (Math.Clamp(falling / 170, 0, 1) - _rumble) * .06f;
        _cameraBefore = _camera;
        _camera = Compose();
    }

    /// <summary>The middle of the banners that matter now: fallen blue ones, else the red ones, else the level's focus.</summary>
    private Vector3 Attention()
    {
        var sum = Vector3.Zero;
        int count = 0;
        var wanted = _verdict == Verdict.BlueFell ? Banner.Blue : Banner.Red;
        foreach (var piece in _level.Pieces)
            if (piece.Banner == wanted)
            {
                sum += _level.World[piece.Id].Position;
                count++;
            }
        return count == 0 ? _level.Focus : Vector3.Lerp(_level.Focus, sum / count, .6f);
    }

    private CameraPose Compose()
    {
        var ahead = Aimed;
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var eye = Pivot - ahead * (5.4f + .5f * _kick) + right * 1.5f + new Vector3(0, 1.75f, 0);
        var gun = new CameraPose(eye, eye + ahead * 30 - new Vector3(0, .6f, 0), float.Lerp(.98f, .46f, _zoom));
        float lean = _lean * _lean * (3 - 2 * _lean);
        var pose = CameraPose.Lerp(gun, new(_stand, _interest, .9f), lean);
        if (_glide < 1)
        {
            float t = _glide, e = t * t * t * (t * (6 * t - 15) + 10);
            pose = CameraPose.Lerp(new(_level.Eye, _level.Focus, .9f), pose, e);
            // From behind the works the way back to the gun goes over them, not through.
            if (_level.Eye.Z < 0) pose = pose with { Eye = pose.Eye + new Vector3(0, 48 * e * (1 - e), 0) };
        }
        if (_shake > .004f)
        {
            var jolt = new Vector3(MathF.Sin(Tick * 2.9f), MathF.Sin(Tick * 3.7f + 1), 0) * (_shake * .5f);
            pose = pose with { Eye = pose.Eye + jolt, Target = pose.Target - jolt };
        }
        return pose;
    }
}
