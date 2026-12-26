using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Great;

using Bone = Mantis.Rendering.Bone;

/// <summary>The bones of what lies under the bell of the drowned temple: a giant salamander, nine metres long. Thirteen pieces of spine from the neck to the tail, a flat skull with its jaw, four short legs, and the gills of each side. Built looking north (-Z) with its belly on the ground, in metres.</summary>
internal static class HanzakiBones
{
    public const int Pieces = 13, Skull = 13, Jaw = 14, Leg = 15, Collar = 27, Gill = 28, Count = 30; public const float Each = .6f, First = -2.6f;
    /// <summary>Where the head sits on the neck, where the jaw turns, and how high the edge of the mouth is.</summary>
    public static readonly Vector3 Nape = new(0, .47f, First), Hinge = new(0, .38f, -2.62f); public const float Lip = .37f;
    /// <summary>How high the middle of the body lies over its belly.</summary>
    public static float High(float z) => Row(z).Y;
    /// <summary>For each place along the body: its middle, half its width and half its height.</summary>
    private static readonly Vector4[] Table = [new(-2.95f, .43f, .84f, .36f), new(-2.2f, .48f, .90f, .46f), new(-1.1f, .54f, 1.00f, .55f), new(.1f, .54f, 1.03f, .55f), new(1.1f, .49f, .86f, .49f), new(1.9f, .46f, .56f, .45f), new(2.7f, .48f, .35f, .48f), new(3.6f, .47f, .21f, .47f), new(4.3f, .40f, .115f, .34f), new(4.74f, .33f, .012f, .06f)];
    public static Vector4 Row(float z) { for (int i = 1; i < Table.Length; i++) if (z <= Table[i].X || i == Table.Length - 1) { var a = Table[i - 1]; var b = Table[i]; float t = Math.Clamp((z - a.X) / (b.X - a.X), 0, 1); return Vector4.Lerp(a, b, t * t * (3 - 2 * t) * .5f + t * .5f); } return Table[0]; }
    /// <summary>Shoulder or hip, elbow or knee, and hand or foot of a leg: 0 and 1 in front, 2 and 3 behind, even ones on the left (-X).</summary>
    public static (Vector3 A, Vector3 B, Vector3 C) Limb(int k) { float s = k % 2 == 0 ? -1 : 1; return k < 2 ? (new(s * .70f, .44f, -1.85f), new(s * 1.17f, .50f, -1.70f), new(s * 1.34f, .07f, -2.02f)) : (new(s * .58f, .42f, 1.45f), new(s * 1.06f, .52f, 1.22f), new(s * 1.27f, .07f, 1.52f)); }
    public static float Upper(int k) { var l = Limb(k); return Vector3.Distance(l.A, l.B); } public static float Lower(int k) { var l = Limb(k); return Vector3.Distance(l.B, l.C); }

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build(); public static readonly Bone[] Rest = [.. Bind.Select((b, i) => new Bone($"z{i}", -1, b.At, b.Turn, Vector3.One))];
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Bind[i].Turn) * Matrix4x4.CreateTranslation(Bind[i].At);
    private static (Vector3, Quaternion)[] Build()
    {
        var b = new (Vector3, Quaternion)[Count]; for (int i = 0; i < Pieces; i++) { float z = First + i * Each; b[i] = (new(0, High(z), z), Quaternion.Identity); } b[Skull] = (Nape, Quaternion.Identity); b[Jaw] = (Hinge, Quaternion.Identity); b[Collar] = (Nape, Quaternion.Identity); for (int k = 0; k < 2; k++) b[Gill + k] = (new((k * 2 - 1) * .80f, .62f, -2.42f), Quaternion.Identity);
        for (int k = 0; k < 4; k++) { var (p, q, r) = Limb(k); b[Leg + k * 3] = ApeBones.Frame(p, q, Vector3.UnitZ); b[Leg + k * 3 + 1] = ApeBones.Frame(q, r, Vector3.UnitZ); b[Leg + k * 3 + 2] = (r, Quaternion.Identity); } return b;
    }
}
