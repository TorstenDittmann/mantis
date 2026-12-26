using static System.Math;
using static Tapes;

/// <summary>Below the water of a pond, for whoever has learnt the long breath. All of it is water that somebody recorded from within.</summary>
static class Under
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // The water closes over the head: the splash is cut off after a sixth of a second, and what is left of it goes down with one.
        book.Takes("dive", 3, (k, d) =>
        {
            var x = T(434978, .05, 1.8).Speed(new[] { .86, .94, .80 }[k]).High(40); double low = 0, low2 = 0; for (int i = 0; i < x.Length; i++) { double t = i / (double)Dsp.Rate, cut = t < .12 ? 8000 : 340 + 7600 * Exp(-(t - .12) * 13), a = 1 - Exp(-Tau * cut / Dsp.Rate); low += a * (x[i] - low); low2 += a * (low - low2); x[i] = low2; }
            return Dsp.New(3.4).Mix(x.Fade(.003, .8).Even(), 0, 1).Mix(T(411617, .04, 3.2).High(30).Low(1400).Fade(.06, 1.6).Even(), .10, .9).Mix(T(191555, 3 + 5 * k, 2.0).High(70).Low(900).Fade(.15, 1.2).Even(), .20, .35);
        }, -17);
        // One stroke: two arms push water away. One feels it more than one hears it.
        double[] at = [1.9, 6.3, 10.2, 13.1, 17.4, 21.6]; book.Takes("swim", 6, (k, d) => Dsp.New(1.3).Mix(T(191555, at[k], 1.25).Speed(d.Between(.62, .74)).High(45).Low(620).Low(1100).Swell(.42, .75).Even(), 0, 1).Mix(T(411617, .9 + .2 * k, .9).Speed(.8).High(60).Low(480).Swell(.3, .5).Even(), .08, .5), -25);
        // What is always there: the weight of the water on the ears, and far away something that gives off a bubble.
        book.Bed("bed_below", 1, d =>
        {
            var x = Dsp.New(18).Mix(T(411617, 1.4, 4.5).Speed(.24).High(28).Low(260).Even(), 0, .9); for (int i = 0; i < 9; i++) x.Mix(T(191555, 19 + 3.7 * i % 30, 1.6).Speed(.45 + .05 * (i % 3)).High(60).Low(420).Swell(1.2, 1.6).Even(), i * 1.9 + d.Between(0, .5), .35);
            for (int i = 0; i < 26; i++) { double when = d.Between(.2, 17), hz = d.Between(260, 760), long_ = d.Between(.03, .07); var drop = Dsp.New(.14); for (int s = 0; s < drop.Length; s++) { double t = s / (double)Dsp.Rate; drop[s] = Sin(Tau * hz * t * (1 + 1.6 * t / .14)) * Exp(-t / long_) * Min(1, t * 900); } x.Mix(drop.Low(1500), when, d.Between(.02, .07)); }
            return x.Even();
        }, -27, 3);
    }
}
