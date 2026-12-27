using static System.Math;
using static Tapes;

/// <summary>The house where she reels silk. Nothing in it is loud. What one hears there is work: a wooden reel, worms at their leaves, and threads, until the reel stops.</summary>
static class Silk
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    /// <summary>A sound turned round, so that it draws instead of falls.</summary>
    private static double[] Back(double[] x) { var y = (double[])x.Clone(); Array.Reverse(y); return y; }

    public static void Make(Book book)
    {
        // One turn of the reel: the wooden pawl on its wheel, the axle that needs fat, and the thread that runs in. A turn is a little longer than a second and melts into the next, and when she pulls, two of them lie over each other.
        double[] turns = [2.25, 3.42, 4.12, 5.05, 6.60, 7.62], axle = [.05, .72, 1.10, .74, .05, 1.08];
        book.Takes("reel_turn", 6, (k, d) => Dsp.New(1.3)
            .Mix(T(517120, turns[k], 1.25).Speed(d.Between(.80, .84)).High(150).Low(3400).Bell(620, .8, 4).Fade(.12, .22).Even(), 0, .8)
            .Mix(T(352423, axle[k], .42).Speed(d.Between(.66, .72)).High(220).Low(2600).Swell(.16, .22).Even(), .16 + .1 * (k % 3), .34)
            .Mix(T(584866, 2 + 1.3 * k, 1.25).High(1800).Low(7000).Fade(.2, .3).Even(), 0, .10), -16);
        // Some hundred worms and one night to eat in. Rabbits at their pellets, small and many of them, and puffed rice in milk for the leaves. Five seconds, with soft ends, because the next one begins over it.
        book.Takes("silkworms", 4, (k, d) =>
        {
            var y = Dsp.New(6.2); for (int i = 0; i < 9; i++) y.Mix(T(389407, d.Between(1, 74), 12).Speed(d.Between(1.55, 2.05)).High(900).Low(6500).Even(), d.Between(0, .05), d.Between(.5, 1));
            y = y.Mix(T(156333, 2.75, 3.0).High(1500).Low(8000).Fade(.5, .8).Even(), .3 + .5 * k, .22).Mix(T(10395, 8.8, 5.6).Speed(.95).High(1200).Low(6000).Even(), 0, .4);
            return y[..(int)(6.0 * Dsp.Rate)].Calmer().Fade(.9, 1.0);
        }, -21, 3);
        // Eight feet, and none of them heavy. Fingers that drum, darker than they were, on reed that gives way under them.
        double[] drums = [.42, .92, 1.45, 1.88, 2.34, 2.84, 3.36, 4.12, 4.52, 4.95]; book.Takes("silk_feet", 10, (k, d) => Dsp.New(.42)
            .Mix(T(542512, drums[k], .30).Speed(d.Between(.60, .72)).High(110).Low(1300).Fade(.004, .08).Even(), 0, 1)
            .Mix(T(521418, 8 + 2.1 * k, .28).Speed(d.Between(1.05, 1.25)).High(1100).Low(7500).Swell(.05, .16).Even(), 0, .42)
            .Mix(T(156333, 2.24 + .02 * k, .22).High(900).Low(6500).Fade(.01, .12).Even(), .03, .22), -16);
        // A thread that falls over a boot. One hears it only when one sits still.
        book.Takes("thread_lays", 5, (k, d) => Dsp.New(.5).Mix(T(409164, .60, .27).Speed(d.Between(.80, 1.15)).High(700).Low(7000).Swell(.08, .12).Even(), 0, 1).Mix(T(584866, 22 + 1.1 * k, .4).High(1500).Low(8000).Swell(.12, .2).Even(), .02, .4), -26);
        // Many of them together, and all of them pull: strings under a nail, and a rope that takes the weight.
        double[] nails = [8.45, 9.6, 15.3, 19.2, 21.0, 26.8], ropes = [5.95, 9.33, 11.80, 14.36, 17.33]; book.Takes("thread_tightens", 6, (k, d) => Dsp.New(1.0)
            .Mix(T(528697, nails[k], .75).Speed(d.Between(.62, .74)).High(170).Low(2600).Swell(.30, .30).Even(), 0, .8)
            .Mix(T(574153, 1 + .8 * k, .5).High(200).Low(3500).Swell(.2, .2).Even(), .05, .4)
            .Mix(T(137711, ropes[k % 5], .35).Speed(d.Between(.8, .95)).High(110).Low(3200).Fade(.002, .22).Even(), .34, .55), -17);
        // They tear. Strings that somebody let snap, short and dry, and cloth behind it.
        double[] snaps = [.30, 6.50, 8.20, 11.60, 13.90, 24.35]; book.Takes("thread_snaps", 6, (k, d) =>
        {
            var y = Dsp.New(.8); for (int i = 0; i < 4; i++) y.Mix(T(537084, snaps[(k + i * 5) % 6], .24).Strike(.2).Speed(d.Between(1.15, 1.55)).High(320).Low(7500).Fade(.0008, .16).Even(), i * d.Between(.018, .040), 1 - .2 * i);
            double[] torn = [.225, .48, .74, 1.975]; return y.Mix(T(389805, torn[k % 4], .16).Speed(d.Between(.8, 1.0)).High(300).Low(6500).Fade(.004, .08).Even(), .05, .55);
        }, -17);
        // Hands that part what is wound round somebody. It clings, and comes away in strips.
        book.Takes("silk_opens", 6, (k, d) => Dsp.New(.9)
            .Mix(T(10395, .25 + .32 * k, .75).Speed(d.Between(.70, .82)).High(350).Low(5200).Swell(.22, .40).Even(), 0, .7)
            .Mix(T(172622, .10, .22).Speed(.42 + .03 * k).High(160).Low(2400).Swell(.18, .28).Even(), .12, .45)
            .Mix(T(584866, 15.5 + .7 * k, .7).High(500).Low(6000).Swell(.2, .4).Even(), .05, .5), -23);
        // She takes whoever stayed. Cloth from all sides, inward, and it ends as if somebody had closed a door.
        book.Takes("silk_takes", 2, (k, d) => Dsp.New(2.25)
            .Mix(Back(T(202013, .08, 1.7)).Speed(.80 + .06 * k).High(120).Low(4200).Fade(.4, .06).Even(), 0, .9)
            .Mix(Back(T(10395, 0, 1.6)).Speed(.8).High(300).Low(5000).Fade(.5, .05).Even(), .15, .6), -15, 4);
        // And the reel stops. The pawl falls slower and slower into the wheel, the axle gives one last sound, and after that it is a house in which nobody works.
        var knock = Hits(554732, 16, 1, 50, .5, .45); book.Takes("reel_stops", 2, (k, d) =>
        {
            double[] teeth = [4.14, 4.33, 4.60, 4.72, 5.07, 5.42]; var y = Dsp.New(2.4); double at = 0; for (int i = 0; i < 9; i++) { y.Mix(T(517120, teeth[(i + k * 2) % 6] - .02, .13).Strike(.25).Speed(.84 - .02 * i).High(140).Low(3600).Fade(.001, .06).Even(), at, 1 - .05 * i); at += .075 * Pow(1.24, i); }
            return y.Mix(T(352423, .74, .36).Speed(.50 + .04 * k).High(180).Low(2200).Swell(.3, .3).Even(), at - .75, .6).Mix(((double[])knock[3 + k].Clone()).Speed(.62).High(80).Low(1500).Fade(.001, .3).Even(), at - .16, .9);
        }, -18);
    }
    /// <summary>What sticks out of many small sounds is pressed down, so that none of the worms has a name.</summary>
    private static double[] Calmer(this double[] x) => x.Even(-11).Drive(1.4);
}
