using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>Its breath in the cold, two streams from the nose that come in between the slats, slow down, rise and thin out.</summary>
internal static class ApeBreath
{
    private const int Life = 100, Each = 9;
    private static readonly PuffField Steam = new(64, new() { Erosion = .85f, Translucency = .8f, Billows = 1.6f });

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        Steam.Clear();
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
                var at = nose + Scale(ape.Ahead, .42f * out_ * (.7f + .5f * dice)) + Scale(side, (i % 2 == 0 ? .035f : -.035f) * (1 + 5 * out_) + (other - .5f) * .16f * t) + new Vector3(0, -.10f * out_ + .34f * t * t, 0);
                Steam.Add(new(at, .05f + .30f * MathF.Sqrt(t), new(.78f, .80f, .84f), .30f * MathF.Min(1, age / 7) * (1 - t) * (1 - t * .5f), dice, 0, t, canvas.Time - age / 60));
            }
        }
        int before = canvas.Scene.Batches.Count; Steam.Draw(canvas.Scene);
        // The light that belongs to the ape lights its breath, too.
        for (int i = before; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Layers = 3 };
    }
}
