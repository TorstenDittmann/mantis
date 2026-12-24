using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Elderly;

namespace MantisProject;

/// <summary>The skin of an Old One. The vertex color says what a point is made of, for Art/creatures/elder.glsl.</summary>
internal static class ElderSkin
{
    // What the skin is made of: x is the number of the tissue, y how open to the light it is, z how thin, w how rough or worn.
    private const float Hide = 0, Pale = 1, Star = 2, Foot = 3, Tube = 4, Sail = 5, Ball = 6, Lid = 7, Maw = 8, Cilia = 9, Gill = 10;
    private static float Smooth(float a, float b, float x) => Grain.Smooth(a, b, x);
    private static Vector4 Paint(float tissue, float open, float thin = 0, float worn = 0) => new(tissue, Math.Clamp(open, 0, 1), thin, worn);

    /// <summary>One amount of detail. 1 is for a body that you stand next to.</summary>
    public static SkinnedModel Build(ShaderMaterial flesh, ShaderMaterial hair, float detail) => Sip.Whole(Steps(flesh, hair, detail));
    /// <summary>The same, a little at a time. The last step is the model.</summary>
    public static IEnumerable<SkinnedModel?> Steps(ShaderMaterial flesh, ShaderMaterial hair, float detail)
    {
        int N(int n, int least = 3) => Math.Max(least, (int)Round(n * detail));
        var body = new ElderFlesh(); Barrel(body, N(260, 40), N(170, 24)); yield return null; Neck1(body, N(250, 25), N(20, 4)); yield return null; Bulb(body, N(120, 20), N(40, 8)); yield return null; Head(body, N(150, 30), N(44, 10)); yield return null; for (int s = 0; s < Sides; s++) { EyeOf(body, s, N(20, 6), N(12, 4)); MouthOf(body, s, N(14, 5), N(16, 4)); LegOf(body, s, N(26, 7), N(52, 10)); }
        var parts = new List<SkinPart> { body.Part("body", flesh, Bind) };
        for (int s = 0; s < Sides; s++) { var arm = new ElderFlesh(); ArmOf(arm, s, detail); yield return null; parts.Add(arm.Part($"arm{s}", flesh, Bind)); yield return null; }
        var sails = new ElderFlesh(); for (int s = 0; s < Sides; s++) { Sails(sails, s, N(9, 2), N(44, 6), N(8, 4)); yield return null; } parts.Add(sails.Part("wings", flesh, Bind)); yield return null;
        if (detail > .3f) { var fur = new ElderFlesh(); Wires(fur, detail); yield return null; parts.Add(fur.Part("cilia", hair, Bind)); }
        yield return new([.. parts], Rest, []);
    }
    /// <summary>The bones of the bind pose.</summary>
    public static readonly Bone[] Rest = [.. Enumerable.Range(0, Bones).Select(i => { Matrix4x4.Decompose(Bind(i), out _, out var turn, out var at); return new Bone($"b{i}", -1, at, turn, Vector3.One); })];

    // ---- The barrel: staves of muscle under a hide that has been folded for forty million years.

