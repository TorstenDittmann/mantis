using MantisProject;
using static System.Math;
using static Shaping;
using Vec = System.Numerics.Vector3;

/// <summary>
/// Radu Corvane, whose name is a raven's: a mask with a beak and no eyes, a crown of upright feathers, and wings of steel that lie folded over his
/// shoulders, his breast and his hips. Under them he wears the harness his smith made for all his knights, in black.
/// </summary>
static class Lord
{
    static Vec G(double x, double y, double z) => new((float)x, (float)y, (float)z);
    /// <summary>The man is narrower in the waist than his knights.</summary>
    static double Waist(double y) => 1 - .11 * Bell(y - 1.10, .115);
    public static readonly Flesh.Build Build = new(p => p with { X = p.X * (float)(Abs(p.X) < .20 ? Waist(p.Y) : 1), Z = p.Z * (float)(Abs(p.X) < .20 ? Waist(p.Y) : 1) }, .615f, (piece, p) => piece == "body_skirt" ? "cloth" : Flesh.Cover(piece, p));

    static readonly Limb Shell = new(new((0, 0), (3, 0)), new((.90, -.002), (1.10, 0), (1.35, -.006), (1.52, -.014)),
        new((1.03, .112), (1.09, .108), (1.16, .124), (1.25, .149), (1.33, .162), (1.41, .150), (1.47, .124), (1.53, .098)),
        new((1.03, .109), (1.09, .103), (1.16, .114), (1.25, .131), (1.33, .146), (1.41, .148), (1.47, .134), (1.53, .110)),
        new((1.03, .142), (1.09, .134), (1.16, .146), (1.25, .169), (1.33, .185), (1.41, .190), (1.47, .172), (1.53, .142)),
        new((1.03, .142), (1.09, .134), (1.16, .146), (1.25, .169), (1.33, .185), (1.41, .190), (1.47, .172), (1.53, .142)));

    /// <summary>A place on a limb for feathers: metres along a direction that leans by <paramref name="lean"/> degrees from straight down, metres across it, metres above.</summary>
    static Func<double, double, double, P> On(Limb limb, double y, double phi, double lean, double push) => (l, m, h) =>
    {
        double t = lean * PI / 180, down = l * Cos(t) - m * Sin(t), around = l * Sin(t) + m * Cos(t); return limb.At(y - down, phi + around / limb.Radius(y) * 180 / PI, push + h);
    };

