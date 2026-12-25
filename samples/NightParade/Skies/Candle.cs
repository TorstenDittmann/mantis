using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Skies;

/// <summary>How a candle in a paper lantern burns, and the shadow that hoops, foot and lid throw round it.</summary>
internal static class Candle
{
    /// <summary>About one. It breathes, trembles, and every few seconds it ducks and stands up again.</summary>
    public static float Flicker(float time, int seed = 0)
    {
        float duck = MathF.Max(0, Noise(time * .9f, seed + 3) - .55f) * 2.2f;
        return 1 + .10f * Noise(time * 2.3f, seed) + .06f * Noise(time * 9, seed + 1) - .30f * duck * (.6f + .4f * Noise(time * 14, seed + 2));
    }

    /// <summary>How far the flame leans from its wick, in metres. All shadows round the lantern move with it.</summary>
    public static Vector3 Lean(float time, int seed = 0) => new Vector3(Noise(time * 2.1f, seed + 5), .5f * Noise(time * 3.7f, seed + 6), Noise(time * 2.6f, seed + 7)) * .007f + new Vector3(Noise(time * 8, seed + 8), 0, Noise(time * 7, seed + 9)) * .002f;

    /// <summary>Hangs the frame round a light at a point, which only the light sees. A lantern that swings turns its rings on the ground.</summary>
    public static void Cage(Canvas canvas, Vector3 at, Vector3 up, Vector3 right)
    {
        up = Vector3.Normalize(up); right = Vector3.Normalize(right - up * Vector3.Dot(right, up)); var back = Vector3.Cross(right, up);
        canvas.Scene.Batches.Add(new(Frame, [new(new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, back.X, back.Y, back.Z, 0, at.X, at.Y, at.Z, 1), Vector4.One)]) { Passes = RenderPass.Shadow });
    }

    // Smooth, from -1 to 1.
    private static float Noise(float t, int seed)
    {
        int i = (int)Floor(t); float f = t - i; f = f * f * (3 - 2 * f);
        return 2 * float.Lerp(SeededNoise.At(i, seed, 141), SeededNoise.At(i + 1, seed, 141), f) - 1;
    }

    private static readonly Mesh Frame = Build();
    private static Mesh Build()
    {
        const int Around = 28; var v = new List<Vertex>(); var ix = new List<uint>();
        // A ring with a square section, from one radius to another.
        void Ring(float y, float inner, float outer, float thick)
        {
            uint first = (uint)v.Count;
            for (int i = 0; i < Around; i++)
            {
                var (s, c) = SinCos(i * Tau / Around);
                foreach (var (r, h) in new[] { (inner, -thick), (outer, -thick), (outer, thick), (inner, thick) }) v.Add(new(new(s * r, y + h, c * r), new(s, 0, c), Vector4.One, default));
            }
            for (uint i = 0; i < Around; i++)
                for (uint k = 0; k < 4; k++)
                {
                    uint a = first + i * 4 + k, b = first + i * 4 + (k + 1) % 4, c = first + (i + 1) % Around * 4 + k, d = first + (i + 1) % Around * 4 + (k + 1) % 4;
                    ix.AddRange([a, b, c, b, d, c]);
                }
        }
        // The foot is a wooden plate, the lid a ring that is open for the smoke, and between them run the bamboo hoops.
        Ring(-.125f, .0005f, .050f, .004f); Ring(.135f, .034f, .062f, .004f);
        for (int i = 1; i < 7; i++) { float y = -.125f + .26f * i / 7, r = .060f + .042f * Sin(PI * i / 7); Ring(y, r - .0006f, r + .0006f, .0007f); }
        return new([.. v], [.. ix]);
    }
}
