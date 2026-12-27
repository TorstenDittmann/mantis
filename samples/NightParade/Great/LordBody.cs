using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using T = MantisProject.Great.TenguBones;
using B = MantisProject.Great.LordBones;

namespace MantisProject.Great;

/// <summary>
/// The lord of the castle in the ice as one skinned model, in shapes that one could draw in ten lines: a helmet that is too large, with two horns, a red mask under it, shoulder plates like wings, a skirt like a bell, and on his left side the winter as a few heavy crystals. The ice comes in three pieces that can burst from him.
/// Vertex color: x a tone, y how open to the light, z a place on the piece (0 its upper edge, 1 its lower), w what it is, and by its fraction how much rime lies there. Made ahead by Art/great/lord.cs.
/// </summary>
internal static class LordBody
{
    public const int Plate = 1, Iron = 2, Cloth = 3, Gilt = 4, Cord = 5, Hair = 6, Ice = 7, Hide_ = 8, Eyes = 9, Steel = 10, Skin = 11;
    private static Vector4 Paint(float tone, float open, float z, int kind, float rime) => new(tone, open, z, kind + Math.Clamp(rime, .02f, .98f));
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static Vector2 V2(float x, float y) => new Vector2(x, y) * B.Size;
    private static int Few(float n, float fine, int least = 3) => Math.Max(least, (int)(n / fine));

