using static System.Math;
using static Tapes;

/// <summary>Nine monkeys in hot water, who have an opinion about everybody who comes.</summary>
static class Monkeys
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // One talks to itself. Half of the time it is a small round "oo", and half of the time it clears its throat.
        (int Id, double At, double Long, double Speed)[] says = [(400084, 5.40, .17, .74), (437953, 2.34, .22, .86), (400084, 5.67, .17, .68), (437953, 3.17, .24, .80), (400084, 6.13, .17, .80), (437953, 2.04, .14, .82), (400084, 6.33, .15, .70), (437953, 4.44, .40, .84)];
        book.Takes("monkey_says", 8, (k, d) => { var s = says[k]; var x = T(s.Id, s.At, s.Long).Speed(s.Speed).High(260).Low(k % 2 == 0 ? 3600 : 5200).Fade(.018, .07).Even(); return k % 4 == 2 ? Dsp.New(.62).Mix(x, 0, .8).Mix(T(400084, 5.92, .16).Speed(.72).High(260).Low(3600).Fade(.018, .08).Even(), .30, .6) : x; }, -23);
        // All nine at once. The first one barks, the others do not ask why, and one screams as if it had been done to her.
        double[] barks = [6.80, 7.02, 7.22, 7.42, 7.70, 8.04, 8.38, 8.72, 9.08];
        book.Takes("monkeys_cry", 2, (k, d) =>
        {
            var y = Dsp.New(3.2); double at = 0; for (int i = 0; i < 17; i++) { int b = (i * 4 + k * 2) % 9; y.Mix(T(400084, barks[b], b < 4 ? .18 : .28).Speed(new[] { 1.12, 1.34, 1.0, 1.5, 1.22 }[(i + k) % 5]).High(350).Fade(.006, .05).Even(), at, (i == 0 ? 1 : .75) * Pow(.95, i)); at += (i == 0 ? .22 : .13) + d.Between(0, .09) + .006 * i; }
            at = .16; for (int i = 0; i < 13; i++) { int b = (i * 5 + 3 + k) % 9; y.Mix(T(400084, barks[b], b < 4 ? .18 : .28).Speed(new[] { 1.4, .94, 1.6, 1.18 }[(i + k) % 4]).High(450).Low(4200).Fade(.01, .06).Even(), at, .38 * Pow(.95, i)); at += .17 + d.Between(0, .1); }
            y.Mix(T(400088, k == 0 ? .02 : 7.28, 1.0).Speed(1.22).High(500).Low(7500).Fade(.02, .25).Even(), .42, .55).Mix(T(437953, 5.08, .6).Speed(1.15).High(350).Fade(.01, .1).Even(), 1.35, .5);
            return Dsp.New(3.9).Mix(y, 0, 1).Mix(((double[])y.Clone()).High(300).Low(1800), .11, .16).Mix(((double[])y.Clone()).High(300).Low(1300), .27, .12).Mix(((double[])y.Clone()).High(300).Low(1000), .52, .07);
        }, -15, 4);
        // Fingers in wet hair, next to one's own ear.
        double[] strokes = [12.0, 13.35, 7.40, 4.55];
        book.Takes("hair_comb", 4, (k, d) => Dsp.New(1.15).Mix(T(499293, strokes[k], .85).Speed(d.Between(.74, .84)).High(160).Low(7000).Fade(.05, .2).Even(), 0, 1).Mix(T(496303, new[] { 1.98, 26.68, 55.13, 27.53 }[k], .2).Speed(1.3).High(500).Fade(.002, .1).Even(), .78, .22), -25);
        // Water that comes hot out of the rock: it laps at stones, and now and then a bubble has made up its mind.
        book.Wide("bed_pool", d =>
        {
            var y = new Stereo(34); var laps = T(573192, 2, 40).Speed(.86).High(170).Low(3000).Even(); y.Add(Slice(laps, 0, 24).Swell(4, 4), 0, .26, -.5); y.Add(Slice(laps, 14, 24).Swell(4, 4), 14, .26, .5); y.Add(Slice(laps, 5, 14).Swell(4, 4), 24, .2, -.2);
            var hot = T(524571, 8, 60).Speed(.72).High(130).Low(1500).Low(2600).Even(); y.Add(Slice(hot, 0, 34), 0, .5, -.6); y.Add(Slice(hot, 40, 34), 0, .5, .6);
            double t = .6; for (int i = 0; t < 30; i++) { y.Add(T(387952, 3.2 + i * 1.37 % 9, .5).Speed(d.Between(.42, .7)).High(120).Low(1500).Fade(.02, .3).Even(), t, d.Between(.12, .34), d.Between(-.7, .7)); t += d.Between(.5, 2.4); }
            return y.Loop(28);
        }, -25, 2);
    }
}
