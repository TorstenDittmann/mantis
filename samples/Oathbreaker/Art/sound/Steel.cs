using static System.Math;

/// <summary>Swords, shields and armour, struck and swung. Every ring comes from the ways a free steel bar or plate bends.</summary>
static class Steel
{
    // A blade is a free bar. It bends over its edge (few, clear notes), twists (a dense row) and bends over its flat
    // (many, low and dull). The hand on the grip eats the low ones.
    public static List<Mode> Blade(Dice dice, double length, double strike, double ring, double bright = 1)
    {
        var modes = new List<Mode>(); double scale = .81 / (length * length);
        void Add(double hz, double at, double gain, double t60) { if (hz < 17500) modes.Add(new(hz * dice.Between(.988, 1.012), t60 * ring * dice.Around(1.45), gain * (.22 + Abs(at)) * dice.Around(1.7) * Pow(hz / 2500, .3 * (bright - 1) + .12))); }
        for (int n = 1; n < 14; n++) { double w = n + .5, hz = 128 * scale * w * w * (1 - .012 * n); double t = 1.5 / (1 + Pow(hz / 6200, 1.3)) * (hz < 900 ? .22 : 1), g = hz < 900 ? .3 : 1; Add(hz, Cos(w * PI * strike), g, t); Add(hz * dice.Between(1.002, 1.007), Cos(w * PI * strike), .6 * g, t * .8); }
        for (int n = 2; n < 42; n++) { double hz = 356 * n * .9 / length * (1 + .0012 * n * n * .1); Add(hz, Cos(n * PI * strike), hz < 900 ? .2 : .75, 1.15 / (1 + Pow(hz / 5600, 1.2)) * (hz < 900 ? .2 : 1)); }
        for (int n = 9; n < 38; n++) { double w = 2 * n + 1, hz = 3.2 * scale * w * w; Add(hz, Cos((n + .5) * PI * strike), .5, .75 / (1 + hz / 4600)); }
        // The guard and the pommel are small and thick. They add a short, hard shimmer.
        for (int n = 0; n < 22; n++) Add(1700 * Pow(6.5, dice.Unit()), dice.White(), .4, .22);
        return modes;
    }

    // A thin dished plate: about evenly spaced modes from its lowest one, quickly spent when straps and padding hold it.
    public static List<Mode> Plate(Dice dice, double lowest, double ring, int count = 80)
    {
        var modes = new List<Mode>(); double hz = lowest;
        for (int i = 0; i < count && hz < 15000; i++) { modes.Add(new(hz, ring * dice.Around(1.6) / (1 + Pow(hz / 3600, 1.1)), dice.Around(2) * Pow(lowest / hz, .28))); hz += lowest * dice.Between(.12, .8) * (1 + .02 * i); }
        return modes;
    }

    /// <summary>Two hard things never touch once. They bounce, each time sooner and softer.</summary>
    public static double[] Chatter(Dice dice, double seconds, int bounces, double first, double width, double strength = 1)
    {
        var force = Dsp.New(seconds); double at = .0004, gap = first, s = strength;
        for (int i = 0; i < bounces && at < seconds; i++) { force.Push(at, width * dice.Between(.8, 1.3), s); at += gap * dice.Between(.75, 1.25); gap *= .72; s *= dice.Between(.45, .85); }
        return force;
    }

    /// <summary>The low part of a blow: the arms and the body behind the steel. A thud of flesh, padding and floor, never a note.</summary>
    public static double[] Weight(Dice dice, double from, double to, double fall, double seconds, double grit = .5)
    {
        var force = Dsp.White(seconds, dice).Low(900).Shape(t => Exp(-t / (.012 + fall * .16)) * Min(1, t / .0006)); force.Push(0, .0022, 60);
        var body = new List<Mode>(); double centre = Sqrt(from * to) * 1.05; for (int i = 0; i < 12; i++) { double hz = to * .85 * Pow(1.35 * from / to, i / 11.0) * dice.Between(.93, 1.07); body.Add(new(hz, fall * 2.1 * dice.Between(.6, 1.1) * Pow(to / hz, .4), dice.Around(1.5) / (1 + Pow(Abs(Log2(hz / centre)), 2)))); }
        return Dsp.Ring(force, seconds, body).Level(1).Mix(Dsp.White(seconds, dice).Low(1100).Low(1900).High(120).Shape(t => Exp(-t / (.004 + fall * .2))).Level(1), 0, .55 * grit).High(32).Level(1).Fade(.0002, .02);
    }

