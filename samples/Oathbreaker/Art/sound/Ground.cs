using static System.Math;

/// <summary>What a boot finds under it.</summary>
static class Ground
{
    // A crowd of small grains, each a short knock of its own pitch. Snow, gravel and rubble differ in how many and how big.
    public static double[] Grains(Dice dice, double seconds, double perSecond, double low, double high, double length, Func<double, double> busy, double sharp = 2)
    {
        var y = Dsp.New(seconds + .05); double at = 0;
        while (at < seconds)
        {
            double e = busy(at);
            if (dice.Unit() < e)
            {
                double hz = low * Pow(high / low, dice.Unit()), len = length * dice.Around(2) * Pow(low / hz, .3); int n = Max(8, (int)(len * Dsp.Rate)), first = (int)(at * Dsp.Rate); double g = Pow(dice.Unit(), sharp) * (.25 + .75 * e), p = dice.Between(0, Tau), wide = dice.Between(.3, 1);
                double hold = 0; for (int i = 0; i < n && first + i < y.Length; i++) { double t = (double)i / n; hold += .5 * (dice.White() - hold); y[first + i] += g * Exp(-5 * t) * Min(1, i / 3.0) * ((1 - wide) * Sin(p + Tau * hz * i / Dsp.Rate) + wide * hold * Cos(p + Tau * hz * i / Dsp.Rate)); }
            }
            at += -Log(dice.Unit() + 1e-9) / perSecond;
        }
        return y;
    }
    // Heel, then ball. Both rise fast and the ball rolls off slowly.
    private static double Roll(double t, double heel, double ball) => 1.0 * Exp(-Pow((t - .018) / .016, 2)) * heel + ball * (t > .06 ? Pow(Min(1, (t - .06) / .03), 2) * Exp(-(t - .09 < 0 ? 0 : t - .09) / .045) : 0);

    public static double[] Snow(Dice dice, double weight)
    {
        double seconds = .42; var y = Dsp.New(seconds); double ball = dice.Between(.7, 1);
        y.Mix(Grains(dice, .3, 5200, 500, 5200, .0028, t => Roll(t, .75, ball)).Level(1), 0, .8);
        y.Mix(Grains(dice, .3, 900, 180, 1100, .009, t => Roll(t, .8, ball)).Level(1), 0, .55);
        // Cold snow squeaks when it is pressed: crystals that stick and slip.
        var squeak = Dsp.New(.2); double at = .05, gap = 1 / dice.Between(260, 420); while (at < .16) { squeak.Push(at, .0003, dice.Between(.3, 1) * Sin(PI * (at - .05) / .11)); at += gap * dice.Between(.8, 1.2); }
        y.Mix(Dsp.Ring(squeak, .25, [new(860, .014, 1), new(1480, .012, .9), new(2350, .009, .6)]).Level(1), 0, .2);
        y.Mix(Steel.Weight(dice, 105, 52, .045, .25, .9), .008, .5 * weight);
        return y.Low(7800).Drive(1.3).Fade(.001, .06);
    }

    public static double[] Stone(Dice dice, double weight)
    {
        double seconds = .5; var y = Dsp.New(seconds); double ball = dice.Between(.055, .085);
        foreach (var (at, gain) in new[] { (0.0, 1.0), (ball, dice.Between(.4, .7)) })
        {
            // An iron sole on a flagstone: a dull knock with a hard edge. Stone itself hardly rings.
            y.Mix(Dsp.Ring(Steel.Chatter(dice, .01, 3, .0016, .00016), .2, [new(dice.Between(190, 260), .045, 1), new(dice.Between(420, 560), .035, .8), new(dice.Between(900, 1300), .025, .55), new(dice.Between(1900, 2600), .018, .4), new(dice.Between(3300, 4600), .012, .22)]).Level(1), at, .8 * gain);
            y.Mix(Steel.Snap(dice, 1300, 9000, .003), at, .6 * gain).Mix(Steel.Weight(dice, 190, 80, .024, .16, .8), at, .32 * weight * gain);
            // The nails of the sole.
            y.Mix(Dsp.Ring(Steel.Chatter(dice, .02, 4, .003, .00006), .12, Steel.Plate(dice, 2300, .05, 24)).Level(1), at + .002, .2 * gain);
        }
        y.Mix(Grains(dice, .2, 1500, 1400, 7000, .0016, t => Exp(-Pow((t - ball - .02) / .035, 2))).Level(1), 0, .26);
        return y.Drive(1.25).Walls(dice, .12, .007, .05).Fade(.0003, .06);
    }

