using static System.Math;
using static Tapes;

/// <summary>The sea between the floes, and what the snow and the ice do to those who work on them: oars, the hull, the orcas, the dogs' whip, the axe.</summary>
static class Boats
{
    private static double[] T(int id, double from, double length) => Tapes.Mono(id, from, length);
    private static double[] Swell(this double[] x, double up, double down) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Dsp.Ease(t / up) * Dsp.Ease((end - t) / down)); }
    private static double[] Rows(double seconds, params (double[] X, double Gain, double At)[] parts) => Tapes.Rows(seconds, parts).Fade(0, Min(.25, .2 * seconds));

    public static void Make(Book book)
    {
        // One stroke: the blades go in nearly together, the wood turns in its rowlock, and the water runs along the hull. Then they come out and drip.
        int[] strokes = [316567, 316568, 316569, 316574, 316581, 316588, 316590, 316592], drops = [316577, 316578, 316584, 316594, 316597, 316572], wood = [569706, 569709, 569713, 569717];
        double[] Stroke(int k, double speed) => T(strokes[k % 8], 0, 1.4).Speed(speed).Even(0, .3);
        double[] Creak(int k, double speed) => T(113362, .2 + .9 * (k % 5), .8).Speed(speed).High(90).Even(.02, .25);
        book.Takes("oar_in", 8, (k, d) => Rows(1.45, (Stroke(k, d.Between(.7, .78)), 1, 0), (Stroke(k + 3, d.Between(.78, .86)), .7, d.Between(.03, .08)), (T(wood[k % 4], 0, .4).Speed(.8).Low(1400).Even(), .3, .06), (Creak(k, .9), .22, .15)).High(85).Low(6500).Shape(t => t < .05 ? 20 * t : t < .34 ? 1 : .10 * (1.45 - t) + .86 * Exp(-4.2 * (t - .34))), -17);
        book.Takes("oar_out", 6, (k, d) => Rows(1.1, (T(drops[k], 0, .7).Speed(d.Between(.8, .95)).Even(), 1, 0), (T(drops[(k + 2) % 6], 0, .5).Speed(1.1).Even(), .5, d.Between(.12, .25)), (T(wood[(k + 1) % 4], 0, .3).Speed(.95).Low(1800).Even(), .2, 0)), -25);
        // A blade against ice, and the ash that breaks at the third blow.
        book.Takes("oar_knocks", 5, (k, d) => Rows(.8, (T(wood[k % 4], 0, .5).Strike().Speed(d.Between(.95, 1.1)).Even(), 1, 0), (T(177223, new[] { 0, .5, .85 }[k % 3], .2).Speed(1.1).Even(), .5, .004), (T(drops[k], 0, .5).Even(), .3, .08)), -17);
        book.Takes("oar_snaps", 4, (k, d) => Rows(1.5, (T(k % 2 == 0 ? 569458 : 569463, 0, .8).Speed(d.Between(.78, .9)).Even(), 1, 0), (T(k < 2 ? 569688 : 569690, k < 2 ? .15 : 1.35, .6).Speed(.9).Even(), .8, .03), (T(537424, 0, 1.2).Speed(d.Between(.8, 1)).Even(), .4, .08), (Stroke(k, .9), .45, .3)), -16);
        // The hull takes a floe: first the blow, then all of its planks speak.
        book.Takes("hull_bumps", 6, (k, d) => Rows(1.9, (T(wood[k % 4], 0, .8).Strike().Speed(d.Between(.42, .52)).Low(1600).Even(), 1, 0), (T(177223, new[] { 0, .5, .85 }[k % 3], .3).Speed(d.Between(.5, .65)).Even(), .6, .006), (Creak(k, d.Between(.55, .7)), .4, .12), (T(406074, .02, .8).Speed(.7).Even(), .35, .05)), -16);
        book.Takes("hull_slams", 5, (k, d) => Rows(2.8, (T(wood[k % 4], 0, .8).Strike().Speed(.36).Low(1100).Even(), 1, 0), (T(258195, 0, 1).Speed(.9).Low(240).Even(), .8, 0), (T(new[] { 569687, 569690, 569691 }[k % 3], new[] { 1.55, 1.35, .75 }[k % 3], .8).Speed(.7).Even(), .55, .05), (T(320330, 6.45, 2.4).Speed(d.Between(.8, .95)).Even(), .6, .08), (Creak(k + 1, .5), .5, .3)), -13, 5);
        book.Takes("hull_creaks", 5, (k, d) => Creak(k, d.Between(.6, .8)).Swell(.05, .4), -23);
        // Seven tons come up out of the dark. The water is lifted before it breaks, and the breath comes last.
        double[] Burst(int k, Dice d, double speed) => Rows(3.6, (T(320330, k % 2 == 0 ? 6.4 : 2.35, 2.6).Speed(speed).Even(0, .4), 1, .12), (T(469608, 0, 2).Speed(speed * 1.1).Even(0, .4), .9, .1), (T(49301, 12.3 + .7 * k, 2.6).Speed(speed).Low(2600).Swell(.12, 1.4).Even(), .8, 0), (T(258195, 0, 1.4).Speed(.7).Low(180).Even(), .9, .08), (T(438846, 3 + 4.4 * (k % 4), 1.5).Speed(.6).Even(0, .4), .8, .16)).Low(6500).Shape(t => t < .16 ? .35 + 4 * t : .16 + .84 * Exp(-1.9 * (t - .16)));
        book.Takes("orca_bursts", 4, (k, d) => Rows(3.8, (Burst(k, d, d.Between(.55, .66)), 1, 0), (T(482850, new[] { 6.0, 10.0, 15.1, 19.6 }[k], 1.8).High(90).Swell(.03, .9).Even(), .5, .7)), -11, 5);
        book.Takes("orca_bites", 4, (k, d) => Rows(2.4, (Burst(k, d, .85), .7, 0), (T(k % 2 == 0 ? 569687 : 569690, k % 2 == 0 ? 1.2 : 1.1, 1).Speed(.8).Even(), 1, .16), (T(474647, 5.8 + 2.9 * k, .9).Speed(.5).Low(1200).Even(), .7, .1)), -13.5, 5);
        // All of them at once, and nobody has frightened them.
        book.Takes("seals_flee", 2, (k, d) => { var y = Dsp.New(4.6); double at = 0; for (int i = 0; i < 15; i++) { y.Mix(T(i % 3 == 0 ? 469608 : strokes[(i + k) % 8], 0, 1.2).Speed(d.Between(.8, 1.15)).Even(0, .3), at, d.Between(.3, .9) * (1 - at / 5)); at += d.Between(.05, .32); } foreach (double when in new[] { .1, .8, 1.5 }) y.Mix(T(437960, new[] { 17.8, 19.6, 20.7, 27.6 }[d.Pick(4)], .8).Speed(d.Between(.8, .95)).Even(0, .2), when, .5); return y.Fade(.005, .6); }, -15);
        book.Takes("seal_snorts", 4, (k, d) => T(437960, new[] { 17.8, 19.6, 20.7, 27.6 }[k], .8).Speed(.72).Low(2600).Swell(.03, .3), -22);
        // The Arkham blows for those who stand on the barrier: steam first, then two pipes that are not quite together, over six hundred metres of water and ice.
        var bay = new Hall(5.5, 2.4, 1500, 1.3, .14, 23);
        book.Takes("ship_horn", 3, (k, d) =>
        {
            var y = Rows(6.6, (T(398077, .1, 1).Speed(.8).High(500).Low(3600).Even().Shape(t => Dsp.Ease(t / .12) * Exp(-1.6 * t)), .75, 0), (T(317386, 13.0 + .1 * k, 6.8).Speed(.78 * d.Between(.995, 1.005)).Even(0, .5).Shape(t => Dsp.Ease(t / .38)), 1, .34), (T(480005, .55, 2.0).Speed(1.075).High(90).Even().Swell(.18, .35), .55, .36), (T(317386, 13.0, 6.8).Speed(.39).Low(300).Even(0, .5).Swell(.3, 1.5).Shape(t => t < 2.2 ? 1 : Exp(-2 * (t - 2.2))), .4, .3)).Low(1500).Fade(.02, 1.2);
            return bay.Around(new(y, y), .45, 3, .7).L;
        }, -18, 4);
        // What answers from inland has listened well. It is too low and too slow, no steam goes before it, and in the end it has to breathe.
        book.Takes("inland_horn", 4, (k, d) =>
        {
            double bend = .56 - .012 * k; var x = T(317386, 13.0 + .12 * k, 6.8).Speed(bend).Even(0, .5); var low = T(353435, 52 + .8 * k, 3.4).Speed(.52).Low(420).Even(0, .5);
            var y = Rows(9, (x.Shape(t => Dsp.Ease(t / .75) * (.86 + .14 * Sin(2 * PI * (3.1 + .5 * t) * t))), 1, 0), (low.Swell(1.4, 2.6), .5, .15), (T(474647, 14.2 + 2.9 * (k % 3), .95).Speed(.30).Low(900).Even(0, .4).Swell(1, 1.4), .24, 3.5)).Low(900).Fade(.02, 1.5);
            return bay.Around(new(y, y), .6, 3.5, .7).L;
        }, -17, 4);
        // Gedney whistles for Juno, dry, as one hears it who does it himself.
        book.Takes("dog_whistle", 4, (k, d) => Pipes.Whistle(d, .92 * d.Between(.96, 1.05)), -20);
        // Sixty metres of ice go into the sea: the blow, everything that follows it down, and the water that was there before.
        book.Takes("berg_falls", 2, (k, d) => Rows(11, (T(258195, 0, 2.6).Speed(.36).Low(420).Even(), 1, 0), (T(k == 0 ? 475780 : 251401, .05, 9).Speed(.62).Swell(.01, 5).Even(), .9, 0), (T(569502, 0, 1).Speed(.3).Even(), .8, .05), (T(569503, 0, 1).Speed(.27).Even(), .75, .75), (T(569507, 0, 1).Speed(.32).Even(), .7, 1.7 + .2 * k), (T(620195, 0, 3.8).Speed(.5).Swell(.05, 4).Even(), .8, .2), (T(320330, 6.3, 3).Speed(.4).Even(0, .4), .8, .9), (T(49301, 11.6 + 6 * k, 6.5).Speed(.68).Swell(1.4, 5).Even(), .75, 1), (T(49301, 14, 6).Speed(1).High(900).Swell(2, 3.5).Even(), .3, 3.5)).Low(6000).Drive(1.15).Shape(t => t < 1.6 ? 1 : .22 + .78 * Exp(-.75 * (t - 1.6))), -8, 5);
        // The wave of the barrier goes over the bow, and something without a voice goes by below.
        book.Takes("wave_hits", 2, (k, d) => Rows(6.5, (T(49301, 11.6 + 6 * k, 5.4).Speed(.8).Swell(.5, 2.4).Even(), 1, 0), (T(320330, 6.3, 3).Speed(.55).Even(0, .4), .7, .7), (T(wood[k], 0, .8).Speed(.35).Low(900).Even(), .7, .65), (Creak(k, .5), .4, 1.1), (Creak(k + 2, .6), .3, 2)).Low(5200).Shape(t => t < .75 ? .12 + .3 * t * t : .2 + .8 * Exp(-.75 * (t - .75))), -12, 5);
        book.Takes("deep_below", 1, (k, d) => { const double s = 11; var y = Rows(s, (T(49301, 20, 7).Speed(.55).Low(120).Swell(4, 5).Even(), 1, 0), (T(258195, 0, 2.5).Speed(.28).Low(90).Swell(1.5, 4).Even(), .7, 2.5)); for (int i = 0; i < 6; i++) y.Mix(Creak(i, d.Between(.4, .55)).Swell(.2, .5), 2.6 + 1.1 * i, .12); return y.Low(1500).Swell(3, 4); }, -16);
        // Snow.
        book.Takes("whip", 5, (k, d) => Rows(1.1, (T(394099, 0, 1.2).Speed(d.Between(.85, 1.05)).Even(), 1, 0), (T(177223, new[] { 0, .5, .85 }[k % 3], .12).Speed(1.7).High(900).Even(), .55, .13)), -16);
        book.Takes("ice_comes", 6, (k, d) => Rows(2.2, (T(620195, .4 * k, 1.8).Speed(d.Between(.6, .8)).Swell(.12, .9).Even(), 1, 0), (T(569502, 0, .9).Speed(d.Between(.35, .45)).Low(500).Even(), .8, d.Between(0, .2)), (T(177223, new[] { 0, .5, .85 }[k % 3], .3).Speed(.5).Even(), .4, d.Between(.1, .5))), -15);
        book.Takes("axe_bites", 6, (k, d) => Rows(.9, (T(177223, new[] { 0, .5, .85 }[k % 3], .3).Strike().Speed(d.Between(.8, 1)).Even(), 1, 0), (T(522510, 0, .5).Strike().Speed(d.Between(1.5, 1.7)).Even(), .22, 0), (T(507890, 1.4 + .8 * k, .6).Swell(.01, .5).Speed(1.1).Even(), .35, .05)), -17);
        // A slab that somebody pushes over stone, and what flies past the ear.
        book.Takes("stone_grinds", 5, (k, d) => T(52603, .4 + 1.3 * k, 1.1).Speed(d.Between(.6, .72)).Low(2400).Swell(.15, .5), -19);
        book.Takes("whoosh", 4, (k, d) => Rows(1.3, (T(346917, .35, 1.2).Speed(d.Between(.8, 1.1)).Low(2200).High(110).Swell(.25, .4).Even(), .7, 0), (T(422512, 0, .4).Speed(.45).Even(), .8, .25)), -17);
    }
}
