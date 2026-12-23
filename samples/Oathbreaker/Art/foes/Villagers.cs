using System.Numerics;
using MantisProject;
using static System.MathF;
using static Forms;

/// <summary>
/// The thralls: villagers who gave their blood, in the clothes they had on. One wears a sack tied at the neck with a rope,
/// one a straw hat over a bandaged face, and one the horned mask and the fleece of a midwinter dancer.
/// </summary>
static class Villagers
{
    static readonly (string Name, int Parent, Vector3 At)[] J = Frame.Plain.Joints;
    static Vector3 P(string n) => J.First(x => x.Name == n).At;
    static readonly string[] Trunks = ["hips", "spine", "belly", "chest", "neck", "clavicle.L", "clavicle.R", "arm.L", "arm.R", "thigh.L", "thigh.R"];

    static readonly Func<float, float> Half = Curve((.84f, .150f), (.95f, .162f), (1.04f, .142f), (1.15f, .142f), (1.28f, .156f), (1.38f, .164f), (1.44f, .166f), (1.485f, .150f), (1.515f, .112f), (1.545f, .068f), (1.58f, .056f));
    static readonly Func<float, float> Front = Curve((.84f, .100f), (.95f, .106f), (1.04f, .106f), (1.18f, .112f), (1.34f, .110f), (1.44f, .084f), (1.51f, .056f), (1.58f, .050f));
    static readonly Func<float, float> Back = Curve((.84f, .116f), (.95f, .122f), (1.04f, .094f), (1.18f, .100f), (1.34f, .124f), (1.44f, .116f), (1.51f, .078f), (1.58f, .056f));
    static readonly Func<float, float> Middle = Curve((.84f, -.004f), (1.10f, 0), (1.35f, -.006f), (1.50f, -.014f), (1.58f, -.010f));
    static Vector3 On(float y, float a, float push = 0) { float c = Cos(a); return V((Half(y) + push) * Sin(a), y, Middle(y) + ((c > 0 ? Front(y) : Back(y)) + push) * c); }

    /// <summary>What the clothes hang on. Nobody sees it. Whatever hangs over the breeches hangs on thicker legs.</summary>
    static Clay Core(float puff = 0)
    {
        var c = new Clay(); c.Add(Body.Trunk(.86f, 1.55f, Half, Front, Back, Middle, 2.2f, .035f), 0);
        foreach (string k in (string[])["L", "R"])
        {
            Vector3 hip = P("thigh." + k), kn = P("shin." + k), an = P("foot." + k); c.Add(new Tube([new(hip + V(0, .01f, 0), .088f + puff * .5f), new(hip + V(0, -.20f, .004f), .074f + puff), new(kn, .056f + puff), new(kn + V(0, -.05f, 0), .052f + puff)], 4), .03f);
            c.Add(new Tube([new(kn, .053f), new(kn + V(0, -.13f, -.012f), .055f), new(kn + V(0, -.28f, -.004f), .040f), new(an, .034f)], 4), .02f);
        }
        return c;
    }
    static Clay Limb(float s)
    {
        string k = s > 0 ? "L" : "R"; Vector3 sh = P("arm." + k), el = P("forearm." + k), wr = P("hand." + k); var c = new Clay();
        c.Add(new Tube([new(sh + V(-.034f * s, -.034f, 0), .052f), new(sh + V(-.006f * s, -.056f, 0), .054f), new(sh + V(0, -.12f, 0), .050f), new(el + V(0, .02f, 0), .040f), new(el, .041f)], 4), 0); c.Add(Fore(s), .015f); return c;
    }
    /// <summary>A forearm. What the sleeve hides ends below the elbow, or it would come out behind it when the arm bends.</summary>
    static Tube Fore(float s, bool bare = false) { string k = s > 0 ? "L" : "R"; Vector3 el = P("forearm." + k), wr = P("hand." + k); return new([bare ? new(el + V(0, -.022f, 0), .030f) : new(el + V(0, .035f, 0), .038f), new(el + V(.002f * s, -.055f, .002f), bare ? .038f : .041f), new(el + V(0, -.16f, 0), .031f), new(wr + V(0, .012f, 0), .0235f)], 5); }

    // ------------------------------------------------------------------ hands and feet