    public static double[] Wood(Dice dice, double weight)
    {
        double seconds = .55; var y = Dsp.New(seconds); double ball = dice.Between(.06, .09), board = dice.Between(.88, 1.14);
        foreach (var (at, gain) in new[] { (0.0, 1.0), (ball, dice.Between(.45, .75)) })
        {
            var plank = new List<Mode>(); foreach (var (hz, g) in new[] { (88.0, 1.0), (143, .9), (231, .8), (318, .5), (467, .45), (702, .3), (1040, .2), (1530, .13) }) plank.Add(new(hz * board * dice.Between(.96, 1.04), .13 / (1 + hz / 420) + .02, g * dice.Around(1.4)));
            y.Mix(Dsp.Ring(Steel.Chatter(dice, .01, 2, .003, .0004), .4, plank).Level(1), at, .9 * gain).Mix(Steel.Snap(dice, 700, 5200, .003), at, .22 * gain).Mix(Steel.Weight(dice, 110, 58, .05, .25, .6), at, .4 * weight * gain);
        }
        if (dice.Unit() < .6) y.Mix(Creak(dice, .2, dice.Between(120, 200), dice.Between(150, 320)).Level(1), .08, .05);
        return y.Drive(1.2).Walls(dice, .09).Fade(.0003, .06);
    }

    /// <summary>Old timber under load: a fibre that sticks, slips and sticks again.</summary>
    public static double[] Creak(Dice dice, double seconds, double from, double to)
    {
        var f = Dsp.New(seconds); double at = 0; var wave = Dsp.Drift(seconds, 9, dice);
        while (at < seconds) { double u = at / seconds, rate = (from + (to - from) * u) * (1 + .35 * wave[Min(f.Length - 1, (int)(at * Dsp.Rate))]) * .32; f.Push(at, .0005, Sin(PI * u) * dice.Between(.4, 1)); at += dice.Between(.9, 1.1) / Max(8, rate); }
        return Dsp.Ring(f, seconds + .1, [new(310, .03, 1), new(540, .03, .9), new(890, .022, .8), new(1420, .016, .5), new(2300, .01, .25)]);
    }

    public static double[] Water(Dice dice, double weight)
    {
        double seconds = .7; var y = Dsp.New(seconds);
        var splash = Dsp.Pink(.5, dice); var f = new Svf(); for (int i = 0; i < splash.Length; i++) { double t = (double)i / Dsp.Rate; f.Run(splash[i], 500 + 2600 * Exp(-t / .07), .8); splash[i] = f.Bp * (Exp(-t / .055) + .3 * Exp(-Pow((t - .15) / .06, 2))); }
        y.Mix(splash.Level(1), 0, .8).Mix(Grains(dice, .45, 2600, 1500, 9000, .0016, t => Exp(-t / .13)).Level(1), .01, .5).Mix(Steel.Weight(dice, 120, 50, .05, .3, .8), 0, .5 * weight);
        for (int i = 0; i < 170; i++) { double u = Pow(dice.Unit(), 1.6); y.Mix(Bubble(dice, 700 * Pow(9, dice.Unit())), .02 + .5 * u, .16 * (1 - .7 * u) * Pow(dice.Unit(), 2)); }
        return y.Drive(1.2).Fade(.001, .1);
    }
    /// <summary>One bubble that closes, or one drop that falls: the smaller, the higher.</summary>
    public static double[] Bubble(Dice dice, double hz)
    {
        double len = Clamp(16 / hz, .006, .09); var b = Dsp.New(len); double phase = 0;
        for (int j = 0; j < b.Length; j++) { double t = (double)j / b.Length; phase += Tau * hz * (1 + .35 * t * t) / Dsp.Rate; b[j] = Sin(phase) * Exp(-4.5 * t) * Min(1, j / 20.0); }
        return b.Fade(0, len * .2);
    }

