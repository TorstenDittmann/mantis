using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>Its breath in the cold, two streams from the nose that break at the slats and stay outside, rise and thin out.</summary>
internal static class ApeBreath
{
    private const int Life = 100, Each = 9;
    private static readonly PuffField Steam = new(64, new() { Erosion = .85f, Translucency = .8f, Billows = 1.6f });

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        Steam.Clear();
        // Calm, and before it asks: one long breath out of the mouth, that stands between the two of you.
        if (game.Ape is { Calmed: true, Finished: false } calm && canvas.Sees(calm.Feet, 4, 30))
        {
            float since = calm.Breathes - 15 + canvas.Blend; if (since is <= 0 or > 26 * 1.5f + Life) return; var mouth = calm.Head + Scale(calm.Ahead, .30f) - new Vector3(0, .17f, 0); var side = Right(calm.Ahead);
            for (int i = 0; i < 26; i++)
            {
                float age = since - i * 1.1f; if (age <= 0 || age >= Life) continue; float t = age / Life, out_ = 1 - MathF.Exp(-3.6f * t), dice = SeededNoise.At(i, 11), other = SeededNoise.At(i, 12);
                Steam.Add(new(mouth + Scale(calm.Ahead, 1.15f * out_ * (.7f + .45f * dice)) + Scale(side, (other - .5f) * .55f * out_) + new Vector3(0, (dice - .6f) * .22f * out_ + .42f * t * t, 0), .06f + .34f * MathF.Sqrt(t), new(.62f, .70f, .86f), .22f * MathF.Min(1, age / 6) * (1 - t) * (1 - t * .5f), dice, 0, t, canvas.Time - age / 60));
            }
            Steam.Draw(canvas.Scene); return;
        }
        if (game.Chapter != Chapter.Litter || game.Ape.Mood != Mood.Prowl) return;
        for (int breath = 0; breath < 3; breath++)
        {
            // How long ago it breathed out, and the one before that.
            float since = game.SinceBreath + canvas.Blend + breath * ProjectGame.Breathes; if (since > game.BreathsFrom) break;
            var ape = game.Ape; var nose = ape.Head + Scale(ape.Ahead, .30f) - new Vector3(0, .10f, 0); var side = Right(ape.Ahead);
            for (int i = 0; i < Each; i++)
            {
                float age = since - i * 2.6f; if (age <= 0 || age >= Life) continue;
                float t = age / Life, out_ = 1 - MathF.Exp(-4.2f * t), dice = SeededNoise.At(i, breath * 0 + 3), other = SeededNoise.At(i, 8);
                var at = nose + Scale(ape.Ahead, -.36f * out_ * (.8f + .3f * dice)) + Scale(side, (i % 2 == 0 ? .035f : -.035f) * (1 + 4 * out_) + (other - .5f) * .16f * t) + new Vector3(0, -.10f * out_ + .34f * t * t, 0);
                Steam.Add(new(at, .05f + .30f * MathF.Sqrt(t), new(.50f, .72f, 1), .26f * MathF.Min(1, age / 7) * (1 - t) * (1 - t * .5f), dice, 0, t, canvas.Time - age / 60));
            }
        }
        int before = canvas.Scene.Batches.Count; Steam.Draw(canvas.Scene);
        // The light that belongs to the ape lights its breath, too.
        for (int i = before; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Layers = 3 };
    }
}
