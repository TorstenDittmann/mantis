using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>How she leaves whatever body she had on: the air is full of snow for a moment, and something white is already far away.</summary>
internal sealed class Slips
{
    private readonly FoxMotion _fox = new(5); private FoxSight? _sight; private Vector3 _at, _from, _ahead; private int _ticks = -1, _since; private bool _stays;

    public void Start(Vector3 from, Vector3 way, bool seen = true, bool stays = false) { _stays = stays; (_at, _from, _ahead, _since) = (from, from, Unit(Flat(way)), 0); _ticks = seen ? 0 : -1; }
    public void Tick(ProjectGame w)
    {
        _since++; if (_stays || _ticks < 0) return; if (++_ticks > 420) { _ticks = -1; return; }
        if (_ticks > 14) { var was = _at; _at = Ground.Walk(_at, Scale(_ahead, 7.2f / 60), .16f); if (Far(was, _at) < .05f) _ahead = Unit(Mix(_ahead, Right(_ahead), .3f)); if (_ticks % 6 == 0) Snowed.Of(w).Paw(w, _at, _ahead, .088f, .70f); }
        _fox.Tick(_at, MathF.Atan2(_ahead.X, -_ahead.Z), _ticks < 14 ? FoxAct.Stands : FoxAct.Goes, _ticks, null, 1);
    }
    private static readonly PuffField Snow = new(40, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f, Strokes = 1 });
    public void Draw(Canvas canvas, float tall = 1.5f)
    {
        if (!_stays && _ticks >= 0 && canvas.Sees(_at, 1.2f, 60)) (_sight ??= new(_fox)).Draw(canvas.Scene, canvas.Eye, canvas.Blend);
        float age = (_since + canvas.Blend) / 80; if (_ticks < 0 || age >= 1) return; Snow.Clear();
        for (int i = 0; i < 40; i++) { float a = i * 2.4f, u = Homes.Maker.Dice(i + 70), slow = 1 - (1 - age) * (1 - age); Snow.Add(new Puff(_from + new Vector3(Cos(a), 0, Sin(a)) * (.10f + .16f * u + .55f * slow * u) + new Vector3(0, .1f + tall * i / 40 * (1 - .75f * age * age), 0), .10f + .30f * slow, new(.62f, .68f, .80f), .26f * Mantis.Core.Easing.Smooth(Min(1, (1 - age) * 1.3f)), u, 0, .25f + .7f * age, canvas.Time, .3f)); }
        Snow.Draw(canvas.Scene);
    }

    private static readonly PuffField Air = new(24, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f, Strokes = 1 });
    /// <summary>Her breath stands where the mouth of a fox is, whatever face is above it.</summary>
    public static void Breath(Canvas canvas, Vector3 feet, Vector3 ahead, float high, float before = 0)
    {
        Air.Clear(); float beat = canvas.Time % 2.7f; static float Soft(float t) => Mantis.Core.Easing.Smooth(Math.Clamp(t, 0, 1));
        for (int i = 0; i < 9; i++)
        {
            float age = (beat - i * .05f) / 1.5f; if (age is <= 0 or >= 1) continue; float side = Homes.Maker.Dice(i + 40) - .5f, out_ = 1 - (1 - age) * (1 - age);
            Air.Add(new Puff(feet + ahead * (.24f + before + .42f * out_) + Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)) * side * .16f * out_ + new Vector3(0, high + .13f * age * age, 0), .04f + .17f * out_, new(.86f, .90f, .96f), .50f * Soft(age * 6) * Soft((1 - age) * 1.4f), side + .5f, 0, .2f + .7f * age, canvas.Time - age * 1.5f, .3f));
        }
        if (Air.Count > 0) Air.Draw(canvas.Scene);
    }
}
