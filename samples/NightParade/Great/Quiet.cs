using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// One of the great ones that one has settled with, outside of its hunt: it sits or stands somewhere, breathes, and its head follows you. It has no sounds, no weight and no rules.
/// Whoever sets it down calls <see cref="Tick"/> in every tick and <see cref="Draw"/> in every picture. With lies it lies down like something very old, and does not get up again.
/// </summary>
internal sealed class Quiet
{
    public static readonly string[] All = ["ape", "satori", "sarugami", "tengu", "lord"];
    /// <summary>Whether somebody has settled with it.</summary>
    public static bool Friend(ProjectGame w, string who) => w.Fact("hunt." + (who == "ape" ? "den" : who)) == "settled";

    private readonly ProjectGame _w; private readonly string _who; private readonly Vector3 _feet, _ahead; private readonly float _yaw; private readonly SkinPose?[] _poses = new SkinPose?[3];
    private readonly Ape? _ape; private readonly SatoriMotion? _body; private int _age, _down = -1; private float _lies, _eyes = .5f, _eyesWas = .5f; private Vector3 _looks = new(0, -.1f, -1);

    public Quiet(ProjectGame w, string who, Vector3 at, Vector3 ahead)
    {
        (_w, _who, _feet, _ahead) = (w, who, Ground.On(at), Unit(Flat(ahead))); _yaw = MathF.Atan2(-_ahead.X, -_ahead.Z);
        if (who == "ape") { _ape = new(w, w.Ape.Kind, 5); _ape.Place(_feet, _ahead, Mood.Rest); for (int i = 0; i < 90; i++) _ape.Study(Mood.Rest, null, i, 0); }
        else { _body = who switch { "satori" => new SatoriMotion(SatoriBones.Body), "sarugami" => new SaruMotion(), "tengu" => new TenguMotion(), _ => new LordMotion() }; Moves(true); for (int i = 0; i < 40; i++) Moves(false); }
    }

    /// <summary>One tick. Lies goes from 0 to 1, and ten seconds are the pace it is made for.</summary>
    public void Tick(float lies = 0)
    {
        _age++; _lies = Math.Clamp(lies, _lies, 1); if (_ape == null) { Moves(false); return; }
        // First it lets its arms down and bows, and in the last third everything that held it up goes out of it.
        if (_lies <= 0) _ape.Study(Mood.Rest, null, 100 + _age, 0); else if (_lies < .55f) _ape.Study(Mood.Kneel, null, 40 + _age, 0); else _ape.Study(Mood.Dead, null, Math.Min(33, 16 + ++_down), 0);
    }

    private static SatoriPose Up(string who) => who switch { "satori" => SatoriPose.Squat, "sarugami" => SaruPose.Stand, "tengu" => TenguPose.Sit, _ => LordPose.Stand };
    private static readonly SatoriPose Kneels = SaruPose.Stand with { Hips = new(0, .300f, .200f), Waist = new(0, 1, -.30f), Spine = new(0, 1, -.62f), Front = new(0, -.55f, -1), WristL = new(-.170f, .330f, -.200f), WristR = new(.170f, .330f, -.200f), AlongL = new(.25f, -.35f, -1), AlongR = new(-.25f, -.35f, -1), PalmL = new(0, -1, .2f), PalmR = new(0, -1, .2f), KneeL = new(-.30f, -.30f, -1), KneeR = new(.30f, -.30f, -1), FootL = new(-.120f, .040f, .420f), FootR = new(.120f, .040f, .420f), Mouth = 0, Lids = .35f };
    private static readonly SatoriPose Lies = Kneels with { Hips = new(.04f, .190f, .230f), Waist = new(.05f, .30f, -1), Spine = new(.10f, -.13f, -1), Front = new(.55f, -.45f, -1), Tilt = .55f, WristL = new(-.330f, .035f, -.560f), WristR = new(.300f, .035f, -.640f), AlongL = new(.35f, -.05f, -1), AlongR = new(-.30f, -.05f, -1), PalmL = new(0, -1, 0), PalmR = new(0, -1, 0), CurlL = .30f, CurlR = .25f, ElbowL = new(-1, .1f, .3f), ElbowR = new(1, .1f, .3f), Lids = 0 };

    private void Moves(bool cut)
    {
        var up = Up(_who); var to = _w.Hunter.Eyes - (_feet + new Vector3(0, 1.4f, 0)); var side = Right(_ahead); var see = new Vector3(Dot(to, side), to.Y, -Dot(to, _ahead)); float far = Length(see);
        // It looks at whoever comes within thirty steps, but only as far as a neck goes round.
        var wish = far is > .4f and < 24 && see.Z < .2f * far ? Unit(new Vector3(Math.Clamp(see.X / far, -.75f, .75f), Math.Clamp(see.Y / far, -.5f, .35f), -.75f)) : up.Front; _looks = cut ? wish : Mix(_looks, wish, .035f); float breath = MathF.Sin(_age * .042f);
        up.Front = _looks; float bows = Easing.Smooth(_lies / .5f), sinks = Easing.Smooth((_lies - .45f) / .55f); var p = SatoriPose.Mix(SatoriPose.Mix(up, Kneels, bows), Lies, sinks); p.Spine.Z -= .025f * breath * (1 - .8f * sinks); p.Hips.Y += .003f * breath * (1 - sinks); if (_age % 260 < 7) p.Lids *= MathF.Abs(_age % 260 - 3) / 4f;
        _eyesWas = _eyes; _eyes = .5f * (1 - sinks); if (_body is TenguMotion bird) bird.Tick(p, WingPose.Folded, WingPose.Folded, 0, cut); else _body!.Tick(p, cut);
    }

    public void Draw(Canvas canvas, Vector3 shift = default)
    {
        if (_ape != null) { ApeLook.Draw(canvas, _ape, _poses, shift: shift); return; } var at = _feet + shift; if (!canvas.Sees(at, 2.6f, 260)) return; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, _yaw);
        switch (_body)
        {
            case LordMotion lord: LordLook.Draw(canvas, lord, at, turn, 0, float.Lerp(_eyesWas, _eyes, canvas.Blend), 1); break;
            case TenguMotion bird: TenguLook.Draw(canvas, bird, at, turn, shine: .02f * (1 - _lies)); break;
            case SaruMotion saru: SaruLook.Draw(canvas, saru, _poses, at, _yaw, shine: .02f * (1 - _lies)); break;
            default: SatoriLook.Draw(canvas, _body!, _poses, at, _yaw); break;
        }
    }

    /// <summary>For the turntable: quiet-WHO as it waits, and quiet-WHO-3, -6 and -9 on its way down, in tenths.</summary>
    public static void Show()
    {
        foreach (string who in All) foreach (int tenths in (int[])[0, 3, 6, 10])
        {
            Quiet? it = null; MantisProject.Show.Add(tenths == 0 ? "quiet-" + who : $"quiet-{who}-{tenths}", canvas =>
            {
                if (it == null) { var g = new ProjectGame(); g.Reset(); g.Hour = 21; var at = Ground.On(Valley.Den); g.Hunter.Feet = at + new Vector3(1.5f, 0, 4); it = new(g, who, at, new(0, 0, 1)); for (int i = 0; i < 60 * tenths; i++) it.Tick(i / 600f); if (tenths == 10) for (int i = 0; i < 90; i++) it.Tick(1); }
                it.Draw(canvas, -it._feet);
            });
        }
    }
}
