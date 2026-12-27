using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>What the wounded beast left on its way to the den: blood, signs, a stream that hides it and a false trail.</summary>
internal sealed class Trail
{
    public readonly List<Sign> Signs = [];
    public readonly List<(Vector3 At, float Size)> Blood = [];
    /// <summary>The sign at the end of the false trail, and the old hunters' camp.</summary>
    public readonly Sign Trick, Camp;
    public readonly Flocks Crows = new();
    public readonly Hind Hind;
    public readonly Lies Lies;
    /// <summary>The farthest point of the way that the hunter has seen.</summary>
    public float Reached;
    private bool _parted, _carried; private readonly ProjectGame _game; private Sign? _sought;
    /// <summary>Where the beast left the way and what it left there. Its name is in these four, and only they have to be searched for.</summary>
    public static readonly (Vector3 From, Vector3 At)[] Strays = [(new(-5.3f, 0, -38.5f), new(-22, 0, -40)), (new(29, 0, -82.5f), new(37, 0, -97)), (new(16, 0, -126), new(31, 0, -118)), (new(20.4f, 0, -165), new(3, 0, -163))];
    /// <summary>How far a point is from where the beast went aside. Nothing high grows there.</summary>
    public static float Aside(Vector3 p) { float best = 99; foreach (var (from, at) in Strays) if (Far(p, at) < 40) best = MathF.Min(best, MathF.Min(Far(p, at) - 1.4f, Ground.SegmentFar(p, from, at) + .9f)); return best; }
    /// <summary>The sign that one searches for now.</summary>
    public Sign? Sought => _sought is { Read: false } ? _sought : null;

    public Trail(ProjectGame game, Nature nature)
    {
        _game = game; (Hind, Lies) = (new(game), new(game, this));
        Sign Add(float x, float z, string look, string text, bool telling = false, bool scent = true)
        {
            var sign = new Sign(Ground.On(new(x, 0, z)), look, text, telling) { Scent = scent };
            Signs.Add(sign);
            return sign;
        }
        void Stray(int i) { var (from, at) = Strays[i]; Add(at.X, at.Z, nature.Name + i, nature.Signs[i], true).From = Ground.On(from); }
        Add(4.5f, -19, "blood", "");
        Add(-5, -34.5f, "branch", "");
        Stray(0);
        Add(3.5f, -54.5f, "ford", "");
        Add(17, -60, "stones", "", scent: false);
        Stray(1);
        Add(24, -91.5f, "jar", "The jar is still full.", true);
        Trick = Add(Valley.DeadEnd.X, Valley.DeadEnd.Z, "back", "", scent: false);
        Stray(2);
        Camp = Add(Valley.Camp.X - 1, Valley.Camp.Z, "camp", "Cut with a knife: WE GAVE IT THE WRONG NAME.");
        Stray(3);

        // Drops of blood, dense where it stood and none in the water. The false trail is the bloodiest.
        var random = new SeededRandom(17);
        void Drip(Vector3 a, Vector3 b, float gap)
        {
            for (float s = 0, l = Far(a, b); s < l; s += gap * random.Range(.6f, 1.4f))
                Blood.Add((Ground.On(Mix(a, b, s / l) + new Vector3(random.Range(-.5f, .5f), 0, random.Range(-.5f, .5f))), random.Range(.06f, .2f)));
        }
        for (int i = 0; i + 1 < Valley.Way.Length; i++)
            if (i is not (3 or 4 or 5 or 8)) Drip(Valley.Way[i], Valley.Way[i + 1], i > 8 ? 2.6f : 1.5f);
        Drip(Valley.Way[8], Valley.DeadEnd, .8f);
        // Where it went aside it bled little, and nobody finds the place by the blood alone.
        foreach (var (from, at) in Strays) Drip(from, at, 4.5f);
        Drip(Mix(Valley.Way[8], Valley.Way[9], .45f), Valley.Way[9], 3);
        Drip(Mix(Valley.Way[5], Valley.Way[6], .4f), Valley.Way[6], 1.4f);
    }

    public int Read => Signs.Count(s => s.Read && s.Telling);
    public int Telling => Signs.Count(s => s.Telling);

    /// <summary>Where the dog wants to go, and whether it has lost the scent.</summary>
    public (Vector3? Next, bool Lost) Scent(Vector3 dog, Vector3 hunter)
    {
        // Who searches beside the way has not gone on.
        var (off, along) = Valley.Near(hunter); _sought = null;
        // A fight carries one far through the wood. What lies on the piece that nobody has walked is not passed: the camp with the name was left out by whoever ended up beyond it.
        if (_game.Since < 20 && Reached > 60 && along > Reached + 8) _carried = true; else if (along < Reached + 8) _carried = false; if (off < 6 && !_carried) Reached = MathF.Max(Reached, along);
        // What says nothing is worth a look, but the dog does not stay behind with it when you have gone past. The mark does not either (Tale/Steps.cs).
        foreach (var s in Signs)
            if (!s.Read && Valley.Near(s.From ?? s.At).Along > Reached - (s == Trick ? 6 : s.Spoken ? 9 : -1))
            {
                if (s.From is { } aside) { if (!s.Met && Far(dog, aside) > 2) return (aside, false); s.Met = true; _sought = s; return (null, true); }
                // Two trails smell the same. It leads you to where they part, and there it only looks at you.
                if (s == Trick && !_parted) { if (Far(dog, Valley.Way[8]) > 2) return (Valley.Way[8], false); _parted = true; }
                return s.Scent ? (s.At, false) : (null, true);
            }
        return (null, false);
    }

    /// <summary>How many metres one is ahead of the other on the way to the den.</summary>
    public float Lead(Vector3 dog, Vector3 hunter) => Valley.Near(dog).Along - Valley.Near(hunter).Along;

    /// <summary>The next step to a sign for somebody who knows where it is: along the way, and from there aside.</summary>
    public Vector3 Step(Vector3 from, Sign to)
    {
        if (to.From is not { } aside) return Far(from, to.At) < 7 ? to.At : Toward(from, to.At);
        var (off, along) = Valley.Near(from); return MathF.Abs(along - Valley.Near(aside).Along) > 3 && Far(from, to.At) > MathF.Max(7, Far(aside, to.At) - off) ? Toward(from, aside) : to.At;
    }

    /// <summary>The next step along the way to a sign.</summary>
    public Vector3 Toward(Vector3 from, Vector3 to)
    {
        if (Far(from, to) < 9) return to;
        float a = Valley.Near(from).Along, b = Valley.Near(to).Along;
        return MathF.Abs(a - b) < 5 ? to : Valley.At(a + (b > a ? 4 : -4));
    }
}
