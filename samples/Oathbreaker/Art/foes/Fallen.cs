using MantisProject;
using static System.Math;
using static Shaping;
using Vec = System.Numerics.Vector3;
using SkinWeight = Flesh.SkinWeight;

/// <summary>
/// What sets the three brothers apart: Ilie of the gate looks through the snout of a hound, Matei of the tower hides under the brim of a
/// kettle hat, and Toma keeps the same helmet as the knight. Each of them carries his own weapon, and each has his own ruin.
/// </summary>
static class Fallen
{
    // The axis through the ears, in the knight's own measures.
    private const double EarY = 1.729, EarZ = .004;
    private static double Peak(double x, double w) => Pow(Max(0, 1 - Abs(x) / w), 1.25);
    private static P Ear(double lambda, double psi, double radius, double width, double full, double ridge)
    {
        double s = Sin(lambda), c = .08 + .92 * Max(0, Cos(lambda)), fall = Pow(c, full) * (1 - ridge * Pow(Abs(s), .9) * c), a = psi * PI / 180;
        return V(width * CopySign(Pow(Abs(s), .94), s), EarY + radius * fall * Sin(a), EarZ + radius * fall * Cos(a));
    }
    private static P Ring(double phi, double y, double half, double front, double back, double push = 0) => V((half + push) * Sin(phi), y, EarZ + ((Cos(phi) >= 0 ? front : back) + push) * Cos(phi));
    private static void Rivets(Smith smith, string name, double radius, IEnumerable<(P At, P Out)> places) => smith.Add(name, "union([" + string.Join(",", places.Select(p =>
    {
        double l = Sqrt(p.Out.X * p.Out.X + p.Out.Y * p.Out.Y + p.Out.Z * p.Out.Z), tilt = Acos(p.Out.Z / l) * 180 / PI, turn = Atan2(p.Out.Y, p.Out.X) * 180 / PI; string r = Smith.N(radius);
        return $"revolve([(0,-{r}),({r},-{r}),({r},{Smith.N(radius * .16)}),({Smith.N(radius * .84)},{Smith.N(radius * .44)}),({Smith.N(radius * .5)},{Smith.N(radius * .66)}),(0,{Smith.N(radius * .74)})],segs=14) | rot(0,{Smith.N(tilt)},{Smith.N(turn)}) | move({Smith.N(p.At.X)},{Smith.N(p.At.Y)},{Smith.N(p.At.Z)})";
    })) + "])", 45);
    private static (P, P) On(Func<double, double, P> shape, double a, double b, double da = .004, double db = .004)
    {
        var p = shape(a, b); var q = shape(a + da, b); var r = shape(a, b + db); var e = (X: q.X - p.X, Y: q.Y - p.Y, Z: q.Z - p.Z); var f = (X: r.X - p.X, Y: r.Y - p.Y, Z: r.Z - p.Z);
        return (p, new(e.Y * f.Z - e.Z * f.Y, e.Z * f.X - e.X * f.Z, e.X * f.Y - e.Y * f.X));
    }
    private static void Cap(Smith smith, double y = 1.740) { smith.Add("cloth_cap", $"sphere(1,segs=24,rings=16) | scale(0.086,0.096,0.112) | move(0,{Smith.N(-EarZ)},{Smith.N(y)})", 60); smith.Bind("cloth_cap", "head"); }

    // ------------------------------------------------------------------ Ilie

