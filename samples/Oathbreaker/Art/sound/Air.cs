using static System.Math;

/// <summary>Wind, water, fire and everything big: the beds under a place, and what breaks in it.</summary>
static class Air
{
    /// <summary>
    /// Wind is noise that something shapes. Slow gusts push a few wide bands around, and gaps in stone cut thin whistles out
    /// of them. Both ears hear the same gust and different air.
    /// </summary>
    public static Stereo Wind(Dice dice, double seconds, double strength, double whistle, double low = 170, double high = 1100, double rumble = .5)
    {
        const double Blend = 3; double whole = seconds + Blend; var y = new Stereo(whole); var gust = Dsp.Drift(whole, .22, dice); var flurry = Dsp.Drift(whole, 1.4, dice);
        double Push(int i) => Clamp(.55 + .42 * gust[i] + .16 * strength * flurry[i], .04, 1.3);
        foreach (var x in new[] { y.L, y.R })
        {
            var pink = Dsp.Pink(whole, dice);
            for (int band = 0; band < 5; band++)
            {
                double centre = low * Pow(high / low, band / 4.0); var drift = Dsp.Drift(whole, .35 + .2 * band, dice); var f = new Svf(); var g = new Svf(); double q = 1.1 + .35 * band, gain = 1.5 * Pow(.78, band);
                for (int i = 0; i < x.Length; i++) { double p = Push(i), hz = centre * Pow(2, .45 * drift[i] + .7 * (p - .5) * strength); f.Run(pink[i], hz, q); g.Run(f.Bp, hz * 1.1, q); x[i] += gain * g.Bp * Pow(p, 1.4 + .25 * band); }
            }
            var deep = Dsp.Pink(whole, dice).Low(95).High(28); for (int i = 0; i < x.Length; i++) x[i] += rumble * 1.8 * deep[i] * Pow(Push(i), 1.3) * (1 + .5 * flurry[i]);
        }
        // The whistles belong to places on the wall, so each has its own side.
        for (int k = 0; k < (int)(whistle * 7); k++)
        {
            double hz = 420 * Pow(4.2, dice.Unit()), side = dice.White() * .85; var air = Dsp.White(whole, dice); var drift = Dsp.Drift(whole, .5, dice); var mood = Dsp.Drift(whole, .3, dice); var f = new Svf(); var g = new Svf(); var line = Dsp.New(whole);
            for (int i = 0; i < line.Length; i++) { double p = Push(i), open = Max(0, p - .5 + .35 * mood[i]); double now = hz * Pow(2, .22 * drift[i] + .35 * (p - .5)); f.Run(air[i], now, 26); g.Run(f.Bp, now, 9); line[i] = g.Bp * Pow(open, 1.6) * 2.4; }
            y.Add(line, 0, .5 * whistle, side);
        }
        return y.Weave(Blend).Each(c => c.High(30));
    }

    /// <summary>One gust that comes, leans on everything and lets go.</summary>
    public static double[] Gust(Dice dice, double seconds)
    {
        var y = Dsp.New(seconds); var air = Dsp.Pink(seconds, dice); var move = Dsp.Drift(seconds, 2.5, dice); double whistle = dice.Between(520, 900);
        for (int band = 0; band < 5; band++) { var f = new Svf(); var g = new Svf(); double centre = 190 * Pow(1.65, band); for (int i = 0; i < y.Length; i++) { double u = (double)i / y.Length, p = Pow(Sin(PI * Pow(u, .8)), 1.6), hz = centre * Pow(2, .5 * move[i] + .9 * (p - .5)); f.Run(air[i], hz, 1.3 + .4 * band); g.Run(f.Bp, hz, 1.3); y[i] += g.Bp * Pow(p, 1 + .3 * band) * Pow(.85, band); } }
        var h = new Svf(); var white = Dsp.White(seconds, dice); for (int i = 0; i < y.Length; i++) { double p = Pow(Sin(PI * i / y.Length), 3); h.Run(white[i], whistle * Pow(2, .25 * move[i] + .4 * p), 24); y[i] += .22 * h.Bp * p; }
        return y.High(60).Fade(.1, .2);
    }

    /// <summary>The breath of a closed stone space: what little air moves, and the tones that the walls keep of it.</summary>
    public static Stereo Room(Dice dice, double seconds, double[] tones, double draught, double dark)
    {
        const double Blend = 3; double whole = seconds + Blend; var y = new Stereo(whole);
        foreach (var x in new[] { y.L, y.R })
        {
            var air = Dsp.Pink(whole, dice); var slow = Dsp.Drift(whole, .3, dice); x.Mix(((double[])air.Clone()).Low(dark).Low(dark).High(38), 0, .9);
            foreach (double hz in tones) { var line = ((double[])air.Clone()).Band(hz * dice.Between(.99, 1.01), 22); var mood = Dsp.Drift(whole, .25, dice); for (int i = 0; i < line.Length; i++) line[i] *= 1.3 + mood[i]; x.Mix(line, 0, 1.1); }
            var f = new Svf(); var d = Dsp.White(whole, dice); for (int i = 0; i < x.Length; i++) { f.Run(d[i], 700 * Pow(2, .8 * slow[i]), 1.4); x[i] += draught * .13 * f.Bp * Pow(.5 + .5 * slow[i], 2); }
        }
        return y.Weave(Blend);
    }

