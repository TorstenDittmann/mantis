using static System.Math;
using static Shaping;

/// <summary>
/// A limb or a trunk as four quarter ellipses at every height, in game coordinates. phi is 0 in front, 90 on the outer
/// side, 180 behind and 270 on the inner side. The left side is modelled and the baker mirrors it.
/// </summary>
sealed record Limb(Curve Cx, Curve Cz, Curve Front, Curve Back, Curve Out, Curve In)
{
    public P At(double y, double phi, double push = 0)
    {
        var (x, z) = Section(y, phi, push); return V(x, y, z);
    }
    public (double X, double Z) Section(double y, double phi, double push = 0)
    {
        double s = Sin(phi * PI / 180), c = Cos(phi * PI / 180);
        return (Cx.At(y) + ((s >= 0 ? Out : In).At(y) + push) * s, Cz.At(y) + ((c >= 0 ? Front : Back).At(y) + push) * c);
    }
    public double Radius(double y) => (Front.At(y) + Back.At(y) + Out.At(y) + In.At(y)) / 4;
}

/// <summary>The man inside: 1.86 metres, broad in the shoulders and narrow in the waist. Plates are laid over these measures.</summary>
static class Anatomy
{
    static Curve K(double value) => new((0, value), (3, value));
    public static readonly Limb Trunk = new(K(0), new((.90, -.004), (1.10, 0), (1.35, -.008), (1.52, -.014)),
        new((.88, .100), (.95, .108), (1.04, .106), (1.09, .106), (1.16, .114), (1.25, .128), (1.33, .134), (1.41, .124), (1.47, .100), (1.52, .080)),
        new((.88, .120), (.95, .128), (1.04, .104), (1.09, .096), (1.16, .102), (1.25, .116), (1.33, .128), (1.41, .130), (1.47, .116), (1.52, .094)),
        new((.88, .160), (.95, .168), (1.04, .148), (1.09, .138), (1.16, .144), (1.25, .160), (1.33, .172), (1.41, .176), (1.47, .150), (1.52, .105)),
        new((.88, .160), (.95, .168), (1.04, .148), (1.09, .138), (1.16, .144), (1.25, .160), (1.33, .172), (1.41, .176), (1.47, .150), (1.52, .105)));
    public static readonly Limb Leg = new(new((.10, .100), (.86, .102), (.95, .100)), new((.09, 0), (.30, -.004), (.515, 0), (.70, .008), (.86, .004), (.95, 0)),
        new((.09, .040), (.15, .038), (.22, .042), (.30, .046), (.38, .050), (.46, .054), (.515, .060), (.55, .062), (.62, .073), (.70, .086), (.78, .095), (.86, .100), (.95, .098)),
        new((.09, .046), (.15, .044), (.24, .060), (.32, .076), (.38, .076), (.46, .060), (.515, .053), (.55, .057), (.62, .070), (.70, .084), (.78, .097), (.86, .110), (.95, .114)),
        new((.09, .036), (.15, .037), (.26, .050), (.36, .060), (.46, .055), (.515, .055), (.55, .057), (.62, .067), (.70, .079), (.78, .088), (.86, .094), (.95, .088)),
        new((.09, .034), (.15, .035), (.26, .046), (.36, .055), (.46, .050), (.515, .050), (.55, .052), (.62, .060), (.70, .070), (.78, .078), (.86, .086), (.95, .080)));
    public static readonly Limb Arm = new(new((.80, .195), (1.40, .195), (1.50, .190)), K(-.01),
        new((.90, .029), (.97, .031), (1.04, .040), (1.10, .046), (1.15, .046), (1.195, .041), (1.23, .045), (1.31, .053), (1.38, .056), (1.45, .060), (1.52, .055)),
        new((.90, .029), (.97, .031), (1.04, .039), (1.10, .045), (1.15, .046), (1.195, .044), (1.23, .046), (1.31, .053), (1.38, .055), (1.45, .060), (1.52, .055)),
        new((.90, .025), (.97, .029), (1.04, .038), (1.10, .045), (1.15, .046), (1.195, .042), (1.23, .043), (1.31, .048), (1.38, .054), (1.45, .062), (1.52, .050)),
        new((.90, .024), (.97, .028), (1.04, .036), (1.10, .042), (1.15, .043), (1.195, .041), (1.23, .042), (1.31, .046), (1.38, .048), (1.45, .050), (1.52, .045)));
}