    /// <summary>A fist closed around a bar that runs along Z through the grip.</summary>
    static void Fist(Clay c, float s, float bar)
    {
        string k = s > 0 ? "L" : "R"; var wr = P("hand." + k); var g = wr + V(0, -Rig.Palm, 0); float ring = bar + .0088f;
        c.Add(new Slab(g + V((ring + .001f) * s, .036f, -.001f), V(.0125f, .040f, .041f), .0115f, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.22f * s)), .014f); c.Ball(wr + V(.002f * s, -.012f, 0), .0265f, .020f);
        c.Muscle(wr + V(-.006f * s, -.020f, .012f), g + V(-.012f * s, .024f, .036f), .0165f, .014f, ends: .6f); // The ball of the thumb.
        for (int f = 0; f < 4; f++)
        {
            float z = ((float[])[.0315f, .0105f, -.0105f, -.0305f])[f], r = ((float[])[.0098f, .0100f, .0096f, .0086f])[f], lag = f * .05f; Vector3 R(float turn, float more = 0) => g + V((ring + more) * Cos(turn) * s, (ring + more) * Sin(turn), z);
            Vector3 a = R(.12f - lag, .0035f), b = R(-1.35f - lag, .004f), d = R(-2.75f - lag), e = R(-3.75f - lag, -.001f);
            c.Ball(a, r * 1.16f, .008f); c.Cone(a, b, r * 1.02f, r * .98f, .006f); c.Ball(b, r * 1.10f, .004f); c.Cone(b, d, r * .97f, r * .88f, .005f); c.Ball(d, r * .96f, .003f); c.Cone(d, e, r * .88f, r * .76f, .003f);
            c.Line(.0016f, .005f, wr + V(.018f * s, -.004f, z * .5f), a + V(.010f * s, .004f, 0));
        }
        Vector3 t0 = g + V(-.016f * s, .034f, .040f), t1 = g + V(-(ring + .009f) * s, .010f, .046f), t2 = g + V(-(ring + .010f) * s, -.012f, .030f); c.Cone(wr + V(-.004f * s, -.022f, .018f), t0, .0125f, .0115f, .010f); c.Cone(t0, t1, .0115f, .0102f, .006f); c.Ball(t1, .0110f, .003f); c.Cone(t1, t2, .0100f, .0082f, .004f);
    }

    /// <summary>A hand that hangs half open, as if it had forgotten something.</summary>
    static void Open(Clay c, float s)
    {
        string k = s > 0 ? "L" : "R"; var wr = P("hand." + k); c.Ball(wr + V(0, -.010f, 0), .0250f, .018f); c.Add(new Slab(wr + V(.003f * s, -.052f, 0), V(.0125f, .044f, .041f), .0115f), .014f); c.Muscle(wr + V(-.008f * s, -.018f, .012f), wr + V(-.014f * s, -.066f, .036f), .0165f, .014f, ends: .5f);
        for (int f = 0; f < 4; f++)
        {
            float z = ((float[])[.0320f, .0110f, -.0105f, -.0310f])[f], r = ((float[])[.0094f, .0096f, .0092f, .0082f])[f], l = ((float[])[.94f, 1.05f, 1, .80f])[f], bend = .30f + .10f * f; var a = wr + V(.004f * s, -.094f, z); var from = a; c.Ball(a, r * 1.18f, .008f); c.Line(.0016f, .005f, wr + V(.016f * s, -.012f, z * .5f), a + V(.011f * s, .004f, 0));
            foreach (var (part, more, thin) in ((float, float, float)[])[(.042f, .42f, .96f), (.027f, .34f, .88f), (.021f, 0, .74f)]) { var to = from + V(-Sin(bend) * s, -Cos(bend), z * .06f) * (part * l); c.Cone(from, to, r, r * thin, .005f); if (more > 0) c.Ball(to, r * 1.02f, .003f); from = to; bend += more; }
        }
        Vector3 t0 = wr + V(-.014f * s, -.050f, .042f), t1 = t0 + V(-.010f * s, -.030f, .014f), t2 = t1 + V(-.012f * s, -.024f, .002f); c.Cone(wr + V(-.004f * s, -.018f, .016f), t0, .0125f, .0115f, .010f); c.Cone(t0, t1, .0112f, .0100f, .006f); c.Ball(t1, .0106f, .003f); c.Cone(t1, t2, .0096f, .0078f, .004f);
    }

    /// <summary>A shoe folded from one piece of hide, puckered around the toes and pointed.</summary>
    static Clay Shoe(string k)
    {
        float s = k == "L" ? 1 : -1; var a = P("foot." + k); var c = new Clay(); c.Add(new Tube([new(a + V(0, .012f, -.004f), .043f), new(a + V(0, -.030f, 0), .046f), new(a + V(0, -.044f, .050f), .046f), new(a + V(.004f * s, -.056f, .110f), .043f), new(a + V(.004f * s, -.062f, .150f), .033f), new(a + V(.000f, -.056f, .185f), .019f), new(a + V(-.004f * s, -.040f, .212f), .007f)], 5, Vector3.UnitY, .86f), 0);
        c.Add(new Egg(a + V(0, -.052f, -.034f), V(.040f, .036f, .038f)), .02f); c.Add(new Egg(a + V(.003f * s, -.080f, .075f), V(.050f, .014f, .105f)), .010f);
        c.Cut(new Slab(a + V(0, -.140f, .05f), V(.2f, .050f, .4f), .002f), .003f); // The ground.
        foreach (int side in (int[])[-1, 1]) for (int i = 0; i < 6; i++) { float t = i / 5f; c.Line(-.0030f, .0050f, a + V((.018f - .004f * t) * side, -.010f - .012f * t, .085f + .075f * t), a + V(.040f * side * (1 - .35f * t), -.060f, .100f + .080f * t)); }
        c.Line(-.004f, .006f, a + V(-.046f, -.068f, -.03f), a + V(-.046f, -.068f, .10f), a + V(-.028f, -.066f, .165f)); c.Line(-.004f, .006f, a + V(.046f, -.068f, -.03f), a + V(.046f, -.068f, .10f), a + V(.028f, -.066f, .165f));
        return c.Skin(.0020f, p => .0030f * (Cloud(p * 42, 3) - .5f) + .0012f * Sin(p.Z * 260 + 8 * Cloud(p * 30, 2)) * Bell(p.Z - (a.Z + .10f), .03f) * Smooth(a.Y - .06f, a.Y - .02f, p.Y));
    }

    // ------------------------------------------------------------------ the clothes of all three

    sealed class Clothes(Kiln kiln, Mould body)
    {
        public readonly Kiln Kiln = kiln; public readonly Mould Body = body; public int N(int n) => Kiln.Lines(n);
        // How far the smock reaches from the middle, by height and direction.
        readonly float[,] _far = new float[96, 72]; const float Low = .44f, Step = .0115f;
        public void Wear(Func<float, float, Vector3> cloth)
        {
            for (int j = 0; j <= 420; j++) for (int i = 0; i < 480; i++) { var p = cloth(i / 480f, j / 420f); int y = (int)((p.Y - Low) / Step), a = (int)((Atan2(p.X, p.Z) / Tau + 1) % 1 * 72) % 72; if (y is >= 0 and < 96) _far[y, a] = Max(_far[y, a], Sqrt(p.X * p.X + p.Z * p.Z)); }
        }
        /// <summary>The body with its clothes on, for whatever lies over them.</summary>
        public float Dressed(Vector3 p, float thick)
        {
            float d = Body.At(p) - thick, y = (p.Y - Low) / Step - .5f, a = ((Atan2(p.X, p.Z) / Tau + 1) % 1) * 72 - .5f; int j = (int)Floor(y), i = (int)Floor(a); if (j is < 0 or > 94) return d;
            float At(int j, int i) => _far[j, (i + 72) % 72]; float r = Mix(Mix(At(j, i), At(j, i + 1), a - i), Mix(At(j + 1, i), At(j + 1, i + 1), a - i), y - j); return r <= 0 ? d : Min(d, (Sqrt(p.X * p.X + p.Z * p.Z) - r) * .85f - thick * .15f);
        }
    }

    /// <summary>Cloth over the legs moves like the leg under it, or the leg would come through when it bends.</summary>
    static Vector3 Onto(Mould body, Vector3 p)
    {
        if (p.Y > 1.02f) return p; var q = p;
        for (int i = 0; i < 3; i++) { float d = body.At(q); if (d is < .022f or > .17f) break; q -= body.Out(q) * Min(d - .020f, .06f); }
        return Vector3.Lerp(p, q, Smooth(1.02f, .96f, p.Y) * Smooth(.0f, .085f, Abs(p.X)));
    }

    static float Paint(Vector3 p) => .40f - .26f * Smooth(.45f, .75f, Cloud(p * 26, 3));

    static Clothes Dress(string name, float detail, int seed, float hem, bool closed, float bar, string wool)
    {
        var kiln = new Kiln(name, J, Body.Marrow(J, .9f)) { Detail = detail, Spread = .80f }; var wear = new Clothes(kiln, Mould.Of(Core())); int N(int n) => wear.N(n);
        foreach (string k in (string[])["L", "R"])
        {
            float s = k == "L" ? 1 : -1; var lift = kiln.Lifted("arm." + k); Vector3 sh = P("arm." + k), el = P("forearm." + k), wr = P("hand." + k), hip = P("thigh." + k), kn = P("shin." + k), an = P("foot." + k);
            // Forearm and hand.
            var arm = new Clay(); arm.Add(Fore(s, true)); if (k == "R" || closed) Fist(arm, s, bar); else Open(arm, s); arm.Skin(.0012f, p => .0018f * (Cloud(p * 60, 3) - .5f));
            var hung = arm; kiln.Clay("hand" + k, "foes_flesh", new Clay().Add(new Joined(hung, lift), 0), .0030f, 3600, ["forearm." + k, "hand." + k], .03f, care: p => Vector3.Distance(p, Vector3.Transform(wr + V(0, -.08f, 0), lift)) < .10f ? 5 : 1, paint: (p, n) => { Matrix4x4.Invert(lift, out var back); var q = Vector3.Transform(p, back); return Paint(p) - .12f * Smooth(.88f, .82f, q.Y) + .55f * Smooth(.05f, .0f, Abs(q.X - el.X + .02f * s)) * Smooth(1.02f, 1.10f, q.Y) * Smooth(.42f, .60f, Cloud(q * 24, 3)); });
            // The arm was opened again and again, so it is bound.
            var skin = Mould.Of(arm, .0055f, .04f); if (k == "L" || seed % 2 == 0) kiln.Add("bandage" + k, "foes_linen", global::Body.Wound(skin.At, el + V(0, -.02f, 0), Vector3.Lerp(el, wr, .92f), 6.5f, .038f, .0017f, seed + (int)s, .085f, .35f, N(20)).Moved(lift), ["forearm." + k, "hand." + k], .03f, (p, n) => { Matrix4x4.Invert(lift, out var back); var q = Vector3.Transform(p, back); return .15f + .9f * Bell(q.Y - 1.09f, .05f) * Clamp01(.5f - (q.X - el.X) * s * 22); });
            // Sleeve: sewn to the shoulder, gathered above the elbow.
            var limb = Mould.Of(Limb(s), .0065f, .10f); float cuff = k == "L" ? 1.135f : 1.165f;
            // It is closed over the shoulder like a cap, so that no gap opens however the arm turns.
            var cap = sh + V(-.024f * s, -.032f, 0); const float Cap = .22f; var sleeve = new Loom(46, 48, (u, v) =>
            {
                float a = u * Tau, t = Clamp01(v / Cap) * PI / 2, l = Clamp01((v - Cap) / (1 - Cap)), r = v < Cap ? Max(.003f, .058f * Sin(t)) : Mix(.058f, .071f, Smooth(0, .5f, l)) - .010f * Smooth(.6f, 1, l), y = v < Cap ? cap.Y + .050f * Cos(t) : Mix(cap.Y, cuff - .02f, l), x = Mix(cap.X, sh.X, Smooth(0, .4f, l));
                return V(x + r * Sin(a), y, sh.Z + r * 1.04f * Cos(a));
            }, true, (u, v) => v < Cap ? 1 : 1.12f, (u, v) => v < Cap * .9f ? 1 : v < Cap * 1.4f ? .4f : v > .985f ? .35f : 0, .05f, 1.12f) { Room = .006f, Grip = .5f }.Settle(limb, 150);
            var ends = new List<Hide>(); kiln.Add("sleeve" + k, wool, Sheet.Cut(N(40), N(44), sleeve.Shape, .0030f, (u, v) => (1 - v) * .40f - global::Body.Torn(u * .42f, seed + s, .035f, .06f), true, lined: (u, v) => v > .80f, loose: .022f, fray: ends).Moved(lift), ["arm." + k, "forearm." + k], .05f, (p, n) => .2f + .3f * Smooth(.5f, .7f, Cloud(p * 17, 3)));
            if (detail > .5f) kiln.Add("sleeveends" + k, wool + "_hair", Sheet.Join([.. ends]).Moved(lift), ["arm." + k, "forearm." + k, "clavicle." + k], .05f, (p, n) => .2f);
            // Trousers, bloused over the wraps.
            var leg = new Loom(48, 52, (u, v) => { float a = u * Tau, y = 1.00f - .60f * v, r = Mix(.102f, .078f, v) - .024f * Smooth(.88f, .98f, v), x = Mix(.080f, .100f, Smooth(0, .3f, v)) * s + r * Sin(a); return V(s > 0 ? Max(x, .004f) : Min(x, -.004f), y, Mix(-.004f, 0, v) + r * 1.02f * Cos(a)); }, true, (u, v) => 1.0f + .22f * Smooth(.3f, .9f, v), (u, v) => v < .06f ? 1 : v > .97f ? .9f : 0, .05f, 1.07f) { Room = .006f, Grip = .4f }.Settle(wear.Body, 170);
            kiln.Add("leg" + k, "foes_breeches", Sheet.Cut(N(40), N(40), leg.Shape, .0030f, (u, v) => v - .22f, true, lined: (u, v) => false), ["hips", "thigh." + k, "shin." + k], .07f, (p, n) => .1f, p => Onto(wear.Body, p));
            // Wraps up to the knee with cords crossed over them, and a shoe.
            Vector3 low = an + V(0, .010f, 0), high = kn + V(0, -.075f, 0); kiln.Add("wrap" + k, "foes_wraps", global::Body.Wound(wear.Body.At, high, low, 7.4f, .062f, .0024f, seed + 4 + (int)s, .12f, .2f, N(17), over: .0036f), ["shin." + k, "foot." + k], .03f, (p, n) => .1f);
            foreach (int way in (int[])[-1, 1]) kiln.Add($"cord{way}{k}", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, N(46)).Select(i => { float t = i / (float)(N(46) - 1), a = way * t * Tau * 2.4f + .2f; var c = Vector3.Lerp(low + V(0, .01f, 0), high + V(0, .012f, 0), t); return new Vector4(global::Body.Land(wear.Body.At, c, V(Sin(a), 0, Cos(a)), .12f, .0095f), .0030f); })], 5, 1, (u, v) => .15f * Sin(u * Tau * 2 - v * 300)), ["shin." + k, "foot." + k], .03f);
            kiln.Clay("shoe" + k, "foes_leather", Shoe(k), .0042f, 2600, ["foot." + k, "toe." + k, "shin." + k], .03f, paint: (p, n) => .5f - .25f * Smooth(.05f, .0f, p.Y));
        }
        // The smock: over the shoulders, tied at the waist, torn above the knee.
        float[] length = new float[65], height = new float[65]; { float y = 1.538f, l = 0; for (int i = 0; i < 65; i++) { height[i] = y; length[i] = l; float next = Mix(1.538f, hem, (i + 1) / 64f), dx = Half(Max(next, .86f)) - Half(Max(y, .86f)); l += Sqrt((next - y) * (next - y) + dx * dx); y = next; } }
        float High(float v) { float l = v * length[^1]; int i = 0; while (i < 63 && length[i + 1] < l) i++; return Mix(height[i], height[i + 1], Clamp01((l - length[i]) / (length[i + 1] - length[i]))); }
        var over = Mould.Of(Core(.042f)); var smock = new Loom(104, 78, (u, v) => { float y = High(v); var q = On(Max(y, .95f), u * Tau, .014f + .016f * Smooth(1.40f, 1.2f, y) - .014f * Bell(y - Waist, .03f) + .085f * Smooth(1.0f, .55f, y)); q.Y = y; return q; }, true, (u, v) => { float y = High(v); return 1 + .16f * Smooth(1.45f, 1.3f, y) + .10f * Smooth(1.05f, .9f, y); },
            (u, v) => { float y = High(v); return y > 1.50f ? 1 : y > 1.44f ? .3f : Abs(y - Waist) < .012f ? .6f : 0; }, .045f, 1.035f) { Room = .012f, Grip = .30f }.Settle(over, 260);
        wear.Wear(smock.Shape); var hems = new List<Hide>(); kiln.Add("smock", wool, Sheet.Cut(N(100), N(80), smock.Shape, .0032f, (u, v) =>
        {
            float cut = (1 - v) * length[^1] - global::Body.Torn(u * 1.25f, seed, .15f, .075f) - .05f * Cloud(new Vector3(u * 5, seed, 2), 2); float slit = Bell(IEEERemainder(u * Tau, Tau), .02f + .02f * Smooth(.12f, .02f, v)) * Smooth(.17f, .02f, v); return Min(cut, .5f - slit);
        }, true, lined: (u, v) => v > .66f, loose: .034f, fray: hems), Trunks, .07f, (p, n) => .12f + .5f * Smooth(.95f, .6f, p.Y) * Cloud(p * 8, 3) + .75f * Smooth(1.32f, 1.46f, p.Y) * Smooth(.13f, .02f, Abs(p.X - .05f)) * (p.Z > 0 ? 1 : 0) * Cloud(p * V(24, 5, 24), 3), p => Onto(wear.Body, p));
        if (detail > .5f) kiln.Add("hems", wool + "_hair", Sheet.Join([.. hems]), Trunks, .07f, (p, n) => .12f + .5f * Cloud(p * 8, 3), p => Onto(wear.Body, p));
        kiln.Add("belt", "foes_rope", Strigoi.Rope(a => On(Waist, a, .0235f) + V(0, .006f * Sin(a * 2 + seed) - .012f, 0), .0072f, N(84), 2.15f), ["hips", "spine"], .05f);
        var knot = On(Waist, .35f, .032f); for (int i = 0; i < 2; i++) { int e = i; kiln.Add($"beltend{i}", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, 7).Select(j => new Vector4(knot + V(.012f * e + .010f * Sin(j * .9f + e), -.040f * j * (1 - .2f * e), .014f * Sin(j * .5f) + .010f), .0062f))], 6, N(4), (u, v) => .14f * Sin(u * Tau * 3 - v * 70)), ["hips", "thigh.L"], .08f); }
        kiln.Add("beltknot", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, 11).Select(j => { float t = j / 10f * Tau; return new Vector4(knot + V(.014f * Sin(t * 2), .013f * Cos(t) - .006f, .006f + .008f * Sin(t)), .0072f); })], 7, N(3), (u, v) => .14f * Sin(u * Tau * 3 - v * 40)), ["hips"]);
        return wear;
    }
    const float Waist = 1.045f;

    /// <summary>Strips of cloth that hang from the belt over whatever is worn there: rags, or the ribbons of a dancer.</summary>
    static void Rags(Clothes wear, string cloth, int seed, float top, float width, float length, float over, params float[] around)
    {
        var strips = new List<Hide>(); var ends = new List<Hide>(); var kiln = wear.Kiln;
        for (int i = 0; i < around.Length; i++)
        {
            int n = i; float a = around[i], l = length * (.6f + .7f * Hash(i, seed, 1)), w = width * (.75f + .5f * Hash(i, seed, 2)), sway = .10f * (Hash(i, seed, 3) - .5f), turn = 5 * Hash(i, seed, 4);
            var strip = Sheet.Cut(wear.N(5), wear.N(16), (u, v) =>
            {
                float y = top - l * v, b = a + sway * Sin(v * 3 + turn) + (u - .5f) * w / .17f; var o = V(Sin(b), 0, Cos(b)); float lift = over + .004f + .010f * v + .008f * v * Sin(v * 7 + turn) + .006f * Sin((u - .5f) * 5 + v * 4 + turn);
                return Body.Land(p => wear.Dressed(p, 0), V(0, y, Middle(Max(y, .86f))), o, .42f, lift);
            }, .0022f, (u, v) => Min(Min(u, 1 - u) * w + .002f - .30f * w * Pow(Noise(new(v * l * 34, u > .5f ? 1 : 2, seed + n)), 3), (1 - v) * l - Body.Torn(u * w, seed + n, .05f, .03f)), lined: (_, _) => true, loose: .022f, fray: ends);
            strips.Add(strip);
        }
        kiln.Add("rags" + seed, cloth, Sheet.Join([.. strips]), Trunks, .07f, (p, n) => .2f + .4f * Cloud(p * 11, 3), p => Onto(wear.Body, p)); if (kiln.Detail > .5f) kiln.Add("ragends" + seed, cloth + "_hair", Sheet.Join([.. ends]), Trunks, .07f, (p, n) => .2f, p => Onto(wear.Body, p));
    }

    static void Eyes(Kiln kiln, float x, float y, float z, float r = .0095f) { foreach (int s in (int[])[-1, 1]) kiln.Add("eye" + s, "foes_eye", Sheet.Loft(kiln.Lines(18), kiln.Lines(12), (u, v) => { float a = u * Tau, b = v * PI; return V(x * s, y, z) + V(Cos(a) * Sin(b), Sin(a) * Sin(b), -Cos(b)) * r; }, .2f, true, true), ["head"], paint: (p, n) => .5f + .5f * n.Z); }

    /// <summary>A starved head. The mouth stands open, and the lips have dried back from the teeth.</summary>
    static Clay Skull(bool open = false)
    {
        var c = new Clay(); c.Add(new Egg(V(0, 1.765f, .000f), V(.077f, .104f, .096f)), 0).Add(new Egg(V(0, 1.695f, .036f), V(.054f, .060f, .056f)), .03f); c.Cone(V(0, 1.53f, -.012f), V(0, 1.70f, -.004f), .054f, .052f, .03f); c.Add(new Tube([new(0, 1.762f, .090f, .008f), new(0, 1.725f, .110f, .012f)]), .012f);
        foreach (int s in (int[])[-1, 1]) c.Cut(new Egg(V(.031f * s, 1.755f, .098f), V(.019f, .015f, .022f)), .012f); if (!open) return c;
        c.Add(new Egg(V(0, 1.634f, .058f), V(.026f, .018f, .026f)), .016f); // The chin, fallen.
        foreach (int s in (int[])[-1, 1]) { c.Muscle(V(.030f * s, 1.722f, .078f), V(.062f * s, 1.728f, .034f), .012f, .012f, ends: .6f); c.Cut(new Egg(V(.058f * s, 1.688f, .052f), V(.016f, .026f, .020f)), .016f); c.Line(-.0045f, .0055f, V(.017f * s, 1.722f, .096f), V(.036f * s, 1.704f, .084f), V(.044f * s, 1.672f, .070f), V(.034f * s, 1.644f, .070f)); }
        c.Cut(new Egg(Mouth, V(.035f, .0245f, .050f)), .004f);
        for (int row = 0; row < 2; row++) { float side = row == 0 ? 1 : -1; c.Add(new Tube([.. Enumerable.Range(-3, 7).Select(i => { float t = i / 3f, x = .036f * t, y = Mouth.Y + side * .0255f * Sqrt(Clamp01(1 - t * t * .97f)); return new Vector4(x, y, .046f + .046f * Sqrt(Clamp01(1 - x * x / .0036f)), .0028f - .0008f * Abs(t)); })], 4), .006f); }
        for (int i = -5; i <= 5; i++) { float x = i * .0066f, y = .026f * Sqrt(Clamp01(1 - x * x / .0014f)); foreach (int side in (int[])[-1, 1]) c.Line(-.0018f, .0022f, V(x, Mouth.Y + side * (y - .002f), .094f - x * x * 9), V(x * 1.25f, Mouth.Y + side * (y + .013f), .090f - x * x * 11)); }
        return c;
    }
    static readonly Vector3 Mouth = V(0, 1.6775f, .088f);
    /// <summary>The skin of such a head: dead, and dark with old blood around the mouth.</summary>
    static float Fed(Vector3 p) { float near = (new Egg(Mouth, V(.035f, .0245f, .050f)).At(p)); return near < .0005f && p.Z < .086f ? .92f : Mix(.40f - .22f * Smooth(.45f, .75f, Cloud(p * 26, 3)), .98f, Smooth(.030f, .004f, near + .020f * (Cloud(p * 60, 3) - .5f) + .6f * Max(0, p.Y - Mouth.Y))); }

    /// <summary>Long yellow teeth, and gums that have drawn back from them.</summary>
    static void Bite(Kiln kiln, int seed)
    {
        var random = new Random(seed); var parts = new List<Hide>(); int fine = kiln.Detail > .5f ? 7 : 4;
        for (int row = -1; row <= 1; row += 2) for (int i = -5; i <= 5; i++)
        {
            float t = i / 5.6f, a = t * 1.25f; if ((i + seed) % 9 == 4 && row < 0) continue; bool fang = Math.Abs(i) == 2 && row > 0 || Math.Abs(i) == 3 && row < 0; var side = V(Cos(a), 0, -Sin(a)); var root = V(.033f * Sin(a), Mouth.Y + row * (.0250f - .0060f * Abs(Sin(a))), .044f + .046f * Cos(a));
            float length = fang ? (row > 0 ? .0310f : .0200f) : .0150f + .0050f * random.NextSingle(), wide = fang ? .0040f : .0036f; var lean = Vector3.Normalize(V((random.NextSingle() - .5f) * .30f, -row, .10f + (random.NextSingle() - .5f) * .22f)); var deep = Vector3.Cross(side, lean);
            parts.Add(Sheet.Loft(fine, fine - 1, (u, v) => { float r = wide * (fang ? Pow(1 - v, .7f) : Pow(1 - v * .94f, .40f)) * (.80f + .20f * Sin(PI * Math.Min(1, v * 2))); return root - lean * .004f + lean * (length + .004f) * v + deep * (.0030f * v * v * (fang ? 1.5f : .4f)) + side * (r * Cos(u * Tau)) + deep * (r * .8f * Sin(u * Tau)); }, .4f, tipB: true));
        }
        kiln.Add("teeth", "foes_fang", Sheet.Join([.. parts]), ["head"], paint: (p, n) => .5f - .30f * Smooth(.018f, .026f, Abs(p.Y - Mouth.Y)) + .5f * Smooth(.55f, .8f, Cloud(p * 90, 2)));
        // Strings of spit between the rows.
        if (kiln.Detail > .5f) kiln.Add("spit", "foes_spit", Sheet.Join([.. new (float, float)[] {(-.013f, .004f), (.006f, -.003f), (.019f, .002f) }.Select(q => Sheet.Rope([new(q.Item1, Mouth.Y + .015f, .088f - q.Item1 * q.Item1 * 9, .0009f), new(q.Item1 + q.Item2 * .5f, Mouth.Y, .090f - q.Item1 * q.Item1 * 9, .0004f), new(q.Item1 + q.Item2, Mouth.Y - .016f, .087f - q.Item1 * q.Item1 * 9, .0010f)], 4, 4))]), ["head"], paint: (p, n) => .6f);
    }

    /// <summary>The place on a sheet that lies nearest to a point, for holes that must sit where the eyes are.</summary>
    static Vector2 Find(Func<float, float, Vector3> shape, Vector3 at)
    {
        var best = Vector2.Zero; float least = 9; for (int j = 0; j <= 160; j++) for (int i = 0; i < 240; i++) { var p = shape(i / 240f, j / 160f); float d = Vector3.DistanceSquared(p, at); if (d < least) (least, best) = (d, new(i / 240f, j / 160f)); } return best;
    }

    // ------------------------------------------------------------------ the sack and the billhook

    public static void Hook(string folder, float detail, string name)
    {
        var wear = Dress(name, detail, 2, .56f, false, .0155f, "foes_wool"); var kiln = wear.Kiln; int N(int n) => wear.N(n); var skull = Skull(); var head = Mould.Of(skull, .0055f, .16f);
        kiln.Clay("face", "foes_flesh", Skull(true), .0030f, 5200, ["head", "neck"], care: p => Vector3.Distance(p, Mouth) < .055f ? 6 : 1, paint: (p, n) => p.Y > 1.725f ? .14f : Fed(p)); Bite(kiln, 3); Eyes(kiln, .031f, 1.757f, .0865f);
        // The sack: two corners that hang like ears, a rope that gathers it at the neck, and a skirt over the shoulders.
        const float Girth = .74f, Neck = .62f; float Under(Vector3 p) => Min(head.At(p), wear.Dressed(p, .016f));
        Vector3 Start(float u, float v)
        {
            float a = u * Tau, flat = Asin(Clamp(Sin(a))) * 2 / PI, front = Cos(a) > 0 ? 1 : -1, open = Smooth(0, .30f, v), x = Mix(flat * .185f, Sin(a) * .118f, open), z = Mix(front * .004f * Sqrt(Abs(Cos(a))), Cos(a) * .118f, open), y = 1.915f - .355f * v / Neck, tie = Smooth(.40f, Neck, v);
            x = Mix(x, Sin(a) * .064f, tie); z = Mix(z, Cos(a) * .064f, tie) + .004f; if (v > Neck) { float t = (v - Neck) / (1 - Neck); x = Sin(a) * Mix(.064f, .200f, Pow(t, .8f)); z = Cos(a) * Mix(.064f, .165f, Pow(t, .8f)) - .006f * t; y = 1.560f - .075f * t; }
            var p = V(x, y, z); if (v < Neck * .8f && head.At(p) < .008f) p = Body.Land(head.At, V(0, 1.765f, 0), Vector3.Normalize(p - V(0, 1.765f, 0)), .30f, .008f); return p; static float Clamp(float s) => Math.Clamp(s, -1, 1);
        }
        float Around(float v) { float sum = 0; for (int i = 0; i < 32; i++) sum += Vector3.Distance(Start(i / 32f, v), Start((i + 1) / 32f, v)); return sum; }
        var wide = Enumerable.Range(0, 81).Select(j => (j / 80f < Neck ? Girth : Girth + .42f * (j / 80f - Neck) / (1 - Neck)) / Around(j / 80f)).ToArray();
        var sack = new Loom(92, 80, Start, true, (u, v) => wide[(int)Round(v * 80)], (u, v) => Abs(v - Neck) < .014f ? .95f : 0, .07f, .80f) { Room = .0055f, Grip = .35f }.Sewn().Settle(new Mould(Under, V(-.42f, 1.15f, -.34f), V(.42f, 2.05f, .36f), .0062f), 260);
        var loose = sack.Shape; Vector3 shape(float u, float v) { var p = loose(u, v); if (v >= .10f) return p; Vector3 a = loose(u, 0), b = loose((1.5f - u) % 1, 0); return p + ((a + b) / 2 - a) * Smooth(.10f, 0, v); } // The two halves meet in the seam.
        Vector2 eyeL = Find(shape, V(.031f, 1.757f, .112f)), eyeR = Find(shape, V(-.030f, 1.752f, .112f)), mouth = Find(shape, V(0, 1.672f, .112f));
        float Hole(float u, float v, Vector2 at, float w, float h, int seed) { float x = IEEERemainder(u - at.X, 1) * Girth / w, y = (v - at.Y) * .56f / h, a = Atan2(y, x); return (Sqrt(x * x + y * y) - 1 - .5f * (Noise(new(Cos(a) * 2.2f, Sin(a) * 2.2f, seed)) - .5f) - .25f * Noise(new(a * 5, seed, 1))) * w; }
        kiln.Add("sack", "foes_sack", Sheet.Cut(N(108), N(92), shape, .0024f, (u, v) => Min(Min(Hole(u, v, eyeL, .0165f, .0135f, 3), Min(Hole(u, v, eyeR, .0145f, .0150f, 5), Hole(u, v, mouth, .038f, .031f, 8))), (1 - v) * .30f - Body.Torn(u, 6, .11f, .09f)), true, lined: (u, v) => v > .74f), ["head", "neck", "chest", "clavicle.L", "clavicle.R"], .05f, (p, n) =>
        {
            float bite = Smooth(.075f, .01f, Vector3.Distance(p, V(.055f, 1.575f, .040f))), run = Smooth(.045f, .01f, Abs(p.X - .055f - .010f * Sin(p.Y * 30))) * Smooth(1.60f, 1.52f, p.Y) * (p.Z > 0 ? 1 : 0), lips = Smooth(.075f, .030f, (p - V(0, 1.668f, .115f)).Length()) * .85f + .7f * Smooth(.030f, .010f, Abs(p.X + .008f * Sin(p.Y * 40))) * Smooth(1.55f, 1.64f, p.Y) * Smooth(1.70f, 1.66f, p.Y) * (p.Z > 0 ? 1 : 0); return .12f + Max(bite * 1.1f, Max(run * .8f, lips)) * (.6f + .6f * Cloud(p * 26, 3));
        });
        // The mouth was sewn shut from outside.
        foreach (int i in (int[])[0, 1, 4, 5]) { int n = i; float x = (n - 2.5f) * .0142f; Vector3 At(float dv, float dx) { var q = shape(mouth.X + (x + dx) / Girth, mouth.Y + dv / .56f); return q + V(0, 0, .0040f); } kiln.Add($"stitch{n}", "foes_rope", Sheet.Rope([new(At(-.040f - .003f * Sin(n * 5), -.004f) - V(0, 0, .005f), .0013f), new(At(-.035f, -.003f), .0014f), new(At(.001f, .002f * Sin(n * 4)) + V(0, 0, .002f), .0012f), new(At(.034f, .003f), .0014f), new(At(.039f + .003f * Sin(n * 3), .005f) - V(0, 0, .005f), .0013f)], 5, N(4)), ["head"], paint: (p, m) => .8f); }
        // The seam along the top.
        kiln.Add("seam", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, N(60)).Select(i => { float t = i / (float)(N(60) - 1); var p = shape(Mix(.25f, -.25f, t), .004f); return new Vector4(p + V(0, .001f + .0022f * Sin(i * 1.7f), .0022f * Cos(i * 1.7f)), .0026f); })], 5, 1), ["head"]);
        Vector3 Tie(float a) => V(.0765f * Sin(a), 1.562f + .004f * Sin(a * 2), .002f + .0765f * Cos(a)); kiln.Add("noose", "foes_rope", Strigoi.Rope(Tie, .0082f, N(64), 2.4f), ["neck", "head", "chest"], .04f);
        var end = Tie(-.45f); kiln.Add("nooseend", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, 10).Select(j => { float t = j / 9f, y = end.Y - .34f * t; float z = Body.Land(p => wear.Dressed(p, .030f), V(end.X - .02f * Sin(t * 5), y, 0), Vector3.UnitZ, .3f, .012f).Z; return new Vector4(end.X - .02f * Sin(t * 5), y, Max(z, end.Z - .1f * t), .0080f); })], 7, N(5), (u, v) => .15f * Sin(u * Tau * 3 - v * 90)), ["neck", "chest", "belly"], .06f);
        kiln.Add("nooseknot", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, 34).Select(j => { float a = j * .62f; return new Vector4(end + V(.0125f * Sin(a), .004f - .0022f * j, .006f + .0125f * Cos(a)), .0062f); })], 6, 2, (u, v) => .14f * Sin(u * Tau * 3 - v * 160)), ["neck", "chest"], .05f);
        // A butcher's apron, stiff with what dried on it.
        var apron = new Loom(44, 56, (u, v) => { float y = Mix(1.33f, .60f, v), w = Mix(.105f, .235f, Smooth(.02f, .42f, v)), x = (u - .5f) * 2 * w, a = Asin(Math.Clamp(x / (Half(Max(y, .95f)) + .05f), -1, 1)); var q = On(Max(y, .95f), a, .045f + .05f * Smooth(1, .6f, y)); return V(q.X, y, q.Z); }, hold: (u, v) => v < .03f && (u < .12f || u > .88f) ? 1 : Abs(Mix(1.33f, .60f, v) - Waist) < .012f && (u < .06f || u > .94f) ? 1 : 0, wide: (u, v) => 1.02f, bend: .30f) { Room = .006f, Grip = .4f }.Settle(new Mould(p => wear.Dressed(p, .014f), V(-.4f, .4f, -.3f), V(.4f, 1.6f, .45f), .0075f), 220);
        kiln.Add("apron", "foes_leather", Sheet.Cut(N(40), N(48), apron.Shape, .0044f, (u, v) => { float side = Min(u, 1 - u) * .40f, top = v * .73f, low = (1 - v) * .73f; return Min(Min(side, top), low - Body.Torn(u * .45f, 9, .05f, .10f) - .05f * Pow(Abs(u - .5f) * 2, 3)); }), ["hips", "spine", "belly", "chest", "thigh.L", "thigh.R"], .07f, (p, n) => .5f + .5f * Smooth(.48f, .66f, Cloud(p * V(9, 5, 9) + V(3, 1, 0), 4)) * Smooth(1.28f, 1.05f, p.Y), p => Onto(wear.Body, p));
        foreach (int s in (int[])[-1, 1]) { int side = s; kiln.Add("strap" + s, "foes_leather", Strap([.. Enumerable.Range(0, 9).Select(i => { float t = i / 8f, a = Mix(.55f, 2.7f, t) * side; float y = 1.325f + .20f * Sin(PI * Min(1, t * 1.02f)); return On(Min(y, 1.49f), a, .032f) with { Y = y + .010f }; })], .020f, .003f, N(4)), ["chest", "clavicle.L", "clavicle.R", "neck"], .07f, (p, n) => .5f); }
        Rags(wear, "foes_sack", 5, Waist + .012f, .050f, .30f, .012f, 1.25f, 1.9f, 2.6f, 3.3f, 4.2f, 5.0f);
        // Billhook: the grip at the origin of the fist, the edge toward -Y.
        var g = P("sword"); kiln.Add("haft", "foes_wood", Sheet.Loft(14, N(26), (u, v) => { float a = u * Tau, z = Mix(-.135f, .165f, v), r = .0150f + .0030f * Bell(z + .125f, .02f) + .0014f * Cos(z * 26) + .0007f * Sin(a * 3 + z * 40); return g + V(r * .84f * Cos(a), r * 1.15f * Sin(a), z); }, .5f), ["sword"], paint: (p, n) => .5f - .25f * Smooth(.4f, .7f, Cloud(p * 30, 3)));
        kiln.Add("ferrule", "foes_iron", Sheet.Loft(16, N(6), (u, v) => { float a = u * Tau, z = Mix(.128f, .176f, v), r = .0180f + .0012f * Sin(PI * v); return g + V(r * .86f * Cos(a), r * 1.12f * Sin(a), z); }, .5f), ["sword"]);
        kiln.Add("bill", "foes_iron", Blade(N(54), v => { float t = v * .50f; return t < .30f ? (V(0, -.012f * Smooth(0, .1f, t), .160f + t), V(0, 0, 1)) : Bent(V(0, -.012f, .460f), t - .30f, .098f); }, v => Mix(.0125f, .037f, Smooth(.0f, .16f, v)) + .008f * Bell(v - .50f, .16f) - .010f * Smooth(.55f, .80f, v), v => .0042f * (1 - .5f * v), g), ["sword"], paint: (p, n) => .5f + .5f * Smooth(.50f, .68f, Cloud(p * 17 + V(2, 0, 0), 4)) * Smooth(.010f, -.030f, p.Y - g.Y));
        // The spur on its back, for pulling down branches.
        kiln.Add("spur", "foes_iron", Blade(N(14), v => { var (at, along) = Bent(V(0, .030f, .395f), v * .085f, -.075f); return (at, along); }, v => .0125f, v => .0036f * (1 - .4f * v), g), ["sword"]); kiln.Fire(folder);

        static (Vector3 At, Vector3 Along) Bent(Vector3 from, float l, float radius) { float a = l / radius; return (from + V(0, -radius * (1 - Cos(a)), radius * Sin(a)), V(0, -Sin(a), Cos(a))); }
    }

    /// <summary>A blade along a line in the YZ plane: a flat back, and an edge on the side that -Y turns to.</summary>
    static Hide Blade(int along, Func<float, (Vector3 At, Vector3 Along)> line, Func<float, float> half, Func<float, float> thick, Vector3 origin) => Sheet.Loft(16, along, (u, v) =>
    {
        var (at, dir) = line(v); var across = Vector3.Cross(dir, Vector3.UnitX); if (across.Y < 0 && dir.Z > .99f) across = -across; float point = Sqrt(Clamp01((1 - v) / .22f)) * (1 - .0f * v), w = half(v) * point, t = thick(v) * Mix(.35f, 1, point), a = u * Tau; float y = -Cos(a), edge = Pow(Clamp01((y + 1) / .55f), .8f); float chip = .0016f * Smooth(.62f, .75f, Noise(new(v * 60, 3, 1))) * Smooth(-.6f, -1, y);
        return origin + at + Up(dir) * (y * w + chip) + Vector3.UnitX * (Sign(Sin(a)) * t * edge * Pow(Abs(Sin(a)), .22f));
    }, .82f, tipB: true);
    // The side of a line in the YZ plane that looks away from the edge.
    static Vector3 Up(Vector3 along) => V(0, along.Z, -along.Y);

    static Hide Strap(Vector3[] line, float wide, float thick, int smooth, float roll = 0)
    {
        var p = Tube.Spline([.. line.Select(q => new Vector4(q, 0))], Math.Max(2, smooth)).Select(q => q.AsVector3()).ToArray(); int n = p.Length; var center = p.Aggregate((a, b) => a + b) / n;
        return Sheet.Cut(4, n - 1, (u, v) => { float x = v * (n - 1); int i = Math.Min((int)x, n - 2); var at = Vector3.Lerp(p[i], p[i + 1], x - i); var along = Vector3.Normalize(p[Math.Min(n - 1, i + 1)] - p[Math.Max(0, i)]); var o = at - center with { Y = Mix(center.Y, at.Y, .6f) }; o = Vector3.Normalize(o - along * Vector3.Dot(o, along)); return at + Vector3.Cross(along, o) * ((u - .5f) * wide); }, thick);
    }

    // ------------------------------------------------------------------ the straw hat and the pitchfork

    public static void Fork(string folder, float detail, string name)
    {
        var wear = Dress(name, detail, 7, .50f, true, .0165f, "foes_coat"); var kiln = wear.Kiln; int N(int n) => wear.N(n); var skull = Skull(); var head = Mould.Of(skull, .0055f, .16f);
        kiln.Clay("face", "foes_flesh", Skull(true), .0030f, 5200, ["head", "neck"], care: p => Vector3.Distance(p, Mouth) < .055f ? 6 : 1, paint: (p, n) => p.Y > 1.725f ? .20f : Fed(p)); Bite(kiln, 8); Eyes(kiln, .031f, 1.757f, .0865f);
        // A face that somebody bandaged and nobody changed. A gap is left for the eyes.
        bool Gap(Vector3 p) => p.Z > .02f && (Abs(p.Y - 1.758f - .12f * p.X) < .0105f * Sqrt(Clamp01(1 - p.X * p.X / .0049f)) || new Vector2(p.X / .049f, (p.Y - 1.672f + .10f * p.X) / .034f).LengthSquared() < 1); foreach (var (a, b, turns, seed) in ((Vector3, Vector3, float, int)[])[(V(0, 1.600f, -.002f), V(0, 1.735f, .010f), 6.5f, 21), (V(.004f, 1.786f, 0), V(-.004f, 1.850f, 0), 4.5f, 23), (V(.004f, 1.660f, .012f), V(0, 1.800f, -.020f), 2.2f, 27)])
        {
            var hide = Body.Wound(head.At, a, b, turns, .036f, .0017f, seed, .17f, .3f, N(38)); hide = new Hide { At = hide.At, Normal = hide.Normal, Uv = hide.Uv, Index = [.. hide.Index.Chunk(3).Where(t => !t.Any(i => Gap(hide.At[i]))).SelectMany(t => t)] }; kiln.Add("bandage" + seed, "foes_linen", hide, ["head", "neck"], .03f, (p, n) => .15f + .95f * Smooth(.055f, .012f, Vector3.Distance(p, V(.012f, 1.690f, .095f))) + .7f * Smooth(.05f, .01f, Vector3.Distance(p, V(-.050f, 1.590f, .035f))));
        }
        // A scarf thrown around neck and shoulders.
        var arms = new Clay().Add(new Joined(Limb(1), kiln.Lifted("arm.L"))).Add(new Joined(Limb(-1), kiln.Lifted("arm.R"))); float Over(Vector3 p) => Min(Min(head.At(p) - .004f, wear.Dressed(p, .010f)), p.Y > 1.2f ? arms.At(p) - .016f : 1); var threads = new List<Hide>(); var scarf = new Loom(96, 46, (u, v) => { float a = u * Tau, y = Mix(1.612f - .026f * Cos(a), 1.448f, v), r = Mix(.092f, .215f, Pow(v, .9f)); return V(Sin(a) * r * 1.05f, y, Cos(a) * r * (Cos(a) > 0 ? .82f : .80f) - .012f + .030f * (1 - v)); }, true, (u, v) => 1.22f, (u, v) => v < .05f ? .25f : 0, .05f, 1.25f) { Room = .0065f, Grip = .55f }.Settle(new Mould(Over, V(-.42f, 1.1f, -.34f), V(.42f, 2.0f, .36f), .0065f), 240);
        kiln.Add("scarf", "foes_shawl", Sheet.Cut(N(100), N(46), scarf.Shape, .0036f, (u, v) => (1 - v) * .30f - Body.Torn(u * 1.3f, 12, .13f, .10f), true, lined: (u, v) => v > .55f, loose: .038f, fray: threads), ["neck", "chest", "clavicle.L", "clavicle.R", "arm.L", "arm.R"], .07f, (p, n) => .15f + .5f * Smooth(.06f, .01f, Vector3.Distance(p, V(-.06f, 1.56f, .05f))));
        if (detail > .5f) kiln.Add("scarfends", "foes_shawl_hair", Sheet.Join([.. threads]), ["neck", "chest", "clavicle.L", "clavicle.R", "arm.L", "arm.R"], .07f, (p, n) => .15f);
        // The hat: braided straw, pressed out of shape, with a bite out of the brim.
        Vector3 Hat(float u, float v)
        {
            float a = u * Tau + PI, r, y; if (v < .40f) { float t = v / .40f; r = .092f * Pow(Sin(t * PI / 2), .75f); y = 1.905f - .045f * Pow(t, 3); } else if (v < .55f) { float t = (v - .40f) / .15f; r = .092f + .004f * t; y = 1.860f - .062f * t; } else { float t = (v - .55f) / .45f; r = .096f + .165f * t; y = 1.798f - .010f * t - .055f * t * t; }
            float brim = Smooth(.5f, 1, v), droop = brim * (.030f * Cos(a) + .026f * Sin(a * 2 + 1) + .012f * Sin(a * 5 + 2)); float braid = .0016f * Abs(Sin(v * 60)); y -= droop + brim * .022f * Cos(a); var q = V(r * 1.0f * Sin(a), y + braid, r * 1.10f * Cos(a) + .006f); q.Y += .018f * (v < .5f ? Bell(q.X - .02f, .05f) * -1 : 0) * Smooth(.4f, .1f, v);
            return Vector3.Transform(q - V(0, 1.80f, 0), Quaternion.CreateFromYawPitchRoll(0, -.06f, .05f)) + V(0, 1.806f, 0);
        }
        kiln.Add("hat", "foes_straw", Sheet.Cut(N(72), N(54), Hat, .0050f, (u, v) => (1 - v) * .5f - .030f * Pow(Noise(V(Sin(u * Tau) * 7, Cos(u * Tau) * 7, 1)), 2) - .10f * Pow(Noise(V(Sin(u * Tau) * 2, Cos(u * Tau) * 2, 4)), 3) - .13f * Bell(IEEERemainder(u - .74f, 1), .035f) - .09f * Bell(IEEERemainder(u - .13f, 1), .05f), true, lined: (u, v) => v > .5f), ["head"], paint: (p, n) => .1f);
        var random = new Random(6); var straws = new List<Hide>(); for (int i = 0; i < 170; i++) { float u = random.NextSingle(), v = .86f + .10f * random.NextSingle(); var p = Hat(u, v) + V(0, .002f, 0); var o = Vector3.Normalize(p - Hat(u, v - .1f)); var tip = p + o * (.030f + .060f * random.NextSingle()) + V(random.NextSingle() - .5f, -random.NextSingle(), random.NextSingle() - .5f) * .022f; var side = Vector3.Normalize(Vector3.Cross(o, Vector3.UnitY)) * .0010f; if (detail < .5f && i % 5 > 0) continue; straws.Add(Sheet.Loft(3, 2, (a, b) => Vector3.Lerp(p - o * .01f, tip, b) + V(0, -.008f * b * b, 0) + side * (Cos(a * Tau) * (1 - .6f * b)) + V(0, .0014f * Sin(a * Tau), 0), .2f, tipB: true)); }
        kiln.Add("straws", "foes_straw", Sheet.Join([.. straws]), ["head"]); kiln.Add("hatband", "foes_rope", Strigoi.Rope(a => Vector3.Lerp(Hat((a / Tau + .5f) % 1, .52f), Hat((a / Tau + .5f) % 1, .48f), .5f) + V(Sin(a), 0, Cos(a)) * .005f, .0036f, N(48), 2.1f), ["head"]);
        Rags(wear, "foes_shawl", 9, Waist + .012f, .045f, .34f, .012f, -.55f, .75f, 1.5f, 2.5f, 3.6f, 4.5f); Rags(wear, "foes_wraps", 3, Waist + .010f, .040f, .26f, .009f, -.1f, 1.1f, 2.0f, 3.0f, 4.1f, 5.1f);
        // The fork: a pole of ash and three tines from the smith.
        var g = P("sword"); kiln.Add("pole", "foes_wood", Sheet.Loft(12, N(70), (u, v) => { float a = u * Tau, z = Mix(-.46f, .90f, v), r = .0162f - .0016f * v + .0012f * Sin(z * 21) + .0022f * Bell(z - .21f, .02f) + .0018f * Bell(z + .27f, .016f); return g + V(r * Cos(a) + .0040f * Sin(z * 5), r * Sin(a) + .0030f * Sin(z * 7 + 1), z); }, .5f), ["sword"], paint: (p, n) => .5f - .30f * Smooth(.4f, .7f, Cloud(p * 24, 3)));
        kiln.Add("socket", "foes_iron", Sheet.Loft(16, N(12), (u, v) => { float a = u * Tau, r = Mix(.0185f, .0135f, v) + .0016f * Bell(v, .08f); return g + V(r * Cos(a), r * Sin(a), Mix(.815f, .940f, v)); }, .5f), ["sword"]);
        foreach (int t in (int[])[-1, 0, 1])
        {
            int side = t; Vector4[] path = side == 0 ? [new(0, 0, .925f, .0095f), new(0, .006f, 1.00f, .0088f), new(0, .004f, 1.12f, .0072f), new(0, -.012f, 1.235f, .0012f)] : [new(0, 0, .930f, .0095f), new(.040f * side, .002f, .938f, .0092f), new(.074f * side, .005f, .960f, .0088f), new(.086f * side, .007f, 1.02f, .0082f), new(.080f * side, .004f, 1.13f, .0068f), new(.076f * side, -.012f, 1.245f, .0012f)];
            kiln.Add("tine" + t, "foes_iron", Sheet.Rope([.. path.Select(q => q + new Vector4(g, 0))], 9, N(8), flat: .82f), ["sword"], paint: (p, n) => .5f + .5f * Smooth(1.10f, 1.18f, p.Z - g.Z) * Smooth(.42f, .60f, Cloud(p * 40, 3)));
        }
        kiln.Fire(folder);
    }

    // ------------------------------------------------------------------ the horned mask and the torch

    public static void Torch(string folder, float detail, string name)
    {
        var wear = Dress(name, detail, 4, .60f, false, .0170f, "foes_hemp"); var kiln = wear.Kiln; int N(int n) => wear.N(n); var random = new Random(11); float R() => random.NextSingle(); int step = detail < .5f ? 4 : 1; float thick = detail < .5f ? 1.9f : 1;
        // The mask: lime wood, cut with an adze, painted once a year.
        var mask = new Clay(); mask.Add(new Egg(V(0, 1.745f, .036f), V(.100f, .150f, .094f)), 0).Cut(new Egg(V(0, 1.745f, .020f), V(.088f, .138f, .086f)), .004f).Cut(new Slab(V(0, 1.745f, -.080f), V(.2f, .3f, .100f), .004f), .004f);
        mask.Add(new Tube([new(-.082f, 1.782f, .072f, .012f), new(-.045f, 1.808f, .112f, .017f), new(0, 1.792f, .130f, .013f), new(.045f, 1.808f, .112f, .017f), new(.082f, 1.782f, .072f, .012f)], 5), .010f);
        mask.Add(new Tube([new(0, 1.800f, .124f, .011f), new(0, 1.755f, .146f, .014f), new(0, 1.715f, .168f, .018f), new(0, 1.703f, .150f, .013f)], 5), .010f); foreach (int s in (int[])[-1, 1])
        {
            mask.Ball(V(.017f * s, 1.710f, .146f), .0115f, .008f); mask.Add(new Egg(V(.056f * s, 1.722f, .104f), V(.027f, .023f, .022f)), .012f); mask.Cut(new Egg(V(.038f * s, 1.766f, .126f), V(.021f, .0085f, .050f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .30f * s)), .003f);
            mask.Line(-.0035f, .0050f, V(.022f * s, 1.700f, .150f), V(.046f * s, 1.680f, .118f), V(.056f * s, 1.650f, .096f)); for (int i = 0; i < 3; i++) mask.Line(-.0025f, .0040f, V((.018f + .02f * i) * s, 1.838f - .006f * i, .120f - .006f * i), V((.020f + .026f * i) * s, 1.858f - .010f * i, .104f - .010f * i));
        }
        mask.Add(new Tube([new(-.050f, 1.672f, .098f, .008f), new(-.030f, 1.660f, .120f, .010f), new(0, 1.656f, .130f, .011f), new(.030f, 1.660f, .120f, .010f), new(.050f, 1.672f, .098f, .008f)], 5), .006f); mask.Add(new Tube([new(-.046f, 1.640f, .096f, .007f), new(0, 1.618f, .120f, .011f), new(.046f, 1.640f, .096f, .007f)], 6), .006f); mask.Cut(new Egg(V(0, 1.641f, .122f), V(.042f, .0135f, .034f)), .004f);
        mask.Add(new Egg(V(0, 1.603f, .096f), V(.030f, .026f, .026f)), .014f); mask.Skin(.0026f, p => { var q = p * 62; var c = V(Floor(q.X + .5f * Sin(q.Y * .7f)), Floor(q.Y * .55f + .3f * Sin(q.X)), Floor(q.Z)); float cut = Hash((int)c.X, (int)c.Y, 1) - .5f; return .0022f * cut * .6f + .0018f * (Cloud(p * V(30, 90, 30), 2) - .5f); });
        float Mouth(Vector3 p) => new Egg(V(0, 1.641f, .112f), V(.056f, .030f, .050f)).At(p);
        kiln.Clay("mask", "foes_mask", mask, .0029f, 9000, ["head"], care: p => p.Z > .07f ? 3 : 1, paint: (p, n) => { float worn = Smooth(.30f, .55f, Cloud(p * 34, 4)), red = Smooth(.006f, -.004f, Mouth(p)) + .9f * Smooth(.0075f, .0045f, Abs(Abs(p.X) - .040f - .10f * (1.75f - p.Y))) * Smooth(1.690f, 1.700f, p.Y) * Smooth(1.762f, 1.752f, p.Y), black = 0; for (int s = -1; s <= 1; s += 2) black = Max(black, Smooth(.012f, .004f, new Egg(V(.038f * s, 1.766f, .116f), V(.026f, .014f, .050f)).At(p))); black = Max(black, p.Z < .06f ? .6f : 0); black = Max(black, Smooth(1.800f, 1.808f, p.Y) * Smooth(1.834f, 1.822f, p.Y) * (p.Z > .08f ? 1 : 0)); return Clamp01(.5f + .5f * red * worn - .5f * black * (.55f + .45f * worn)); });
        for (int i = -4; i <= 4; i++) for (int row = 0; row < 2; row++) { if (row == 1 && i is 2 or -4 || row == 0 && i == -1) continue; int n = i, up = row; float a = n * .19f; var root = V(.047f * Sin(a * 1.9f), up == 0 ? 1.652f : 1.629f, .080f + .040f * Cos(a * 1.9f)); var side = V(Cos(a * 1.9f), 0, -Sin(a * 1.9f)); float l = (up == 0 ? -.015f : .013f) * (.8f + .4f * Hash(n + 9, up, 2)); kiln.Add($"peg{n}{up}", "foes_bone", Sheet.Loft(6, 3, (u, v) => { float b = u * Tau, r = .0042f * (1 - .35f * v); return root + V(0, l * v - .2f * l, 0) + side * (r * Cos(b)) + Vector3.Cross(side, Vector3.UnitY) * (r * .7f * Sin(b)); }, .5f), ["head"], paint: (p, m) => .3f); }
        Eyes(kiln, .037f, 1.765f, .082f, .0105f);
        // Horns of a ram that was killed for this.
        foreach (int s in (int[])[-1, 1])
        {
            int side = s; Vector4[] path = [.. ((ValueTuple<float, float, float, float>[])[(.040f, 1.845f, .048f, .0235f), (.054f, 1.905f, .050f, .0215f), (.076f, 1.975f, .030f, .0190f), (.108f, 2.040f, -.015f, .0155f), (.140f, 2.078f, -.075f, .0110f), (.168f, 2.078f, -.135f, .0065f), (.186f, 2.058f, -.170f, .0018f)]).Select(q => new Vector4(q.Item1 * side, q.Item2 + .012f * (side > 0 ? 1 : 0) * (q.Item2 - 1.84f) * 8, q.Item3, q.Item4))];
            kiln.Add("horn" + s, "foes_horn", Sheet.Rope(path, N(14), N(12), (u, v) => .10f * Pow(Abs(Sin(v * 52 * (1 + .5f * v))), .5f) * (1 - v) + .08f * Cos(u * Tau * 2), 1), ["head"], paint: (p, m) => .4f);
        }
        // Locks of fleece: over the head behind the mask, for a beard, and all over the vest.
        float Head(Vector3 p) => Min(new Egg(V(0, 1.765f, -.002f), V(.092f, .118f, .100f)).At(p), new Tube([new(0, 1.55f, -.01f, .070f), new(0, 1.70f, -.01f, .078f)]).At(p)); var locks = new List<Hide>();
        kiln.Clay("cap", "foes_fleece", new Clay().Add(new Free(V(0, 1.70f, 0), .3f, Head), 0).Cut(new Slab(V(0, 1.74f, .150f), V(.3f, .13f, .100f), .01f), .01f), .008f, 900, ["head", "neck"]);
        // A lock of wool: a strip of fibres that falls, swings out and curls.
        void Tuft(Vector3 at, Vector3 outward, float length, float r, List<Hide> into)
        {
            float turn = R() * Tau, curl = .4f + .9f * R(), wide = r * (1.5f + 1.0f * R()) * thick; int rows = detail < .5f ? 3 : 5; var side = Vector3.Normalize(Vector3.Cross(outward, Abs(outward.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); var fall = V(0, -1, 0) + side * ((R() - .5f) * .9f);
            fall = Vector3.Normalize(fall - outward * Vector3.Dot(fall, outward) + outward * (.15f + .35f * R())); var across = Vector3.Normalize(side + outward * ((R() - .5f) * .8f)); var pairs = new Vector3[rows * 2]; var normals = new Vector3[rows * 2];
            for (int j = 0; j < rows; j++)
            {
                float v = j / (rows - 1f), c = turn + v * 4.2f, w = wide * (1 - .35f * v); var p = at - outward * .003f + fall * (length * v) + outward * (.014f * Sin(PI * v) * length / .06f) + (across * Cos(c) + outward * (.6f * Sin(c))) * (curl * r * v);
                for (int k = 0; k < 2; k++) { pairs[j * 2 + k] = p + across * (w * (k - .5f)); normals[j * 2 + k] = Vector3.Normalize(outward + across * ((k - .5f) * .9f) + V(0, .25f * (1 - v), 0)); }
            }
            into.Add(Sheet.Card(pairs, normals, R() * 9, wide));
        }
        for (int i = 0; i < 230; i++) { float y = 1 - 1.55f * (i + .5f) / 230, a = i * 2.39996f; var o = V(Sqrt(1 - y * y) * Sin(a), y, Sqrt(1 - y * y) * Cos(a)); if (o.Z > .30f && o.Y < .93f) continue; var c = V(0, 1.765f, -.002f); var p = Body.Land(Head, c, Vector3.Normalize(o * V(1, 1.15f, 1)), .3f, .001f); if (i % step == 0) Tuft(p, Vector3.Normalize(p - c), .060f + .075f * R() * Smooth(.4f, -.5f, y) + .02f, .0095f, locks); }
        for (int i = 0; i < 70; i++) { float a = Mix(-1.25f, 1.25f, R()), y = 1.655f - .075f * Cos(a) + .03f * R(); var o = V(Sin(a), -.15f, Cos(a) * .9f); if (i % step == 0) Tuft(V(.080f * Sin(a), y, .015f + .066f * Cos(a)), Vector3.Normalize(o), .085f + .075f * R() * Cos(a), .0100f, locks); }
        kiln.Add("mane", "foes_fleece_hair", Sheet.Join([.. locks]), ["head", "neck", "chest"], .05f, (p, n) => .15f);
        // The vest, open in front, the wool turned outward.
        float hemline = 1.02f; Vector3 Vest(float u, float v) { float a = Mix(.24f, Tau - .24f, u), y = Mix(1.525f, hemline, v); var q = On(y, a, .034f + .020f * Smooth(1.15f, 1.0f, y)); return q; }
        float Arm(Vector3 p) => Vector3.Distance(p with { X = Abs(p.X) }, V(.175f, 1.40f, -.010f)) - .058f;
        kiln.Add("vest", "foes_fleece", Sheet.Cut(N(56), N(36), Vest, .006f, (u, v) => Min(Arm(Vest(u, v)), .5f), lined: (u, v) => false), Trunks, .085f, (p, n) => .15f); var coat = new List<Hide>(); int rows = 24;
        for (int j = 0; j < rows; j++) for (int i = 0; i < 44; i++) { float v = (j + R() * .9f) / rows, u = (i + R()) / 44; if (j == 0) v = .02f * R(); var p = Vest(u, v); if (Arm(p) < .004f || (i + j) % (step == 1 ? 1 : 3) > 0) continue; var o = Vector3.Normalize(Vector3.Cross(Vest(u + .004f, v) - p, Vest(u, v + .004f) - p)); if (o.X * p.X + o.Z * p.Z + o.Y * .05f < 0) o = -o; Tuft(p, o, .055f + .045f * R(), .0085f, coat); }
        kiln.Add("coat", "foes_fleece_hair", Sheet.Join([.. coat]), Trunks, .085f, (p, n) => .12f + .35f * Smooth(.5f, .7f, Cloud(p * 9, 3)));
        Rags(wear, "foes_shawl", 6, Waist + .012f, .020f, .38f, .012f, -1.1f, -.45f, .15f, .6f, 1.35f, 1.8f, 2.4f, 3.1f, 3.7f, 4.4f); Rags(wear, "foes_wraps", 8, Waist + .012f, .020f, .32f, .010f, -.8f, .35f, .9f, 1.6f, 2.8f, 4.0f, 4.8f);
        // Bells at the belt, so that the village hears winter coming.
        foreach (var (a, size) in ((float, float)[])[(-.75f, 1), (-.25f, 1.25f), (1.05f, .9f)]) { var top = On(Waist, a, .052f) + V(0, -.035f, 0); kiln.Add($"bell{a}", "foes_bronze", Sheet.Cut(N(20), N(16), (u, v) => { float b = u * Tau, r = (.010f + .024f * Pow(v, .55f) + .009f * Pow(v, 7)) * size; return top + V(r * Cos(b), -.060f * size * v, r * .80f * Sin(b)); }, .0026f, closed: true), ["hips"]); kiln.Add($"loop{a}", "foes_leather", Strap([top + V(0, -.004f, 0), top + V(0, .020f, .004f), top + V(0, .038f, -.012f)], .012f, .003f, 2), ["hips"]); kiln.Add($"clapper{a}", "foes_iron", Sheet.Rope([new(top + V(0, -.010f, 0), .002f), new(top + V(.004f, -.045f * size, 0), .0028f), new(top + V(.004f, -.066f * size, 0), .0068f), new(top + V(.004f, -.073f * size, 0), .004f)], 6, 3), ["hips"]); }
        // The torch: rags in an iron basket, drowned in pitch.
        var g = P("sword"); kiln.Add("handle", "foes_wood", Sheet.Loft(12, N(34), (u, v) => { float a = u * Tau, z = Mix(-.20f, .44f, v), r = .0165f + .0030f * v + .0014f * Sin(z * 30) + .0022f * Bell(z - .15f, .02f); return g + V(r * Cos(a) + .003f * Sin(z * 9), r * Sin(a), z); }, .5f), ["sword"], paint: (p, n) => .5f - .48f * Smooth(.18f, .36f, p.Z - g.Z));
        var pitch = new Clay(); pitch.Add(new Tube([new(g + V(0, 0, .37f), .024f), new(g + V(0, 0, .43f), .044f), new(g + V(0, 0, .53f), .050f), new(g + V(0, 0, .62f), .034f)], 5), 0).Skin(.010f, p => .016f * (Cloud(p * 46, 3) - .5f) + .0045f * Sin((p.Z + .3f * p.X) * 330 + 5 * Cloud(p * 20, 2))); kiln.Clay("pitch", "foes_ember", pitch, .0042f, 2200, ["sword"], paint: (p, n) => Smooth(.36f, .50f, p.Z - g.Z));
        for (int i = 0; i < 5; i++) { float a = i / 5f * Tau; int n = i; kiln.Add($"cage{n}", "foes_iron", Sheet.Rope([new(g + V(.0215f * Cos(a), .0215f * Sin(a), .30f), .0046f), new(g + V(.030f * Cos(a), .030f * Sin(a), .375f), .0046f), new(g + V(.056f * Cos(a), .056f * Sin(a), .44f), .0046f), new(g + V(.060f * Cos(a), .060f * Sin(a), .55f), .0043f), new(g + V(.050f * Cos(a), .050f * Sin(a), .62f), .0036f), new(g + V(.066f * Cos(a), .066f * Sin(a), .652f), .0022f)], 6, N(5)), ["sword"]); }
        foreach (float z in (float[])[.312f, .478f]) { float r = z < .4f ? .0235f : .0625f; kiln.Add($"hoop{z}", "foes_iron", Strigoi.Rope(a => g + V(r * Cos(a), r * Sin(a), z), z < .4f ? .0055f : .0040f, N(24), 1), ["sword"]); } kiln.Fire(folder);
    }
}
