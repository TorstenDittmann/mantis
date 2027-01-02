using System.Numerics;
using Mantis.Core;
using MantisProject.Blade;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What a root is about.</summary>
internal enum Creeps { Waits, Grows, Rises, Holds, Withers }

/// <summary>
/// One root of her who lies in the wall. It does not slide: it grows at its tip, and what has grown lies there. It grows only while nobody looks at the tip.
/// Cut anywhere, all of it dies. What it had grown came out of her, so a long one costs her much and a short one nothing.
/// </summary>
internal sealed class Creeper(ProjectGame w, int gap, SeededRandom dice)
{
    public const float Each = .16f; public const int Rears = 28, Dries = 260; private const float Most = 15, Speed = 1.0f;
    public int Gap => gap; public Creeps Mood { get; private set; } = Creeps.Waits; public int Ticks { get; private set; } public int Wait = 60;
    /// <summary>Where it lies, one point every <see cref="Each"/> metres. How far the last point is on its way, from 0 to 1. And where it was cut, or -1.</summary>
    public readonly List<Vector3> Line = []; public float Next { get; private set; } public float NextBefore { get; private set; } public int Severed { get; private set; } = -1;
    /// <summary>Somebody looks at it, and it holds still.</summary>
    public bool Watched { get; private set; }
    /// <summary>While she is still teaching: it comes close, and stops there.</summary>
    public bool Calm;
    /// <summary>In the second half it does not wait so long once it has reared up.</summary>
    public bool Keen;
    /// <summary>While she asks the hunter not to look, it is the other way round: it grows where it is seen.</summary>
    public bool Turned;
    /// <summary>Whoever cannot hear it creak sees a little earth fall on that side: where, and in which tick of the world.</summary>
    public readonly List<(Vector3 At, long Tick)> Earth = [];
    /// <summary>It did not die by the blade but in burning oil.</summary>
    public bool Burnt { get; private set; }
    /// <summary>The first place where it lies in burning oil, or -1. Roots are dry wood.</summary>
    public int Catches() { if (!Alive || !w.Hunter.Lamp.Scorches(Roots.Middle, 20)) return -1; for (int i = 0; i < Line.Count; i++) if (w.Hunter.Lamp.Scorches(Line[i], 1.25f)) return i; return -1; }
    private Vector3 _way, _holds; private float _bend; private int _creak, _unseen;
    public Vector3 Tip => Line.Count == 0 ? default : Line[^1]; public float Long => Line.Count * Each; public bool Alive => Mood is Creeps.Grows or Creeps.Rises or Creeps.Holds;
    private void Go(Creeps mood) => (Mood, Ticks) = (mood, 0);

    /// <summary>Whether the hunter sees a point: it is before them, there is light, and no pillar stands between.</summary>
    public static bool Sees(ProjectGame w, Vector3 at, bool dark, float wide = .60f)
    {
        if (dark && !w.Hunter.Lamp.Scorches(at, 4.5f) && !(Blade.Raised.Up(w) && Far(at, w.Hunter.Feet) < 3.4f)) return false; /* Oil that burns is a light which she cannot put out. */ var to = at + new Vector3(0, .15f, 0) - w.Hunter.Eyes; float far = Length(to); if (far < .01f) return true; if (Dot(to, w.Hunter.Sight) < wide * far) return false; Vector3 a = Flat(w.Hunter.Eyes - Roots.Middle), d = Flat(to); float l = Length(d); if (l < .5f) return true; d = Scale(d, 1 / l);
        foreach (var p in Roots.Pillars) { var q = new Vector3(p.X, 0, p.Z) - a; float along = Dot(q, d); if (along > 0 && along < l - .2f && Length(q - Scale(d, along)) < p.Y * .92f) return false; } return true;
    }

