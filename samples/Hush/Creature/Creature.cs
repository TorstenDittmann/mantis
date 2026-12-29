using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Turns what the player does into a body: its bones for every tick. It goes on all fours along whatever is under it, and
/// every hand and foot finds the surface by itself, so a corner bends the body instead of cutting it. Only the picture
/// uses this. The rules know a ball at the shoulders and one at the hips.
/// </summary>
internal sealed class Creature
{
    public const float Scale = 1.1f;
    private Beast _now, _from;
    private bool _drawn;
    private object? _source;
    private float _fade = 1, _fadeFor = 9, _phase, _spin, _seconds, _tilt, _tiltTo, _alert, _lookYaw, _lookPitch, _speed, _jaw;
    private Quaternion _turn = Quaternion.Identity;
    private readonly Vector3[] _shift = new Vector3[4];
    private readonly Quaternion[] _lean = [Quaternion.Identity, Quaternion.Identity, Quaternion.Identity, Quaternion.Identity];
    private int _mark, _landed;

    public Bone[] Bones { get; } = [.. Frame.Strigoi.Bind];
    public Bone[] Before { get; } = [.. Frame.Strigoi.Bind];
    public (Vector3 At, Quaternion Turn) Place { get; private set; } = (default, Quaternion.Identity);
    public (Vector3 At, Quaternion Turn) PlaceBefore { get; private set; } = (default, Quaternion.Identity);
    /// <summary>Between its teeth, where it carries what it took.</summary>
    public Vector3 Mouth { get; private set; }

    public void Tick(ProjectGame game)
    {
        var you = game.You;
        Bones.CopyTo(Before.AsSpan());
        PlaceBefore = Place;
        _seconds += 1 / 60f;
        bool jumps = !_drawn || Vector3.Distance(you.Ground, Place.At) > 1.5f;

        // The spine points from the hips to the shoulders. When the claws are straight behind it, the back keeps its side.
        var spine = you.Spine;
        var carried = Vector3.Transform(Vector3.UnitY, _turn);
        var old = Vector3.Transform(Vector3.UnitZ, _turn);
        if (Vector3.Dot(old, spine) > -.98f) carried = Vector3.Transform(carried, Turn.Arc(old, spine));
        var flat = you.Up - spine * Vector3.Dot(you.Up, spine);
        var up = flat.Length() < .35f && !jumps ? carried : Vector3.Normalize(flat);
        var goal = Turn.FrameZY(spine, up);
        var side = Vector3.Transform(Vector3.UnitX, _turn);
        float turned = Asin(Math.Clamp(Vector3.Dot(side, spine), -1, 1)) * 60;
        _turn = jumps ? goal : Quaternion.Normalize(Quaternion.Slerp(_turn, goal, game.Deed == Deed.None ? .34f : .5f));
        _spin = jumps ? 0 : Turn.Damp(_spin, Math.Clamp(turned * .35f, -4, 4), .05f, 1 / 60f);
        _speed = jumps ? 0 : Turn.Damp(_speed, you.Flies ? 0 : you.Speed / Scale, .04f, 1 / 60f);
        Place = (you.Ground, _turn);
        if (jumps) PlaceBefore = Place;

        bool clings = you.Up.Y < .5f;
        float pace = _speed + Abs(_spin) * .25f;
        _phase = (_phase + Max(pace, .25f * Turn.Smooth(.05f, .4f, pace)) / Gait.Stride(pace) / 60) % 1;
        Look(game);
        if (you.Landed > 0) _landed = game.Tick;

        var going = _speed > .05f && you.Speed > .05f ? Vector3.Transform(Vector3.Normalize(you.Velocity), Quaternion.Conjugate(_turn)) with { Y = 0 } * _speed : new Vector3(0, 0, _speed);
        Beast want;
        object source;
        float fade = 8;
        (want, source) = (Gait.Fours(_phase, going, _spin, _seconds, clings), this);
        int t = game.DeedTicks;
        switch (game.Deed)
        {
            case Deed.Pounce: (want, source, fade) = (Reach(Math.Clamp(t / 8f, 0, 1)), typeof(Deed), 5); break;
            case Deed.Haul: (want, source, fade) = (Grab(game, t < 15 ? .95f : t is > 48 and < 70 ? 1.05f - .5f * Exp(-Abs(t - 58) * .3f) : .4f), game.Deed, 7); break;
            case Deed.Bite: (want, source, fade) = (Grab(game, .35f + .6f * Abs(Sin(t * .2f))), game.Deed, 6); break;
            default: if (you.Flies) (want, source, fade) = (Reach(Math.Clamp(you.Flight / 14f, 0, 1)), typeof(Gait), 6); break;
        }
        if (_drawn && !Equals(source, _source)) (_from, _fade, _fadeFor) = (_now, 0, fade);
        (_source, _drawn) = (source, true);
        _fade = Min(1, _fade + 1 / _fadeFor);
        if (ReferenceEquals(source, this))
        {
            Cling(game, ref want, jumps);
            // It gives in its joints where it lands.
            float squat = game.Tick - _landed is >= 0 and < 26 and var k ? Sin(PI * Min(1, k / 8f) * .5f) * Exp(-k * .13f) : 0;
            want.Hips.Y -= .16f * squat;
            want.Head += new Vector3(_lookYaw, _lookPitch, _tilt);
            _jaw = Turn.Damp(_jaw, game.Tick - game.HurtAt < 40 ? .95f : game.Carried != null || game.Held != null ? .5f : 0, .05f, 1 / 60f);
            want.Jaw = Max(want.Jaw, _jaw);
            // Light on its skin: it turns its face away and folds up.
            float hurt = Math.Clamp(game.Beam * 1.4f, 0, 1);
            if (hurt > .05f) want = want with { Hips = want.Hips - new Vector3(0, .1f * hurt, 0), Head = want.Head + new Vector3(.5f * Sin(_seconds * 31), .5f, .3f * Sin(_seconds * 23)) * (.5f * hurt), Chest = want.Chest + new Vector3(.08f * Sin(_seconds * 27), .12f, 0) * hurt };
        }
        else for (int i = 0; i < 4; i++) (_shift[i], _lean[i]) = (_shift[i] * .8f, Quaternion.Slerp(_lean[i], Quaternion.Identity, .2f));
        if (_fade < 1 && !jumps) want = Beast.Lerp(_from, want, Turn.Smooth(_fade));
        _now = want;
        want.Solve(Frame.Strigoi, Bones);
        if (jumps) Bones.CopyTo(Before.AsSpan());
        var m = At(1);
        var head = World(Rig.Head);
        Mouth = Vector3.Transform(Vector3.Transform(new Vector3(0, .03f, .17f), head.Turn) + head.At, m);
        _mark++;
    }

