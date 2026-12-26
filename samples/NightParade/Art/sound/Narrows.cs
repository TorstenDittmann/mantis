using static System.Math;
using static Tapes;

/// <summary>The narrows of Amagaura by day: gulls that mew, an oar on its peg, a wet rope of straw, and what the sea does under a hill.</summary>
static class Narrows
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // Black-tailed gulls mew. One long call of a bird overhead, drawn a little deeper, and the single notes of others. Never the laughing row: that is another gull.
        (int Id, double From, double Long, double Speed)[] mews = [(524269, 1.42, 1.02, .84), (524269, 4.17, 1.06, .80), (586831, 1.52, .78, .82), (586831, 10.48, .72, .78), (524269, 3.34, .42, .74), (586831, 8.42, .42, .76), (207130, 11.72, .50, .80), (207130, 12.38, .55, .76)];
        book.Takes("gull", 8, (k, d) => { var (id, from, seconds, speed) = mews[k]; var x = T(id, from, seconds).Speed(speed).High(620).High(620).Low(5200).Swell(.05, .16).Even(); return Rows(1.9, (x, 1, 0), (((double[])x.Clone()).Low(1500), .10, .34)); }, -18, 4);

        // The long oar turns on its peg: a soft knock where it comes to the end of its way, and the wood that takes the pull.
        double[] knocks = [.80, 1.40, 4.02, 5.42, 9.38, 9.90], pulls = [2.62, 7.72, 12.72, 18.6, 28.95, 33.45];
        book.Takes("scull", 6, (k, d) => Rows(1.2, (T(197750, knocks[k], .4).Speed(d.Between(.80, .92)).High(90).Low(1500).Fade(.002, .25).Even(), .8, 0), (T(585316, pulls[k], .62).Speed(d.Between(.66, .76)).High(150).Low(2100).Swell(.12, .45).Even(), .55, .10)), -25, 4);

        // Rope that is wet and carries a boat. It does not slide, it gives a hair’s width at a time, faster and then slower.
        (int Id, double From, double Long)[] gives = [(439365, 1.99, .50), (439365, 4.94, .76), (439365, 11.94, .72), (439365, 18.38, .82), (439365, 19.48, .90), (439366, 2.72, .90)];
        double[] Gives(int k, double speed) => T(gives[k].Id, gives[k].From, gives[k].Long).Speed(speed).High(260).Low(4300).Bell(900, .8, 4).Swell(.04, .18).Even();
        book.Takes("rope_wet", 6, (k, d) => Rows(1.5, (Gives(k, d.Between(.70, .82)), 1, 0), (T(391113, new[] { .92, 7.12, 21.74 }[k % 3] - .012, .16).Speed(d.Between(.6, .8)).Low(2600).Fade(.002, .1).Even(), .16, d.Between(.7, .95))), -23, 4);

        // Small waves at two rocks. The sea is never in time with itself: two places of the same tape, one of them slower.
        book.Bed("bed_rocks", 1, d => { var x = Dsp.New(30).Mix(T(574866, 20, 30).High(140).Low(3600).Even(), 0, 1).Mix(T(631770, 14, 27).Speed(.9).High(300).Low(4200).Even(), 0, .55); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -25, 2);

        // Inside the hill. The swell comes in through one hole and lifts the whole floor; the rock gives it back low and late, and somewhere water falls by single drops.
        book.Wide("bed_cave", d =>
        {
            var sea = new Stereo(T(631770, 1, 36).Speed(.62).High(38).Low(420).Low(900).Even(), T(631770, 24, 36).Speed(.62).High(38).Low(420).Low(900).Even()); var dry = new Stereo(46).Add(sea, 0, .8);
            // In and out, ten seconds a breath.
            dry.Each(x => x.Shape(t => .42 + .58 * Pow(.5 - .5 * Cos(Tau * t / 11.5), 1.4)));
            var y = new Hall(4.2, 1.7, 2600, 1.4, .035).Around(dry, .9, 4); double[] falls = [4.02, 5.38, 6.40, 7.62, 12.68, 14.00, 15.00, 16.28, 17.20]; double at = 1.2; int i = 0;
            while (at < 44) { double pan = d.Between(-.8, .8); y.Add(T(438826, falls[(i * 4 + 1) % 9] - .01, 1.0).Speed(d.Between(.62, .88)).High(480).Low(5200).Fade(.002, .7).Even(), at, .30 * d.Between(.35, 1), pan); at += d.Between(1.4, 5.2); i++; }
            return y.Weave(4);
        }, -27, 3);
    }
}