    /// <summary>One tick. Pace is 1 in the first half. Active says whether it may come out at all.</summary>
    public void Tick(bool dark, float pace, bool active, bool gentle)
    {
        Ticks++; NextBefore = Next; var h = w.Hunter;
        switch (Mood)
        {
            case Creeps.Waits:
                if (!active || --Wait > 0) return; var foot = Roots.Foot(gap, dice.Range(.25f, .75f)); if (Sees(w, foot, dark, .5f)) return; Line.Clear(); Line.Add(foot); Severed = -1; Next = NextBefore = 0; _way = Unit(Flat(Roots.Middle - foot)); _bend = dice.Range(0, 6); Go(Creeps.Grows); w.Cue("roots-grow", foot, .8f); return;
            case Creeps.Grows:
                Watched = Sees(w, Tip, dark) != Turned; if (Watched) { _unseen = 0; if (Ticks % 3 == 0) Ticks--; return; } _unseen++; // The longer nobody looks, the faster it comes.
               
                Next += Speed * pace * (Repairs.Smokes(w) ? .8f : 1) * (Calm ? 1 : MathF.Min(gentle ? 1.7f : 2.5f, 1 + _unseen / 100f) * (dark ? 1.25f : 1)) / 60 / Each; if (--_creak <= 0) { float near = Far(Tip, h.Feet); _creak = near < 3 ? 34 : 80; w.Cue("roots-grow", Tip, near < 3 ? 1.1f : .6f); if (!dark && near < 9) Crumbs(); }
                if (Calm && Far(Tip, h.Feet) < 1.5f) { Next = MathF.Min(Next, .9f); return; } if (Next >= 1) { Next -= 1; NextBefore = 0; Line.Add(Grown(h.Feet)); } if (Long > Most) { Dies(false); return; } if (Far(Tip, h.Feet) < (Keen ? 1.10f : .85f) && h.Act is not (Act.Down or Act.Thrown)) { Go(Creeps.Rises); w.Cue("twig", Tip, 1); } return;
            // It rears up like something that wants to see over the edge of a table.
            case Creeps.Rises:
                Watched = Sees(w, Tip + new Vector3(0, .5f, 0), dark) != Turned; if (Watched) { Ticks--; return; } if (Far(Tip, h.Feet) > (Keen ? 2.1f : 1.7f)) { Go(Creeps.Grows); return; }
                if (Ticks < (Keen ? 20 : Rears) + (gentle ? 14 : 0)) return; var answer = h.Struck(13, Tip, false, "root"); if (answer == Answer.Miss) { Ticks = 8; return; } _holds = h.Feet; Go(Creeps.Holds); w.Cue("bound", Tip, .8f); w.Once("It has your leg. Cut it.", 160); return;
            case Creeps.Holds:
                var off = Flat(h.Feet - _holds); if (Length(off) > .35f) h.Shove(Scale(Unit(off), .35f - Length(off))); if (Ticks % 50 == 0) h.Bitten(gentle ? 3 : 5, Tip, "root"); if (Ticks > 150 || h.Act is Act.Down) Dies(false); return;
            case Creeps.Withers: if (Ticks > Dries) { Line.Clear(); Go(Creeps.Waits); } return;
        }
    }

    /// <summary>It lies there already when the light comes back.</summary>
    public void Lies(Vector3 goal, int pieces) { var foot = Roots.Foot(gap, .5f); Line.Clear(); Line.Add(foot); Severed = -1; Next = NextBefore = 0; _way = Unit(Flat(goal - foot)); _bend = 0; Go(Creeps.Grows); for (int i = 0; i < pieces; i++) Line.Add(Grown(goal)); }
    /// <summary>It begins behind you, now.</summary>
    public void Begins() { if (Mood == Creeps.Waits) Wait = 0; }
    private void Crumbs()
    {
        var h = w.Hunter; var to = Unit(Flat(Tip - h.Feet)); var ahead = Unit(Flat(h.Sight)); var side = Right(ahead); float along = Dot(to, ahead), off = Dot(to, side); var way = along > .80f ? to : Unit(ahead + Scale(side, off < 0 ? -.72f : .72f)); var at = Flat(h.Feet - Roots.Middle) + Scale(way, 2.7f); if (Earth.Count > 3) Earth.RemoveAt(0); Earth.Add((Roots.Bed(at.X, at.Z), w.Tick));
    }

    /// <summary>Where the next piece comes: towards you, with a swing to both sides, round pillars and round the grave.</summary>
    private Vector3 Grown(Vector3 goal)
    {
        var to = Unit(Flat(goal - Tip)); float far = Far(goal, Tip); _bend += .21f; var side = Right(to); var want = Unit(to + Scale(side, SinCos(_bend).Sin * MathF.Min(.75f, far * .18f)));
        var p = Flat(Tip - Roots.Middle); foreach (var post in Roots.Pillars) { var o = p - new Vector3(post.X, 0, post.Z); float d = Length(o); if (d < post.Y + .75f) want = Unit(want + Scale(Unit(o), 1.5f * (1 - (d - post.Y) / .75f))); }
        var pit = new Vector3(p.X / 1.45f, 0, p.Z / 2.1f); if (Length(pit) < 1) { var o = Unit(new Vector3(p.X / 1.9f, 0, p.Z / 4.4f)); want = Unit(want + Scale(o, 2.2f)); }
        _way = Unit(Mix(_way, want, .30f)); var next = p + Scale(_way, Each); return Roots.Bed(next.X, next.Z) + new Vector3(0, .035f + .03f * SinCos(_bend * 1.7f).Sin, 0);
    }

    /// <summary>The nearest place where the blade of the hunter meets it now, or -1.</summary>
    public int Meets()
    {
        if (!Alive) return -1; var h = w.Hunter; int best = -1; float least = 9; for (int i = 0; i < Line.Count; i++) { var to = Flat(Line[i] - h.Feet); float far = Length(to); if (far > 1.9f || far > .5f && Dot(Unit(to), h.Ahead) < .45f) continue; if (far < least) (least, best) = (far, i); } return best;
    }
    /// <summary>What it costs her if it is cut now.</summary>
    public float Worth => MathF.Min(7, .065f * Long * Long);
    public void Cut(int at, bool fire = false) { Severed = at; Burnt = fire; if (fire) w.Cue("kindle", Line[at], 1); w.Cue("roots-cut", Line[at], 1); Dies(true); }
    public void Dies(bool cut) { if (!Alive) return; Watched = false; Wait = cut ? (int)dice.Range(50, 120) : 240; Go(Creeps.Withers); }
}