    /// <summary>A river, far down.</summary>
    public static Stereo River(Dice dice, double seconds)
    {
        const double Blend = 3; double whole = seconds + Blend; var y = new Stereo(whole);
        foreach (var x in new[] { y.L, y.R })
        {
            x.Mix(Dsp.Pink(whole, dice).Low(420).High(70), 0, 1); x.Mix(Dsp.Pink(whole, dice).Band(900, .6), 0, .35);
            for (int k = 0; k < 26; k++) { double hz = 380 * Pow(7, dice.Unit()); var line = Dsp.White(whole, dice).Band(hz, 14); var mood = Dsp.Drift(whole, dice.Between(6, 14), dice); for (int i = 0; i < line.Length; i++) line[i] *= Pow(Max(0, mood[i]), 2); x.Mix(line, 0, 1.5 * Sqrt(500 / hz)); }
        }
        return y.Weave(Blend);
    }

    private static double[] Weave(double[] x, double blend) { var y = new Stereo(x, (double[])x.Clone()).Weave(blend); return y.L; }

    /// <summary>A fire. The flame flutters low, the wood ticks and now and then it snaps.</summary>
    public static double[] Fire(Dice dice, double seconds, double size)
    {
        const double Blend = 1.5; double whole = seconds + Blend; var y = Dsp.New(whole); var flutter = Dsp.Drift(whole, 9, dice); var breath = Dsp.Drift(whole, 1.6, dice); var air = Dsp.Pink(whole, dice); var f = new Svf();
        for (int i = 0; i < y.Length; i++) { f.Run(air[i], 210 * Pow(2, .5 * breath[i] + .3 * flutter[i]) * (1.4 - .5 * size), .9); y[i] = 1.7 * size * f.Bp * (.75 + .3 * flutter[i] + .2 * breath[i]) + .05 * (air[i] - f.Lp) * (.7 + .3 * breath[i]); }
        double at = 0;
        while (at < whole)
        {
            // Snaps come in bursts.
            int burst = dice.Unit() < .16 ? 3 + dice.Pick(8) : 1; double t = at;
            for (int k = 0; k < burst; k++)
            {
                double hz = 900 * Pow(7, dice.Unit()), power = Pow(dice.Unit(), 5) * 1.6 + .04; var force = Dsp.New(.01); force.Push(0, dice.Between(.00004, .0002), 1);
                y.Mix(Dsp.Ring(force, .05, [new(hz, .012, 1), new(hz * 1.7, .008, .7), new(hz * .45, .016, .6)]).Level(1), t, power * .8); y.Mix(Steel.Snap(dice, 1200, 12000, .0009, .012), t, power * .6); t += dice.Between(.004, .06);
            }
            at += -Log(dice.Unit() + 1e-9) / (13 * size + 3);
        }
        return Weave(y, Blend);
    }

    /// <summary>The blue flames of the pass. They burn nothing. If you stand close it sounds like somebody about to speak.</summary>
    public static double[] BlueFlame(Dice dice, double seconds)
    {
        const double Blend = 2; double whole = seconds + Blend; var y = Dsp.New(whole); var noise = Dsp.White(whole, dice); double[] at = [420, 1250, 2600]; int k = 0;
        foreach (double hz in at) { var move = Dsp.Drift(whole, 2.2 + k, dice); var mood = Dsp.Drift(whole, 3.1, dice); var f = new Svf(); var g = new Svf(); for (int i = 0; i < y.Length; i++) { double now = hz * Pow(2, .45 * move[i]); f.Run(noise[i], now, 11); g.Run(f.Bp, now, 7); y[i] += g.Bp * Pow(.5 + .5 * mood[i], 1.5) * (1.6 - .4 * k); } k++; }
        var low = Dsp.Pink(whole, dice).Band(150, 2.5); var sway = Dsp.Drift(whole, 7, dice); for (int i = 0; i < y.Length; i++) y[i] += low[i] * (.5 + .3 * sway[i]);
        return Weave(y, Blend);
    }

    /// <summary>Something takes fire.</summary>
    public static double[] Ignite(Dice dice, double size)
    {
        double seconds = 1.7; var y = Dsp.New(seconds); var air = Dsp.Pink(seconds, dice); var f = new Svf(); var flutter = Dsp.Drift(seconds, 17, dice);
        for (int i = 0; i < y.Length; i++) { double t = (double)i / Dsp.Rate, e = Dsp.Ease(t / .11) * (Exp(-Max(0, t - .11) / .3) + .22 * Exp(-t / 1.1)); f.Run(air[i], (240 + 1500 * Exp(-Pow((t - .14) / .12, 2))) / size, .8); y[i] = 4 * f.Lp * e * (1 + .4 * flutter[i] * Dsp.Ease(t / .3)); }
        y.Mix(Fire(dice, .9, .8).Level(1).Fade(.1, .4), .2, .35); return y.Level(1).Mix(Steel.Weight(dice, 110, 45, .1, .5, .6), .06, .5).Fade(.003, .4);
    }

    // The hollow behind a drop closes: the note jumps up while it dies.
    private static double[] Plink(double hz) { var y = Dsp.New(.09); double phase = 0; for (int i = 0; i < y.Length; i++) { double t = (double)i / Dsp.Rate; phase += Tau * hz * (1 + .9 * Dsp.Ease(t / .035)) / Dsp.Rate; y[i] = Sin(phase) * Exp(-t / .014) * Min(1, i / 24.0); } return y; }

