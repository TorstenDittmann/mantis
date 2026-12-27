using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// On the road down to the reed ferry, far from any water, a boat stands on four posts with its keel to the sky, and below it is a bench. A mother has carried it up here, so that nobody can go out in it.
/// One can sit under it until the rain stops. Whoever sits there at night in the rain hears that somebody else would like to have it back.
/// </summary>
internal static class Keel
{
    private const int Road = 3; private const float High = 1.78f, Rail = .58f;
    private sealed class Now { public bool Sits; public int Since, Raps; public Vector3 Stood; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>Beside the road, about in the middle of the long walk, where the land is most level.</summary>
    private static readonly Lazy<(Vector3 At, float Turn)> Place = new(() =>
    {
        float middle = Roadside.Along(Road, new(-178, 0, 190)).S, best = middle, least = 1e9f, side = 1; foreach (int k in (int[])[-1, 1]) for (float s = middle - 22; s <= middle + 22; s += 2) { float y = Roadside.On(Road, s).Y, steep = 0; foreach (float a in (float[])[-3, 0, 3]) foreach (float o in (float[])[2.6f, 4.2f]) steep += MathF.Abs(Roadside.On(Road, s + a, k * o).Y - y); if (steep < least) (least, best, side) = (steep, s, k); }
        var at = Roadside.On(Road, best, side * 3.3f); var to = Roadside.On(Road, best) - at; return (at, MathF.Atan2(to.X, to.Z));
    });
    public static Vector3 At => Place.Value.At;
    /// <summary>In its own numbers: x along the boat, z to the road.</summary>
    private static Matrix4x4 Set => Matrix4x4.CreateRotationY(Place.Value.Turn) * Matrix4x4.CreateTranslation(At);
    private static Vector3 On(float x, float y, float z) => Vector3.Transform(new(x, y, z), Set);
    private static float Low(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - At.Y; }

    private static readonly Look Mossy = new("loam", new Wear(.2f, 0, 1) { Uneven = .8f, Tint = new(.09f, .13f, .045f, .7f) });
    private static readonly House Made = new("coast-keel", (m, fine, _) =>
    {
        var was = m.At; var fines = fine.At; var turned = Matrix4x4.CreateRotationZ(MathF.PI) * Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, High + Rail, 0); m.At = turned * was; fine.At = turned * fines; Boat.Build(m, fine, 0, false, scoop: false); m.At = was; fine.At = fines;
        // Two beams under the rail, four posts, and a rope over all of it, because it is windy up here.
        foreach (float x in (float[])[-1.55f, 1.25f])
        {
            m.Log(Looks.Damp, new(x, High - .05f, -.95f), new(x + .04f, High - .05f, .95f), .058f, .050f, new(0, .015f, 0), null, .04f, 12);
            foreach (int s in (int[])[-1, 1]) { float z = s * .74f; m.Log(Looks.Damp, new(x, Low(x, z) - .4f, z * 1.05f), new(x + .02f, High - .08f, z), .072f, .060f, new(.02f * s, 0, .015f), null, .05f, 12); fine.Lash(Looks.Rope, new(x + .02f, High - .06f, z), Vector3.UnitY, .064f, .009f, 3); m.Stone(Looks.Field, new(x + .1f, Low(x, z) + .02f, z * 1.12f), new(.34f, .16f, .28f), x + z, .7f, new(.62f), 12); }
        }
        // The bench: one plank of the same boat, dark from people who have waited here.
        foreach (float x in (float[])[-.95f, .85f]) m.Stone(Looks.Field, new(x, Low(x, -.28f) + .14f, -.28f), new(.34f, .52f, .32f), x * 3, .5f, new(.7f), 14);
        m.Timber(Boat.Hull, new(-1.35f, .43f, -.28f), new(1.28f, .43f, -.28f), .33f, .045f, Vector3.UnitZ, new(.85f, .80f, .74f), .006f);
        // The oar lies across the beams, and the rope of the anchor is still tied to its stone.
        m.Log(Looks.Smoked, new(-2.0f, High + .03f, .42f), new(1.75f, High + .03f, .36f), .028f, .024f, default, null, .02f, 10); m.Stone(Looks.Granite, new(1.95f, Low(1.95f, .35f) + .12f, .35f), new(.32f, .30f, .27f), 1, .4f, null, 14); fine.Lash(Looks.Rope, new(1.95f, Low(1.95f, .35f) + .16f, .35f), Vector3.UnitX, .165f, .012f, 2);
        // Moss on the side that never dries.
        for (int i = 0; i < 26; i++) { float x = -2.7f + 5.2f * Maker.Dice(i, 1601), z = -.10f - .42f * Maker.Dice(i, 1602); m.Stone(Mossy, new(x, High + Rail - .015f - .50f * MathF.Max(0, -z - .30f), z), new(.16f + .24f * Maker.Dice(i, 1603), .035f, .10f + .14f * Maker.Dice(i, 1604)), i, .8f, null, 10); }
    }, 3.8f);
    internal static IEnumerable<Action> Parts() { yield return () => { while (Made.Ahead()) { } }; }

