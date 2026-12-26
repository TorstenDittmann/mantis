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
/// The lord of the castle in the ice as one skinned model: black plates laced with red cord, an iron mask, white hair that froze while the wind blew through it, and on top of it the winter in three pieces that can burst from him.
/// Vertex color: x a tone, y how open to the light, z a place on the piece (0 its upper edge, 1 its lower), w what it is, and by its fraction how much rime lies there. Made ahead by Art/great/lord.cs.
/// </summary>
internal static class LordBody
{
    public const int Plate = 1, Iron = 2, Cloth = 3, Gilt = 4, Cord = 5, Hair = 6, Ice = 7, Hide_ = 8, Eyes = 9, Steel = 10, Skin = 11;
    private static Vector4 Paint(float tone, float open, float z, int kind, float rime) => new(tone, open, z, kind + Math.Clamp(rime, .02f, .98f));
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <param name="fine">1 up close, 2 across the hall and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var body = Clothes(); var all = new Flesh(); All(all, body, fine); var parts = new List<Cast> { all.Part("armour") };
        for (int k = 0; k < 3; k++) { var ice = new Flesh(); Winter(ice, k, fine); parts.Add(ice.Part("ice" + k)); }
        var shade = new Flesh(); All(shade, body, 4); parts.Add(shade.Part("shade").Less(14000)); return [.. parts];
    }

    private static void All(Flesh f, Clay body, float fine)
    {
        f.Add(body.Skin(.0075f * fine), p => body.At(p, .02f).Hold, (p, n) => Paint(.3f, ApeBody.Light(body, p, n, .012f), Smooth(.2f, .06f, p.Y), p.Y < .17f ? Hide_ : Cloth, .25f + .5f * Smooth(.5f, .1f, p.Y)), (p, n) => new Vector2(Atan2(p.X - Sign(p.X) * .12f, -p.Z) * .11f, p.Y) * B.Size);
        Cuirass(f, fine); Skirt(f, fine); for (int s = 0; s < 2; s++) { Shoulders(f, s, fine); Arm(f, s, fine); Shin(f, s, fine); } Head(f, fine); Sword(f, fine);
    }

    private static int Few(float n, float fine, int least = 3) => Math.Max(least, (int)(n / fine));

    /// <summary>One row of scales, a thin plate with a lower edge that turns in. <paramref name="on"/> gives a point for u along the row, how far down it is from 0 to 1 and how far out from where it lies.</summary>
    private static void Row(Flesh f, Func<float, float, float, Vector3> on, Func<float, float, Hold> hold, float wide, float high, float fine, int row, float rime, float shade = 1, int kind = Plate, bool round = false, int columns = 30, bool flip = false)
    {
        int rows = fine > 2.5f ? 2 : 5; float[] down = rows == 2 ? [0, 1, 1.0f] : [0, .5f, .93f, 1, 1, .93f], out_ = rows == 2 ? [0, .006f, -.004f] : [0, .0035f, .0062f, .0052f, -.0010f, -.0030f];
        f.Sheet(Few(columns, fine, 4), rows, round, (u, v) => { int k = (int)Round(v * rows); return on(u, down[k], out_[k]); }, (u, v) => hold(u, down[(int)Round(v * rows)]), (u, v) => { int k = (int)Round(v * rows); return Paint((row % 10) * .1f, shade * (.38f + .62f * Smooth(0, .35f, down[k])) * (k > 3 ? .5f : 1), down[k], kind, rime * .8f + .16f * down[k]); }, new(wide * B.Size, high * B.Size), flip);
    }

    // ---------------------------------------------------------------- what lies under the armour

    private static Clay Clothes()
    {
        var c = new Clay(); var down = -Vector3.UnitY; c.Rod(S.Pelvis, V(0, .890f, .045f), V(0, .980f, .045f), .115f, .108f, .05f, down, 1.25f).Rod(S.Loin, V(0, .98f, .045f), V(0, 1.12f, .045f), .100f, .105f, .05f, down, 1.25f).Egg(S.Chest, V(0, 1.225f, .040f), V(.160f, .140f, .105f), .04f, down).Rod(S.Chest, V(-.13f, 1.335f, .02f), V(.13f, 1.335f, .02f), .052f, .052f, .05f, down).Rod(S.Neck, V(0, 1.34f, .02f), V(0, 1.50f, -.005f), .060f, .055f, .04f, down);
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 a = M(B.Shoulder), b = M(B.Elbow), f = M(B.Wrist), h = M(B.Hip), k = M(B.Knee), n = M(B.Ankle);
            c.Egg(S.Arm + s, a, V(.066f, .066f, .064f), .04f, down).Rod(S.Arm + s, a, b, .062f, .056f, .03f, down).Rod(S.Fore + s, b, Vector3.Lerp(b, f, .93f), .056f, .034f, .03f, down);
            // Wide trousers, bound below the knee.
            c.Rod(S.Thigh + s, h, Vector3.Lerp(h, k, .85f), .108f, .104f, .05f, down).Egg(S.Shin + s, k + V(0, -.030f, 0), V(.092f, .074f, .096f), .05f, down).Rod(S.Shin + s, k + V(0, -.08f, 0), n + V(0, .02f, 0), .060f, .046f, .02f, down);
            // Shoes of bearskin.
            c.Rod(S.Foot + s, n + V(0, .035f, .005f), n + V(0, -.035f, .010f), .058f, .056f, .02f, down).Egg(S.Foot + s, n + V(0, -.048f, -.050f), V(.054f, .042f, .095f), .04f, V(0, -.2f, -1)).Egg(S.Toes + s, n + V(.006f, -.054f, -.140f), V(.055f, .036f, .060f), .035f, V(0, -.2f, -1));
        }
        c.Relief = (p, d) =>
        {
            if (Abs(d) > .03f) return d; float x = Abs(p.X); bool leg = p.Y < .96f && p.Y > .40f;
            if (leg) { float a = Atan2(x - .12f, -p.Z); d += .0090f * Sin(a * 9 + 3 * At(p * 6)) * Smooth(.44f, .56f, p.Y) + .007f * Sin(p.Y * 70 + 4 * At(p * 9)) * Smooth(.60f, .48f, p.Y); }
            else if (p.Y > 1 && x > .24f) { var w = p - Side(B.Shoulder, p.X < 0 ? 0 : 1); d += .0055f * Sin(w.Length() * 105 + 4 * At(p * 11)); }
            else if (p.Y < .19f) d += .006f * (At(p * 60) - .5f) + .004f * (At(p * 160) - .5f);
            return Max(d, .001f - p.Y);
        };
        return c;
    }

    // ---------------------------------------------------------------- the plates

    /// <summary>A point of the breastplate. 0 is in front, and a quarter turn is his right side.</summary>
    private static Vector3 Trunk(float a, float y, float out_)
    {
        float up = Smooth(.95f, 1.22f, y), x = float.Lerp(.168f, .212f, up) - .040f * Smooth(1.25f, 1.40f, y), z = float.Lerp(.136f, .172f, up) - .030f * Smooth(1.26f, 1.40f, y); var (sin, cos) = SinCos(a);
        float e = .80f; return B.Middle + V(Sign(sin) * Pow(Abs(sin), e) * (x + out_), y, -Sign(cos) * Pow(Abs(cos), e) * (z + out_));
    }
    private static Hold OnTrunk(float y) { float k = Smooth(1.02f, 1.20f, y), p = Smooth(1.04f, .95f, y); return new(S.Chest, k, S.Loin, (1 - k) * (1 - p), S.Pelvis, (1 - k) * p); }

    private static void Cuirass(Flesh f, float fine)
    {
        const int Rows = 7; const float High = .062f, Low = .952f;
        for (int r = 0; r < Rows; r++)
        {
            float top = Low + (Rows - r) * High * .92f, bottom = top - High * 1.12f; bool open = r < 3;
            if (!open) Row(f, (u, d, o) => Trunk(u * Tau, float.Lerp(top, bottom, d), .010f + .008f * d + o), (_, d) => OnTrunk(float.Lerp(top, bottom, d)), 1.15f, High, fine, r, .12f, 1 - .25f * Smooth(4, 7, r), round: true, columns: 84);
            // Above, the plates leave room for the arms.
            else foreach (float back in (float[])[0, PI]) { float half = back == 0 ? .74f + .12f * r : .86f + .12f * r; Row(f, (u, d, o) => Trunk(back + (u * 2 - 1) * half, float.Lerp(top, bottom, d), .010f + .008f * d + o), (_, d) => OnTrunk(float.Lerp(top, bottom, d)), .42f, High, fine, r, back == 0 ? .25f : .4f, columns: 36); }
        }
        // The upper rim of iron, and the belt of white cloth over the lowest row.
        foreach (float back in (float[])[0, PI]) Row(f, (u, d, o) => Trunk(back + (u * 2 - 1) * .70f, 1.372f - .030f * d - .018f * Cos((u * 2 - 1) * 1.5f) * (back == 0 ? 1 : .2f), .010f + o), (_, _) => new(S.Chest, 1), .40f, .03f, fine, 3, .4f, kind: Iron, columns: 30);
        f.Sheet(Few(84, fine, 12), Few(10, fine, 3), true, (u, v) => { float a = u * Tau, w = v * 2 - 1; return Trunk(a, .990f + w * .026f + .004f * Sin(a * 3), .026f + .007f * (1 - w * w) + .0035f * Sin(w * 9 + a * 2)); }, (u, v) => OnTrunk(.990f), (_, v) => Paint(.85f, .55f + .45f * Smooth(0, .3f, Min(v, 1 - v)), v, Cloth, .3f), V2(1.2f, .06f), true);
        for (int e = 0; e < 2; e++) { int k = e; f.Sheet(Few(8, fine), Few(22, fine, 6), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .030f * (1 - .35f * Smooth(.2f, 0, v)); var at = Trunk(.32f + .10f * k, .985f - v * (.24f + .07f * k), .034f + .030f * v + .010f * Sin(v * 7 + k)); return at + V(cos * r, 0, sin * r * .28f) * (1 + .3f * v); }, (_, v) => Skirts(T.Round(0), v * .55f), (_, v) => Paint(.85f, .9f, v, Cloth, .3f + .5f * v), V2(.12f, .32f), true); }
        // Straps over the shoulders.
        for (int s = 0; s < 2; s++) { int side = s; f.Sheet(Few(8, fine), Few(20, fine, 6), false, (u, v) => { float a = (v - .5f) * PI, w = u * 2 - 1; return Side(V(.128f + .036f * w, 1.330f + .072f * Cos(a) + .006f * (1 - w * w), .036f + .150f * Sin(a)), side); }, (_, _) => new(S.Chest, .8f, S.Collar + side, .2f), (u, v) => Paint(.2f, .9f, .5f, Iron, .75f), V2(.08f, .4f), side == 0); }
    }
    private static Vector2 V2(float x, float y) => new Vector2(x, y) * B.Size;

    private static Hold Skirts(float round, float t) { int chain = Math.Clamp((int)(round / Tau * T.HemChains), 0, T.HemChains - 1); float k = Math.Clamp(t * T.Pieces - .5f, 0, T.Pieces - 1); int piece = Math.Min((int)k, T.Pieces - 2); float g = k - piece; int first = T.Hem + chain * T.Pieces + piece; return new(first, 1 - g, first + 1, g); }

    /// <summary>Eight plates of five rows that hang from the belt.</summary>
    private static void Skirt(Flesh f, float fine)
    {
        for (int c = 0; c < T.HemChains; c++) for (int r = 0; r < 5; r++)
        {
            float a = T.Round(c), t0 = .04f + r * .185f, t1 = t0 + .215f, half = PI / T.HemChains * .96f; int row = r;
            // Cords at first, then plates.
            Row(f, (u, d, o) => { float t = float.Lerp(t0, t1, d), w = u * 2 - 1, k = a + w * half; var p = B.OnHem(k, t); var q = B.OnHem(a, t); var out_ = Vector3.Normalize(B.Out(a, t)); var flat = q + Vector3.Cross(out_, Vector3.UnitY) * -Vector3.Dot(p - q, Vector3.Cross(Vector3.UnitY, out_)); return Vector3.Lerp(p, flat, .55f) + out_ * (.016f + .007f * d + o + .006f * (c & 1)) * 1.1f; }, (_, d) => Skirts(a, float.Lerp(t0, t1, d)), .17f, .082f, fine, r + 1, .1f + .12f * r, 1, columns: 14);
        }
    }

    /// <summary>The great square plate that hangs before each upper arm.</summary>
    private static void Shoulders(Flesh f, int s, float fine)
    {
        Vector3 M(Vector3 v) => Side(v, s); var down = Vector3.Normalize(V(.20f, -1, .02f)); var out_ = Vector3.Normalize(V(1, .20f, 0)); var root = B.Shoulder + V(.020f, .055f, .010f);
        for (int r = 0; r < 6; r++)
        {
            float t0 = r * .058f, t1 = t0 + .068f; Row(f, (u, d, o) => { float w = u * 2 - 1, t = float.Lerp(t0, t1, d); return M(root + down * t + out_ * (.066f - .046f * w * w + .007f * d + o + .030f * Smooth(0, .1f, t)) + V(0, 0, w * (.150f + .08f * t))); }, (_, _) => new(S.Arm + s, .62f, S.Collar + s, .38f), .34f, .06f, fine, r + 2, .30f + .06f * r, columns: 24, flip: s == 0);
        }
        // The upper rim, gilt once, and three cords that hold it.
        Row(f, (u, d, o) => { float w = u * 2 - 1; return M(root + down * (d * .034f - .030f) + out_ * (.058f - .044f * w * w + o + .022f * d) + V(0, 0, w * .150f)); }, (_, _) => new(S.Arm + s, .62f, S.Collar + s, .38f), .32f, .03f, fine, 4, .7f, kind: Gilt, columns: 24, flip: s == 0);
        for (int k = -1; k < 2; k++) { int at = k; f.Sheet(6, Few(10, fine), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); var p = Vector3.Lerp(V(.130f, 1.405f, .036f + .05f * at), root + V(.045f, -.012f, .09f * at), v) + V(0, .028f * Sin(v * PI), 0); return M(p + V(0, cos, sin) * .0085f); }, (_, v) => new(S.Chest, 1 - v, S.Collar + s, v), (_, _) => Paint(.5f, .9f, .5f, Cord, .4f), V2(.05f, .14f), s == 0); }
    }

    private static void Arm(Flesh f, int s, float fine)
    {
        Vector3 M(Vector3 v) => Side(v, s); var way = Vector3.Normalize(B.Wrist - B.Elbow); var out_ = Vector3.Normalize(V(1, 0, .35f) - way * Vector3.Dot(V(1, 0, .35f), way)); var fore = Vector3.Cross(way, out_); float l = Vector3.Distance(B.Elbow, B.Wrist);
        Vector3 On(float a, float t, float r) { var (sin, cos) = SinCos(a); return M(B.Elbow + way * (t * l) + (out_ * cos + fore * sin) * r); }
        // Seven splints on the forearm, side by side, with cloth between.
        for (int k = 0; k < 7; k++) { float a = (k - 3) * .36f; int n = k; f.Sheet(4, Few(8, fine), false, (u, v) => { float w = u * 2 - 1, t = float.Lerp(.16f, .90f, v); return On(a + w * .13f, t, float.Lerp(.066f, .046f, t) + .005f * (1 - w * w * w * w) - .008f * Smooth(.92f, 1, Abs(v * 2 - 1))); }, (_, _) => new(S.Fore + s, 1), (u, v) => Paint(.3f + .05f * n, .6f + .4f * Smooth(0, .3f, Min(u, 1 - u)), v, Iron, .35f), V2(.02f, .22f), s == 1); }
        // A round boss on the elbow, and a band at the wrist.
        f.Sheet(Few(18, fine, 6), Few(6, fine), true, (u, v) => { float a = u * Tau, r = v * .042f; var (sin, cos) = SinCos(a); return M(B.Elbow + out_ * (.050f + .024f * Sqrt(1 - .98f * v * v)) + way * (cos * r) + fore * (sin * r)); }, (_, _) => new(S.Arm + s, .5f, S.Fore + s, .5f), (_, v) => Paint(.5f, 1 - .3f * v, v, Iron, .5f), V2(.2f, .05f), s == 0);
        f.Sheet(Few(24, fine, 8), 4, true, (u, v) => On(u * Tau, .90f + .10f * v, .043f + .006f * Sin(v * PI)), (_, _) => new(S.Fore + s, .7f, S.Hand + s, .3f), (_, v) => Paint(.5f, .8f, .5f, Cord, .4f), V2(.25f, .03f), s == 1);
        // The hand in a black glove, with an iron plate over its back.
        int first = f.Vertices.Count; var hand = SatoriClay.HandClay(s); f.Add(hand.Skin(.0036f * Min(fine, 2.6f)), p => hand.At(p, .0045f).Hold, (p, n) => Paint(.1f, ApeBody.Light(hand, p, n, .0045f), .2f, Hide_, .22f + .5f * SatoriBody.Knuckle(Side(p, s) - S.Wrist)), (p, n) => { var q = Side(p, s) - S.Wrist; return new Vector2(Vector3.Dot(q, S.Across), Vector3.Dot(q, S.Along)) * B.Size; });
        f.Sheet(Few(12, fine, 4), Few(8, fine), false, (u, v) => { float w = u * 2 - 1; return Side(S.OnHand(w * (.042f - .010f * v), .004f + .094f * v, -.026f + .012f * w * w + .006f * v), s); }, (_, _) => new(S.Hand + s, 1), (u, v) => Paint(.6f, .9f, v, Iron, .5f), V2(.08f, .10f), s == 1);
        for (int i = first; i < f.Vertices.Count; i++) f.Vertices[i] = f.Vertices[i] with { Position = Side(B.Wrist, s) + (f.Vertices[i].Position - Side(S.Wrist, s)) * B.Grip };
    }

    private static void Shin(Flesh f, int s, float fine)
    {
        var knee = B.Knee + V(0, .040f, -.030f); var foot = B.Ankle + V(0, .040f, 0);
        for (int k = 0; k < 5; k++) { float a = (k - 2) * .46f; int n = k; f.Sheet(5, Few(12, fine), false, (u, v) => { float w = u * 2 - 1, t = v, r = float.Lerp(.094f, .058f, Smooth(0, .45f, t)) + .012f * Smooth(.15f, 0, t); var (sin, cos) = SinCos(a + w * .21f); return Side(Vector3.Lerp(knee + V(0, n == 2 ? .035f : n is 1 or 3 ? .018f : 0, 0) * (1 - t), foot, t) + V(sin, 0, -cos) * (r + .004f * (1 - w * w)), s); }, (_, _) => new(S.Shin + s, 1), (u, v) => Paint(.2f + .1f * n, .55f + .45f * Smooth(0, .2f, Min(u, 1 - u)), v, Iron, .25f + .4f * v), V2(.05f, .36f), s == 1); }
        foreach (float t in (float[])[.30f, .82f]) f.Sheet(Few(24, fine, 8), 6, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); var (up, o) = SinCos(v * Tau); return Side(Vector3.Lerp(B.Knee + V(0, .02f, -.004f), foot, t) + V(sin, 0, -cos) * (float.Lerp(.080f, .062f, t) + .007f * o) + V(0, .010f * up, 0), s); }, (_, _) => new(S.Shin + s, 1), (_, _) => Paint(.5f, .8f, .5f, Cord, .5f), V2(.4f, .05f), s == 1);
    }

    // ---------------------------------------------------------------- the head

    private static void Head(Flesh f, float fine)
    {
        var h = B.Head; Hold skull = new(S.Skull, 1); Vector3 rim = h + V(0, .040f, .012f);
        // What one sees of the man: skin like paper round two eyes.
        var man = new Clay(); man.Egg(S.Skull, h + V(0, .010f, -.004f), V(.074f, .100f, .088f), .02f).Egg(S.Skull, h + V(0, -.012f, -.082f), V(.013f, .024f, .018f), .015f); for (int s = 0; s < 2; s++) man.Egg(S.Skull, h + Side(V(.030f, .030f, -.082f), s), V(.024f, .007f, .010f), .010f).Egg(S.Skull, h + Side(V(.0325f, .010f, -.092f), s), V(.019f, .012f, .014f), .010f, cut: true);
        f.Add(man.Skin(.0036f * Min(fine, 2.6f)), _ => skull, (p, n) => Paint(.4f, ApeBody.Light(man, p, n, .006f) * .8f, .3f, Skin, .15f), (p, _) => new Vector2(p.X, p.Y) * B.Size);
        for (int s = 0; s < 2; s++) { int side = s; f.Sheet(Few(12, fine, 6), Few(8, fine, 4), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); var (sv, cv) = SinCos(v * PI); return h + Side(B.Body.EyeAt, side) + V(sin * sv, -cv, -cos * sv) * .0135f; }, (_, _) => new(S.Eye + side, 1), (u, v) => Paint(.5f, 1, .5f, Eyes, .02f), V2(.05f, .03f)); }

        // The mask: iron cheeks and a nose, a mouth that has been shouting for a very long time.
        var mask = new Clay(); mask.Egg(S.Skull, h + V(0, -.052f, -.020f), V(.083f, .064f, .086f), .02f).Egg(S.Skull, h + V(0, -.100f, -.050f), V(.044f, .030f, .050f), .03f).Rod(S.Skull, h + V(0, .004f, -.092f), h + V(0, -.036f, -.122f), .010f, .015f, .014f);
        for (int s = 0; s < 2; s++) mask.Egg(S.Skull, h + Side(V(.044f, -.024f, -.078f), s), V(.026f, .020f, .024f), .018f).Rod(S.Skull, h + Side(V(.012f, -.040f, -.110f), s), h + Side(V(.048f, -.078f, -.082f), s), .008f, .006f, .012f).Egg(S.Skull, h + Side(V(.036f, .016f, -.080f), s), V(.030f, .020f, .034f), .010f, cut: true).Egg(S.Skull, h + Side(V(.009f, -.044f, -.128f), s), V(.005f, .005f, .008f), .004f, cut: true);
        mask.Egg(S.Skull, h + V(0, -.074f, -.104f), V(.030f, .013f, .040f), .010f, cut: true); mask.Relief = (p, d) => { var q = p - h; return Abs(d) > .012f ? d : d + .0022f * Sin(q.Y * 210 + 60 * Abs(q.X)) * Smooth(.018f, .045f, Abs(q.X)) * Smooth(-.020f, -.045f, q.Y); };
        f.Add(mask.Skin(.0030f * Min(fine, 2.6f), p => p.Y < h.Y + .004f + .3f * Max(0, .02f - Abs(p.X - h.X)) && p.Z < h.Z + .045f), _ => skull, (p, n) => Paint(.9f, ApeBody.Light(mask, p, n, .008f), .4f, Iron, .3f), (p, _) => new Vector2(p.X, p.Y) * B.Size);
        for (int s = 0; s < 2; s++) for (int t = 0; t < 4; t++) { int side = s, k = t; f.Sheet(5, 3, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .0042f * (1 - .5f * v); return h + Side(V(.004f + k * .0078f, (k == 2 ? -.066f : -.0645f) - .010f * v * (k == 2 ? 1.6f : 1), -.106f + .010f * k * k * .22f), side) + V(sin, 0, cos) * r; }, (_, _) => skull, (_, v) => Paint(.8f, .8f, v, Gilt, .2f), V2(.02f, .02f), true); }

        // The helmet: a bowl of 32 plates with a rib on each seam, and a hole at the top with a gilt collar.
        Vector3 Bowl(float a, float e, float o) { var (sin, cos) = SinCos(a); var (up, out_) = SinCos(e); float rib = .0040f * Pow(Abs(Cos(a * 16)), 12) * Smooth(1.45f, 1.2f, e); return rim + V(sin * out_ * (.118f + rib + o), up * (.128f + rib + o), -cos * out_ * (.136f + rib + o)); }
        f.Sheet(Few(192, fine, 24), Few(14, fine, 5), true, (u, v) => Bowl(u * Tau, v * PI / 2 * .985f, 0), (_, _) => skull, (u, v) => Paint(.1f, 1, v, Iron, .35f + .5f * v), V2(.8f, .2f));
        f.Sheet(Few(20, fine, 8), Few(8, fine, 4), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .020f + .010f * Cos(v * PI) + .003f * Cos(u * Tau * 8); return rim + V(sin * r, .124f + .022f * v, -cos * r); }, (_, _) => skull, (_, v) => Paint(.7f, 1, v, Gilt, .5f), V2(.12f, .04f));
        f.Sheet(Few(40, fine, 10), Few(6, fine, 3), false, (u, v) => { float a = (u * 2 - 1) * 1.02f; var p = Bowl(a, .02f, 0); var (sin, cos) = SinCos(a); return p + V(sin, 0, -cos) * (.052f * v * Pow(Cos(a * 1.35f), .5f)) + V(0, -.016f * v - .010f * v * v, 0); }, (_, _) => skull, (_, v) => Paint(.1f, .9f, v, Iron, .55f), V2(.3f, .05f), true);
        // The neck guard, five rows that open like a bell and leave the face free.
        for (int r = 0; r < 5; r++) { int row = r; float t0 = r * .19f, t1 = t0 + .24f, half = 2.22f - .05f * r; Row(f, (u, d, o) => { float t = float.Lerp(t0, t1, d), a = PI + (u * 2 - 1) * half; var (sin, cos) = SinCos(a); float w = .128f + .108f * Pow(t, .85f) + .004f * d + o; return rim + V(sin * w, .008f - .142f * t - .012f * t * t * (1 + cos), -cos * (w * 1.02f + .012f)); }, (_, _) => skull, .75f, .036f, fine, r + 3, .25f + .1f * r, columns: 64); }
        // Its upper row turns back on both sides and carries his sign.
        for (int s = 0; s < 2; s++) { int side = s; f.Sheet(Few(10, fine, 4), Few(6, fine, 3), false, (u, v) => { var (sin, cos) = SinCos(.80f + .15f * u); return Side(rim + V(sin * .134f, .012f - .062f * v, -cos * .142f) + V(.72f, 0, .28f + .5f * u) * (.070f * u) + V(0, .010f * u, 0), side); }, (_, _) => skull, (u, v) => Paint(.6f, .9f, Max(Abs(u * 2 - 1), Abs(v * 2 - 1)), Gilt, .35f), V2(.08f, .07f), side == 1); }
        // Two horns of gilt bronze. The left one has broken off, long ago, in another war.
        for (int s = 0; s < 2; s++)
        {
            int side = s; float whole = s == 0 ? .46f : 1; Vector3 Horn(float t) => rim + V(.018f + .150f * Pow(t, .72f) - .060f * t * t * t, .034f + .330f * t, -.138f - .030f * Sin(t * 2.4f) + .03f * t);
            f.Sheet(4, Few(26, fine, 6), true, (u, v) => { float t = v * whole; var at = Horn(t); var way = Vector3.Normalize(Horn(t + .01f) - at); var across = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); float w = .011f + .024f * Smooth(.05f, .80f, t) * (1 - Smooth(.86f, 1, t)) - (s == 0 && v > .97f ? .006f : 0); int c = (int)Round(u * 4) % 4; if (t > .985f) w = .001f; return Side(at + across * (c switch { 0 => w, 2 => -w, _ => 0 }) + V(0, 0, c switch { 1 => -.004f, 3 => .004f, _ => 0 }), side); }, (_, _) => skull, (_, v) => Paint(.6f, 1, v, Gilt, .25f + .4f * v), V2(.08f, .4f), side == 0);
        }
        f.Sheet(Few(24, fine, 8), Few(6, fine, 3), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = .036f * (1 - v); return rim + V(sin * r, .038f + cos * r, -.146f - .012f * Sqrt(Max(0, 1 - (1 - v) * (1 - v)))); }, (_, _) => skull, (_, v) => Paint(.6f, 1, v, Gilt, .3f), V2(.2f, .04f), true);
        // A knot of cord under his chin.
        f.Sheet(6, Few(40, fine, 10), false, (u, v) => { float a = (v * 2 - 1) * 1.45f; var (sin, cos) = SinCos(a); var (y, x) = SinCos(u * Tau); return h + V(sin * (.088f + .007f * x), -.112f * Pow(Max(cos, 0), .7f) - .006f + .007f * y, -.052f * cos - .010f - .004f * x); }, (_, _) => skull, (_, _) => Paint(.5f, .9f, .5f, Cord, .5f), V2(.05f, .3f), true);
        Beard(f, fine);
    }

    /// <summary>His hair and his beard. They froze in the wind that came in by the small door on his left, and have stayed as it held them.</summary>
    private static void Beard(Flesh f, float fine)
    {
        var dice = new Random(11); float R(float a, float b) => a + (b - a) * dice.NextSingle(); var h = B.Head; var wind = V(.82f, .02f, .16f); float thick = Pow(fine, .8f);
        void Lock(Vector3 from, Vector3 way, float length, float wide, float blown, bool behind)
        {
            float turn = R(0, 6), curl = R(.004f, .012f) * (behind ? 2.2f : 1); Vector3 On(float t) => from + way * (length * t) + V(0, -.5f * length * t * t * (1 - blown), 0) + wind * (length * blown * t * t * .75f) + V(Sin(t * 9 + turn), 0, Cos(t * 7 + turn)) * (curl * t);
            f.Sheet(2, Few(7, fine, 3), false, (u, v) => { var at = On(v); var along = Vector3.Normalize(On(v + .02f) - at); var across = Vector3.Normalize(Vector3.Cross(along, V(Sin(turn), .3f, Cos(turn)))); float w = u * 2 - 1; return at + across * (w * wide * (1 - .92f * v * v)) + Vector3.Cross(across, along) * (wide * .35f * (1 - w * w)); }, (_, v) => { float k = behind ? Smooth(.15f, .7f, v) * .85f : 0; return new(S.Skull, 1 - k, S.Chest, k); }, (u, v) => Paint(.5f, .35f + .65f * Smooth(0, .3f, v), v, Hair, .2f + .7f * v), V2(wide * 2, length));
        }
        for (int i = 0; i < (int)(170 / thick); i++) { float a = R(-1.05f, 1.05f), y = R(-.128f, -.090f); Lock(h + V(Sin(a) * .050f, y, -.040f - .044f * Cos(a)), Vector3.Normalize(V(Sin(a) * .35f, -1, -.42f * Cos(a))), R(.13f, .26f) * (1.15f - .35f * Abs(a)), R(.0035f, .0065f) * thick, R(.32f, .52f), false); }
        for (int i = 0; i < (int)(46 / thick); i++) { int s = i & 1; Lock(h + Side(V(R(.008f, .022f), -.056f, -.121f), s), Vector3.Normalize(Side(V(1, -.75f, -.25f), s)), R(.05f, .10f), R(.0024f, .0040f) * thick, R(.10f, .40f), false); }
        for (int i = 0; i < (int)(190 / thick); i++) { float a = PI + R(-1.5f, 1.5f); var (sin, cos) = SinCos(a); Lock(h + V(sin * .080f, R(-.05f, .0f), -cos * .088f), Vector3.Normalize(V(sin * .30f, -1, -cos * .75f)), R(.30f, .56f), R(.008f, .015f) * thick, R(.12f, .5f), true); }
    }

    // ---------------------------------------------------------------- the sword

    private static void Sword(Flesh f, float fine)
    {
        Hold hand = new(S.Hand + 1, 1); var edge = B.Body.Along; var side = B.Body.Palm;
        float[] x = [-.0165f, -.010f, .003f, .0205f, .003f, -.010f], z = [0, .0046f, .0056f, 0, -.0056f, -.0046f];
        f.Sheet(6, Few(44, fine, 10), true, (u, v) => { int c = (int)Round(u * 6) % 6; float t = v, w = 1 - .22f * t, tip = Smooth(.955f, 1, t); float across = x[c] * w; if (tip > 0) across = float.Lerp(across, -.0165f * w, tip * (across + .0165f * w) / (.037f * w) * .98f); return B.OnBlade(Max(t, .0001f)) + edge * across + side * (z[c] * w * (1 - tip * .8f)); }, (_, _) => hand, (u, v) => { int c = (int)Round(u * 6) % 6; return Paint(c / 6f, 1, c == 3 ? 1 : c is 2 or 4 ? .45f : 0, Steel, .15f + .45f * v); }, V2(.08f, B.Blade), true);
        f.Sheet(Few(12, fine, 6), Few(36, fine, 5), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); return B.OnBlade(-v) + edge * (cos * .0205f) + side * (sin * .0135f); }, (_, _) => hand, (_, v) => Paint(.2f, 1, v, Cord, .25f), V2(.11f, B.Hilt));
        f.Sheet(Few(28, fine, 8), 4, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = v is < .2f or > .8f ? .016f : .052f; return B.OnBlade(-.004f - .012f * (v > .5f ? 1 : 0)) + edge * (cos * r) + side * (sin * r); }, (_, _) => hand, (_, v) => Paint(.4f, .9f, v, Iron, .5f), V2(.3f, .1f));
        f.Sheet(Few(12, fine, 6), 4, true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float k = Sin(v * PI * .96f + .06f); return B.OnBlade(-1 - .05f * v) + (edge * (cos * .024f) + side * (sin * .017f)) * k; }, (_, _) => hand, (_, v) => Paint(.6f, .9f, v, Gilt, .5f), V2(.12f, .03f));
    }

    // ---------------------------------------------------------------- the winter on him

    /// <summary>The ice in three pieces: 0 over his shoulders and arms, 1 over breast and belt, 2 over helmet and mask. Icicles hang where water ran before it froze.</summary>
    private static void Winter(Flesh f, int piece, float fine)
    {
        var dice = new Random(31 + piece); float R(float a, float b) => a + (b - a) * dice.NextSingle(); var c = new Clay(); var down = -Vector3.UnitY; var ends = new List<(Vector3 At, float Long, float Wide, Hold Hold)>();
        if (piece == 0) for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); float more = s == 0 ? 1.25f : 1; Vector3 Plated(float t, float w, float o) => M(B.Shoulder + V(.020f, .055f, .010f) + Vector3.Normalize(V(.20f, -1, .02f)) * t + Vector3.Normalize(V(1, .20f, 0)) * (.066f - .046f * w * w + .030f * Smooth(0, .1f, t) + o) + V(0, 0, w * (.150f + .08f * t)));
            c.Egg(S.Arm + s, M(V(.275f, 1.398f, .015f)), V(.062f, .020f, .135f) * more, .04f, down); for (int i = 0; i < 9; i++) { float w = (i % 5) / 2f - 1 + R(-.15f, .15f), t = R(.02f, .13f) + (i > 4 ? R(.02f, .10f) * more : 0); c.Rod(S.Arm + s, Plated(t, w, .002f), Plated(t + R(.05f, .15f) * more, w + R(-.1f, .1f), .002f), R(.020f, .030f), R(.006f, .013f), .03f, down, 1.7f, V(0, 0, 1)); }
            for (int i = 0; i < 4; i++) { var at = Vector3.Lerp(B.Elbow, B.Wrist, .05f + .2f * i); c.Rod(S.Fore + s, M(at + V(.048f, .020f, .01f * (i & 1))), M(at + V(.030f, -.045f, .03f)), R(.018f, .026f), R(.008f, .014f), .03f, down, 1.5f, V(.2f, .1f, 1)); }
            for (int i = 0; i < 9; i++) { float w = i / 8f * 2 - 1 + R(-.08f, .08f); ends.Add((M(V(.352f + .02f * (1 - w * w), 1.010f + R(-.004f, .008f), .015f + w * .170f)), R(.05f, .19f) * more, R(.006f, .013f), new(S.Arm + s, .62f, S.Collar + s, .38f))); }
            for (int i = 0; i < 4; i++) ends.Add((M(Vector3.Lerp(B.Elbow, B.Wrist, .2f + .2f * i) + V(.02f, -.055f, .04f)), R(.05f, .14f), R(.005f, .010f), new(S.Fore + s, 1)));
        }
        else if (piece == 1)
        {
            for (int i = 0; i < 26; i++)
            {
                // Water ran down him and froze: tongues that begin at the breast and at the shoulder blades and grow thin toward the belt.
                bool back = i > 14; float a = (back ? PI : -.15f) + R(-.85f, .85f), y = back ? R(1.14f, 1.36f) : R(1.08f, 1.34f), l = R(.05f, .17f), o = .010f; c.Rod(y > 1.12f ? S.Chest : S.Loin, Trunk(a, y, o), Trunk(a + R(-.06f, .06f), y - l * .6f, o + .004f), R(.014f, .025f), R(.008f, .015f), .030f, down, 1.7f, V(Cos(a), 0, Sin(a))).Rod(y > 1.2f ? S.Chest : S.Loin, Trunk(a, y - l * .55f, o + .004f), Trunk(a + R(-.08f, .08f), y - l * 1.3f, o + .004f), .013f, .004f, .025f, down);
            }
            for (int i = 0; i < 22; i++) { float a = i / 22f * Tau + R(-.1f, .1f); if (Cos(a) > .985f) continue; ends.Add((B.OnHem(a, .96f) + Vector3.Normalize(B.Out(a, 1)) * .022f, R(.04f, .17f), R(.005f, .012f), Skirts(a, .95f))); }
            for (int i = 0; i < 9; i++) { float a = (i - 4) * .16f + R(-.05f, .05f); ends.Add((Trunk(a, 1.06f + R(-.02f, .02f), .040f), R(.05f, .12f), R(.005f, .010f), OnTrunk(1.06f))); }
        }
        else
        {
            var h = B.Head; for (int i = 0; i < 26; i++)
            {
                float a = R(-.9f, .9f) + (i % 3 == 0 ? -1.1f : PI), e = R(.25f, 1.45f); Vector3 On(float up) { var (sin, cos) = SinCos(a); var (y, x) = SinCos(Max(up, 0)); return h + V(0, .040f, .012f) + V(sin * x * (.121f - Min(up, 0) * .20f), y * .131f + Min(up, 0) * .10f, -cos * x * (.139f - Min(up, 0) * .20f)); }
                c.Rod(S.Skull, On(e), On(e - R(.2f, .5f)), R(.016f, .026f), R(.008f, .014f), .03f, down, 1.6f, V(Cos(a), 0, Sin(a))); if (i < 13) c.Rod(S.Skull, On(R(-.2f, .1f)), On(R(-.85f, -.4f)), R(.012f, .018f), R(.004f, .009f), .025f, down, 1.5f, V(Cos(a), 0, Sin(a)));
            }
            c.Egg(S.Skull, h + V(-.070f, -.034f, -.054f), V(.024f, .050f, .034f), .03f, down);
            // It lies on the left half of his face like a hand. The broken horn has grown again.
            for (int i = 0; i < 5; i++) c.Rod(S.Skull, h + V(-.110f - .012f * i, .225f + .040f * i, -.145f), h + V(-.122f - .010f * i, .265f + .040f * i, -.142f + .004f * i), .014f - .0022f * i, .0118f - .0022f * i, .01f);
            for (int i = 0; i < 17; i++) { float a = (i / 16f * 2 - 1) * 2.15f + PI; var (sin, cos) = SinCos(a); ends.Add((h + V(sin * .236f, -.106f - .012f * (1 + cos), .012f - cos * .250f), R(.03f, .13f), R(.004f, .010f), new(S.Skull, 1))); }
            for (int i = 0; i < 9; i++) { float a = (i / 8f * 2 - 1) * .85f; ends.Add((h + V(Sin(a) * .160f, .012f, .012f - Cos(a) * .182f), R(.012f, .045f), R(.0028f, .006f), new(S.Skull, 1))); }
        }
        c.Relief = (p, d) => Abs(d) > .03f ? d : d + .010f * Abs(Cloud(p * 19, 2) - .5f) - .007f * Abs(At(p with { Y = p.Y * .3f } * 52) - .5f) + .003f * (At(p * 90) - .5f);
        f.Add(c.Skin(.0062f * fine), p => c.At(p, .02f).Hold, (p, n) => Paint(At(p * 9), ApeBody.Light(c, p, n, .01f), .3f, Ice, Smooth(.1f, .8f, n.Y)), (p, _) => new Vector2(p.X + p.Z, p.Y) * B.Size);
        foreach (var (at, l, w, hold) in ends)
        {
            float turn = R(0, 6); var lean = V(R(-.05f, .05f) + .05f, 0, R(-.05f, .05f)); f.Sheet(Few(7, fine, 4), Few(9, fine, 3), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); float r = w * Pow(1 - v, .8f) * (1 + .22f * Sin(v * 21 + turn) * (1 - v)) + .0004f; return at + V(cos * r, .010f - l * v, sin * r) + lean * (l * v); }, (_, _) => hold, (_, v) => Paint(.5f, 1, v, Ice, .1f + .5f * (1 - v)), V2(w * 6, l), true);
        }
    }
}