    private static Vector3 BarrelAt(float u, float v)
    {
        float way = -u * Tau, y = Low - .02f + (High - Low + .04f) * v, r = Round5(way, y), f = Furrow(way); var on = Out(way); var p = on * r + new Vector3(0, y, 0);
        float a = way * Sides / Tau; a = Abs(a - Round(a)) * 2; float t = (y - Low) / (High - Low), ends = Smooth(.16f, .0f, t) + Smooth(.84f, 1, t);
        // Strands of muscle run down the staves, and the hide lies across them in folds that gather where it bends.
        float strands = Sin(a * 22 + 2.2f * Grain.At(p * 3.1f)) * Smooth(1, .7f, a) * Smooth(0, .25f, a), rings = Grain.Folds(new(on.X * 1.6f, y * 15 + 1.2f * Grain.At(p * 4), on.Z * 1.6f), 2) - .75f, cracks = Grain.Folds(new Vector3(on.X * 7, y * 6, on.Z * 7) + new Vector3(4, 2, 8), 3) - .7f;
        float lumps = Grain.Cloud(p * 5.5f + new Vector3(3, 1, 2), 3) - .5f, belt = Exp(-Pow((y - Belt) / .10f, 2)) * Smooth(.5f, .12f, a);
        r += .0045f * strands * (1 - ends) + rings * (.012f + .022f * ends + .016f * belt) + cracks * .015f * (1 - .6f * f) + lumps * .022f;
        // The arms sit on a swelling in the middle of each stave, with a groove around it.
        float d = Sqrt(Pow(a * r * .63f, 2) + Pow(y - Belt, 2)); r += .062f * Exp(-Pow(d / .125f, 2));
        return on * r + new Vector3(0, y, 0);
    }
    private static void Barrel(ElderFlesh to, int columns, int rows) => to.Sheet(columns, rows, true, BarrelAt, (_, v) => Spinal(Low - .02f + (High - Low + .04f) * v), (u, v, p) =>
    {
        float way = -u * Tau, r = Sqrt(p.X * p.X + p.Z * p.Z), y = p.Y; return Paint(Hide, (1 - .72f * Furrow(way)) * Math.Clamp(1 + (r - Round5(way, y)) * 26, .45f, 1.1f), 0, Smooth(.2f, 0, Furrow(way)));
    }, new(3.0f, High - Low));
    private static ElderFlesh.Hold Spinal(float y) { float x = Math.Clamp((y - Low) / SpinePiece, 0, SpineCount - 1.001f); int i = (int)x; float f = x - i; f = f * f * (3 - 2 * f); return new(Spine + i, 1 - f, Spine + i + 1, f); }

    // ---- The neck: a bulb with slits like gills.

    private static float Slit(float a, float v) { float x = a * 5 + .22f * Sin(v * 3 + a * 9), d = (x - Round(x)) / .13f; return Exp(-d * d) * Smooth(.05f, .30f, v) * Smooth(.95f, .70f, v); }
    private static void Neck1(ElderFlesh to, int columns, int rows) => to.Sheet(columns, rows, true, (u, v) =>
    {
        float way = -u * Tau, y = High - .035f + (Neck - High + .05f) * v, r = .172f + .036f * Sin(PI * Math.Clamp(v * 1.05f - .02f, 0, 1)) - .058f * Pow(v, 1.6f) - .060f * Pow(1 - Math.Min(1, v / .22f), 2); float a = way * Sides / Tau; a -= Round(a);
        // Under the skin ten cords run up from the staves, cross over and hold the head. Every gill is a flap that overlaps the next one.
        r *= 1 + .05f * Cos(way * Sides); float slit = Slit(a, v), body = Smooth(0, .15f, v) * Smooth(1, .85f, v), one = Pow(Abs(Cos(way * 5 + v * 1.5f)), 6), two = Pow(Abs(Cos(way * 5 - v * 1.5f + 1.1f)), 6), x = a * 5 + .22f * Sin(v * 3 + a * 9); x -= Floor(x); r += body * (.013f * Math.Max(one, two) + .013f * Pow(1 - x, 2.2f) - .017f * slit) + .003f * Sin(v * 40 + 3 * Grain.At(new(way * 2, v * 3, 1))) * body; r += .008f * (Grain.Folds(new(Out(way).X * 3, y * 22, Out(way).Z * 3), 2) - .7f); return Out(way) * r + new Vector3(0, y, 0);
    }, (_, v) => v < .5f ? new(Spine + SpineCount - 1, 1 - 2 * v, Throat, 2 * v) : new(Throat, 2 - 2 * v, Skull, 2 * v - 1), (u, v, p) => { float a = -u * Sides; a -= Round(a); float slit = Slit(a, v); return Paint(Gill, 1 - .75f * slit - .4f * Smooth(.2f, 0, v) - .3f * Smooth(.75f, 1, v), .2f, slit); }, new(1.1f, .2f));

    /// <summary>The bulb below the barrel, that the legs grow out of like roots.</summary>
    private static void Bulb(ElderFlesh to, int columns, int rows) => to.Sheet(columns, rows, true, (u, v) =>
    {
        float way = -u * Tau, t = PI * (.22f + .78f * (1 - v)), y = Low - .075f + .165f * Cos(t), r = .205f * Sin(t); float a = way * Sides / Tau; a = Abs(a - Round(a)) * 2; var p = Out(way) * r + new Vector3(0, y, 0); r *= 1 + .16f * (1 - a) * (1 - a) - .05f * a; r += .022f * (Grain.Folds(p * new Vector3(9, 14, 9), 2) - .7f) * Sin(t); return Out(way) * r + new Vector3(0, y, 0);
    }, (_, v) => new(Hip, 1 - .5f * v, Spine, .5f * v), (u, v, p) => Paint(Pale, .35f + .5f * v, 0, 1), new(1.1f, .4f));

