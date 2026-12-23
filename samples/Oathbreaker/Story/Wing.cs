using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The pointer of the menus: a folded bat's wing in the shape of an arrow. Two sharp edges run from the point, dark red skin hangs in arches between
/// three claws, and the bones and the rim are pale. It is drawn once, from distances to its outline.
/// </summary>
internal static class Wing
{
    /// <summary>Texels, and how many of them make one unit of the wing, which is 30 units long.</summary>
    public const int Size = 160; public const float Unit = 4.2f; private const float Lean = .42f;
    /// <summary>Where the point is in the image, from 0 to 1.</summary>
    public static readonly Vector2 Tip = new(24f / Size, 14f / Size);

    // One half, from the point to the tail: across and along.
    private static readonly Vector2 Claw = new(11.8f, 20.2f), Finger = new(5.7f, 23.6f), Tail = new(0, 30);
    private static List<Vector2> Half()
    {
        List<Vector2> line = [new(0, 0)];
        void Curve(Vector2 middle, Vector2 to, int parts) { var from = line[^1]; for (int i = 1; i <= parts; i++) { float t = i / (float)parts; line.Add(Vector2.Lerp(Vector2.Lerp(from, middle, t), Vector2.Lerp(middle, to, t), t)); } }
        Curve(new(3.9f, 10.6f), Claw, 14); Curve(new(6.9f, 16.2f), Finger, 9); Curve(new(2.0f, 17.4f), Tail, 11); return line;
    }

    public static UiTexture Bake()
    {
        var half = Half(); Vector2[] all = [.. half, .. Enumerable.Reverse(half).Skip(1).SkipLast(1).Select(p => p with { X = -p.X })]; var pixels = new byte[Size * Size * 4]; var (sin, cos) = SinCos(Lean); var tip = Tip * Size;
        static float Near(Vector2 p, Vector2 a, Vector2 b) { var w = b - a; return Vector2.Distance(p, a + w * Math.Clamp(Vector2.Dot(p - a, w) / w.LengthSquared(), 0, 1)); }
        float Out(Vector2 p)
        {
            float near = float.MaxValue; bool inside = false;
            for (int i = 0, j = all.Length - 1; i < all.Length; j = i++) { var (a, b) = (all[i], all[j]); near = Min(near, Near(p, a, b)); if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside; }
            return inside ? -near : near;
        }
        static float Step(float from, float to, float x) => Turn.Smooth(from, to, x);
        static byte Encode(float c) => (byte)Math.Clamp(255 * (c <= .0031308f ? 12.92f * c : 1.055f * Pow(c, 1 / 2.4f) - .055f) + .5f, 0, 255);
        Parallel.For(0, Size, y =>
        {
            for (int x = 0; x < Size; x++)
            {
                var sum = Vector4.Zero;
                for (int k = 0; k < 9; k++)
                {
                    var q = (new Vector2(x + (k % 3 + .5f) / 3, y + (k / 3 + .5f) / 3) - tip) / Unit; float along = q.X * sin + q.Y * cos, across = q.X * cos - q.Y * sin; var p = new Vector2(Abs(across), along);
                    // A dark halo keeps it readable on snow.
                    float d = Out(new(across, along)); if (d > 0) { sum += new Vector4(0, 0, 0, d > 2 ? 0 : .8f * (1 - Step(.2f, 2, d))); continue; }
                    float bones = Min(p.X, Near(p, new(0, 5), Finger)), wide = .06f + .016f * p.Y, light = across < 0 ? 1 : .55f;
                    // The skin is black where it leaves the bones and red where the light comes through it.
                    float thin = Step(0, 2.6f, bones) * Step(.3f, 2.4f, -d) * Step(3, 17, p.Y); var color = Vector3.Lerp(new(.020f, .0025f, .005f), new(.33f, .007f, .014f), thin) * (.55f + .75f * light);
                    float bone = 1 - Step(wide, wide + .40f, bones), rim = 1 - Step(.30f, .80f, -d); color = Vector3.Lerp(color, new Vector3(.36f, .15f, .12f) * (.4f + light), bone * Step(6, 12, p.Y) * .8f);
                    sum += new Vector4(Vector3.Lerp(color, new Vector3(.86f, .82f, .78f) * (across < 0 ? 1 : .55f), rim), 1);
                }
                sum /= 9; int i = (y * Size + x) * 4; if (sum.W <= 0) continue;
                pixels[i] = Encode(sum.X / sum.W); pixels[i + 1] = Encode(sum.Y / sum.W); pixels[i + 2] = Encode(sum.Z / sum.W); pixels[i + 3] = (byte)(Math.Clamp(sum.W, 0, 1) * 255 + .5f);
            }
        });
        return new(Size, Size, UiTextureFormat.Rgba, pixels);
    }
}
