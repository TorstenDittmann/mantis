using MantisProject;
using static System.Math;
using static Shaping;

/// <summary>What he carries, drawn around the bones that hold it: a hand-and-a-half sword and a shield whose device he scraped off.</summary>
static class Arms
{
    public static void Forge(Smith smith) { Sword(smith); Shield(smith); }

    /// <summary>The blade runs along Z with its edge toward -Y. The middle of the grip is the origin.</summary>
    static void Sword(Smith smith)
    {
        static double Lerp(double a, double b, double t) => a + (b - a) * t;
        var at = (X: -.195, Y: .838, Z: -.010); P On(double x, double y, double z) => V(at.X + x, at.Y + y, at.Z + z);
        const double Root = .088, Tip = .905;
        var wide = new Curve((Root, .0262), (.30, .0238), (.60, .0200), (.78, .0165), (.84, .0135), (.88, .0082), (.90, .0030), (Tip, .0006));
        var deep = new Curve((Root, .0036), (.50, .0030), (.78, .0026), (.88, .0018), (Tip, .0004));
        // One ring of the blade: two hollow-ground faces between two edges, with a fuller for two thirds of its length.
        smith.Solid("blade_sword", 40, [.. Rows.Even(56).Select(v => Root + (Tip - Root) * (1 - Pow(1 - v, 1.35)))], (u, z) =>
        {
            double turn = u * 2, face = turn < 1 ? 1 : -1, k = turn < 1 ? turn : turn - 1, y = -Cos(PI * Lerp(k, Smooth(0, 1, k), -.35)) * face, w = wide.At(z), d = deep.At(z);
            double thick = d * Pow(Max(0, 1 - Pow(Abs(y), 1.25)), .92), fuller = .0016 * Smooth(.42, .22, Abs(y)) * Smooth(Root - .01, Root + .02, z) * Smooth(.66, .56, z); return (face * (thick - fuller), y * w);
        }, V(at.X, at.Y, at.Z));
        // The cross: slender arms that bow toward the point and end in buds.
        smith.Plate("steel_cross", 28, Rows.Even(64), (u, v) =>
        {
            double t = 2 * v - 1, a = Abs(t), y = .108 * t, r = .0062 + .0030 * Smooth(.30, 0, a) + .0052 * Bell(a - .90, .075) - .0006 * Bell(a - .78, .03), end = Sqrt(Max(.004, 1 - Pow(Max(0, a - .92) / .0805, 2)));
            double angle = u * 27 / 28 * 2 * PI, square = Pow(Abs(Cos(angle)), .75) * Sign(Cos(angle)), other = Pow(Abs(Sin(angle)), .75) * Sign(Sin(angle));
            return On(r * end * .80 * square, y, .079 + .020 * t * t + r * end * 1.10 * other);
        }, .0011, closed: true);
        smith.Plate("steel_ecusson", 28, Rows.Even(20), (u, v) =>
        {
            double angle = u * 27 / 28 * 2 * PI, z = .058 + .048 * v, r = Sin(PI * (.10 + .84 * v)); return On(.0125 * r * Cos(angle), .0195 * r * Sin(angle), z);
        }, .0010, closed: true);
        // The grip: cord under leather, a waist where the hand closes, and a ridge between both hands.
        smith.Plate("leather_grip", 40, Rows.Even(120), (u, v) =>
        {
            double angle = u * 39 / 40 * 2 * PI, z = -.106 + .172 * v, r = .0142 + .0016 * Smooth(.0, .5, Abs(2 * v - 1)) + .0014 * Bell(z + .020, .004) + .0013 * Bell(z + .099, .004) + .0013 * Bell(z - .058, .004);
            double cord = .0007 * Pow(Abs(Sin(PI * (z / .0062 + angle / (2 * PI)))), .7); return On((r + cord) * .86 * Cos(angle), (r + cord) * 1.12 * Sin(angle), z);
        }, .0016, closed: true);
        string pommel = $" | rot(0,90,0) | move({Smith.N(at.X)},{Smith.N(-(at.Z - .131))},{Smith.N(at.Y)})";
        smith.Add("steel_pommel", "revolve([(0,-0.0088),(0.0150,-0.0088),(0.0165,-0.0112),(0.0205,-0.0106),(0.0258,-0.0066),(0.0270,-0.0030),(0.0270,0.0030),(0.0258,0.0066),(0.0205,0.0106),(0.0165,0.0112),(0.0150,0.0088),(0,0.0088)],segs=72)" + pommel, 34);
        smith.Add("brass_pommel", "union([revolve([(0,0.0080),(0.0142,0.0080),(0.0142,0.0094),(0.0118,0.0104),(0.0100,0.0096),(0.0040,0.0098),(0,0.0116)],segs=48) | rot(k*180,0,0) for k in range(2)])" + pommel, 40);
        smith.Add("steel_nut", $"revolve([(0,0),(0.0070,0),(0.0066,0.0060),(0.0040,0.0092),(0,0.0100)],segs=24) | rot(90,0,0) | move({Smith.N(at.X)},{Smith.N(-(at.Z - .1565))},{Smith.N(at.Y)})", 34);
        foreach (string part in (string[])["blade_sword", "steel_cross", "steel_ecusson", "leather_grip", "steel_pommel", "brass_pommel", "steel_nut"]) smith.Bind(part, "sword");
    }