    /// <summary>The first two milliseconds, which tell the ear how hard it was.</summary>
    public static double[] Snap(Dice dice, double low, double high, double fall, double seconds = .05)
    {
        var x = Dsp.White(seconds, dice).High(low).Low(high); return x.Shape(t => Exp(-t / fall)).Fade(.0001, .01);
    }

    // One edge slides along another. The point of contact runs over the blade, so its notes bend and gleam.
    public static double[] Slide(Dice dice, List<Mode> modes, double seconds, double start, double end, double tail)
    {
        var y = Dsp.New(seconds + tail); var rub = Dsp.New(seconds); double at = 0;
        while (at < seconds) { double u = at / seconds, e = Pow(Sin(PI * Pow(u, .55)), 1.2); rub.Push(at, dice.Between(.00004, .00012), e * dice.Gauss() * .5); at += dice.Between(.2, 1.8) / (900 + 3200 * u); }
        var hiss = Dsp.White(seconds, dice).High(2600).Shape(t => .012 * Pow(Sin(PI * Pow(t / seconds, .6)), 1.3)); rub.Mix(hiss);
        int n = 0;
        foreach (var m in modes)
        {
            n++; if (m.Hz is < 900 or > 16000) continue;
            var local = new double[rub.Length]; double waves = 1 + Sqrt(m.Hz / 250);
            for (int i = 0; i < local.Length; i++) { double u = (double)i / local.Length; local[i] = rub[i] * Cos(PI * waves * (start + (end - start) * u) + n); }
            y.Mix(Dsp.Ring(local, seconds + tail, [m with { T60 = m.T60 * .7 }]));
        }
        return y;
    }

    // ---------------------------------------------------------------- swings

    /// <summary>
    /// Air that breaks off a moving blade. Each point of it sings at a pitch that follows its speed, the tip highest.
    /// Speed is the tip's, in metres a second, over the time of the cut.
    /// </summary>
    public static double[] Swing(Dice dice, double seconds, double top, double length, double thick, double peakAt, double weight)
    {
        var y = Dsp.New(seconds + .06); int parts = 10;
        var wobble = Dsp.Drift(seconds + .06, 21, dice);
        double Speed(double t) { double u = t / seconds; if (u is <= 0 or >= 1) return 0; double a = u < peakAt ? u / peakAt : (1 - u) / (1 - peakAt); return top * Pow(Sin(a * PI / 2), u < peakAt ? 2.2 : 1.6); }
        for (int p = 0; p < parts; p++)
        {
            double r = .32 + .68 * (p + 1) / parts; var noise = Dsp.White(seconds + .06, dice); var a = new Svf(); var b = new Svf(); double detune = dice.Between(.86, 1.16);
            for (int i = 0; i < y.Length; i++)
            {
                double v = Speed((double)i / Dsp.Rate) * r * (1 + .12 * wobble[i]); if (v < 1) continue;
                double hz = .2 * v / thick * detune; a.Run(noise[i], hz, 2.6); b.Run(a.Bp, hz * 1.03, 1.7);
                y[i] += (b.Bp + .35 * a.Hp * Min(1, v / 40)) * Pow(v / 30, 2.4);
            }
        }
        // The air that the blade pushes ahead, and the sleeve that follows it.
        var push = Dsp.Pink(seconds + .06, dice); var low = new Svf();
        for (int i = 0; i < y.Length; i++) { double v = Speed((double)i / Dsp.Rate); low.Run(push[i], 60 + 9 * v * length, 1.1); y[i] += low.Bp * Pow(v / 30, 1.6) * 1.3 * weight; }
        return y.High(70).Fade(.004, .04);
    }