    /// <summary>A drop lets go under a vault and lands in a puddle.</summary>
    public static double[] Drip(Dice dice)
    {
        var y = Dsp.New(1.1); double hz = dice.Between(520, 1250); int parts = 2 + dice.Pick(3); double at = 0;
        for (int k = 0; k < parts; k++) { y.Mix(Plink(hz * dice.Between(.8, 1.9)), at, k == 0 ? 1 : dice.Between(.2, .55)); y.Mix(Dsp.Pink(.05, dice).Band(hz * 2.1, .9).Shape(t => Exp(-t / .006)), at, 1.5 * (k == 0 ? 1 : .4)); at += dice.Between(.012, .07); }
        y.Mix(Steel.Snap(dice, 1800, 9000, .0025, .03), 0, .30).Mix(Ground.Grains(dice, .16, 700, 1400, 7000, .0016, t => Exp(-t / .04)).Level(1), .004, .22);
        return y.Walls(dice, .5, .011, .16, 22, 3200);
    }

    /// <summary>Heavy cloth that the wind takes and lets go.</summary>
    public static double[] Banner(Dice dice)
    {
        double seconds = dice.Between(1.2, 2); var y = Dsp.New(seconds + .2); double at = dice.Between(.02, .1), beat = dice.Between(.11, .19);
        while (at < seconds - .2)
        {
            // The cloth fills with a push of air and then cracks at its hem.
            double p = dice.Between(.3, 1) * Sin(PI * at / seconds), hz = dice.Between(170, 330), slap = dice.Between(.028, .05);
            y.Mix(Dsp.Pink(.12, dice).Band(hz, .9).Shape(t => Pow(Clamp(t / slap, 0, 1), 2) * Exp(-Max(0, t - slap) / .016)), at, 2.6 * p).Mix(Dsp.White(.05, dice).Band(dice.Between(900, 1700), .7).Shape(t => Exp(-t / .006)), at + slap, .8 * p * p).Mix(Dsp.Pink(.09, dice).Band(620, .8).Shape(t => Exp(-t / .018)), at + slap, 1.6 * p);
            at += beat * dice.Between(.5, 1.7);
        }
        return y.Low(4200).Fade(.01, .15);
    }

    /// <summary>A chain, link by link. The rates say how many knocks a second it starts and ends with.</summary>
    public static double[] Chain(Dice dice, double seconds, double from, double to)
    {
        var y = Dsp.New(seconds + .5); double at = 0;
        // Links as thick as a thumb: short, dull, and each a little out of tune with the next.
        var links = Enumerable.Range(0, 24).Select(k =>
        {
            double low = dice.Between(620, 1500); var modes = new List<Mode>(); for (int m = 0; m < 16; m++) modes.Add(new(low * Pow(1 + m * dice.Between(.20, .38), 1.1), dice.Between(.012, .045) * (m < 3 ? 1.6 : 1), dice.Around(2.4) * Exp(-m / 9.0)));
            return Dsp.Ring(Steel.Chatter(dice, .03, 4, .007, .00012), .16, modes).Level(1).Mix(Steel.Snap(dice, 700, 6500, .0022, .014), 0, .6);
        }).ToArray();
        while (at < seconds)
        {
            double u = at / seconds; int crowd = 2 + dice.Pick(4); for (int k = 0; k < crowd; k++) y.Mix(links[dice.Pick(links.Length)], at + .05 * dice.Unit() * k, Pow(dice.Unit(), 1.2) * (.5 + .5 * u));
            y.Mix(Steel.Weight(dice, 210, 110, .012, .07, .8), at, .12); at += -Log(dice.Unit() * .8 + .15) / (from + (to - from) * u * u);
        }
        return y.Low(7500);
    }

    /// <summary>The great bell in the tower. Close by it is all strike, and the hum stays when everything else is gone.</summary>
    public static double[] Toll(Dice dice, double hz, double seconds)
    {
        // Pitch, strength and length of the notes in a bell: a hum, a flat third, and pairs that beat against each other because no bell is round.
        var modes = new List<Mode>(); foreach (var (r, g, t) in new[] { (.5, .6, 1.0), (1.0, .6, .5), (1.19, 1.0, .45), (1.5, .35, .3), (2.0, 1.0, .4), (2.5, .5, .25), (2.66, .5, .25), (3.0, .8, .3), (4.16, .8, .2), (5.43, .6, .15), (6.8, .4, .1), (8.2, .3, .08) })
        { modes.Add(new(hz * r, 2.4 * seconds * t, g / r)); modes.Add(new(hz * r + dice.Between(.7, 1.7), 2.2 * seconds * t, .7 * g / r)); }
        // Above the notes that have names lies a crowd that has none. It is what makes the strike sound like metal.
        for (int k = 0; k < 60; k++) { double r = 5 * Pow(9, dice.Unit()); modes.Add(new(hz * r, seconds * .12 * dice.Between(.5, 1.5), .22 * dice.Unit() / r)); }
        var clapper = Dsp.New(.03); clapper.Push(0, .00012, 1); clapper.Push(.0041, .0001, .2);
        var near = Dsp.Ring(clapper, seconds, modes).Level(1).Mix(Dsp.White(.08, dice).Band(2400, .5).Shape(t => Exp(-t / .010)).Level(1), 0, .22).Mix(Steel.Weight(dice, 160, 70, .03, .2, .5), 0, .10);
        // The valley answers.
        var send = new Stereo(near, near.ToArray()); var far = new Hall(3.4, 1.8, 2600, 1.05, .05).Of(send, 2.5).L.Level(1); return Dsp.New(seconds + 2.5).Mix(near).Mix(far, 0, .8).Fade(0, 4);
    }

