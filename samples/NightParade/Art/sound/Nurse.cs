using static System.Math;
using static Tapes;

/// <summary>She who fed nineteen people, in the hall of roots. She moves only while nobody sees her, so whoever has turned round has nothing but his ears.</summary>
static class Nurse
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // A foot that has grown into the ground, pulled out and set down again: roots that let go of the earth, then the weight.
        double[] pulls = [.24, .50, .92, 1.34, 1.74]; double[] spades = [.72, 4.90, 5.92, 7.45, 9.25];
        book.Takes("roots_step", 6, (k, d) => Rows(1.25, (T(594401, pulls[k % 5], .42).Speed(d.Between(.62, .74)).High(90).Low(3800).Even(), 1, 0), (T(505967, new[] { 8.45, 9.95, 12.9, 14.05, 15.9, 13.9 }[k], .5).Speed(d.Between(.5, .6)).High(140).Low(3200).Swell(.12, .5).Even(), .6, .04), (T(541528, new[] { .6, .88, 1.24, 1.46, 1.78, 2.3 }[k], .3).Speed(.5).High(60).Low(900).Fade(.004, .3).Even(), .9, .42)), -19, 4);
        // She tears herself loose, once. Every root she has goes with it, the thick ones last.
        book.Takes("roots_tear", 2, (k, d) =>
        {
            var y = Dsp.New(3.4); for (int i = 0; i < 9; i++) { double u = i / 8.0; y.Mix(T(594401, pulls[(i + k) % 5], .42).Speed(.8 - .35 * u + d.Between(-.03, .03)).High(70).Low(4500).Even(), 1.5 * Pow(u, 1.2), .4 + .6 * u); y.Mix(T(505967, new[] { 8.45, 9.95, 12.9, 14.05, 15.9 }[(i * 2 + k) % 5], .5).Speed(.75 - .25 * u).High(120).Fade(.004, .3).Even(), 1.5 * Pow(u, 1.2) + .04, .35 + .5 * u); }
            return y.Mix(T(383110, k == 0 ? 21.9 : 24.8, .9).Speed(.42).High(45).Low(2200).Fade(.004, 1).Even(), 1.52, 1.2).Mix(T(379163, 5.92, .5).Speed(.55).High(50).Low(2600).Fade(.004, .5).Even(), 1.85, .7);
        }, -14, 4);
        // The spade goes in, turns, and what was on it falls into the grave.
        book.Takes("spade", 5, (k, d) => Rows(1.7, (T(379163, spades[k] - .02, .42).Speed(d.Between(.88, .98)).High(110).Fade(.004, .15).Even(), 1, 0), (T(541528, .42 + .2 * k, 1.0).Speed(d.Between(.72, .82)).High(90).Low(5200).Swell(.10, .6).Even(), .75, .55), (T(379163, 1.6 + .3 * k, .6).Speed(.6).High(55).Low(700).Swell(.05, .4).Even(), .6, .72)), -18, 4);
        // The beat in the ground holds its breath: the last one goes backwards into nothing.
        book.Takes("sap_stops", 3, (k, d) =>
        {
            var beat = T(474656, new[] { 1.78, 4.15, 6.5 }[k], .34).Speed(.50).High(28).Low(260).Fade(.02, .3).Even(); Array.Reverse(beat); var draws = T(594401, pulls[k + 1], .42).Speed(.36).High(80).Low(1500).Even(); Array.Reverse(draws);
            return Rows(1.4, (beat, 1, 0), (draws, .7, .02)).Fade(.05, .02);
        }, -17, 4);
        // And begins again. Wet wood gives way to it, all round one.
        book.Takes("sap_beats", 3, (k, d) => Rows(2.2, (T(474656, new[] { 1.78, 4.15, 6.5 }[k], .34).Speed(.52).High(28).Low(240).Fade(.02, .3).Even(), 1, 0), (T(594401, pulls[k], .42).Speed(.42).High(120).Low(1800).Even(), .45, .06), (T(574143, 3.2 + 9 * (k % 2), .7).Speed(.40).High(120).Low(1300).Swell(.5, .8).Even(), .22, .1)), -17, 4);
    }
}