    /// <summary>A shield, a cloak or a big body through the air: only the push, no song.</summary>
    public static double[] Gust(Dice dice, double seconds, double low, double high, double peakAt, double flutter = 0)
    {
        var x = Dsp.Pink(seconds, dice); var y = Dsp.New(seconds); var f = new Svf(); var g = new Svf(); var wave = Dsp.Drift(seconds, 34, dice);
        for (int i = 0; i < y.Length; i++)
        {
            double u = (double)i / y.Length, a = u < peakAt ? u / peakAt : (1 - u) / (1 - peakAt), e = Pow(Sin(a * PI / 2), 1.8), hz = low + (high - low) * e; f.Run(x[i], hz, .9); g.Run(f.Lp, hz * 1.7, .8);
            y[i] = g.Lp * e * (1 + flutter * wave[i]) * 3;
        }
        return y.High(45).Fade(.006, .05);
    }

    // ---------------------------------------------------------------- blows

    /// <summary>Blade on blade.</summary>
    public static double[] Clash(Dice dice, double force, bool slide)
    {
        double length = dice.Between(.86, .98), seconds = 1.9; var y = Dsp.New(seconds);
        var hit = Chatter(dice, .03, 5 + dice.Pick(4), .0011 + .0012 * dice.Unit(), .00003 + .00002 / force, 1);
        var mine = Blade(dice, length, dice.Between(.24, .46), .85 + .25 * force); var his = Blade(dice, length * dice.Between(1.06, 1.2), dice.Between(.3, .7), .7 + .2 * force);
        y.Mix(Dsp.Ring(hit, seconds, mine).Level(1), 0, .62).Mix(Dsp.Ring(hit, seconds, his).Level(1), .0002, .52);
        if (slide) y.Mix(Slide(dice, mine, dice.Between(.14, .28), dice.Between(.2, .4), dice.Between(.7, .95), .8).Level(1), dice.Between(.008, .02), .5);
        y.Mix(Snap(dice, 2200, 16000, .0018), 0, .8).Mix(Snap(dice, 700, 4200, .005), 0, .42);
        y.Mix(Weight(dice, 260, 92 - 18 * force, .03 + .03 * force, .3), 0, .2 + .32 * force);
        return y.Bell(3400, .9, 2.5).Drive(1.3).Walls(dice, .13);
    }

    /// <summary>Blade on a shield: oak behind an iron face, a boss that rings a little and straps that rattle.</summary>
    public static double[] Shield(Dice dice, double force)
    {
        double seconds = 1.1; var y = Dsp.New(seconds); var hit = Chatter(dice, .03, 4, .002, .00012, 1);
        var oak = new List<Mode>(); double hz = 96 * dice.Between(.94, 1.06); for (int i = 0; i < 22; i++) { oak.Add(new(hz, .16 / (1 + hz / 900) + .035, dice.Around(1.6) * Pow(96 / hz, .35))); hz *= dice.Between(1.14, 1.36); }
        y.Mix(Dsp.Ring(hit, seconds, oak).Level(1), 0, .95);
        y.Mix(Dsp.Ring(hit, seconds, Plate(dice, 410 * dice.Between(.9, 1.1), .34)).Level(1), 0, .42);
        y.Mix(Dsp.Ring(hit, seconds, Blade(dice, .92, dice.Between(.2, .5), .55)).Level(1), 0, .26);
        y.Mix(Snap(dice, 900, 9000, .003), 0, .7).Mix(Weight(dice, 190, 64, .06, .4), 0, .3 + .4 * force);
        for (int i = 0; i < 5; i++) y.Mix(Dsp.Ring(Chatter(dice, .01, 2, .003, .00008), .3, Plate(dice, 1500 * dice.Between(.8, 1.4), .08, 18)).Level(1), dice.Between(.03, .19), .05 * dice.Unit());
        return y.Drive(1.4).Walls(dice, .14);
    }