    /// <param name="fine">1 up close, 2 across the hall and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var body = Clothes(); var all = new Flesh(); All(all, body, fine); var parts = new List<Cast> { all.Part("armour") };
        for (int k = 0; k < 3; k++) { var ice = new Flesh(); Winter(ice, k); parts.Add(ice.Part("ice" + k)); }
        var shade = new Flesh(); All(shade, body, 4); parts.Add(shade.Part("shade").Less(9000)); return [.. parts];
    }

    private static void All(Flesh f, Clay body, float fine)
    {
        f.Add(body.Skin(.012f * Min(fine, 2.5f)), p => body.At(p, .02f).Hold, (p, n) => Paint(.3f, ApeBody.Light(body, p, n, .02f), Smooth(.2f, .06f, p.Y), p.Y < .19f ? Hide_ : Cloth, p.Y < .19f ? .85f * Smooth(.2f, .9f, n.Y) : .1f), (p, n) => new Vector2(Atan2(p.X - Sign(p.X) * .12f, -p.Z) * .11f, p.Y) * B.Size);
        Cuirass(f, fine); Skirt(f, fine); for (int s = 0; s < 2; s++) { Shoulders(f, s, fine); Arm(f, s, fine); Shin(f, s, fine); } Head(f, fine); Sword(f, fine);
    }

    /// <summary>One heavy plate with a lower edge that turns in. <paramref name="on"/> gives a point for u along it, how far down it is from 0 to 1 and how far out from where it lies.</summary>
    private static void Slab(Flesh f, Func<float, float, float, Vector3> on, Func<float, float, Hold> hold, float wide, float high, float fine, float tone, float rime, bool round = false, int columns = 14, float thick = .014f, float open = 1, int kind = Plate)
    {
        float[] down = [0, .5f, .92f, 1, .98f, .80f], out_ = [0, thick * .8f, thick, thick * .55f, -thick * .5f, -thick * .6f];
        f.Sheet(Few(columns, Min(fine, 2.5f), 4), 5, round, (u, v) => { int k = (int)Round(v * 5); return on(u, down[k], out_[k]); }, (u, v) => hold(u, down[(int)Round(v * 5)]), (u, v) => { int k = (int)Round(v * 5); return Paint(tone, open * (k > 3 ? .25f : .45f + .55f * Smooth(0, .4f, down[k])), k > 3 ? 1 : down[k], kind, rime * (1 - .7f * down[k])); }, V2(wide, high));
    }

    // ---------------------------------------------------------------- what lies under the armour

    private static Clay Clothes()
    {
        var c = new Clay(); var down = -Vector3.UnitY; c.Rod(S.Pelvis, V(0, .890f, .045f), V(0, .980f, .045f), .115f, .108f, .05f, down, 1.25f).Rod(S.Loin, V(0, .98f, .045f), V(0, 1.12f, .045f), .100f, .105f, .05f, down, 1.25f).Egg(S.Chest, V(0, 1.225f, .040f), V(.170f, .140f, .110f), .04f, down).Rod(S.Chest, V(-.15f, 1.345f, .02f), V(.15f, 1.345f, .02f), .062f, .062f, .05f, down).Rod(S.Neck, V(0, 1.34f, .02f), V(0, 1.50f, -.005f), .080f, .070f, .04f, down);
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 a = M(B.Shoulder), b = M(B.Elbow), f = M(B.Wrist), h = M(B.Hip), k = M(B.Knee), n = M(B.Ankle);
            // Sleeves that swell before the elbow, and wide trousers that hang over their binding below the knee.
            c.Egg(S.Arm + s, a, V(.078f, .076f, .076f), .04f, down).Rod(S.Arm + s, a, b, .068f, .084f, .03f, down).Rod(S.Fore + s, b, Vector3.Lerp(b, f, .9f), .066f, .036f, .03f, down);
            c.Rod(S.Thigh + s, h, Vector3.Lerp(h, k, .8f), .112f, .128f, .05f, down).Egg(S.Shin + s, k + V(0, -.035f, .004f), V(.128f, .088f, .128f), .04f, down).Rod(S.Shin + s, k + V(0, -.10f, 0), n + V(0, .02f, 0), .066f, .050f, .02f, down);
            // Shoes of bearskin, as heavy as hooves.
            c.Rod(S.Foot + s, n + V(0, .060f, .002f), n + V(0, -.030f, .008f), .078f, .084f, .02f, down).Egg(S.Foot + s, n + V(0, -.044f, -.045f), V(.070f, .048f, .110f), .04f, V(0, -.2f, -1)).Egg(S.Toes + s, n + V(.006f, -.050f, -.150f), V(.068f, .042f, .074f), .035f, V(0, -.2f, -1));
        }
        // A few large folds, no small ones.
        c.Relief = (p, d) => { if (Abs(d) > .05f) return d; float x = Abs(p.X); if (p.Y is < .96f and > .40f) d += .012f * Sin(Atan2(x - .12f, -p.Z) * 5 + 2 * p.Y) * Smooth(.42f, .52f, p.Y); return Max(d, .001f - p.Y); };
        return c;
    }

    // ---------------------------------------------------------------- the plates

    /// <summary>A point of the breastplate. 0 is in front, and a quarter turn is his right side. It is broad above and narrow at the belt.</summary>
    private static Vector3 Trunk(float a, float y, float out_)
    {
        float up = Smooth(.97f, 1.24f, y), x = float.Lerp(.168f, .240f, up) - .050f * Smooth(1.28f, 1.42f, y), z = float.Lerp(.136f, .200f, up) - .055f * Smooth(1.26f, 1.42f, y); var (sin, cos) = SinCos(a);
        float e = .80f; return B.Middle + V(Sign(sin) * Pow(Abs(sin), e) * (x + out_), y, -Sign(cos) * Pow(Abs(cos), e) * (z + out_));
    }
    private static Hold OnTrunk(float y) { float k = Smooth(1.02f, 1.20f, y), p = Smooth(1.04f, .95f, y); return new(S.Chest, k, S.Loin, (1 - k) * (1 - p), S.Pelvis, (1 - k) * p); }

    private static void Cuirass(Flesh f, float fine)
    {
        // Above a breastplate and a back with room for the arms, below it two hoops, and a thick white rope round the belly.
        foreach (float back in (float[])[0, PI]) Slab(f, (u, d, o) => { float w = u * 2 - 1, y = float.Lerp(1.405f - .035f * (1 - w * w) * (back == 0 ? 1 : .2f), 1.185f, d); return Trunk(back + w * float.Lerp(.80f, 1.12f, d), y, .010f + .010f * d + o); }, (_, d) => OnTrunk(float.Lerp(1.39f, 1.185f, d)), .5f, .22f, fine, .0f, back == 0 ? .3f : .6f, columns: 18, thick: .018f);
        Slab(f, (u, d, o) => Trunk(u * Tau, float.Lerp(1.215f, 1.085f, d), .004f + .012f * d + o), (_, d) => OnTrunk(float.Lerp(1.215f, 1.085f, d)), 1.3f, .13f, fine, .2f, .05f, true, 32, open: .85f);
        Slab(f, (u, d, o) => Trunk(u * Tau, float.Lerp(1.110f, .965f, d), .004f + .012f * d + o), (_, d) => OnTrunk(float.Lerp(1.110f, .965f, d)), 1.2f, .13f, fine, .2f, .05f, true, 32, open: .7f);
        f.Sheet(Few(48, Min(fine, 2), 16), Few(10, fine, 5), true, (u, v) => { float a = u * Tau; var (sin, cos) = SinCos(v * Tau); float r = .036f + .007f * Cos(a * 14 + v * Tau); return Trunk(a, .985f + sin * r, .030f + cos * r); }, (_, _) => OnTrunk(.985f), (u, v) => Paint(.85f, .55f + .45f * Smooth(-.8f, .6f, Sin(v * Tau)), .5f + .5f * Cos(u * Tau * 14 + v * Tau), Cloth, .3f), V2(1.2f, .2f));
        // A moon as wide as two hands lies on his breast, so that whoever stands close still knows before whom.
        f.Sheet(Few(26, fine, 12), 3, false, (u, v) => { float a = -.62f + u * (Tau - 1.24f + .62f * 2 - 1.10f), wide = .034f * Sin(PI * Min(1, u * 1.02f)), r = .098f + (v - .5f) * 2 * wide - .012f * Sin(PI * u); var (sin, cos) = SinCos(a + PI * .5f + 1.15f); return Trunk(cos * r / .235f, 1.292f + sin * r, .034f + .010f * Sin(PI * v)); }, (_, v) => OnTrunk(1.29f), (u, v) => Paint(.6f, 1, v, Gilt, .1f), V2(.5f, .06f));
        // Its two ends hang down before him, one longer than the other.
        for (int e = 0; e < 2; e++) { int k = e; f.Sheet(Few(8, fine, 5), Few(10, fine, 5), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .024f + .030f * v; var at = Trunk(.26f + .16f * k, .985f - v * (.34f - .11f * k), .050f + .050f * v); return at + V(cos * r, 0, sin * r * .5f); }, (_, v) => Skirts(T.Round(0), v * .6f), (_, v) => Paint(.85f, .9f, v, Cloth, .2f), V2(.15f, .32f)); }
        for (int s = 0; s < 2; s++) { int side = s; f.Sheet(4, Few(10, fine, 5), false, (u, v) => { float a = (v - .5f) * PI, w = u * 2 - 1; return Side(V(.135f + .050f * w, 1.345f + .080f * Cos(a) + .010f * (1 - w * w), .036f + .165f * Sin(a)), side); }, (_, _) => new(S.Chest, .8f, S.Collar + side, .2f), (_, _) => Paint(.2f, .9f, .5f, Iron, .5f), V2(.1f, .4f)); }
    }

    private static Hold Skirts(float round, float t) { int chain = Math.Clamp((int)(round / Tau * T.HemChains), 0, T.HemChains - 1); float k = Math.Clamp(t * T.Pieces - .5f, 0, T.Pieces - 1); int piece = Math.Min((int)k, T.Pieces - 2); float g = k - piece; int first = T.Hem + chain * T.Pieces + piece; return new(first, 1 - g, first + 1, g); }

    /// <summary>Eight tongues of three heavy plates that hang from the belt and open like a bell.</summary>
    private static void Skirt(Flesh f, float fine)
    {
        for (int c = 0; c < T.HemChains; c++) for (int r = 0; r < 3; r++)
        {
            float a = T.Round(c), t0 = .00f + r * .33f, t1 = t0 + .39f, half = PI / T.HemChains * .99f; int odd = c & 1;
            Slab(f, (u, d, o) => { float t = float.Lerp(t0, t1, d), w = u * 2 - 1, k = a + w * half; var p = B.OnHem(k, t); var q = B.OnHem(a, t); var out_ = Vector3.Normalize(B.Out(a, t)); var flat = q + Vector3.Cross(out_, Vector3.UnitY) * -Vector3.Dot(p - q, Vector3.Cross(Vector3.UnitY, out_)); return Vector3.Lerp(p, flat, .5f) + out_ * (.012f + .014f * d + o + .016f * odd); }, (_, d) => Skirts(a, float.Lerp(t0, t1, d)), .22f, .15f, fine, r == 2 ? .8f : .2f, .05f, columns: 5, thick: .013f, open: 1 - .12f * odd);
        }
    }

    // ---- The wings: four broad plates that hang before each upper arm and stand away from it.
    private static readonly Vector3 WingDown = Vector3.Normalize(new(.56f, -1, .02f)), WingOut = Vector3.Normalize(new(1, .56f, 0)), WingRoot = B.Shoulder + new Vector3(.010f, .105f, .010f);
    private const float WingLong = .440f; private static Vector3 Wing(float w, float t, float o) => WingRoot + WingDown * (t * WingLong) + WingOut * (.060f - .060f * w * w + .030f * Sin(t * 2.2f) + o) + new Vector3(0, .030f * w * w * (1 - t), w * (.200f + .070f * t));
    private static Hold OnWing(int s) => new(S.Arm + s, .55f, S.Collar + s, .45f);

    private static void Shoulders(Flesh f, int s, float fine)
    {
        for (int r = 0; r < 4; r++) { float t0 = r * .235f, t1 = t0 + .285f; Slab(f, (u, d, o) => Side(Wing(u * 2 - 1, float.Lerp(t0, t1, d), .012f * d + o), s), (_, _) => OnWing(s), .42f, .11f, fine, r == 3 ? .8f : .2f, r == 0 ? .9f : .3f, columns: 10, thick: .017f); }
        // The upper rim, a round bar of gilt iron.
        f.Sheet(6, Few(12, fine, 6), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float w = v * 2 - 1, k = .020f * (1 - .5f * w * w); return Side(Wing(w * 1.04f, -.02f, 0) + WingOut * (cos * k) - WingDown * (sin * k), s); }, (_, _) => OnWing(s), (_, _) => Paint(.6f, 1, .5f, Gilt, .3f), V2(.1f, .42f));
    }

    private static void Arm(Flesh f, int s, float fine)
    {
        Vector3 M(Vector3 v) => Side(v, s); var way = Vector3.Normalize(B.Wrist - B.Elbow); var out_ = Vector3.Normalize(V(1, 0, .35f) - way * Vector3.Dot(V(1, 0, .35f), way)); var fore = Vector3.Cross(way, out_); float l = Vector3.Distance(B.Elbow, B.Wrist);
        // One guard that is wide at the elbow and narrow at the wrist.
        Slab(f, (u, d, o) => { var (sin, cos) = SinCos((u * 2 - 1) * 1.75f); float r = float.Lerp(.096f, .054f, Smooth(0, .9f, d)) + o; return M(B.Elbow + way * (float.Lerp(-.16f + .20f * Abs(u * 2 - 1), .93f, d) * l) + (out_ * cos + fore * sin) * r); }, (_, _) => new(S.Fore + s, 1), .28f, .34f, fine, .0f, .35f, columns: 10, thick: .012f);
        int first = f.Vertices.Count; var hand = SatoriClay.HandClay(s); f.Add(hand.Skin(.0062f * Min(fine, 2)), p => hand.At(p, .0045f).Hold, (p, n) => Paint(.1f, ApeBody.Light(hand, p, n, .0045f), .2f, Hide_, .05f), (p, n) => { var q = Side(p, s) - S.Wrist; return new Vector2(Vector3.Dot(q, S.Across), Vector3.Dot(q, S.Along)) * B.Size; });
        f.Sheet(4, 4, false, (u, v) => { float w = u * 2 - 1; return Side(S.OnHand(w * (.048f - .010f * v), .000f + .094f * v, -.030f + .014f * w * w + .006f * v), s); }, (_, _) => new(S.Hand + s, 1), (_, v) => Paint(.2f, .9f, v, Plate, .3f), V2(.08f, .10f));
        for (int i = first; i < f.Vertices.Count; i++) f.Vertices[i] = f.Vertices[i] with { Position = Side(B.Wrist, s) + (f.Vertices[i].Position - Side(S.Wrist, s)) * B.Grip };
    }

    private static void Shin(Flesh f, int s, float fine)
    {
        var knee = B.Knee + V(0, -.02f, -.012f); var foot = B.Ankle + V(0, .045f, 0);
        // A greave of one piece, and a plate over the knee that stands up to a point.
        Slab(f, (u, d, o) => { float w = u * 2 - 1; var (sin, cos) = SinCos(w * 1.55f); float r = float.Lerp(.112f, .074f, Smooth(0, .7f, d)) + o; return Side(Vector3.Lerp(knee + V(0, .02f * (1 - w * w), 0), foot, d) + V(sin * r, 0, -cos * (r + .012f * Hill(w, .2f))), s); }, (_, _) => new(S.Shin + s, 1), .3f, .5f, fine, .0f, .1f, columns: 10, thick: .012f);
        Slab(f, (u, d, o) => { float w = u * 2 - 1; var (sin, cos) = SinCos(w * 1.05f); return Side(knee + V(sin * (.118f + o), .125f - .19f * d - .075f * w * w * (1 - d) + .05f * w * w * d, -cos * (.128f + o) - .012f * Sin(d * PI)), s); }, (_, _) => new(S.Shin + s, .8f, S.Thigh + s, .2f), .2f, .2f, fine, .8f, .4f, columns: 8, thick: .013f);
    }

    // ---------------------------------------------------------------- the head

    /// <summary>The head is built as large as a man's and then a third larger, from the neck up.</summary>
    private static void Head(Flesh f, float fine)
    {
        int first = f.Vertices.Count; Skull(f, fine); for (int i = first; i < f.Vertices.Count; i++) f.Vertices[i] = f.Vertices[i] with { Position = B.Larger(f.Vertices[i].Position) };
    }
    private static readonly Vector3 Rim = B.Head + new Vector3(0, .040f, .012f);
    private static Vector3 Bowl(float a, float e, float o = 0) { var (sin, cos) = SinCos(a); var (up, out_) = SinCos(e); return Rim + new Vector3(sin * out_ * (.128f + o), up * (.150f + o), -cos * out_ * (.146f + o)); }
    /// <summary>The line of a horn, from his brow outward and up, on the right side. 0 to 1.</summary>
    private static Vector3 Horn(float t) => Rim + new Vector3(.020f + .335f * Sin(t * 1.70f), .050f + .07f * t + .440f * t * t, -.150f - .020f * t);

    private static void Skull(Flesh f, float fine)
    {
        var h = B.Head; Hold skull = new(S.Skull, 1); float cell = Min(fine, 2);
        // Behind the mask it is dark, and in the dark are two eyes.
        f.Sheet(10, 6, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); var (sv, cv) = SinCos(v * PI); return h + V(sin * sv * .080f, .005f - cv * .095f, -.002f - cos * sv * .080f); }, (_, _) => skull, (_, _) => Paint(.1f, .1f, .5f, Hide_, .02f), V2(.4f, .2f));
        f.Sheet(10, 6, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); var (sv, cv) = SinCos(v * PI); return h + V(sin * sv * .046f, -.084f - cv * .030f, -.050f - cos * sv * .048f); }, (_, _) => skull, (_, _) => Paint(.1f, .0f, .5f, Hide_, .02f), V2(.2f, .1f));
        for (int s = 0; s < 2; s++) { int side = s; f.Sheet(10, 6, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); var (sv, cv) = SinCos(v * PI); return h + Side(B.EyeOnMan, side) + V(sin * sv * 1.5f, (-cv + .55f * sin * sv) * .62f, -cos * sv) * .0135f; }, (_, _) => new(S.Eye + side, 1), (_, _) => Paint(.5f, 1, .5f, Eyes, .02f), V2(.05f, .03f)); }

        // The mask in a few planes: brows that come down to the nose, cheeks like fists, and a mouth that has been shouting for a very long time.
        var mask = new Clay(); mask.Egg(S.Skull, h + V(0, -.045f, -.014f), V(.092f, .078f, .088f), .02f).Egg(S.Skull, h + V(0, -.132f, -.060f), V(.050f, .034f, .054f), .02f).Rod(S.Skull, h + V(0, .030f, -.100f), h + V(0, -.024f, -.142f), .012f, .017f, .008f).Rod(S.Skull, h + V(-.016f, -.026f, -.122f), h + V(.016f, -.026f, -.122f), .013f, .013f, .008f);
        for (int s = 0; s < 2; s++) mask.Rod(S.Skull, h + Side(V(.040f, -.034f, -.100f), s), h + Side(V(.086f, -.006f, -.066f), s), .019f, .022f, .006f).Rod(S.Skull, h + Side(V(.010f, .012f, -.128f), s), h + Side(V(.094f, .040f, -.074f), s), .016f, .018f, .006f).Rod(S.Skull, h + Side(V(.022f, -.040f, -.120f), s), h + Side(V(.058f, -.108f, -.084f), s), .009f, .015f, .006f).Egg(S.Skull, h + Side(V(.042f, .002f, -.106f), s), V(.034f, .014f, .040f), .004f, cut: true, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, s == 0 ? -.45f : .45f));
        mask.Egg(S.Skull, h + V(0, -.084f, -.112f), V(.048f, .029f, .050f), .005f, cut: true);
        f.Add(mask.Skin(.0050f * cell, p => p.Z < h.Z + .045f), _ => skull, (p, n) => Paint(.9f, ApeBody.Light(mask, p, n, .012f), .4f, Iron, .02f), (p, _) => new Vector2(p.X, p.Y) * B.Size);
        // Two teeth above and two below, as long as fingers.
        for (int s = 0; s < 2; s++) foreach (var (x, y, l) in ((float, float, float)[])[(.029f, -.060f, -.038f), (.022f, -.112f, .030f)]) f.Sheet(5, 2, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .0090f * (1 - .9f * v); return h + Side(V(x + sin * r, y + l * v, -.122f + cos * r), s); }, (_, _) => skull, (_, _) => Paint(.8f, 1, .5f, Gilt, .02f), V2(.03f, .03f));

        // The helmet: a high bowl with eight ribs, a brim that throws its shadow on the brows, and three broad plates round the neck.
        f.Sheet(Few(64, Min(fine, 2), 32), Few(8, fine, 5), true, (u, v) => { float a = u * Tau, e = v * PI / 2 * .985f; return Bowl(a, e, .011f * Pow(Abs(Cos(a * 4)), 14) * Smooth(1.5f, 1.2f, e)); }, (_, _) => skull, (_, v) => Paint(.2f, 1, .3f, Iron, .3f + .5f * v), V2(.8f, .25f));
        f.Sheet(8, 3, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = (.026f + .010f * Cos(v * PI)) * (1 - .3f * v); return Rim + V(sin * r, .143f + .050f * v, -cos * r); }, (_, _) => skull, (_, v) => Paint(.7f, 1, v, Gilt, .3f), V2(.12f, .06f));
        Slab(f, (u, d, o) => { float a = (u * 2 - 1) * 1.25f; var (sin, cos) = SinCos(a); return Bowl(a, .10f, .004f) + V(sin * .7f, 0, -cos) * (.085f * d * Pow(Max(.05f, Cos(a * 1.15f)), .5f)) + V(0, -.012f * d - .016f * d * d + o, 0); }, (_, _) => skull, .4f, .1f, fine, .8f, .5f, columns: 14, thick: .009f);
        for (int r = 0; r < 3; r++) { float t0 = r * .31f, t1 = t0 + .38f, half = 2.18f - .10f * r; Slab(f, (u, d, o) => { float t = float.Lerp(t0, t1, d); var (sin, cos) = SinCos(PI + (u * 2 - 1) * half); float w = .134f + .200f * Pow(t, .9f) + .010f * d; return Rim + V(sin * w, .010f - .165f * t - .020f * t * t * (1 + cos) + o, -cos * (w * .98f + .012f)); }, (_, _) => skull, 1.0f, .08f, fine, r == 2 ? .8f : .2f, .55f - .15f * r, columns: 26, thick: .012f); }
        // Its upper plate turns back on both sides like two ears.
        for (int s = 0; s < 2; s++) { int side = s; Slab(f, (u, d, o) => { float w = u * 2 - 1; return Side(Rim + V(.112f + .115f * d, .012f + .050f * d + .042f * w * (.8f + .9f * d), -.090f - .050f * d + .045f * d * d + o), side); }, (_, _) => skull, .12f, .11f, fine, .2f, .02f, columns: 4, thick: .009f); }
        // Two horns of gilt bronze, narrow where they rise, broad above, and pointed. The left one has broken off, long ago, in another war.
        for (int s = 0; s < 2; s++)
        {
            int side = s; float whole = s == 0 ? .50f : 1;
            f.Sheet(4, Few(14, Min(fine, 2), 7), true, (u, v) => { float t = v * whole; var at = Horn(t); var way = Vector3.Normalize(Horn(t + .01f) - at); var across = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); float w = .013f + .046f * Smooth(.05f, .62f, t) * (1 - Smooth(.66f, 1, t)) - .0125f * Smooth(.8f, 1, t); int c = (int)Round(u * 4) % 4; float jag = s == 0 && v > .97f ? .03f * (c == 0 ? 1 : c == 2 ? -.4f : 0) : 0; return Side(at + way * jag + across * (c switch { 0 => w, 2 => -w, _ => 0 }) + V(0, 0, c switch { 1 => -.010f, 3 => .010f, _ => 0 }), side); }, (_, _) => skull, (_, v) => Paint(.6f, 1, v, Gilt, .1f), V2(.08f, .5f));
        }
        f.Sheet(12, 3, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .050f * (1 - v); return Rim + V(sin * r, .058f + cos * r, -.158f - .022f * Sqrt(Max(0, 1 - (1 - v) * (1 - v)))); }, (_, _) => skull, (_, v) => Paint(.6f, 1, v, Gilt, .1f), V2(.2f, .05f));
        Beard(f, fine);
    }

    /// <summary>His hair and his beard, a few large locks. They froze in the wind that came in by the small door on his left, and have stayed as it held them.</summary>
    private static void Beard(Flesh f, float fine)
    {
        var h = B.Head; int rows = Few(8, fine, 4);
        void Lock(Vector3 from, Vector3 mid, Vector3 to, float wide, bool behind)
        {
            Vector3 On(float t) => (1 - t) * (1 - t) * from + 2 * t * (1 - t) * mid + t * t * to;
            f.Sheet(6, rows, true, (u, v) => { var at = On(v); var along = Vector3.Normalize(On(v + .02f) - at); var across = Vector3.Normalize(Vector3.Cross(along, V(at.X - h.X, 0, at.Z - h.Z + .001f))); var up = Vector3.Cross(across, along); var (sin, cos) = SinCos(u * Tau); float w = wide * (.55f + .8f * Smooth(0, .35f, v)) * (1 - .97f * Pow(v, 2.2f)); return at + across * (cos * w) + up * (sin * w * .42f); }, (_, v) => { float k = behind ? Smooth(.3f, .9f, v) * .7f : 0; return new(S.Skull, 1 - k, S.Chest, k); }, (u, v) => Paint(.5f, .45f + .55f * Smooth(0, .4f, v), v, Hair, .02f), V2(wide * 4, Vector3.Distance(from, to)));
        }
        // The beard: one broad lock in the middle, and one on each side.
        Lock(h + V(.000f, -.140f, -.090f), h + V(-.010f, -.250f, -.210f), h + V(.120f, -.430f, -.215f), .046f, false); Lock(h + V(-.044f, -.124f, -.076f), h + V(-.075f, -.220f, -.190f), h + V(.010f, -.345f, -.205f), .030f, false); Lock(h + V(.046f, -.122f, -.072f), h + V(.090f, -.200f, -.190f), h + V(.205f, -.330f, -.185f), .030f, false);
        // The moustache, two horns that hang down.
        for (int s = 0; s < 2; s++) Lock(h + Side(V(.006f, -.052f, -.136f), s), h + Side(V(.075f, -.040f, -.140f), s), h + Side(V(.112f, -.130f, -.100f), s) + V(.02f, 0, 0), .014f, false);
        // Behind, a mane that the wind has taken to his right.
        foreach (var (a, l, w) in ((float, float, float)[])[(-1.15f, .34f, .040f), (-.62f, .46f, .050f), (-.05f, .54f, .056f), (.55f, .50f, .050f), (1.10f, .38f, .042f)]) { var (sin, cos) = SinCos(PI + a); var from = h + V(sin * .085f, -.040f, -cos * .090f); Lock(from, from + V(sin * .12f, -l * .55f, -cos * .16f), from + V(sin * .10f + .30f * l, -l, -cos * .15f), w, true); }
    }

    // ---------------------------------------------------------------- the sword

    /// <summary>A blade as broad as a hand.</summary>
    private static void Sword(Flesh f, float fine)
    {
        Hold hand = new(S.Hand + 1, 1); var edge = B.Body.Along; var side = B.Body.Palm;
        float[] x = [-.024f, -.014f, .006f, .034f, .006f, -.014f], z = [0, .0066f, .0080f, 0, -.0080f, -.0066f];
        f.Sheet(6, Few(22, fine, 8), true, (u, v) => { int c = (int)Round(u * 6) % 6; float w = 1 - .15f * v, tip = Smooth(.93f, 1, v); float across = x[c] * w; if (tip > 0) across = float.Lerp(across, -.024f * w, tip * .98f); return B.OnBlade(Max(v, .0001f)) + edge * across + side * (z[c] * w * (1 - tip * .8f)); }, (_, _) => hand, (u, v) => { int c = (int)Round(u * 6) % 6; return Paint(c / 6f, 1, c == 3 ? 1 : c is 2 or 4 ? .45f : 0, Steel, .02f); }, V2(.12f, B.Blade));
        f.Sheet(8, Few(16, fine, 6), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float k = 1 - .12f * Sin(v * PI); return B.OnBlade(-v) + edge * (cos * .0230f * k) + side * (sin * .0165f * k); }, (_, _) => hand, (_, v) => Paint(.2f, 1, v, Cord, .02f), V2(.11f, B.Hilt));
        f.Sheet(16, 4, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = v is < .2f or > .8f ? .018f : .066f; return B.OnBlade(-.004f - .016f * (v > .5f ? 1 : 0)) + edge * (cos * r) + side * (sin * r); }, (_, _) => hand, (_, v) => Paint(.4f, 1, v, Gilt, .1f), V2(.3f, .1f));
        f.Sheet(8, 4, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float k = Sin(v * PI * .96f + .06f); return B.OnBlade(-1 - .05f * v) + (edge * (cos * .030f) + side * (sin * .022f)) * k; }, (_, _) => hand, (_, v) => Paint(.6f, .9f, v, Gilt, .1f), V2(.12f, .03f));
    }

    // ---------------------------------------------------------------- the winter on him

    /// <summary>One crystal: a bar with five or six flat sides that is thickest near its root and ends in a point off its middle.</summary>
    private static void Crystal(Flesh f, Hold hold, Vector3 root, Vector3 tip, float wide, int seed, float flat = .75f)
    {
        var dice = new Random(seed); float R(float a, float b) => a + (b - a) * dice.NextSingle(); int n = 5 + (seed & 1); var way = tip - root; float l = way.Length(); way /= l; var a = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .8f ? Vector3.UnitX : Vector3.UnitY)); var b = Vector3.Cross(way, a); float turn = R(0, 6);
        var spokes = new (float At, float Long)[n]; for (int i = 0; i < n; i++) spokes[i] = (turn + (i + R(-.22f, .22f)) / n * Tau, R(.82f, 1.15f)); (float T, float W)[] rings = [(-.10f, .70f), (.26f, 1), (.70f, .66f)];
        Vector3 On(int ring, int i) { var (at, k) = spokes[i % n]; var (sin, cos) = SinCos(at); return root + way * (l * (rings[ring].T + (ring == 2 ? .10f * Sin(at * 2 + turn) : 0))) + (a * cos + b * (sin * flat)) * (wide * k * rings[ring].W); }
        void Face(float t0, float t1, params ReadOnlySpan<Vector3> p)
        {
            var normal = Vector3.Normalize(Vector3.Cross(p[1] - p[0], p[2] - p[0])); var middle = (p[0] + p[1] + p[2]) / 3; if (Vector3.Dot(normal, middle - (root + way * Vector3.Dot(middle - root, way))) < 0) normal = -normal; float tone = R(0, 1); uint first = (uint)f.Vertices.Count;
            for (int i = 0; i < p.Length; i++) f.Put(new(p[i], normal, Paint(tone, 1, i < 2 ? t0 : t1, Ice, .02f), V2(Vector3.Dot(p[i] - root, Vector3.Normalize(p[1] - p[0])), Vector3.Dot(p[i] - root, way))), hold);
            for (uint i = 2; i < p.Length; i++) { f.Indices.Add(first); f.Indices.Add(first + i - 1); f.Indices.Add(first + i); }
        }
        var end = root + way * l + a * (wide * R(-.25f, .25f)); for (int i = 0; i < n; i++) { for (int r = 0; r < 2; r++) Face(r * .4f, r * .4f + .4f, On(r, i), On(r, i + 1), On(r + 1, i + 1), On(r + 1, i)); Face(.8f, 1, On(2, i), On(2, i + 1), end); }
    }

    /// <summary>The ice in three pieces: 0 over his shoulders and arms, 1 over breast, back and hem, 2 over the helmet. It has grown on the side from which the wind came, his left.</summary>
    private static void Winter(Flesh f, int piece)
    {
        int seed = 100 + piece * 50; void Grow(Hold hold, Vector3 from, Vector3 to, float wide, float flat = .75f) => Crystal(f, hold, from, to, wide, seed++, flat); var h = B.Head;
        if (piece == 0)
        {
            // On the left shoulder a crag of four, the largest thing on him. On the right only two.
            void On(int s, float w, float t, Vector3 way, float l, float wide) { var at = Side(Wing(w, t, -.01f), s); Grow(OnWing(s), at, at + Side(Vector3.Normalize(way), s) * l, wide); }
            On(0, .10f, .02f, V(.62f, 1, .10f), .46f, .092f); On(0, -.55f, .06f, V(.95f, .75f, -.30f), .30f, .070f); On(0, .70f, .08f, V(.70f, .80f, .55f), .34f, .074f); On(0, .15f, .42f, V(1, .10f, .05f), .27f, .072f);
            On(1, .25f, .04f, V(.80f, .85f, .25f), .24f, .062f); On(1, -.45f, .10f, V(1, .45f, -.20f), .16f, .048f);
            // Under the wings it hangs.
            foreach (var (s, w, l, wide) in ((int, float, float, float)[])[(0, -.70f, .20f, .030f), (0, -.05f, .32f, .042f), (0, .62f, .24f, .034f), (1, .10f, .17f, .028f), (1, .70f, .12f, .022f)]) { var at = Side(Wing(w, .97f, .0f), s); Grow(OnWing(s), at, at + V(0, -l, 0), wide, 1); }
            var arm = Side(Vector3.Lerp(B.Elbow, B.Wrist, .10f), 0); Grow(new(S.Fore, 1), arm + V(-.05f, .02f, .02f), arm + V(-.24f, .10f, .16f), .056f); Grow(new(S.Fore, 1), arm + V(-.04f, -.07f, .01f), arm + V(-.17f, -.08f, .10f), .040f);
        }
        else if (piece == 1)
        {
            // Down his breast on the left it lies in two long pieces, and out of his back stands a comb.
            void Lies(float a0, float y0, float a1, float y1, float wide) => Grow(new(S.Chest, .8f, S.Loin, .2f), Trunk(a0, y0, .020f), Trunk(a1, y1, .040f), wide, .6f);
            Lies(-.62f, 1.36f, -.30f, 1.06f, .070f); Lies(-.98f, 1.30f, -.82f, 1.02f, .060f); Lies(-.25f, 1.34f, -.02f, 1.17f, .044f);
            foreach (var (x, y, l, wide) in ((float, float, float, float)[])[(-.10f, 1.36f, .34f, .070f), (.03f, 1.30f, .28f, .060f), (-.05f, 1.18f, .22f, .054f)]) { var at = V(x, y, .20f); Grow(new(S.Chest, 1), at, at + Vector3.Normalize(V(x * 2.5f, .55f, 1)) * l, wide); }
            foreach (var (a, l, wide) in ((float, float, float)[])[(.6f, .13f, .026f), (1.9f, .15f, .028f), (3.2f, .22f, .036f), (4.1f, .28f, .042f), (4.9f, .21f, .036f), (5.6f, .15f, .028f)]) { var at = B.OnHem(a, 1) + Vector3.Normalize(B.Out(a, 1)) * .020f; Grow(Skirts(a, .95f), at, at + V(0, -l, 0), wide, 1); }
        }
        else
        {
            Hold skull = new(S.Skull, 1); int first = f.Vertices.Count;
            // The broken horn has grown again, thicker than it was, and beside it two more stand on the bowl.
            var from = Side(Horn(.42f), 0); var mid = Side(Horn(.74f), 0); Grow(skull, from, mid + V(-.02f, .01f, 0), .040f); Grow(skull, Vector3.Lerp(from, mid, .72f), Side(Horn(1.04f), 0) + V(-.015f, .03f, 0), .044f);
            Grow(skull, Bowl(-.9f, .75f, -.02f), Bowl(-.9f, .75f, -.02f) + Vector3.Normalize(V(-.75f, 1, .15f)) * .235f, .056f); Grow(skull, Bowl(-1.9f, .70f, -.02f), Bowl(-1.9f, .70f, -.02f) + Vector3.Normalize(V(-.70f, .85f, .70f)) * .20f, .054f); Grow(skull, Bowl(-2.9f, .9f, -.02f), Bowl(-2.9f, .9f, -.02f) + Vector3.Normalize(V(-.1f, .8f, 1)) * .15f, .046f);
            // From the brim on his left hang three, like bars before the eye.
            foreach (var (a, l, wide) in ((float, float, float)[])[(-.92f, .110f, .017f), (-.66f, .070f, .013f), (.95f, .060f, .013f)]) { var (sin, cos) = SinCos(a); var at = Bowl(a, .10f, .004f) + V(sin * .045f, -.012f, -cos * .062f); Grow(skull, at, at + V(0, -l, 0), wide, 1); }
            foreach (var (a, l, wide) in ((float, float, float)[])[(-1.75f, .17f, .026f), (-2.3f, .13f, .022f), (2.6f, .11f, .020f), (1.8f, .08f, .017f)]) { var (sin, cos) = SinCos(a); var at = Rim + V(sin * .335f, -.160f - .020f * (1 + cos), -cos * .33f); Grow(skull, at, at + V(0, -l, 0), wide, 1); }
            for (int i = first; i < f.Vertices.Count; i++) f.Vertices[i] = f.Vertices[i] with { Position = B.Larger(f.Vertices[i].Position) };
        }
    }
}
