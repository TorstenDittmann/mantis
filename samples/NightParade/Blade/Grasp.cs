using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Blade;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// Closes a hand around an oval grip until every part of every finger touches it, so that nobody has to guess angles and nothing passes through. A hand that
/// holds the same thing always closes in the same way, so this runs once for each grip.
/// </summary>
internal static class Grasp
{
    private static readonly float[] Thick = [.0126f, .0106f, .0109f, .0103f, .0092f];

    /// <summary>The curl of a hand, see <see cref="Curls"/>.</summary>
    /// <param name="at">A point on the axis of the grip, in the space of the hand bone: the wrist is the origin, -Z the fingers, +Y the back, -X the thumb.</param>
    /// <param name="along">The axis.</param>
    /// <param name="wide">Toward its long half width.</param>
    /// <param name="half">Half its width across and along <paramref name="wide"/>.</param>
    /// <param name="start">The curl to begin with. Its spread and the way the thumb swings around the palm stay.</param>
    public static float[] Close(Vector3 at, Vector3 along, Vector3 wide, Vector2 half, float[] start)
    {
        along = Vector3.Normalize(along); wide = Vector3.Normalize(wide - along * Vector3.Dot(wide, along)); var across = Vector3.Cross(along, wide); var curl = (float[])start.Clone(); Bone[] bones = [.. Kit.Rest];
        float Room(Vector3 p) { var d = p - at; float x = Vector3.Dot(d, across), y = Vector3.Dot(d, wide), l = MathF.Sqrt(x * x + y * y); if (l < 1e-5f) return -half.X; float c = x / l / half.X, s = y / l / half.Y; return l - 1 / MathF.Sqrt(c * c + s * s); }
        Vector3 Joint(int bone, Vector3 local) { var m = Matrix4x4.Identity; for (int b = bone; b > 3; b = bones[b].Parent) m *= Matrix4x4.CreateFromQuaternion(bones[b].Rotation) * Matrix4x4.CreateTranslation(bones[b].Translation); return Vector3.Transform(local, m); }
        for (int f = 0; f < 5; f++) for (int k = 0; k < 3; k++)
        {
            int b = 4 + f * 3 + k, slot = 1 + f * 3 + k; var next = k < 2 ? Kit.Rest[b + 1].Translation : Vector3.Normalize(Kit.Rest[b].Translation) * .018f; float r = Thick[f] * (1 - .09f * k), most = f == 0 ? k == 0 ? .7f : 1.0f : k == 0 ? 1.55f : k == 1 ? 1.85f : 1.15f;
            // The later joints stay straight while this one turns, and it stops as soon as its own bone touches.
            for (float a = f == 0 && k == 0 ? -.45f : 0; ; a += .01f)
            {
                curl[slot] = a; Curls.Fill(bones, curl); float least = 9; for (int i = k == 0 ? 2 : 1; i <= 6; i++) least = MathF.Min(least, Room(Joint(b, next * (i / 6f)))); if (least <= r || a >= most) break;
            }
        }
        return curl;
    }
}
