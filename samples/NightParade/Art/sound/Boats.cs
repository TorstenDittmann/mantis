using static System.Math;
using static Tapes;

/// <summary>In a small boat at night: what the wood says, what the water does in it and under it, and what the hands of the drowned do at the rail.</summary>
static class Boats
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // Wet wood on wet wood, from an old rowing boat. Its rowlocks cry out; slower, the same tape is a whole hull that leans.
        double[] cries = [3.45, 8.35, 17.25, 24.35, 29.65, 34.05]; double[] strokes = [2.62, 7.72, 12.72, 18.6, 28.95, 33.45, 38.0];
        // The ladle goes into the sea beside the boat, with its cup first.
        book.Takes("ladle_dips", 5, (k, d) => Rows(.75, (T(269007, .06, .5).Speed(d.Between(.72, .92)).High(180).Low(4200).Even(), 1, 0), (T(402597, k % 2 == 0 ? .60 : 2.93, .45).Speed(d.Between(.95, 1.15)).High(200).Fade(.02, .25).Even(), .6, .10)), -22, 4);
        // A whole ladle into the boat: it falls half a metre, onto boards or onto the water that is already there, and the wood under it answers.
        book.Takes("ladle_pours", 6, (k, d) => Rows(1.35, (T(51431, 1.2 + 1.25 * k, .62).Speed(d.Between(.74, .86)).High(150).Swell(.05, .30).Even(), .8, 0), (T(402597, k % 2 == 0 ? 1.60 : 2.92, .6).Speed(d.Between(.72, .84)).High(95).Fade(.004, .35).Even(), 1, .13), (T(197750, k % 2 == 0 ? .80 : 9.90, .4).Speed(d.Between(.8, .95)).Low(700).Fade(.002, .25).Even(), .45, .15)), -18, 4);
        // Two hands full, for whoever has no ladle. It is not much, and it does not stop.
        book.Takes("hands_pour", 5, (k, d) => Rows(.8, (T(51431, 6.0 + .7 * k, .32).Speed(d.Between(1.05, 1.2)).High(320).Swell(.03, .2).Even(), .8, 0), (T(402597, .62 + .33 * k, .32).Speed(d.Between(1.05, 1.25)).High(260).Fade(.01, .2).Even(), .7, .10)), -24, 4);
        // The hook has it. The hand holds on until the wood turns in it, and then the arm goes back into the sea.
        book.Takes("ladle_wrested", 4, (k, d) => Rows(1.5, (T(585316, cries[k + 1] + .1, .5).Speed(d.Between(.62, .72)).High(160).Low(3600).Fade(.03, .1).Even(), .8, 0), (T(197750, k % 2 == 0 ? .80 : 9.45, .4).Speed(1.2).High(150).Fade(.002, .2).Even(), .8, .42), (T(545823, .13, 1.1).Speed(d.Between(.95, 1.1)).High(110).Fade(.004, .6).Even(), .75, .46)), -17, 4);
        book.Takes("hand_slips", 4, (k, d) => Rows(1.0, (T(197750, k % 2 == 0 ? 1.40 : 9.95, .3).High(120).Low(2600).Fade(.002, .15).Even(), .6, 0), (T(269007, .16, .5).Speed(d.Between(.55, .68)).High(120).Fade(.002, .3).Even(), 1, .05), (T(402597, 1.62, .7).Speed(d.Between(.8, .95)).High(140).Fade(.01, .4).Even(), .5, .08)), -20, 4);
        // One bails: the scoop scrapes over the boards and fills, and the water flies over the rail and lands on the sea.
        book.Takes("bail_fills", 4, (k, d) => Rows(.9, (T(197750, 11.62 + .25 * k, .3).Speed(.9).High(260).Low(4200).Swell(.05, .15).Even(), .35, 0), (T(402597, k % 2 == 0 ? .58 : 1.58, .7).Speed(d.Between(.85, 1)).High(120).Fade(.05, .3).Even(), 1, .08)), -21, 4);
        book.Takes("bail_throws", 5, (k, d) => Rows(1.3, (T(51431, 2.0 + 1.1 * k, .3).Speed(1.25).High(700).Swell(.10, .15).Even(), .3, 0), (T(575229, .25 + 1.1 * k, .5).Speed(d.Between(.8, .92)).High(260).Swell(.05, .35).Even(), .7, .26), (T(269007, .16, .5).Speed(d.Between(.8, 1)).High(200).Even(), .8, .30)), -20, 4);
        // The hull leans.
        book.Takes("hull_creaks", 6, (k, d) => T(585316, cries[k], .75).Speed(d.Between(.40, .52)).High(70).Low(1500).Low(2400).Swell(.18, .6).Even(), -25, 4);
        // A stroke of the oars in somebody else’s boat: the wood takes the pull, the blades come out, and drops run back.
        book.Takes("oars", 6, (k, d) => Rows(2.0, (T(585316, strokes[k], 1.3).Speed(d.Between(.9, .98)).High(120).Low(3800).Fade(.05, .4).Even(), 1, 0), (T(438846, 6.4 + 2.2 * k, 1.1).High(260).Low(3600).Swell(.35, .6).Even(), .55, .35)), -20, 4);
        // The rail goes under, and the sea comes in without haste.
        book.Takes("rail_under", 3, (k, d) => Rows(2.4, (T(164448, 1.5 + 3 * k, 2.6).Speed(.9).High(90).Low(3400).Swell(.35, 1.1).Even(), 1, 0), (T(402597, 1.6, 1.4).Speed(.55).High(70).Low(1400).Swell(.1, .9).Even(), .6, .1)), -18, 4);
        // It goes down under one: a last gulp of air out of the bow, and then only bubbles.
        book.Takes("boat_sinks", 2, (k, d) =>
        {
            var y = Rows(5.5, (T(164448, 2, 3.4).Speed(.72).High(60).Low(2600).Swell(.3, 2.2).Even(), 1, 0), (T(585316, cries[k * 2], .8).Speed(.33).High(55).Low(1100).Swell(.2, .7).Even(), .8, .1), (T(545823, .14, 1.9).Speed(.55).High(45).Low(1500).Fade(.01, 1.8).Even(), 1.2, .9));
            for (int i = 0; i < 12; i++) y.Mix(T(402597, new[] { .62, 1.63, 2.95, 1.98 }[(i + k) % 4], .3).Speed(d.Between(.45, .75) + .02 * i).High(90).Low(1100).Fade(.01, .2).Even(), 2.0 + .24 * i + d.Between(0, .14), .6 * Pow(.88, i));
            return y;
        }, -16, 4);
        // Something as long as this boat comes up beside it. The sea runs off it for a long time.
        book.Takes("boat_rises", 2, (k, d) => Rows(6.5, (T(164448, 1.5, 5).Speed(.8).High(50).Low(900).Swell(1.6, 2.4).Even(), 1, 0), (T(585316, cries[k * 2 + 1], .8).Speed(.30).High(45).Low(900).Swell(.3, .9).Even(), .9, 1.5), (T(551430, 6 + 9 * k, 4.6).High(350).Low(4200).Swell(1.4, 2.6).Even(), .5, 1.7), (T(585316, cries[k * 2 + 2], .8).Speed(.36).High(45).Low(1000).Swell(.3, .9).Even(), .6, 3.1)), -17, 4);
        // What stands in a boat goes from one side to the other. The louder it is, the less time one has.
        book.Bed("bed_bilge", 1, d =>
        {
            var y = Dsp.New(24); double at = .1; double[] pushes = [.58, 1.60, 2.92, 1.0]; int i = 0;
            while (at < 22.2) { double speed = d.Between(.55, .72), loud = d.Between(.55, 1); y.Mix(T(402597, pushes[i % 4], .72).Speed(speed).High(85).Low(i % 2 == 0 ? 2300 : 1600).Swell(.22, .55).Even(), at, loud); at += d.Between(.75, 1.15); i++; }
            y.Mix(T(574866, 40, 24).High(180).Low(1500).Even(), 0, .22); return new Stereo(y, (double[])y.Clone()).Weave(2).L;
        }, -22, 3);
        // And what goes along under the boards, a hand’s width from one’s feet.
        book.Bed("bed_hull", 1, d => { var x = T(574866, 20, 46).High(70).Low(1700).Even(); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -24, 3);
    }
}