    private (Vector3 At, Quaternion Turn) World(int bone)
    {
        var b = Bones[bone];
        if (b.Parent < 0) return (b.Translation, b.Rotation);
        var (at, turn) = World(b.Parent);
        return (at + Vector3.Transform(b.Translation, turn), turn * b.Rotation);
    }

    /// <summary>Put every palm and sole on whatever surface is closest to where the step wants it.</summary>
    private void Cling(ProjectGame game, ref Beast body, bool jumps)
    {
        var (at, turn) = Place;
        var up = Vector3.Transform(Vector3.UnitY, turn);
        var back = Quaternion.Conjugate(turn);
        Vector3 Find(int i, Vector3 local, out Quaternion lean)
        {
            var on = at + Vector3.Transform(local with { Y = 0 } * Scale, turn);
            var from = on + up * .34f;
            float d = game.Near(from, out var n);
            var foot = d < 1.1f ? from - n * d : on;
            var shift = foot - on;
            if (shift.Length() > .6f) shift *= .6f / shift.Length();
            _shift[i] = jumps ? shift : Turn.Damp(_shift[i], shift, .022f, 1 / 60f);
            var want = Vector3.Dot(up, n) > -.7f ? Turn.Arc(up, n) : Quaternion.Identity;
            _lean[i] = jumps ? want : Quaternion.Normalize(Quaternion.Slerp(_lean[i], want, .35f));
            // Into the frame of the body.
            lean = Quaternion.Normalize(back * _lean[i] * turn);
            return Vector3.Transform(_shift[i], back) / Scale + local with { Y = 0 } + Vector3.Transform(new Vector3(0, local.Y, 0), lean);
        }
        body.PalmL = Find(0, body.PalmL, out var a);
        body.PalmR = Find(1, body.PalmR, out var b);
        (body.HandL, body.HandR) = (Quaternion.Normalize(a * body.HandL), Quaternion.Normalize(b * body.HandR));
        body.SoleL = body.SoleL with { At = Find(2, body.SoleL.At, out _) };
        body.SoleR = body.SoleR with { At = Find(3, body.SoleR.At, out _) };
        // Where the hands stand higher or lower than the feet, the chest follows.
        float rise = ((body.PalmL.Y + body.PalmR.Y) - (body.SoleL.At.Y + body.SoleR.At.Y)) / 2;
        body.Chest += new Vector3(0, Math.Clamp(-.55f * rise, -.4f, .4f), 0);
        body.Hips.Y += Math.Clamp((body.SoleL.At.Y + body.SoleR.At.Y) * .3f, -.12f, .12f);
    }

