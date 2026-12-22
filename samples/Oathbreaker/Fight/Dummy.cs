using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A jointed wooden figure on the shared skeleton, for judging movement and for everyone whose model is not ready.</summary>
internal static class Dummy
{
    private static SkinnedModel? _shield, _plain, _arms, _blade;
    public static SkinnedModel Model(bool shield) => shield ? _shield ??= Build(true, true) : _plain ??= Build(true, false);
    /// <summary>Only the sword and the shield, for a model that comes without them.</summary>
    public static SkinnedModel Arms(bool shield) => shield ? _arms ??= Build(false, true) : _blade ??= Build(false, false);

    private static SkinnedModel Build(bool body, bool shield)
    {
        var vertices = new List<Vertex>(); var indices = new List<uint>(); var weights = new List<SkinWeights>();
        Vector4 wood = new(.46f, .34f, .22f, 1), dark = new(.16f, .12f, .09f, 1), left = new(.20f, .33f, .46f, 1), right = new(.50f, .20f, .14f, 1), steel = new(.62f, .64f, .68f, 1), pale = new(.72f, .66f, .54f, 1);
        // A round bar between two points whose section goes from one ellipse to another, with rounded ends.
        void Bar(int bone, Vector3 from, Vector3 to, Vector2 a, Vector2 b, Vector4 color, float belly = 0, Vector3? front = null)
        {
            if (!body && bone != Rig.Sword) return;
            const int Around = 14, Along = 10; var axis = Vector3.Normalize(to - from); var z = front ?? Vector3.UnitZ; z = Vector3.Normalize(z - axis * Vector3.Dot(z, axis)); var x = Vector3.Cross(axis, z); uint first = (uint)vertices.Count; float length = Vector3.Distance(from, to), cap = Min(a.X, a.Y) * .8f, end = Min(b.X, b.Y) * .8f;
            for (int i = 0; i <= Along; i++)
                for (int k = 0; k <= Around; k++)
                {
                    float t = (float)i / Along, angle = k * Tau / Around; float d = t * (length + cap + end) - cap, u = Math.Clamp(d / length, 0, 1);
                    float round = d < 0 ? Sqrt(Max(0, 1 - d * d / (cap * cap))) : d > length ? Sqrt(Max(0, 1 - (d - length) * (d - length) / (end * end))) : 1;
                    var size = Vector2.Lerp(a, b, u) * (round * (1 + belly * Sin(PI * u))); var normal = Vector3.Normalize(x * (Cos(angle) / Max(size.X, .004f)) + z * (Sin(angle) / Max(size.Y, .004f)) + axis * ((d < 0 ? d / cap : d > length ? (d - length) / end : 0) / Max(round * Min(size.X, size.Y), .004f)));
                    vertices.Add(new(from + axis * d + x * (Cos(angle) * size.X) + z * (Sin(angle) * size.Y), normal, color, default)); weights.Add(new(bone, 0, 0, 0, Vector4.UnitX));
                }
            for (uint i = 0; i < Along; i++) for (uint k = 0; k < Around; k++) { uint p = first + i * (Around + 1) + k, q = p + Around + 1; indices.AddRange([p, p + 1, q, q, p + 1, q + 1]); }
        }
        Vector3 At(int bone, float x = 0, float y = 0, float z = 0) => Rig.At(bone) + new Vector3(x, y, z);
        Bar(Rig.Hips, At(Rig.Hips, 0, -.05f), At(Rig.Hips, 0, .07f), new(.150f, .115f), new(.140f, .105f), wood);
        Bar(Rig.Spine, At(Rig.Spine, 0, -.02f), At(Rig.Spine, 0, .10f), new(.130f, .100f), new(.130f, .100f), dark);
        Bar(Rig.Belly, At(Rig.Belly, 0, -.02f), At(Rig.Belly, 0, .10f), new(.135f, .105f), new(.150f, .115f), wood);
        Bar(Rig.Chest, At(Rig.Chest, 0, -.02f), At(Rig.Chest, 0, .17f), new(.155f, .120f), new(.150f, .105f), wood, .10f);
        Bar(Rig.Neck, At(Rig.Neck, 0, -.02f), At(Rig.Neck, 0, .10f), new(.055f, .055f), new(.050f, .050f), dark);
        Bar(Rig.Head, At(Rig.Head, 0, .01f), At(Rig.Head, 0, .17f), new(.070f, .085f), new(.080f, .100f), pale, .06f);
        Bar(Rig.Head, At(Rig.Head, 0, .10f, .08f), At(Rig.Head, 0, .09f, .13f), new(.018f, .018f), new(.010f, .012f), dark, 0, Vector3.UnitY);
        foreach (int side in (int[])[1, -1])
        {
            bool l = side > 0; var tint = l ? left : right; int arm = l ? Rig.ArmL : Rig.ArmR, fore = arm + 1, hand = arm + 2, thigh = l ? Rig.ThighL : Rig.ThighR, shin = thigh + 1, foot = thigh + 2, toe = thigh + 3;
            Bar(l ? Rig.ClavL : Rig.ClavR, At(l ? Rig.ClavL : Rig.ClavR, side * .02f), At(arm, side * -.02f, .01f), new(.045f, .055f), new(.055f, .060f), wood, 0, Vector3.UnitZ);
            Bar(arm, At(arm), At(fore), new(.055f, .060f), new(.044f, .046f), tint, .06f); Bar(fore, At(fore), At(hand), new(.042f, .046f), new(.030f, .034f), tint, .08f); Bar(hand, At(hand, 0, -.02f), At(hand, 0, -.10f), new(.024f, .038f), new(.026f, .040f), pale);
            Bar(thigh, At(thigh, 0, .01f), At(shin), new(.080f, .088f), new(.056f, .062f), tint, .05f); Bar(shin, At(shin), At(foot, 0, .02f), new(.052f, .058f), new(.036f, .040f), tint, .10f);
            Bar(foot, At(foot, 0, -.05f, -.05f), At(foot, 0, -.045f, .11f), new(.040f, .038f), new(.046f, .030f), dark, 0, Vector3.UnitY); Bar(toe, At(toe, 0, .005f, 0), At(toe, 0, .002f, .07f), new(.044f, .026f), new(.036f, .020f), dark, 0, Vector3.UnitY);
        }
        // The sword lies along +Z of its bone with the edge toward -Y.
        Bar(Rig.Sword, At(Rig.Sword, 0, 0, .10f), At(Rig.Sword, 0, 0, .90f), new(.006f, .026f), new(.003f, .012f), steel, 0, -Vector3.UnitY); Bar(Rig.Sword, At(Rig.Sword, 0, 0, -.12f), At(Rig.Sword, 0, 0, .08f), new(.013f, .015f), new(.013f, .015f), dark, 0, Vector3.UnitY);
        Bar(Rig.Sword, At(Rig.Sword, 0, -.10f, .095f), At(Rig.Sword, 0, .10f, .095f), new(.010f, .012f), new(.010f, .012f), steel); Bar(Rig.Sword, At(Rig.Sword, 0, 0, -.145f), At(Rig.Sword, 0, 0, -.135f), new(.022f, .022f), new(.022f, .022f), steel, 0, Vector3.UnitY);
        if (shield)
        {
            // A small heater: a curved plate, broad on top and pointed below.
            uint first = (uint)vertices.Count; const int W = 10, H = 14; var origin = Rig.At(Rig.Shield) + new Vector3(0, .02f, .075f);
            for (int back = 0; back < 2; back++) for (int y = 0; y <= H; y++) for (int x = 0; x <= W; x++)
            {
                float v = (float)y / H, u = 2f * x / W - 1, wide = .23f * Sqrt(Max(.001f, 1 - Pow(v, 2.6f))); var normal = Vector3.Normalize(new Vector3(u * .5f, 0, 1)); float sign = back == 0 ? 1 : -1;
                vertices.Add(new(origin + new Vector3(u * wide, .27f - .62f * v, -.055f * u * u * (wide / .23f)) + normal * (sign * .006f), normal * sign, back == 0 ? right : dark, default)); weights.Add(new(Rig.Shield, 0, 0, 0, Vector4.UnitX));
            }
            for (int back = 0; back < 2; back++) for (uint y = 0; y < H; y++) for (uint x = 0; x < W; x++)
            {
                uint p = first + (uint)(back * (W + 1) * (H + 1)) + y * (W + 1) + x, q = p + W + 1; indices.AddRange(back == 0 ? [p, q, p + 1, p + 1, q, q + 1] : [p, p + 1, q, q, p + 1, q + 1]);
            }
        }
        var mesh = new Mesh([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, .05f, .62f) };
        return new(mesh, Rig.Bind, [.. Enumerable.Range(0, Rig.Count)], Rig.InverseBind, [.. weights], []);
    }
}