    /// <summary>
    /// The parry. The blades meet flat and true, the arm behind them does not give, and the steel sings one clear note.
    /// Notes in a row make the first notes of the oath.
    /// </summary>
    public static double[] Parry(Dice dice, double note)
    {
        double seconds = 3.2, hz = Dsp.Hz(note); var y = Dsp.New(seconds); var hit = Chatter(dice, .012, 3, .0016, .000028);
        // The clear note: a bar held at its nodes, its partials pulled toward a bell's.
        var song = new List<Mode>(); double[] ratio = [.5, 1, 1.0032, 2.0, 2.756, 2.763, 4.07, 5.404, 6.9, 8.93, 11.2]; double[] gain = [.16, 1, .55, .26, .72, .4, .2, .44, .16, .22, .1]; double[] last = [1.3, 2.3, 2.1, 1.4, 1.35, 1.2, .8, .7, .45, .35, .25];
        for (int i = 0; i < ratio.Length; i++) if (hz * ratio[i] < 16500) song.Add(new(hz * ratio[i], last[i], gain[i] * dice.Between(.8, 1.2)));
        y.Mix(Dsp.Ring(hit, seconds, song).Level(1), 0, .5);
        y.Mix(Dsp.Ring(hit, seconds, Blade(dice, .92, .36, 1.15, 1.7)).Level(1), 0, .66);
        y.Mix(Slide(dice, Blade(dice, .92, .4, .9, 2), .11, .3, .95, .5).Level(1), .006, .22);
        // A door slams far below.
        y.Mix(Weight(dice, 210, 44, .11, .6, .5), 0, .6);
        y.Mix(Snap(dice, 2400, 17000, .0022), 0, 1.0).Mix(Snap(dice, 350, 2600, .008), 0, .8);
        // The attacker's arm is thrown back: a short breath of air behind the blow.
        y.Mix(Gust(dice, .34, 180, 1500, .22).Level(1), .02, .13);
        return y.Drive(1.35).Walls(dice, .16, .008, .07, 12, 5200);
    }

    /// <summary>A guard is broken: steel gives way with a crack, and the loose parts ring after it.</summary>
    public static double[] Break(Dice dice)
    {
        double seconds = 1.9; var y = Dsp.New(seconds); var hit = Chatter(dice, .03, 7, .003, .00006);
        y.Mix(Dsp.Ring(hit, seconds, Blade(dice, 1.05, .5, 1)).Level(1), 0, .7).Mix(Dsp.Ring(hit, seconds, Plate(dice, 260, .5)).Level(1), 0, .6);
        for (int i = 0; i < 26; i++) { double u = dice.Unit(); y.Mix(Dsp.Ring(Chatter(dice, .02, 3, .004, .00005), .5, Plate(dice, 700 + 2600 * dice.Unit(), .22, 30)).Level(1), .02 + .8 * u * u, .34 * (1 - .8 * u) * dice.Unit()); }
        var crack = Dsp.New(.2); double at = 0; while (at < .11) { crack.Push(at, .00005 + .0002 * dice.Unit(), dice.Gauss() * Exp(-at / .035)); at += dice.Between(.0004, .005); }
        y.Mix(crack.High(300).Level(1), 0, .55).Mix(Weight(dice, 190, 36, .17, .9, .8), 0, .85).Mix(Snap(dice, 900, 12000, .005), 0, .8);
        return y.Drive(1.7).Walls(dice, .2, .009, .09, 12);
    }

