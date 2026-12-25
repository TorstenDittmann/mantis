using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The body of a Weddell seal, two and a half metres of fat with a small face, lying on its belly with the nose toward -Z. It is one net around a line, so
/// that nothing bulges where two shapes meet, and sags where the snow carries it.
/// </summary>
internal static class SealBody
{
    public const int Chest = 0, Neck = 1, Head = 2, Waist = 3, Hind = 4, Fan = 5, Fore = 7, Bones = 9;
    public static readonly Vector3[] Joint = [new(0, .24f, -.35f), new(0, .20f, -.72f), new(0, .26f, -1.00f), new(0, .24f, .20f), new(0, .14f, .72f), new(-.05f, .085f, 1.10f), new(.05f, .085f, 1.10f), new(-.29f, .13f, -.52f), new(.29f, .13f, -.52f)];
    public static readonly int[] Parent = [-1, Chest, Neck, Chest, Waist, Hind, Hind, Chest, Chest];
    public static readonly Bone[] Rest = [.. Joint.Select((j, i) => new Bone($"s{i}", -1, j, Quaternion.Identity, Vector3.One))];
    // Where along the body, the top, the underside, half the width.
    private static readonly Vector4[] Shape =
    [
        new(-1.330f, .305f, .305f, 0), new(-1.325f, .338f, .272f, .032f), new(-1.300f, .358f, .238f, .055f), new(-1.245f, .374f, .212f, .076f), new(-1.180f, .410f, .196f, .094f), new(-1.10f, .446f, .176f, .114f), new(-1.00f, .452f, .148f, .134f), new(-.88f, .440f, .098f, .160f), new(-.72f, .452f, .040f, .222f),
        new(-.50f, .515f, .006f, .315f), new(-.20f, .590f, 0, .400f), new(.12f, .600f, 0, .410f), new(.45f, .500f, 0, .345f), new(.75f, .345f, 0, .235f), new(.98f, .215f, .012f, .135f), new(1.12f, .140f, .034f, .072f), new(1.20f, .088f, .088f, 0),
    ];
    private static float Bump(Vector3 p, Vector3 at, float wide) => Exp(-(p - at).LengthSquared() / (wide * wide));
    private static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;
    /// <summary>A point of the skin: <paramref name="turn"/> 0 is the back, a quarter the right flank, a half the belly on the snow.</summary>
    public static Vector3 Flesh(float turn, float z)
    {
        var o = OrcaBody.Along(Shape, z); float fat = Grain.Smooth(-.95f, -.45f, z) * Grain.Smooth(1.1f, .6f, z), mid = float.Lerp(o.Z, o.Y, float.Lerp(.48f, .34f, fat)); var (s, c) = SinCos(turn * Tau); if (c < 0) c = -Pow(-c, float.Lerp(1, .55f, fat));
        var p = new Vector3(s * o.W, mid + c * (c < 0 ? mid - o.Z : o.Y - mid), z); var way = Vector3.Normalize(new Vector3(s, c, 0) + 1e-5f * Vector3.UnitY); var q = p with { X = Abs(p.X) };
        // Two pads that carry the whiskers, with a groove between them; the brows; a chin; folds in the neck and where the fat of the flank rests.
        float add = .020f * Bump(q, new(.034f, .285f, -1.295f), .034f) + .010f * Bump(q, new(.058f, .392f, -1.165f), .035f) - .010f * Bump(q, new(.072f, .352f, -1.205f), .024f) - .010f * Bump(q, new(0, .30f, -1.33f), .016f);
        add += .008f * Sin(z * 52) * Grain.Smooth(-1.0f, -.92f, z) * Grain.Smooth(-.62f, -.75f, z) * (.4f + .6f * Max(0, -c + .4f)) + .010f * fat * (Grain.At(p * 5.3f) - .5f) + .008f * fat * Sin(z * 24 + 2 * Grain.At(p * 4)) * Exp(-Pow((c + .35f) / .35f, 2));
        return p + way * add;
    }
    private static readonly float[] Knots = [-1.12f, -.90f, -.45f, .25f, .85f]; private static readonly int[] Follow = [Head, Neck, Chest, Waist, Hind];
    private static ElderFlesh.Hold Held(float z) { int i = 0; while (i < 3 && z > Knots[i + 1]) i++; float t = Grain.Smooth(0, 1, (z - Knots[i]) / (Knots[i + 1] - Knots[i])); return new(Follow[i], 1 - t, Follow[i + 1], t); }
    private static float Long(float v) => v < .45f ? float.Lerp(-1.33f, -.85f, Pow(v / .45f, 1.35f)) : float.Lerp(-.85f, 1.20f, (v - .45f) / .55f);

