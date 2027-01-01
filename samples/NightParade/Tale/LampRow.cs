using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Seven stone lanterns beside the empty road between the doll bridge and the tunnel. Light one, and far away at the other end another one burns. Somebody comes towards you, lamp by lamp, and is shy:
/// whoever walks up to the other lights sees them go out. One is left in the middle. Light it yourself, or stand still beside it and wait.
/// Fact "lamprow": "mine" or "shared", and "emptied" once the oil is taken. From then on they burn every night.
/// </summary>
internal static class LampRow
{
    private const int Road = 8, Many = 7; private const float First = 372, Apart = 11, Shy = 7, Beside = 4.2f;
    private sealed class Now { public readonly int[] Whose = new int[Many]; public readonly float[] Burns = new float[Many]; public int Last = -1, Since, Still, Steps, Lure = -1; public bool Came; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    private static readonly Lazy<(Vector3 At, float Turn)[]> Each = new(() => [.. Enumerable.Range(0, Many).Select(k => { var at = Roadside.On(Road, First + k * Apart, k % 2 == 0 ? 3.3f : -3.3f); var to = Roadside.On(Road, First + k * Apart) - at; return (at, MathF.Atan2(to.X, to.Z)); })]);
    public static Vector3 Middle => Each.Value[Many / 2].At;
    internal static Vector3 At(int k) => Each.Value[k].At;
    internal static int Whose(ProjectGame w, int k) => Of(w).Whose[k];
    private static Vector3 Flame(int k) => Each.Value[k].At + new Vector3(0, 1.72f * Size(k), 0);
    private static float Size(int k) => .66f + .05f * (k * 5 % 3);
    private static bool Done(ProjectGame w) => w.Fact("lamprow") != "";
    /// <summary>In the morning people walk here, and by day one would not see the light at the other end.</summary>
    private static bool Empty(ProjectGame w) => w.Chapter == Chapter.Free && w.Rival == null && w.Hour is > 16.8f or < 5.3f;

    public static void Solids(Plan plan) { for (int k = 0; k < Many; k++) plan.Post(At(k), .42f * Size(k), 1.9f); }
    public static bool Stands(Vector3 at, float more) { foreach (var (p, _) in Each.Value) { float dx = at.X - p.X, dz = at.Z - p.Z; if (dx * dx + dz * dz < (.45f + more) * (.45f + more)) return true; } return false; }