    /// <summary>Steel into a body. Wet and close, with the cloth tearing first.</summary>
    public static double[] Flesh(Dice dice, double force)
    {
        double seconds = .75; var y = Dsp.New(seconds);
        // The chop: a dull knock, no ring at all.
        y.Mix(Weight(dice, 230, 66, .04 + .02 * force, .3, 1), 0, .7);
        y.Mix(Dsp.White(.12, dice).Band(760, .8).Shape(t => Exp(-t / .013)).Level(1), 0, .6);
        // Cloth and hide: fibres that snap one after another.
        var tear = Dsp.New(.22); double at = .004; while (at < .16) { tear.Push(at, dice.Between(.00005, .00025), dice.Gauss() * Pow(1 - at / .17, 1.4)); at += -Log(dice.Unit() + 1e-9) / 2600; }
        y.Mix(tear.High(900).Low(7500).Level(1), 0, .36);
        // What is wet: small bubbles that close, each a short rising note.
        int drops = 34 + dice.Pick(18);
        for (int i = 0; i < drops; i++)
        {
            double u = Pow(dice.Unit(), 1.7), start = .008 + .34 * u, hz = 210 * Pow(7, dice.Unit()), len = dice.Between(.005, .018); var b = Dsp.New(len); double phase = 0;
            for (int j = 0; j < b.Length; j++) { double t = (double)j / b.Length; phase += Tau * hz * (1 + .6 * t) / Dsp.Rate; b[j] = Sin(phase) * Sin(PI * Pow(t, .4)) * Exp(-3 * t); }
            y.Mix(b, start, .30 * (1 - .7 * u) * dice.Unit());
        }
        var squelch = Dsp.Pink(.34, dice); var f = new Svf(); var wave = Dsp.Drift(.34, 55, dice);
        for (int i = 0; i < squelch.Length; i++) { double t = (double)i / squelch.Length; f.Run(squelch[i], 420 + 900 * Abs(wave[i]), 2.4); squelch[i] = f.Bp * Pow(Sin(PI * Pow(t, .5)), 1.5) * (.5 + .5 * wave[i]); }
        y.Mix(squelch.Level(1), .012, .5);
        return y.Drive(1.5).Walls(dice, .06);
    }

    /// <summary>Steel on a body in armour: a plate that dents, mail that grates and the weight behind it.</summary>
    public static double[] Mail(Dice dice, double force)
    {
        double seconds = 1.0; var y = Dsp.New(seconds); var hit = Chatter(dice, .03, 5, .0022, .00011);
        y.Mix(Dsp.Ring(hit, seconds, Plate(dice, 330 * dice.Between(.85, 1.2), .2)).Level(1), 0, .7);
        y.Mix(Dsp.Ring(hit, seconds, Blade(dice, .92, .22, .4)).Level(1), 0, .34);
        y.Mix(Rings(dice, .3, 260, t => Exp(-t / .07)).Level(1), .004, .3);
        y.Mix(Weight(dice, 200, 60, .055, .35, .9), 0, .45 + .3 * force).Mix(Snap(dice, 700, 8000, .004), 0, .7);
        return y.Drive(1.5).Walls(dice, .1);
    }

    /// <summary>Mail in motion: hundreds of small rings that touch at random.</summary>
    public static double[] Rings(Dice dice, double seconds, double rate, Func<double, double> busy)
    {
        var y = Dsp.New(seconds + .06); double at = 0;
        var kinds = Enumerable.Range(0, 14).Select(_ => { var f = Dsp.New(.002); f.Push(0, .00004, 1); double b = 2900 * Pow(2.1, dice.Unit()); return Dsp.Ring(f, .06, [new(b, .035, 1), new(b * 1.52, .03, .8), new(b * 2.31, .022, .6), new(b * 3.1, .015, .4)]).Level(1); }).ToArray();
        while (at < seconds) { double e = busy(at); if (dice.Unit() < e) y.Mix(kinds[dice.Pick(kinds.Length)], at, Pow(dice.Unit(), 2.2) * (.3 + .7 * e)); at += -Log(dice.Unit() + 1e-9) / rate / 3; }
        return y;
    }

