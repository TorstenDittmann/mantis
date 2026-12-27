using System.Numerics;
using MantisProject.Homes;

namespace MantisProject.Pass;

/// <summary>
/// The guard of the hall. They stand before the posts as the ice has found them, and when their lord gives his last order again they take the next step of it, all together.
/// Ice does not bend. So they move as pictures do that somebody turns over one after the other: each picture is a body of its own.
/// </summary>
internal static partial class Castle
{
    /// <summary>0 stands with the spear upright, 1 lowers it, 2 has it level, 3 is in the middle of a step, 4 has taken it, 5 draws back, 6 thrusts.</summary>
    internal const int Drills = 7; private const int FirstDrill = 13;
    /// <summary>Where they stand from the middle of the floor: a lane that one walks through to his seat. Four of them have a basin at their back.</summary>
    internal static readonly Vector3[] Watch = [new(-5.6f, 0, -9.0f), new(5.6f, 0, -9.0f), new(-5.6f, 0, -3.4f), new(5.6f, 0, -3.4f), new(-5.6f, 0, .4f), new(5.6f, 0, .4f), new(-5.6f, 0, 6.8f), new(5.6f, 0, 6.8f)];

    private static Pose Drill(int k) => k switch
    {
        0 => new(.87f, new(0, 0), .05f, new(.13f, .05f, .10f), new(-.13f, .05f, -.08f), new(-.20f, 1.38f, .30f), new(-.21f, .92f, .29f), Arms.Spear, new(0, 1, 0), .05f),
        1 => new(.85f, new(0, .06f), .20f, new(.14f, .05f, .22f), new(-.15f, .05f, -.16f), new(.06f, 1.42f, .46f), new(-.24f, .98f, .14f), Arms.Spear, new(.1f, .5f, 1), .05f),
        2 => new(.80f, new(0, .16f), .35f, new(.15f, .05f, .38f), new(-.16f, .05f, -.34f), new(.12f, 1.20f, .60f), new(-.25f, 1.06f, .02f), Arms.Spear, new(.1f, .1f, 1), .10f),
        3 => new(.86f, new(0, .20f), .10f, new(.12f, .05f, .02f), new(-.13f, .24f, .10f), new(.12f, 1.24f, .58f), new(-.25f, 1.10f, .02f), Arms.Spear, new(.1f, .1f, 1), .10f),
        4 => new(.79f, new(0, .20f), .05f, new(.15f, .05f, -.34f), new(-.16f, .05f, .40f), new(.12f, 1.20f, .60f), new(-.25f, 1.06f, .04f), Arms.Spear, new(.1f, .1f, 1), .10f),
        5 => new(.74f, new(0, -.04f), .55f, new(.15f, .05f, .42f), new(-.17f, .05f, -.42f), new(.10f, 1.22f, .38f), new(-.30f, 1.08f, -.24f), Arms.Spear, new(.1f, .1f, 1), .05f),
        _ => new(.66f, new(0, .46f), -.15f, new(.16f, .05f, .62f), new(-.16f, .10f, -.56f), new(.10f, 1.16f, .98f), new(-.10f, 1.06f, .48f), Arms.Spear, new(.05f, .1f, 1), -.15f)
    };
    private static readonly Lazy<House[]> Guards_ = new(() => [.. Enumerable.Range(0, Drills * 2).Select(i => new House("pass-castle-guard" + i, (m, fine, _) => { var man = new Man(0, 0, 0, FirstDrill + i % Drills, true, Captain: i >= Drills, Up: -Court); Soldier(m, fine, man, 71 + i / Drills); Rimed(m, new Snow(), man, 71 + i / Drills); }, 2.4f) { Casts = 0b0011, Joined = 0 })]);
    /// <summary>Where the spear lies in one picture of the drill: the end of the shaft, the way to the point, and how long shaft and blade are together.</summary>
    internal static (Vector3 End, Vector3 Way, float Long) Held(int drill)
    {
        var p = Drill(drill); var (_, up, across, _, neck) = Trunk(p); Vector3 Near(Vector3 h, int s) { var o = neck - up * .055f + across * (s * .185f * 1.08f); var d = h - o; return d.Length() > .57f ? o + Vector3.Normalize(d) * .57f : h; }
        Vector3 l = Near(p.HandL, 1), r = Near(p.HandR, -1), way = Vector3.Normalize(l - r); return (r - way * .85f, way, 3.3f + .34f);
    }
    /// <summary>One of them, in one picture of the drill.</summary>
    internal static House Guard(int drill, bool captain) => Guards_.Value[drill + (captain ? Drills : 0)];
}
