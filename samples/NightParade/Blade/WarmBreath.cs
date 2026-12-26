using System.Numerics;
using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The warm breath, which the hands have from the woman in the snow (<see cref="Hands"/>). Given: every breath into the fingers warms them through, so they are hardly ever slow, and it warms the hands of others too.
/// Taken: it is hot and short. It eats ice in fewer breaths, costs more, and each cut that lands warms the hands. Bound: as if it were given, but only for oneself.
/// Whoever has ice in a door calls <see cref="On"/> once for each breath.
/// </summary>
internal static class WarmBreath
{
    /// <summary>How long one breath takes, and when in it the air leaves the mouth.</summary>
    public const int Long = 74, Leaves = 26;
    private sealed class Now { public int Ticks = -1; public Vector3 To; public Action<ProjectGame>? Then; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => Games.Remove(w);
    public static bool Has(ProjectGame w) => Hands.Has(w, "warm");
    /// <summary>Whether a breath is on its way.</summary>
    public static bool Blows(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Ticks >= 0;
    /// <summary>How many breaths a door of ice takes, and what one of them costs.</summary>
    public static int Many(ProjectGame w) => Hands.How_(w, "warm") == "taken" ? 3 : 5;
    private static float Costs(ProjectGame w) => Hands.How_(w, "warm") == "taken" ? 32 : 18;

    /// <summary>Breathe on something. What it does happens when the breath is there.</summary>
    /// <returns>False when there is no breath left for it, or one is still on its way.</returns>
    public static bool On(ProjectGame w, Vector3 at, Action<ProjectGame> then)
    {
        var n = Of(w); if (!Has(w) || n.Ticks >= 0 || !w.Hunter.Exhales(Costs(w))) return false; (n.Ticks, n.To, n.Then) = (0, at, then); return true;
    }
    /// <summary>What a breath into the own fingers takes away of the cold.</summary>
    public static float Warms(ProjectGame w) => Has(w) ? .45f : 0;

    public static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.Ticks < 0) return; n.Ticks++;
        if (n.Ticks == Leaves) w.Cue("blow-hands", w.Hunter.Eyes + Scale(w.Hunter.Sight, .3f), .9f);
        if (n.Ticks == Leaves + 22) { var then = n.Then; n.Then = null; if (Far(w.Hunter.Eyes, n.To) < 3.2f) then?.Invoke(w); }
        if (n.Ticks > Long) n.Ticks = -1;
    }

    // ---- One sees it: white, warm, and it goes where one looks.
    private static readonly Mantis.Rendering.PuffField Puffs = new(40, new Mantis.Rendering.PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.5f });
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.Ticks < 0) return; Puffs.Clear(); float t = n.Ticks + canvas.Blend; var from = canvas.Eye + canvas.Front * .16f - Vector3.UnitY * .10f; var way = n.To - from; float far = way.Length(); way /= MathF.Max(far, .01f); far = MathF.Min(far, 1.4f); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way);
        for (int i = 0; i < 26; i++)
        {
            float age = (t - Leaves - i * .8f) / 40; if (age is <= 0 or >= 1) continue; float go = 1 - (1 - age) * (1 - age), a = Homes.Maker.Dice(i + 700) * MathF.Tau, wide = .05f + .13f * go + .16f * MathF.Max(0, age - .5f), seen = .26f * Smooth(age * 6) * Smooth((1 - age) * 1.4f);
            var p = from + way * (far * MathF.Min(.96f, go * 1.25f)) + (side * MathF.Cos(a) + up * MathF.Sin(a)) * wide * Homes.Maker.Dice(i + 730) + Vector3.UnitY * .16f * age * age;
            Puffs.Add(new Mantis.Rendering.Puff(p, .05f + .20f * go, new(.80f, .83f, .88f), seen, Homes.Maker.Dice(i + 760), 0, .2f + .7f * age, canvas.Time - age * .67f, .3f));
        }
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
    }
    private static float Smooth(float t) => Mantis.Core.Easing.Smooth(Math.Clamp(t, 0, 1));
}

internal sealed partial class Hunter
{
    /// <summary>Let out one long breath. False when there is not enough of it.</summary>
    internal bool Exhales(float costs) { if (Act != Act.Ready || Guard < costs) { game.Cue("breath", Eyes, .6f); return false; } Guard -= costs; _spent = 0; return true; }
}
