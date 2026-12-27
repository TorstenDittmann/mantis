using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Folk;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// Moku by day, on the shore in front of the salt pans, after one has met the three on the road and it did not end in passing by. There is nothing in his belt any more.
/// He looks at the water. If Hyogo is dead he says nothing, gets up, and goes to the other pan.
/// </summary>
internal sealed class Sold(ProjectGame w)
{
    public Vector3 Feet { get; private set; } public Vector3 Was { get; private set; } public Vector3 Ahead { get; private set; } = SaltYard.Ahead; public int Side { get; private set; } = 1; public bool Goes { get; private set; } private bool _here; private Vector3 _saw = new(9999, 0, 0); private int _rises;
    private bool Dead => w.Fact("road.three") == "dead";
    /// <summary>Whether he is there at all. He comes and goes while nobody is near.</summary>
    private bool Due => w.Hour is > 7 and < 17 && (w.Fact("road.three") is "beaten" or "rice" or "salt" or "dead");
    public static Vector3 Seat(int side) => SaltYard.Feet(side * 2.6f, 7.5f);
    public bool Here => _here; public Vector3 Head => Feet + new Vector3(0, Goes ? 1.55f : .88f, 0);

    public void Tick()
    {
        float far = Far(w.Hunter.Feet, Seat(1)); bool jumps = Far(w.Hunter.Feet, _saw) > 6; _saw = w.Hunter.Feet; if (_here != Due && (far > 90 || jumps || w.Tick < 30)) { _here = Due; Feet = Was = Seat(Side); Ahead = SaltYard.Ahead; Goes = false; } if (!_here) return; Was = Feet;
        if (Goes)
        {
            var left = Flat(Seat(Side) - Feet); if (_rises > 0) _rises--; else if (Length(left) > .05f) { var way = Unit(left); Ahead = Turned(Ahead, way, .09f); Feet = Ground.On(Feet + Scale(way, MathF.Min(Length(left), 1.15f / 60))); if (w.Tick % 34 == 0) w.Cue("step", Feet, .25f); }
            else if (Dot(Ahead, SaltYard.Ahead) < .998f) Ahead = Turned(Ahead, SaltYard.Ahead, .07f); else { Goes = false; Feet = Seat(Side); }
        }
        // Nobody walks through him.
        var off = Flat(w.Hunter.Feet - Feet); float near = Length(off); if (near is < .5f and > .001f) w.Hunter.Shove(Scale(Unit(off), .5f - near));
    }
    public IEnumerable<Handle> Handles()
    {
        if (!_here || Goes || !Dead && w.Fact("road.sold") != "" || Far(w.Hunter.Feet, Feet) > 3) yield break;
        yield return new("three.sold", Head, "Speak to him", g => { g.Facts["road.sold"] = "1"; if (Dead) { Side = -Side; Goes = true; _rises = 40; g.Cue("cloth", Feet, .4f); } else g.Speak(Askers.Sold, 240); }) { Reach = 2.6f };
    }

    private static Vector3 Turned(Vector3 from, Vector3 to, float by) { double a = Math.Atan2(from.X, from.Z), b = Math.Atan2(to.X, to.Z), d = Math.IEEERemainder(b - a, 2 * Math.PI); a += Math.Clamp(d, -by, by); var (s, c) = SinCos(a); return new((float)s, 0, (float)c); }

    private string _says = ""; private float _since;
    public void Draw(Canvas canvas)
    {
        if (!_here || !canvas.Sees(Feet, 2, 120)) return; bool says = w.VoiceTicks > 0 && w.Voice == Askers.Sold; if (!says) _says = ""; else if (_says == "") (_says, _since) = (w.Voice, canvas.Time);
        People.Draw(canvas, new((People.Has("rintaro") ? "rintaro" : "kyuzo") + "/sold", Vector3.Lerp(Was, Feet, canvas.Blend), Ahead, Goes ? null : Feet + SaltYard.Ahead * 30 - new Vector3(0, 2, 0), Sits: !Goes, Bow: Goes ? .12f : .10f, Says: says ? w.Voice : null, Since: canvas.Time - _since));
    }
}
