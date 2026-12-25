using static System.Math;
using static Tapes;

/// <summary>The litter: thin lacquered bars, an old frame that has been carried for forty-nine years, and how it dies.</summary>
static class Timber
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    private static readonly int[] Single = [569458, 569461, 569463], Many = [569687, 569688, 569690, 569691], Crates = [66777, 66778, 66779, 66780], Crack = [537424, 537433, 537443, 537429];

    public static void Make(Book book)
    {
        var knocks = Hits(554732, 16, 1, 50, .5, .45); double[] creaks = [.95, 4.05, 5.2, 7.2, 8.0, 10.2, 12.6, 14.3]; var axe = new[] { 1.25, 11.6, 19.8 }; var split = new[] { (183450, .08, .5), (183450, 1.33, .45), (183453, 0, 1.0), (109359, 1.0, .7), (183452, 0, 1.2) };
        double[] Creak(int k, double seconds, double speed) => T(509536, creaks[k % 8], seconds * speed).High(110).Speed(speed).Fade(.02, .12).Even();
        book.Takes("bar_knock", 7, (k, d) => Rows(.8, (knocks[k * 2 % knocks.Length].Speed(d.Between(.66, .8)).High(95).Even(), 1, 0), (T(487080, new[] { 1.57, 4.75, 9.25, 10.85 }[k % 4], .3).Speed(d.Between(.75, .9)).High(400).Even(), .5, 0), (T(481105, axe[k % 3], .3).Speed(.8).High(120).Low(2600).Even(), .6, 0), (T(516739, 1.2 + 1.7 * k, .4).High(900).Low(5000).Fade(.03, .2).Even(), .1, .02)), -15);
        book.Takes("bar_give", 8, (k, d) => Rows(1.3, (Creak(k, .95, d.Between(.66, .82)), 1, 0), (Creak(k + 3, .6, .6).Low(900), .4, .1)), -20);
        // Fingers as thick as the bars close round them: dry skin on lacquer.
        book.Takes("bar_hand", 6, (k, d) => Rows(.9, (T(596513, 1.5 + 3.4 * k, .7).Speed(.7).Low(3800).Fade(.1, .3).Even(), .6, 0), (T(399674, 2 + 5 * k, .8).Speed(.7).Fade(.1, .3).Even(), .8, .02)), -26);
        book.Takes("bar_snap", 4, (k, d) => { var (id, at, s) = split[k]; return Rows(1.4, (T(id, at, s).Speed(d.Between(.8, .95)).Even(), 1, 0), (T(Single[k % 3]).Speed(.86).Strike().Even(), .9, 0), (T(481105, axe[k % 3], .5).Speed(.62).Low(420).Even(), .6, .002), (T(Crack[k], .1).Even(), .3, .3)); }, -10, 5);
        book.Takes("splinters", 6, (k, d) => { var y = Dsp.New(1.6); for (int i = 0; i < 6; i++) y.Mix(T(Crack[d.Pick(4)], d.Between(0, .5), .5).High(500).Fade(.002, .2).Even(), Pow(d.Unit(), 1.5) * .9, d.Between(.3, 1)); return y; }, -21);
        // Somebody pulls at the frame, with you on the other end of the sword.
        book.Takes("litter_jerk", 4, (k, d) => Rows(1.1, (T(Crates[k]).Speed(.72).Strike().Even(), 1, 0), (T(214871, .1, .9).Speed(.7).Strike().Even(), .7, 0), (Creak(k + 4, .7, .55), .7, .05), (T(451907, 3.9, .7).Speed(.8).Even(), .5, .06)).Shape(t => Exp(-6.5 * t)).Drive(1.3), -12, 5);
        // It flies apart: first the frame gives, then the walls, then everything that was tied to them, and last the roof comes down behind you.
        book.Takes("litter_burst", 3, (k, d) =>
        {
            var y = Dsp.New(3.4); y.Mix(T(512246).Strike().Speed(d.Between(.8, .9)).Even(), .0, 1).Mix(T(481105, axe[k], .6).Speed(.5).Low(500).Even(), 0, 1.1).Mix(T(split[k].Item1, split[k].Item2, split[k].Item3).Even(), 0, .8);
            for (int i = 0; i < 4; i++) y.Mix(T(Many[(k + i) % 4]).Speed(d.Between(.7, .95)).Strike().Even(), .05 + .13 * i + d.Between(0, .05), .95 - .12 * i); for (int i = 0; i < 4; i++) y.Mix(T(Crates[(k + i) % 4]).Speed(d.Between(.62, .9)).Strike().Even(), .02 + .2 * i, .7 - .1 * i);
            return y.Mix(T(214871, .1, 1.4).Speed(.55).Strike().Even(), .95, .55).Mix(T(400648, 95.4, 1.6).Even(), .5, .5).Shape(t => Min(1, Exp(-1.9 * (t - .35)))).Drive(1.15);
        }, -7, 5);
        book.Takes("litter_rain", 4, (k, d) => Rows(2.8, (T(400643, 1 + 2.4 * k, 2.2).Swell(.08, 1.6).Even(), 1, 0), (T(400650, 1.1 + 2.7 * k, 2.4).Speed(1.1).Swell(.2, 1.4).Even(), .7, .3)), -18);
        // Nobody moves, and it still speaks.
        book.Takes("litter_creak", 8, (k, d) => Rows(1.4, (T(509536, creaks[k], .9).Speed(d.Between(1, 1.3)).High(200).Fade(.08, .3).Even(), 1, 0)), -27);
        book.Takes("trunk", 8, (k, d) => { var (at, s) = new[] { (1.4, 3.2), (5.25, 2.5), (8.3, .8), (10.5, 1.4), (13.0, .8), (14.9, 1.1), (17.1, 1.2), (19.7, .9) }[k]; double v = d.Between(.8, 1.05); return T(415316, at, s).High(240).Speed(v).Low(2600).Swell(.15, .4).Even(); }, -22);
        double[] sticks = [.0, .3, .52, .78]; book.Takes("twig", 6, (k, d) => Rows(.9, (T(109359, sticks[k % 4], .2).Speed(d.Between(.75, 1.1)).Fade(.002, .08).Even(), 1, 0), (T(106129, 1 + 1.4 * k, .5).Fade(.05, .3).Even(), .35, .06)), -23);
    }
}