/// <summary>The surface over the left shoulder: s is the way in metres from the neck over the joint and down the arm, a turns around the arm from its front (90) to its back (-90).</summary>
static class Way
{
    const double R = .108, Cx = .181, Cy = 1.466, Start = -47;
    public const double Dome = R * 118 * PI / 180;
    static readonly Curve Half = new((0, .086), (.05, .104), (.11, .116), (.19, .116), (.26, .098), (.34, .078), (.44, .070)), Depth = new((0, .042), (.06, .052), (.12, .058), (.20, .068), (.28, .078), (.42, .078));
    public static double Deep(double s) => Depth.At(s);
    static (double X, double Y, double Nx, double Ny) Path(double s)
    {
        double beta = Start + s / R * 180 / PI;
        if (beta <= 90) { double b = beta * PI / 180; return (Cx + R * Sin(b), Cy + R * Cos(b), Sin(b), Cos(b)); }
        double rest = s - (90 - Start) * PI / 180 * R; return (Cx + R - .10 * rest, Cy - rest, 1, .1);
    }
    public static P Shoulder(double s, double a, double push)
    {
        var (x, y, nx, ny) = Path(s); double t = a * PI / 180, h = Half.At(s), d = Depth.At(s);
        // The wing in front stays short of the breast and the one behind covers the shoulder blade.
        double z = (h + push) * Sin(t), drop = (d + push) * (1 - Cos(t)) - push;
        double hang = (a > 0 ? .058 : .046) * Pow(1 - Cos(t), 1.3);
        return V(x - nx * drop, y - ny * drop - hang, -.012 + z * (z < 0 ? 1.10 : 1));
    }
}

/// <summary>A gothic field harness: cuirass, fauld and tassets, and for each side a shoulder, an arm, a gauntlet, a leg and a foot.</summary>
static class Harness
{
    public const double Steel = .0014;

    /// <summary>A plate wrapped around a limb between two edges that may curve.</summary>
    public static void Wrap(this Smith smith, string name, Limb limb, Func<double, (double From, double To)> span, Func<double, double> low, Func<double, double> high,
        Func<double, double, double, double> push, int columns, int rows, double lowRoll = 1, double highRoll = 1, double sideRoll = 0, double thickness = Steel)
    {
        smith.Plate(name, columns, Rows.Edged(rows), (u, v) =>
        {
            var (from, to) = span(v); double s = sideRoll > 0 ? Rows.Edge(u) : u, phi = from + (to - from) * s;
            double lo = low(phi), hi = high(phi), y = lo + (hi - lo) * v, r = limb.Radius(y);
            double side = Min(phi - from, to - phi) * PI / 180 * r;
            double roll = Rolled((y - lo, lowRoll), (hi - y, highRoll), (side, sideRoll));
            return limb.At(y, phi, push(phi, y, v) + roll);
        }, thickness);
    }

    /// <summary>A plate that closes around a limb.</summary>
    public static void Tube(this Smith smith, string name, Limb limb, Func<double, double> low, Func<double, double> high,
        Func<double, double, double, double> push, int columns, int rows, double lowRoll = 1, double highRoll = 1, double thickness = Steel) =>
        smith.Plate(name, columns, Rows.Edged(rows), (u, v) =>
        {
            double phi = u * 360 * (columns - 1) / columns, lo = low(phi), hi = high(phi), y = lo + (hi - lo) * v;
            return limb.At(y, phi, push(phi, y, v) + lowRoll * Rolled(y - lo) + highRoll * Rolled(hi - y));
        }, thickness, closed: true);

    public static double Near(double phi, double at) => Abs(IEEERemainder(phi - at, 360));