    public static void Mask(Smith smith)
    {
        var ear = (Y: 1.716, Z: .008); const double Half = .0935;
        // Metres forward and up from the axis through the ears, wrapped to the sides.
        P Wrap(double lambda, double forward, double up, double width, double full) { double s = Sin(lambda), fall = Pow(.08 + .92 * Max(0, Cos(lambda)), full); return V(width * CopySign(Pow(Abs(s), .94), s), ear.Y + up * fall, ear.Z + forward * fall); }
        var skull = new Curve((10, .118), (30, .122), (45, .128), (70, .138), (95, .148), (120, .154), (150, .150), (180, .139), (200, .131), (222, .129));
        P Skull(double lambda, double psi, double push)
        {
            double r = skull.At(psi) + push, a = psi * PI / 180; return Wrap(lambda, r * Cos(a), r * Sin(a), Half, .80);
        }
        // The skull is combed back in long ridges, like the feathers of a wet bird.
        smith.Plate("helm_skull", 161, Rows.Even(56), (u, v) =>
        {
            double lambda = (u * 2 - 1) * 1.535, psi = 34 + (219 - 34) * v, side = Abs(lambda);
            double comb = .0100 * Pow(Max(0, 1 - side / .10), 1.25) * Smooth(40, 78, psi), ridges = .0046 * Flute(side * 6.4 + .5 * Smooth(60, 219, psi)) * Smooth(48, 100, psi) * Smooth(.12, .22, side) * Smooth(1.42, 1.15, side);
            return Skull(lambda, psi, comb + ridges + Rolled((219 - psi) * PI / 180 * .13 * Cos(lambda) + .0004) * Smooth(1.45, 1.1, side));
        }, .0016);

        // The mask. Its middle line runs down a beak, its sides lie on the cheeks. Where the eyes would be there is only a frown.
        var faceR = new Curve((-80, .118), (-66, .124), (-50, .131), (-30, .136), (-10, .137), (10, .136), (30, .1345), (52, .1335));
        var beakF = new Curve((0, .082), (.10, .106), (.20, .127), (.30, .152), (.40, .180), (.50, .206), (.58, .224), (.64, .232), (.68, .231), (.700, .224), (.73, .201), (.78, .163), (.84, .124), (.90, .090), (1, .0205));
        var beakU = new Curve((0, .105), (.10, .083), (.20, .058), (.30, .034), (.40, .012), (.50, -.014), (.58, -.044), (.64, -.078), (.68, -.106), (.700, -.109), (.73, -.106), (.78, -.103), (.84, -.104), (.90, -.108), (1, -.116));
        var broad = new Curve((0, .62), (.20, .50), (.35, .42), (.50, .34), (.64, .22), (.70, .20), (.78, .30), (.88, .42), (1, .6));
        P Face(double lambda, double v, double push)
        {
            double s = Abs(Sin(lambda)), psi = (52 - 132 * v) * PI / 180, r = faceR.At(psi * 180 / PI), k = Pow(Max(0, 1 - s / broad.At(v)), 1.18);
            double f = r * Cos(psi), g = r * Sin(psi); f += (beakF.At(v) - f) * k; g += (beakU.At(v) - g) * k;
            double l = Sqrt(f * f + g * g), brow = .405 - .30 * (s - .30), d = v - brow, over = Smooth(.12, .30, s) * Smooth(1, .90, s);
            // The brow juts out and casts a shadow over the blank steel below it.
            double frown = over * (.0125 * (d < 0 ? Pow(Smooth(-.17, 0, d), 1.5) : 1 - Smooth(0, .045, d)) - .0105 * Bell(d - .105, .070) * Smooth(1, .80, s));
            // From the corner of the beak the feathers of the cheek sweep back.
            double fan = (d - .17) / (.22 + 1.1 * s), cheek = .0032 * Flute(fan * 8.5) * Smooth(.17, .26, d) * Smooth(.30, .55, s) * Smooth(1, .90, s) * Smooth(1, .93, v), corner = .0035 * Pow(Max(0, 1 - Abs(d - .165) / .02), 1.2) * Smooth(.16, .30, s) * Smooth(.80, .50, s);
            double edge = (Rolled(v * .30) + Rolled((1 - v) * .30)) * Smooth(1.48, 1.1, Abs(lambda)); push += frown + cheek - corner + edge + .0050; return Wrap(lambda, f + push * f / l, g + push * g / l, Half + .0060, .72);
        }
        smith.Plate("helm_mask", 161, [.. Rows.Even(76).Select(t => t - .055 * Sin(2 * PI * t) * .55).Select(t => Clamp(t, 0, 1))], (u, v) =>
        {
            // Closer columns along the beak.
            double t = 2 * u - 1; return Face((.62 * t + .38 * t * t * t) * 1.52, v, 0);
        }, .0011, " | cut([" + string.Join(",", new[] { -1, 1 }.SelectMany(side => Enumerable.Range(0, 1).Select(k => { var a = Face(side * .100, .40, 0); return $"box(0.0026,0.05,0.0150) | bevel(all,0.0012,segs=2) | rot(30,{14 * side},{side * 40}) | move({Smith.N(a.X)},{Smith.N(a.Y)},{Smith.N(a.Z)})"; }))) + "])");
        foreach (string part in (string[])["helm_skull", "helm_mask"]) smith.Bind(part, "head");
        // The pivots of the mask are hidden under two round shields with a raven's claw of three ridges.
        foreach (int side in (int[])[-1, 1])
        {
            string k = side < 0 ? "R" : "L", turn = $" | rot(0,{90 * side},0) | move({Smith.N(side * .0925)},{Smith.N(-ear.Z)},{Smith.N(ear.Y)})";
            smith.Add($"helm_boss{k}", "revolve([(0,0),(0.025,0),(0.0262,0.0018),(0.0258,0.0040),(0.0238,0.0052),(0.0215,0.0040),(0.0170,0.0050),(0.0110,0.0086),(0,0.0100)],segs=72)" + turn, 36); smith.Bind($"helm_boss{k}", "head");
            smith.Add($"brass_boss{k}", "revolve([(0.0212,0.0030),(0.0232,0.0036),(0.0240,0.0056),(0.0232,0.0070),(0.0216,0.0066),(0.0208,0.0048)],segs=72)" + turn, 60); smith.Bind($"brass_boss{k}", "head");
        }

        // The crown: a ring that holds the mask to the skull and thirteen feathers standing in it.
        P Ring(double phi, double up, double push)
        {
            double a = phi * PI / 180, s = Sin(a), c = Cos(a); return V((.0905 + push) * CopySign(Pow(Abs(s), .92), s), ear.Y + .082 + .010 * (1 - c) + up, ear.Z + ((c > 0 ? .1165 : .1330) + push) * c);
        }
        smith.Plate("brass_crown", 120, Rows.Edged(10), (u, v) => { double phi = u * 360 * 119 / 120, up = -.0105 + .0210 * v; return Ring(phi, up, .0010 + .0040 * v + .0022 * Bell(v - .5, .16) + .9 * Rolled((.5 - Abs(v - .5)) * .021)); }, .0016, closed: true);
        smith.Bind("brass_crown", "head");
        for (int k = 0; k < 13; k++)
        {
            double phi = k * 360.0 / 13, front = .5 + .5 * Cos(phi * PI / 180); var foot = Ring(phi, .002, .0035); var above = Ring(phi, .002, .03);
            var outward = G(above.X - foot.X, 0, -(above.Y - foot.Y)); var at = G(foot.X, foot.Z, -foot.Y); bool tall = k % 2 == 0;
            smith.Quill($"gilt_crown{k}", (tall ? .112 : .066) + (tall ? .052 : .016) * front, tall ? .0290 : .0240, .012, at, G(0, 1, 0) + Vec.Normalize(outward) * (float)(.13 + .10 * (1 - front)), outward); smith.Bind($"gilt_crown{k}", "head");
        }

        // Hackles over the nape, in three rows that slide over each other.
        for (int row = 0; row < 3; row++)
        {
            int count = 9 + row % 2; for (int k = 0; k < count; k++)
            {
                double phi = 180 + (k - (count - 1) / 2.0) * (row == 0 ? 17.5 : 18.5), a = phi * PI / 180, side = .0885 - .006 * row, back = .122 - .006 * row; float lean = (float)(.16 + .10 * row);
                var outward = G(Sin(a), 0, Cos(a)); var at = G(side * Sin(a), 1.688 - .040 * row, -.002 + back * Cos(a)); string name = $"vane_hackle{row}_{k}";
                smith.Quill(name, .098 + .008 * row, .041, .016, at, G(0, -1, 0) + outward * lean, outward); smith.Bind(name, "head", "neck", row switch { 0 => .1, 1 => .45, _ => .85 });
            }
        }
        // The throat: five lames from the chin to the breastbone.
        var half = new Curve((1.52, .118), (1.55, .096), (1.58, .082), (1.61, .0765), (1.65, .0790), (1.70, .086)); var front2 = new Curve((1.52, .124), (1.55, .104), (1.58, .091), (1.61, .0870), (1.65, .0930), (1.70, .104)); var back2 = new Curve((1.52, .130), (1.55, .114), (1.58, .102), (1.61, .0970), (1.65, .0980), (1.70, .102));
        for (int k = 0; k < 5; k++)
        {
            int lame = k; smith.Plate($"gorget_lame{lame}", 96, Rows.Edged(12), (u, v) =>
            {
                double phi = u * 2 * PI * 95 / 96, wrap = phi > PI ? phi - 2 * PI : phi, low = 1.625 - .0215 * lame - .012 * Pow(Max(0, 1 - Abs(wrap) / .8), 1.4), y = low + .034 * v, c = Cos(phi), push = .0042 + .0045 * (1 - v) + Rolled(y - low);
                return V((half.At(y) + push) * Sin(phi), y, -.006 + ((c > 0 ? front2 : back2).At(y) * (1 + .09 * Pow(Max(0, 1 - Abs(wrap) / .4), 1.3)) + push) * c);
            }, .0014, closed: true);
            smith.Bind($"gorget_lame{lame}", lame < 2 ? "neck" : "chest", lame < 2 ? "head" : "neck", lame switch { 0 => .5, 1 => .2, 2 => .5, 3 => .2, _ => 0 });
        }
        smith.Add("cloth_cap", $"sphere(1,segs=48,rings=32) | scale(0.082,0.096,0.112) | move(0,{Smith.N(-.002)},1.738)", 60); smith.Bind("cloth_cap", "head");
    }

