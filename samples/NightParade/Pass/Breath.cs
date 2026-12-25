using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Pass;

/// <summary>Everybody's breath smokes in the cold. Yours is a cloud that stays where you have breathed it out, and in still air it stays for long.</summary>
internal static class Breath
{
    private readonly record struct Cloud(Vector3 At, Vector3 Way, long Tick, float Much);
    private sealed class Now { public readonly List<Cloud> Clouds = []; public int Waits = 120; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());

    private static float Life(ProjectGame w) => 110 + 330 * ColdWater.Still(w);
    /// <summary>You breathe out now.</summary>
    public static void Out(ProjectGame w, float much) { var n = Of(w); n.Waits = 200; var h = w.Hunter; n.Clouds.Add(new(h.Eyes - new Vector3(0, .10f, 0) + Scale(h.Sight, .22f), h.Sight, w.Tick, much)); }
    /// <summary>The middle of the last cloud, if it still stands in the air.</summary>
    public static Vector3? Last(ProjectGame w) => Of(w).Clouds is { Count: > 0 } all ? Middle(all[^1], 40) : null;
    private static Vector3 Middle(Cloud c, float age) => c.At + Scale(c.Way, .75f * (1 - MathF.Exp(-age / 26)));

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); float life = Life(w); n.Clouds.RemoveAll(c => w.Tick - c.Tick > life); if (Skies.Air.Over(w, w.Hunter.Feet).White < .5f || w.Reading) return;
        // Whoever has run breathes twice as fast.
        float quick = 1 + 1.1f * w.Hunter.Noise; n.Waits -= w.Tick % 2 == 0 ? (int)(quick * 2) : 0; if (n.Waits <= 0) Out(w, .7f + .3f * w.Hunter.Noise);
    }

    private static readonly PuffField Puffs = new(160, new PuffStyle { Erosion = .5f, Translucency = .85f, Billows = 1.5f });
    private static readonly Vector3 White = new(.70f, .74f, .80f);
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        Puffs.Clear(); float still = ColdWater.Still(w), life = Life(w);
        foreach (var c in Of(w).Clouds)
        {
            float age = w.Tick - c.Tick + canvas.Blend; if (age < 0) continue; float part = age / life; var side = Unit(Cross(c.Way, Vector3.UnitY));
            for (int i = 0; i < 14; i++)
            {
                float own = Math.Clamp((age - i * 1.6f) / 60, 0, 1), a = Homes.Maker.Dice(i + (int)(c.Tick % 97)) - .5f, b = Homes.Maker.Dice(i * 3 + 7) - .5f; if (own <= 0) continue; float wide = own * (.13f + .12f * still) * c.Much;
                var p = Middle(c, age * (.6f + .8f * Homes.Maker.Dice(i + 40))) + side * (a * 2 * wide) + new Vector3(0, b * 1.5f * wide + (1 - still) * .22f * part, 0); float far = Vector3.Distance(p, canvas.Eye);
                float seen = (.075f + .10f * still) * c.Much * Easing.Smooth(Math.Clamp(own * 5, 0, 1)) * Easing.Smooth(Math.Clamp((1 - part) * 1.8f, 0, 1)) * Math.Clamp((far - .18f) / .35f, 0, 1);
                if (seen > .004f) Puffs.Add(new Puff(p, (.09f + .26f * own) * (.7f + .5f * c.Much), White, seen, a + .5f, 0, .2f + .6f * part, canvas.Time - age / 60, .4f));
            }
        }
        // The old man breathes every four seconds. The child beside him does not, and nobody tells you.
        if (w.Hour is > 15 and < 21.5f) Other(canvas, Yunomori.Isaku + new Vector3(0, 1.42f, 0), Vector3.Normalize(new Vector3(.6f, -.1f, .75f)), 0);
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
