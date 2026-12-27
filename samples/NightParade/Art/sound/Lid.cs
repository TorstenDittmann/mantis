using static System.Math;
using static Tapes;

/// <summary>What lies under the bell of the drowned temple: nine metres of salamander that hears everything and sees nothing.</summary>
static class Lid
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    /// <summary>A tape whose speed goes from one to the other while it runs.</summary>
    private static double[] Glide(double[] x, double from, double to, double seconds)
    {
        var y = new double[(int)(seconds * Dsp.Rate)]; double p = 0; for (int i = 0; i < y.Length; i++) { int q = (int)p; if (q + 1 < x.Length) y[i] = x[q] + (x[q + 1] - x[q]) * (p - q); double u = (double)i / y.Length; p += from + (to - from) * u * u; }
        return y;
    }

    public static void Make(Book book)
    {
        // The one warning. It draws in air and water together, higher and higher, and stops: from the stop on one has a tenth of a second. Everything in it is above what the hall murmurs, so that it stands out of high water.
        double[] airs = [.50, 1.74, 3.44, 5.02]; double[] slurps = [8.62, 7.02, 4.12];
        book.Takes("lid_draw", 4, (k, d) =>
        {
            static double Up(double t) => Pow(Min(1, t / .74), 1.5);
            var y = Dsp.New(.80).Mix(Glide(T(535243, airs[k], .5), .34, .92, .76).High(260).Low(6500).Even().Shape(t => .12 + .88 * Up(t)).Fade(.01, .03), 0, 1);
            y.Mix(Glide(T(535243, airs[(k + 1) % 4], .5), .26, .5, .76).High(90).Low(1100).Even().Shape(t => .3 + .7 * Up(t)).Fade(.01, .03), 0, .8);
            for (int i = 0; i < 6; i++) y.Mix(T(594211, slurps[(i + k) % 3], .2).Speed(.6 + .11 * i).High(200).Low(3800).Fade(.004, .08).Even(), .05 + .10 * i, .10 + .09 * i);
            return y;
        }, -16, 4);
        // Its head goes forward, and the water has to make room.
        book.Takes("lid_lunge", 3, (k, d) => Dsp.New(1.3).Mix(T(342932, new[] { 18.85, 21.5, 24.25 }[k], .95).Speed(.85).High(120).Low(5000).Swell(.04, .5).Even(), 0, 1).Mix(T(260131, 1.62, 1.1).Speed(.62).High(60).Low(2600).Swell(.05, .8).Even(), 0, .8), -18);
        // Two jaws, each as wide as a door, without teeth. Wet, flat, and with a chest behind it.
        double[] claps = [2.05, 4.15, 6.30, 4.15];
        double[] Jaws(int k, Dice d) => Dsp.New(1.5)
            .Mix(T(462019, claps[k], .3).Speed(d.Between(.42, .48)).High(90).Low(3600).Fade(.001, .22).Even().Drive(1.4), 0, 1)
            .Mix(T(442773, 0, .7).Speed(.55).High(38).Low(420).Even().Shape(t => Exp(-7 * t)), 0, 1.1)
            .Mix(T(260131, 1.74, .9).Speed(d.Between(.8, .95)).High(300).Low(6000).Fade(.003, .7).Even().Shape(t => Exp(-3.4 * t)), .03, .34)
            .Mix(T(87565, new[] { 1.93, 7.23, 4.73, 5.84 }[k], .3).Speed(.45).High(60).Low(1200).Fade(.01, .2).Even(), .24, .30);
        book.Takes("lid_snap", 4, Jaws, -13, 4);
        // The same with a bell over its head. The bronze is struck from inside, and what is inside damps it.
        book.Takes("lid_snap_bell", 3, (k, d) => Dsp.New(2.6).Mix(Jaws(k, d).Low(1500), 0, .6)
            .Mix(T(375539, .0, 2.0).Speed(.62 + .02 * k).High(80).Low(2600).Shape(t => Exp(-1.9 * t)).Even(), 0, 1).Mix(T(375539, .0, 1.4).Speed(.41).High(50).Low(900).Shape(t => Exp(-1.3 * t)).Even(), .004, .6), -14, 4);
        // The tail leaves the water, which runs off it, and is up there for most of a second.
        book.Takes("lid_tail_up", 2, (k, d) => Dsp.New(1.5).Mix(T(482850, new[] { 5.0, 14.4 }[k], 1.0).Speed(.9).High(180).Low(5200).Swell(.35, .5).Even(), 0, 1).Mix(T(342932, 4.85 + 7.5 * k, .9).Speed(.7).High(100).Low(4000).Swell(.2, .5).Even(), .1, .6), -21, 4);
        // And comes down flat. The slap first, then the hall answers, and then the wave has set out.
        book.Takes("lid_tail", 3, (k, d) => Dsp.New(3.6)
            .Mix(T(462019, claps[k], .3).Speed(.36).High(70).Low(4200).Fade(.001, .3).Even().Drive(1.6), 0, 1).Mix(T(442773, 0, 1.2).Speed(.42).High(34).Low(700).Even().Shape(t => Exp(-3.2 * t)), 0, 1.1)
            .Mix(T(260131, 1.70, 2.4).Speed(.62).High(70).Low(5200).Fade(.003, 1.8).Even().Shape(t => Exp(-1.3 * t)), .03, .5).Mix(T(482850, new[] { 5.9, 10.2, 19.4 }[k], 2).Speed(.7).High(60).Low(1800).Swell(.5, 1.3).Even(), .45, .26), -13, 4);
        // A bell of two hundredweight that is shaken: it slips on wet skin, and knocks.
        book.Takes("lid_shakes", 4, (k, d) => Dsp.New(1.2).Mix(T(375539, .0, .8).Speed(.66 + .05 * (k % 3)).High(110).Low(2300).Shape(t => Exp(-4 * t)).Even(), .06, 1).Mix(T(342932, new[] { .55, 4.85, 12.4, 13.5 }[k], .7).Speed(1).High(200).Low(5000).Swell(.1, .4).Even(), 0, .6), -17);
        // A blade on that bell. One rings it by mistake, or on purpose.
        book.Takes("lid_rings", 3, (k, d) => Dsp.New(4).Mix(T(375539, .0, 2.2).Speed(.72 + .02 * k).High(120).Low(4200).Shape(t => Exp(-1.1 * t)).Even(), 0, 1).Mix(T(375539, .0, 2.2).Speed(1.9 + .1 * k).High(1200).Shape(t => Exp(-9 * t)).Even(), 0, .35), -16);
        // It goes down on stone at the other end of the hall, rolls once, and lies.
        book.Takes("lid_bell_falls", 1, (k, d) =>
        {
            var y = Dsp.New(6); double[] at = [0, .62, 1.02, 1.27, 1.42]; for (int i = 0; i < 5; i++) y.Mix(T(375539, .0, 2.2).Speed(.56 + .015 * i).High(60).Low(4200 - 500 * i).Shape(t => Exp(-(i == 4 ? .9 : 1.6) * t)).Even(), at[i], i == 4 ? .4 : Pow(.62, i));
            return y.Mix(T(442773, 0, .9).Speed(.5).Low(300).Even().Shape(t => Exp(-5 * t)), 0, .9).Mix(T(260131, 1.70, 2.0).Speed(.7).High(200).Low(5200).Fade(.004, 1.5).Shape(t => Exp(-2 * t)).Even(), .02, .35);
        }, -14, 4);
        // Somebody holds a note, and the note goes down a throat. It gets lower and further away, and then the throat closes.
        (int Id, double At, double Its)[] notes = [(82655, .1, 150.3), (439504, 44.6, 222.6), (533204, 1.2, 84.9)];
        book.Takes("lid_swallows", 3, (k, d) =>
        {
            var y = Dsp.New(2.8); var note = T(notes[k].Id, notes[k].At, 2.6).Speed((k == 1 ? 220 : 110) / notes[k].Its).Even();
            var down = new double[(int)(1.25 * Dsp.Rate)]; double p = 0; for (int i = 0; i < down.Length; i++) { double t = i / (double)Dsp.Rate; int q = (int)p; if (q + 1 < note.Length) down[i] = note[q] + (note[q + 1] - note[q]) * (p - q); p += 1 - .42 * Dsp.Ease(t / 1.2); }
            y.Mix(((double[])down.Clone()).High(90).Low(2400).Shape(t => Max(0, 1 - t / .7)).Fade(.03, .1), 0, .8).Mix(down.Low(480).Bell(260, 1.5, 6).Swell(.45, .4).Even(), 0, .8);
            y.Mix(T(87565, new[] { 1.93, 7.23, 5.84 }[k], .42).Speed(.38).High(45).Low(1500).Fade(.01, .3).Even(), .95, 1.2).Mix(T(531755, .12, .42).Speed(.40).High(50).Low(900).Fade(.01, .3).Even(), 1.15, 1);
            return y.Mix(T(516172, 14.35, 1.2).Speed(.6).High(50).Low(900).Swell(.3, .8).Even(), 1.9, .3);
        }, -16, 4);
        // Four hundred pounds of wet skin turn over on stone.
        book.Takes("lid_rolls", 2, (k, d) => Dsp.New(2.2).Mix(T(482850, new[] { 5.6, 15.0 }[k], 1.6).Speed(.72).High(60).Low(3600).Swell(.5, 1.0).Even(), 0, 1).Mix(T(442773, .05, 1.1).Speed(.4).High(36).Low(260).Swell(.3, .8).Even(), .25, .7).Mix(T(119908, .62, .75).Speed(.5).High(60).Low(1200).Fade(.05, .5).Even(), .3, .5), -16, 4);
        // A single breath out, close to the water. It listens while it does it.
        double[] outs = [14.35, 21.6, 2.75];
        book.Takes("lid_breath", 3, (k, d) => Dsp.New(3.2).Mix(T(516172, outs[k], 2.0).Speed(.72).High(55).Low(1500).Bell(210, 1.2, 5).Swell(.4, 1.6).Even(), 0, 1).Mix(T(585259, 64.5 + k, 2).Speed(.8).High(120).Low(1300).Swell(.5, 1).Even(), .2, .4), -19, 4);
    }
}
