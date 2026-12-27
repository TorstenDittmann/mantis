using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// In the valley the dog has a scent and leads. Behind it there is none, but the dog knows what you are here for. Whoever whistles, or stands about for a while
/// where nothing is offered, sees it run a few metres ahead on the way to the goal, sit down and look back. Whoever lets it sit there has something else in mind, and is asked again only after a longer time.
/// </summary>
internal sealed class Onward(ProjectGame game)
{
    /// <summary>For how long one stands about before the dog goes by itself, in ticks, and how far one may wander meanwhile, in metres.</summary>
    private const int Patience = 40 * 60; private const float Round = 14;
    /// <summary>How far it runs ahead, and how close one has to come before it runs on.</summary>
    private const float Ahead = 7.5f, Near = 4;
    /// <summary>Whether it stands there and asks you to come.</summary>
    public bool Asks => _leads;
    private Vector3 _from, _to; private int _lost, _waits, _ignored; private bool _leads, _rang;

    /// <summary>
    /// Where the mark on the picture stands (<see cref="Tale.Goals"/> alone knows that): the dog never shows another way than the red drops do. Null where one sees it anyway, where it has to be done by oneself,
    /// where the dog has a trail or a part of its own, and where the line asks for a whistle.
    /// </summary>
    public static Vector3? Goal(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Rival != null || w.Reading || w.Hunter.Act == Act.Down || w.Hunter.Seated || Tale.WayBack.LightAt(w) != null) return null;
        if (Tale.Goals.Current(w) is not { At: { } at } goal || goal.Do.Contains("[dog]") || Steps.Here(w) is { } own && (goal.Id == own || goal.Id.StartsWith(own + "."))) return null; return Tale.Goals.Left(w) > (w.Running == null ? 14 : 26) ? at : null;
    }

    /// <summary>The next place on the way there: a step beside the line of the drops, so that neither hides the other. Null where that is no ground for a dog.</summary>
    private static Vector3? Next(ProjectGame w)
    {
        if (Tale.Goals.Ahead(w, Ahead) is not { } on) return null; var way = Unit(Flat(on - w.Hunter.Feet));
        foreach (float side in (float[])[1.1f, -1.1f, 0]) if (Ground.On(on + Scale(Right(way), side)) is var p && MathF.Abs(p.Y - w.Hunter.Feet.Y) < 5 && (side == 0 || MathF.Abs(p.Y - Ground.On(on).Y) < .5f && Ground.Around(p).All(q => Far(q.Foot, p) > q.Radius + .45f))) return p;
        return null;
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
        if (_leads || Goal(game) == null || Next(game) is not { } to) return false;
        _leads = true; _lost = _waits = 0; Send(to); game.Cue("bark", game.Dog.Feet, .7f); return true;
    }
    private void Send(Vector3 to) { _to = to; _waits = 0; _rang = false; game.Dog.Visit(_to, game.Hunter.Feet); }
    public void End() { _leads = false; _lost = 0; _from = game.Hunter.Feet; }

    public void Tick()
    {
        var h = game.Hunter; var dog = game.Dog;
        if (_leads)
        {
            // Somebody else has sent it elsewhere, or called it back.
            if (dog.Goes is not { } goes || Far(goes, _to) > .1f) { End(); return; }
            bool left = ++_waits > 60 * 40 || Far(h.Feet, _to) > 26; if (left || Goal(game) == null || Next(game) is not { } to) { if (left) _ignored = Math.Min(3, _ignored + 1); dog.Leave(); End(); return; }
            if (Far(h.Feet, _to) < Near) { _ignored = 0; Send(to); } else dog.Visit(_to, h.Feet);
            // It shakes its head as it looks back, and the bell on its collar says where it is, in fog and in the dark.
            if (!_rang && Far(dog.Feet, _to) < .5f) { _rang = true; game.Cue("bell", dog.Feet + new Vector3(0, .5f, 0), .30f); }
            if (_waits % 480 == 300) game.Cue("bark", dog.Feet, .6f);
            return;
        }
        if (Far(h.Feet, _from) > Round || game.Offer != null || game.LineTicks > 0 || game.VoiceTicks > 0 || dog.Goes != null || dog.Mood is not (Dogs.Heel or Dogs.Sit) || Goal(game) == null) { if (Far(h.Feet, _from) > Round) _from = h.Feet; _lost = 0; return; }
        if (++_lost > Patience << _ignored) Begin();
    }
}