    // ---------------------------------------------------------------- armour that walks

    /// <summary>A gauntlet takes hold of an edge of stone: leather slaps, plates follow, and a little of the edge crumbles.</summary>
    public static double[] Grab(Dice dice)
    {
        var y = Dsp.New(.6); y.Mix(Weight(dice, 190, 95, .016, .09, .9), 0, .8).Mix(Dsp.Pink(.09, dice).Band(dice.Between(650, 950), .7).Shape(t => Exp(-t / .013)).Level(1), 0, .8);
        for (int i = 0; i < 4; i++) y.Mix(Dsp.Ring(Chatter(dice, .012, 1 + dice.Pick(3), .004, .0001), .16, Plate(dice, 900 * Pow(2.6, dice.Unit()), .07, 40)).Level(1), .004 + .05 * dice.Unit(), dice.Between(.10, .30));
        y.Mix(Ground.Grains(dice, .34, 260, 1100, 6500, .0022, t => Exp(-t / .10)).Level(1), .02, dice.Between(.12, .3)); return y.High(90).Low(9000).Fade(.0005, .08);
    }

    /// <summary>The harness on one step: greaves, tassets and mail that settle one after another, and leather.</summary>
    public static double[] Harness(Dice dice, double hurry)
    {
        double seconds = .42; var y = Dsp.New(seconds); int plates = 3 + dice.Pick(3) + (int)(3 * hurry);
        for (int i = 0; i < plates; i++)
        {
            double lowest = 520 * Pow(3.6, dice.Unit()); var tick = Dsp.Ring(Chatter(dice, .014, 1 + dice.Pick(3), .004, .00012), .22, Plate(dice, lowest, .11, 60)).Level(1);
            y.Mix(tick, .004 + .17 * Pow(dice.Unit(), 1.4), dice.Between(.12, .5) * (.7 + .5 * hurry));
        }
        y.Mix(Rings(dice, .24, 150 + 160 * hurry, t => Pow(Sin(PI * Min(1, t / .24)), 1.2)).Level(1), .01, .26);
        // Leather: it sticks and slips.
        var creak = Dsp.New(.12); double at = 0, gap = .0052 * dice.Around(1.3); while (at < .1) { creak.Push(at, .0004, .5 + .5 * dice.Unit()); at += gap * dice.Between(.85, 1.15); gap *= .988; }
        y.Mix(Dsp.Ring(creak, .16, [new(510, .02, 1), new(980, .016, .8), new(1720, .012, .5), new(2600, .008, .3)]).Level(1), dice.Between(.02, .12), .03);
        return y.High(240).Low(11000).Fade(.0005, .05);
    }

    /// <summary>A man in plate meets the floor.</summary>
    public static double[] Fall(Dice dice)
    {
        double seconds = 1.9; var y = Dsp.New(seconds);
        foreach (var (at, gain) in new[] { (0.0, .75), (dice.Between(.11, .17), 1.0), (dice.Between(.27, .4), .5), (dice.Between(.5, .66), .22) })
        {
            y.Mix(Weight(dice, 150, 44, .11, .6, 1), at, gain);
            for (int i = 0; i < 6; i++) y.Mix(Dsp.Ring(Chatter(dice, .03, 4, .006, .00012), .5, Plate(dice, 240 * Pow(6, dice.Unit()), .17, 34)).Level(1), at + .05 * dice.Unit(), gain * dice.Between(.1, .42));
            y.Mix(Rings(dice, .3, 260, t => Exp(-t / .1)).Level(1), at + .01, .22 * gain);
        }
        y.Mix(Dsp.Ring(Chatter(dice, .2, 9, .05, .00008), 1, Blade(dice, .92, .1, .5)).Level(1), .34, .24);
        return y.Drive(1.4).Walls(dice, .14);
    }

    // ---------------------------------------------------------------- the weight of a heavy blow

