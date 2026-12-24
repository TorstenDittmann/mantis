using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Homes;

/// <summary>The bridal litter, whole and broken.</summary>
internal static class Litter
{
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var at = Ground.On(Valley.Litter);
        var c = Canvas.Wood * 1.1f;
        if (game.Chapter == Chapter.Litter || game.Stage == Stage.Title)
        {
            for (int side = 0; side < 4; side++)
            {
                float turn = side * MathF.PI / 2;
                Vector3 On(float x, float y) => at + Vector3.Transform(new Vector3(x, y, .62f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
                canvas.Box(new(.09f, 1.5f, .09f), On(.62f, .8f), c, turn);
                // Slats with gaps to look and to stab through.
                for (int i = -3; i <= 3; i++) if (i == 1 && side == game.Gap && game.Smell >= ProjectGame.Nose.Breaks)
                    {
                        // The bar that it broke: a stump above and one below, bent inward.
                        canvas.Box(new(.055f, .30f, .025f), On(i * .165f, .30f), c, turn, .10f); canvas.Box(new(.050f, .20f, .025f), On(i * .165f, 1.33f), c, turn, -.12f);
                    }
                    else canvas.Box(new(.055f, 1.25f, .025f), On(i * .165f, .78f), c, turn);
                canvas.Box(new(1.3f, .07f, .05f), On(0, .18f), c, turn); canvas.Box(new(1.3f, .07f, .05f), On(0, 1.42f), c, turn);
            }
            canvas.Box(new(1.55f, .08f, 1.55f), at + new Vector3(0, 1.55f, 0), c); canvas.Box(new(1.3f, .06f, 1.3f), at + new Vector3(0, .1f, 0), c); canvas.Box(new(.11f, .11f, 5), at + new Vector3(0, 1.68f, 0), c);
            if (game.Chapter == Chapter.Litter && game.Since < 420)
                for (int i = 0; i < 4; i++)
                {
                    // The bearers, running for their lives.
                    float t = MathF.Max(0, game.Since + canvas.Blend - 40 - i * 9) / 60, run = MathF.Sin(t * 13 + i);
                    var b = Ground.On(new((i % 2 * 2 - 1) * .7f + i * .5f * t, 0, (i < 2 ? -2.4f : 2.4f) + (i < 2 ? 0 : 1) + t * 5.2f + (i < 2 ? -.6f : 0)));
                    if (MathF.Abs(b.X) < .9f && MathF.Abs(b.Z) < 1.2f) b.X = b.X < 0 ? -1.1f : 1.1f;
                    if (b.Z < 40) canvas.Person(b, new(0, 0, 1), t > 0 ? run : 0, Canvas.Skin, t > 0 ? .25f : 0);
                }
            return;
        }
        // What is left of it.
        float gone = game.Chapter == Chapter.Clearing ? Math.Clamp((game.Since + canvas.Blend) / 34f, 0, 1) : 1;
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.399f, far = (1.3f + SeededNoise.At(i, 1) * 3.4f) * gone, high = 4 * gone * (1 - gone) * (.6f + SeededNoise.At(i, 2) * 1.6f);
            var p = Ground.On(new(MathF.Sin(a) * far, 0, MathF.Cos(a) * far), .06f + high);
            canvas.Box(new(.06f, .04f, .5f + SeededNoise.At(i, 3) * .8f), p, c, a * 3 + gone * 2, (1 - gone) * 5);
        }
    }
}