    public static void Trunk(Smith smith)
    {
        var hole = new Curve((0, 90), (.40, 88), (.58, 74), (.78, 59), (1, 50));
        // The breast swells from a narrow waist. Its ridges open upwards like the quills of a wing.
        smith.Wrap("trunk_breast", Shell, v => (-hole.At(v), hole.At(v)), _ => 1.118, phi => 1.486 + .024 * Smooth(12, 46, Abs(phi)), (phi, y, v) =>
        {
            double fan = Atan2(phi * PI / 180 * .15, y - .96); return .0120 * Pow(Max(0, 1 - Abs(phi) / 11), 1.25) * Smooth(1.50, 1.42, y) + .0044 * Flute(fan * 10.5) * Smooth(1.125, 1.17, y) * Smooth(1.44, 1.38, y) * Smooth(.80, .62, Abs(fan)) * Smooth(.05, .12, Abs(fan));
        }, 161, 44, 0, 1, 1);
        smith.Bind("trunk_breast", "chest");
        double Peak(double phi) => 1.168 + .125 * Pow(Max(0, 1 - Abs(phi) / 30), 1.5) + .022 * Bell(Abs(phi) - 50, 14);
        smith.Wrap("trunk_plackart", Shell, _ => (-88, 88), _ => 1.052, Peak, (phi, y, v) =>
        {
            double fan = Atan2(phi * PI / 180 * .13, y - .985); return .0048 + .0130 * Pow(Max(0, 1 - Abs(phi) / 11), 1.25) + .0038 * Flute(fan * 9) * Smooth(.02, .10, v) * Smooth(1, .86, v) * Smooth(1.10, .80, Abs(fan)) + .0085 * Smooth(1.080, 1.052, y);
        }, 145, 32, .8, 1, 0);
        smith.Bind("trunk_plackart", "belly", "chest", .45);
        smith.Wire("brass_plackart", 120, .0021, (0, 0), t => { double phi = -86 + 172 * t; return Shell.At(Peak(phi) - .0065, phi, .0076 + .0130 * Pow(Max(0, 1 - Abs(phi) / 11), 1.25)); }); smith.Bind("brass_plackart", "belly", "chest", .45);
        smith.Wire("brass_neckline", 100, .0024, (0, 0), t => { double phi = -48 + 96 * t; return Shell.At(1.481 + .024 * Smooth(12, 46, Abs(phi)), phi, .0050); }); smith.Bind("brass_neckline", "chest");
        smith.Wrap("trunk_back", Shell, v => (180 - 1.04 * hole.At(v) - 3, 180 + 1.04 * hole.At(v) + 3), _ => 1.056, phi => 1.488 + .018 * Smooth(150, 135, Harness.Near(phi, 0)), (phi, y, v) =>
        {
            double off = Harness.Near(phi, 180); return -.0028 * Smooth(62, 84, off) + .0070 * Bell(off - 32, 17) * Bell(y - 1.375, .075) - .0055 * Bell(off, 9) * Smooth(1.05, 1.2, y) + .0030 * Flute(off / 11) * Smooth(1.33, 1.16, y) * Smooth(1.06, 1.09, y) * Smooth(76, 50, off) + .0075 * Smooth(1.085, 1.056, y);
        }, 97, 32, .8, 1, 1);
        smith.Bind("trunk_back", "chest");
        // Four hoops at the waist, then the feathers of the hips begin.
        var skirt = new Limb(new((0, 0), (3, 0)), new((.80, -.004), (1.10, 0)), new((.86, .172), (.95, .150), (1.02, .127), (1.08, .113)), new((.86, .178), (.95, .158), (1.02, .130), (1.08, .108)), new((.86, .216), (.95, .194), (1.02, .162), (1.08, .140)), new((.86, .216), (.95, .194), (1.02, .162), (1.08, .140)));
        for (int k = 0; k < 4; k++)
        {
            double top = 1.080 - .0350 * k; smith.Tube($"trunk_fauld{k}", skirt, phi => top - .0530 - .0170 * Pow(Max(0, 1 - Harness.Near(phi, 0) / 24), 1.5) - .005 * Bell(Harness.Near(phi, 0) - 62, 12), _ => top,
                (phi, y, v) => .0088 * (1 - v) - .0058 * v + .0050 * Pow(Max(0, 1 - Harness.Near(phi, 0) / 9), 1.25), 129, 12, .85, 0);
            smith.Bind($"trunk_fauld{k}", k < 2 ? "belly" : "spine", k < 2 ? "spine" : "hips", k switch { 0 => .25, 1 => .75, 2 => .35, _ => .8 });
        }
        // Long feathers fall from the belt like the skirts of a coat, short ones over long ones, and grow into a tail behind him.
        for (int row = 0; row < 4; row++)
        {
            const int Count = 10; for (int k = 0; k < Count; k++)
            {
                double phi = 10 + (k + (row % 2 == 0 ? .5 : .02)) * 170.0 / Count, y = .964 - .018 * row, back = Smooth(90, 165, phi), l = .135 + .088 * row + (.050 + .055 * row) * Smooth(20, 110, phi) + .020 * row * back; string name = $"vane_hip{row}_{k}.L";
                smith.Quill(name, l, .066 - .003 * row, .004 + .004 * row + .030 * back, On(skirt, y, phi, 0, .0185 - .0046 * row)); bool front = phi < 118;
                smith.Bind(name, front ? "tasset.L" : "hips", front ? "hips" : "thigh.L", front ? .08 + .45 * Smooth(50, 118, phi) : .42 * back);
            }
        }
        // A belt of plaques, and a raven's skull where it closes.
        smith.Tube("leather_belt", skirt, _ => .944, _ => .972, (phi, y, v) => .0215, 97, 5, 0, 0, .0030); smith.Bind("leather_belt", "hips");
        for (int k = 0; k < 9; k++)
        {
            double phi = 11 + (k + .5) * 18.4; var at = skirt.At(.958, phi, .0245); double turn = Atan2(at.X, -at.Y) * 180 / PI; string name = $"brass_plaque{k}.L";
            smith.Add(name, $"revolve([(0,0.0046),(0.0040,0.0040),(0.0062,0.0018),(0.0088,0.0022),(0.0112,0.0028),(0.0122,0.0012),(0.0122,-0.0008),(0,-0.0008)],segs=6) | rot(0,0,30) | rot(90,0,{Smith.N(turn)}) | move({Smith.N(at.X)},{Smith.N(at.Y)},{Smith.N(at.Z)})", 30); smith.Bind(name, "hips");
        }
    }