    /// <summary>Two tons of oak and iron come down in their grooves.</summary>
    public static double[] Portcullis(Dice dice, double fall)
    {
        var y = Dsp.New(fall + 4); y.Mix(Chain(dice, fall, 30, 90).Level(1), 0, .3); var groove = Dsp.Pink(fall, dice).Band(520, .8); for (int i = 0; i < groove.Length; i++) groove[i] *= Pow((double)i / groove.Length, 1.4); y.Mix(groove, 0, 1.6);
        y.Mix(Steel.Weight(dice, 120, 30, .34, 1.6, 1), fall, 1.5).Mix(Dsp.Ring(Steel.Chatter(dice, .08, 6, .018, .0002), 3.2, Steel.Plate(dice, 96, 1.1, 90)).Level(1), fall, .8).Mix(Dsp.Ring(Steel.Chatter(dice, .08, 5, .02, .00008), 2.4, Steel.Plate(dice, 300, .7, 60)).Level(1), fall, .22).Mix(Steel.Snap(dice, 400, 9000, .006), fall, .9);
        y.Mix(Ground.Rubble(dice, 1.4, .5, 10).Level(1), fall + .05, .3).Mix(Chain(dice, .9, 14, 6).Level(1), fall + .15, .16);
        return y.Drive(1.5).Walls(dice, .3, .014, .22, 18, 2400);
    }

    /// <summary>A hinge that sticks and slips. It starts as single knocks, finds a voice, loses it and finds another.</summary>
    public static double[] Hinge(Dice dice, double seconds, double top)
    {
        var f = Dsp.New(seconds); double at = .01, sway = dice.Between(9, 15), lean = dice.Between(.85, 1.2); var grip = Dsp.Drift(seconds, 5, dice);
        while (at < seconds - .03)
        {
            // Every slip is a small crack with a scrape in it. No two take the same time, or it would sing like a machine.
            int i = (int)(at * Dsp.Rate); double u = at / seconds, rate = Max(16, top * (.32 + .68 * Sin(PI * u)) * (1 + .3 * Sin(sway * u)) * (1 + .5 * grip[i])), force = (.5 + .5 * dice.Unit()) * Pow(Sin(PI * u), .6) * Clamp(.75 + .6 * grip[i], .08, 1.1);
            for (int k = 0; k < 72 && i + k < f.Length; k++) f[i + k] += force * (.7 * Exp(-k / 8.0) + .3 * dice.Gauss() * Exp(-k / 20.0)); at += dice.Between(.78, 1.22) / rate;
        }
        var body = new List<Mode>(); foreach (var (hz, q, gain) in new[] { (300.0, 7.0, .8), (560, 12, 1.0), (930, 16, 1.4), (1480, 18, 1.3), (2350, 16, 1.0), (3300, 14, .6) }) { double h = hz * lean * dice.Around(1.08); body.Add(new(h, 2.2 * q / h, gain * dice.Around(1.3) / q)); }
        return Dsp.Ring(f, seconds + .2, body).Level(1).Walls(dice, .3, .012, .2, 14, 3400);
    }

    /// <summary>A tall door on hinges that nobody has oiled for thirty years.</summary>
    public static double[] Door(Dice dice, double swing)
    {
        var y = Dsp.New(swing + 2.2); y.Mix(Steel.Weight(dice, 150, 60, .05, .3, .9), 0, .5).Mix(Dsp.Ring(Steel.Chatter(dice, .05, 4, .012, .0004), .4, [new(140, .12, 1), new(233, .1, .8), new(390, .07, .7), new(610, .05, .5)]).Level(1), 0, .35);
        // The oak groans slowly, so that every slip is heard. The iron answers it, higher and shorter.
        y.Mix(Ground.Creak(dice, swing * .9, 60, 240).Level(1), .1, 1.6).Mix(Hinge(dice, swing * .55, 90).Level(1), .1 + swing * .08, .6).Mix(Hinge(dice, swing * .4, 210).Level(1), .1 + swing * .5, .6);
        var groan = Dsp.Pink(swing, dice).Band(100, 3); for (int i = 0; i < groan.Length; i++) groan[i] *= Sin(PI * i / groan.Length); y.Mix(groan.Level(1), .1, .2);
        y.Mix(Steel.Weight(dice, 105, 34, .2, 1.2, 1), swing, .9).Mix(Dsp.Ring(Steel.Chatter(dice, .05, 3, .03, .0008), .9, [new(62, .5, 1), new(97, .4, .9), new(151, .3, .7), new(214, .2, .5), new(330, .14, .4)]).Level(1), swing, .6);
        return y.Drive(1.2).Walls(dice, .25, .012, .16, 16);
    }

    /// <summary>A pillar breaks and takes its part of the vault along. The ground feels it first.</summary>
    public static double[] Collapse(Dice dice, double seconds, double size)
    {
        var y = Dsp.New(seconds); y.Mix(Steel.Weight(dice, 90, 24, .5 * size, Min(seconds, 2.6), 1), 0, 1.4).Mix(Steel.Snap(dice, 200, 7000, .012), 0, .9);
        var crack = Dsp.New(.5); double at = 0; while (at < .4) { crack.Push(at, .0001 + .0005 * dice.Unit(), dice.Gauss() * Exp(-at / .12)); at += dice.Between(.001, .014); } y.Mix(crack.Low(6000).Level(1), 0, .8);
        y.Mix(Ground.Rubble(dice, seconds * .9, 2.1 * size, (int)(26 * size)).Level(1), .1, 1).Mix(Ground.Rubble(dice, seconds * .7, .7, 34).Level(1), .35, .55);
        var roar = Dsp.Pink(seconds, dice).Low(230).High(30); for (int i = 0; i < roar.Length; i++) { double t = (double)i / Dsp.Rate; roar[i] *= Dsp.Ease(t / .15) * Exp(-t / (seconds * .28)); } y.Mix(roar.Level(1), 0, .9);
        return y.Drive(1.6).Fade(.0005, .8);
    }

