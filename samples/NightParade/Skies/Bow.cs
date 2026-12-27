using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Skies;

/// <summary>
/// The rainbow over the wet coast. Whenever a shower ends by day the sun comes back before the last drops have fallen, and one stands opposite of it, painted in one pull from its left foot to its right.
/// It stands before the clouds and behind the hills, and has the size of a real one, so it is high when the sun is low and hardly there at noon.
/// </summary>
internal static class Bow
{
    /// <summary>How much of it there is, from 0 to 1, and how far it is painted. Fact "sky.bow" puts it up for a picture.</summary>
    internal static float Share(ProjectGame w, Vector3 at)
    {
        float day = Smooth(6.2f, 6.8f, w.Hour) * Smooth(17.7f, 17.1f, w.Hour); if (day <= 0) return 0; if (w.Fact("sky.bow") != "") return day;
        if (Year.At(w, Region.Rain) != Region.Rain || Isle.At(at) != Region.Rain) return 0;
        float now = Air.Clock(w), falls = Air.Shower(now, 0), was = 0; for (int i = 1; i <= 18; i++) was = Max(was, Air.Shower(now - .05f * i, 0) * Smooth(.92f, .55f, .05f * i)); return day * was * Smooth(.85f, .25f, falls);
    }

    private static float Smooth(float a, float b, float x) => Mantis.Core.Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
    private static float D(int k) => Mantis.Core.SeededNoise.At(k, 0, 7741);
    // From outside to inside. A painter has five pots, and rose stands for the red that is kept for wards.
    private static readonly Vector3[] Pots = [new(1.0f, .30f, .40f), new(1.0f, .58f, .18f), new(1.0f, .90f, .32f), new(.28f, .82f, .52f), new(.22f, .52f, 1.0f), new(.55f, .34f, .95f)];
    private static readonly Lazy<Mesh> Dabs = new(() =>
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); int k = 0;
        // turn: 0 is the top, along is half the length of a stroke, wide half its width, all in radians on the ball round the eye.
        void Dab(float turn, float off, float along, float wide, Vector3 color, float share)
        {
            Vector3 At(float t, float r) { var (s, c) = SinCos(t); var (h, d) = SinCos(r); return new(s * h, c * h, d); }
            uint first = (uint)points.Count; float near = along / Sin(off); foreach (var (x, y) in ((int, int)[])[(-1, -1), (1, -1), (1, 1), (-1, 1)]) { var at = At(turn + x * near, off + y * wide); points.Add(new(at, -at, new(color * share, Floor((turn + PI) / Tau * 200) + .02f + .96f * D(k * 7 + 5)), new(x, y))); }
            corners.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]); k++;
        }
        const float Deg = PI / 180;
        for (int band = 0; band < 6; band++) for (int i = 0; i < 84; i++) Dab((i + D(k * 7)) / 84 * Tau - PI, (43f - band * 1.05f + .35f * (D(k * 7 + 1) - .5f)) * Deg, (2.6f + 3f * D(k * 7 + 2)) * Deg, (.72f + .24f * D(k * 7 + 3)) * Deg, Pots[band], 1);
        // The second one stands further out, fainter and the other way round.
        for (int band = 0; band < 6; band++) for (int i = 0; i < 60; i++) Dab((i + D(k * 7)) / 60 * Tau - PI, (51f + band * 1.1f + .3f * (D(k * 7 + 1) - .5f)) * Deg, (2.4f + 3f * D(k * 7 + 2)) * Deg, (.68f + .2f * D(k * 7 + 3)) * Deg, Pots[band], .30f);
        return new([.. points], [.. corners]) { Shading = Mantis.Game.Assets.Load(typeof(Bow).Assembly).Surface("sky_bow").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None, Fog = false }) };
    });

    /// <param name="falls">The way the sunlight goes.</param>
    /// <param name="light">How bright the sky is beside it.</param>
    internal static void Draw(Scene scene, Vector3 eye, Vector3 falls, float light, float share)
    {
        if (share < .02f) return; var z = Vector3.Normalize(falls); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)); var y = Vector3.Cross(z, x);
        scene.Batches.Add(new(Dabs.Value, [new(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1) * Matrix4x4.CreateScale(2400) * Matrix4x4.CreateTranslation(eye), new(share, light, 0, 1))]) { Passes = RenderPass.Transparent, Id = "bow" });
    }
}