    private static void Light(ProjectGame w, Now n, int k, int whose) { n.Whose[k] = whose; var from = w.Hunter.Eyes; float away = Vector3.Distance(from, Flame(k)); w.Cue("kindle", away < 14 ? Flame(k) : Vector3.Lerp(from, Flame(k), 14 / away), .8f); if (whose == 1) (n.Last, n.Since) = (k, 0); (n.Still, n.Steps) = (0, 0); }
    private static void Out(ProjectGame w, Now n, int k) { n.Whose[k] = 0; w.Cue("lamp-out", Flame(k), .5f); }
    private static int Dark(Now n) { int left = 0; for (int k = 0; k < Many; k++) if (n.Whose[k] == 0) left++; return left; }

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); bool done = Done(w), night = w.Hour is > 16.5f or < 6; for (int k = 0; k < Many; k++) n.Burns[k] += Math.Clamp((n.Whose[k] != 0 || done && night || n.Lure == k ? 1 : 0) - n.Burns[k], -.06f, .02f);
        if (done || w.Chapter != Chapter.Free) return; var h = w.Hunter; float middle = Far(h.Feet, Middle);
        if (!Empty(w) || middle > 150) { Array.Clear(n.Whose); (n.Last, n.Lure, n.Came, n.Still, n.Steps) = (-1, -1, false, 0, 0); return; }
        // The first one burns while one comes, and goes out before one is there.
        if (!n.Came) { int near = Far(h.Feet, At(0)) < Far(h.Feet, At(Many - 1)) ? 0 : Many - 1; n.Lure = near; if (Far(h.Feet, At(near)) < Shy || middle < 38) { n.Came = true; n.Lure = -1; w.Cue("lamp-out", Flame(near), .7f); } return; }
        if (n.Last < 0) return; n.Since++; int mine = 0, theirs = 0; foreach (int one in n.Whose) { if (one == 1) mine++; if (one == 2) theirs++; }
        for (int k = 0; k < Many; k++) if (n.Whose[k] == 2 && Far(h.Feet, At(k)) < Shy) Out(w, n, k);
        int left = Dark(n); if (left == 0) { w.Facts["lamprow"] = "mine"; w.Tell("The wick was already warm.", 220); return; }
        if (left > 1)
        {
            (n.Still, n.Steps) = (0, 0); if (theirs >= mine || n.Since < 140) return;
            int far = -1; float most = 17; for (int k = 0; k < Many; k++) if (n.Whose[k] == 0 && Far(h.Feet, At(k)) is var d && d > most) (far, most) = (k, d); if (far >= 0) { Light(w, n, far, 2); n.Since = 0; } return;
        }
        // One is left, and whoever stands still beside it hears the other one come. Every step of yours sends them back.
        int last = Array.IndexOf(n.Whose, 0); if (theirs == 0 || Far(h.Feet, At(last)) > Beside || Far(h.Feet, h.FeetBefore) > .006f) { (n.Still, n.Steps) = (0, 0); return; }
        n.Still++; if (n.Still >= 110 && n.Still % 36 == 0 && n.Steps < 7) { int from = Array.FindIndex(n.Whose, one => one == 2); var way = Unit(Flat(At(from) - At(last))); w.Cue("step-behind", Ground.On(At(last) + Scale(way, 10 - 1.25f * n.Steps)), .5f + .07f * n.Steps); n.Steps++; }
        if (n.Still > 410) { Light(w, n, last, 2); w.Facts["lamprow"] = "shared"; }
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; var n = Of(w); var feet = w.Hunter.Feet;
        if (w.Fact("lamprow") == "shared" && Far(feet, Middle) < 5 && Each.Value.MinBy(e => Far(e.At, feet)).At is var by)
            yield return new("lamprow.oil", by + new Vector3(0, .95f, 0), "Take the bowl that is still full", g => { g.Facts["lamprow"] = "emptied"; Reasons.Oil(g); }) { Reach = 2.9f };
        if (Done(w) || !Empty(w) || !n.Came) yield break;
        for (int k = 0; k < Many; k++) if (n.Whose[k] == 0 && Far(feet, At(k)) < 5) { int one = k; yield return new("lamprow.light", Flame(k) - new Vector3(0, .1f, 0), "Light the lantern", g => Light(g, n, one, 1)) { Reach = 2.9f }; }
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); float dark = Math.Clamp(Homestead.Glow(canvas), .35f, 1.4f);
        for (int k = 0; k < Many; k++)
        {
            var (at, turn) = Each.Value[k]; float size = Size(k), burns = n.Burns[k] * (.93f + .07f * MathF.Sin(canvas.Time * 7.3f + k * 2)); if (!canvas.Sees(at + new Vector3(0, size, 0), 2, 240)) continue;
            Landmarks.Toro.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), copy: 60 + k, light: .08f + 1.9f * burns * dark);
            if (burns > .05f) { /* From the other end it still has to be seen. */ canvas.Glow(Flame(k), (.07f + .0085f * MathF.Max(0, Vector3.Distance(canvas.Eye, at) - 12)) * burns); if (Vector3.Distance(canvas.Eye, at) < 90) canvas.Lights.Add(LocalLight.Point(Flame(k) + new Vector3(0, .2f, 0), new Vector3(1, .58f, .25f) * (2.4f * burns * dark), 9, false) with { Falloff = 1.4f }); }
        }
        if (w.Fact("lamprow") is "shared" or "emptied") Bowls.Draw(canvas, Matrix4x4.CreateRotationY(Each.Value[Many / 2].Turn) * Matrix4x4.CreateTranslation(Middle));
    }
    private static readonly House Bowls = new("lamprow-bowls", (m, _, _) => { foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Bowl, new(s * .11f, .02f, .62f), [new(.03f, 0), new(.055f, .015f), new(.08f, .05f), new(.074f, .05f), new(.045f, .018f), new(0, .016f)], new(.8f, .78f, .72f), 20, null, .002f); }, .5f);
    public static IEnumerable<Action> Parts() { yield return () => { while (Landmarks.Toro.Ahead()) { } }; yield return () => { while (Bowls.Ahead()) { } }; }

    /// <summary>lamprow:road comes upon them, :one has the first two burning, :met has three burning on each side, and :shared is after it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "road"; var n = Of(w); float s = First + 3 * Apart - 4; if (word == "road") s = First - 32; else n.Came = true;
        if (word == "met") { for (int k = 0; k < Many; k++) n.Whose[k] = k < 3 ? 1 : k > 3 ? 2 : 0; n.Last = 2; } if (word == "one") { (n.Whose[0], n.Whose[6]) = (1, 2); n.Last = 0; s = First - 3; } if (word == "shared") w.Facts["lamprow"] = "shared";
        var from = Roadside.On(Road, s); var d = Roadside.On(Road, s + 6) - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
