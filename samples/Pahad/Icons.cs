using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Pictures of the models for the cards, drawn once on the CPU, so a card always shows what it builds.</summary>
internal static class Icons
{
    private static Matrix4x4 Turned(float angle) => Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateRotationX(.5f);

    /// <summary>The space a model needs in the picture from every side, so it keeps its size while it turns.</summary>
    public static (Vector2 Low, Vector2 High) Bounds(Craft[] parts)
    {
        Vector2 low = new(1e9f), high = new(-1e9f);
        for (int i = 0; i < 8; i++)
        {
            var turn = Turned(-.62f + i * PI / 4);
            foreach (var part in parts)
                foreach (var v in part.Raw().Vertices)
                {
                    // What reaches below the ground stays out of the picture.
                    if (v.Position.Y <= -.35f) continue;
                    var p = Vector3.Transform(v.Position, turn);
                    (low, high) = (Vector2.Min(low, new(p.X, p.Y)), Vector2.Max(high, new(p.X, p.Y)));
                }
        }
        return (low, high);
    }

    internal static UiTexture Draw(Craft[] parts, (Vector2 Low, Vector2 High) bounds, float angle, int size)
    {
        int fine = 2 * size;
        List<(Vector3 P, Vector3 N, Vector4 C)> points = [];
        List<int> faces = [];
        var turn = Turned(angle);
        var (low, high) = bounds;
        foreach (var part in parts)
        {
            var (vertices, indices) = part.Raw();
            int first = points.Count;
            foreach (var v in vertices)
            {
                var p = Vector3.Transform(v.Position, turn);
                points.Add((p, v.Normal, (int)v.UV.X == (int)Stuff.Glow ? new(.13f, .08f, .05f, 1) : v.Color));
            }
            foreach (uint i in indices) faces.Add(first + (int)i);
        }
        float scale = fine * 1.02f / Max(high.X - low.X, high.Y - low.Y);
        var middle = (low + high) / 2;
        var depth = new float[fine * fine];
        var color = new Vector4[fine * fine];
        Array.Fill(depth, -1e9f);
        var sun = Vector3.Normalize(new(-.45f, .75f, .6f));
        for (int f = 0; f < faces.Count; f += 3)
        {
            var (a, b, c) = (points[faces[f]], points[faces[f + 1]], points[faces[f + 2]]);
            Vector2 A = At(a.P), B = At(b.P), C = At(c.P);
            float area = (B.X - A.X) * (C.Y - A.Y) - (B.Y - A.Y) * (C.X - A.X);
            if (Abs(area) < 1e-4f) continue;
            float lit = Max(0, Vector3.Dot(Vector3.Normalize(a.N + b.N + c.N), sun));
            var light = new Vector3(1.75f, 1.6f, 1.35f) * lit + new Vector3(.5f, .56f, .66f) * (.4f + .6f * a.C.W);
            var shade = new Vector3(a.C.X, a.C.Y, a.C.Z) * light;
            int x0 = Math.Max(0, (int)Min(A.X, Min(B.X, C.X))), x1 = Math.Min(fine - 1, (int)Max(A.X, Max(B.X, C.X)) + 1), y0 = Math.Max(0, (int)Min(A.Y, Min(B.Y, C.Y))), y1 = Math.Min(fine - 1, (int)Max(A.Y, Max(B.Y, C.Y)) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + .5f, py = y + .5f;
                    float u = ((B.X - px) * (C.Y - py) - (B.Y - py) * (C.X - px)) / area, v = ((C.X - px) * (A.Y - py) - (C.Y - py) * (A.X - px)) / area, w = 1 - u - v;
                    if (u < 0 || v < 0 || w < 0) continue;
                    float z = a.P.Z * u + b.P.Z * v + c.P.Z * w;
                    int at = y * fine + x;
                    if (z <= depth[at]) continue;
                    depth[at] = z;
                    color[at] = new(shade, 1);
                }
        }
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var sum = color[2 * y * fine + 2 * x] + color[2 * y * fine + 2 * x + 1] + color[(2 * y + 1) * fine + 2 * x] + color[(2 * y + 1) * fine + 2 * x + 1];
                if (sum.W == 0) continue;
                int at = (y * size + x) * 4;
                for (int k = 0; k < 3; k++) pixels[at + k] = (byte)(255 * Min(1, Pow(Min(1, sum[k] / sum.W), 1 / 2.2f)));
                pixels[at + 3] = (byte)(255 * sum.W / 4);
            }
        return new(size, size, UiTextureFormat.Rgba, pixels);

        Vector2 At(Vector3 p) => new(fine / 2f + (p.X - middle.X) * scale, fine / 2f - (p.Y - middle.Y) * scale);
    }

    public static Dictionary<Kind, Craft[]> Parts() => new()
    {
        [Kind.House] = [Models.House(0)],
        [Kind.Field] = [Models.Field(), Models.FieldWater(), Models.Rice()],
        [Kind.Tree] = [Models.Trunk(41, 5.4f, .3f, 5, true), Models.Crown(42, 5.4f, 2.6f, 1500, .24f, 0x5d8a2c, 9)],
        [Kind.Tap] = [Models.Tap()], [Kind.Stall] = [Models.Stall()], [Kind.Shed] = [Models.Shed()],
        [Kind.Stupa] = [Models.Stupa(), Models.StupaFlags()], [Kind.Pagoda] = [Models.Pagoda()]
    };
}

/// <summary>A picture that can turn. Its other sides are drawn one at a time, while nobody needs them yet.</summary>
internal sealed class Turntable(Craft[] parts)
{
    public const int Sides = 24;
    private readonly UiTexture?[] _sides = new UiTexture?[Sides];
    private readonly (Vector2, Vector2) _bounds = Icons.Bounds(parts);
    private UiTexture? _still;
    public UiTexture Still => _still ??= Icons.Draw(parts, _bounds, -.62f, 160);

    public bool Prepare()
    {
        int i = Array.IndexOf(_sides, null);
        if (i < 0) return false;
        _sides[i] = Icons.Draw(parts, _bounds, -.62f + i * MathF.Tau / Sides, 104);
        return true;
    }

    /// <summary>The side at a part of a whole turn, or the nearest one that is ready.</summary>
    public UiTexture At(float turn)
    {
        turn -= MathF.Floor(turn);
        int side = (int)(turn * Sides + .5f) % Sides;
        return side == 0 ? Still : _sides[side] ?? Still;
    }
}
