using System.Numerics;
using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The half second before a blow, which the hands have from Satori (<see cref="Hands"/>). A foe says how soon its blow is there (<see cref="Foe.Soon"/>), and at half a second, always at the same distance in time, one knows it.
/// Given: one hears it, from where it comes, also in the dark and from behind. Taken: one sees it with one eye. It hurts, and the guard may come a little earlier than otherwise. Bound: one sees it, as ink, and nothing more.
/// </summary>
internal static class HalfSecond
{
    /// <summary>How many ticks before it lands, and from how far away.</summary>
    public const int Early = 30; private const float Hears = 9, Hurts = 1.5f, Spares = 25; private const int Wider = 4, Stays = 46;
    private sealed class Now { public readonly HashSet<Foe> Told = []; public int Since = 999; public Vector3 From; public int Many; public Foe? Who; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>It came out of the scroll itself and shows it, see <see cref="Called"/>: twice as early, and the guard may come earlier still.</summary>
    private const int Twice = 56, Widest = 8;
    public static bool Has(ProjectGame w) => Hands.Has(w, "half") || Called.Sees(w); private static string How(ProjectGame w) => Called.Sees(w) ? "bound" : Hands.How_(w, "half");
    /// <summary>Who strikes next, as far as one knows it now, or nobody.</summary>
    public static Foe? Knows(ProjectGame w) => Has(w) && Games.TryGetValue(w, out var n) && n.Who is { Here: true, Soon: >= 0 } who ? who : null;
    /// <summary>How many blows one has known. For the tests.</summary>
    public static int Many(ProjectGame w) => Games.TryGetValue(w, out var n) ? n.Many : 0;
    /// <summary>By how many ticks the guard may come earlier against a blow that was seen.</summary>
    public static int Window(ProjectGame w) => Called.Sees(w) ? Widest : Hands.How_(w, "half") == "taken" && Games.TryGetValue(w, out var n) && n.Since < Early + 12 ? Wider : 0;

    public static void Tick(ProjectGame w)
    {
        if (!Has(w)) return; var n = Of(w); n.Since++; var h = w.Hunter; string how = How(w); int early = Called.Sees(w) ? Twice : Early;
        foreach (var foe in w.Foes)
        {
            int soon = foe.Here ? foe.Soon : -1; if (soon < 0) { n.Told.Remove(foe); continue; } if (soon > early || Far(foe.Feet, h.Feet) > Hears || !n.Told.Add(foe)) continue;
            (n.Since, n.From, n.Who) = (0, foe.Heart, foe); n.Many++; if (how == "given") { w.Cue("half-heard", h.Eyes + Scale(Unit(foe.Heart - h.Eyes), 1.6f), 1); continue; }
            w.Cue("half-seen", h.Eyes, how == "taken" ? 1 : .6f); if (how == "taken") h.Pains(Hurts, Spares);
        }
    }

    // ---- One sees it: a stroke of ink from there to here, in one eye, and then it has never been.
    private static readonly Mantis.Rendering.PuffField Puffs = new(90, new Mantis.Rendering.PuffStyle { Erosion = .55f, Translucency = .2f, Billows = 1.1f });
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        string how = How(w); if (how is "" or "given" || !Games.TryGetValue(w, out var n) || n.Since > Stays) return; Puffs.Clear(); float t = n.Since + canvas.Blend; var from = n.Who?.Heart ?? n.From; var right = Vector3.Normalize(Vector3.Cross(canvas.Front, Vector3.UnitY)); var up = Vector3.Cross(right, canvas.Front);
        // It ends before the left eye. Whoever does not look there sees it at the rim.
        var to = canvas.Eye + canvas.Front * .55f - right * .20f - up * .02f; var way = from - to; float far = way.Length(); if (Vector3.Dot(way, canvas.Front) < .2f) { var side = Vector3.Dot(way, right) < 0 ? -right : right; from = canvas.Eye + canvas.Front * .50f + side * 1.1f + up * .25f; to = canvas.Eye + canvas.Front * .60f - right * .10f; }
        var ink = how == "taken" ? new Vector3(.16f, .012f, .010f) : new Vector3(.010f, .010f, .014f);
        for (int i = 0; i < 84; i++)
        {
            float s = i / 83f, come = Math.Clamp((t - s * 9) / 4, 0, 1), go = 1 - Math.Clamp((t - 24 - s * 10) / 12, 0, 1); if (come * go <= 0) continue; var p = Vector3.Lerp(from, to, s) + up * (.34f * MathF.Sin(s * MathF.PI) * MathF.Min(1, far / 3)) + right * .03f * Homes.Maker.Wave(s * 6, 1, 3701);
            float size = float.Lerp(.075f, .022f, s) * MathF.Min(1.5f, .5f + far / 4) * (.6f + .7f * MathF.Sin(s * MathF.PI)); Puffs.Add(new Mantis.Rendering.Puff(p, size, ink, .85f * come * go, Homes.Maker.Dice(i + 840), 0, .15f + .7f * (1 - go), canvas.Time));
        }
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
    }
}

internal sealed partial class Hunter
{
    /// <summary>It hurts, and it kills nobody.</summary>
    internal void Pains(float much, float spares) { if (Health > spares) Health = MathF.Max(spares, Health - much); Shake = MathF.Max(Shake, .25f); }
}