    /// <summary>
    /// Thunder from a few hundred metres. A bolt is long and bent, so its parts arrive one after another: first a tearing crack from the nearest one,
    /// then blows from farther up, each duller than the one before, and a roll that the mountains hand on to each other.
    /// </summary>
    public static double[] Roll(Dice dice, double seconds)
    {
        var y = Dsp.New(seconds); var tear = Dsp.New(1.2); double at = 0; while (at < .55) { tear.Push(at, .00015 + .0006 * dice.Unit(), dice.Gauss() * (.25 + Exp(-Pow((at - .16) / .09, 2)))); at += dice.Between(.0006, .007); }
        y.Mix(tear.Low(5200).High(120).Level(1), 0, .75);
        for (int k = 0; k < 11; k++)
        {
            double when = .12 + (seconds * .62) * Pow((k + dice.Unit() * .8) / 11, 1.5), dark = 900 * Exp(-when / 1.5) + 95, length = dice.Between(.35, .8) + when * .16, loud = dice.Between(.45, 1) * Exp(-when / (seconds * .34));
            var blow = Dsp.Pink(length * 4, dice).Low(dark).Low(dark * 1.6).High(26).Shape(t => Dsp.Ease(t / (.02 + .05 * when)) * Exp(-t / length)); y.Mix(blow.Level(1), when, loud);
        }
        y.Mix(Steel.Weight(dice, 70, 26, .5, 2.2, 1), .15, .8); var swell = Dsp.Drift(seconds, 1.6, dice); var bed = Dsp.Pink(seconds, dice).Low(130).Low(200).High(28); for (int i = 0; i < bed.Length; i++) { double t = (double)i / Dsp.Rate; bed[i] *= Dsp.Ease(t / .5) * Exp(-t / (seconds * .3)) * (1 + .7 * swell[i]); }
        return y.Mix(bed.Level(1), 0, .7).Drive(1.3).Fade(.0005, 2.5);
    }

    /// <summary>A window goes: first the pane, then every shard for itself.</summary>
    public static double[] Glass(Dice dice)
    {
        var y = Dsp.New(2); y.Mix(Steel.Snap(dice, 1500, 15000, .004), 0, 1).Mix(Steel.Weight(dice, 260, 120, .02, .12), 0, .3);
        for (int i = 0; i < 90; i++) { double u = Pow(dice.Unit(), 1.5), hz = 1800 * Pow(5, dice.Unit()); y.Mix(Dsp.Ring(Steel.Chatter(dice, .02, 1 + dice.Pick(3), .008, .00004), .4, [new(hz, .16, 1), new(hz * 1.56, .11, .7), new(hz * 2.3, .08, .5), new(hz * 3.1, .05, .3)]).Level(1), .01 + 1.3 * u, .3 * (1 - .7 * u) * Pow(dice.Unit(), 1.6)); }
        return y.Drive(1.2).Walls(dice, .15);
    }

    /// <summary>A sword leaves its scabbard.</summary>
    public static double[] Draw(Dice dice)
    {
        var blade = Steel.Blade(dice, .92, .4, 1.1, 1.8); var y = Dsp.New(2.2); y.Mix(Steel.Slide(dice, blade, .42, .05, .95, 1.4).Level(1), 0, .8).Mix(Dsp.White(.4, dice).Band(2100, .7).Shape(t => Pow(Sin(PI * Min(1, t / .4)), 1.4)), 0, .22);
        var tip = Dsp.New(.01); tip.Push(0, .00004, 1); return y.Mix(Dsp.Ring(tip, 1.7, blade).Level(1), .41, .5).Walls(dice, .12);
    }

    /// <summary>A chisel on the brow of a helmet.</summary>
    public static double[] Chisel(Dice dice)
    {
        var y = Dsp.New(1.3); var hit = Steel.Chatter(dice, .02, 3, .005, .00005); y.Mix(Dsp.Ring(hit, 1.2, Steel.Plate(dice, 640, .5, 70)).Level(1), 0, .7).Mix(Dsp.Ring(hit, .7, [new(2650, .3, 1), new(5210, .2, .8), new(7900, .10, .3), new(11200, .06, .15)]).Level(1), 0, .6).Mix(Steel.Weight(dice, 240, 110, .03, .2, .6), 0, .4).Mix(Steel.Snap(dice, 2500, 15000, .002), 0, .7);
        return y.Mix(Ground.Grains(dice, .3, 500, 2500, 9000, .0014, t => Exp(-t / .08)).Level(1), .01, .14).Drive(1.2).Walls(dice, .16);
    }

