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
    private bool _parted;

    public Trail(ProjectGame game, Nature nature)
    {
        (Hind, Lies) = (new(game), new(game, this));
        Sign Add(float x, float z, string look, string text, bool telling = false, bool scent = true)
        {
            var sign = new Sign(Ground.On(new(x, 0, z)), look, text, telling) { Scent = scent };
            Signs.Add(sign);
            return sign;
        }
        Add(4.5f, -19, "blood", "");
        Add(-5, -34.5f, "branch", "");
        Add(-2, -45.5f, nature.Name + 0, nature.Signs[0], true);
        Add(3.5f, -54.5f, "ford", "");
        Add(17, -60, "stones", "", scent: false);
        Add(32, -74.5f, nature.Name + 1, nature.Signs[1], true);
        Add(24, -91.5f, "jar", "Sake for the mountain. The jar is full.", true);
        Trick = Add(Valley.DeadEnd.X, Valley.DeadEnd.Z, "back", "", scent: false);
        Add(15, -124.5f, nature.Name + 2, nature.Signs[2], true);
        Camp = Add(Valley.Camp.X - 1, Valley.Camp.Z, "camp", "On the post, with a knife: WE GAVE IT THE WRONG NAME.");
        Add(21.5f, -162.5f, nature.Name + 3, nature.Signs[3], true);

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
        Drip(Mix(Valley.Way[8], Valley.Way[9], .45f), Valley.Way[9], 3);
        Drip(Mix(Valley.Way[5], Valley.Way[6], .4f), Valley.Way[6], 1.4f);
    }

    public int Read => Signs.Count(s => s.Read && s.Telling);
    public int Telling => Signs.Count(s => s.Telling);

    /// <summary>Where the dog wants to go, and whether it has lost the scent.</summary>
    public (Vector3? Next, bool Lost) Scent(Vector3 dog, Vector3 hunter)
    {
        Reached = MathF.Max(Reached, Valley.Near(hunter).Along);
        foreach (var s in Signs)
            if (!s.Read && Valley.Near(s.At).Along > Reached - (s == Trick ? 6 : 9))
            {
                // Two trails smell the same. It leads you to where they part, and there it only looks at you.
                if (s == Trick && !_parted) { if (Far(dog, Valley.Way[8]) > 2) return (Valley.Way[8], false); _parted = true; }
                return s.Scent ? (s.At, false) : (null, true);
            }
        return (null, false);
    }

    /// <summary>How many metres one is ahead of the other on the way to the den.</summary>
    public float Lead(Vector3 dog, Vector3 hunter) => Valley.Near(dog).Along - Valley.Near(hunter).Along;

    /// <summary>The next step along the way to a sign.</summary>
    public Vector3 Toward(Vector3 from, Vector3 to)
    {
        if (Far(from, to) < 9) return to;
        float a = Valley.Near(from).Along, b = Valley.Near(to).Along;
        return MathF.Abs(a - b) < 5 ? to : Valley.At(a + (b > a ? 4 : -4));
    }
}