    // ---- The head: a thick, puffy star.

    private static float StarAt(float way) { float a = way * Sides / Tau; a = Abs(a - Round(a)) * 2; return .128f + .215f * Pow(1 - a, 1.45f) + .012f * (1 - a); }
    private static Vector3 HeadAt(float u, float v)
    {
        // From the slit on top, over the edge, to the neck.
        float way = -u * Tau, edge = StarAt(way), t = v * PI * .93f, s = Pow(Sin(Math.Min(t, PI / 2)), .85f); if (t > PI / 2) s = float.Lerp(.42f, 1, Pow(Sin(t), .8f)); float out_ = edge * s, a = way * Sides / Tau; a = Abs(a - Round(a)) * 2;
        float thick = .082f * (1 - .52f * Smooth(.12f, .34f, out_)) + .006f, y = thick * Cos(t) * (t > PI / 2 ? .85f : 1); float rim = Exp(-Pow((t - PI / 2) / .34f, 2)) * Smooth(.05f, .5f, s);
        // The edge is a thin fold of skin that hangs in waves, and it is frayed.
        y *= 1 - .45f * rim; out_ += rim * (.016f + .010f * a + .010f * (Grain.At(new(Cos(way) * 7, Sin(way) * 7, 2)) - .5f) + .004f * Sin(way * 47)); y += rim * (.012f * Sin(way * 21 + 1) + .008f * Sin(way * 34) - .010f * a); var p = Out(way) * out_ + new Vector3(0, y, 0);
        // Ribs run out along the points, and the skin between them sags.
        y += (.010f * Exp(-Pow(a * out_ / .022f, 2)) - .007f * Smooth(.2f, 1, a) * Smooth(.03f, .09f, out_)) * Smooth(PI * .62f, PI * .3f, t); y += .010f * (Grain.Cloud(p * 34, 3) - .5f) + .006f * (Grain.Folds(p * 26, 2) - .7f);
        // The slit in the middle breathes.
        y -= .030f * Exp(-Pow(p.X / .007f, 2) - Pow(p.Z / .048f, 2)) * (t < 1 ? 1 : 0); y += .008f * Exp(-Pow((Abs(p.X) - .014f) / .009f, 2) - Pow(p.Z / .052f, 2)) * (t < 1 ? 1 : 0);
        return Out(way) * out_ + new Vector3(0, Crown + y, 0);
    }
    private static ElderFlesh.Hold HeadHold(Vector3 p)
    {
        float way = Atan2(p.X, -p.Z), r = Sqrt(p.X * p.X + p.Z * p.Z), a = way * Sides / Tau; int side = ((int)Round(a) % Sides + Sides) % Sides; float middle = Smooth(1, .45f, Abs(a - Round(a)) * 2), near = Smooth(.06f, .16f, r) * middle, far = Smooth(.17f, .29f, r) * middle; return new(Skull, 1 - near + 1e-4f, Point + side * 2, near * (1 - far), Point + side * 2 + 1, near * far);
    }
    private static void Head(ElderFlesh to, int columns, int rows) => to.Sheet(columns, rows, true, HeadAt, (u, v) => HeadHold(HeadAt(u, v)), (u, v, p) => { float slit = Exp(-Pow(p.X / .009f, 2) - Pow(p.Z / .05f, 2)) * (v < .4f ? 1 : 0); return Paint(Star, 1 - .8f * slit - .55f * Smooth(.6f, 1, v), .22f + .78f * Exp(-Pow((v * .93f - .5f) / .085f, 2)), slit); }, new(.9f, .45f), flip: true);

    // ---- Eyes on tubes, with a skin that rolls back from a red globe.