    private static readonly Curve HoundSkull = new((8, .121), (24, .127), (45, .139), (70, .160), (90, .183), (103, .195), (114, .194), (128, .182), (150, .160), (175, .144), (200, .138), (222, .143));
    private static readonly Curve HoundFace = new((-78, .118), (-60, .127), (-40, .136), (-16, .143), (4, .143), (18, .139), (28, .136));
    private static P Snout(double lambda, double psi, double lift = 0)
    {
        // The snout is a cone that grows out of the face a little below the eyes, with a keel on top.
        double off = (psi + 17) / 21, beak = .118 * Exp(-Pow(Abs(off), 1.45)) * Exp(-Pow(Abs(lambda) / .50, 1.5)), keel = .010 * Peak(lambda, .13) * Smooth(-70, -10, psi), sight = .0105 * Bell(psi - 8.6, 3.0) * Smooth(1.15, .75, Abs(lambda)) * Smooth(.02, .12, Abs(lambda));
        return Ear(lambda, psi, HoundFace.At(psi) + .0066 + beak + keel + sight + lift, .1035 + .0068, .76, .22);
    }
    /// <summary>A tall pointed bascinet with the snout of a hound, and a curtain of mail.</summary>
    public static void Hound(Smith smith)
    {
        smith.Plate("helm_skull", 129, Rows.Even(64), (u, v) =>
        {
            double lambda = (u * 2 - 1) * 1.535, psi = 24 + 192 * v; double comb = .0050 * Peak(lambda, .10) * Smooth(30, 60, psi), edge = Rolled((216 - psi) * PI / 180 * .14 * Cos(lambda) + .0004) * Smooth(1.45, 1.1, Abs(lambda));
            double fan = .0030 * Flute(lambda * 3.4) * Smooth(60, 100, psi) * Smooth(210, 170, psi) * Smooth(1.25, .9, Abs(lambda)) * Smooth(.12, .3, Abs(lambda));
            return Ear(lambda, psi, HoundSkull.At(psi) + comb + edge + fan, .1035, .80 + .42 * Bell(psi - 106, 34), .03);
        }, .0016);
        double Low(double l) => -74 + 30 * Smooth(.35, 1.36, Abs(l)); double High(double l) => 25 + 3 * Smooth(.5, 1.2, Abs(l)) - 3 * Bell(l, .16);
        smith.Plate("helm_visor", 161, Rows.Edged(76), (u, v) =>
        {
            // More columns where the snout is narrow.
            double k = u * 2 - 1, lambda = 1.52 * (.45 * k + .55 * k * Abs(k)), low = Low(lambda), high = High(lambda), psi = low + (high - low) * v, r = .15; double fade = Smooth(1.48, 1.1, Abs(lambda));
            return Snout(lambda, psi, fade * (Rolled((psi - low) * PI / 180 * r * Cos(lambda)) + Rolled((high - psi) * PI / 180 * r * Cos(lambda))));
        }, .0017);
        foreach (int side in (int[])[-1, 1])
        {
            string k = side < 0 ? "L" : "R", turn = $" | rot(0,{90 * side},0) | move({Smith.N(side * .1020)},{Smith.N(-EarZ)},{Smith.N(EarY)})";
            smith.Add($"helm_boss{k}", "revolve([(0,0),(0.027,0),(0.0285,0.0018),(0.0282,0.0044),(0.0262,0.0062),(0.0225,0.0056),(0.0200,0.0072),(0.0120,0.0090),(0,0.0100)],segs=64)" + turn, 38);
            smith.Add($"brass_pin{k}", "revolve([(0,0),(0.0090,0),(0.0094,0.0016),(0.0088,0.0044),(0.0064,0.0070),(0.0032,0.0082),(0,0.0085)],segs=40) | move(0,0,0.0080)" + turn, 50);
        }
        // Staples along the edge of the skull hold a leather, and the mail hangs from it.
        P Edge(double l, double psi) => Ear(l, psi, HoundSkull.At(psi) + .0010, .1035, .80, .03);
        Rivets(smith, "brass_vervelles", .0034, Enumerable.Range(0, 11).Select(k => On(Edge, (k - 5) * .24, 209)));
        Rivets(smith, "brass_visorrivets", .0030, new[] { -1, 1 }.SelectMany(s => Enumerable.Range(0, 4).Select(k => On((l, p) => Snout(l, p, .0008), s * (.86 + .13 * k), 22))));
        Curtain(smith, 1.655, 1.446, .0965, .106, .118, .168, .156, .150, mantle: .058, chin: .050);
        Cap(smith, 1.748); foreach (string part in (string[])["helm_skull", "helm_visor", "helm_bossL", "helm_bossR", "brass_pinL", "brass_pinR", "brass_vervelles", "brass_visorrivets"]) smith.Bind(part, "head");
    }
    /// <summary>Mail that hangs from the edge of a helmet over throat and shoulders and ends in points. It reaches out by the mantle over the shoulders, and up by the chin behind a visor.</summary>
    private static void Curtain(Smith smith, double top, double bottom, double half0, double front0, double back0, double half1, double front1, double back1, Func<double, double, double>? face = null, double mantle = 0, double chin = 0)
    {
        smith.Plate("body_mail_curtain", 192, Rows.Even(44), (u, v) =>
        {
            double phi = u * Tau * 191 / 192, k = 1 - v, hem = bottom + .017 * Abs(2 * (u * 22 - Floor(u * 22)) - 1) - .012 * Cos(phi) * Cos(phi), y = hem + (top + chin * Smooth(-.80, -.15, Cos(phi)) - hem) * v, open = Smooth(.30, 1, k) * .75 + .25 * k;
            double fold = .0035 * Sin(phi * 11 + 2 * Sin(phi * 3)) * Smooth(.25, .9, k); return Ring(phi, y, half0 + (half1 - half0) * open + mantle * Smooth(.45, .80, k) * Pow(Abs(Sin(phi)), 1.5), front0 + (front1 - front0) * open, back0 + (back1 - back0) * open, fold + (face?.Invoke(phi, y) ?? 0));
        }, .0022, closed: true); smith.Bind("body_mail_curtain", "head", "neck", .5);
    }
    private static SkinWeight Drape(Vec p)
    {
        float head = (float)Smooth(1.565, 1.650, p.Y), chest = (float)Smooth(1.565, 1.500, p.Y) * (1 - head), side = (float)(Smooth(.09, .17, Abs(p.X)) * .5) * chest; int cop = p.X > 0 ? Rig.CopL : Rig.CopR; // The heaviest comes first, because it takes up what is lost when the shares are rounded.
        (int Bone, float Share)[] all = [(Rig.Head, head), (Rig.Neck, Math.Max(0, 1 - head - chest)), (Rig.Chest, chest - side), (cop, side)]; Array.Sort(all, (a, b) => b.Share.CompareTo(a.Share));
        return new(all[0].Bone, all[1].Bone, all[2].Bone, all[3].Bone, new(all[0].Share, all[1].Share, all[2].Share, all[3].Share));
    }

