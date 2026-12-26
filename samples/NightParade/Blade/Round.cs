using static MantisProject.Exact;
using System.Numerics;
using MantisProject.Great;

namespace MantisProject.Blade;

/// <summary>
/// The round cut. The blade that turned a blow away does not stop there. It takes its weight along, goes round once over the head, and you go past the foe with it
/// and stand behind it. The ape does the same to you since the first clearing, and its last question (Great/Questions.cs) teaches it. From then on it is
/// yours against everything that a blade turns away: strike within a quarter of a second. It is a way out of a corner and not a stronger cut, and it costs the breath that the parry gave.
/// </summary>
internal sealed partial class Hunter
{
    /// <summary>Ticks until you stand behind it, until the blade falls, and for how long after the parry the hands may ask for it.</summary>
    public const int Rounds = 38, Falls = 13, Soon = 15;
    private const float Gives = 25, Past = 2.75f;
    /// <summary>The tick of the round cut, from 1 to <see cref="Rounds"/>, or 0.</summary>
    public int Round { get; private set; }
    /// <summary>1: past it on your right, so the blade comes from the right. -1: the other way.</summary>
    public float RoundSide { get; private set; } = 1;
    /// <summary>How often it has been done. Tests count it.</summary>
    public int RoundsDone { get; private set; }
    /// <summary>The hand has learnt it. Whoever had the first hunt behind them before there was such a cut has it as well.</summary>
    public bool Learnt => game.Fact("art.turn") != "" || game.Fact("hunt.ape") != "";
    private bool _ripe; private Foe? _around; private float _near, _gone;

    /// <summary>A strike now would go round.</summary>
    public bool MayRound => _ripe && Around() != null;

    private bool Last => game.Ape.Ends && game.Rival == game.Ape;
    private Foe? Around()
    {
        // The first time the whole opening is time enough.
        bool last = Last; if (Round > 0 || Deck != null || Seated || _broken > 0 || SinceParry > (last ? 70 : Soon)) return null;
        if (!last && (!Learnt || Guard < Gives || Wet > .5f)) return null;
        Foe? best = null; float least = 3.4f;
        foreach (var foe in game.Foes) if (foe.Here && Far(foe.Feet, Feet) is var far && far < least && far > .3f && Dot(Unit(Flat(foe.Feet - Feet)), Ahead) > .35f) (best, least) = (foe, far);
        return best;
    }

    /// <summary>There is ground to go past it on this side.</summary>
    private bool Clear(Foe foe, float side)
    {
        var from = Flat(Feet - foe.Feet); float far = Length(from); from = Unit(from); var at = Feet;
        for (int i = 1; i <= 6; i++)
        {
            var to = foe.Feet + Scale(Turned(from, side * Past * i / 6), Mix(far, Beside(foe), i / 6f)); var went = Ground.Walk(at, Flat(to - at), .34f);
            // Nor does one step backwards into a pond.
            if (Far(went, to) > .12f || MathF.Abs(went.Y - at.Y) > .5f || Yokai.MillPond.Depth(went, .1f) > .12f) return false; at = went;
        }
        return true;
    }
    private static Vector3 Turned(Vector3 v, float by) { var (s, c) = SinCos(by); return new(v.X * c + v.Z * s, 0, v.Z * c - v.X * s); }
    private static float Beside(Foe foe) => foe is Ape ? 1.75f : 1.45f;

    /// <summary>Begins it, if the moment is right.</summary>
    private bool GoesRound()
    {
        if (!_ripe || Around() is not { } foe) return false;
        bool right = Clear(foe, 1), left = Clear(foe, -1); if (!right && !left && !Last) return false;
        (_around, _ripe, Round, RoundSide, _gone, _near) = (foe, false, 1, right || !left ? 1 : -1, 0, Far(foe.Feet, Feet));
        Way = RoundSide > 0 ? Way.Right : Way.Left; (Heavy, _next, _slow, _late, _from, _dodge) = (true, false, false, 0, Sword, 0); Go(Act.Draw); RoundsDone++;
        Spend(Gives); game.Cue("cloth", Eyes, 1); game.Cue("step", Feet, 1); return true;
    }

    /// <summary>One tick of the way past it. The feet go round, the eyes stay on it.</summary>
    private void Whirl()
    {
        if (Round == 0) return;
        if (Round >= Rounds || _around is not { Here: true } foe || Act is Act.Down or Act.Held or Act.Thrown or Act.Reel) { Round = 0; _around = null; _push = default; return; }
        Round++; float t = MathF.Min(1, Round / (Rounds - 4f)); t = t * t * (3 - 2 * t); float gone = Past * t, by = gone - _gone; _gone = gone;
        var from = Unit(Flat(Feet - foe.Feet)); var to = foe.Feet + Scale(Turned(from, RoundSide * by), Mix(_near, Beside(foe), MathF.Min(1, Round / 12f)));
        var step = Flat(to - Feet); float far = Length(step); _push = far > .26f ? Scale(step, .26f / far) : step;
        var look = foe.Heart - (Eyes + _push); double yaw = Math.Atan2(-look.X, -look.Z), pitch = Math.Atan2(look.Y, Length(Flat(look)));
        Yaw = Math.Round(Yaw + Math.IEEERemainder(yaw - Yaw, Math.Tau) * .45, 5); Pitch = Math.Round(Pitch + (Math.Clamp(pitch, -.5, .5) - Pitch) * .12, 5);
    }
}
