using System.Numerics;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What you do about the dark.</summary>
public sealed partial class ProjectGame
{
    internal static readonly Vector3 Embers = Valley.Den + new Vector3(2.6f, 0, 1.6f);
    /// <summary>How long you have blown on the embers.</summary>
    internal int Kindled, KindledBefore;
    internal const int Kindles = 170;
    private int _glows, _blind;

    private void Kindle(bool held)
    {
        KindledBefore = Kindled;
        if (Chapter != Chapter.Den || Fire || !Ape.Dark) { Kindled = 0; return; }
        // Whoever stands in the dark and does not think of the fire is told that it is not quite dead: after a few seconds, and twice more, until it has burned again.
        if (Ape.Lift > 1 && LineTicks <= 0 && _glows < 3 && ++_blind > (_glows == 0 ? 200 : 900)) { (_glows, _blind) = (_glows + 1, 0); Tell("Under the ash something still glows.", 200); }
        bool near = Far(Hunter.Feet, Embers) < 2.1f; if (near) Once("[look] Hold: blow on the embers", 200);
        if (!near || !held || Hunter.Act != Act.Ready) { Kindled = Math.Max(0, Kindled - 2); return; }
        if (++Kindled % 36 == 8) Cue("kindle", Ground.On(Embers, .2f), 1);
        if (Kindled < Kindles) return;
        Kindled = 0; _glows = 3; Fire = true; Cue("burn", Ground.On(Embers, .3f), 1.4f);
    }
}
