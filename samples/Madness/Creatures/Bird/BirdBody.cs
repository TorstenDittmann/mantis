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
        var c = new Sculpt(); const float s = .10f;
        if (small)
            // The small ones: round and firm, with a thick neck, a big head and a short bill that is half hidden in feathers.
            c.Add(Hips, new(0, .42f, .03f), new(0, .62f, -.01f), .250f, .305f, 1.04f, s, Down).Add(Belly, new(0, .62f, -.01f), new(0, .92f, -.02f), .305f, .305f, 1.03f, s, Down).Add(Chest, new(0, .92f, -.02f), new(0, 1.20f, 0), .305f, .238f, 1.03f, s, Down)
             .Add(Neck, new(0, 1.22f, 0), new(0, 1.45f, 0), .232f, .160f, 1.02f, .10f, Down).Add(Nape, new(0, 1.45f, 0), new(0, 1.62f, -.02f), .158f, .132f, 1, .08f, Down).Add(Skull, new(0, 1.690f, -.01f), new(0, 1.700f, -.075f), .142f, .118f, .94f, .06f, new(0, -.2f, 1))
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
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e); int f = Flipper + e * FlipperCount;
            c.Add(Chest, S(.13f, 1.21f, .07f), S(.15f, 1.02f, .13f), .075f, .050f, 1, .09f, Down).Add(f, S(.205f, 1.215f, .025f), S(.322f, .97f, .042f), .070f, .088f, .36f, .045f, Down).Add(f + 1, S(.322f, .97f, .042f), S(.376f, .74f, .055f), .090f, .078f, .24f, .016f, Down).Add(f + 2, S(.376f, .74f, .055f), S(.392f, .50f, .080f), .078f, .030f, .22f, .016f, Down)
             // The strong front edge of the flipper.
             .Add(f + 1, S(.326f, .97f, -.030f), S(.378f, .74f, -.006f), .026f, .020f, .7f, .018f, Down);
            c.Add(Skull, S(small ? .070f : .052f, 1.742f, -.085f), S(.046f, 1.728f, -.135f), .024f, .018f, 1, .035f, new(0, 0, 1)).Add(Leg + e, S(Wide, .36f, .02f), S(Wide, .19f, .035f), .125f, .072f, 1, .09f, Down).Add(Leg + e, S(Wide, .19f, .035f), S(Wide, .06f, .035f), .046f, .038f, 1, .03f, Down);
            for (int t = -1; t <= 1; t++) { var knuckle = S(Wide + t * .050f, .040f, -.085f); c.Add(Foot + e, S(Wide, .050f, .030f), knuckle, .036f, .029f, 1.1f, .05f, new(0, 0, -1)).Add(Foot + e, knuckle, S(Wide + t * .088f, .022f, -.205f + Abs(t) * .025f), .028f, .017f, 1.1f, .018f, new(0, 0, -1)); if (t < 1) c.Add(Foot + e, S(Wide + (t + .5f) * .07f, .020f, -.03f), S(Wide + (t + .5f) * .086f, .014f, -.155f), .014f, .010f, 3.2f, .02f, new(0, 0, -1)); }
            c.Add(Foot + e, S(Wide, .035f, .05f), S(Wide - .01f, .018f, .115f), .024f, .013f, 1, .03f, new(0, 0, 1));
        }
        return c;
    }
    private static Sculpt Under(bool small) => small ? new Sculpt().Add(Jaw, new(0, 1.650f, -.12f), new(0, 1.645f, -.205f), .046f, .028f, .85f, .03f, new(0, 0, 1)).Add(Jaw, new(0, 1.645f, -.205f), new(0, 1.632f, -.300f), .027f, .010f, .8f, .012f, new(0, 0, 1)) : new Sculpt().Add(Jaw, new(0, 1.655f, -.10f), new(0, 1.652f, -.21f), .038f, .024f, .8f, .03f, new(0, 0, 1)).Add(Jaw, new(0, 1.652f, -.21f), new(0, 1.625f, -.385f), .022f, .008f, .8f, .02f, new(0, 0, 1));

    /// <summary>What lies at a point of the skin: 0 feathers, 1 horn of the bill, 2 eye, -1 foot, 4 the inside of the mouth. Between the kinds it goes over within a cell.</summary>
    private static float Kind(Vector3 p, bool small) => small && p.Y > 1.55f ? p.Z < -.205f - .012f * Grain.At(p * 50) ? 1 : 0 : p.Y > 1.55f && p.Z < -.140f - 1.1f * Abs(p.X) - .035f * Grain.At(p * 38) ? 1 : p.Y < .155f && p.Z < .13f && Abs(p.X) > .02f ? -1 : 0;
    /// <summary>The coat of the small ones, from 0 for white to 1 for black: a black head down to the throat, a black back, flippers white on the inside.</summary>
    private static float Dark(Vector3 p, Vector3 n, ElderFlesh.Hold hold, float soft)
    {
        if (hold.A is >= Flipper and < Leg && p.Z > -.060f && Abs(p.X) > float.Lerp(.332f, .27f, Grain.Smooth(.82f, 1.05f, p.Y))) return Grain.Smooth(-.25f, -.05f, n.X * Sign(p.X) + (p.Z < 0 ? .1f : .35f) * Grain.Smooth(.6f, .2f, Abs(n.X)));
        float throat = p.Y - (1.485f - .055f * Exp(-p.X * p.X / .006f) + .04f * Grain.Smooth(-.05f, .1f, p.Z)), side = (Abs(Atan2(p.X, .02f - p.Z)) - float.Lerp(1.62f, 1.12f, Grain.Smooth(.75f, 1.42f, p.Y))) * .25f; return Grain.Smooth(-soft, soft, Max(throat, side));
    }
    /// <summary>How bare a place is: around the bill, under the flippers, in patches that itch.</summary>
    private static float Bare(Vector3 p)
    {
        float face = Grain.Smooth(-.075f, -.135f, p.Z) * Grain.Smooth(1.60f, 1.66f, p.Y), patch = Grain.Smooth(.60f, .78f, Grain.Cloud(p * new Vector3(3.1f, 2.3f, 3.1f) + new Vector3(4, 1, 2), 3)), knee = Grain.Smooth(.24f, .17f, p.Y) * Grain.Smooth(.16f, .10f, Abs(p.Z)); return Math.Clamp(Max(Max(face, patch * .9f), knee), 0, 1);
    }

    /// <param name="barbs">How many loose feathers stand off the skin, and how wide each is in metres.</param>
    public static SkinnedModel Build(ShaderMaterial look, ShaderMaterial down, float cell, int barbs, float width, bool small = false)
    {
        static Matrix4x4 At(int i) => Matrix4x4.CreateTranslation(Joint[i]); var clay = Clay(small); var under = Under(small); var hide = clay.Skin(cell); var chin = under.Skin(cell * .5f); var body = new ElderFlesh(); var coat = new ElderFlesh();
        // U runs around the bird from the middle of its breast to the middle of its back, so that no seam shows, and V is the height, both in metres.
        static Vector2 Round(Vector3 p) { bool wing = Abs(p.X) > .315f && p.Y is > .45f and < 1.10f; return wing ? new(p.Z + 2, p.Y) : new(Abs(Atan2(p.X, -p.Z)) * (p.Y > 1.4f ? .10f : .27f), p.Y); }
        body.Clay(clay, hide, (p, n) => new(Kind(p, small), small ? 0 : Bare(p), small ? Dark(p, n, clay.At(p).Hold, cell * .8f) : Grain.Smooth(-.1f, .16f, p.Z + .10f * Grain.At(p * 6) - .3f * Max(0, p.Y - 1.35f)), Math.Clamp(.55f + .45f * clay.Distance(p + n * .05f) / .05f, .2f, 1)), Round);
        body.Clay(under, chin, (p, n) => new(n.Y > .35f && p.Z < -.14f ? 4 : small && p.Z > -.205f ? 0 : 1, 0, small ? 1 : 0, 1), p => new(p.X, p.Z));
        for (int s = 0; s < 2; s++)
        {
            // Under a swollen lid. The blind ones have only a slit there.
            int side = s; var at = Side(small ? new(.104f, 1.722f, -.098f) : EyeAt, side); if (small) { for (int k = 0; k < 8; k++) at -= clay.Normal(at) * clay.Distance(at); at -= clay.Normal(at) * .0045f; } body.Sheet(20, 12, true, (u, v) => { var (sin, cos) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return at + new Vector3(a * .0135f * (side == 0 ? -1 : 1), sin * b * .021f, cos * b * .027f); }, (_, _) => new(Skull, 1), (u, v, p) => new(2, (p.Z - at.Z) / .054f + .5f, (p.Y - at.Y) / .042f + .5f, 1), new(.05f, .05f), side == 0);
            for (int t = -1; t <= 1; t++) { var claw = Side(new(Wide + t * .090f, .022f, -.215f + Abs(t) * .025f), side); body.Sheet(6, 4, true, (u, v) => { var (sin, cos) = SinCos(-u * Tau); float r = .0085f * (1 - v); return claw + new Vector3(cos * r, sin * r - v * v * .018f, -v * .042f); }, (_, _) => new(Foot + side, 1), (_, v, _) => new(1, 0, 1, 1), new(.01f, .04f), true); }
        }
        var tufts = new List<(Vector3[], float, Vector4, ElderFlesh.Hold)>(barbs);
        foreach (var (p, n, dice) in Sculpt.Scatter(hide, barbs))
        {
            float bare = small ? 0 : Bare(p); if (Kind(p, small) != 0 || dice * 7 % 1 < bare * .93f || Vector3.Distance(p, Side(small ? new(.115f, 1.722f, -.098f) : EyeAt, p.X > 0 ? 1 : 0)) < .034f) continue; var (hold, flow) = clay.At(p); var lie = flow - n * Vector3.Dot(flow, n); lie = lie.LengthSquared() < 1e-6f ? Vector3.UnitZ : Vector3.Normalize(lie);
            var stray = new Vector3(dice * 13 % 1 - .5f, dice * 29 % 1 - .5f, dice * 47 % 1 - .5f); bool head = p.Y > 1.55f, wing = Abs(p.X) > .315f; float length = (head ? .013f : wing ? .012f : .034f) * (small ? .75f : 1) * (.7f + .7f * (dice * 17 % 1)) * (1 + 1.1f * Grain.Smooth(.2f, .6f, bare)); var one = Vector3.Normalize(lie + n * (.10f + .5f * bare) + stray * .16f); var two = Vector3.Normalize(lie - n * .02f + stray * .24f); var a = p - n * .001f; tufts.Add(([a, a + one * length * .5f, a + one * length * .5f + two * length * .5f], width * (head || wing ? .6f : 1), new(5, bare, small ? Dark(p, n, hold, .006f) : p.Y + .16f * Grain.Smooth(-.02f, .08f, p.Z) + .10f * Grain.Smooth(.07f, 0, Abs(p.X)) + .05f * (dice - .5f) > 1.51f ? 1 : Grain.Smooth(-.1f, .16f, p.Z + .10f * Grain.At(p * 6)), dice), hold));
        }
        // Stiff quills at the end of the tail.
        for (int i = 0; i < 22; i++) { float x = (i / 21f - .5f) * 2, dice = i * .618f % 1; var a = new Vector3(x * .070f, .125f + .015f * dice, .33f); var way = Vector3.Normalize(new Vector3(x * .35f, -.62f + .1f * dice, 1)); tufts.Add(([a, a + way * .07f, a + Vector3.Normalize(way + new Vector3(0, -.12f, 0)) * (.13f + .04f * dice)], .010f, new(5, 0, 1, dice), new(Tail, 1))); }
        coat.Hairs(tufts); return new([body.Part("body", look, At), coat.Part("down", down, At)], Rest, []);
    }
}