    public static void Trunk(Smith smith)
    {
        var shell = new Limb(new((0, 0), (3, 0)), new((.90, -.002), (1.10, 0), (1.35, -.006), (1.52, -.014)),
            new((1.03, .121), (1.09, .121), (1.16, .134), (1.25, .154), (1.33, .162), (1.41, .149), (1.47, .124), (1.53, .098)),
            new((1.03, .117), (1.09, .112), (1.16, .120), (1.25, .134), (1.33, .146), (1.41, .148), (1.47, .134), (1.53, .110)),
            new((1.03, .156), (1.09, .151), (1.16, .159), (1.25, .176), (1.33, .187), (1.41, .190), (1.47, .172), (1.53, .142)),
            new((1.03, .156), (1.09, .151), (1.16, .159), (1.25, .176), (1.33, .187), (1.41, .190), (1.47, .172), (1.53, .142)));
        var hole = new Curve((0, 90), (.40, 88), (.58, 72), (.78, 57), (1, 49));
        // Breastplate with a keel. It ends in a scoop below the collar and is cut out for the arms.
        smith.Wrap("trunk_breast", shell, v => (-hole.At(v), hole.At(v)), _ => 1.120, phi => 1.486 + .024 * Smooth(12, 46, Abs(phi)),
            (phi, y, v) => .0085 * Pow(Max(0, 1 - Abs(phi) / 11), 1.25) * Smooth(1.50, 1.42, y), 97, 38, 0, 1, 1);
        smith.Bind("trunk_breast", "chest");
        // Plackart: a second plate over the belly that rises to a point, with flutes that open like a fan.
        smith.Wrap("trunk_plackart", shell, _ => (-87, 87), _ => 1.056, phi => 1.158 + .112 * Pow(Max(0, 1 - Abs(phi) / 34), 1.4) + .020 * Bell(Abs(phi) - 52, 15),
            (phi, y, v) =>
            {
                double across = phi * PI / 180 * .135, fan = Atan2(across, y - .985);
                double flute = .0036 * Flute(fan * 7.5) * Smooth(.02, .10, v) * Smooth(1, .86, v) * Smooth(1.05, .75, Abs(fan));
                return .0048 + .0100 * Pow(Max(0, 1 - Abs(phi) / 11), 1.25) + flute + .0085 * Smooth(1.082, 1.056, y);
            }, 129, 32, .8, 1, 0);
        smith.Bind("trunk_plackart", "belly", "chest", .45);
        smith.Wrap("trunk_back", shell, v => (180 - 1.04 * hole.At(v) - 3, 180 + 1.04 * hole.At(v) + 3), _ => 1.060, phi => 1.488 + .018 * Smooth(150, 135, Near(phi, 0)),
            (phi, y, v) =>
            {
                double off = Near(phi, 180);
                return -.0028 * Smooth(62, 84, off) + .0070 * Bell(off - 32, 17) * Bell(y - 1.375, .075) - .0055 * Bell(off, 9) * Smooth(1.05, 1.2, y)
                    + .0024 * Flute(off / 13) * Smooth(1.29, 1.10, y) * Smooth(1.06, 1.09, y) * Smooth(70, 40, off) + .0075 * Smooth(1.085, 1.060, y);
            }, 97, 32, .8, 1, 1);
        smith.Bind("trunk_back", "chest");
        // Fauld: five hoops that slide over each other, so the waist can turn and bow.
        var skirt = new Limb(new((0, 0), (3, 0)), new((.80, -.004), (1.10, 0)),
            new((.86, .178), (.95, .158), (1.02, .138), (1.08, .126)), new((.86, .184), (.95, .166), (1.02, .140), (1.08, .118)),
            new((.86, .224), (.95, .203), (1.02, .176), (1.08, .157)), new((.86, .224), (.95, .203), (1.02, .176), (1.08, .157)));
        for (int k = 0; k < 5; k++)
        {
            double top = 1.080 - .0365 * k; int hoop = k;
            smith.Tube($"trunk_fauld{k}", skirt, phi => top - .0540 - .0150 * Pow(Max(0, 1 - Near(phi, 0) / 24), 1.5) * (hoop < 4 ? 1 : .2) - .005 * Bell(Near(phi, 0) - 62, 12), _ => top,
                (phi, y, v) => .0088 * (1 - v) - .0058 * v + .0040 * Pow(Max(0, 1 - Near(phi, 0) / 9), 1.25), 129, 12, .85, 0);
            smith.Bind($"trunk_fauld{k}", k < 2 ? "belly" : "spine", k < 2 ? "spine" : "hips", k switch { 0 => .25, 1 => .75, 2 => .35, 3 => .8, _ => 1 });
        }
        // Tassets hang from the last hoop over the thighs.
        var tasset = new Limb(new((.60, .112), (1.0, .108)), new((.60, .006), (1.0, .010)),
            new((.68, .116), (.78, .128), (.88, .143), (.96, .148)), new((.68, .1), (1, .1)), new((.68, .106), (.78, .112), (.88, .118), (.96, .112)), new((.68, .094), (.78, .100), (.88, .104), (.96, .098)));
        smith.Wrap("trunk_tasset.L", tasset, v => (-52 + 10 * Bell(v, .25), 88 - 26 * Bell(v, .30)), phi => .708 + .090 * Pow(Abs(phi - 16) / 72, 1.7), _ => .922,
            (phi, y, v) => .0070 * Pow(Max(0, 1 - Abs(phi - 16) / 9), 1.2) + .0030 * Flute((phi - 16) / 17) * Smooth(.03, .16, v) * Smooth(1, .70, v) * Smooth(70, 45, Abs(phi - 16)), 73, 28, 1, .8, 1);
        smith.Bind("trunk_tasset.L", "tasset.L");
        // Two straps with buckles carry each tasset.
        int strap = 0;
        foreach (double at in (double[])[-14, 44])
        {
            smith.Plate($"leather_tasset{strap}.L", 7, Rows.Even(14), (u, v) =>
            {
                double y = .872 + .066 * v, phi = at + (u - .5) * 9.5, lift = .0115 + .0030 * Sin(PI * v) + .0025 * Smooth(.55, 1, v) - .002 * Pow(2 * u - 1, 2); return tasset.At(y, phi, lift);
            }, .0026);
            smith.Bind($"leather_tasset{strap}.L", "tasset.L", "hips", .4);
            var c = tasset.At(.900, at, .0165); var o = tasset.At(.900, at, .0265); double turn = Atan2(o.X - c.X, -(o.Y - c.Y)) * 180 / PI;
            smith.Add($"brass_buckle{strap}.L", $"box(0.024,0.0042,0.021) | cut(box(0.0165,0.02,0.0135)) | bevel(\"sharp\",0.0008) | rot(0,0,{Smith.N(turn)}) | move({Smith.N(c.X)},{Smith.N(c.Y)},{Smith.N(c.Z)})", 34);
            smith.Bind($"brass_buckle{strap}.L", "tasset.L", "hips", .4); strap++;
        }
        Cowl(smith);
    }

