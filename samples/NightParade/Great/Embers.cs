using System.Numerics;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What you do about the dark.</summary>
public sealed partial class ProjectGame
{
    internal static readonly Vector3 Embers = Valley.Den + new Vector3(2.6f, 0, 1.6f);
    /// <summary>How long you have blown on the embers.</summary>
    internal int Kindled;
    internal const int Kindles = 170;

    private void Kindle(bool held)
    {
        if (Chapter != Chapter.Den || Fire || !Ape.Dark) { Kindled = 0; return; }
        bool near = Far(Hunter.Feet, Embers) < 2.1f; if (near) Once("[use] Hold: blow on the embers", 200);
        if (!near || !held || Hunter.Act != Act.Ready) { Kindled = Math.Max(0, Kindled - 2); return; }
        if (++Kindled % 36 == 8) Cue("kindle", Ground.On(Embers, .2f), 1);
        if (Kindled < Kindles) return;
        Kindled = 0; Fire = true; Cue("burn", Ground.On(Embers, .3f), 1.4f);
    }
}