    private static void EyeOf(ElderFlesh to, int side, int sides, int rings)
    {
        int first = Eye + side * EyeCount; to.Tube(first, 3, EyePiece, sides, rings, (u, t) => .0225f - .004f * Sin(t * PI * .9f) + .004f * Smooth(.72f, 1, t) + .0012f * Sin(t * 46), (u, t) => Paint(Star, .8f + .2f * t, .5f, 0), cap: false, around: .12f);
        // The bones of the globe and the lids sit in its middle.
        int globe = first + 3; Orb(EyeBall, 1, globe, Ball, 0, PI); for (int l = 0; l < 2; l++) Orb(EyeBall * 1.13f, l == 0 ? 1 : -1, globe + 1 + l, Lid, 0, PI * .5f);
        void Orb(float r, float half, int bone, float tissue, float from, float till)
        {
            // Y points out of the globe, away from its tube. A lid covers one half on the side of Z.
            if (tissue == Ball) to.Sheet(sides * 2, sides, true, (u, v) => { var (s, c) = SinCos(-u * Tau); float t = PI * (1 - v); return new Vector3(c * Sin(t), Cos(t), s * Sin(t)) * r; }, (_, _) => new(bone, 1), (u, v, p) => Paint(Ball, p.Y / r * .5f + .5f, u, 0), new(.2f, .1f));
            else to.Sheet(sides * 2, Math.Max(3, sides * 2 / 3), false, (u, v) => { float t = PI * u, w = PI * .56f * v - .55f * (1 - v) * Pow(Abs(Cos(t)), 5); var (s, c) = SinCos(t); var (sw, cw) = SinCos(w); float fold = Pow(Abs(Sin(v * 13 + 1.4f * Sin(u * 5 + 1) + 1.2f * Grain.At(new(u * 5, v * 3, side)))), .6f), thick = r * (1.02f + .20f * Exp(-Pow((v - .10f) / .07f, 2)) * (.8f + .4f * Grain.At(new(u * 9, side, 3))) + .15f * fold * Smooth(.10f, .3f, v) + .05f * Grain.Cloud(new(u * 14, v * 9, side), 2)); return new Vector3(c, s * sw * half * half, s * cw * half) * thick; }, (_, _) => new(bone, 1), (u, v, p) => Paint(Lid, Math.Clamp(.35f + .65f * Pow(Abs(Sin(v * 13 + 1.4f * Sin(u * 5 + 1) + 1.2f * Grain.At(new(u * 5, v * 3, side)))), .6f), 0, 1), .7f, 1 - Smooth(.06f, .18f, v)), new(.1f, .06f), flip: half > 0);
        }
    }

    // ---- Reddish tubes that end in bells with teeth.

    private static void MouthOf(ElderFlesh to, int side, int sides, int rings)
    {
        int first = Mouth + side * MouthCount; float length = MouthCount * MouthPiece; to.Tube(first, MouthCount, MouthPiece, sides, rings, (u, t) => .0145f - .004f * t + .0165f * Pow(Smooth(.66f, 1, t), 1.6f) + .0012f * Sin(t * 58), (u, t) => Paint(Tube, .85f, .6f), cap: false, around: .1f);
        to.Sheet(sides, Math.Max(2, rings / 3), true, (u, v) => { var (s, c) = SinCos(-u * Tau); float r = .0262f * (1 - v * .62f); return new(c * r, length - .034f * v * (2 - v) + .0005f, s * r); }, (_, _) => new(first + MouthCount - 1, 1), (u, v, _) => Paint(Maw, 1 - .85f * v, .2f), new(.1f, .03f));
        for (int i = 0; i < 11 && sides > 7; i++) { float a = i * Tau / 11; var at = new Vector3(Cos(a), 0, Sin(a)); to.Sheet(4, 3, true, (u, v) => { var (s, c) = SinCos(-u * Tau); var r = .0024f * (1 - v); return at * (.0245f - .011f * v) + new Vector3(c * r, length - .003f - .004f * v, s * r); }, (_, _) => new(first + MouthCount - 1, 1), (_, v, _) => Paint(Maw, .9f, 0, 1), new(.01f, .01f)); }
    }

    // ---- Five legs with paddles, and the tubes between them.

