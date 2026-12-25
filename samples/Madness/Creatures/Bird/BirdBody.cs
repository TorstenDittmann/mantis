using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The body of a penguin, built as one of the six-foot birds that have lived below the city for longer than there are men. It looks north (-Z).
/// The small ones of the shore are the same body, smaller and rounder.
/// </summary>
internal static class BirdBody
{
    public const int Hips = 0, Belly = 1, Chest = 2, Neck = 3, Nape = 4, Skull = 5, Jaw = 6, Flipper = 7, FlipperCount = 3, Leg = 13, Foot = 15, Tail = 17, Bones = 18;
    public const float Tall = 1.85f, Ankle = .055f, Hip = .34f, Wide = .135f;
    /// <summary>Where each joint is. All bones are straight in the bind pose, so a pose is only what each of them turns.</summary>
    public static readonly Vector3[] Joint =
    [
        new(0, .40f, .02f), new(0, .70f, 0), new(0, 1.02f, 0), new(0, 1.36f, 0), new(0, 1.52f, -.015f), new(0, 1.64f, -.03f), new(0, 1.662f, -.10f),
        new(-.215f, 1.20f, .03f), new(-.325f, .96f, .045f), new(-.375f, .74f, .055f), new(.215f, 1.20f, .03f), new(.325f, .96f, .045f), new(.375f, .74f, .055f),
        new(-Wide, Hip, .03f), new(Wide, Hip, .03f), new(-Wide, Ankle, .03f), new(Wide, Ankle, .03f), new(0, .26f, .22f),
    ];
    public static readonly int[] Parent = [-1, Hips, Belly, Chest, Neck, Nape, Skull, Chest, 7, 8, Chest, 10, 11, -1, -1, -1, -1, Hips];
    public static readonly Bone[] Rest = [.. Joint.Select((j, i) => new Bone($"b{i}", -1, j, Quaternion.Identity, Vector3.One))];
    public static readonly Vector3 EyeAt = new(.078f, 1.715f, -.105f), Tip = new(0, 1.628f, -.415f);
    private static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;
    private static readonly Vector3 Down = new(0, -1, .12f);