    public static void Wings(Smith smith)
    {
        // Folded over the breast: rows of feathers from the collar outwards, above the ridges of the plate.
        for (int row = 0; row < 4; row++)
        {
            int count = row switch { 0 => 5, 1 => 5, 2 => 4, _ => 3 }; for (int k = 0; k < count; k++)
            {
                double phi = 6 + (k + (row % 2) * .5) * 11.5, y = 1.484 + .022 * Smooth(12, 46, phi) - .034 * row - .012 * k * (row > 0 ? .5 : 0); string name = $"vane_breast{row}_{k}.L";
                smith.Quill(name, .092 + .012 * row + .004 * k, .040, .007, On(Shell, y, phi, 6 + 9 * k, .0190 - .0036 * row + .0040 * Smooth(14, 0, phi))); smith.Bind(name, "chest");
            }
        }
        // Folded over the shoulder: four rows down the arm. The first ones stand off like the wrist of a wing.
        for (int row = 0; row < 5; row++)
        {
            int count = 7 + (row + 1) % 2; double from = row switch { 0 => .030, 1 => .078, 2 => .126, 3 => .176, _ => .232 }, l = row switch { 0 => .150, 1 => .150, 2 => .142, 3 => .134, _ => .128 }, lift = row switch { 0 => .062, 1 => .046, 2 => .034, 3 => .026, _ => .016 };
            for (int k = 0; k < count; k++)
            {
                double a = (k - (count - 1) / 2.0) * 21.5; string name = $"vane_shoulder{row}_{k}.L"; int r = row;
                smith.Quill(name, l, .049, lift, (x, m, h) => { double s = from + x, wide = Max(.055, Way.Deep(from) + .02); return Way.Shoulder(s, a * (1 + .10 * x / l) + m / wide * 180 / PI, .0135 + h); });
                smith.Bind(name, "cop.L", "lame.L", row switch { 0 or 1 => 0, 2 => .1, 3 => .35, _ => .75 });
            }
        }
        // Three long quills sweep out over the shoulder.
        for (int k = 0; k < 4; k++)
        {
            string name = $"vane_pinion{k}.L"; double a = -34 + 24 * k; var foot = Way.Shoulder(.050, a, .016); var at = G(foot.X, foot.Z, -foot.Y);
            smith.Quill(name, .205 - .018 * Abs(k - 1), .046, .030, at, G(1, .50 - .05 * k, -.42 + .20 * k), G(-.25, 1, .1), 0); smith.Bind(name, "cop.L");
        }
        // They rise behind his neck like a collar.
        for (int row = 0; row < 2; row++)
        {
            int count = 11 - row; for (int k = 0; k < count; k++)
            {
                double off = (k - (count - 1) / 2.0) / ((count - 1) / 2.0), phi = 180 + off * (84 - 6 * row), a = phi * PI / 180; var outward = G(Sin(a), 0, Cos(a) * .85); string name = $"vane_collar{row}_{k}";
                var at = G((.128 + .010 * row) * Sin(a), 1.470 - .020 * row, -.012 + (.112 + .012 * row) * Cos(a)); smith.Quill(name, .330 - .080 * row + .045 * Bell(Abs(off) - .60, .30), .060, .075, at, G(0, 1, 0) + outward * (float)(.30 + .20 * row), outward); smith.Bind(name, "chest");
            }
        }
        // Two clasps hold the cloak, and a chain runs between them.
        P Hang(double t) => Shell.At(1.462 - .075 * Sin(PI * t), -37 + 74 * t, .036 + .004 * Sin(PI * t));
        foreach (int side in (int[])[-1, 1])
        {
            var at = Shell.At(1.468, 38 * side, .036); string name = side < 0 ? "brass_claspR" : "brass_claspL", bird = side < 0 ? "steel_claspR" : "steel_claspL", turn = $" | rot(72,0,{Smith.N(38 * side)}) | move({Smith.N(at.X)},{Smith.N(at.Y)},{Smith.N(at.Z)})";
            smith.Add(name, "revolve([(0,-0.002),(0.0235,-0.002),(0.0250,0.0004),(0.0238,0.0030),(0.0212,0.0024),(0.0192,0.0044),(0.0166,0.0050),(0.0150,0.0030),(0,0.0030)],segs=64) | cut([cyl(0.0022,0.02,segs=12) | move(0,0.0248,0.002) | rot(0,0,i*20) for i in range(18)])" + turn, 36);
            smith.Add(bird, "revolve([(0,0.0020),(0.0142,0.0020),(0.0138,0.0052),(0.0100,0.0090),(0.0050,0.0110),(0,0.0116)],segs=8)" + turn, 26); smith.Bind(name, "chest"); smith.Bind(bird, "chest");
        }
        var links = new List<string>();
        for (int k = 0; k < 25; k++)
        {
            double t = (k + .5) / 25; var p = Hang(t); var a = Hang(t - .01); var b = Hang(t + .01); double yaw = Atan2(b.Y - a.Y, b.X - a.X) * 180 / PI, pitch = -Atan2(b.Z - a.Z, Sqrt(Pow(b.X - a.X, 2) + Pow(b.Y - a.Y, 2))) * 180 / PI;
            links.Add($"torus(0.0046,0.0012,segs=16,rings=8) | scale(1.45,1,1) | rot({(k % 2 == 0 ? 78 : 12)},0,0) | rot(0,{Smith.N(pitch)},{Smith.N(yaw)}) | move({Smith.N(p.X)},{Smith.N(p.Y)},{Smith.N(p.Z)})");
        }
        smith.Add("brass_chain", "[" + string.Join(",", links) + "]", 60); smith.Bind("brass_chain", "chest");
    }