    /// <summary>A two-handed sword of a man's height, with hooks before the grip and a blade that has bitten iron.</summary>
    public static void Greatsword(Smith smith)
    {
        var at = (X: -.195, Y: .838, Z: -.010); P On(double x, double y, double z) => V(at.X + x, at.Y + y, at.Z + z); const double Root = .100, Tip = 1.200;
        var wide = new Curve((Root, .0215), (.225, .0205), (.262, .0310), (.60, .0285), (.95, .0240), (1.09, .0195), (1.15, .0125), (1.185, .0050), (Tip, .0006)); var deep = new Curve((Root, .0058), (.25, .0050), (.70, .0040), (1.10, .0028), (1.18, .0018), (Tip, .0004));
        smith.Solid("blade_sword", 44, [.. Rows.Even(110).Select(v => Root + (Tip - Root) * (1 - Pow(1 - v, 1.2)))], (u, z) =>
        {
            double turn = u * 2, face = turn < 1 ? 1 : -1, k = turn < 1 ? turn : turn - 1, y = -Cos(PI * (k + (Smooth(0, 1, k) - k) * -.35)) * face, w = wide.At(z), d = deep.At(z), square = Smooth(.255, .235, z);
            double thick = d * (Pow(Max(0, 1 - Pow(Abs(y), 1.25)), .92) * (1 - square) + square * Pow(Max(0, 1 - Pow(Abs(y), 7)), .5)), fuller = .0019 * (Bell(Abs(y) - .24, .13)) * Smooth(.262, .285, z) * Smooth(.88, .74, z); return (face * (thick - fuller), y * w);
        }, V(at.X, at.Y, at.Z));
        // Hooks that keep another blade away from the hand.
        foreach (int side in (int[])[-1, 1]) smith.Plate($"steel_hook{(side > 0 ? 1 : 0)}", 16, Rows.Even(26), (u, v) =>
        {
            double a = u * 15 / 16 * Tau * side, r = .0058 * (1 - v) + .0022, y = side * (.014 + .046 * v), z = .236 + .030 * v * v; return On(r * .62 * Cos(a), y, z + r * 1.7 * Sin(a));
        }, .0009, closed: true);
        smith.Plate("steel_cross", 24, Rows.Even(90), (u, v) =>
        {
            double t = 2 * v - 1, a = Abs(t), y = .152 * t, r = .0070 + .0030 * Smooth(.30, 0, a) + .0052 * Bell(a - .93, .05), end = Sqrt(Max(.004, 1 - Pow(Max(0, a - .95) / .0505, 2))), g = u * 23 / 24 * Tau, twist = Smooth(.12, .2, a) * Smooth(.88, .8, a) * y * 70; double q = .86 + .14 * Abs(Cos(2 * (g + twist)));
            return On(r * end * q * .9 * Cos(g), y, .084 + .010 * t * t + r * end * q * Sin(g));
        }, .0012, closed: true);
        foreach (int side in (int[])[-1, 1]) smith.Plate($"steel_ring{(side > 0 ? 1 : 0)}", 12, Rows.Even(30), (u, v) =>
        {
            double b = PI * v, g = u * 11 / 12 * Tau * side, r = .0042; return On(side * (.010 + (.040 + r * Cos(g)) * Sin(b)), (.044 + r * Cos(g)) * Cos(b), .086 + r * Sin(g) + .012 * Sin(b));
        }, .0009, closed: true);
        smith.Plate("leather_grip", 32, Rows.Even(170), (u, v) =>
        {
            double g = u * 31 / 32 * Tau, z = -.268 + .342 * v, r = .0148 + .0016 * Bell(z + .098, .005) + .0015 * Bell(z + .262, .004) + .0015 * Bell(z - .066, .004) + .0010 * Sin(PI * v), cord = .0009 * Pow(Abs(Sin(PI * (z / .0074 + g / Tau))), .7); return On((r + cord) * .90 * Cos(g), (r + cord) * 1.10 * Sin(g), z);
        }, .0016, closed: true);
        // A pear with a button at its end, closed, because he often stands with it under his hands.
        smith.Add("steel_pommel", $"revolve([(0,-0.336),(0.0045,-0.3355),(0.0062,-0.3325),(0.0052,-0.3295),(0.0105,-0.3285),(0.0185,-0.3235),(0.0236,-0.3150),(0.0250,-0.3050),(0.0232,-0.2940),(0.0196,-0.2830),(0.0168,-0.2740),(0.0172,-0.2690),(0.0160,-0.2650),(0,-0.2650)],segs=48) | rot(90,0,0) | move({Smith.N(at.X)},{Smith.N(-at.Z)},{Smith.N(at.Y)})", 40);
        foreach (string part in (string[])["blade_sword", "steel_hook0", "steel_hook1", "steel_cross", "steel_ring0", "steel_ring1", "leather_grip", "steel_pommel"]) smith.Bind(part, "sword");
    }
    private static Vec Sword(double x, double y, double z) => new((float)(-.195 + x), (float)(.838 + y), (float)(-.010 + z));
    private static Baker.Ruin Nicked(this Baker.Ruin ruin, double from, double to, double[] half, int count, int seed)
    {
        // Half moons where the edge met another edge.
        var random = new Random(seed); var bites = Enumerable.Range(0, count).Select(_ => (Z: from + (to - from) * random.NextDouble(), Side: random.Next(2) * 2 - 1, R: .003 + .0055 * Pow(random.NextDouble(), 2), Deep: .35 + .5 * random.NextDouble())).Select(b => (At: Sword(0, b.Side * (half[0] + (half[1] - half[0]) * (b.Z - from) / (to - from) + b.R * (1 - b.Deep)), b.Z), b.R)).ToArray();
        ruin.Gone.Add((p => p.StartsWith("blade"), p => { float f = 1; foreach (var (c, r) in bites) { float y = p.Y - c.Y, z = p.Z - c.Z; f = MathF.Min(f, MathF.Sqrt(y * y + z * z * .55f) - (float)r); } return f; })); return ruin;
    }