    private static void LegOf(ElderFlesh to, int side, int sides, int rings)
    {
        int first = Leg + side * LegCount; float length = LegCount * LegPiece;
        to.Tube(first, LegCount, LegPiece, sides, rings, (u, t) =>
        {
            // Z of a leg points up, away from the ground.
            float w = float.Lerp(.100f, .042f, Pow(t, .8f)) + .055f * Pow(1 - Math.Min(1, t * 3.2f), 2), a = u * Tau; float muscle = .10f * Pow(Max(0, -Sin(a)), 2) * Sin(PI * Math.Min(1, t * 1.5f)) + .06f * Sin(a * 3 + t * 4), fold = Grain.Folds(new(Cos(a) * 1.3f + side * 3, t * length * 17, Sin(a) * 1.3f), 2) - .72f;
            return w * (1 + muscle + .20f * fold) + .006f * Grain.At(new(Cos(a) * 4, t * 30, Sin(a) * 4 + side));
        }, (u, t) => Paint(Foot, .75f + .25f * Sin(-u * Tau) + .1f, .05f, t), around: .5f);
        int paddle = Paddle + side * PaddleCount; float far = PaddleCount * PaddlePiece + .02f;
        // A membrane with five veins, narrow at the leg. Both faces are one closed sheet.
        to.Sheet(sides * 2, Math.Max(6, rings / 2), true, (u, v) =>
        {
            var (s, c) = SinCos(-u * Tau); float half = float.Lerp(.046f, .098f, Pow(v, .9f)) * (1 - .5f * Pow(v, 14)), x = c * half, vein = Pow(Abs(Cos(PI * 2.0f * (c + 1))), 10), edge = 1 + .05f * Cos(c * PI * 4) * v, thick = float.Lerp(.040f, .0045f, Pow(v, .55f)) * (1 + .9f * vein * (1 - .5f * v)) * Sqrt(Max(0, 1 - c * c * .96f)); return new(x, -.012f + far * v * edge, (v >= .999f ? 0 : s) * thick * (1 - Pow(v, 18)));
        }, (_, v) => ElderFlesh.Along(paddle, PaddleCount, v), (u, v, p) => { float c = Cos(u * Tau), vein = Pow(Abs(Cos(PI * 2.0f * (c + 1))), 10); return Paint(Foot, .7f + .3f * vein, .75f * (1 - vein) * v, 1); }, new(.3f, far));
        int root = Root + side * RootCount; to.Tube(root, RootCount, RootPiece, Math.Max(5, sides / 2), Math.Max(4, rings / 4), (u, t) => float.Lerp(.036f, .013f, t) + .0015f * Sin(t * 60), (u, t) => Paint(Tube, .55f + .3f * t, .4f), around: .2f);
    }

    // ---- An arm of a sea lily: one stalk, five branches, twenty-five tendrils.

    private static void ArmOf(ElderFlesh to, int side, float detail)
    {
        int N(int n, int least) => Math.Max(least, (int)Round(n * detail)); int stalk = Arm + side * ArmCount, branch = stalk + StalkCount, tendril = branch + 5 * BranchCount;
        to.Tube(stalk, StalkCount, StalkPiece, N(22, 6), N(30, 5), (u, t) => .0385f + .058f * Pow(1 - t, 3.4f) + .006f * Grain.Folds(new(Cos(u * Tau) * 1.2f, t * 5 + side, Sin(u * Tau) * 1.2f), 2) * (1 - .5f * t) + .010f * Smooth(.70f, .97f, t) + .0022f * Sin(t * 74) + .003f * (Grain.At(new(Cos(u * Tau) * 2, t * 9 + side * 5, Sin(u * Tau) * 2)) - .5f), (u, t) => Paint(Pale, .85f + .15f * Smooth(0, .3f, t), .1f, t), around: .25f);
        for (int b = 0; b < 5; b++)
        {
            int seed = b + side * 5; to.Tube(branch + b * BranchCount, BranchCount, BranchPiece, N(14, 5), N(26, 4), (u, t) => float.Lerp(.0262f, .0165f, t) * (.82f + .36f * Grain.At(new(seed * 3.7f, 2, 1))) + .004f * Smooth(.78f, .98f, t) + .0011f * Sin(t * 70 + seed) + .0010f * Grain.At(new(u * 4, t * 12, seed)), (u, t) => Paint(Pale, .6f + .4f * Smooth(0, .4f, t), .2f, 1), around: .14f);
            for (int k = 0; k < 5; k++) { int i = b * 5 + k; to.Tube(tendril + i * TendrilCount, TendrilCount, TendrilPiece, N(9, 4), N(30, 6), (u, t) => float.Lerp(.0150f, .0024f, Pow(t, .8f)) * (.78f + .44f * Grain.At(new(i * 5.3f, side * 3.1f, 4))) * (1 + .05f * Sin(t * 105)), (u, t) => Paint(Pale, .7f + .3f * t, .3f + .3f * t, 1 + t), around: .07f); }
        }
    }

    // ---- Wings like sails, on hollow rods with an opening at the tip.

