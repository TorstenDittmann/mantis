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
        // Shoes of straw on trodden earth: the foot comes down flat and soft, and the straw drags a little after it. No wood in it anywhere.
        double[][] flat = Hits(273069, 10, 0, 30, .5, .3); double[] drags = [1.30, 2.86, 4.66, 8.10, 3.22, 4.86], stalks = [.17, .98, 1.88, 2.8, 3.7];
        book.Takes("straw_step", 8, (k, d) => Dsp.New(.42).Mix(((double[])flat[k].Clone()).Speed(d.Between(.8, .9)).High(110).Low(2600).Bell(320, .8, 4).Even().Shape(t => Math.Exp(-9 * t)), 0, 1)
            .Mix(T(273085, drags[k % 6], .24).Speed(d.Between(.86, .98)).High(500).Low(5200).Even().Fade(.03, .15), .045, .30).Mix(T(118975, stalks[k % 5], .3).Speed(1.2).High(700).Low(6000).Even().Fade(.02, .2), .03, .22).Drive(.5), -22);
        // Paws, or bare hands, that open the ground: two quick strokes through crumbly earth, and what they throw behind them falls.
        double[] strokes = [1.70, 2.04, 2.32, 4.72, 5.28, 6.02], crumbs = [.42, .62, .82, 1.02, 1.22, .52];
        book.Takes("paws_dig", 6, (k, d) => Dsp.New(.9).Mix(T(344584, strokes[k], .24).Speed(d.Between(.62, .7)).High(130).Low(4200).Bell(420, .8, 5).Even().Fade(.02, .14), 0, .9).Mix(T(344584, strokes[(k + 1) % 6], .2).Speed(d.Between(.7, .78)).High(160).Low(3600).Bell(380, .8, 4).Even().Fade(.02, .12), d.Between(.17, .20), .7)
            .Mix(T(541528, crumbs[k], .5).Speed(.8).High(90).Low(2400).Even().Fade(.05, .4), .05, .55), -20);
    }
}