    public static void Limbs(Smith smith)
    {
        // What his smith made for all the knights, without their shoulders' lames and the fans at elbow and knee.
        Harness.Arm(smith); Harness.Leg(smith); smith.Drop("brass_spur", "brass_rowel", "leather_spur", "arm_besagew", "arm_couterwing", "leg_wing", "arm_spaudler0", "arm_spaudler1", "arm_spaudler2");
        // The forearms carry the long feathers of a wing.
        for (int k = 0; k < 4; k++)
        {
            string name = $"vane_forearm{k}.L"; double y = .985 + .034 * k; var foot = Anatomy.Arm.At(y, 112 + 6 * k, .0150); var at = G(foot.X, foot.Z, -foot.Y);
            smith.Quill(name, .135 + .012 * k, .040, .016, at, G(.20, 1, -.34), G(.85, .1, -.55), -.010); smith.Bind(name, "forearm.L");
        }
        for (int k = 0; k < 3; k++)
        {
            string name = $"vane_elbow{k}.L"; smith.Quill(name, .120 - .020 * Abs(k - 1), .040, .012, G(.195 + .010 * (k - 1), 1.195 + .012 * (1 - k), -.080), G(.32 * (k - 1) + .18, .10 + .42 * (1 - k), -1), G(.4, 1, 0)); smith.Bind(name, "couter.L");
            name = $"vane_knee{k}.L"; smith.Quill(name, .105 - .020 * Abs(k - 1), .040, .014, G(.100 + .030 * (k - 1), .548, .070 - .010 * Abs(k - 1)), G(.34 * (k - 1), 1, .42), G(.3 * (k - 1), -.2, 1)); smith.Bind(name, "knee.L");
            name = $"vane_heel{k}.L"; smith.Quill(name, .092 - .012 * k, .032, .012, G(.100, .300 - .052 * k, -.080 + .010 * k), G(0, .74, -1), G(0, 1, .6)); smith.Bind(name, "shin.L");
        }
        // Talons on the feet and on the knuckles.
        void Talon(string name, Vec at, Vec along, Vec down, double l, double r, string bone, string other, double share)
        {
            var d = Vec.Normalize(along); var n = Vec.Normalize(down - d * Vec.Dot(down, d)); var side = Vec.Cross(d, n);
            smith.Plate(name, 14, Rows.Even(14), (u, v) =>
            {
                double a = u * 13 / 14 * 2 * PI, own = Max(.0011, r * Pow(1 - v, .72) * (1 + .18 * Bell(v, .12))); var p = at + d * (float)(l * v) + n * (float)(l * .42 * v * v + own * Cos(a) * .85) + side * (float)(own * Sin(a) * (Cos(a) < 0 ? .8 : 1)); return V(p.X, p.Y, p.Z);
            }, .0004, closed: true); smith.Bind(name, bone, other, share);
        }
        for (int k = 0; k < 3; k++) Talon($"steel_talon{k}.L", G(.100 + .0235 * (k - 1), .026, .205 - .012 * Abs(k - 1)), G(.24 * (k - 1), .06, 1), G(0, -1, 0), .074 - .008 * Abs(k - 1), .0125, "toe.L", "toe.L", 0);
        double[] row = [.0235, .0015, -.0205, -.0415]; foreach (var (z, k) in row.Select((z, k) => (z, k))) Talon($"steel_knuckle{k}.L", G(.232, .866, z), G(.62, -.40, 0), G(-.2, -1, 0), .030, .0062, "hand.L", "hand.L", 0);
    }

