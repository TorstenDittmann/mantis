using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Pass;

/// <summary>
/// Everybody's breath smokes in the cold. Yours is a cloud that stays where you have breathed it out, and in still air it stays for long. In the night in which somebody walks through Yunomori
/// who sees nothing but warmth, one can hold it: whoever goes low is quiet. After six seconds it comes out by itself, and the longer it was held, the larger is the cloud.
/// </summary>
internal static class Breath
{
    internal sealed class Cloud(Vector3 at, Vector3 way, long tick, float much) { public readonly Vector3 At = at, Way = way; public readonly long Tick = tick; public readonly float Much = much; public long Froze = -1; }
    private sealed class Now { public readonly List<Cloud> Clouds = []; public int Waits = 120, Held, Spent, Count; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());

    /// <summary>How long one can hold it, in ticks, and how large the last cloud of somebody is who has held it so long.</summary>
    public const int Most = 360; public const float Large = 3;
    private const int Falls = 110;
    private static float Life(ProjectGame w) => 110 + 330 * ColdWater.Calm(w);
    /// <summary>For how many ticks you have been holding it.</summary>
    public static int Held(ProjectGame w) => Of(w).Held;
    /// <summary>Whether one has to breathe for a moment before one can hold it again.</summary>
    public static bool Spent(ProjectGame w) => Of(w).Spent > 0;
    /// <summary>You breathe out now.</summary>
    public static void Out(ProjectGame w, float much) { var n = Of(w); n.Waits = 200; n.Held = 0; n.Count++; var h = w.Hunter; n.Clouds.Add(new(h.Eyes - new Vector3(0, .10f, 0) + Scale(h.Sight, .22f), h.Sight, w.Tick, much)); }
    /// <summary>Other people breathe out too, and theirs hangs there as white.</summary>
    public static void Others(ProjectGame w, Vector3 at, Vector3 way, float much) => Of(w).Clouds.Insert(0, new(at, way, w.Tick, much));
    /// <summary>The middle of the last cloud, if it still stands in the air.</summary>
    public static Vector3? Last(ProjectGame w) => Of(w).Clouds is { Count: > 0 } all ? Middle(all[^1], 40) : null;
    /// <summary>How often you have breathed out here, and how large the last cloud was.</summary>
    public static int Count(ProjectGame w) => Of(w).Count; public static float Much(ProjectGame w) => Of(w).Clouds is { Count: > 0 } all ? all[^1].Much : 0;
    /// <summary>All clouds that still hang there, and how warm each is.</summary>
    public static IEnumerable<(Vector3 At, float Warm, Cloud Of)> Hanging(ProjectGame w) { float life = Life(w); foreach (var c in Of(w).Clouds) if (c.Froze < 0) yield return (Middle(c, w.Tick - c.Tick), c.Much * (1 - (w.Tick - c.Tick) / life), c); }
    /// <summary>Everything that hangs near this place becomes snow and falls. Returns how large the largest cloud was.</summary>
    public static float Freeze(ProjectGame w, Vector3 at, float round) { float most = 0; foreach (var (middle, _, c) in Hanging(w)) if (Far(middle, at) < round) { c.Froze = w.Tick; most = MathF.Max(most, c.Much); } return most; }
    private static Vector3 Middle(Cloud c, float age) => c.At + Scale(c.Way, .75f * (1 - MathF.Exp(-age / 26)));

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); float life = Life(w); n.Clouds.RemoveAll(c => w.Tick - c.Tick > life || c.Froze >= 0 && w.Tick - c.Froze > Falls); if (Skies.Air.Over(w, w.Hunter.Feet).White < .5f && !Tale.Parade.Cold(w) || w.Reading) return; var h = w.Hunter;
        if (n.Spent > 0) n.Spent--;
        if ((ColdWater.Hunts(w) || Tale.Parade.Cold(w)) && h.Crouched && n.Spent == 0 && h.Act is not (Blade.Act.Down or Blade.Act.Thrown or Blade.Act.Reel))
        {
            if (++n.Held == 1) w.Cue("breath-hold", h.Eyes, 1); if (n.Held > Most * .7f) h.Shake = MathF.Max(h.Shake, .5f * (n.Held - Most * .7f) / (Most * .3f));
            if (n.Held >= Most) { Out(w, Large); n.Spent = 150; w.Cue("breath-burst", h.Eyes, 1); } return;
        }
        if (n.Held > 0) { float part = n.Held / (float)Most; Out(w, .7f + (Large - .7f) * part); n.Spent = (int)(20 + 90 * part); w.Cue("breath-let", h.Eyes, .6f + .4f * part); return; }
        // Whoever has run breathes twice as fast.
        float quick = 1 + 1.1f * h.Noise; n.Waits -= w.Tick % 2 == 0 ? (int)(quick * 2) : 0; if (n.Waits <= 0) Out(w, .7f + .3f * h.Noise);
    }

    private static readonly PuffField Puffs = new(260, new PuffStyle { Erosion = .5f, Translucency = .85f, Billows = 1.5f, Strokes = 1 });
    private static readonly Vector3 White = new(.62f, .73f, .88f);
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        Puffs.Clear(); float still = ColdWater.Calm(w), life = Life(w);
        foreach (var c in Of(w).Clouds)
        {
            float age = w.Tick - c.Tick + canvas.Blend; if (age < 0) continue; float part = age / life; var side = Unit(Cross(c.Way, Vector3.UnitY)); float froze = c.Froze < 0 ? 0 : Math.Clamp((w.Tick - c.Froze + canvas.Blend) / Falls, 0, 1);
            int many = 14 + (int)(8 * MathF.Max(0, c.Much - 1)); for (int i = 0; i < many; i++)
            {
                float own = Math.Clamp((age - i * 22.4f / many) / 60, 0, 1), a = Homes.Maker.Dice(i + (int)(c.Tick % 97)) - .5f, b = Homes.Maker.Dice(i * 3 + 7) - .5f; if (own <= 0) continue; float wide = own * (.13f + .12f * still) * c.Much;
                var p = Middle(c, age * (.6f + .8f * Homes.Maker.Dice(i + 40))) + side * (a * 2 * wide) + new Vector3(0, b * 1.5f * wide + (1 - still) * (.12f * part - .21f), 0) + side * ((1 - still) * .16f * part); float far = Vector3.Distance(p, canvas.Eye);
                // On an ordinary way it comes from the mouth, under what one looks at, and drifts off to the side. Only where somebody hunts for it does it stand before the eyes.
                float seen = (.046f + .129f * still) * MathF.Min(1.4f, c.Much) * Easing.Smooth(Math.Clamp(own * 5, 0, 1)) * Easing.Smooth(Math.Clamp((1 - part) * 1.8f, 0, 1)) * Math.Clamp((far - .18f) / .35f, 0, 1);
                // Where her hands close, it falls down as snow: small, white, and faster and faster.
                if (froze > 0) { float drop = froze * (.7f + .6f * Homes.Maker.Dice(i + 70)); p.Y -= 1.9f * drop * drop; for (int k = 0; k < 3; k++) { var bit = p + new Vector3(Homes.Maker.Dice(i * 5 + k) - .5f, Homes.Maker.Dice(i * 7 + k) - .5f, Homes.Maker.Dice(i * 11 + k) - .5f) * (.5f * wide + .12f); Puffs.Add(new Puff(bit, .035f + .02f * k, new(.86f, .90f, .96f), .55f * Easing.Smooth((1 - froze) * 2), a + .5f, 0, .1f, canvas.Time - age / 60, .03f)); } seen *= 1 - Easing.Smooth(froze * 3); }
                if (seen > .004f) Puffs.Add(new Puff(p, (.09f + .26f * own) * (.7f + .5f * MathF.Min(1.8f, c.Much)), White, seen, a + .5f, 0, .2f + .6f * part, canvas.Time - age / 60, .4f));
            }
        }
        // The old man breathes every four seconds. The child beside him does not, and nobody tells you.
        if (Yunomori.Outside(w) && !Footbath.Isaku(w)) Other(canvas, Yunomori.Isaku + new Vector3(0, 1.42f, 0), Vector3.Normalize(new Vector3(.6f, -.1f, .75f)), 0);
        if (Bathers.Stokes(w)) Other(canvas, Bathers.Stoker + new Vector3(0, 1.50f, -.12f), Vector3.Normalize(new Vector3(-.05f, -.12f, -1)), 80);
        if (Fishing.Here(w)) Other(canvas, Fishing.Mouth, Fishing.Out, 40);
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
    }
    private static void Other(Canvas canvas, Vector3 mouth, Vector3 way, int seed)
    {
        if (!canvas.Sees(mouth, 1, 30)) return; float t = canvas.Time % 4.1f / 1.7f; if (t >= 1) return;
        for (int i = 0; i < 8; i++) { float own = Math.Clamp(t * 1.4f - i * .05f, 0, 1), a = Homes.Maker.Dice(i + seed + 60) - .5f; if (own is <= 0 or >= 1) continue; Puffs.Add(new Puff(mouth + way * (.12f + .42f * own) + new Vector3(a * .16f * own, .12f * own * own, 0), .06f + .24f * own, White, .16f * Easing.Smooth(own * 6) * Easing.Smooth((1 - own) * 1.6f), a + .5f, 0, .2f + .7f * own, canvas.Time - own, .3f)); }
    }
}