    /// <summary>A heater, curved around the body. Its face looks along Z and the forearm crosses its back along X.</summary>
    static void Shield(Smith smith)
    {
        var at = (X: .195, Y: 1.075, Z: -.010); P On(double x, double y, double z) => V(at.X + x, at.Y + y, at.Z + z);
        const double Half = .262, High = .285, Low = -.405;
        static double Bow(double x, double y) => Heater.Deep - x * x / 1.15 - (y - .02) * (y - .02) / 5.2;
        static double Width(double y) { double t = Clamp((.085 - y) / (.085 - Low), 0, 1); return Half * Pow(Max(.0003, 1 - Pow(t, 2.05)), .72); }
        // Wood, then a lining of felt and hide behind it.
        smith.Plate("shield_board", 49, [.. Rows.Even(56).Select(v => 1 - Pow(1 - v, 1.25))], (u, v) =>
        {
            double y0 = High + (Low + .004 - High) * v, x = (2 * u - 1) * Width(y0), y = y0 + .016 * Pow(Abs(2 * u - 1), 2.4) * (1 - v) * Smooth(.5, 0, v); return On(x, y, Bow(x, y));
        }, .0095);
        // The rim: three strips of steel folded over the edge, hammered down and nailed.
        (double X, double Y, double Nx, double Ny) Side(int side, double t)
        {
            (double X, double Y) Along(double t)
            {
                if (side == 0) { double k = 2 * t - 1; return (Half * k, High + .016 * Pow(Abs(k), 2.4)); }
                double y = High + .016 + (Low - High - .016) * t; return ((side == 1 ? 1 : -1) * Width(y), y);
            }
            double c = Clamp(t, .002, .998); var (x, y) = Along(t); var a = Along(c - .002); var b = Along(c + .002); double tx = b.X - a.X, ty = b.Y - a.Y, l = Sqrt(tx * tx + ty * ty) * (side == 2 ? -1 : 1); return (x, y, -ty / l, tx / l);
        }
        for (int k = 0; k < 3; k++)
        {
            int side = k;
            smith.Plate($"steel_rim{k}", 15, side == 0 ? Rows.Even(70) : [.. Rows.Even(110).Select(v => 1 - Pow(1 - v, 1.12))], (u, v) =>
            {
                var (x, y, nx, ny) = Side(side, v); double turn = (u * 2 - 1) * 1.72, reach = Cos(turn) * .0052 - .0092 * Pow(Abs(2 * u - 1), 6) - .0035, lift = Sin(turn) * (.0078 + (side == 0 ? .0009 : 0));
                double hammer = .0004 * Sin(v * 211 + side) + .0003 * Sin(v * 353 + 1.3); x += nx * (reach + hammer); y += ny * (reach + hammer); return On(x, y, Bow(x, y) - .0002 + lift);
            }, .0012);
            smith.Bind($"steel_rim{k}", "shield");
        }
        var nails = new List<string>();
        for (int k = 0; k < 40; k++)
        {
            var (x, y, nx, ny) = k < 10 ? Side(0, (k + .5) / 10) : Side(k < 25 ? 1 : 2, ((k - 10) % 15 + .5) / 15.4); x -= nx * .0092; y -= ny * .0092;
            var p = On(x, y, Bow(x, y) + .0062); nails.Add($"revolve([(0,-0.002),(0.0032,-0.002),(0.0032,0.0006),(0.0024,0.0018),(0,0.0024)],segs=12) | rot(90,0,{Smith.N(Atan(2 * x / 1.15) * 180 / PI)}) | move({Smith.N(p.X)},{Smith.N(p.Y)},{Smith.N(p.Z)})");
        }
        smith.Add("steel_nails", "union([" + string.Join(",", nails) + "])", 45);
        // Two straps for the forearm and a grip for the hand, nailed through the board.
        int strap = 0;
        foreach (var (x, radius, wide) in ((double, double, double)[])[(.066, .070, .036), (-.070, .060, .032)])
        {
            smith.Plate($"leather_strap{strap}", 9, Rows.Even(30), (u, v) =>
            {
                double angle = (v * 2 - 1) * 2.20, reach = radius + .010 * Pow(Abs(2 * v - 1), 3), y = reach * 1.05 * Sin(angle), z = -reach * Cos(angle); double floor = Bow(x, y) - .0068;
                if (Abs(v - .5) > .40) z = floor - .002; return On(x + (u - .5) * wide, y * (Abs(v - .5) > .40 ? 1 + (Abs(v - .5) - .40) * 3.4 : 1), Min(z, floor - .0015));
            }, .0032); strap++;
        }
        smith.Plate("leather_hold", 16, Rows.Even(40), (u, v) =>
        {
            double angle = u * 15 / 16 * 2 * PI, y = -.105 + .21 * v, rise = Smooth(0, .30, v) * Smooth(1, .70, v), r = .0110 - .0030 * (1 - rise), x = -.232, z = (Bow(x, y) - .012) * (1 - rise) + .002 * rise;
            return On(x + r * Cos(angle), y, z + r * Sin(angle));
        }, .0024, closed: true);
        smith.Plate("leather_pad", 25, Rows.Even(20), (u, v) =>
        {
            double x = -.115 + .245 * u, y = -.066 + .132 * v, soft = Pow(Sin(PI * Clamp(u, .02, .98)) * Sin(PI * Clamp(v, .02, .98)), .35); return On(x, y, Bow(x, y) - .0066 - .0400 * soft);
        }, .0022);
        foreach (string part in (string[])["shield_board", "steel_nails", "leather_strap0", "leather_strap1", "leather_hold", "leather_pad"]) smith.Bind(part, "shield");
    }
}