    /// <summary>
    /// The scarf of wool that his cape hangs from. It lies across the shoulder blades in folds that sag between two clasps and run together under
    /// them, and it covers the row of threads by which the cape is pinned.
    /// </summary>
    static void Cowl(Smith smith)
    {
        // The same line that the cape is pinned to, seen from above, and a point that stands off it.
        const double Half = .185, Bow = 1.15, Clasp = .64;
        (double X, double Z, double Nx, double Nz) Line(double w) { double b = w * Clasp * Bow, x = Half * Sin(b) / Sin(Bow), nx = .62 * Sin(b), nz = -Cos(b), l = Sqrt(nx * nx + nz * nz); return (x, .012 - .170 * (.62 + .38 * Cos(b)), nx / l, nz / l); }
        double Middle(double w) => 1.477 - .006 * Pow(Abs(w), 3) - .010 * w * (1 - Min(1, w * w));
        P On(double w, double y, double off) { var (x, z, nx, nz) = Line(w); return V(x + nx * off, y, z + nz * off); }
        smith.Plate("wool_cowl", 97, Rows.Even(40), (u, v) =>
        {
            double w = (2 * u - 1) * 1.17, a = Abs(w), gather = Smooth(.18, 1, a), over = Max(0, a - 1) / .17;
            // Tall in the middle, a hand's breadth, and drawn together under the clasps. Behind them the end of the scarf fans out again.
            double tall = .047 * (1 - gather) + .0125 * gather + .009 * over, sag = .014 * (1 - w * w) * (1 - over) * Smooth(0, 1, v), tuck = Max(0, 1 - v / .16), s = v + .035 * Sin(w * 2.6 + 1.1) * Sin(PI * v);
            // Three folds that lean over what is below them, and the pleats that the clasps pull into them.
            double fold = s * 3, part = fold - Floor(fold), bow = Max(0, Sin(PI * Pow(part, .72 + .28 * gather))), swell = Pow(bow, 1.35 + .65 * gather), deep = .0165 * (1 - gather) + .0030 * gather, k = Floor(fold);
            deep *= 1 + .22 * Sin(k * 2.4 + w * 1.7); double pleat = .0006 * Sin(2 * PI * (s * 5 + .3 * w)) * Smooth(.35, .95, a) + .0012 * Sin(w * 17 + k * 2.1 + s * 5) * (1 - gather);
            double hem = Smooth(0, .05, v) * Smooth(1, .95, v), off = .0030 + .0035 * Sin(PI * v) + deep * swell * hem + pleat * hem - (.034 - .022 * gather) * Pow(tuck, 1.4);
            return On(w, Middle(w) + tall - 2 * tall * v - (.024 - .018 * gather) * tuck * tuck - sag - (.38 - .30 * gather) * deep * swell * hem, off);
        }, .0010);
        smith.Bind("wool_cowl", "chest");
        // A rose with six leaves in a corded rim. It stands square to the shoulder blade that it lies on.
        var (x, z, nx, nz) = Line(1); double y = Middle(1) + .001, tilt = .20, l = Sqrt(1 + tilt * tilt); var n = (X: nx / l, Y: tilt / l, Z: nz / l); var e = (X: -nz, Z: nx); var up = (X: -n.Y * nx, Y: 1 / l, Z: -n.Y * nz);
        smith.Plate("brass_clasp.L", 73, [0, .06, .12, .19, .26, .34, .42, .50, .58, .65, .71, .76, .80, .84, .88, .92, .96, 1], (u, v) =>
        {
            double turn = u * 2 * PI * 72 / 73, r = (.0004 + .0204 * v), petal = Pow(Abs(Cos(3 * turn)), .55), h = .0052 * Sqrt(Max(0, 1 - Pow(r / .0056, 2)));
            h = Max(h, (.0016 + .0036 * petal * Pow(Max(0, Sin(PI * Clamp((r - .0040) / .0122, 0, 1))), .7)) * Smooth(.0172, .0160, r)); h = Max(h, .0040 * Sqrt(Max(0, 1 - Pow((r - .0181) / .0023, 2))) * (.86 + .14 * Sin(turn * 30))); h += .0030 * (1 - v * v);
            double a = r * Cos(turn), b = r * Sin(turn), off = .0095 + h * 1.2; a *= 1.22; b *= 1.22; return V(x + e.X * a + up.X * b + n.X * off, y + up.Y * b + n.Y * off, z + e.Z * a + up.Z * b + n.Z * off);
        }, .0010, closed: true);
        smith.Bind("brass_clasp.L", "chest");
    }

