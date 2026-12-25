using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// In the valley the dog has a scent and leads. Behind it there is none, but the dog still knows where people live. Whoever whistles, or stands about for a while
/// where nothing is offered, sees it run a few metres ahead on the way to where the story goes on, sit down and look back.
/// </summary>
internal sealed class Onward(ProjectGame game)
{
    /// <summary>For how long one stands about before the dog goes by itself, in ticks, and how far one may wander meanwhile, in metres.</summary>
    private const int Patience = 40 * 60; private const float Round = 14;
    /// <summary>How far it runs ahead, and how close one has to come before it runs on.</summary>
    private const float Ahead = 11, Near = 5.5f;
    /// <summary>Whether it stands there and asks you to come.</summary>
    public bool Asks => _leads;
    private Vector3 _from, _to; private int _lost, _waits; private bool _leads, _rang;

    /// <summary>Where the story goes on. Null where it goes on by itself, or where one should find it alone.</summary>
    public static Vector3? Goal(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Rival != null || w.Reading || w.Hunter.Act == Act.Down || w.Hunter.Seated || Tale.WayBack.LightAt(w) != null) return null;
        string mill = w.Fact("hunt.mill"); bool day = w.Hour is > 5 and < 18; Vector3 to;
        if (Tale.Bride.Waits(w)) { if (w.Running != null) return null; to = w.Fact("ape.terms") == "" ? Tale.Town.Board(0, 1.5f) : Tale.Bride.Stands; }
        else if (w.Fact("hunt.wake") != "none") { to = w.Running == null || w.Fact("hunt.wake") == "road" ? Tale.Wake.Lantern : Tale.Wake.On(1, 0); if (w.Running != null && Far(to, w.Hunter.Feet) < 24) return null; }
        else if (w.Running is not (null or Tale.Basket or Tale.Upstairs)) return null;
        else if (w.Fact("hunt.home") != "none") to = Tale.Wake.On(14, 0);
        else if (mill == "") to = w.Fact("mill.terms") == "" ? Tale.Town.Board(0, 1.5f) : Isle.Of("mill").At;
        else if (mill is "killed" or "bound" or "settled" && !day && w.Fact("hunt.night") != "none") to = Homes.Loft.Foot;
        else return null;
        return Far(to, w.Hunter.Feet) > 9 ? to : null;
    }

    /// <summary>The next place on the way there: along a road, if one leads there.</summary>
    private static Vector3 Next(Vector3 at, Vector3 to)
    {
        if (Far(at, to) <= Ahead) return to;
        var bed = Isle.Beds.MinBy(b => On(b, at).Off + On(b, to).Off)!; var (s, off) = On(bed, at); float end = On(bed, to).S;
        if (off + On(bed, to).Off > Far(at, to) || MathF.Abs(end - s) < 6) return at + Scale(Unit(Flat(to - at)), Ahead);
        return off > Ahead ? at + Scale(Unit(Flat(Point(bed, s) - at)), Ahead) : Point(bed, s + Math.Clamp(end - s, -Ahead, Ahead));
    }
    internal static (float S, float Off) On(IReadOnlyList<Vector3> bed, Vector3 p)
    {
        float best = float.MaxValue, at = 0, sum = 0;
        for (int i = 0; i + 1 < bed.Count; i++) { var d = Flat(bed[i + 1] - bed[i]); float l = Length(d); if (l < .01f) continue; float t = Math.Clamp(Dot(Flat(p - bed[i]), d) / (l * l), 0, 1), off = Far(p, bed[i] + Scale(d, t)); if (off < best) (best, at) = (off, sum + t * l); sum += l; }
        return (at, best);
    }
    internal static Vector3 Point(IReadOnlyList<Vector3> bed, float s)
    {
        for (int i = 0; i + 1 < bed.Count; i++) { float l = Length(Flat(bed[i + 1] - bed[i])); if (l < .01f) continue; if (s <= l || i + 2 == bed.Count) return bed[i] + Scale(bed[i + 1] - bed[i], Math.Clamp(s / l, 0, 1)); s -= l; }
        return bed[^1];
    }

    /// <summary>It goes ahead. False if it knows of nothing.</summary>
    public bool Begin()
    {
        if (_leads || Goal(game) is not { } to) return false;
        _leads = true; _lost = _waits = 0; Send(to); game.Cue("bark", game.Dog.Feet, .7f); return true;
    }
    private void Send(Vector3 to) { _to = Ground.On(Next(game.Hunter.Feet, to)); _waits = 0; _rang = false; game.Dog.Visit(_to, game.Hunter.Feet); }
    public void End() { _leads = false; _lost = 0; _from = game.Hunter.Feet; }

    public void Tick()
    {
        var h = game.Hunter; var dog = game.Dog;
        if (_leads)
        {
            // Somebody else has sent it elsewhere, or called it back.
            if (dog.Goes is not { } goes || Far(goes, _to) > .1f) { End(); return; }
            if (Goal(game) is not { } to || ++_waits > 60 * 40 || Far(h.Feet, _to) > 26) { dog.Leave(); End(); return; }
            if (Far(h.Feet, _to) < Near) Send(to); else dog.Visit(_to, h.Feet);
            // It shakes its head as it looks back, and the bell on its collar says where it is, in fog and in the dark.
            if (!_rang && Far(dog.Feet, _to) < .5f) { _rang = true; game.Cue("bell", dog.Feet + new Vector3(0, .5f, 0), .30f); }
            if (_waits % 480 == 300) game.Cue("bark", dog.Feet, .6f);
            return;
        }
        if (Far(h.Feet, _from) > Round || game.Offer != null || game.LineTicks > 0 || game.VoiceTicks > 0 || dog.Goes != null || dog.Mood is not (Dogs.Heel or Dogs.Sit) || Goal(game) == null) { if (Far(h.Feet, _from) > Round) _from = h.Feet; _lost = 0; return; }
        if (++_lost > Patience) Begin();
    }
}
