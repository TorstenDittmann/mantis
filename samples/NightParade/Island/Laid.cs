using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;

namespace MantisProject.Island;

/// <summary>Rope that one holds in front of one's eyes: three strands laid round each other, and fibres that have come loose. A <see cref="Maker.Cord"/> is enough for all rope further away.</summary>
internal static class Laid
{
    private static float Dice(int k, uint row) => Maker.Dice(k, 1701 + row);
    /// <summary>After this length the shape of <see cref="Long"/> starts over, so a piece may be moved by it and nobody sees that it was.</summary>
    public const float Again = .32f, Length = 13 * Again, Thick = .020f;

    /// <summary>Lays a rope along a path. How thick it is may change on the way, where a splice is. Hairs is how many fibres stand off per metre, and again after how many metres they repeat, or 0.</summary>
    public static void Rope(Maker m, Look look, ReadOnlySpan<Vector3> through, Func<float, float> thick, float turn, float hairs, int seed, float again = 0)
    {
        var path = Curve.Through(through); float length = path.Length; if (m.Coarse) { m.Cord(look, thick(length / 2), through); return; }
        int steps = Math.Max(6, (int)MathF.Ceiling(length / turn * 9)); var at = new Vector3[steps + 1]; var side = new Vector3[steps + 1]; var over = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++) at[i] = path.At(i * length / steps).Position;
        for (int i = 0; i <= steps; i++) { var way = Vector3.Normalize(at[Math.Min(i + 1, steps)] - at[Math.Max(i - 1, 0)]); var from = i > 0 ? side[i - 1] : MathF.Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY; side[i] = Vector3.Normalize(from - way * Vector3.Dot(from, way)); over[i] = Vector3.Cross(way, side[i]); }
        var strand = new Vector3[steps + 1]; for (int q = 0; q < 3; q++)
        {
            for (int i = 0; i <= steps; i++) { float s = i * length / steps, r = thick(s); var (sin, cos) = MathF.SinCos(MathF.Tau * (s / turn + q / 3f)); strand[i] = at[i] + (side[i] * cos + over[i] * sin) * (r * .50f); }
            m.Tube(look, strand, t => thick(t * length) * .53f, Vector3.One * (.92f + .08f * q), 6, null, 1 + q, true, .05f);
        }
        int many = (int)(hairs * length), every = again > 0 ? Math.Max(1, (int)(hairs * again)) : int.MaxValue; for (int k = 0; k < many; k++)
        {
            int id = seed * 500 + k % every; float s = again > 0 ? (k / every + Dice(id, 1)) * again : Dice(id, 1) * length; if (s >= length) continue; int i = Math.Min((int)(s / length * steps), steps - 1); var (sin, cos) = MathF.SinCos(MathF.Tau * Dice(id, 2)); var off = side[i] * cos + over[i] * sin; var way = Vector3.Normalize(at[i + 1] - at[i]); var round = Vector3.Cross(way, off);
            float r = thick(s), l = r * (.30f + 1.0f * Dice(id, 3) * Dice(id, 4)) + .003f, lean = (Dice(id, 5) - .25f) * 3.2f; var root = Vector3.Lerp(at[i], at[i + 1], s / length * steps - i) + off * (r * .86f); var tip = root + (off * .42f + way * lean + round * .8f) * l; float thin = .00042f + .00035f * Dice(id, 6);
            m.Tube(look, [root, Vector3.Lerp(root, tip, .5f) + off * (l * .12f), tip], t => thin * (1.2f - t), new(1.25f, 1.2f, 1.1f), 3, null, id, false, .02f);
        }
    }

    private static readonly Look New = new("rope", new Wear(.35f, 0) { Uneven = .5f, Relief = 1.2f, Tint = new(.80f, .70f, .52f, .9f) });
    /// <summary>A straight piece from nothing toward +Z, <see cref="Thick"/> from its middle to its outside.</summary>
    private static readonly House Long = new("laid-rope", (m, _, _) => Rope(m, New, [default, new(0, 0, Length / 2), new(0, 0, Length)], _ => Thick, Again / 2, 34, 3, Again), Length) { Throws = false };

    private const float Reach = 5 * Again;
    private static readonly House Short = new("laid-rope-short", (m, _, _) => Rope(m, New, [default, new(0, 0, Reach / 2), new(0, 0, Reach)], _ => Thick, Again / 2, 34, 3, Again), Reach) { Throws = false };
    public static bool Beside() => Long.Beside() | Short.Beside();
    public static bool Ahead() => Long.Ahead() | Short.Ahead();
    /// <summary>A short piece between two hands, stretched to fit.</summary>
    public static void Between(Canvas canvas, Vector3 a, Vector3 b, float thick, int copy)
    {
        float scale = thick / Thick; var way = b - a; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)) * scale; var up = Vector3.Normalize(Vector3.Cross(way, side)) * scale; way /= Reach; Short.Draw(canvas, new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, a.X, a.Y, a.Z, 1), RenderPass.Color, moves: true, copy: copy);
    }

    /// <summary>Draws the end of a rope that is held at one end far away and seen where it ends here. It stands still in the world while its near end moves along it.</summary>
    public static void Draw(Canvas canvas, Vector3 held, Vector3 end, float thick, int copy)
    {
        float scale = thick / Thick, step = Again * scale, length = Length * scale, whole = Vector3.Distance(held, end); if (whole < length + step) return; var way = (end - held) / whole; float from = MathF.Floor((whole - length) / step) * step + step;
        var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)) * scale; var up = Vector3.Normalize(Vector3.Cross(way, side)) * scale; var p = held + way * from; way *= scale; Long.Draw(canvas, new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, p.X, p.Y, p.Z, 1), RenderPass.Color, moves: true, copy: copy);
    }
}