    /// <summary>Ilie kept the gate. Bolts and bars have been at him, and one shoulder is gone.</summary>
    public static Baker.Ruin Gate()
    {
        var ruin = new Baker.Ruin(); ruin.Hang["body_mail_curtain"] = Drape; ruin.Lose("gorget_lame0", "gorget_lame1", "arm_cop.R", "arm_spaudler0.R", "arm_spaudler1.R", "arm_spaudler2.R", "arm_spaudler3.R", "arm_besagew.R", "arm_besagew.L", "arm_couterwing.R", "leg_wing.L", "leather_tasset1.R", "brass_buckle1.R");
        // He has no cloak that a cowl and two clasps could hold, and a keeper of a gate does not ride.
        ruin.Lose("wool_cowl"); foreach (string side in (string[])["L", "R"]) foreach (string part in (string[])["brass_clasp", "brass_spur", "brass_spurneck", "brass_rowel", "leather_spur", "brass_spurclasp"]) ruin.Lose($"{part}.{side}");
        Slot(ruin, "helm_visor", 11.4, .0030, .13, .92); foreach (int side in (int[])[-1, 1]) for (int k = 0; k < 9; k++) Bore(ruin, side * (.20 + .062 * (k % 5) + .03 * (k / 5)), -1 - 10 * (k / 5) - 2.6 * (k % 5), .0030);
        for (int k = 0; k < 4; k++) foreach (int side in (int[])[-1, 1]) Bore(ruin, side * (.10 + .10 * k), -44 - 1.5 * k, .0034);
        // An axe over the left eye, a bolt through the belly, a bar across the chest.
        ruin.Gash("helm_visor,helm_skull", new(.018f, 1.812f, .150f), new(.092f, 1.722f, .125f), new(.55f, .25f, 1), .010f, .0060f, 3).Dent("helm_skull", new(-.060f, 1.850f, -.030f), .034f, new(.013f, -.009f, .004f)).Dent("helm_visor", new(-.030f, 1.668f, .215f), .030f, new(.010f, .004f, -.012f));
        ruin.Gash("trunk_breast,trunk_plackart", new(-.120f, 1.405f, .10f), new(.085f, 1.235f, .15f), new(-.05f, .15f, 1), .011f, .0060f, 9).Hole("trunk_plackart,trunk_breast", new(.062f, 1.150f, .140f), new(.35f, 0, 1), .016f, 2).Hole("trunk_back", new(-.070f, 1.330f, -.150f), new(-.3f, 0, -1), .019f, 5).Gash("trunk_back", new(.13f, 1.42f, -.11f), new(-.02f, 1.27f, -.16f), new(.2f, 0, -1), .009f, .005f, 6);
        ruin.Dent("trunk_breast", new(.095f, 1.380f, .125f), .050f, new(-.006f, 0, -.016f)).Dent("trunk_plackart", new(-.075f, 1.145f, .125f), .045f, new(.004f, 0, -.014f)).Dent("arm_cop.L", new(.262f, 1.545f, .02f), .045f, new(-.012f, -.012f, 0));
        ruin.Gash("leg_cuisse.L", new(.045f, .800f, .10f), new(.165f, .705f, .08f), new(.2f, 0, 1), .009f, .005f, 12).Gash("arm_vambrace.R", new(-.240f, 1.105f, .010f), new(-.225f, 1.015f, .045f), new(-1, 0, .5f), .007f, .004f, 14).Hole("trunk_tasset.R", new(-.130f, .830f, .135f), new(-.25f, 0, 1), .017f, 8);
        // Rust climbs from every hem.
        ruin.Eaten("trunk_fauld4,trunk_fauld3", p => .60f * (float)Smooth(.925, .862, p.Y) * Baker.Noise(p * 9), 1).Eaten("trunk_tasset.*", p => .66f * (float)Smooth(.80, .700, p.Y) * Baker.Noise(p * 11 + new Vec(3)), 2).Eaten("leg_greave.*", p => .58f * (float)Smooth(.20, .115, p.Y) * Baker.Noise(p * 13), 4).Eaten("arm_spaudler3.L", p => .55f * (float)Smooth(1.36, 1.31, p.Y), 6)
            .Eaten("trunk_plackart,trunk_back", p => .55f * (float)Smooth(1.10, 1.055, p.Y) * Baker.Noise(p * 8 + new Vec(1)), 9).Eaten("arm_cuff.*", p => .50f * (float)Smooth(.99, 1.03, p.Y), 11).Eaten("body_mail_*", p => .74f * (float)Smooth(1.50, 1.44, p.Y) * Baker.Noise(p * 10), 13, 60).Eaten("body_mail_skirt", p => .70f * (float)Smooth(.80, .74, p.Y), 15, 50);
        return ruin.Nicked(.30, 1.10, [.0305, .0190], 34, 5);
        void Bore(Baker.Ruin r, double lambda, double psi, double radius) { var c = Snout(lambda, psi); var at = new Vec((float)c.X, (float)c.Z, (float)-c.Y); r.Gone.Add((p => p == "helm_visor", p => Vec.Distance(p, at) - (float)radius)); }
    }
    // A slit to look through, given in the angles of the helmet.
    private static void Slot(Baker.Ruin ruin, string plate, double psi, double half, double from, double to) => ruin.Gone.Add((p => p == plate, p =>
    {
        double y = p.Y - EarY, z = p.Z - EarZ, r = Sqrt(y * y + z * z), a = Atan2(y, z) * 180 / PI, l = Asin(Min(1, Pow(Abs(p.X) / .110, 1 / .94))), end = Max(from - l, l - to) * .11; double off = Abs(a - psi - 1.2 * l) * PI / 180 * r; return (float)(Sqrt(Pow(Max(0, end), 2) + off * off) - half);
    }));