    /// <summary>A cork, three swallows and a breath.</summary>
    public static double[] Drink(Dice dice)
    {
        var y = Dsp.New(2.3); y.Mix(Dsp.Ring(Steel.Chatter(dice, .01, 1, .001, .0009), .08, [new(520, .03, 1), new(910, .018, .6)]).Level(1), 0, .6).Mix(Steel.Snap(dice, 500, 5000, .004), 0, .25); double at = .3;
        for (int k = 0; k < 3; k++)
        {
            // Air goes up into the flask as the drink comes down: one big bubble that rises in pitch as it shrinks, and small ones around it.
            double length = dice.Between(.10, .14), low = dice.Between(190, 240), high = low * dice.Between(1.7, 2.1), phase = 0; var gulp = Dsp.New(length + .08);
            for (int i = 0; i < gulp.Length; i++) { double t = (double)i / Dsp.Rate, u = t / length; phase += Tau * (low + (high - low) * Pow(Min(1.2, u), 1.6)) / Dsp.Rate; gulp[i] = (Sin(phase) + .35 * Sin(2 * phase) + .12 * Sin(3 * phase)) * Dsp.Ease(t / .012) * Exp(-Pow(Max(0, u - .55) / .35, 2)) * (.75 + .25 * Sin(Tau * 31 * t)); }
            y.Mix(gulp, at, .9); for (int b = 0; b < 12; b++) y.Mix(Ground.Bubble(dice, dice.Between(420, 1500)), at + .2 * dice.Unit(), .30 * dice.Unit());
            // Then the throat shuts behind it.
            y.Mix(Steel.Snap(dice, 300, 2200, .006), at + length + .03, .35).Mix(Steel.Weight(dice, 150, 80, .02, .08, .7), at + length + .03, .35); at += dice.Between(.36, .43);
        }
        return y.Low(3800).Mix(Voices.Pant(dice, false, .5).Level(1), at + .05, .22);
    }

    /// <summary>A body that is mist for a moment: the air closes where it stood and opens where it stands.</summary>
    public static double[] Veil(Dice dice)
    {
        double seconds = dice.Between(.62, .8), split = seconds * dice.Between(.40, .48); var y = Dsp.New(seconds + .3); var sweep = Dsp.Pink(seconds, dice); var low = new Svf();
        for (int i = 0; i < sweep.Length; i++)
        {
            // It is drawn in like a breath, stops, and is let go again more slowly.
            double t = (double)i / Dsp.Rate, inward = t < split ? Pow(t / split, 2.6) : 0, outward = t >= split ? Exp(-(t - split) / .11) : 0; low.Run(sweep[i], 300 + 3400 * inward + 1500 * outward, 1.6); sweep[i] = low.Lp * (inward + .8 * outward * Dsp.Ease((t - split) / .02));
        }
        return y.Mix(sweep.Level(1), 0, 1).Mix(Steel.Weight(dice, 95, 48, .06, .3, .3), split, .5).Mix(Voices.Pant(dice, true, .35).Level(1), split - .1, .18).Fade(.01, .15);
    }

    /// <summary>Wings as wide as a gate, three or four beats of them.</summary>
    public static double[] Wings(Dice dice)
    {
        var y = Dsp.New(2.6); double at = .02, gap = dice.Between(.40, .46);
        for (int k = 0; k < 4; k++)
        {
            // Down goes the air, and up snaps the skin.
            double p = 1 - .17 * k, push = .17, hz = dice.Between(120, 170); y.Mix(Dsp.Pink(.42, dice).Band(hz, .7).Shape(t => Pow(Clamp(t / push, 0, 1), 1.6) * Exp(-Max(0, t - push) / .06)).Level(1), at, p).Mix(Dsp.Pink(.42, dice).Band(640, .6).Shape(t => Pow(Clamp(t / push, 0, 1), 2.4) * Exp(-Max(0, t - push) / .035)).Level(1), at, .5 * p);
            y.Mix(Steel.Weight(dice, 80, 42, .07, .3, .4), at + push, .55 * p).Mix(Dsp.White(.06, dice).Band(1300, .7).Shape(t => Exp(-t / .008)).Level(1), at + push + .01, .32 * p); at += gap * (1 + .07 * k) * dice.Between(.95, 1.05);
        }
        return y.Low(5000).Drive(1.2).Fade(.01, .3);
    }

    /// <summary>A cloak as long as a man opens all at once: a push of air, one great soft clap, and the hem that runs after it.</summary>
    public static double[] Cloak(Dice dice)
    {
        double push = dice.Between(.13, .17); var y = Dsp.New(1.5);
        y.Mix(Dsp.Pink(.5, dice).Band(210, .6).Shape(t => Pow(Clamp(t / push, 0, 1), 2) * Exp(-Max(0, t - push) / .09)).Level(1), 0, .8).Mix(Dsp.Pink(.5, dice).Band(900, .5).Shape(t => Pow(Clamp(t / push, 0, 1), 3) * Exp(-Max(0, t - push) / .045)).Level(1), 0, .45);
        y.Mix(Steel.Weight(dice, 105, 44, .06, .45, .5), push, .9).Mix(Dsp.White(.12, dice).Band(1500, .6).Shape(t => Exp(-t / .014)).Level(1), push, .5).Mix(Dsp.Pink(.2, dice).Band(520, .7).Shape(t => Exp(-t / .04)).Level(1), push, .7);
        double at = push + .12; for (int k = 0; k < 7; k++) { double p = .34 * Pow(.74, k); y.Mix(Dsp.Pink(.12, dice).Band(dice.Between(380, 760), .8).Shape(t => Dsp.Ease(t / .012) * Exp(-t / .025)).Level(1), at, p); at += dice.Between(.07, .12); }
        return y.Low(5200).Drive(1.2).Fade(.005, .3);
    }

