using static System.Math;
using static Shaping;

/// <summary>An armet with a gothic skull, a bellows visor and a collar of three lames.</summary>
static class Helm
{
    public static void Forge(Smith smith)
    {
        // Drawn for a longer neck than he has, so the whole helmet sits lower.
        const double Seat = -.028; smith.Lift = Seat;
        // Metres, Z up, facing -Y. The skull and the visor share the axis through the ears, as a real armet does,
        // so every plate narrows into an arm that ends under the round pivot.
        var ear = (Y: -.004, Z: 1.757);
        var skullArc = new Curve((10, .124), (22, .128), (45, .139), (70, .149), (95, .156), (120, .158), (150, .151), (180, .142), (200, .137), (222, .137));
        var visorArc = new Curve((-82, .124), (-66, .130), (-52, .137), (-38, .150), (-27, .165), (-18, .177), (-11, .181), (-5, .175), (4, .158), (13, .143), (20, .137));
        const double Half = .1035;

        // A point on a helm plate. psi turns around the ear axis from straight ahead (0) over the crown (90) to the nape (180).
        P Ear(double lambda, double psi, double radius, double width, double full, double ridge)
        {
            // The rows never quite meet: the plates end in an arm as wide as the pivot that covers it.
            double s = Sin(lambda), c = .08 + .92 * Max(0, Cos(lambda));
            double fall = Pow(c, full) * (1 - ridge * Pow(Abs(s), .9) * c);
            double a = psi * PI / 180;
            return new(width * CopySign(Pow(Abs(s), .94), s), -ear.Y - radius * fall * Cos(a), ear.Z + radius * fall * Sin(a));
        }

        // Skull: a pointed dome with a comb and gothic fans that open towards the back.
        smith.Plate("helm_skull", 145, Rows.Even(60), (u, v) =>
        {
            double lambda = (u * 2 - 1) * 1.535, psi = 27 + (219 - 27) * v;
            double r = skullArc.At(psi);
            double comb = .0085 * Pow(Max(0, 1 - Abs(lambda) / .085), 1.25) * Smooth(24, 62, psi) * (1 - .55 * Smooth(170, 219, psi));
            double fan = Smooth(58, 120, psi) * Smooth(.10, .2, Abs(lambda)) * (1 - Smooth(.92, 1.2, Abs(lambda)));
            // Hollow flutes that meet in crisp ridges.
            double flute = fan * (.0052 * Pow(1 - Abs(Sin(lambda * 10.5 - .3 * Sign(lambda))), 1.6) - .0016);
            double edge = Rolled((219 - psi) * PI / 180 * r * Cos(lambda) + .0004) * Smooth(1.45, 1.1, Abs(lambda));
            return Ear(lambda, psi, r + comb + flute + edge, Half, .80, .03);
        }, .0016);

        // Brow reinforce over the forehead. It dips to a point between the eyes and carries the upper lip of the sight.
        double Brow(double l) => 21 - 3.4 * Bell(l, .15) - 5.5 * Smooth(.45, 1.1, Abs(l));
        smith.Plate("helm_brow", 97, Rows.Edged(34), (u, v) =>
        {
            double lambda = (u * 2 - 1) * 1.50, low = Brow(lambda), high = 60 + 15 * Bell(lambda, .42) - 20 * Smooth(.25, 1.3, Abs(lambda));
            double psi = low + (high - low) * v, r = skullArc.At(psi) + .0040;
            double dLow = (psi - low) * PI / 180 * r * Cos(lambda), dHigh = (high - psi) * PI / 180 * r * Cos(lambda);
            double comb = .0070 * Pow(Max(0, 1 - Abs(lambda) / .10), 1.2);
            double fade = Smooth(1.46, 1.05, Abs(lambda));
            return Ear(lambda, psi, r + comb + fade * (Rolled(dLow) + .7 * Rolled(dHigh)), Half + .0028, .80, .05);
        }, .0016);

        // Visor: a keeled prow with stepped bellows under the beak.
        double Lip(double l) => 14.0 - 3.6 * Bell(l, .15) + .6 * Smooth(.45, 1.1, Abs(l));
        double Jaw(double l) => -80 + 30 * Smooth(.35, 1.36, Abs(l)) + 4 * Bell(l, .2);
        double[] folds = [.17, .30, .43];
        smith.Plate("helm_visor", 129, Rows.Folded(Rows.Edged(56), folds), (u, v) =>
        {
            double lambda = (u * 2 - 1) * 1.52, low = Jaw(lambda), high = Lip(lambda);
            double psi = low + (high - low) * v, r = visorArc.At(psi) + .0062;
            double dLow = (psi - low) * PI / 180 * r * Cos(lambda), dHigh = (high - psi) * PI / 180 * r * Cos(lambda);
            double fade = Smooth(1.48, 1.1, Abs(lambda));
            // Three pressed steps, each with a crisp upper edge. They run along the rows of the sheet, so they stay clean.
            double step = 0;
            foreach (double at in folds)
                step += .0052 * Pow(Smooth(at - .115, at, v), 1.6) * (v <= at ? 1 : 1 - Smooth(at, at + .022, v));
            step *= Smooth(1.2, .55, Abs(lambda));
            double prow = .0085 * Pow(Max(0, 1 - Abs(lambda) / .16), 1.3) * Smooth(-72, -30, psi);
            return Ear(lambda, psi, r + step + prow + fade * (Rolled(dLow) + Rolled(dHigh)), Half + .0068, .74, .24);
        }, .0016, " | cut([" + string.Join(",", Breaths()) + "])");

        // Upright slots to breathe through, in two rows on either side of the prow. Their ends are round.
        IEnumerable<string> Breaths()
        {
            smith.Fine.Clear();
            foreach (int side in (int[])[-1, 1])
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < 7 - row; k++)
                    {
                        double lambda = side * (.27 + .115 * k + .0575 * row), psi = -3.5 - 11.5 * row - 1.2 * k * .5;
                        double tall = .0098 - .0006 * Abs(k - 2.5);
                        var a = Ear(lambda, psi, visorArc.At(psi) + .012, Half + .0068, .74, .24);
                        var (pitch, yaw) = (Asin((a.Z - ear.Z) / .19) * 180 / PI, Atan2(a.X, -a.Y) * 180 / PI);
                        smith.Fine.Add((a with { Z = a.Z + Seat }, .011));
                        yield return $"box(0.0024,0.05,{Smith.N(tall)}) | bevel(all,0.0011,segs=2) | rot({Smith.N(-pitch * .6)},0,{Smith.N(yaw * .8)}) | move({Smith.N(a.X)},{Smith.N(a.Y)},{Smith.N(a.Z)})";
                    }
        }