    private static Sculpt Clay(bool small)
    {
        var c = new Sculpt(); const float s = .10f, Even = .015f;
        if (small)
            // Where two round pieces of the same width meet they need no clay between them, or the bird gets rings. The small ones: round and firm, with a thick neck, a big head and a short bill that is half hidden in feathers.
            c.Add(Hips, new(0, .42f, .03f), new(0, .62f, -.01f), .250f, .305f, 1.04f, Even, Down).Add(Belly, new(0, .62f, -.01f), new(0, .92f, -.02f), .305f, .305f, 1.03f, Even, Down).Add(Chest, new(0, .92f, -.02f), new(0, 1.20f, 0), .305f, .238f, 1.03f, Even, Down)
             .Add(Neck, new(0, 1.22f, 0), new(0, 1.45f, 0), .232f, .160f, 1.02f, Even, Down).Add(Nape, new(0, 1.45f, 0), new(0, 1.62f, -.02f), .158f, .132f, 1, .03f, Down).Add(Skull, new(0, 1.690f, -.01f), new(0, 1.700f, -.075f), .142f, .118f, .94f, .06f, new(0, -.2f, 1))
             .Add(Skull, new(0, 1.690f, -.14f), new(0, 1.678f, -.205f), .072f, .045f, .85f, .05f, new(0, 0, 1)).Add(Skull, new(0, 1.678f, -.20f), new(0, 1.668f, -.275f), .038f, .026f, .75f, .025f, new(0, 0, 1)).Add(Skull, new(0, 1.668f, -.275f), new(0, 1.640f, -.325f), .026f, .010f, .8f, .012f, new(0, 0, 1))
             .Add(Tail, new(0, .27f, .20f), new(0, .10f, .385f), .085f, .022f, 2.0f, .08f, new(0, -.7f, .7f));
        else c.Add(Hips, new(0, .42f, .03f), new(0, .62f, 0), .245f, .292f, 1.06f, s, Down).Add(Belly, new(0, .62f, 0), new(0, .92f, -.01f), .292f, .282f, 1.04f, s, Down).Add(Chest, new(0, .92f, -.01f), new(0, 1.20f, .01f), .280f, .212f, 1.06f, s, Down)
         .Add(Neck, new(0, 1.22f, .01f), new(0, 1.45f, 0), .200f, .128f, 1.02f, .12f, Down).Add(Nape, new(0, 1.45f, 0), new(0, 1.60f, -.02f), .122f, .104f, 1, .08f, Down)
         // A paunch that hangs, a breastbone that shows, and shoulder blades: this is an old and hungry race.
         .Add(Hips, new(0, .40f, -.12f), new(0, .52f, -.15f), .165f, .150f, 1.25f, .09f, Down).Add(Chest, new(0, 1.18f, -.175f), new(0, .92f, -.255f), .030f, .036f, .8f, .07f, Down)
         .Add(Skull, new(0, 1.695f, -.02f), new(0, 1.700f, -.075f), .103f, .088f, .92f, .06f, new(0, -.2f, 1)).Add(Skull, new(0, 1.690f, -.13f), new(0, 1.678f, -.21f), .058f, .038f, .82f, .05f, new(0, 0, 1))
         .Add(Skull, new(0, 1.682f, -.20f), new(0, 1.655f, -.345f), .032f, .020f, .72f, .03f, new(0, 0, 1)).Add(Skull, new(0, 1.655f, -.345f), Tip, .020f, .0085f, .8f, .02f, new(0, 0, 1))
         .Add(Tail, new(0, .27f, .20f), new(0, .10f, .385f), .085f, .022f, 2.0f, .08f, new(0, -.7f, .7f));
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e);
            c.Add(Chest, S(.13f, 1.21f, .07f), S(.15f, 1.02f, .13f), .075f, .050f, 1, .09f, Down);
            c.Add(Skull, S(small ? .070f : .052f, 1.742f, -.085f), S(.046f, 1.728f, -.135f), .024f, .018f, 1, .035f, new(0, 0, 1)).Add(Leg + e, S(Wide, .36f, .02f), S(Wide, .19f, .035f), .125f, .072f, 1, .09f, Down).Add(Leg + e, S(Wide, .19f, .035f), S(Wide, .06f, .035f), .046f, .038f, 1, .03f, Down);
            for (int t = -1; t <= 1; t++) { var knuckle = S(Wide + t * .050f, .040f, -.085f); c.Add(Foot + e, S(Wide, .050f, .030f), knuckle, .036f, .029f, 1.1f, .05f, new(0, 0, -1)).Add(Foot + e, knuckle, S(Wide + t * .088f, .022f, -.205f + Abs(t) * .025f), .028f, .017f, 1.1f, .018f, new(0, 0, -1)); if (t < 1) c.Add(Foot + e, S(Wide + (t + .5f) * .07f, .020f, -.03f), S(Wide + (t + .5f) * .086f, .014f, -.155f), .014f, .010f, 3.2f, .02f, new(0, 0, -1)); }
            c.Add(Foot + e, S(Wide, .035f, .05f), S(Wide - .01f, .018f, .115f), .024f, .013f, 1, .03f, new(0, 0, 1));
        }
        return c;
    }
    // The blade of the flipper: height (downward), its front edge, its back edge, half its thickness.
    private static readonly Vector4[] Blade = [new(-1.24f, -.010f, .055f, .030f), new(-1.10f, -.045f, .085f, .030f), new(-.97f, -.055f, .100f, .027f), new(-.80f, -.040f, .110f, .021f), new(-.62f, -.005f, .117f, .015f), new(-.45f, .055f, .115f, .009f)];
    private static float Spar(float y) => y > .97f ? float.Lerp(.322f, .205f, (y - .97f) / .245f) : y > .74f ? float.Lerp(.376f, .322f, (y - .74f) / .23f) : float.Lerp(.392f, .376f, (y - .50f) / .24f);
    private static Sculpt Under(bool small) => small ? new Sculpt().Add(Jaw, new(0, 1.650f, -.12f), new(0, 1.645f, -.205f), .046f, .028f, .85f, .03f, new(0, 0, 1)).Add(Jaw, new(0, 1.645f, -.205f), new(0, 1.632f, -.300f), .027f, .010f, .8f, .012f, new(0, 0, 1)) : new Sculpt().Add(Jaw, new(0, 1.655f, -.10f), new(0, 1.652f, -.21f), .038f, .024f, .8f, .03f, new(0, 0, 1)).Add(Jaw, new(0, 1.652f, -.21f), new(0, 1.625f, -.385f), .022f, .008f, .8f, .02f, new(0, 0, 1));

    /// <summary>What lies at a point of the skin: 0 feathers, 1 horn of the bill, 2 eye, -1 foot, 4 the inside of the mouth. Between the kinds it goes over within a cell.</summary>
    private static float Kind(Vector3 p, bool small) => small && p.Y > 1.55f ? p.Z < -.205f - .012f * Grain.At(p * 50) ? 1 : 0 : p.Y > 1.55f && p.Z < -.140f - 1.1f * Abs(p.X) - .035f * Grain.At(p * 38) ? 1 : p.Y < .155f && p.Z < .13f && Abs(p.X) > .02f ? -1 : 0;
    /// <summary>The coat of the small ones, from 0 for white to 1 for black: a black head down to the throat, a black back, flippers white on the inside.</summary>
    private static float Dark(Vector3 p, float soft)
    {
        float throat = p.Y - (1.485f - .055f * Exp(-p.X * p.X / .006f) + .04f * Grain.Smooth(-.05f, .1f, p.Z)), side = (Abs(Atan2(p.X, .02f - p.Z)) - float.Lerp(1.62f, 1.12f, Grain.Smooth(.75f, 1.42f, p.Y))) * .25f; return Grain.Smooth(-soft, soft, Max(throat, side));
    }
    /// <summary>How bare a place is: around the bill, under the flippers, in patches that itch.</summary>
    private static float Bare(Vector3 p)
    {
        float face = Grain.Smooth(-.075f, -.135f, p.Z) * Grain.Smooth(1.60f, 1.66f, p.Y), patch = Grain.Smooth(.60f, .78f, Grain.Cloud(p * new Vector3(3.1f, 2.3f, 3.1f) + new Vector3(4, 1, 2), 3)), knee = Grain.Smooth(.24f, .17f, p.Y) * Grain.Smooth(.16f, .10f, Abs(p.Z)); return Math.Clamp(Max(Max(face, patch * .9f), knee), 0, 1);
    }

    /// <param name="barbs">How many loose feathers stand off the skin, and how wide each is in metres.</param>
    public static IEnumerable<SkinnedModel?> Build(ShaderMaterial look, ShaderMaterial down, float cell, int barbs, float width, bool small = false)
    {
        var sip = new Sip(); (Vector3[] At, Vector3[] Normal, uint[] Faces) hide = default, chin = default;
        static Matrix4x4 At(int i) => Matrix4x4.CreateTranslation(Joint[i]); var clay = Clay(small); var under = Under(small); foreach (var _ in clay.Skin(cell, sip, s => hide = s)) yield return null; foreach (var _ in under.Skin(cell * .5f, sip, s => chin = s)) yield return null; var body = new ElderFlesh(); var coat = new ElderFlesh();
        // U runs around the bird from the middle of its breast to the middle of its back, so that no seam shows, and V is the height, both in metres.
        static Vector2 Round(Vector3 p) => new(Abs(Atan2(p.X, -p.Z)) * (p.Y > 1.4f ? .10f : .27f), p.Y);
        foreach (var _ in body.Clay(clay, hide, (p, n) => new(Kind(p, small), small ? 0 : Bare(p), small ? Dark(p, cell * .8f) : Grain.Smooth(-.1f, .16f, p.Z + .10f * Grain.At(p * 6) - .3f * Max(0, p.Y - 1.35f)), Math.Clamp(.55f + .45f * clay.Distance(p + n * .05f) / .05f, .2f, 1)), Round, sip)) yield return null;
        body.Clay(under, chin, (p, n) => new(n.Y > .35f && p.Z < -.14f ? 4 : small && p.Z > -.205f ? 0 : 1, 0, small ? 1 : 0, 1), p => new(p.X, p.Z));
        for (int s = 0; s < 2; s++)
        {
            // The flipper: a stiff narrow blade that is joined to the body only at the shoulder, thick at its front edge and thin behind.
            int wing = s, joint = Flipper + s * FlipperCount; bool fine = cell < .015f; float push = small ? .022f : .008f;
            body.Sheet(fine ? 28 : 12, fine ? 36 : 14, true, (u, v) =>
            {
                var (a, b) = SinCos(-u * Tau); float y = float.Lerp(1.235f, .455f, v); var o = OrcaBody.Along(Blade, -y); float close = Sqrt(Max(0, 1 - Pow(v, 9))) * Sqrt(Min(1, v * 14 + .05f)); float half = (o.Z - o.Y) * .5f * close, z = (o.Y + o.Z) * .5f + b * half; float thick = o.W * close * Sqrt(Max(0, 1 - b * b)) * (1 - .45f * b) / Max(.2f, Abs(a));
                return Side(new(Spar(y) + push * Grain.Smooth(1.2f, 1.0f, y) + a * thick, y, z), wing);
            }, (_, v) => { float y = float.Lerp(1.235f, .455f, v); float elbow = Grain.Smooth(1.02f, .92f, y), wrist = Grain.Smooth(.79f, .69f, y); return new(joint, 1 - elbow, joint + 1, elbow * (1 - wrist), joint + 2, elbow * wrist); }, (u, _, p) => new(0, -1, Grain.Smooth(-.25f, .05f, Sin(-u * Tau) + .55f * Pow(Abs(Cos(u * Tau)), 9)), 1), new(.30f, -.78f), wing == 0);
            // Under a swollen lid. The blind ones have only a slit there.
            int side = s; var at = Side(small ? new(.104f, 1.722f, -.098f) : EyeAt, side); if (small) { for (int k = 0; k < 8; k++) at -= clay.Normal(at) * clay.Distance(at); at -= clay.Normal(at) * .0045f; } body.Sheet(20, 12, true, (u, v) => { var (sin, cos) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return at + new Vector3(a * .0135f * (side == 0 ? -1 : 1), sin * b * .021f, cos * b * .027f); }, (_, _) => new(Skull, 1), (u, v, p) => new(2, (p.Z - at.Z) / .054f + .5f, (p.Y - at.Y) / .042f + .5f, 1), new(.05f, .05f), side == 0);
            for (int t = -1; t <= 1; t++) { var claw = Side(new(Wide + t * .090f, .022f, -.215f + Abs(t) * .025f), side); body.Sheet(6, 4, true, (u, v) => { var (sin, cos) = SinCos(-u * Tau); float r = .0085f * (1 - v); return claw + new Vector3(cos * r, sin * r - v * v * .018f, -v * .042f); }, (_, _) => new(Foot + side, 1), (_, v, _) => new(1, 0, 1, 1), new(.01f, .04f), true); }
        }
        var tufts = new List<(Vector3[], float, Vector4, ElderFlesh.Hold)>(); var tiles = new List<(Vector3, Vector3, Vector3, float, float, Vector4, ElderFlesh.Hold)>(barbs);
        foreach (var (p, n, dice) in Sculpt.Scatter(hide, barbs))
        {
            if (sip.Full) yield return null;
            float bare = small ? 0 : Bare(p); if (Kind(p, small) != 0 || dice * 7 % 1 < bare * .93f || Vector3.Distance(p, Side(small ? new(.115f, 1.722f, -.098f) : EyeAt, p.X > 0 ? 1 : 0)) < .034f) continue; var (hold, flow) = clay.At(p); var lie = flow - n * Vector3.Dot(flow, n); lie = lie.LengthSquared() < 1e-6f ? Vector3.UnitZ : Vector3.Normalize(lie);
            var stray = new Vector3(dice * 13 % 1 - .5f, dice * 29 % 1 - .5f, dice * 47 % 1 - .5f); bool head = p.Y > 1.55f, wing = Abs(p.X) > .315f; float length = (head ? .013f : wing ? .012f : .034f) * (small ? .75f : 1) * (.7f + .7f * (dice * 17 % 1)) * (1 + 1.1f * Grain.Smooth(.2f, .6f, bare)); var way = Vector3.Normalize(lie + n * (.05f + .30f * bare) + stray * (dice < .06f ? .30f : .13f)); tiles.Add((p - n * .0008f, way, n, length, width * (head ? .7f : 1) * (.8f + .5f * (dice * 23 % 1)), new(5, bare, small ? Dark(p, .006f) : p.Y + .16f * Grain.Smooth(-.02f, .08f, p.Z) + .10f * Grain.Smooth(.07f, 0, Abs(p.X)) + .05f * (dice - .5f) > 1.51f ? 1 : Grain.Smooth(-.1f, .16f, p.Z + .10f * Grain.At(p * 6)), dice), hold));
        }
        // Stiff quills at the end of the tail.
        for (int i = 0; i < 22; i++) { float x = (i / 21f - .5f) * 2, dice = i * .618f % 1; var a = new Vector3(x * .070f, .125f + .015f * dice, .33f); var way = Vector3.Normalize(new Vector3(x * .35f, -.62f + .1f * dice, 1)); tufts.Add(([a, a + way * .07f, a + Vector3.Normalize(way + new Vector3(0, -.12f, 0)) * (.13f + .04f * dice)], .010f, new(5, 0, 1, dice), new(Tail, 1))); }
        for (int i = 0; i < tiles.Count; i += 4000) { body.Leaves(tiles.Skip(i).Take(4000)); if (sip.Full) yield return null; } coat.Hairs(tufts); var one = body.Part("body", look, At); yield return null; yield return new([one, coat.Part("down", down, At)], Rest, []);
    }
}