    // ------------------------------------------------------------------ Matei

    private static readonly Curve Rise = new((0, 0), (.10, .004), (.30, .012), (.42, .0165), (.47, .022), (.52, .040), (.62, .068), (.74, .092), (.86, .107), (1, .1135)); private static readonly Curve Reach = new((0, 1), (.10, .93), (.30, .66), (.42, .47), (.47, .425), (.52, .405), (.62, .372), (.74, .300), (.86, .180), (1, .034));
    private static P Hat(double phi, double v, double lift)
    {
        double r = Reach.At(v), brim = Smooth(.47, 0, v), sag = -.030 * Pow(brim, 1.4) * (1 + .55 * Cos(2 * phi)) + .006 * Sin(3 * phi + 1) * brim + .004 * Sin(7 * phi) * brim, comb = .010 * Peak(Sin(phi) * r / .4, .16) * Smooth(.52, .66, v) * Smooth(1, .93, v);
        double half = .244 * r, front = .272 * r, back = .292 * r; double tilt = .035 * EarZ; return V((half + lift * .7 * Smooth(.45, .55, v)) * Sin(phi), 1.7820 + Rise.At(v) + sag + comb + lift, EarZ + ((Cos(phi) >= 0 ? front : back) + lift * .7 * Smooth(.45, .55, v)) * Cos(phi) + tilt);
    }
    /// <summary>The edge of the hat, where the ice hangs.</summary>
    public static Vec Brim(double phi) { var p = Hat(phi, .006, -.001); return new((float)p.X, (float)p.Z, (float)-p.Y); }
    /// <summary>A war hat with a wide brim. Mail hangs from it all around, so there is no face.</summary>
    public static void Kettle(Smith smith)
    {
        smith.Plate("helm_hat", 180, Rows.Edged(74), (u, v) => Hat(u * Tau * 179 / 180, v, 1.1 * Rolled(v * .175)), .0014, closed: true);
        smith.Add("helm_knob", $"revolve([(0,-0.004),(0.0125,-0.004),(0.0135,-0.0015),(0.0120,0.0012),(0.0070,0.0030),(0.0060,0.0060),(0.0088,0.0100),(0.0095,0.0140),(0.0070,0.0185),(0.0030,0.0225),(0,0.0235)],segs=40) | move(0,{Smith.N(-EarZ)},1.8960)", 40);
        // Two riveted bands cross over the crown and one runs around it.
        smith.Plate("helm_band", 160, Rows.Even(6), (u, v) => Hat(u * Tau * 159 / 160, .515 + .070 * v, .0022), .0014, closed: true);
        foreach (int k in (int[])[0, 1]) smith.Plate($"helm_strap{k}", 13, Rows.Even(60), (u, v) =>
        {
            // From one side of the crown over the top to the other.
            double t = v * 2 - 1, across = (u - .5) * .030, along = 1 - Abs(t), vv = .56 + .435 * along, r = Max(.012, Reach.At(vv) * .26), phi = (k == 0 ? (t < 0 ? PI / 2 : -PI / 2) : (t < 0 ? 2.45 : 2.45 - PI)) + Clamp(across / r, -1.2, 1.2) * (t < 0 ? 1 : -1); return Hat(phi, vv, .0036);
        }, .0013);
        P Top(double phi, double v) => Hat(phi, v, .0030); Rivets(smith, "brass_hatrivets", .0032, Enumerable.Range(0, 16).Select(k => On(Top, k * Tau / 16 + .2, .55, .01, .01)));
        double Face(double phi, double y)
        {
            // Under the mail there is a brow, there are two hollows, and that is all.
            double a = IEEERemainder(phi, Tau); if (Abs(a) > 1.3) return 0; double x = Sin(a) * .1; return .010 * Bell(y - 1.742, .012) * Bell(a, .75) - .017 * Bell(y - 1.708, .016) * Bell(Abs(x) - .034, .017) + .017 * Bell(x, .012) * Smooth(1.735, 1.68, y) * Smooth(1.655, 1.675, y) - .009 * Bell(y - 1.642, .010) * Bell(x, .030) + .008 * Bell(y - 1.612, .018) * Bell(x, .035);
        }
        Curtain(smith, 1.800, 1.448, .0975, .110, .114, .170, .150, .146, Face); Cap(smith, 1.735);
        foreach (string part in (string[])["helm_hat", "helm_band", "helm_strap0", "helm_strap1", "helm_knob", "brass_hatrivets"]) smith.Bind(part, "head");
    }
    /// <summary>An axe, a hook and a spike on seven feet of ash.</summary>
    public static void Halberd(Smith smith)
    {
        var at = (X: -.195, Y: .838, Z: -.010); P On(double x, double y, double z) => V(at.X + x, at.Y + y, at.Z + z);
        smith.Plate("body_wood_shaft", 24, Rows.Even(120), (u, v) =>
        {
            double g = u * 23 / 24 * Tau, z = -.86 + 2.02 * v, q = 1 - .07 * Pow(Abs(Sin(4 * g)), .6), r = .0160 + .0012 * Sin(z * 7) - .0015 * Smooth(-.6, -.86, z); return On(r * q * Cos(g) + .004 * Sin(z * 2.1), r * q * 1.08 * Sin(g) + .003 * Sin(z * 3.3 + 1), z);
        }, .003, closed: true);
        // The blade is one flat piece: a slanted edge below, a socket in the middle, a beak behind. Its outline is given by where it ends on either side.
        var low = new Curve((1.02, -.030), (1.045, -.150), (1.10, -.176), (1.20, -.166), (1.30, -.150), (1.40, -.130), (1.455, -.110), (1.475, -.030));
        smith.Plate("blade_axe", 41, Rows.Even(60), (u, v) =>
        {
            double z = 1.022 + .452 * v, edge = low.At(z), y = -.012 + (edge + .012) * u, thick = .0062 * Pow(1 - u, .55) + .0006; return On(thick, y, z);
        }, .0010);
        smith.Plate("blade_axeback", 41, Rows.Even(60), (u, v) =>
        {
            double z = 1.022 + .452 * v, edge = low.At(z), y = edge + (-.012 - edge) * u, thick = .0062 * Pow(u, .55) + .0006; return On(-thick, y, z);
        }, .0010);
        smith.Plate("steel_beak", 20, Rows.Even(40), (u, v) =>
        {
            double g = u * 19 / 20 * Tau, y = .010 + .150 * v, z = 1.235 - .055 * v * v, s = Pow(1 - v, .75); return On((.0054 * s + .0019) * Cos(g), y, z + (.032 * s + .0026) * Sin(g));
        }, .0011, closed: true);
        smith.Solid("steel_spike", 16, [.. Rows.Even(26).Select(v => 1.42 + .36 * v)], (u, z) => { double g = u * Tau, t = (z - 1.42) / .36, r = .0165 * Pow(1 - t, .8) + .0006 - .004 * Bell(t - .04, .05), q = 1 / Max(Abs(Cos(g)), Abs(Sin(g))); return (r * Cos(g) * (.6 + .4 * q), r * Sin(g) * (.6 + .4 * q)); }, V(at.X, at.Y, at.Z));
        smith.Plate("steel_socket", 28, Rows.Even(50), (u, v) =>
        {
            double g = u * 27 / 28 * Tau, z = .985 + .47 * v, q = 1 / Max(Abs(Cos(g)), Abs(Sin(g))), r = .0192 + .0030 * Bell(v, .04) + .0030 * Bell(v - 1, .04) + .0020 * Bell(v - .5, .03); return On(r * Cos(g) * (.55 + .45 * q), r * Sin(g) * (.55 + .45 * q), z);
        }, .0014, closed: true);
        // Long straps run down the shaft so that nobody can cut the head off.
        foreach (int side in (int[])[-1, 1]) smith.Plate($"steel_languet{(side > 0 ? 1 : 0)}", 7, Rows.Even(30), (u, v) => { double z = .50 + .50 * v, w = (u - .5) * .015 * Min(1, .3 + 8 * v); return On(side * (.0172 + .0012 * (1 - Pow(2 * u - 1, 2)) + .004 * Sin(z * 2.1) * side), side * w * -1, z); }, .0022);
        smith.Plate("steel_shoe", 20, Rows.Even(20), (u, v) => { double g = u * 19 / 20 * Tau, r = .0008 + .0185 * Pow(v, .6); return On(r * Cos(g), r * Sin(g), -.955 + .15 * v); }, .0013, closed: true);
        smith.Plate("leather_grip", 28, Rows.Even(90), (u, v) => { double g = u * 27 / 28 * Tau, z = -.10 + .20 * v, r = .0182 + .0008 * Pow(Abs(Sin(PI * (z / .011 + g / Tau))), .6); return On(r * Cos(g) + .004 * Sin(z * 2.1), r * 1.06 * Sin(g) + .003 * Sin(z * 3.3 + 1), z); }, .0015, closed: true);
        smith.Plate("leather_grip2", 28, Rows.Even(90), (u, v) => { double g = u * 27 / 28 * Tau, z = .45 + .19 * v, r = .0182 + .0008 * Pow(Abs(Sin(PI * (z / .011 + g / Tau))), .6); return On(r * Cos(g) + .004 * Sin(z * 2.1), r * 1.06 * Sin(g) + .003 * Sin(z * 3.3 + 1), z); }, .0015, closed: true);
        foreach (string part in (string[])["body_wood_shaft", "blade_axe", "blade_axeback", "steel_beak", "steel_spike", "steel_socket", "steel_languet0", "steel_languet1", "steel_shoe", "leather_grip", "leather_grip2"]) smith.Bind(part, "sword");
    }
    /// <summary>Matei watched the pass until the frost took him. The wind has worn him more than any sword.</summary>
    public static Baker.Ruin Tower()
    {
        var ruin = new Baker.Ruin(); ruin.Hang["body_mail_curtain"] = Drape; ruin.Lose("gorget_lame0", "gorget_lame1", "arm_besagew.L", "arm_besagew.R", "arm_couterwing.L", "arm_spaudler3.L", "arm_spaudler2.L", "leg_poleyn.R", "leg_wing.R", "trunk_tasset.L", "leather_tasset0.L", "leather_tasset1.L", "brass_buckle0.L", "brass_buckle1.L");
        ruin.Dent("helm_hat,helm_strap*,helm_band", new(-.055f, 1.872f, .070f), .040f, new(.008f, -.016f, -.010f)).Gash("helm_hat", new(.130f, 1.760f, .205f), new(.080f, 1.800f, .115f), new(.1f, 1, .1f), .010f, .007f, 4).Dent("helm_hat", new(-.235f, 1.765f, -.05f), .060f, new(.004f, .022f, 0));
        ruin.Eaten("helm_hat", p => { float r = MathF.Sqrt(p.X * p.X / (.244f * .244f) + (p.Z - .004f) * (p.Z - .004f) / (.28f * .28f)); return .52f * (float)Smooth(.80, 1.02, r) * Baker.Noise(p * 8 + new Vec(7)); }, 3, 40);
        ruin.Hole("trunk_breast", new(-.070f, 1.330f, .150f), new(-.25f, 0, 1), .022f, 7).Gash("trunk_breast", new(.02f, 1.46f, .12f), new(.13f, 1.33f, .13f), new(.2f, .2f, 1), .010f, .006f, 21).Gash("trunk_plackart", new(-.10f, 1.20f, .12f), new(.03f, 1.12f, .15f), new(-.1f, 0, 1), .009f, .006f, 23).Dent("trunk_back", new(.08f, 1.36f, -.15f), .055f, new(0, 0, .018f));
        ruin.Eaten("trunk_fauld*", p => .60f * (float)Smooth(.97, .87, p.Y) * Baker.Noise(p * 8 + new Vec(5)), 21).Eaten("trunk_tasset.R", p => .70f * (float)Smooth(.86, .70, p.Y) * Baker.Noise(p * 10), 22).Eaten("arm_rerebrace.*,arm_vambrace.*", p => .46f * Baker.Noise(p * 14 + new Vec(9)), 23).Eaten("leg_cuisse.*", p => .54f * (float)Smooth(.70, .58, p.Y) * Baker.Noise(p * 9), 24).Eaten("leg_greave.*", p => .50f * Baker.Noise(p * 12 + new Vec(2)), 25)
            .Eaten("body_mail_*", p => .72f * (float)Smooth(1.52, 1.44, p.Y) * Baker.Noise(p * 9), 26, 55).Eaten("body_mail_skirt", p => .74f * (float)Smooth(.84, .74, p.Y), 27, 48).Eaten("arm_cop.*,arm_spaudler*", p => .44f * Baker.Noise(p * 13 + new Vec(4)), 28);
        ruin.Gone.Add((p => p.StartsWith("blade_axe"), p => { float f = 1; foreach (var (z, y, r) in ((float, float, float)[])[(1.09f, -.184f, .012f), (1.17f, -.177f, .007f), (1.31f, -.156f, .015f), (1.385f, -.141f, .008f)]) f = MathF.Min(f, Vec.Distance(p with { X = 0 }, Sword(0, y, z) with { X = 0 }) - r); return f; }));
        return ruin;
    }

