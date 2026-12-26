using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Skies;

/// <summary>
/// The stars one knows by name, each a dab of paint. They stand where they stand over Japan: the seven stars, the anchor, the square, the hand drum in winter and Subaru.
/// Between them lie small ones in loose groups. They grow out of the dusk one after the other, the brightest first, and rise and set with the fine dust of <see cref="DaySky"/>.
/// </summary>
internal static class Stars
{
    // Right ascension and declination in degrees, and the size.
    private static readonly (float Ra, float Dec, float Size)[] Known =
    [
        (165.9f, 61.8f, .95f), (165.5f, 56.4f, .85f), (178.5f, 53.7f, .80f), (183.9f, 57.0f, .62f), (193.5f, 56.0f, .95f), (201.0f, 54.9f, .85f), (206.9f, 49.3f, .92f), (37.9f, 89.3f, .85f), // the seven stars, and the one that never moves
        (2.3f, 59.1f, .80f), (10.1f, 56.5f, .82f), (14.2f, 60.7f, .85f), (21.5f, 60.2f, .72f), (28.6f, 63.7f, .60f), // the anchor
        (346.2f, 15.2f, .78f), (345.9f, 28.1f, .78f), (2.1f, 29.1f, .85f), (3.3f, 15.2f, .70f), // the square
        (88.8f, 7.4f, 1.15f), (81.3f, 6.3f, .85f), (83.0f, -.3f, .78f), (84.1f, -1.2f, .82f), (85.2f, -1.9f, .80f), (78.6f, -8.2f, 1.15f), (86.9f, -9.7f, .75f), // the hand drum
        (56.1f, 24.4f, .34f), (56.9f, 24.1f, .48f), (57.3f, 24.0f, .38f), (56.3f, 23.9f, .32f), (56.5f, 24.5f, .32f), (56.6f, 23.4f, .30f), (57.4f, 24.5f, .26f), // Subaru
        (279.2f, 38.8f, 1.25f), (297.7f, 8.9f, 1.1f), (310.4f, 45.3f, 1.0f), (305.6f, 40.3f, .70f), (292.7f, 28.0f, .62f), (296.2f, 45.1f, .62f), (311.6f, 34.0f, .66f), // the weaver, the herdsman and the bridge between them
        (213.9f, 19.2f, 1.25f), (201.3f, -11.2f, 1.0f), (101.3f, -16.7f, 1.4f), (79.2f, 46.0f, 1.2f), (69.0f, 16.5f, 1.05f), (114.8f, 5.2f, 1.05f), (113.6f, 31.9f, .90f), (116.3f, 28.0f, .98f), (152.1f, 12.0f, .95f), (247.4f, -26.4f, 1.05f), (344.4f, -29.6f, 1.0f)
    ];
    /// <summary>Along is where a stroke of the river lies, zero for a star.</summary>
    private readonly record struct Star(Vector3 At, float Size, Vector3 Color, float Dice, Vector3 Along = default);
    private static readonly Lazy<Star[]> All = new(() =>
    {
        var all = new List<Star>(); float D(int k) => SeededNoise.At(k, seed: 4711);
        void Add(Vector3 at, float size, int k) { float warm = D(k + 1); all.Add(new(at, size, warm < .16f ? new(1.25f, .92f, .58f) : warm < .4f ? new(1.08f, 1.04f, .94f) : new(.72f, .90f, 1.25f), D(k + 2))); }
        for (int i = 0; i < Known.Length; i++) { var (ra, dec, size) = Known[i]; Add(Place(ra, dec), size, i * 7); }
        // The small ones keep together, three to six of them, and between the groups the sky is empty.
        for (int g = 0; g < 58; g++)
        {
            int k = 1000 + g * 60; float z = 2 * D(k) - 1, a = D(k + 3) * MathF.Tau, r = MathF.Sqrt(1 - z * z); var middle = new Vector3(r * MathF.Cos(a), r * MathF.Sin(a), z); int n = 3 + (int)(D(k + 4) * 3.99f); float wide = .035f + .055f * D(k + 5);
            for (int i = 0; i < n; i++) Add(Vector3.Normalize(middle + wide * (2 * new Vector3(D(k + 10 + i * 7), D(k + 11 + i * 7), D(k + 12 + i * 7)) - Vector3.One)), i == 0 ? .50f : .22f + .20f * D(k + 13 + i * 7), k + 14 + i * 7);
        }
        // The river of heaven, in broad strokes that lie over each other, as in DaySky but painted. A dark bank runs down its middle.
        Vector3 pole = Vector3.Normalize(new(-.8676f, -.1982f, .4560f)), heart = Vector3.Normalize(new(-.0550f, -.8734f, -.4839f)), other = Vector3.Cross(pole, heart);
        for (int i = 0; i < 1900; i++)
        {
            int k = 6000 + i * 11; float a = D(k) * MathF.Tau, toward = .5f + .5f * MathF.Cos(a); if (D(k + 1) > .22f + .78f * toward) continue;
            float bend = .05f * MathF.Sin(a * 3 + 1) + .03f * MathF.Sin(a * 7), wide = .06f + .09f * toward, across = (D(k + 2) + D(k + 3) - 1) * wide * 1.9f; if (toward > .35f && MathF.Abs(across - .02f * MathF.Sin(a * 9)) < .010f + .014f * D(k + 4)) continue;
            var on = MathF.Cos(a) * heart + MathF.Sin(a) * other; float inner = 1 - MathF.Min(1, MathF.Abs(across) / wide), light = (.35f + .65f * toward) * (.35f + .65f * inner);
            all.Add(new(Vector3.Normalize(on + (across + bend) * pole), 2.2f + 5.2f * D(k + 5) * D(k + 9), Vector3.Lerp(new(.55f, .74f, 1.15f), new(1.10f, .92f, .82f), toward * inner * D(k + 6)) * light, D(k + 7), Vector3.Normalize(Vector3.Cross(pole, on) + 1.9f * (D(k + 8) - .5f) * pole)));
        }
        return [.. all];
    });
    private static Vector3 Place(float ra, float dec) { var (s, c) = MathF.SinCos(ra * MathF.PI / 180); var (h, w) = MathF.SinCos(dec * MathF.PI / 180); return new(c * w, s * w, h); }
    // A sky stands at the far end of the world and only turns, so all of them are one mesh, a quad for each on a ball round the eye.
    private static readonly Lazy<Mesh> Dabs = new(() =>
    {
        var points = new List<Vertex>(); var corners = new List<uint>();
        foreach (var star in All.Value)
        {
            var at = star.At; var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(at.Y) > .95f ? Vector3.UnitX : Vector3.UnitY, at)); var up = Vector3.Cross(at, side); var (s, c) = MathF.SinCos(star.Dice * 6); (side, up) = (side * c + up * s, up * c - side * s); if (star.Along != default) { side = star.Along; up = Vector3.Normalize(Vector3.Cross(at, side)); }
            uint first = (uint)points.Count; float size = .0098f * star.Size; var color = new Vector4(star.Color * (.6f + .4f * MathF.Min(1, star.Size)), MathF.Floor(star.Size * 10) + .05f + .9f * star.Dice);
            foreach (var (x, y) in ((int, int)[])[(-1, -1), (1, -1), (1, 1), (-1, 1)]) points.Add(new(at + size * (x * side + y * up), -at, color, new(x, y)));
            corners.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        return new([.. points], [.. corners]) { Surface = Surface.Sky, Shading = Mantis.Game.Assets.Load(typeof(Stars).Assembly).Surface("sky_star").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Cull = MaterialCull.None, Fog = false, DepthWrite = false }) };
    });

    /// <param name="share">From 0 by day to 1 in a clear night.</param>
    public static void Draw(Scene scene, DaySky.Frame sky, float share, float seconds)
    {
        if (share < .02f) return;
        scene.Batches.Add(new(Dabs.Value, [new(Matrix4x4.CreateScale(100) * Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(sky.StarTurn)), new(share, .014f * sky.Gain, seconds % 3600, 1))]) { Passes = RenderPass.Color, Data = [new(sky.MoonDirection, 0)], Id = "stars" });
    }
}
