using static System.Math;
using static Tapes;

/// <summary>The end of a winter that has lasted for two hundred years: all the ice of a castle comes down at once, and afterwards every roof drips.</summary>
static class Thaw
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        double[] blows = [.10, 1.04, 2.04, 3.24, 3.96, 5.26, 7.02, 7.98, 8.78, 9.74], great = [.98, 3.13, 8.71, 12.78, 15.91], pond = [3.55, 4.95, 8.42, 9.45, 10.55]; int[] chunks = [406072, 406073, 406074];
        // One crack, and a breath in which nothing happens. Then the beams let go, one after the other, the great pieces first. What is left runs over the floor as crumbs, and then as water.
        book.Takes("icefall", 2, (k, d) =>
        {
            var y = Dsp.New(8).Mix(T(135446, great[k], .42).Speed(.7).High(60).Fade(.002, .3).Even(), 0, .8);
            for (int i = 0; i < 13; i++)
            {
                double u = i / 12.0, at = .62 + 3.0 * Pow(u, 1.15) + d.Between(0, .05), loud = .95 * Pow(1 - u, .7) + .16;
                y.Mix(T(177410, pond[(i + k) % 5] - .02, .5).Speed(d.Between(.5, .75) + .3 * u).High(45).Low(2200 + 4500 * u).Fade(.003, .35).Even(), at, loud);
                y.Mix(T(398806, blows[(i * 3 + k) % 10], .3).Speed(d.Between(.65, 1) + .3 * u).High(200).Fade(.001, .2).Even(), at + .03, .7 * loud);
                y.Mix(T(chunks[i % 3], 0, .6).Speed(d.Between(.55, .8) + .3 * u).High(160).Fade(.001, .3).Even(), at + d.Between(.06, .16), .55 * loud);
            }
            y.Mix(T(177410, 10.55, .6).Speed(.3).High(32).Low(260).Fade(.004, 1.2).Even(), .64, 1.2);
            y.Mix(T(264420, 4.2, 3).Speed(.9).High(700).Fade(.3, 2).Even(), .9, .4);
            for (int i = 0; i < 9; i++) y.Mix(T(chunks[(i + k) % 3], 0, .5).Speed(d.Between(1.1, 1.7)).High(700).Fade(.001, .2).Even(), 3.8 + .24 * i + d.Between(0, .2), .22 * Pow(.82, i));
            return y.Mix(T(558768, 1, 5).Speed(.92).High(500).Low(6000).Fade(1.6, 1.2).Even(), 3.0, .16);
        }, -13);
        // Eaves over stone. Two recordings of a roof in March, one near and one behind it, of different length, so that it never comes round as a pattern.
        book.Bed("bed_thaw", 1, d =>
        {
            var near = T(558768, .3, 11).Speed(.88).High(380).Low(5200).Even(); var far = T(337617, 4, 45).High(300).Low(3800).Even(); var x = Dsp.New(44);
            double[] starts = [0, 9.7, 20.9, 31.2]; for (int i = 0; i < 4; i++) { var y = (double[])near.Clone(); if (i % 2 == 1) y = y.Speed(.93); x.Mix(y.Fade(1.2, 1.2), starts[i], .55 - .12 * (i % 3)); }
            x.Mix(far, 0, .22); return new Stereo(x, (double[])x.Clone()).Weave(3).L;
        }, -21, 3);
        // A roof lets go of its snow: first a crack along the ridge, then all of it grinds down over the shingles, faster and faster.
        book.Takes("roof_slides", 3, (k, d) =>
        {
            var y = Dsp.New(2.3).Mix(T(94350, .33, .25).Speed(.55).High(80).Low(2600).Fade(.004, .3).Even(), 0, .7);
            for (int i = 0; i < 9; i++) { double u = i / 8.0; y.Mix(T(560957, .27, .32).Speed(d.Between(.34, .40) + .22 * u).High(110).Low(1500 + 2600 * u).Swell(.22, .4).Even(), .10 + 1.45 * Pow(u, .85), .25 + .75 * u); }
            return y.Mix(T(94364, 4 + 5 * k, 2.2).High(60).Low(900).Swell(1.2, .4).Even(), 0, .35);
        }, -21, 4);
        // And a cubic metre of it lands, in one large lump and several that come after it. Snow falls on snow, there is no edge in it.
        book.Takes("roof_lands", 4, (k, d) =>
        {
            var y = Dsp.New(2).Mix(T(94354, .05, .5).Speed(.45).High(32).Low(1500).Fade(.004, .5).Even(), 0, 1).Mix(T(94353, .01, .4).Speed(.52).High(45).Low(2600).Fade(.002, .4).Even(), .03, .8);
            for (int i = 0; i < 5; i++) y.Mix(T(i % 2 == 0 ? 94353 : 94354, i % 2 == 0 ? .01 : .08, .4).Speed(d.Between(.6, .95)).High(60).Low(3000).Fade(.002, .3).Even(), .16 + .15 * i + d.Between(0, .09), .55 * Pow(.72, i));
            return y.Mix(T(94350, .9, 1.6).High(700).Low(6500).Fade(.1, 1).Even(), .12, .22);
        }, -17, 4);
        // Single drops from the eaves into a puddle. One can count them.
        book.Bed("bed_snowmelt", 1, d => { var x = T(386983, 58, 44).High(260).Low(2700).Low(2700).Even(); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -30, 3);
    }
}