    internal static void Solids(Plan plan) { foreach (float x in (float[])[-1.55f, 1.25f]) foreach (int s in (int[])[-1, 1]) plan.Post(On(x, 0, s * .76f), .10f, High); plan.Box(On(0, .22f, -.28f), new(2.6f, .46f, .33f), Place.Value.Turn, default); plan.Box(On(0, High + .32f, 0), new(6.0f, .5f, 1.15f), Place.Value.Turn, default); }
    internal static bool Stands(Vector3 p, float more) { float x = p.X - At.X, z = p.Z - At.Z, far = 3.5f + 1.5f * more; if (x * x + z * z > far * far) return false; var d = Vector3.Transform(p, Matrix4x4.CreateTranslation(-At) * Matrix4x4.CreateRotationY(-Place.Value.Turn)); return MathF.Abs(d.X) < 2.4f + more && MathF.Abs(d.Z) < 1.0f + more; }

    internal static void Tick(ProjectGame w)
    {
        var n = Games.GetValue(w, _ => new()); if (!n.Sits) return; var h = w.Hunter; n.Since++; bool night = w.Hour is > 19 or < 5, wet = Skies.Air.Over(w, At).Rain > .15f;
        // It knocks from above, on the bottom, where the water used to be.
        if (night && wet && w.Fact("keel.knocks") == "" && n.Since > 9 * 60 && Lend.Done(w) == "") { if (n.Raps++ % 41 == 0) w.Cue("hull-knock", On(-.4f, High + Rail, 0), .9f); if (n.Raps > 41 * 2) { w.Facts["keel.knocks"] = "1"; w.Tell("It came from above. There is no water for a long way.", 260); } }
        if (h.Wants && n.Since > 40 || w.Chapter != Chapter.Free || w.Rival != null) { n.Sits = false; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = n.Stood; w.Dog.Leave(); }
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, At) > 5 || Games.GetValue(w, _ => new()) is not { Sits: false } n) yield break;
        yield return new("keel.sit", On(0, .45f, -.28f), "Sit down under the boat", g => { var h = g.Hunter; (n.Sits, n.Since, n.Raps, n.Stood) = (true, 0, 0, h.Feet); h.Seated = true; h.Low = .72f; h.Feet = h.FeetBefore = On(0, .43f, -.28f); h.Face(On(0, 1.3f, 12)); g.Dog.Visit(Ground.On(On(-.9f, 0, .75f)), On(-.9f, 0, 9)); g.Cue("cloth", h.Feet, .5f); }) { Reach = 2.5f };
        yield return new("keel.read", On(1.27f, High - .02f, .30f), "Read what is cut into the beam", g => { g.Facts["keel.read"] = "1"; g.Tell("“He is angry with me. He is alive.”", 300); }) { Reach = 2.3f };
    }
    internal static void Draw(Canvas canvas, ProjectGame w) { if (canvas.Sees(At, 4, 190)) Made.Draw(canvas, Set); }
    /// <summary>keel:road, as one comes down from the red country.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words) { float s = Roadside.Along(Road, At).S; var from = Roadside.On(Road, s - 9, 0); var d = At - from; return (from, Math.Atan2(-d.X, -d.Z)); }
}