        // Latten borders carry the oath: FIDEM SERVABO VSQVE AD MORTEM. armory.cs lays the letters, Inscription.cs cuts them.
        smith.Band("band_brow", 161, 10, (u, v) =>
        {
            double lambda = (u * 2 - 1) * 1.16, psi = Brow(lambda) + 4.4 + 5.6 * v;
            double r = skullArc.At(psi) + .0040 + .0070 * Pow(Max(0, 1 - Abs(lambda) / .10), 1.2) + .0016;
            return Ear(lambda, psi, r, Half + .0028 + .0010, .80, .05);
        }, .0009);

        // Round pivots: a stepped boss, a ring of petals and a domed rivet.
        foreach (int side in (int[])[-1, 1])
        {
            string k = side < 0 ? "L" : "R";
            string turn = $" | rot(0,{90 * side},0) | move({Smith.N(side * .1015)},{Smith.N(-ear.Y)},{Smith.N(ear.Z)})";
            smith.Add($"helm_boss{k}", "revolve([(0,0),(0.031,0),(0.0325,0.0018),(0.0322,0.0042),(0.0305,0.0058),(0.0285,0.0058),(0.0275,0.0046),(0.0225,0.0054),(0.0215,0.0082),(0.0200,0.0092),(0.0182,0.0088),(0.0174,0.0070),(0.0110,0.0086),(0,0.0094)],segs=96)" +
                " | cut([cyl(0.0021,0.02,segs=16) | scale(1,1.9,1) | move(0,0.0252,0.0095) | rot(0,0,i*22.5) for i in range(16)])" + turn, 38);
            smith.Add($"brass_pin{k}", "revolve([(0,0),(0.0082,0),(0.0086,0.0016),(0.0080,0.0040),(0.0060,0.0062),(0.0032,0.0073),(0,0.0076)],segs=48) | move(0,0,0.0075)" + turn, 50);
        }
        // Bevor and collar. These wrap the neck, so they are laid out by angle and height instead.
        P Neck(double phi, double z, Curve half, Curve front, Curve back, double push, double ridge)
        {
            double s = Sin(phi), c = Cos(phi), depth = c >= 0 ? front.At(z) * (1 + ridge * Pow(Max(0, 1 - Abs(phi) / .5), 1.4)) : back.At(z);
            return new((half.At(z) + push) * s, -(depth + push) * c, z);
        }
        var jawHalf = new Curve((1.560, .101), (1.585, .089), (1.61, .0815), (1.64, .0835), (1.68, .0925), (1.735, .0990), (1.79, .1005));
        var jawFront = new Curve((1.560, .116), (1.585, .099), (1.61, .0895), (1.64, .0930), (1.68, .1030), (1.735, .1050));
        var jawBack = new Curve((1.560, .122), (1.585, .109), (1.61, .1030), (1.64, .1040), (1.68, .1060), (1.735, .1060));
        smith.Plate("helm_bevor", 97, Rows.Edged(28), (u, v) =>
        {
            double phi = (u * 2 - 1) * 1.72, low = 1.606 - .010 * Bell(phi, .5), high = 1.728 + .050 * Smooth(1.0, 1.6, Abs(phi)), z = low + (high - low) * v;
            return Neck(phi, z, jawHalf, jawFront, jawBack, Rolled(z - low), .10);
        }, .0016);
        smith.Plate("helm_nape", 97, Rows.Edged(28), (u, v) =>
        {
            double phi = PI + (u * 2 - 1) * 1.66, low = 1.598 - .012 * Bell(phi - PI, .5), high = 1.700 + .075 * Smooth(.7, 1.5, Abs(phi - PI)), z = low + (high - low) * v;
            return Neck(phi, z, jawHalf, jawFront, jawBack, .0024 - .0016 * Smooth(1.70, 1.74, z) + Rolled(z - low), 0);
        }, .0016);
        // Three collar lames slide over each other. Each comes to a point on the breastbone.
        for (int k = 0; k < 3; k++)
        {
            int lame = k;
            smith.Plate($"gorget_lame{lame}", 128, Rows.Edged(16), (u, v) =>
            {
                double phi = u * Tau * 127 / 128, wrap = phi > PI ? phi - Tau : phi;
                double low = 1.583 - .0195 * lame - (.010 + .005 * lame) * Pow(Max(0, 1 - Abs(wrap) / .9), 1.5) - .006 * Bell(Abs(wrap) - PI, .5);
                double z = low + .034 * v;
                return Neck(phi, z, jawHalf, jawFront, jawBack, .0052 - .0002 * lame + .0045 * (1 - v) + Rolled(z - low), .07);
            }, .0015, closed: true);
        }
        // Domed rivets, set square to the plate they hold.
        void Rivets(string name, double radius, IEnumerable<(P At, P Out)> places) => smith.Add(name, "union([" + string.Join(",", places.Select(p =>
        {
            double l = Sqrt(p.Out.X * p.Out.X + p.Out.Y * p.Out.Y + p.Out.Z * p.Out.Z), tilt = Acos(p.Out.Z / l) * 180 / PI, turn = Atan2(p.Out.Y, p.Out.X) * 180 / PI;
            return $"revolve([(0,-{Smith.N(radius)}),({Smith.N(radius)},-{Smith.N(radius)}),({Smith.N(radius)},{Smith.N(radius * .16)}),({Smith.N(radius * .84)},{Smith.N(radius * .44)}),({Smith.N(radius * .5)},{Smith.N(radius * .66)}),(0,{Smith.N(radius * .74)})],segs=16) | rot(0,{Smith.N(tilt)},{Smith.N(turn)}) | move({Smith.N(p.At.X)},{Smith.N(p.At.Y)},{Smith.N(p.At.Z)})";
        })) + "])", 45);
        (P, P) On(Func<double, double, P> shape, double a, double b)
        {
            var p = shape(a, b); var q = shape(a + .004, b); var r = shape(a, b + .05);
            var (e, f) = ((q.X - p.X, q.Y - p.Y, q.Z - p.Z), (r.X - p.X, r.Y - p.Y, r.Z - p.Z));
            var n = new P(e.Item2 * f.Item3 - e.Item3 * f.Item2, e.Item3 * f.Item1 - e.Item1 * f.Item3, e.Item1 * f.Item2 - e.Item2 * f.Item1);
            double away = n.X * p.X + n.Y * p.Y + n.Z * (p.Z - ear.Z) * .6;
            return (p, away < 0 ? new(-n.X, -n.Y, -n.Z) : n);
        }
        P OnBrow(double l, double psi) => Ear(l, psi, skullArc.At(psi) + .0050, Half + .0028, .80, .05);
        P OnSkull(double l, double psi) => Ear(l, psi, skullArc.At(psi) + .0009, Half, .80, .03);
        Rivets("brass_browrivets", .0026, new[] { -1, 1 }.SelectMany(s => Enumerable.Range(0, 6).Select(k => s * (.16 + .19 * k))).Select(l => On(OnBrow, l, 60 + 15 * Bell(l, .42) - 20 * Smooth(.25, 1.3, Abs(l)) - 7)));
        Rivets("brass_skullrivets", .0026, Enumerable.Range(0, 13).Select(k => (k - 6) * .19).Select(l => On(OnSkull, l, 208)));
        P OnNape(double phi, double z) => Neck(phi, z, jawHalf, jawFront, jawBack, .0034, 0);
        Rivets("brass_neckrivets", .0024, new[] { -1, 1 }.SelectMany(s => new[] { On(OnNape, PI + s * 1.52, 1.635), On(OnNape, PI + s * 1.52, 1.675), On(OnNape, PI + s * 1.52, 1.712) }));
        smith.Band("band_gorget", 192, 10, (u, v) =>
        {
            double wrap = (u * 2 - 1) * 2.2;
            double low = 1.583 - .0195 * 2 - (.010 + .005 * 2) * Pow(Max(0, 1 - Abs(wrap) / .9), 1.5) - .006 * Bell(Abs(wrap) - PI, .5), z = low + .0088 + .0105 * v;
            return Neck(wrap, z, jawHalf, jawFront, jawBack, .0052 - .0004 + .0045 * (1 - (z - low) / .034) + .0016, .07);
        }, .0009);
        // A dark arming cap fills the helm, so that nothing shines through the sight.
        smith.Add("cloth_cap", $"sphere(1,segs=48,rings=32) | scale(0.090,0.100,0.118) | move(0,0.010,1.768)", 60);
        foreach (string part in (string[])["helm_skull", "helm_brow", "helm_visor", "helm_bossL", "helm_bossR", "brass_pinL", "brass_pinR", "band_brow", "brass_browrivets", "brass_skullrivets", "cloth_cap"]) smith.Bind(part, "head");
        foreach (string part in (string[])["helm_bevor", "helm_nape", "brass_neckrivets"]) smith.Bind(part, "head", "neck", .35);
        // The collar turns half with the neck and half with the chest, like the lames it is made of.
        smith.Bind("gorget_lame0", "neck", "chest", .45); smith.Bind("gorget_lame1", "chest", "neck", .25); smith.Bind("gorget_lame2", "chest"); smith.Bind("band_gorget", "chest");
        smith.Lift = 0;
    }
}
