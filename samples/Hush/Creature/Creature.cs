using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Turns what the <see cref="Hunter"/> does into a body: its bones for every tick. It stands bent on two legs to listen,
/// and it goes on all fours, also along a ceiling.
/// </summary>
internal sealed class Creature
{
    public const float Scale = 1.1f;
    private Beast _now, _from;
    private bool _drawn;
    private object? _source;
    private float _fade = 1, _fadeFor = 9, _phase, _spin, _upright, _seconds, _tilt, _tiltTo, _alert, _lookYaw, _lookPitch, _yaw, _speed;
    private Quaternion _turn = Quaternion.Identity;
    private int _mark;

    public Bone[] Bones { get; } = [.. Frame.Strigoi.Bind];
    public Bone[] Before { get; } = [.. Frame.Strigoi.Bind];
    public (Vector3 At, Quaternion Turn) Place { get; private set; } = (default, Quaternion.Identity);
    public (Vector3 At, Quaternion Turn) PlaceBefore { get; private set; } = (default, Quaternion.Identity);

    public void Tick(Hunter hunter, ProjectGame game)
    {
        Bones.CopyTo(Before.AsSpan());
        PlaceBefore = Place;
        _seconds += 1 / 60f;
        // On stairs it follows the slope.
        var moved = hunter.Feet - hunter.Before;
        float flat = Sqrt(moved.X * moved.X + moved.Z * moved.Z);
        var ahead = hunter.Ahead;
        if (flat > .004f && hunter.Up.Y > .9f) ahead.Y = Math.Clamp(moved.Y / flat, -.8f, .8f) * (hunter.Speed > .3f ? 1 : 0);
        var goal = Turn.FrameZY(ahead, hunter.Up);
        bool jumps = Vector3.Distance(hunter.Feet, Place.At) > 1.5f;
        _turn = jumps ? goal : Quaternion.Normalize(Quaternion.Slerp(_turn, goal, hunter.Mood is Mood.Climb or Mood.Drop ? 1 : .22f));
        float yaw = Atan2(hunter.Ahead.X, hunter.Ahead.Z), turned = Turn.Wrap(yaw - _yaw) * 60;
        _yaw = yaw;
        _spin = jumps ? 0 : Turn.Damp(_spin, turned, .06f, 1 / 60f);
        _speed = Turn.Damp(_speed, hunter.Speed / Scale, .05f, 1 / 60f);
        Place = (hunter.Feet, _turn);
        if (jumps) PlaceBefore = Place;

        bool clings = hunter.Up.Y < 0;
        bool stands = !clings && hunter.Speed < .3f && hunter.Mood is Mood.Roam or Mood.Search or Mood.Seek && !clings && hunter.Speed < .3f;
        _upright = Turn.Damp(_upright, stands ? 1 : 0, stands ? .16f : .07f, 1 / 60f);
        float pace = _speed + Abs(_spin) * .25f;
        _phase = (_phase + Max(pace, .25f * Turn.Smooth(.05f, .4f, pace)) / Gait.Stride(pace) / 60) % 1;
        Look(hunter, game);

        int t = hunter.Ticks;
        Sole left = new(new(.17f, 0, .10f), .24f, .08f), right = new(new(-.17f, 0, -.14f), -.38f, .2f);
        Beast want;
        object source;
        float fade = 9;
        void Show(Take take, float at, float quick = 6) => (want, source, fade) = (take.At(at, left, right), take, quick);
        (want, source) = (Gait.Fours(_phase, new(0, 0, _speed), _spin, _seconds, clings), this);
        if (_upright > .002f) want = Beast.Lerp(want, Gait.Standing(left, right, _seconds, default), Turn.Smooth(_upright));
        switch (hunter.Mood)
        {
            case Mood.Climb or Mood.Drop: (want, source) = (Gait.Falling(Math.Clamp(t / 24f, 0, 1)), typeof(Gait)); break;
            case Mood.Alert: Show(Moves.Shriek, t); break;
            case Mood.Seize: Show(Moves.Seize, t, 4); break;
            case Mood.Kill: Show(Moves.Bite, t); break;
            case Mood.Reel: Show(Moves.Reel, t, 3); break;
            case Mood.Pinned: Show(Moves.Writhe, t % 95); break;
            case Mood.Batter: Show(Moves.Blow, t % 68); break;
            case Mood.Flee when t < 60: Show(Moves.Burn, t, 4); break;
        }
        if (_drawn && !ReferenceEquals(source, _source)) (_from, _fade, _fadeFor) = (_now, 0, fade);
        (_source, _drawn) = (source, true);
        _fade = Min(1, _fade + 1 / _fadeFor);
        if (_fade < 1 && !jumps) want = Beast.Lerp(_from, want, Turn.Smooth(_fade));
        if (ReferenceEquals(source, this)) want.Head += new Vector3(_lookYaw, _lookPitch, _tilt);
        _now = want;
        want.Solve(Frame.Strigoi, Bones);
        if (jumps) Bones.CopyTo(Before.AsSpan());
        _mark++;
    }

    // It listens like a bird: the head stays still, then jumps to a new angle.
    private void Look(Hunter hunter, ProjectGame game)
    {
        float yaw = 0, pitch = 0;
        if (hunter.Knows || hunter.Doubt > .3f)
        {
            var to = Vector3.Transform(game.Eye - hunter.Head, Quaternion.Conjugate(_turn));
            yaw = to.Z < 0 && Abs(to.X) < -to.Z * .3f ? 0 : Math.Clamp(Atan2(to.X, to.Z), -1.2f, 1.2f);
            pitch = Math.Clamp(-Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z)), -1.1f, .7f);
        }
        _lookYaw = Turn.Damp(_lookYaw, yaw, .06f, 1 / 60f);
        _lookPitch = Turn.Damp(_lookPitch, pitch, .06f, 1 / 60f);
        if (--_alert <= 0)
        {
            uint h = (uint)(_mark + 7919) * 2654435761u;
            h = (h ^ h >> 15) * 2246822519u;
            h ^= h >> 13;
            _alert = 35 + h % 70;
            _tiltTo = ((h >> 8) % 100 / 50f - 1) * .5f;
        }
        _tilt = Turn.Damp(_tilt, _tiltTo, .035f, 1 / 60f);
    }

    public Matrix4x4 At(float blend) => Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(Quaternion.Slerp(PlaceBefore.Turn, Place.Turn, blend))) * Matrix4x4.CreateTranslation(Vector3.Lerp(PlaceBefore.At, Place.At, blend));
}
