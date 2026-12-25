using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Both arms around something heavy: picked up from the knees, carried before the chest where it hides the way, swung back, and thrown.</summary>
internal sealed class Porter
{
    /// <summary>Ticks until a load is off the ground and in the arms.</summary>
    public const int Up = 28;
    private const int After = 30;
    // Half as wide as the hands are apart, how high it is, and where the hands sit above its lower side.
    private static (float Half, float High, float Hands, bool Hangs) Shape_(string name) => name switch { "dynamite" => (.262f, .30f, .11f, false), "fuel" => (.135f, .40f, .40f, true), "rifle" => (.156f, .20f, .06f, false), "food" => (.345f, .34f, .12f, false), "rope" => (.232f, .26f, .11f, false), "wireless" => (.252f, .44f, .12f, false), _ => (.272f, .40f, .16f, false) };
    private string? _name; private int _age = 999, _gone = 999; private Vector3 _from, _at, _was; private float _turn, _wasTurn, _start, _sag, _sink, _hard; private double _yaw;
    /// <summary>How far the knees are bent, in metres.</summary>
    public float Dip => _dip; private float _dip;

    /// <summary>Where one sees it, in the world.</summary>
    public Vector3 At => _at;
    /// <summary>It is in these hands now.</summary>
    public void Take(string name, Vector3 from, float turn) { (_name, _age, _from, _start, _gone) = (name, 0, from, turn, 999); (_at, _turn) = (from, turn); }
    /// <summary>It is not any more.</summary>
    /// <param name="hard">1 for a throw as far as it goes, 0 for a load that somebody takes out of the hands.</param>
    public void Lose(float hard) { (_name, _gone, _hard) = (null, 0, hard); }

    /// <param name="heavy">From 0 to 1.</param>
    /// <param name="swing">How far it is swung back for a throw, from 0 to 1.</param>
    public void Tick(World world, float heavy, float swing)
    {
        var hero = world.Hero; var limbs = hero.Limbs; _was = _at; _wasTurn = _turn; if (world.Cut) _yaw = hero.Yaw;
        if (_name is not { } name)
        {
            _dip *= .85f; if (_gone >= After) return; float t = _gone++ / (float)After, far = Ease(t * 3.2f), home = Ease((t - .45f) / .55f);
            // The arms fly after it, and stay open for a moment.
            foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { var to = new Vector3(s * (.17f + .05f * _hard), -.20f + .16f * _hard, -.62f - .10f * _hard); var at = Vector3.Lerp(Vector3.Lerp(new(s * .24f, -.44f, -.46f), to, far), new(s * .27f, -.62f, -.30f), home); limbs.Reach(s < 0, at, new(-s * .1f, .25f + .5f * _hard, -1), new(s * .8f, .6f, .35f), "open", 3); }
            return;
        }
        var (half, high, low, hangs) = Shape_(name); float up = Ease(_age++ / (float)Up); _dip = .42f * MathF.Sin(MathF.PI * MathF.Min(1, _age / (float)Up)) * (.6f + .5f * heavy);
        // It pulls the arms down at each step, and swings on when the body turns.
        float heel = hero.Speed > .4f ? .5f - .5f * MathF.Cos(hero.Feel.Stride * MathF.Tau) : 0; _sag += (heel * (.02f + .06f * heavy) - _sag) * .3f; float turned = (float)(hero.Yaw - _yaw); _yaw = hero.Yaw; _sink += (Math.Clamp(turned * 1.4f, -.12f, .12f) * (.5f + heavy) - _sink) * .12f;
        float back = Ease(swing), tremble = back > .95f ? .004f * SinCos(world.Tick * 1.9).Sin : 0; var ahead = Direction(hero.Yaw, Math.Clamp(hero.Pitch, -.9, .5) * .45); var right = Direction(hero.Yaw + Math.PI / 2, 0); var over = Vector3.Cross(right, ahead);
        float below = hangs ? -.72f : -.50f - MathF.Max(0, high - .30f) * .7f; var rest = Scale(ahead, (hangs ? .55f : name == "rifle" ? .78f : .60f) - .20f * back) + Scale(right, .10f * back - _sink) + Scale(over, below - _sag - (hangs ? .02f : .10f) * back + tremble);
        _at = Lerp(_from, hero.Eye + rest, up); float yaw = -(float)hero.Yaw + _sink * .6f, way = yaw - _start; way -= MathF.Round(way / MathF.Tau) * MathF.Tau; _turn = _start + way * up; if (_age == 1) (_was, _wasTurn) = (_at, _turn);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            var hold = _at + Scale(right, s * half) - Scale(ahead, name == "rifle" ? .20f : 0) + new Vector3(0, low, 0); if (hangs) { limbs.GripWorld(world, s < 0, hold, ahead, new Vector3(0, .8f, 0) + Scale(right, s * .5f), "stick", 2.6f); continue; }
            var outside = Vector3.Normalize(Scale(right, s) + new Vector3(0, .22f, 0) - Scale(ahead, .12f)); limbs.Hold(world, s < 0, hold + outside * .034f, ahead - new Vector3(0, .42f, 0) - Scale(right, s * .12f), outside, "flat", 2.6f);
        }
    }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); if (_name is { } name) SledgeLook.Good(scene, name, Matrix4x4.CreateRotationY(_wasTurn + (_turn - _wasTurn) * sight.Blend) * Matrix4x4.CreateTranslation(Vector3.Lerp(_was, _at, sight.Blend)));
    }
    /// <summary>True while the arms do something of their own.</summary>
    public bool Busy => _name != null || _gone < After;
}