    public static double[] Dirt(Dice dice, double weight)
    {
        double seconds = .4; var y = Dsp.New(seconds);
        y.Mix(Grains(dice, .24, 2100, 260, 3400, .004, t => Roll(t, 1, .7)).Level(1), 0, .6).Mix(Steel.Weight(dice, 120, 54, .05, .25, 1), .002, .8 * weight).Mix(Steel.Snap(dice, 300, 2600, .007), 0, .3);
        return y.Low(6000).Drive(1.2).Fade(.0005, .06);
    }

    /// <summary>Loose stone: blocks that knock and grind, dust that runs after them.</summary>
    public static double[] Rubble(Dice dice, double seconds, double size, int blocks)
    {
        var y = Dsp.New(seconds);
        for (int i = 0; i < blocks; i++)
        {
            double u = Pow(dice.Unit(), 1.35), at = u * seconds * .78, big = size * dice.Around(1.8) * (1 - .55 * u), hz = 150 / big;
            var block = new List<Mode>(); for (int m = 0; m < 9; m++) block.Add(new(hz * (1 + m * dice.Between(.7, 1.1)), .05 * Sqrt(big) + .015, dice.Around(1.6) / (1 + .25 * m)));
            y.Mix(Dsp.Ring(Steel.Chatter(dice, .05, 1 + dice.Pick(4), .014, .0005 * big), .35, block).Level(1), at, dice.Between(.2, .8) * Sqrt(big)); y.Mix(Steel.Weight(dice, 95 / big, 34 / Sqrt(big), .08 * big, .5, 1), at, .5 * big * (1 - .5 * u));
        }
        y.Mix(Grains(dice, seconds * .9, 1700, 300, 5200, .004, t => Pow(1 - t / seconds, 1.6)).Level(1), .02, .4);
        var dust = Dsp.Pink(seconds, dice).Low(2600).High(300).Shape(t => Pow(Sin(PI * Pow(t / seconds, .4)), 1.5)); y.Mix(dust.Level(1), 0, .13);
        return y.Drive(1.5).Walls(dice, .2, .01, .11, 12, 2600).Fade(.001, .3);
    }

    /// <summary>Old bones that a boot goes through: hollow, dry and light, each with its own length, and a few that roll on over the stone.</summary>
    public static double[] Bones(Dice dice)
    {
        double seconds = 1.1, at = .004; var y = Dsp.New(seconds); int count = 5 + dice.Pick(5);
        for (int k = 0; k < count; k++)
        {
            // A long bone is a tube: it rings like a bar and sounds like a flute that has been stopped. It rocks on its two ends until it lies.
            double hz = 470 * Pow(3.4, dice.Unit()), power = Pow(.80, k) * dice.Between(.5, 1), gap = dice.Between(.035, .075); double[] bar = [1, 2.76, 5.40]; var bone = new List<Mode> { new(hz * .62, .020, .7) };
            for (int m = 0; m < bar.Length; m++) bone.Add(new(hz * bar[m] * dice.Around(1.03), .024 / (1 + .9 * m), 1 / (1 + .8 * m))); int rocks = 1 + dice.Pick(4); double t = at;
            for (int r = 0; r < rocks && t < seconds - .1; r++) { y.Mix(Dsp.Ring(Steel.Chatter(dice, .012, 1, .01, .00016), .09, bone).Level(1), t, power * Pow(.62, r)); y.Mix(Steel.Snap(dice, 1800, 8000, .0012, .012), t, .3 * power * Pow(.62, r)); t += gap * Pow(.80, r); }
            at += dice.Between(.012, .075) * (1 + .22 * k);
        }
        y.Mix(Steel.Weight(dice, 150, 90, .02, .12, .6), 0, .22).Mix(Grains(dice, .5, 700, 1500, 8000, .0012, t => Exp(-t / .16)).Level(1), .01, .16);
        return y.High(240).Drive(1.15).Walls(dice, .14, .008, .06, 9, 4200).Fade(.0005, .2);
    }

