using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The last hundred metres to each of the great beasts. One feels it before one sees it: the birds and the crickets stop, one after another, and the dog, which has gone ahead of you over the whole island, stops, lets you go first
/// and stays behind you. And each of them has left something along its way that is like nobody else's, see <see cref="DreadSigns"/>. When its story is over the birds come back and the dog goes ahead again.
/// </summary>
internal static class Dread
{
    /// <param name="Id">Its hunt.</param><param name="Middle">Where it is.</param><param name="Road">The road that one comes by, or -1 for a path of its own.</param>
    internal sealed record Way(string Id, Func<Vector3> Middle, int Road, Func<Vector3>? To = null)
    {
        private float _end = -1;
        /// <summary>A point so many metres before the end of the way, and so many to the right of whoever comes.</summary>
        public Vector3 On(float before, float side = 0)
        {
            if (Road < 0) { Vector3 a = To!(), b = Middle(); var way = Unit(Flat(b - a)); return Ground.On(b - Scale(way, before) + Scale(Right(way), side + 1.6f * SinCos(before * .11f).Sin)); }
            if (_end < 0) _end = Roadside.Along(Road, (To ?? Middle)()).S; return Roadside.On(Road, _end - before, side);
        }
        public bool Over(ProjectGame w) => w.Fact("hunt." + Id) is "killed" or "bound" or "settled";
    }

    public static readonly Way Tengu = new("tengu", () => Isle.Of("monastery").At, 1), Lord = new("lord", () => Isle.Of("castle").At, 9), Roots = new("roots", () => Isle.Of("roots").At, 7), Temple = new("temple", () => Isle.Of("temple").At, 5),
        Monkey = new("sarugami", () => Shrine.Middle, 7, () => new(-1364, 0, 667)), Satori = new("satori", () => Charcoal.Fire, -1, () => new(-166, 0, 171));
    public static readonly Way[] Ways = [Tengu, Lord, Roots, Temple, Monkey, Satori];

    /// <summary>Where it begins, and where it is as still as it gets.</summary>
    private const float From = 120, Full = 55, Balks = 78;

    private static Way? Near(ProjectGame w, out float dread)
    {
        dread = 0; if (w.Chapter != Chapter.Free || w.Rival != null) return null; var feet = w.Hunter.Feet; Way? best = null;
        foreach (var way in Ways)
        {
            float far = Far(feet, way.Middle()); if (far > From || way.Over(w) || way == Satori && !Fireside.Dark(w)) continue;
            float here = 1 - Easing.Smooth((far - Full) / (From - Full)); if (here > dread) (best, dread) = (way, here);
        }
        return best;
    }
    /// <summary>How near one is to something that everything else keeps away from, from 0 to 1.</summary>
    public static float Of(ProjectGame w) { Near(w, out float dread); return dread; }

    private sealed class Now { public Way? At; public bool Stays, Been, Laid; public int T; public Vector3 Eye; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Now_(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>What the dog does about it while it walks with you: null nothing, false it stays behind you, true it stands and will not go on until you have gone first.</summary>
    public static bool? Dog(ProjectGame w, Vector3 feet)
    {
        var n = Now_(w); var way = Near(w, out float dread); if (way != n.At) (n.At, n.Stays, n.Been) = (way, false, false); if (way == null || dread < .12f) { n.Stays = false; return null; }
        n.Eye = way.Middle() + new Vector3(0, 1, 0); float gap = Far(feet, w.Hunter.Feet);
        if (!n.Been && Far(feet, way.Middle()) < Balks && gap < 7) { (n.Been, n.Stays, n.T) = (true, true, 0); w.Cue("whine", feet, .8f); }
        // It stands there until you have gone some way without it. Then it comes after all.
        if (n.Stays) { n.T++; if (n.T == 100) w.Cue("growl", feet, .45f); if (gap > 13 || n.T > 900) n.Stays = false; }
        return n.Stays;
    }
    /// <summary>Where it looks while it stands there, or null.</summary>
    public static Vector3? Stares(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Stays ? n.Eye : null;

    // ---------------------------------------------------------------- your own feet, ahead of you

    /// <summary>Where the prints to the fire begin and end, in metres before it.</summary>
    private const float First = 52, Last = 9; private static readonly object You = "you, before you came", Yours = "your dog, before it came";
    public static void Step(ProjectGame w)
    {
        if (w.Tick % 20 != 0) return; var n = Now_(w); float far = Far(w.Hunter.Feet, Satori.Middle()); if (far > 230) n.Laid = false;
        if (n.Laid || far > 110 || w.Chapter != Chapter.Free || Satori.Over(w) || !Fireside.Dark(w)) return; n.Laid = true; var prints = Prints.Of(w); int k = 0;
        for (float d = First; d > Last; d -= Prints.Stride, k++) { var at = Satori.On(d); var on = Unit(Flat(Satori.On(d - 1) - at)); bool left = k % 2 == 0; prints.Leave(You, Mark.Sandal, at + Scale(Right(on), left ? -.10f : .10f), on, left, .55f).Lasts = true; }
        k = 0; for (float d = First - 1; d > Last + 4; d -= Prints.Paws, k++) { var at = Satori.On(d, 1.1f); var on = Unit(Flat(Satori.On(d - 1, 1.1f) - at)); bool left = k % 2 == 0; prints.Leave(Yours, Mark.Paw, at + Scale(Right(on), left ? -.05f : .05f), on, left, .5f).Lasts = true; }
    }

    /// <summary>One thing on each way that one can bend down to. What it says is true, and of use to whoever remembers it.</summary>
    private static readonly (Way Way, float Before, float Side, float Up, string Do, string Says)[] Finds =
    [
        (Tengu, 44, 2.3f, .75f, "Look at the feather", "As long as your arm. And every tree here lies the same way, away from the monastery. Only what grows low is still standing."),
        (Lord, 58, .3f, .10f, "Look at the footprint", "One man, in iron, and heavier than a gate. All of them go in. None comes out."),
        (Roots, 40, 2.4f, .15f, "Look at the sandals", "A child's. They stand side by side, as one leaves them before a door. Somebody has put clean straw into them."),
        (Temple, 54, -1.7f, .12f, "Look at the track", "Four fingers, and as wide as a cart. It has walked into every tree on its way. It sees nothing. It hears you."),
        (Monkey, 22, 2.6f, 1.45f, "Look at the hand", "Red, and wet. The thumb is too short for a man's. On each trunk it has reached higher than on the one before."),
        (Satori, 40, .1f, .08f, "Look at the footprints", "Your sandals, and your dog beside them. You have never been here."),
    ];
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        foreach (var f in Finds)
        {
            if (Far(w.Hunter.Feet, f.Way.Middle()) > 160 || f.Way.Over(w) || w.Rival != null || w.Fact("dread." + f.Way.Id) != "" || f.Way == Satori && !Now_(w).Laid) continue; string id = f.Way.Id, says = f.Says;
            yield return new("dread." + id, f.Way.On(f.Before, f.Side) + new Vector3(0, f.Up, 0), f.Do, g => { g.Facts["dread." + id] = "1"; g.Tell(says, 420); });
        }
    }

    /// <summary>dread:tengu:80 stands so many metres before the end of the way and looks along it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        var way = Ways.First(q => words.Length < 2 ? q == Tengu : q.Id == words[1]); float before = words.Length > 2 ? float.Parse(words[2], System.Globalization.CultureInfo.InvariantCulture) : 80; var at = way.On(before); var on = way.On(before - 6) - at; return (at, Math.Atan2(-on.X, -on.Z));
    }
}