    public static void Arm(Smith smith)
    {
        var arm = Anatomy.Arm;
        // ---- shoulder. A dome over the joint, then four lames that follow the upper arm.
        double domeLength = Way.Dome;
        smith.Plate("arm_cop.L", 73, Rows.Even(48), (u, v) =>
        {
            double s = v * domeLength, a = -88 + 176 * Rows.Edge(u), r = Max(.045, Way.Deep(s));
            double ridge = .0060 * Pow(Max(0, 1 - Abs(a) / 10), 1.25) * Smooth(0, .25, v);
            double flute = .0034 * Flute(a / 15) * Smooth(.18, .40, v) * Smooth(.98, .80, v) * Smooth(78, 55, Abs(a)) * Smooth(8, 20, Abs(a));
            double edge = Rolled((s, .7 * Smooth(82, 50, Abs(a))), (domeLength - s, 1), ((88 - Abs(a)) * PI / 180 * r, 1));
            return Way.Shoulder(s, a, .0060 + ridge + flute + edge);
        }, Steel);
        smith.Bind("arm_cop.L", "cop.L");
        for (int k = 0; k < 4; k++)
        {
            int lame = k; double from = domeLength - .014 + .0375 * k, length = .0560;
            smith.Plate($"arm_spaudler{k}.L", 57, Rows.Even(15), (u, v) =>
            {
                double w = 86 - 4 * lame, a = (2 * Rows.Edge(u) - 1) * w, s = from + v * (length + .010 * Pow(Max(0, 1 - Abs(a) / 40), 1.4));
                return Way.Shoulder(s, a, .0036 * v - .0090 * Pow(1 - v, 1.7) - .0012 * lame + .0045 * Pow(Max(0, 1 - Abs(a) / 10), 1.25) + .9 * Rolled(from + length + .010 * Pow(Max(0, 1 - Abs(a) / 40), 1.4) - s));
            }, Steel);
            smith.Bind($"arm_spaudler{k}.L", "cop.L", "lame.L", .25 * (k + 1));
        }
        // A round shield before the armpit, where no plate can follow the arm.
        smith.Add("arm_besagew.L", "revolve([(0,0.0130),(0.0040,0.0125),(0.0085,0.0072),(0.0130,0.0052),(0.0210,0.0060),(0.0300,0.0050),(0.0400,0.0030),(0.0465,0.0022),(0.0492,0.0036),(0.0510,0.0022),(0.0500,0.0000),(0.0400,-0.0010),(0.0200,0.0020),(0,0.0060)],segs=72)"
            + " | scale(.86) | rot(76,0,24) | move(0.166,-0.136,1.388)", 34);
        smith.Bind("arm_besagew.L", "chest", "cop.L", .35);

        // ---- upper arm and elbow
        smith.Tube("arm_rerebrace.L", arm, _ => 1.232, _ => 1.352, (phi, y, v) => .0100 + .0040 * Pow(Max(0, 1 - Near(phi, 90) / 14), 1.25) + .0020 * Smooth(.25, 0, v), 65, 14, 1, .8);
        smith.Bind("arm_rerebrace.L", "arm.L");
        (double, double) Crook(double v) => (52, 308);
        double Cup(double phi) => Smooth(70, 150, phi) * Smooth(290, 210, phi);
        smith.Wrap("arm_couterup.L", arm, Crook, _ => 1.214, _ => 1.262, (phi, y, v) => .0128 + .0035 * (1 - v) + .003 * Cup(phi), 57, 8, 0, .9);
        smith.Bind("arm_couterup.L", "arm.L", "couter.L", .5);
        smith.Wrap("arm_couterlow.L", arm, Crook, _ => 1.128, _ => 1.176, (phi, y, v) => .0128 + .0035 * v + .003 * Cup(phi), 57, 8, .9, 0);
        smith.Bind("arm_couterlow.L", "couter.L", "cubit.L", .5);
        smith.Wrap("arm_couter.L", arm, _ => (44, 316), _ => 1.150, _ => 1.240,
            (phi, y, v) => .0180 + (.0160 * Bell(y - 1.195, .024) + .008 * Pow(Max(0, 1 - Abs(y - 1.195) / .018), 1.2) + .007 * Pow(Max(0, 1 - Near(phi, 180) / 12), 1.2)) * Cup(phi), 73, 22, 1, 1, 1);
        smith.Bind("arm_couter.L", "couter.L");
        Fan(smith, "arm_couterwing.L", (.195 + .080, 1.195, -.018), .052, .040, 180);
        smith.Bind("arm_couterwing.L", "couter.L");

        // ---- forearm and hand
        smith.Tube("arm_vambrace.L", arm, _ => .958, phi => 1.136 - .016 * Smooth(60, 0, Near(phi, 0)), (phi, y, v) => .0095 + .0045 * Smooth(.8, 1, v) + .0046 * Pow(Max(0, 1 - Near(phi, 90) / 13), 1.25), 65, 22);
        smith.Bind("arm_vambrace.L", "forearm.L");
        var hand = new Limb(new((.80, .198), (.93, .195), (1.04, .195)), new((.80, -.010), (1.04, -.010)),
            new((.82, .046), (.855, .048), (.89, .044), (.925, .036), (.955, .041), (1.00, .051), (1.05, .058)), new((.82, .046), (.855, .048), (.89, .044), (.925, .036), (.955, .041), (1.00, .051), (1.05, .058)),
            new((.82, .032), (.855, .036), (.89, .035), (.925, .034), (.955, .040), (1.00, .050), (1.05, .058)), new((.82, .030), (.855, .032), (.89, .032), (.925, .034), (.955, .040), (1.00, .050), (1.05, .056)));
        smith.Tube("arm_cuff.L", hand, phi => .926 - .012 * Smooth(120, 60, Near(phi, 90)), phi => 1.006 + .034 * Pow(Max(0, 1 - Near(phi, 90) / 80), 1.2),
            (phi, y, v) => .0010 + .0030 * Flute(Near(phi, 90) / 18) * Smooth(.15, .45, v) * Smooth(1, .85, v) * Smooth(100, 70, Near(phi, 90)) + .003 * Pow(Max(0, 1 - Near(phi, 90) / 9), 1.2), 81, 20);
        smith.Bind("arm_cuff.L", "hand.L");
        smith.Wrap("arm_backhand.L", hand, v => (-6 + 14 * v, 186 - 14 * v), _ => .862, _ => .934, (phi, y, v) => .0005 + .0026 * (1 - v) + .0026 * Pow(Max(0, 1 - Near(phi, 90) / 9), 1.2), 41, 12, .8, 0);
        smith.Bind("arm_backhand.L", "hand.L");
        // Four knuckles in one plate, then three lames for each finger, closed around a grip along Z.
        double[] row = [.0235, .0015, -.0205, -.0415];
        smith.Plate("arm_knuckles.L", 49, Rows.Edged(8), (u, v) =>
        {
            double z = -.057 + .096 * u, bump = 0; foreach (double at in row) bump = Max(bump, 1 - Pow((z - at) / .0125, 2));
            double a = (52 - 58 * v) * PI / 180, r = .0400 + .0060 * Max(0, bump) * Sin(PI * Min(1, v * 1.1));
            return V(.195 + r * Cos(a) * 1.02, .838 + r * Sin(a) * 1.05, z);
        }, Steel);
        smith.Bind("arm_knuckles.L", "hand.L");
        for (int f = 0; f < 4; f++)
            for (int k = 0; k < 3; k++)
            {
                double z0 = row[f], start = 6 - 68 * k, r = .0112 - .0008 * (f == 3 ? 1 : 0) - .0005 * k;
                smith.Plate($"arm_finger{f}{k}.L", 13, Rows.Even(8), (u, v) =>
                {
                    double t = (start - 78 * v) * PI / 180, b = (2 * u - 1) * 104 * PI / 180, own = r + .0012 * v + .0010 * Bell(v - .95, .12), rho = .0265;
                    return V(.195 + (rho + own * Cos(b)) * Cos(t), .838 + (rho + own * Cos(b)) * Sin(t), z0 + own * Sin(b));
                }, .0011);
                smith.Bind($"arm_finger{f}{k}.L", "hand.L");
            }
        smith.Plate("arm_thumb.L", 15, Rows.Even(12), (u, v) =>
        {
            // From the wrist over the front of the fist to the first finger.
            double t = v, b = (2 * u - 1) * 100 * PI / 180, r = .0135 - .0030 * v + .0012 * Bell(v - .5, .07);
            var (cx, cy, cz) = (.183 - .020 * Sin(PI * .9 * t), .902 - .060 * t, .030 + .010 * Sin(PI * t));
            return V(cx - r * Cos(b) * .55 , cy, cz + r * Cos(b) * .83 ) is var p ? new(p.X + r * Sin(b) * .83, p.Y + r * Sin(b) * .55, p.Z) : default;
        }, .0012);
        smith.Bind("arm_thumb.L", "hand.L");
    }