    /// <summary>
    /// What lies under a blow that a big man puts his whole body into: the air is beaten out of a chest, and the floor takes the rest.
    /// Its lowest note falls as it dies, and enough of it lies above 100 Hz that a small speaker has something to play.
    /// </summary>
    public static double[] Thud(Dice dice, double force)
    {
        double seconds = .7, top = dice.Between(150, 185), floor = dice.Between(50, 58), phase = .9; var y = Dsp.New(seconds); var fall = Dsp.New(seconds);
        for (int i = 0; i < fall.Length; i++) { double t = (double)i / Dsp.Rate; phase += Tau * (floor + (top - floor) * Exp(-t / .028)) / Dsp.Rate; fall[i] = Sin(phase) * Exp(-t / (.07 + .05 * force)); }
        y.Mix(fall.Drive(3).Level(1), 0, .46).Mix(Weight(dice, 330, 74, .04 + .03 * force, .5, .9), 0, .95);
        // The breath of the blow: a dull burst that opens and closes at once.
        y.Mix(Dsp.Pink(.3, dice).Band(dice.Between(330, 430), .7).Shape(t => Min(1, t / .001) * Exp(-t / .034)).Level(1), 0, 1.15).Mix(Dsp.Pink(.3, dice).Band(dice.Between(190, 240), .8).Shape(t => Min(1, t / .002) * Exp(-t / .05)).Level(1), 0, .9).Mix(Snap(dice, 500, 3600, .004), 0, .7);
        return y.Drive(1.7).Walls(dice, .08).Low(4200);
    }

    /// <summary>
    /// The first instant of a hard blow. Something that should hold breaks in a dozen small jumps, all within a twentieth of a
    /// second, so the ear takes them for one dry crack and knows how hard it was.
    /// </summary>
    public static double[] Crack(Dice dice)
    {
        double seconds = .32, at = .0006, gap = .0014; var y = Dsp.New(seconds); y.Mix(Snap(dice, 1300, 13000, .0017), 0, 1).Mix(Snap(dice, 380, 3400, .0065), 0, 1).Mix(Dsp.White(.06, dice).Band(dice.Between(1050, 1500), .8).Shape(t => Exp(-t / .009)).Level(1), 0, .8);
        for (int i = 0, n = 16 + dice.Pick(6); i < n; i++)
        {
            double hz = 480 * Pow(4.6, dice.Unit()), power = Pow(.93, i) * dice.Between(.35, 1); at += gap * dice.Between(.5, 1.6); gap *= 1.12;
            y.Mix(Dsp.Ring(Chatter(dice, .006, 1, .002, .00012), .06, [new(hz, .012, 1), new(hz * 1.7, .009, .8), new(hz * 2.9, .006, .6)]).Level(1), at, .55 * power).Mix(Snap(dice, 1500, 9000, .0009, .012), at, .5 * power);
        }
        return y.Mix(Weight(dice, 260, 120, .014, .12, .8), 0, .5).Drive(1.9).High(150).Walls(dice, .09, .005, .035, 7, 5200).Fade(.0001, .05);
    }

    /// <summary>What the place says to the heaviest blows: the stones take the push and give it back, low and late.</summary>
    public static double[] Boom(Dice dice)
    {
        double seconds = 1.5, top = dice.Between(130, 150), floor = dice.Between(60, 68), phase = 0; var y = Dsp.New(seconds);
        for (int i = 0; i < y.Length; i++) { double t = (double)i / Dsp.Rate; phase += Tau * (floor + (top - floor) * Exp(-t / .06)) / Dsp.Rate; y[i] = Sin(phase) * Exp(-t / .19) * Min(1, t / .004); }
        var wave = Dsp.Drift(seconds, 17, dice); y.Drive(1.8).Level(1).Mix(Dsp.Pink(seconds, dice).Low(420).Low(620).High(90).Shape(t => Exp(-t / .24) * Min(1, t / .004)).Level(1), 0, 1.1);
        for (int i = 0; i < y.Length; i++) y[i] *= 1 + .25 * wave[i];
        return y.Drive(1.4).Walls(dice, .42, .021, .13, 14, 900).Fade(.002, .4);
    }

