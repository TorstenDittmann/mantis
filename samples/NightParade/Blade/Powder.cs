using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>Snow that lay on the blade and on the sleeve. A stroke throws it off, and it hangs in the air for a moment where the steel has been. Nothing of it reaches the rules.</summary>
internal static class Powder
{
    private const float Lasts = 1.1f; private const int Many = 46, Grains = 70;
    private static readonly PuffField Puffs = new(Many, new PuffStyle { Erosion = .6f, Translucency = .8f, Billows = 1.8f, Strokes = 1 }); private static readonly Mesh Grain = Solid.Sphere(1, 6, 4).With(new(Vector4.One, 0, .6f));

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        if (game.Hunter.Dust is not { } b) return; float since = (game.Tick - b.Tick + canvas.Blend - 1) / 60; if (since is < 0 or > Lasts) return; Puffs.Clear();
        float R(int i, int k) => (SeededNoise.Hash((int)b.Tick, 900 + i, k) & 0xffff) / 65535f; var way = b.Way / MathF.Max(b.Way.Length(), .001f);
        for (int i = 0; i < Many; i++)
        {
            // A third of it comes out of the sleeve, the rest lay along the blade.
            bool cloth = i % 3 == 0; float along = cloth ? -.32f - .22f * R(i, 1) : .1f + .9f * R(i, 1), own = since / (Lasts * (.55f + .45f * R(i, 2))); if (own >= 1) continue; float goes = 1 - MathF.Exp(-since * 5.5f);
            var at = Vector3.Lerp(b.Hilt, b.Tip, along) + way * (goes * (cloth ? .16f : .30f + .55f * R(i, 3)) * (.4f + MathF.Max(0, along))) + new Vector3(R(i, 4) - .5f, R(i, 5) - .5f, R(i, 6) - .5f) * (.06f + .18f * goes) - new Vector3(0, .32f * since * since, 0);
            float seen = .17f * b.Much * Easing.Smooth((1 - own) * 1.5f) * Math.Clamp((Vector3.Distance(at, canvas.Eye) - .25f) / .4f, 0, 1); if (seen > .004f) { float size = (.03f + .125f * goes) * (.7f + .6f * R(i, 7)); Puffs.Add(new Puff(at, size, new(.80f, .85f, .92f), seen, R(i, 8), 0, .15f + .7f * own, canvas.Time - since, size * .8f)); }
        }
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
        var all = new List<Instance>(Grains); for (int i = 0; i < Grains; i++)
        {
            float along = R(i, 11), t = since; var go = way * (2.4f + 3.4f * R(i, 12)) * (.3f + along) + new Vector3(R(i, 13) - .5f, R(i, 14) - .2f, R(i, 15) - .5f) * 1.2f; float drag = (1 - MathF.Exp(-3.2f * t)) / 3.2f; var at = Vector3.Lerp(b.Hilt, b.Tip, along) + go * drag - new Vector3(0, 1.1f * t * t, 0);
            float wide = (.0012f + .0022f * R(i, 16) * R(i, 16)) * b.Much * Math.Clamp((Lasts - since) * 3, 0, 1); if (wide < .0003f || at.Y < Ground.Height(at.X, at.Z)) continue; all.Add(new(Matrix4x4.CreateScale(wide) * Matrix4x4.CreateTranslation(at), new(.9f, .93f, .97f, 1)));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Grain, [.. all]) { Id = "powder", Passes = RenderPass.Color });
    }
}