    /// <summary>A fluted fan plate that guards the side of a joint. Its narrow lobe points toward <paramref name="lobe"/> degrees from the front.</summary>
    public static void Fan(Smith smith, string name, (double X, double Y, double Z) at, double tall, double deep, double lobe) =>
        smith.Plate(name, 72, [.. Rows.Even(10).Select(v => .09 + .91 * v)], (u, v) =>
        {
            double a = u * 71 / 72 * 2 * PI, notch = 1 - .17 * Pow(Max(0, 1 - Abs(IEEERemainder(a - lobe * PI / 180, 2 * PI)) / .5), 1.3);
            double r = v * notch, z = deep * r * Cos(a), y = tall * r * Sin(a);
            double flute = .0020 * Flute(a * 12 / (2 * PI)) * Smooth(.2, .5, v) * Smooth(1, .85, v);
            return V(at.X - .012 * v * v + .0045 * Bell(v, .35) + flute + .9 * Rolled((1 - v) * (tall + deep) / 2), at.Y + y, at.Z + z);
        }, Steel, closed: true);

    public static void Leg(Smith smith)
    {
        var leg = Anatomy.Leg;
        smith.Wrap("leg_cuisse.L", leg, v => (-98, 158), _ => .574, phi => .862 + .048 * Smooth(0, 95, phi), (phi, y, v) =>
            .0110 + .0062 * Pow(Max(0, 1 - Abs(phi - 6) / 10), 1.25) + .0032 * Flute((phi - 6) / 16) * Smooth(.50, .78, v) * Smooth(1, .92, v) * Smooth(72, 50, Abs(phi - 6)) * Smooth(6, 18, Abs(phi - 6)), 97, 34, .8, 1, 1);
        smith.Bind("leg_cuisse.L", "thigh.L");
        foreach (var (at, n) in ((double, int)[])[(.800, 0), (.655, 1)])
        {
            smith.Wrap($"leather_thigh{n}.L", leg, _ => (142, 278), _ => at - .012, _ => at + .012, (phi, y, v) => .0100, 33, 6, 0, 0, 0, .0030);
            smith.Bind($"leather_thigh{n}.L", "thigh.L");
        }
        double Cap(double phi) => Smooth(105, 35, Abs(phi - 4));
        smith.Wrap("leg_kneeup.L", leg, _ => (-104, 116), _ => .556, _ => .606, (phi, y, v) => .0142 + .0040 * (1 - v) + .004 * Cap(phi), 57, 8, 0, .9);
        smith.Bind("leg_kneeup.L", "thigh.L", "knee.L", .5);
        smith.Wrap("leg_kneelow.L", leg, _ => (-104, 116), _ => .418, _ => .472, (phi, y, v) => .0150 + .0040 * v + .004 * Cap(phi), 57, 8, .9, 0);
        smith.Bind("leg_kneelow.L", "knee.L", "shin.L", .5);
        smith.Wrap("leg_poleyn.L", leg, _ => (-110, 122), _ => .452, _ => .580,
            (phi, y, v) => .0200 + (.0200 * Bell(y - .518, .034) + .009 * Pow(Max(0, 1 - Abs(phi - 4) / 13), 1.2) + .005 * Pow(Max(0, 1 - Abs(y - .518) / .018), 1.2)) * Cap(phi), 81, 26, 1, 1, 1);
        smith.Bind("leg_poleyn.L", "knee.L");
        Fan(smith, "leg_wing.L", (.100 + .097, .518, -.014), .060, .050, 180);
        smith.Bind("leg_wing.L", "knee.L");
        smith.Tube("leg_greave.L", leg, _ => .118, phi => .452 - .055 * Smooth(70, 150, Near(phi, 0)), (phi, y, v) =>
            .0095 + .0058 * Pow(Max(0, 1 - Near(phi, 0) / 12), 1.25) * Smooth(1, .9, v) + .0060 * Smooth(.10, 0, v) + .0020 * Pow(Max(0, 1 - Near(phi, 90) / 3), 1) + .0020 * Pow(Max(0, 1 - Near(phi, 270) / 3), 1)
            + .0042 * Pow(Max(0, 1 - Near(phi, 180) / 14), 1.25) * Smooth(.12, .30, v) * Smooth(1, .9, v), 89, 36);
        smith.Bind("leg_greave.L", "shin.L");

        // Two lames let the ankle bend between the greave and the foot.
        smith.Wrap("leg_ankle0.L", leg, _ => (-128, 128), _ => .084, _ => .134, (phi, y, v) => .0088 + .0050 * (1 - v) + .0070 * (1 - v) * Smooth(70, 0, Abs(phi)), 49, 10, .8, 0);
        smith.Bind("leg_ankle0.L", "shin.L", "foot.L", .35);
        smith.Wrap("leg_ankle1.L", leg, _ => (-124, 124), _ => .058, _ => .102, (phi, y, v) => .0092 + .0090 * (1 - v) + (.0060 + .0190 * (1 - v)) * Smooth(75, 0, Abs(phi)), 49, 10, .8, 0);
        smith.Bind("leg_ankle1.L", "shin.L", "foot.L", .70);

        // ---- foot: ten lames from the ankle to a moderate point.
        var wide = new Curve((-.09, .034), (-.05, .042), (0, .042), (.06, .046), (.12, .051), (.17, .046), (.205, .034), (.245, .014));
        var tall = new Curve((-.09, .100), (-.03, .118), (0, .118), (.035, .104), (.07, .088), (.11, .072), (.15, .058), (.19, .045), (.225, .031), (.245, .022));
        P Foot(double z, double a, double push)
        {
            double t = a * PI / 180, tip = Sqrt(Max(.004, 1 - Pow(Max(0, z - .205) / .0405, 2))), w = (wide.At(z) + push) * tip, h = (tall.At(z) + push) * tip, s = Sin(t), c = Cos(t);
            return V(.100 + w * CopySign(Pow(Abs(s), .80), s), .004 + h * Pow(Max(0, c), .75), z);
        }
        const int Lames = 10;
        for (int k = 0; k < Lames; k++)
        {
            double from = -.036 + .0245 * k, to = k == Lames - 1 ? .2445 : from + .0375; int lame = k;
            smith.Plate($"leg_sabaton{k}.L", 41, k == Lames - 1 ? [.. Rows.Even(22).Select(v => 1 - Pow(1 - v, 1.5))] : Rows.Edged(9), (u, v) =>
            {
                double a = -90 + 180 * u, z = from + (to - from) * v;
                // Every lame tucks under the one behind it.
                return Foot(z, a, .0060 + .0032 * v - .0022 * (1 - v) + .0045 * Pow(Max(0, 1 - Abs(a) / 13), 1.2) + (lame == Lames - 1 ? 0 : .7) * Rolled(to - z));
            }, Steel);
            smith.Bind($"leg_sabaton{k}.L", "foot.L", "toe.L", Clamp((from + .010 - .100) / .045, 0, 1));
        }
        smith.Plate("leg_heel.L", 49, Rows.Edged(12), (u, v) =>
        {
            double a = (92 + 176 * u) * PI / 180, y = .006 + .118 * v, r = 1 + .06 * v * v;
            return V(.100 + (.0485 - .003 * v) * Sin(a) * r, y, -.022 + (.060 - .010 * v + .006 * Bell(v, .4)) * Cos(a) * r);
        }, Steel);
        smith.Bind("leg_heel.L", "foot.L");
        // Spurs, because once he rode: a yoke around the heel, a neck, a star that turns, and a strap over the instep.
        smith.Wire("brass_spur.L", 48, .0034, (.100, -.020), t =>
        {
            double k = 2 * t - 1, a = (180 + 90 * Clamp(k * 1.35, -1, 1)) * PI / 180, ahead = Max(0, Abs(k) - 1 / 1.35) * .150; return V(.100 + .0560 * Sin(a) - .010 * k * ahead / .04, .086 - .16 * ahead, -.020 + .0700 * Cos(a) + ahead);
        });
        smith.Wire("brass_spurneck.L", 14, .0036, (.100, .2), t => V(.100, .084 + .020 * t * t, -.088 - .044 * t));
        smith.Add("brass_rowel.L", "union([box(0.0018,0.0370,0.0058) | rot(i*45,0,0) for i in range(4)] + [cyl(0.0068,0.0040,segs=20) | rot(0,90,0)]) | move(0.100,0.139,0.105)", 30);
        smith.Plate("leather_spur.L", 9, Rows.Even(36), (u, v) => Foot(.022 + (u - .5) * .017, -84 + 168 * v, .0150 + .0010 * Sin(PI * u)), .0024);
        var clasp = Foot(.022, 62, .0185); smith.Add("brass_spurclasp.L", $"box(0.0200,0.0220,0.0034) | cut(box(0.0125,0.0140,0.02)) | bevel(\"sharp\",0.0008) | rot(0,62,0) | move({Smith.N(clasp.X)},{Smith.N(clasp.Y)},{Smith.N(clasp.Z)})", 34);
        foreach (string part in (string[])["brass_spur.L", "brass_spurneck.L", "brass_rowel.L", "leather_spur.L", "brass_spurclasp.L"]) smith.Bind(part, "foot.L");
        // The greave opens at the inner side of the calf and is shut with two straps, and it turns on two hinges at the outer side.
        foreach (var (at, n) in ((double, int)[])[(.335, 0), (.190, 1)])
        {
            smith.Wrap($"leather_calf{n}.L", leg, _ => (196, 300), _ => at - .0085, _ => at + .0085, (phi, y, v) => .0142 + .0042 * Pow(Max(0, 1 - Near(phi, 180) / 14), 1.25), 33, 5, 0, 0, 0, .0026); smith.Bind($"leather_calf{n}.L", "shin.L");
            var buckle = leg.At(at, 232, .0180); var o = leg.At(at, 232, .0280); double turn = Atan2(o.X - buckle.X, -(o.Y - buckle.Y)) * 180 / PI;
            smith.Add($"brass_calf{n}.L", $"box(0.0200,0.0038,0.0225) | cut(box(0.0130,0.02,0.0145)) | bevel(\"sharp\",0.0008) | rot(0,0,{Smith.N(turn)}) | move({Smith.N(buckle.X)},{Smith.N(buckle.Y)},{Smith.N(buckle.Z)})", 34); smith.Bind($"brass_calf{n}.L", "shin.L");
            var pin = leg.At(at, 98, .0135); smith.Add($"steel_hinge{n}.L", $"union([cyl(0.0040,0.0300,segs=20), box(0.0030,0.0260,0.0200) | move(-0.0012,0,0)]) | bevel(\"sharp\",0.0006) | move({Smith.N(pin.X)},{Smith.N(pin.Y)},{Smith.N(pin.Z)})", 34); smith.Bind($"steel_hinge{n}.L", "shin.L");
        }
        smith.Plate("leather_sole.L", 33, [.. Rows.Even(18)], (u, v) =>
        {
            double z = -.082 + .316 * v, w = (wide.At(z) + .004) * Sqrt(Max(.02, 1 - Pow(Max(0, z - .195) / .042, 2))); return V(.100 + (2 * u - 1) * w * (v < .04 ? .75 : 1), .0045 + .010 * Smooth(.20, .24, z), z);
        }, .009);
        smith.Bind("leather_sole.L", "foot.L", "toe.L", 0);
    }
}