    /// <summary>Old oak gives way: it groans for a moment, cracks along its grain, and boards fall on stone.</summary>
    public static double[] Timber(Dice dice)
    {
        double seconds = 2.2, crack = dice.Between(.10, .18); var y = Dsp.New(seconds);
        List<Mode> Board(double low) { var plank = new List<Mode>(); foreach (var (r, g) in new[] { (1.0, 1.0), (1.63, .9), (2.6, .8), (3.7, .6), (5.4, .45), (8.1, .3), (12, .2) }) plank.Add(new(low * r * dice.Between(.95, 1.05), .26 / (1 + low * r / 520) + .022, g * dice.Around(1.4))); return plank; }
        y.Mix(Creak(dice, .34, 190, 520).Level(1), 0, .42);
        // The grain tears in steps, fast at first. Every step is a snap with the whole board behind it.
        double at = crack, gap = .007; for (int k = 0; k < 26 + dice.Pick(10); k++) { double p = Pow(.92, k) * dice.Between(.3, 1); y.Mix(Steel.Snap(dice, 1100, 10000, .0012 + .001 * dice.Unit(), .02), at, .8 * p).Mix(Dsp.Ring(Steel.Chatter(dice, .01, 1, .01, .0002), .25, Board(dice.Between(300, 760))).Level(1), at, .6 * p); at += gap * dice.Between(.5, 1.8); gap *= 1.16; }
        y.Mix(Steel.Weight(dice, 140, 60, .04, .25, .3), crack, .3);
        // Then the pieces come down, turn over and lie.
        for (int k = 0; k < 5 + dice.Pick(3); k++) { double t = crack + .22 + 1.0 * Pow(dice.Unit(), 1.2), p = dice.Between(.3, .8) * (1 - .3 * t); var board = Board(dice.Between(180, 460)); y.Mix(Dsp.Ring(Steel.Chatter(dice, .3, 2 + dice.Pick(4), dice.Between(.05, .11), .0004), .5, board).Level(1), t, p).Mix(Steel.Snap(dice, 1200, 6000, .002, .02), t, .2 * p); }
        y.Mix(Grains(dice, .8, 200, 1800, 8000, .002, t => Exp(-t / .25)).Level(1), crack + .03, .14);
        return y.High(70).Drive(1.3).Walls(dice, .12, .008, .06, 9, 3800).Fade(.001, .3);
    }

    /// <summary>A laid table goes over: pewter plates that ring and spin down, clay that breaks, and spoons.</summary>
    public static double[] Dishes(Dice dice)
    {
        double seconds = 2.4; var y = Dsp.New(seconds);
        for (int k = 0; k < 4 + dice.Pick(3); k++)
        {
            // Pewter is soft: it clanks and hardly sings. A plate on its rim rolls round faster and faster until it lies flat.
            double at = .01 + .6 * Pow(dice.Unit(), 1.4), p = dice.Between(.4, 1), low = dice.Between(360, 780); var plate = Steel.Plate(dice, low, .24, 30); y.Mix(Dsp.Ring(Steel.Chatter(dice, .02, 3, .006, .00016), .4, plate).Level(1), at, .7 * p);
            if (dice.Unit() < .6) { var spin = Dsp.New(1.3); double t = .10, gap = dice.Between(.085, .12), g = .5; while (gap > .012 && t < 1.25) { spin.Push(t, .0002, g * dice.Between(.8, 1.2)); t += gap; gap *= .90; g *= .955; } y.Mix(Dsp.Ring(spin, 1.5, plate).Level(1), at, .38 * p); }
        }
        for (int k = 0; k < 3 + dice.Pick(3); k++)
        {
            // Clay is one dull knock and then many small bright ones.
            double at = .03 + .7 * dice.Unit(), p = dice.Between(.4, .9), hz = dice.Between(480, 980); y.Mix(Dsp.Ring(Steel.Chatter(dice, .01, 1, .01, .0003), .15, [new(hz, .045, 1), new(hz * 1.9, .032, .8), new(hz * 3.3, .02, .5)]).Level(1), at, .7 * p).Mix(Steel.Snap(dice, 1500, 9000, .002, .02), at, .5 * p);
            for (int j = 0; j < 7; j++) { double shard = dice.Between(1100, 3600); y.Mix(Dsp.Ring(Steel.Chatter(dice, .03, 1 + dice.Pick(3), .012, .00008), .12, [new(shard, .035, 1), new(shard * 1.7, .022, .6), new(shard * 2.6, .014, .4)]).Level(1), at + .02 + .35 * Pow(dice.Unit(), 1.6), .22 * p * dice.Between(.3, 1)); }
        }
        return y.Mix(Steel.Weight(dice, 150, 70, .04, .3, .8), 0, .3).Drive(1.25).Walls(dice, .16, .01, .09, 10, 4200).Fade(.0005, .3);
    }
}
