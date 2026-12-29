using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // The gauntlet turns with the forearm. A rolled top, wrinkles around
    // the wrist and a flared lower edge keep the cuff clear of the glove.
    static Mesh Gauntlet(SurfaceMaps? cloth)
    {
        ReadOnlySpan<Vector2> profile =
        [
            new(-9, 26), new(-8, 37), new(-5, 39), new(-2, 39), new(1, 38),
            new(7, 39), new(11, 38), new(17, 39), new(24, 38), new(30, 40),
            new(34, 39), new(38, 40), new(49, 41), new(53, 41), new(57, 39),
            // Tuck under the sleeve before its first fold.
            new(61, 35), new(64, 31), new(67, 28)
        ];
        const int sides = 32;
        var vertices = new Vertex[profile.Length * (sides + 1)];
        var indices = new uint[(profile.Length - 1) * sides * 6];
        var detail = new Vector2[vertices.Length];
        int k = 0;
        for (int i = 0; i < profile.Length; i++)
        {
            var p = profile[i];
            var tangent = Vector2.Normalize(profile[Math.Min(profile.Length - 1, i + 1)] - profile[Math.Max(i - 1, 0)]);
            for (int j = 0; j <= sides; j++)
            {
                float a = Tau * j / sides;
                float fold = Sin(7 * a - p.X * .095f) * Sin(3 * a + p.X * .13f);
                float r = p.Y + 1.6f * fold;
                float shade = (.91f + fold * .13f) * (i is 4 or 6 or 10 or 14 ? .67f : 1);
                if (j is 3 or 13) shade *= .46f;
                int n = i * (sides + 1) + j;
                var normal = new Vector3(Cos(a) * tangent.X, -tangent.Y, Sin(a) * tangent.X);
                var point = new Vector3(Cos(a) * r, p.X, Sin(a) * r) * .001f;
                detail[n] = new(3f * j / sides, p.X / 85);
                vertices[n] = new(point, normal, new(shade, shade, shade, 1), detail[n]);
                if (i == 0 || j == 0) continue;
                uint b = (uint)n, h = b - sides - 1;
                indices[k++] = h - 1; indices[k++] = b - 1; indices[k++] = b;
                indices[k++] = h - 1; indices[k++] = b; indices[k++] = h;
            }
        }
        return new Mesh(vertices, indices)
        {
            Material = new PbrMaterial(Vector4.One, 0, .84f, NormalScale: .32f), Maps = cloth, Uv1 = detail
        };
    }

    // Sewn thread on the forward-facing surfaces. Bake all the stitches
    // of a piece together so the wheel carries one transform per seam.
    static Mesh Stitching(bool wheel)
    {
        int count = wheel ? 120 : 132;
        var vertices = new Vertex[count * 8];
        var indices = new uint[count * 18];
        for (int i = 0; i < count; i++)
        {
            float a = wheel ? i * Tau / count : 0;
            float c = Cos(a), s = Sin(a);
            float swell = Exp(-18 * (c - .32f) * (c - .32f));
            float grip = .0184f + .007f * swell + .003f * Pow(Abs(s), 8);
            float radius = .164f - grip * .46f - .003f * swell;
            Vector3 centre = wheel ? new(radius * s, radius * c + .012f * Pow(Max(0, -c), 12), grip * .89f)
                : new(-.66f + i * .01f, .965f, -.426f);
            float angle = -a + (wheel ? (i % 2 == 0 ? 1.13f : 2.01f) : PI / 2);
            Vector3 along = new(-Sin(angle), Cos(angle), 0), across = new(Cos(angle), Sin(angle), 0);
            for (int j = 0; j < 4; j++)
            {
                bool end = j is 0 or 3;
                var mid = centre + (j - 1.5f) * .0023f * along + (end ? -.0006f : .0008f) * Vector3.UnitZ;
                var half = (end ? .00045f : .0009f) * across;
                int n = i * 8 + j * 2;
                vertices[n] = new(mid - half, Vector3.UnitZ, Vector4.One, default);
                vertices[n + 1] = new(mid + half, Vector3.UnitZ, Vector4.One, default);
                if (j == 0) continue;
                int k = i * 18 + (j - 1) * 6;
                uint p = (uint)n;
                indices[k] = p - 2; indices[k + 1] = p - 1; indices[k + 2] = p;
                indices[k + 3] = p; indices[k + 4] = p - 1; indices[k + 5] = p + 1;
            }
        }
        return new Mesh(vertices, indices) { Material = new PbrMaterial(Amber, 0, .82f) };
    }
}