    /// <summary>In the air: arms wide in front, legs behind.</summary>
    private static Beast Reach(float t) => Gait.Falling(1 - t) with
    {
        PalmL = new(float.Lerp(.36f, .46f, t), float.Lerp(.35f, .74f, t), float.Lerp(.5f, .86f, t)), PalmR = new(-float.Lerp(.36f, .46f, t), float.Lerp(.35f, .70f, t), float.Lerp(.5f, .84f, t)),
        SoleL = new(new(.2f, .22f, float.Lerp(-.4f, -.82f, t)), .2f, 1.1f), SoleR = new(new(-.2f, .30f, float.Lerp(-.4f, -.72f, t)), -.2f, 1.1f), Chest = new(0, float.Lerp(1.1f, 1.22f, t), 0), Head = new(0, .1f, 0), Jaw = .8f * t
    };

    /// <summary>Both hands on the shoulders of a man, wherever he is.</summary>
    private Beast Grab(ProjectGame game, float jaw)
    {
        var body = Gait.Falling(0) with { Jaw = jaw, Chest = new(0, 1.05f, 0), Head = new(.1f, .5f, .12f), GripL = .5f, GripR = .5f, SoleL = new(new(.27f, .02f, -.46f), .4f, .6f), SoleR = new(new(-.27f, .02f, -.40f), -.4f, .6f) };
        if (game.Victim is not { } man) return body;
        // Catch with open palms, then close one hand just ahead of the other.
        float squeeze = .045f * Sin(_seconds * 5);
        body.GripL = float.Lerp(.08f, .72f + squeeze, Turn.Smooth(2, 11, game.DeedTicks));
        body.GripR = float.Lerp(.08f, .72f - squeeze, Turn.Smooth(4, 13, game.DeedTicks));
        var (at, turn) = Place;
        var back = Quaternion.Conjugate(turn);
        var middle = game.Deed == Deed.Haul ? man.Feet + new Vector3(0, 1.42f, 0) : game.You.At - new Vector3(0, .34f, 0) + Exact.Scale(game.You.Ahead, .16f);
        var across = Vector3.Transform(Vector3.UnitX, turn) * .2f;
        Vector3 Local(Vector3 p)
        {
            p = Vector3.Transform(p - at, back) / Scale;
            // An arm is only so long.
            var shoulder = new Vector3(0, .62f, .42f);
            var way = p - shoulder;
            return way.Length() > .72f ? shoulder + way * (.72f / way.Length()) : p;
        }
        body.PalmL = Local(middle + across);
        body.PalmR = Local(middle - across);
        var down = Vector3.Normalize(body.PalmL + body.PalmR - new Vector3(0, 1.24f, .84f));
        body.HandL = Beast.Hand(Vector3.Normalize(down + new Vector3(-.35f, 0, .1f)), new(-1, -.2f, 0), true);
        body.HandR = Beast.Hand(Vector3.Normalize(down + new Vector3(.35f, 0, .1f)), new(1, -.2f, 0), false);
        return body;
    }

    // It listens like a bird: the head stays still, then jumps to a new angle.
    private void Look(ProjectGame game)
    {
        // It looks where the player looks, or at the man it could take.
        var way = game.Prey is { } man ? Vector3.Normalize(man.Chest + new Vector3(0, .3f, 0) - game.You.At) : game.Camera.Way;
        var to = Vector3.Transform(way, Quaternion.Conjugate(_turn));
        float yaw = to.Z < -.5f && Abs(to.X) < .5f ? 0 : Math.Clamp(Atan2(to.X, Max(.05f, to.Z)), -1.15f, 1.15f), pitch = Math.Clamp(-Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z)), -.95f, .8f);
        _lookYaw = Turn.Damp(_lookYaw, yaw, .07f, 1 / 60f);
        _lookPitch = Turn.Damp(_lookPitch, pitch, .07f, 1 / 60f);
        if (--_alert <= 0)
        {
            uint h = (uint)(_mark + 7919) * 2654435761u;
            h = (h ^ h >> 15) * 2246822519u;
            h ^= h >> 13;
            _alert = 35 + h % 70;
            _tiltTo = ((h >> 8) % 100 / 50f - 1) * .42f;
        }
        _tilt = Turn.Damp(_tilt, _tiltTo, .035f, 1 / 60f);
    }

    public Matrix4x4 At(float blend) => Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(Quaternion.Slerp(PlaceBefore.Turn, Place.Turn, blend))) * Matrix4x4.CreateTranslation(Vector3.Lerp(PlaceBefore.At, Place.At, blend));
}
