using static Tapes;

/// <summary>A girl of six who has been playing hide and seek for a very long time.</summary>
static class Child
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // She laughs because she must not laugh. It is over before one has turned one's head, and it has enough edge that one still knows where it was.
        (double From, double Length)[] laughs = [(.32, .92), (2.04, .92), (3.88, .72), (.52, .52), (2.70, .32)];
        book.Takes("child_laugh", 5, (k, d) => T(471883, laughs[k].From, laughs[k].Length).Speed(d.Between(1.0, 1.05)).High(230).Low(10000).Fade(.012, .1).Even(), -20, 4);
        // Paper that burns a hand: only the breath of it.
        book.Takes("child_cry", 2, (k, d) => T(614451, .05, .46).Speed(k == 0 ? 1.12 : 1.2).High(200).Fade(.01, .12).Even(), -20);
        // Silk wound into a ball falls from step to step. It has no skin that could ring.
        double[] steps = [4.55, 4.96, 5.41, 5.89, 6.42, 7.07];
        book.Takes("silk_ball", 6, (k, d) => T(476026, steps[k] - .012, .32).Speed(d.Between(.8, .9)).High(70).Low(1700).Fade(.004, .2).Even(), -20);
        // A door of paper runs in its groove, and stops at the post with a small rattle of all its bars.
        book.Takes("shoji", 3, (k, d) => Dsp.New(1.3).Mix(T(447137, .13, .8).Speed(.72 + .06 * k).High(180).Low(6000).Swell(.08, .2).Even(), 0, .7).Mix(T(588507, .45, .95).Speed(1.05 - .07 * k).High(140).Low(3200).Swell(.1, .06).Even(), 0, 1)
            .Mix(T(104002, new[] { .0, .02, .04 }[k], .14).Speed(1.3).High(220).Fade(.002, .1).Even(), .82 + .05 * k, .5).Mix(T(344369, 1.6 + 8.6 * k, .3).Speed(1.1).High(500).Fade(.005, .2).Even(), .83 + .05 * k, .18), -23);
    }
}