    /// <summary>Hundreds of small feathers of black steel that lie on each other and move with a step.</summary>
    public static double[] Feathers(Dice dice)
    {
        double seconds = dice.Between(.30, .42), first = seconds * dice.Between(.25, .4); double Busy(double t) => .15 + Exp(-Pow((t - first) / .05, 2)) + .5 * Exp(-Pow((t - 2.1 * first) / .06, 2));
        var y = Dsp.New(seconds + .1); y.Mix(Ground.Grains(dice, seconds, 1500, 2600, 9500, .0016, t => Min(1, Busy(t)), 3).Level(1), 0, 1).Mix(Steel.Rings(dice, seconds, 120, t => Min(1, Busy(t))).Level(1), 0, .35);
        var rub = Dsp.White(seconds, dice).Band(4200, .6); return y.Mix(rub.Shape(t => Min(1, Busy(t)) * Sin(PI * Min(1, t / seconds))).Level(1), 0, .25).High(900).Low(9000).Fade(.004, .08);
    }

    /// <summary>Wings of skin, and the voice of something small.</summary>
    public static double[] Bat(Dice dice)
    {
        double seconds = dice.Between(.8, 1.3); var y = Dsp.New(seconds); double at = 0, beat = dice.Between(.055, .075); while (at < seconds - .05) { double e = Sin(PI * at / seconds); y.Mix(Dsp.Pink(.05, dice).Band(dice.Between(500, 900), .8).Shape(t => Sin(PI * Min(1, t / .045))), at, 2.4 * e); at += beat * dice.Between(.9, 1.1); }
        for (int k = 0; k < 5 + dice.Pick(5); k++) { double len = dice.Between(.012, .035), hz = dice.Between(5200, 8800), p = 0; var c = Dsp.New(len); for (int i = 0; i < c.Length; i++) { double u = (double)i / c.Length; p += Tau * hz * (1.25 - .5 * u) / Dsp.Rate; c[i] = (Sin(p) + .4 * Sin(2 * p)) * Sin(PI * u); } y.Mix(c, dice.Unit() * (seconds - .05), .22 * dice.Unit()); }
        return y;
    }

    /// <summary>A raven takes off: claws let go, stiff feathers beat hard, and every beat is farther away than the last.</summary>
    public static double[] Flutter(Dice dice)
    {
        var y = Dsp.New(2.1); int beats = 8 + dice.Pick(3); double at = .05, gap = dice.Between(.118, .140);
        y.Mix(Ground.Grains(dice, .07, 700, 2200, 8000, .0011, t => Exp(-t / .03)).Level(1), 0, .20);
        for (int k = 0; k < beats; k++)
        {
            // Down: the air is pressed through the feathers and they hum a little. Up: they fold and only hiss.
            double u = (double)k / beats, far = Pow(1 - .82 * u, 1.3) * dice.Between(.85, 1.1), dull = 1 - .55 * u, push = dice.Between(.026, .040), hz = dice.Between(620, 900) * dull;
            y.Mix(Dsp.Pink(.16, dice).Band(hz, .8).Shape(t => Pow(Min(1, t / push), 1.8) * Exp(-Max(0, t - push) / .024)).Level(1), at, far);
            y.Mix(Dsp.White(.12, dice).Band(2700 * dull, .5).Shape(t => Pow(Min(1, t / push), 3) * Exp(-Max(0, t - push) / .013)).Level(1), at, .46 * far * dull).Mix(Steel.Weight(dice, 190, 95, .02, .06, .4), at + .7 * push, .26 * far);
            y.Mix(Dsp.White(.10, dice).Band(3900 * dull, .8).Shape(t => Pow(Sin(PI * Min(1, t / .055)), 2)).Level(1), at + .5 * gap, .16 * far * dull);
            at += gap * (1 + .045 * k) * dice.Between(.92, 1.08);
        }
        return y.High(130).Low(9000).Drive(1.1).Fade(.002, .25);
    }

    /// <summary>A stiff old page is lifted, bends over with a rush of air and falls flat.</summary>
    public static double[] Paper(Dice dice)
    {
        double turn = dice.Between(.34, .46), seconds = turn + .34; var y = Dsp.New(seconds); double Rush(double t) => Pow(Clamp(t / turn, 0, 1), 1.7) * (t < turn ? 1 : Exp(-(t - turn) / .035));
        // The sheet rubs the air and itself. It crackles where it bends, and the bend runs over it.
        var rub = Dsp.White(seconds, dice); var rough = Dsp.Drift(seconds, 38, dice); var f = new Svf(); var swish = Dsp.New(seconds);
        for (int i = 0; i < swish.Length; i++) { double t = (double)i / Dsp.Rate; f.Run(rub[i], 1100 + 2600 * Rush(t), .7); swish[i] = f.Bp * Rush(t) * (.35 + .65 * Abs(rough[i])); }
        y.Mix(swish.Level(1), 0, .7);
        double at = dice.Between(0, .02); while (at < turn + .05) { double hz = 1300 * Pow(3.4, dice.Unit()), p = Pow(dice.Unit(), 2) * (.35 + .65 * Rush(at)); y.Mix(Dsp.White(.02, dice).Band(hz, 1.4).Shape(t => Exp(-t / .0022)).Level(1), at, .55 * p); at += -Log(dice.Unit() + 1e-9) / 60; }
        // Then it lies down on the others.
        y.Mix(Dsp.Pink(.12, dice).Band(330, .7).Shape(t => Dsp.Ease(t / .006) * Exp(-t / .018)).Level(1), turn, .75).Mix(Dsp.White(.08, dice).Band(1900, .5).Shape(t => Exp(-t / .012)).Level(1), turn, .5);
        return y.High(160).Low(8500).Fade(.004, .1);
    }

