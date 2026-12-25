using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The player's own coat, legs and boots below his eyes, and the shadow of all of him. It follows the rules and never changes them.</summary>
internal sealed class Trunk
{
    private Body? _body; private string? _who; private float _yaw, _wasYaw, _bow, _wasBow; private bool _turns; private Vector3 _at, _wasAt; private bool _shown, _seen;

    public void Tick(World world)
    {
        var hero = world.Hero; string who = Voices.Self(world); _shown = world.Role.Stands && who != "elder" && !hero.Slides; if (_who != who) (_who, _body) = (who, null); float look = (float)hero.Yaw;
        if (world.Cut) _yaw = look; (_wasYaw, _wasAt, _wasBow) = (_yaw, _at, _bow);
        // The legs go where he goes. Standing, the head turns first and the feet follow when it is too far.
        var (s, c) = MathF.SinCos(look); float side = hero.Pace.X * c + hero.Pace.Y * s, ahead = hero.Pace.X * s - hero.Pace.Y * c, speed = MathF.Sqrt(side * side + ahead * ahead); float goal = look; if (speed > .3f) goal += Math.Clamp(MathF.Atan2(ahead < 0 ? -side : side, MathF.Abs(ahead)), -.75f, .75f);
        float far = (float)Math.IEEERemainder(goal - _yaw, Math.Tau); _turns = speed > .3f || (_turns ? MathF.Abs(far) > .06f : MathF.Abs(far) > .75f); if (_turns) _yaw += far * .12f; else if (MathF.Abs(far) > 1.1f) _yaw += far - MathF.Sign(far) * 1.1f;
        // He sees through his own eyes, so the body stands a little behind them. It bows when he looks at his boots.
        _bow = Math.Clamp(((float)-hero.Pitch - .2f) * 1.8f, 0, 1); var (n, m) = MathF.SinCos(_yaw); _at = new Vector3(hero.Eye.X, hero.Feet.Y, hero.Eye.Z) - new Vector3(n, 0, -m) * (.16f + .22f * _bow); if (world.Cut) (_wasYaw, _wasAt, _wasBow) = (_yaw, _at, _bow);
        if (!_shown) return; _seen = hero.Stoop < .02f && hero.Posture is (Posture.Stand or Posture.Crouch); string? act = hero.Posture switch { Posture.Crawl or Posture.Squeeze => "crawl", Posture.Crouch when speed < .3f => "crouch", _ => null };
        // The first time it takes long, so it waits until somebody draws him. The rules do not need it.
        _act = act; if (_body != null) Pose(world);
    }
    private string? _act;
    private void Pose(World world)
    {
        var hero = world.Hero; var (s, c) = MathF.SinCos((float)hero.Yaw); _body!.March = hero.Feel.Stride; var wind = hero.Feel.Wind; _body.Tick(new(_at, _yaw, hero.Grounded ? hero.Speed : 0, _act, 0, null, new(wind.X * c + wind.Y * s, 0, wind.X * s - wind.Y * c), 1, 0, null, 0, 0, null, 0, .22f * Math.Clamp((-world.Air.Cold - 6) / 14, 0, 1) * (1 - (world.Level.Room(hero.Feet)?.Shelter ?? 0)), false));
    }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_shown || _who == null || Studio.Grey) return; if (_body == null) { _body = new(_who); Pose(world); Pose(world); } float yaw = _wasYaw + (float)Math.IEEERemainder(_yaw - _wasYaw, Math.Tau) * sight.Blend;
        _body.DrawOwn(scene, _body.Place(Vector3.Lerp(_wasAt, _at, sight.Blend), yaw), sight.Blend, _seen && sight.Forward.Y < -.33f);
    }

    // MAD_STAGE=show:trunk, a step of the walk
    [ModuleInitializer]
    internal static void Turntable()
    {
        Body? man = null; int at = -1; Show.Add("trunk", (scene, tick) => { man ??= new("dyer"); while (at < (int)tick) { at++; man.March = at / 26f; man.Tick(new(default, 0, 1.6f, null, 0, null, default, 1, 0, null, 0, 0, null, 0, .2f, false)); } man.DrawOwn(scene, man.Place(default, 0), tick - (int)tick, true); }, 2.1f);
    }
}
