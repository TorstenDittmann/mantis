using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What came up the ramp, while the plane rolls. It is faster than a plane that is still slow: it draws level at one side of the nose, gathers itself, and throws
/// itself to where the plane will be. Whoever turns away in that moment sees it lie in the snow beside him. Whoever does not carries a piece of it.
/// </summary>
/// <param name="tries">How often it throws itself at the plane before it stays behind.</param>
internal sealed class Racer(Shoggoth it, int tries = 4)
{
    // After its last try it stays behind, and nobody has to race it all the way.
    private const float Fast = 40, Flies = 1.5f, Wide = 4.8f; private const int Puffs = 84;
    private enum Act { Creeps, Runs, Gathers, Throws, Lies }
    private Act _act; private int _since, _level, _side = -1; private Vector3 _way; private bool _hit; private int _throws; private Vector3 _led;
    /// <summary>How often it has got hold of the plane. The fourth time it keeps it.</summary>
    public int Holds { get; private set; }
    /// <summary>The side to which whoever knows it turns now: -1 left, 1 right, or 0.</summary>
    public int Away => _act == Act.Throws || _act == Act.Gathers && _since > 14 ? -_side : 0;
    private void Now(Act act) => (_act, _since) = (act, 0);
    private static float Clip(float x, float most) => Math.Clamp(x, -most, most);

    public void Tick(World world, Fly fly)
    {
        var p = fly.Plane; if (world.Level.Ground is not { } ground) return; _since++; float dt = World.Dt; var nose = p.Ahead with { Y = 0 }; nose = Exact.Scale(nose, 1 / MathF.Max(.1f, Exact.Length(nose))); var right = new Vector3(-nose.Z, 0, nose.X);
        var rolls = p.Velocity with { Y = 0 }; float pace = Exact.Length(rolls); var to = (p.At - it.Feet) with { Y = 0 }; float far = Exact.Length(to); var wish = Vector3.Zero; float agile = 16;
        switch (_act)
        {
            // As long as an engine is dead it takes its time.
            case Act.Creeps: wish = Exact.Scale(to, 3.4f / MathF.Max(1, far)); if (far < 9) Strike(world, fly, right); else if (pace > 6 && !(p.Held > 0)) Now(Act.Runs); break;
            case Act.Runs:
                // Whoever has come to a stand has not got away.
                if (_throws >= tries && pace < 3) { Now(Act.Creeps); break; }
                var beside = p.At + Exact.Scale(nose, 24 + pace * .45f) + Exact.Scale(right, _side * 14) - it.Feet; beside.Y = 0; wish = rolls + Exact.Scale(beside, 1.1f); _level = Exact.Length(beside) < 12 ? _level + 1 : Math.Max(0, _level - 1);
                if (_throws < tries && _level > 45 + 40 * _throws && p.Over < 4) { _throws++; _led = rolls; Now(Act.Gathers); world.Say("piping", it.Head, default, 1.4f, it.Id); } break;
            case Act.Gathers: beside = p.At + Exact.Scale(nose, 26 + pace * .45f) + Exact.Scale(right, _side * 16) - it.Feet; beside.Y = 0; wish = rolls + Exact.Scale(beside, 1.1f);
                if (_since > 40) { _way = Exact.Scale((p.At + Exact.Scale(_led, Flies) + Exact.Scale(nose, 3) - it.Feet) with { Y = 0 }, 1 / Flies); _hit = false; Now(Act.Throws); world.Say("lash", it.Head, _way, 1, it.Id); } break;
            case Act.Throws: wish = _way; agile = 200; if (!_hit && far < Wide && p.Over < 5.5f) { _hit = true; Strike(world, fly, right); } else if (_since > Flies * 60) Now(Act.Lies); break;
            case Act.Lies: agile = 26; if (_since > 70) { _side = Exact.Dot(it.Feet - p.At, right) < 0 ? -1 : 1; _level = 0; Now(Act.Runs); } break;
        }
        float most = MathF.Max(1, Exact.Length(wish) / (_throws >= tries && _act == Act.Runs ? 9 : Fast)); wish = Exact.Scale(wish, 1 / most); var off = wish - _speed; float much = Exact.Length(off); _speed = much <= agile * dt ? wish : _speed + Exact.Scale(off, agile * dt / much);
        float quick = Exact.Length(_speed); if (quick > .2f) { var next = it.Feet + Exact.Scale(_speed, .5f); it.Paces = (quick, quick, quick); it.Chase(next with { Y = p.High(ground, next.X, next.Z) }); } else it.Rest();
        if (_act is Act.Gathers or Act.Throws) it.Act("recoil");
        if (world.Tick % 2 == 0) { _at[_next % Puffs] = (it.Feet, _speed, world.Tick); _next++; }
    }
    private Vector3 _speed;

    // A piece of it stays on the plane, and the blow takes the speed that the plane had.
    private void Strike(World world, Fly fly, Vector3 right)
    {
        var p = fly.Plane; Holds++; p.Ice = MathF.Min(1, p.Ice + .34f); p.Velocity = Exact.Scale(p.Velocity, .6f); float side = Exact.Dot(it.Feet - p.At, right) < 0 ? 1 : -1; p.Spin += new Vector3(0, -side * .5f, -side * .22f);
        world.Say("cling", p.At, strength: 1, who: it.Id); world.Say("touch", p.At, Vector3.UnitY, 1, "plane"); _speed = Exact.Scale(right, -side * 9); if (Holds > 3) world.Lose("taken"); Now(Act.Lies);
    }

    // ---- The snow that it throws up. None of this reaches the rules.

    private readonly (Vector3 At, Vector3 Speed, int Tick)[] _at = new (Vector3, Vector3, int)[Puffs]; private int _next; private readonly PuffField _snow = new(Puffs * 2, new() { Erosion = .7f, Translucency = .8f, Billows = 2.5f });
    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (scene.Lighting is not { } light) return; float now = light.EyeTime.W; _snow.Clear();
        for (int i = Math.Max(0, _next - Puffs); i < _next; i++)
        {
            var (at, speed, tick) = _at[i % Puffs]; float age = (world.Tick + sight.Blend - tick) / 60, share = age / 2.7f, quick = MathF.Min(1, speed.Length() / 16); if (share is < 0 or > 1 || quick < .15f) continue; var way = Vector3.Normalize(speed); var out_ = new Vector3(-way.Z, 0, way.X);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = Masonry.Hash(i, s, 5), b = Masonry.Hash(i, s, 6), size = (1.6f + 4.2f * MathF.Sqrt(share)) * (.7f + .6f * a);
                var here = at + out_ * s * (1.7f + (3.5f + 3 * b) * quick * share) + speed * (.22f * MathF.Min(age, .8f)) + new Vector3(0, .5f + quick * (1 + 5.5f * a) * share * (1.6f - share), 0);
                _snow.Add(new(here, size, new(.78f, .82f, .92f), .46f * quick * MathF.Min(1, share * 12) * (1 - share), b, Wear: .2f + .6f * share, Start: now - age, Height: size * .8f));
            }
        }
        _snow.Draw(scene);
    }
}
