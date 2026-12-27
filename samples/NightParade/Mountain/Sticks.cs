using System.Numerics;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Mountain;

/// <summary>
/// Two racks for walking sticks on the way up from the first gate. Whoever goes up takes one at the first bend, and whoever comes down puts it back. The lower rack is empty, but for one that is too short for
/// anybody but a child. At the second bend, where it gets too steep for sticks, stand all the others. Nobody says anything about it.
/// </summary>
internal static class Sticks
{
    private const int Road = 10; private const float Wide = 2.5f;
    private static float Dice(int i, uint of) => Maker.Dice(i, of);
    private static (Vector3 At, float Turn) Beside(float s, float off) { var at = Roadside.On(Road, s, off); var to = Roadside.On(Road, s) - at; return (at, Atan2(to.X, to.Z)); }
    private static readonly Lazy<(Vector3 At, float Turn)[]> Racks = new(() => [Beside(218, 2.5f), Beside(331, -2.4f)]);
    public static Vector3 Middle => Racks.Value[0].At;
    private static Matrix4x4 Place((Vector3 At, float Turn) of) => Matrix4x4.CreateRotationY(of.Turn) * Matrix4x4.CreateTranslation(of.At);

    // The bar in which they lean has a notch for each, forty of them, and hands have worn every one.
    private const int Notches = 40; private static float Notch(int i) => -Wide / 2 + .12f + (Wide - .24f) * (i + .5f) / Notches;
    private static readonly House Rack = new("mountain-rack", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Damp, new(s * Wide / 2, -.5f, 0), new(s * (Wide / 2 - .02f), 1.46f, -.04f), .068f, .056f, new(.015f * s, 0, .01f), null, .05f, 12); m.Log(Looks.Damp, new(s * Wide / 2, -.4f, .52f), new(s * Wide / 2, .17f, .50f), .055f, .050f, default, null, .05f, 10); m.Timber(Looks.Damp, new(s * (Wide / 2 - .01f), 1.36f, -.42f), new(s * (Wide / 2 - .01f), 1.50f, .40f), .07f, .06f, Vector3.UnitX); }
        m.Timber(Looks.Cedar, new(-Wide / 2 - .10f, .90f, .02f), new(Wide / 2 + .10f, .89f, .02f), .085f, .055f, Vector3.UnitZ, new(.75f, .70f, .64f)); m.Log(Looks.Damp, new(-Wide / 2 - .08f, .13f, .50f), new(Wide / 2 + .08f, .12f, .50f), .045f, .042f, new(0, -.01f, 0), null, .04f, 10);
        for (int i = 0; i <= Notches; i++) { float x = -Wide / 2 + .12f + (Wide - .24f) * i / Notches; fine.Log(Looks.Hinoki, new(x, .905f, .05f), new(x + .004f, .895f, .135f), .011f, .008f, default, new(.52f, .44f, .36f), .02f, 7); }
        // A narrow roof of boards keeps the rain off the handles. One board has slipped.
        for (int i = 0; i < 9; i++) { float x = -Wide / 2 - .12f + (i + .5f) * (Wide + .24f) / 9, slip = i == 6 ? .11f : .02f * Dice(i, 3401); m.Timber(Looks.Shingle, new(x, 1.39f + .004f * (i % 2), -.50f + slip), new(x + (i == 6 ? .04f : 0), 1.565f + .004f * (i % 2), .50f + slip), (Wide + .24f) / 9 + .012f, .022f, Vector3.UnitX, new Vector3(.62f + .25f * Dice(i, 3402)), .003f); }
        foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Field, new(s * (Wide / 2 + .14f), .02f, .1f), new(.26f, .15f, .22f), s, .8f, new(.55f, .58f, .5f));
        foreach (int s in (int[])[-1, 1]) m.Lash(Looks.Rope, new(s * (Wide / 2 - .01f), .895f, 0), Vector3.UnitY, .062f, .008f, 4);
    }, 2.2f);

    /// <summary>One stick: it stands behind the lower log and leans in its notch.</summary>
    private static void Stick(Maker m, Maker fine, float x, float long_, int k)
    {
        float old = Dice(k, 3410), thick = .0125f + .006f * Dice(k, 3411), lean = .03f * (Dice(k, 3412) - .5f); Vector3 foot = new(x + lean, .02f, .44f - .02f * Dice(k, 3413)), way = Vector3.Normalize(new Vector3(x, .93f, .085f) - foot), top = foot + way * long_; var tint = Vector3.Lerp(new(1.0f, .82f, .60f), new(.42f, .43f, .40f), old);
        m.Log(old > .8f ? Looks.Damp : Looks.Hinoki, foot, top, thick * 1.05f, thick * .95f, new(.012f * (Dice(k, 3414) - .5f), 0, .012f * Dice(k, 3415)), tint, .05f, 8);
        switch (k % 6)
        {
            case 0: m.Stone(Looks.Hinoki, top, new(thick * 4.2f, thick * 3.4f, thick * 3.8f), k, .3f, tint * .8f, 12); break; // a root for a handle, polished by a palm
            case 1: case 4: fine.Lash(k % 4 == 1 ? Looks.Dyed : Looks.Indigo, top - way * .16f, way, thick, .0045f, 9); break;
            case 2: m.Log(Looks.Hinoki, top - way * .02f, top + new Vector3(.09f, .025f, .01f), thick * .9f, thick * .7f, default, tint, .05f, 7); break;
            case 3: fine.Lash(Looks.Hemp, top - way * .10f, way, thick, .004f, 6); fine.Tube(Looks.Red, [top - way * .13f + new Vector3(.02f, 0, .02f), top - way * .16f + new Vector3(.024f, 0, .026f)], t => .010f, null, 9, caps: true); break; // a bell without a clapper
        }
    }
    // The one that is left below reaches a grown person to the hip, and somebody has cut a dog into its handle.
    private static readonly House Child = new("mountain-stick-child", (m, fine, _) => { float x = Notch(33); Stick(m, fine, x, 1.02f, 13); fine.Lash(Looks.Dyed, new(x, .82f, .125f), Vector3.UnitY, .015f, .005f, 5); }, 1.4f);
    private static readonly House All = new("mountain-sticks", (m, fine, _) =>
    {
        for (int i = 0; i < Notches; i++) if (i != 33) Stick(m, fine, Notch(i), 1.22f + .30f * Dice(i, 3420), i);
        // There was no room left in it, so the last ones lean at its side and lie before it.
        for (int i = 0; i < 6; i++) { float x = Wide / 2 + .16f + .07f * i, z = .30f - .04f * i; m.Log(Looks.Hinoki, new(x + .10f, .02f, z), new(Wide / 2 + .03f + .012f * i, 1.18f + .05f * Dice(i, 3421), -.02f + .03f * i), .015f, .013f, new(.01f, 0, 0), Vector3.Lerp(new(1, .82f, .6f), new(.5f, .5f, .46f), Dice(i, 3422)), .05f, 8); }
        for (int i = 0; i < 4; i++) { float a = .25f * (Dice(i, 3423) - .5f); m.Log(Looks.Damp, new(-.9f + .2f * i, .035f + .02f * i, .78f + .05f * i), new(.45f + .22f * i, .035f + .012f * i, .78f + a + .05f * i), .016f, .014f, default, new(.7f, .7f, .62f), .05f, 8); }
    }, 2.2f) { Plain = 8 };

    public static IEnumerable<Action> Parts() { foreach (var h in (House[])[Rack, Child, All]) yield return () => { while (h.Ahead()) { } }; }
    public static void Solids(Plan plan) { foreach (var (at, turn) in Racks.Value) plan.Box(at + Vector3.Transform(new Vector3(0, 0, .22f), Matrix4x4.CreateRotationY(turn)), new(Wide + .3f, 1.5f, .62f), turn, new(1, 1, 1, 0)); }
    public static bool Stands(Vector3 p, float more) { foreach (var (at, _) in Racks.Value) { float dx = p.X - at.X, dz = p.Z - at.Z, r = 1.5f + more; if (dx * dx + dz * dz < r * r) return true; } return false; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        for (int i = 0; i < 2; i++) { var rack = Racks.Value[i]; if (!canvas.Sees(rack.At, 2.5f, 190)) continue; var at = Place(rack); Rack.Draw(canvas, at, copy: i); (i == 0 ? Child : All).Draw(canvas, at); }
    }

    /// <summary>sticks:low and sticks:high, from a few steps below.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        var (to, _) = Racks.Value[words.Length > 1 && words[1] == "high" ? 1 : 0]; var from = Roadside.On(Road, Roadside.Along(Road, to).S - 3.4f, 0); var d = to - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
