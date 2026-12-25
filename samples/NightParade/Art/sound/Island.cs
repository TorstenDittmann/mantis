using static System.Math;
using static Tapes;

/// <summary>What the rest of the island is made of: crows, water, stones, paper, fire, sandals, and the voices of those who are not people.</summary>
static class Island
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        var raven = Hits(274439, 24, 0, 84, 1.2, .75); book.Takes("caw", 9, (k, d) => raven[k * 5 % raven.Length].Speed(d.Between(.95, 1.08)).Even(), -15);
        // A whole flock that goes up at once: each bird is a few strokes of a cloth, faster and faster away.
        double[] beats = [.05, .85, 1.82]; book.Takes("wings", 5, (k, d) =>
        {
            var y = Dsp.New(2.6); for (int bird = 0; bird < 5; bird++) { double at = bird * .09 + d.Between(0, .12), gap = d.Between(.13, .17), loud = d.Between(.5, 1), pitch = d.Between(1.3, 1.9); for (int i = 0; i < 11; i++) { y.Mix(T(530078, beats[d.Pick(3)], .3).Speed(pitch).High(160).Even(), at, loud * Exp(-.16 * i)); at += gap * d.Between(.9, 1.1); } }
            return y.Mix(T(240476).High(200).Even(), 0, .7);
        }, -19);
        var slaps = Hits(207371, 12, 0, 28.5, 1.4, .7); book.Takes("splash", 8, (k, d) => Rows(1.5, (slaps[k % slaps.Length].Speed(d.Between(.65, .85)).Even(), .8, 0), (T(442773, .08 * (k % 4), 1.3).Speed(d.Between(.8, 1.1)).High(90).Shape(t => Exp(-3.2 * t)).Even(), 1, .02), (T(478705).Speed(.8).Even(), .5, .12 + .04 * (k % 3))), -15);
        var pages = new[] { .2, 2.0, 3.3, 4.8, 6.2, 7.6, 8.9, 10.5, 11.9, 13.3 }; book.Takes("paper", 9, (k, d) => T(488672, pages[k], .75).High(200).Fade(.02, .2), -25);
        var jar = Hits(397596, 7, 0, 10.9, .6, .8); (int, double)[] rubble = [(162674, 1.2), (162672, 2.0), (162668, .9), (162674, 2.1), (162672, 9.5), (162668, 2.4)];
        book.Takes("stone", 6, (k, d) => Rows(1.6, (jar[k].Speed(d.Between(.7, .85)).Even(), 1, 0), (T(rubble[k].Item1, rubble[k].Item2, 1.5).Speed(.85).Shape(t => Exp(-2.6 * t)).Even(), .9, .01), (T(487080, new[] { 1.57, 4.75, 9.25, 10.85 }[k % 4], .3).Speed(.6).Even(), .5, 0)), -13, 5);
        book.Takes("burn", 3, (k, d) => Rows(2.2, (T(412558, .3, 1.9).Speed(d.Between(.85, 1.05)).Even(), 1, 0), (T(244926, .1 + .4 * k, 2).High(80).Shape(t => Exp(-1.6 * t)).Even(), .6, .02), (T(488672, pages[k + 2], .7).High(600).Even(), .3, .1)), -16);
        // Something that was wild holds still: paper on skin, a low drum, and a bronze bowl that nobody has struck.
        var drum = Hits(371857, 10, 0, 29.4, 1.5, 2.2); book.Takes("bound", 4, (k, d) => Rows(4.2, (drum[k].Strike(.2).Speed(.55).Even(), 1, 0), (T(504618, 0, .6).Low(1800).Even(), .5, 0), (T(488672, pages[k + 4], .6).High(500).Even(), .4, .02), (T(59152, 0, 3.8).Speed(.94 + .02 * k).Swell(.15, 2.6).Even(), .5, .05)), -14, 5);
        var knock = Hits(554732, 16, 1, 50, .5, .45); book.Takes("wood_tap", 6, (k, d) => Rows(.5, (((double[])knock[k * 2 % knock.Length].Clone()).Speed(d.Between(.95, 1.1)).High(150).Even(), 1, 0), (T(487080, new[] { 1.57, 4.75, 9.25, 10.85 }[k % 4], .3).High(500).Even(), .4, 0)), -19);
        // Geta: two teeth under a board of paulownia, "kara" and "koro", one a third above the other, and the grit of the road under them.
        int[] dirt = [504350, 504227, 504351, 504231, 504226, 504210]; book.Takes("geta", 8, (k, d) =>
        {
            double v = (k % 2 == 0 ? 1.55 : 1.3) * d.Between(.98, 1.02); var board = knock[(k * 2 + 1) % knock.Length]; return Rows(.6, (((double[])board.Clone()).Speed(v).High(220).Shape(t => Exp(-30 * t)).Even(), .75, 0), (((double[])knock[(k * 2 + 4) % knock.Length].Clone()).Speed(v * 1.12).High(220).Shape(t => Exp(-26 * t)).Even(), 1, d.Between(.055, .075)), (T(dirt[k % 6], .05, .2).Speed(1.1).Shape(t => Exp(-22 * t)).Even(), .3, .004));
        }, -14, 5);
        book.Takes("walker_gasp", 3, (k, d) => T(633220, new[] { .93, 2.78, 5.38 }[k], .5).High(170).Fade(.02, .1).Even(), -17);

        // The kappa: a beak, a throat full of pond, and the manners of a boy of nine.
        double[] Pond(int k, double seconds, double speed) => T(213566, 1.3 + 2.1 * k, seconds * speed).Speed(speed).High(120).Low(3200).Swell(.05, .2).Even();
        double[] Beak(double speed, int k) => (k % 3 == 2 ? T(251938) : T(510940)).Speed(speed).Even();
        book.Takes("kappa_breath", 5, (k, d) => Rows(1.1, (T(538697, new[] { .2, 1.6, 5.1, 7.8, 9.3 }[k], .5).Speed(.85).High(250).Even(), .8, 0), (Pond(k, .8, 1.1), .6, .08)), -21);
        book.Takes("kappa_cry", 5, (k, d) => Rows(1.3, (Beak(d.Between(.55, .68), k), 1, 0), (Beak(d.Between(.75, .85), k + 2), .7, .3), (T(190580).Speed(.8).Even(), .6, .04), (Pond(k, 1, .9), .5, .05)).Drive(1.5), -12, 5);
        book.Takes("kappa_scream", 4, (k, d) => Rows(1.7, (Beak(d.Between(.8, .95), 0), 1, 0), (Beak(d.Between(.62, .7), 1), 1, .28), (T(400084, 7.85, .5).Speed(.9).Even(), .7, .02), (Pond(k + 1, 1.4, 1.1), .5, .1)).Drive(1.8), -10, 5);
        book.Takes("kappa_whine", 4, (k, d) => Rows(1.4, (T(251938).Speed(d.Between(.62, .75)).Swell(.05, .3).Even(), 1, 0), (Pond(k, 1.1, .8), .5, .1)), -18);
    }
}