    /// <summary>Plate that gives way: it buckles in a few jumps, each with a new low note, while its edges grate over the mail below.</summary>
    public static double[] Dent(Dice dice)
    {
        double seconds = .9, lowest = 170 * dice.Between(.85, 1.2), at = 0, gap = dice.Between(.012, .02); var y = Dsp.New(seconds); int jumps = 3 + dice.Pick(3);
        for (int i = 0; i < jumps; i++)
        {
            // A dent makes the sheet stiffer around it, so each jump sounds higher and shorter than the last.
            y.Mix(Dsp.Ring(Chatter(dice, .02, 2, .003, .00018), .5, Plate(dice, lowest * Pow(1.32, i) * dice.Between(.94, 1.06), .15 / (1 + .35 * i), 60)).Level(1), at, .9 * Pow(.68, i) * dice.Between(.8, 1.2)); at += gap; gap *= dice.Between(1.1, 1.8);
        }
        var grate = Dsp.New(.26); double g = 0; while (g < .22) { grate.Push(g, dice.Between(.00008, .0003), dice.Gauss() * Pow(1 - g / .23, 1.6)); g += dice.Between(.0006, .0042); }
        y.Mix(Dsp.Ring(grate, .4, Plate(dice, 620, .05, 40)).Level(1), .008, .5).Mix(Rings(dice, .26, 280, t => Exp(-t / .08)).Level(1), .01, .24).Mix(Snap(dice, 600, 5200, .003), 0, .5);
        return y.Drive(1.7).Walls(dice, .1).Low(8500);
    }

    /// <summary>A big man in plate winds himself up: straps and leather tighten, faster and higher until he lets go, and the plates ride up on each other.</summary>
    public static double[] Strain(Dice dice, double seconds)
    {
        var y = Dsp.New(seconds + .1); var creak = Dsp.New(seconds); double at = .01, gap = dice.Between(.011, .015), wander = 1;
        while (at < seconds - .02) { double u = at / seconds; wander = Math.Clamp(wander * dice.Between(.93, 1.075), .7, 1.4); creak.Push(at, .0005, (.25 + .75 * dice.Unit()) * Pow(Sin(PI * Pow(u, 1.4)), 1.1)); at += gap * wander * (1 - .55 * u); }
        double body = dice.Between(.85, 1.2); y.Mix(Dsp.Ring(creak, seconds + .1, [new(290 * body, .03, .8), new(520 * body, .024, 1), new(940 * body, .018, .8), new(1650 * body, .012, .5), new(2700 * body, .008, .25)]).Level(1), 0, .95);
        y.Mix(Rings(dice, seconds, 190, t => Pow(Sin(PI * Min(1, t / seconds)), 1.5)).Level(1), 0, .20);
        for (int i = 0, n = 2 + dice.Pick(3); i < n; i++) y.Mix(Dsp.Ring(Chatter(dice, .014, 2, .004, .00016), .24, Plate(dice, 430 * Pow(2.6, dice.Unit()), .09, 50)).Level(1), seconds * dice.Between(.15, .85), dice.Between(.07, .2));
        // The sleeve and the coat of mail move with him.
        y.Mix(Gust(dice, seconds, 160, 700, .7).Level(1), 0, .2); return y.High(130).Low(7500).Fade(.01, .06);
    }

    /// <summary>The weight of a big man on one foot. It lies under the sound of the ground he steps on.</summary>
    public static double[] Tread(Dice dice) => Dsp.New(.34).Mix(Weight(dice, 150, 52, .035, .3, .5), 0, 1).Mix(Dsp.Pink(.1, dice).Band(210, .8).Shape(t => Min(1, t / .004) * Exp(-t / .02)).Level(1), .004, .4).Drive(1.3).Low(900).Fade(.001, .05);
}