    private static ShaderMaterial Look => field ??= Stock.Core.Surface("creatures_seal").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), new MaterialState { Blend = MaterialBlend.Opaque });
    private static SkinnedModel? _near, _far; public static void Forget() => _near = _far = null;
    public static SkinnedModel Near => _near ??= Build(96, 170, true).Drawn();
    public static SkinnedModel Far => _far ??= Build(28, 44, false).Drawn();

    public static IEnumerable<bool> Load() { _ = Far; yield return true; _ = Near; yield return true; }

    private static SkinnedModel Build(int around, int along, bool fine)
    {
        // The vertex color is where a point lies on the resting body, and its kind: 0 fur, 1 a flipper, 2 a claw, 3 an eye, 4 a whisker.
        var body = new ElderFlesh(); body.Sheet(around, along, true, (u, v) => Flesh(u, Long(v)), (_, v) => Held(Long(v)), (_, _, p) => new(p, 0), new(1.8f, 2.6f), true);
        for (int e = 0; e < 2; e++)
        {
            int side = e; Vector3 S(float x, float y, float z) => Side(new(x, y, z), side);
            var eye = Flesh(side == 0 ? 1 - .168f : .168f, -1.212f); var way = Vector3.Normalize(eye - new Vector3(0, .30f, -1.19f)); eye -= way * .0085f; body.Sheet(20, 14, true, (u, v) => { var (a, b) = SinCos(-u * Tau); var (c, d) = SinCos(v * PI); return eye + new Vector3(d, a * c, b * c) * .0235f; }, (_, _) => new(Head, 1), (u, v, p) => new((p - eye) / .0235f, 3), new(.05f, .05f), true);
            // Fore flippers: short, with five fingers under the skin.
            body.Sheet(24, 14, true, (u, v) =>
            {
                var (a, b) = SinCos(-u * Tau); float half = (.082f + .035f * Sin(Min(1, v * 1.1f) * PI * .8f)) * Sqrt(Max(0, 1 - Pow(v, 6))), thick = (.034f * (1 - v) + .009f) * Sqrt(Max(0, 1 - Pow(v, 8))) * (1 + .25f * v * Cos(b * 14)); float tip = .045f * v * (.6f - b) ;
                return S(.265f, .135f, -.55f) + S(.30f, -.115f - .02f * v, .24f) * v + Vector3.Normalize(new Vector3(side == 0 ? .62f : -.62f, 0, 1)) * (b * half) + new Vector3(0, a * thick, -tip);
            }, (_, v) => new(Fore + side, Grain.Smooth(0, .3f, v) * .98f + .02f, Chest, 1 - Grain.Smooth(0, .3f, v)), (_, v, p) => new(p.X, p.Y, p.Z, 1), new(.25f, .4f), side == 0);
            if (fine) for (int k = 0; k < 5; k++) { float f = (k / 4f - .5f) * 1.5f; var root = S(.265f, .135f, -.55f) + S(.30f, -.125f, .24f) * (.95f - .05f * k) + Vector3.Normalize(new Vector3(side == 0 ? .62f : -.62f, 0, 1)) * (-f * .062f); var to = S(.020f, -.010f, .008f); body.Sheet(6, 4, true, (u, v) => { var (a, b) = SinCos(-u * Tau); float r = .0042f * (1 - v); return root + to * (v * 1.5f) + new Vector3(0, a * r, b * r); }, (_, _) => new(Fore + side, 1), (_, _, p) => new(p, 2), new(.02f, .03f), side == 0); }
            // The hind ones lie against each other like two hands, and are fans when they open.
            body.Sheet(24, 14, true, (u, v) =>
            {
                var (a, b) = SinCos(-u * Tau); float half = (.040f + .098f * v) * Sqrt(Max(0, 1 - Pow(v, 10))), thick = (.020f * (1 - v) + .006f) * (1 + .3f * v * Cos(b * 14)) * Sqrt(Max(0, 1 - Pow(v, 10))); float fork = .055f * v * v * b * b;
                return S(.045f, .090f, 1.10f) + S(.075f, .010f, .30f) * v + new Vector3(0, 0, fork) + S(.30f, 1, 0) * (b * half) * (b < 0 ? .55f : 1) + S(1, -.3f, 0) * (a * thick);
            }, (_, v) => new(Fan + side, Grain.Smooth(0, .2f, v) * .98f + .02f, Hind, 1 - Grain.Smooth(0, .2f, v)), (_, _, p) => new(p, 1), new(.25f, .4f), side == 1);
        }
        if (fine)
        {
            var hairs = new List<(Vector3[], float, Vector4, ElderFlesh.Hold)>();
            for (int i = 0; i < 44; i++)
            {
                int side = i & 1; float row = i / 2 % 4, k = i / 8, dice = i * .618f % 1, turn = .175f + .030f * row + .012f * dice; var root = Flesh(side == 0 ? 1 - turn : turn, -1.305f + .011f * k); var way = Vector3.Normalize(Side(new Vector3(.9f, -.25f - .10f * row, -.25f + .12f * k), side)); float length = .045f + .055f * dice; Vector4 c = new(root, 4);
                hairs.Add(([root, root + way * length * .5f, root + way * length + new Vector3(0, -.012f, .012f)], .0012f, c, new(Head, 1)));
            }
            for (int i = 0; i < 8; i++) { int side = i & 1; var root = Flesh(side == 0 ? 1 - .10f : .10f, -1.20f + .006f * i); hairs.Add(([root, root + Side(new(.010f, .018f, -.006f), side), root + Side(new(.024f, .030f, -.004f), side)], .0010f, new(root, 4), new(Head, 1))); }
            body.Hairs(hairs);
        }
        return new([body.Part("seal", Look, i => Matrix4x4.CreateTranslation(Joint[i]))], Rest, []);
    }
}