    private static void Sails(ElderFlesh to, int side, int across, int along, int sides)
    {
        int first = Wing + side * WingCount;
        for (int r = 0; r < Rods; r++)
        {
            int rod = first + r * RodCount; float length = Rod[r]; var way = new Vector3(Cos(Spread[r]), Sin(Spread[r]), 0); var over = new Vector3(-way.Y, way.X, 0); int at = r;
            to.Sheet(sides, along, true, (u, v) => { var (s, c) = SinCos(u * Tau); float w = float.Lerp(.0175f, .0062f, Pow(v, .7f)) * Smooth(-.015f, .05f, v) * (1 + .22f * Exp(-Pow((v * 4 - Round(v * 4)) / .09f, 2))) + .004f * Smooth(.975f, 1, v); return way * (length * v * 1.012f) + (over * c + Vector3.UnitZ * s) * w; }, (_, v) => ElderFlesh.Along(rod, RodCount, v), (u, v, _) => Paint(Pale, .85f, .2f, v), new(.07f, length));
            if (r == Rods - 1) continue;
            float next = Rod[r + 1], from = Spread[r], till = Spread[r + 1]; int below = rod + RodCount;
            to.Sheet(across, along, false, (u, v) =>
            {
                // The free edge hangs in from the tips and is torn into teeth.
                float a = float.Lerp(from, till, u), l = float.Lerp(length, next, u), sag = 1 - .155f * Sin(PI * u), teeth = v < .85f ? 0 : (.030f * Abs(2 * (u * 4.5f - Floor(u * 4.5f)) - 1) + .02f * Grain.At(new(u * 11 + at * 7, side * 3, 1))) * Smooth(.85f, 1, v);
                float d = l * v * (sag - teeth); return new Vector3(Cos(a), Sin(a), 0) * d + new Vector3(0, 0, (.055f * Sin(PI * u) * Sin(PI * Math.Min(1, v * 1.1f)) + .012f * (Grain.Cloud(new(a * 5, d * 2.4f, side * 3 + at), 3) - .5f)) * (at % 2 == 0 ? 1 : -1));
            }, (u, v) => { var a = ElderFlesh.Along(rod, RodCount, v); var b = ElderFlesh.Along(below, RodCount, v); float s = u * u * (3 - 2 * u); return new(a.A, a.a * (1 - s) + 1e-5f, a.B, a.b * (1 - s), b.A, b.a * s, b.B, b.b * s); }, (u, v, _) => Paint(Sail, .75f + .25f * Sin(PI * u), .9f, u), new(.5f, 1.9f));
        }
    }

    // ---- Wiry cilia of prismatic colors, three inches long.

    private static void Wires(ElderFlesh to, float detail)
    {
        var random = new Random(31); int count = (int)(2100 * detail); var all = new List<(Vector3[], float, Vector4, ElderFlesh.Hold)>(count);
        while (all.Count < count)
        {
            float u = random.NextSingle(), v = .10f + .42f * Sqrt(random.NextSingle()), e = .004f; var p = HeadAt(u, v); if (Abs(p.X) < .02f && Abs(p.Z) < .055f) continue;
            // Even over the area: the middle of the net is dense.
            if (random.NextSingle() > Math.Min(1, Sqrt(p.X * p.X + p.Z * p.Z) / .16f)) continue;
            var n = Vector3.Normalize(Vector3.Cross(HeadAt(u, v + e) - HeadAt(u, v - e), HeadAt(u + e, v) - HeadAt(u - e, v))); if (n.Y < 0 && v < .4f) n = -n; var away = Vector3.Normalize(new Vector3(p.X, 0, p.Z) + new Vector3(0, .001f, 0)); float length = .026f + .030f * random.NextSingle(); var bend = new Vector3(random.NextSingle() - .5f, random.NextSingle() * .3f, random.NextSingle() - .5f) * .7f;
            var way = Vector3.Normalize(n + away * .35f + bend * .8f); var points = new Vector3[5]; points[0] = p - n * .004f; for (int k = 1; k < 5; k++) { points[k] = points[k - 1] + way * (length / 4); way = Vector3.Normalize(way + away * .16f + bend * .30f - Vector3.UnitY * .05f); }
            all.Add((points, .0019f, new(Cilia, random.NextSingle(), .5f + .5f * random.NextSingle(), 0), HeadHold(p)));
        }
        to.Hairs(all);
    }
}
