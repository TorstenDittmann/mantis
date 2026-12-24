using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Your arms and the blade.</summary>
internal static class Arms
{
    public static void Draw(Canvas canvas, ProjectGame game, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        var h = game.Hunter;
        Vector3 W(Vector3 p) => eye + right * p.X + up * p.Y + front * p.Z;
        Vector3 hilt = Vector3.Lerp(h.HiltBefore, h.Hilt, canvas.Blend), point = Vector3.Normalize(Vector3.Lerp(h.PointBefore, h.Point, canvas.Blend));
        float sway = h.Seated ? 0 : MathF.Sin(canvas.Time * 1.7f) * .004f; hilt.Y += sway;
        Vector3 a = W(hilt), b = W(hilt + point * Hunter.Edge), way = Vector3.Normalize(b - a), low = W(hilt - point * .13f), mid = W(hilt - point * .02f);
        var poles = new List<Instance>(); var steel = new List<Instance>();
        void Pole(Vector3 x, Vector3 y, float r, Vector4 c) { var d = y - x; float l = d.Length(); poles.Add(new(Matrix4x4.CreateScale(r, l, r) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((x + y) / 2), c)); }
        Pole(W(hilt - point * .17f), a + way * .06f, .017f, Canvas.Dim);
        Pole(a + way * .055f, a + way * .068f, .045f, Canvas.Dim);
        // The flat of the blade follows the edge, which faces where it goes.
        var facing = Vector3.Normalize(Vector3.Cross(way, front)); if (!float.IsFinite(facing.X)) facing = right;
        var other = Vector3.Cross(facing, way);
        var frame = new Matrix4x4(facing.X, facing.Y, facing.Z, 0, way.X, way.Y, way.Z, 0, other.X, other.Y, other.Z, 0, 0, 0, 0, 1);
        steel.Add(new(Matrix4x4.CreateScale(.009f, Hunter.Edge - .07f, .034f) * frame * Matrix4x4.CreateTranslation((a + way * .07f + b) / 2), Canvas.Steel));
        foreach (var (hand, x) in new[] { (mid, .34f), (low, -.12f) })
        {
            var elbow = eye + right * x - up * .62f + front * .12f;
            Pole(hand, Vector3.Lerp(hand, elbow, .82f), .042f, Canvas.Skin); Pole(hand - way * .045f, hand + way * .045f, .036f, Canvas.Pale);
        }
        canvas.Close(poles, steel);
    }
}