    /// <summary>A heart, heard from inside.</summary>
    public static double[] Heart(Dice dice) { var y = Dsp.New(.7); return y.Mix(Orchestra.Drum(43, .5, .22, 0), 0, 1).Mix(Orchestra.Drum(52, .34, .18, 1), .25, .7).Low(210); }

    /// <summary>What the light does to him.</summary>
    public static double[] Sear(Dice dice, double seconds)
    {
        double whole = seconds + 1.5; var y = Dsp.New(whole); var a = Dsp.White(whole, dice); var move = Dsp.Drift(whole, 19, dice); var f = new Svf(); for (int i = 0; i < y.Length; i++) { f.Run(a[i], 6800 * Pow(2, .35 * move[i]), .6); y[i] = .30 * f.Bp * (.6 + .5 * Abs(move[i])); }
        y.Mix(Ground.Grains(dice, whole - .1, 2600, 2500, 14000, .0009, _ => .8, 3), 0, .8).Mix(Dsp.Pink(whole, dice).Band(900, .7), 0, .35); return Weave(y, 1.5);
    }

    /// <summary>A body burns to ash from inside: it takes a breath, embers run through it, and what is left sinks down like snow.</summary>
    public static double[] Ash(Dice dice)
    {
        double seconds = 3.6, burn = dice.Between(1.9, 2.3); var y = Dsp.New(seconds); var air = Dsp.Pink(seconds, dice); var flutter = Dsp.Drift(seconds, 13, dice); var f = new Svf(); double Glow(double t) => Dsp.Ease(t / .35) * (t < burn ? 1 - .35 * t / burn : .65 * Exp(-(t - burn) / .28));
        for (int i = 0; i < y.Length; i++) { double t = (double)i / Dsp.Rate; f.Run(air[i], 260 + 1500 * Dsp.Ease(t / burn), .8); y[i] = 1.5 * f.Lp * Glow(t) * (1 + .35 * flutter[i]); }
        y.Level(1).Scale(.55).Mix(Ground.Grains(dice, seconds - .3, 1500, 1800, 12000, .0011, t => Min(1, .9 * Glow(t)), 3).Level(1), .05, .55);
        double at = .15; while (at < burn + .3) { double hz = 1100 * Pow(5, dice.Unit()), power = Pow(dice.Unit(), 3) + .08; var force = Dsp.New(.01); force.Push(0, dice.Between(.00004, .00016), 1); y.Mix(Dsp.Ring(force, .04, [new(hz, .009, 1), new(hz * 1.7, .006, .6), new(hz * .45, .012, .5)]).Level(1), at, .55 * power); at += -Log(dice.Unit() + 1e-9) / 20; }
        // Then it lets go, and the ash comes down.
        y.Mix(Dsp.Pink(1.4, dice).Band(520, .5).Shape(t => Dsp.Ease(t / .16) * Exp(-Max(0, t - .16) / .30)).Level(1), burn - .12, .6).Mix(Ground.Grains(dice, 1.2, 2600, 2600, 9000, .0009, t => Exp(-Pow((t - .3) / .22, 2)), 3).Level(1), burn, .22);
        return y.Mix(Steel.Weight(dice, 70, 38, .12, .7, .4), .02, .35).Low(9500).Drive(1.15).Walls(dice, .12, .01, .08, 9, 3000).Fade(.01, .5);
    }

    /// <summary>Heavy old cloth is torn from top to bottom: thread by thread, faster and faster, and then it hangs loose.</summary>
    public static double[] Tear(Dice dice)
    {
        double rip = dice.Between(.38, .62), seconds = rip + .7; var y = Dsp.New(seconds); double at = .01; double Pull(double t) { double u = t / rip; return Pow(Clamp(u, 0, 1), .35) * (.55 + .45 * u); }
        // A rip is a row of small pops. Their rate is the pitch that rises.
        var threads = Dsp.New(rip + .02); while (at < rip) { double u = at / rip; threads.Push(at, dice.Between(.00005, .00016), dice.Between(.3, 1) * Pull(at)); at += dice.Between(.4, 1.6) / (170 + 620 * u * u); }
        y.Mix(Dsp.Ring(threads, rip + .1, [new(760, .007, .8), new(1500, .005, 1), new(2600, .004, .9), new(4200, .003, .7), new(6900, .002, .4)]).Level(1), 0, .8);
        var rub = Dsp.White(rip + .05, dice).Band(2300, .6); var rough = Dsp.Drift(rip + .05, 70, dice); for (int i = 0; i < rub.Length; i++) { double t = (double)i / Dsp.Rate; rub[i] *= Pull(t) * (.35 + .65 * Abs(rough[i])) * (t < rip ? 1 : 0); } y.Mix(rub.Level(1), 0, .5);
        y.Mix(Dsp.Pink(rip + .1, dice).Band(280, .7).Shape(t => Pull(t) * (t < rip ? 1 : Exp(-(t - rip) / .02))).Level(1), 0, .35);
        for (int k = 0; k < 3; k++) y.Mix(Dsp.Pink(.16, dice).Band(dice.Between(210, 420), .8).Shape(t => Pow(Clamp(t / .04, 0, 1), 2) * Exp(-Max(0, t - .04) / .022)).Level(1), rip + .02 + k * dice.Between(.11, .17), .5 * Pow(.6, k));
        return y.High(100).Low(8500).Drive(1.2).Walls(dice, .1, .01, .07, 8, 3200).Fade(.002, .2);
    }
}