    /// <summary>A sabre as long as his leg. Its edge looks toward -Y on the outside of the curve, and the grip has room for two hands.</summary>
    public static void Sabre(Smith smith)
    {
        var at = (X: -.195, Y: .838, Z: -.010); P On(double x, double y, double z) => V(at.X + x, at.Y + y, at.Z + z);
        const double Root = .078, Tip = 1.150; static double Arc(double z) { double t = Clamp((z - .02) / 1.13, 0, 1); return -.006 - .024 * t - .062 * Sin(PI * Pow(t, 1.12)); }
        var wide = new Curve((Root, .0190), (.20, .0175), (.50, .0160), (.76, .0152), (.84, .0172), (.93, .0185), (1.02, .0160), (1.10, .0090), (1.14, .0028), (Tip, .0004)); var deep = new Curve((Root, .0042), (.50, .0034), (.84, .0027), (1.05, .0018), (Tip, .0004));
        // A broad back, a deep hollow and a keen edge. The last third is ground on both sides.
        smith.Solid("blade_sabre", 40, [.. Rows.Even(72).Select(v => Root + (Tip - Root) * (1 - Pow(1 - v, 1.25)))], (u, z) =>
        {
            double turn = u * 2, face = turn < 1 ? 1 : -1, k = turn < 1 ? turn : turn - 1, y = -Cos(PI * (k + (Smooth(0, 1, k) - k) * -.35)) * face, w = wide.At(z), d = deep.At(z), back = Smooth(.86, .74, z);
            double thick = d * (y < 0 ? Pow(Max(0, 1 + y), .80) : (1 - back) * Pow(Max(0, 1 - y), .8) + back * Pow(Max(0, 1 - Pow(y, 10)), .9)), hollow = .0021 * Smooth(.42, .20, Abs(y - .30)) * Smooth(Root, Root + .03, z) * Smooth(.80, .70, z); return (face * (thick - hollow), y * w + Arc(z));
        }, V(at.X, at.Y, at.Z), 30);
        // Two wings are the guard. The one over the edge bends toward the hand, the other toward the point.
        foreach (int side in (int[])[-1, 1]) for (int k = 0; k < 4; k++)
        {
            string name = $"gilt_guard{(side < 0 ? "a" : "b")}{k}"; var foot = G(at.X, at.Y + side * (.010 + .004 * k), at.Z + .070 - .003 * k); smith.Quill(name, .135 - .024 * k, .021, side < 0 ? -.030 : .016, foot, G(0, side, side * (.10 + .24 * k) + (side < 0 ? .16 : 0)), G(0, 0, 1)); smith.Bind(name, "sword");
        }
        smith.Plate("steel_collar", 28, Rows.Even(20), (u, v) => { double a = u * 27 / 28 * 2 * PI, z = .050 + .050 * v, r = Sin(PI * (.12 + .78 * v)); return On(.0145 * r * Cos(a), .0235 * r * Sin(a) + Arc(z), z); }, .0012, closed: true);
        smith.Plate("leather_grip", 40, Rows.Even(150), (u, v) =>
        {
            double a = u * 39 / 40 * 2 * PI, z = -.215 + .272 * v, r = .0140 + .0014 * Smooth(.0, .5, Abs(2 * v - 1)) + .0010 * Bell(z + .083, .004), cord = .0009 * Pow(Abs(Sin(PI * (z / .0085 + a / (2 * PI)))), .6); return On((r + cord) * .84 * Cos(a), (r + cord) * 1.16 * Sin(a), z);
        }, .0016, closed: true);
        smith.Plate("brass_gripwire", 8, Rows.Even(420), (u, v) => { double a = v * 2 * PI * 31, z = -.212 + .264 * v, b = u * 7 / 8 * 2 * PI, r = .0150; return On((r * .84 + .0007 * Cos(b)) * Cos(a), (r * 1.16 + .0007 * Cos(b)) * Sin(a), z + .0007 * Sin(b)); }, .0004, closed: true);
        // The pommel is a raven's head that looks along the edge.
        smith.Plate("brass_pommel", 32, [.. Rows.Even(30).Select(v => .02 + .96 * v)], (u, v) =>
        {
            double a = u * 31 / 32 * 2 * PI, z = -.206 - .058 * v, r = .0205 * Pow(Sin(PI * Pow(v, .72)), .62), s = Sin(a), beak = Pow(Max(0, -s), 7) * .034 * Bell(v - .52, .20), eye = -.0022 * Bell(Abs(Cos(a)) - .86, .10) * Bell(v - .40, .10) * (s < .2 ? 1 : 0);
            return On((r + eye) * .74 * Cos(a) * (1 - .6 * Pow(Max(0, -s), 5) * Bell(v - .52, .25)), (r + eye) * s - beak, z - beak * .22);
        }, .0010, closed: true);
        foreach (string part in (string[])["blade_sabre", "steel_collar", "leather_grip", "brass_gripwire", "brass_pommel"]) smith.Bind(part, "sword");
    }
}
