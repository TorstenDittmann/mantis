using System.Globalization;
using System.Runtime.CompilerServices;
using Mantis.Core;
using static System.MathF;

namespace MantisProject.Skies;

/// <summary>
/// The moon of the island. Its month has fifteen nights, so that whoever plays sees all of it: two days of a real moon pass from one night to the next.
/// The game begins just past full. Then it rises later and thinner each night, the eighth night has none, and afterwards it stands in the evening sky and grows.
/// Fact: "moon.night", how many noons have gone by.
/// </summary>
internal static class Moon
{
    private const float Month = 29.530588f, First = 16.7f;
    private sealed class Clock { public float Hour; public bool Known; }
    private static readonly ConditionalWeakTable<ProjectGame, Clock> Clocks = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Clocks.Remove(w);

    /// <summary>The night, from 0. After midnight it is still the same one.</summary>
    internal static int Night(ProjectGame w) => int.TryParse(w.Fact("moon.night"), CultureInfo.InvariantCulture, out int n) ? n : 0;
    /// <summary>How far the moon is ahead of the one of the first evening, in days, for <see cref="Mantis.Rendering.DaySky.At"/>. It does not jump at midnight, and by day nobody sees that it does.</summary>
    internal static float Ahead(ProjectGame w) => 2 * Night(w) + (w.Hour < 12 ? 1 : 0);
    private static float Turn(ProjectGame w) => (First - 1 + Ahead(w) + w.Hour / 24) / Month * Tau;
    /// <summary>How much of its disc is lit: 0 at new moon and 1 at full.</summary>
    internal static float Lit(ProjectGame w) => (1 - Cos(Turn(w))) / 2;
    /// <summary>How much moonlight there is to see by, from 0 to 1: none before it rises, little from a crescent. Clouds and trees are left out.</summary>
    internal static float Shines(ProjectGame w)
    {
        if (w.Hour is > 6 and < 18) return 0; float lit = Lit(w), up = .81f * Cos((w.Hour - 12) / 24 * Tau - Turn(w)); return lit * Easing.Smooth((up + .02f) / .25f);
    }

    internal static void Tick(ProjectGame w)
    {
        var c = Clocks.GetValue(w, _ => new()); float was = c.Hour; c.Hour = w.Hour; if (!c.Known) { c.Known = true; return; }
        // Somebody may set the clock back a little, and nobody sleeps for longer than twenty hours.
        float went = w.Hour - was; if (went < 0) went += 24; if (went is <= 0 or > 20) return;
        if (was < 12 ? was + went >= 12 : was + went >= 36) w.Facts["moon.night"] = (Night(w) + 1).ToString(CultureInfo.InvariantCulture);
    }
}