    // ------------------------------------------------------------------ Toma

    /// <summary>Toma kept watch in the chapel and kept his plate too. It is whole, but nobody has polished it since.</summary>
    public static Baker.Ruin Vigil()
    {
        var ruin = new Baker.Ruin(); ruin.Lose("arm_couterwing.R", "leg_wing.L");
        ruin.Gash("helm_visor,helm_brow", new(-.075f, 1.790f, .150f), new(-.030f, 1.690f, .175f), new(-.4f, .1f, 1), .007f, .004f, 31).Gash("trunk_breast", new(.11f, 1.43f, .12f), new(-.03f, 1.30f, .17f), new(.1f, .1f, 1), .008f, .005f, 33).Dent("trunk_plackart", new(.080f, 1.140f, .125f), .045f, new(-.004f, 0, -.012f)).Dent("arm_cop.R", new(-.262f, 1.530f, .03f), .042f, new(.012f, -.010f, -.004f)).Gash("leg_cuisse.R", new(-.150f, .80f, .085f), new(-.060f, .69f, .095f), new(-.2f, 0, 1), .007f, .004f, 35);
        ruin.Eaten("trunk_fauld4", p => .46f * (float)Smooth(.91, .86, p.Y) * Baker.Noise(p * 9), 31).Eaten("trunk_tasset.*", p => .48f * (float)Smooth(.76, .70, p.Y) * Baker.Noise(p * 11), 32).Eaten("body_mail_skirt", p => .60f * (float)Smooth(.79, .74, p.Y), 33, 50); return ruin.Nicked(.20, .80, [.0245, .0165], 16, 8);
    }
}
