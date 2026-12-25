using static System.Math;
using static Tapes;

/// <summary>
/// The great ape. No single animal is as large as it, so each of its voices is three: the air of a horse at the microphone, the throat of an ape,
/// and under it the chest of a lion or a bear. The ape leads, because it is the one that means something.
/// </summary>
static class Wild
{
    private static double[] T(int id, double from, double length) => Mono(id, from, length);
    public static double[] Swell(this double[] x, double up, double down) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Dsp.Ease(t / up) * Dsp.Ease((end - t) / down)); }
    /// <summary>The chest: only the low part of a lion or a bear, as long as the voice above it.</summary>
    private static double[] Chest(int k, double seconds, double speed) { var (id, at) = new[] { (488348, 1.0), (519599, 11.0), (488348, 10.6), (519599, 26.0), (488348, 34.2), (404920, 20.5) }[k % 6]; return T(id, at, seconds * speed).Speed(speed).High(45).Low(420).Swell(.05, .3).Even(); }

    public static void Make(Book book)
    {
        // Out through the nose of something whose lungs are as large as you: a horse one hand from the microphone, slowed, and the wet at the end of it.
        double[] near = [22.18, 22.98, 23.8, 24.55, 25.38], far = [.55, 1.18, 1.86, 2.55, 3.2];
        book.Takes("ape_breath", 8, (k, d) =>
        {
            var puff = T(611286, near[k % 5], .5).Speed(d.Between(.58, .68)).High(130).Swell(.07, .5).Even(); var air = T(275388, far[(k + 2) % 5], .42).Speed(d.Between(.55, .65)).High(180).Low(4200).Swell(.1, .4).Even();
            var throat = T(404920, 5.6 + 4 * k, .7).Speed(.72).Low(500).Swell(.15, .6).Even(); return Rows(1.0, (puff, 1, 0), (air, .8, .03), (throat, .22, .06));
        }, -19);
        // It draws the air in, two or three times, short, and stops to think.
        double[] nose = [14.2, 15.35, 16.25, 17.4];
        book.Takes("ape_sniff", 6, (k, d) =>
        {
            var y = Dsp.New(1.5); double at = 0; int n = 2 + k % 2; for (int i = 0; i < n; i++) { var x = T(538697, new[] { 1.78, 9.42, 5.2 }[(k + i) % 3], .3).High(300).Low(5200).Speed(d.Between(.72, .85)).Swell(.07, .09).Even(); y.Mix(x, at, .7 + .15 * i).Mix(T(611286, nose[(k + i) % 4], .5).High(1400).Swell(.1, .15).Even(), at, .5); at += d.Between(.34, .46); }
            return y;
        }, -21);
        double[] howl = [10.1, 20.6, 34.2, 46.2, 57.2, 22.6];
        book.Takes("ape_roar", 6, (k, d) =>
        {
            double s = d.Between(1.35, 1.95), v = d.Between(.7, .8); var throat = T(123042, howl[k], s * v).Speed(v).High(90).Swell(.06, .6).Low(6500).Even(); var rasp = T(479825, new[] { .3, 3.3, 7.0 }[k % 3], Min(1.5, s * .74)).Speed(.74).Swell(.04, .6).Even();
            var start = T(397054, .17, .6).Speed(d.Between(.62, .72)).Even(); return Rows(s + .3, (throat, 1, .04), (rasp, .6, .05), (start, .75, 0), (Chest(k, s, .8), .9, .03)).Shape(t => Min(1, Exp(-1.15 * (t - .35)))).Drive(1.15);
        }, -11, 5);
        // The scream climbs over its own voice and breaks. Four are enough, one hears it only when something went right.
        book.Takes("ape_scream", 4, (k, d) =>
        {
            double v = d.Between(.76, .86); var ape = T(67361, .75 + .12 * k, 2.35).Speed(v).Shape(t => .5 + .5 * Dsp.Ease(t / .25)).Swell(.012, .8).Even(); var goat = T(186921, 3.12, 2.4).Speed(d.Between(.8, .95)).High(200).Swell(.02, .9).Even();
            var burst = T(397054, .17, .8).Speed(.8).Even(); return Rows(3.1, (burst, .9, 0), (ape, 1, .06), (goat, .5, .1), (Chest(k + 2, 2.3, .95), .6, .05), (T(332724, .8, 2.2).Speed(.8).Swell(.3, .8).Even(), .3, .2)).Shape(t => Min(1, Exp(-1.6 * (t - .8)))).Fade(0, .8).Drive(1.25)[..(int)(2.3 * Dsp.Rate)];
        }, -8, 5);
        book.Takes("ape_pain", 6, (k, d) =>
        {
            var (id, at, s) = new[] { (186921, .1, 1.1), (67361, 1.9, .9), (400084, 7.85, .34), (186921, 1.42, .2), (67361, 1.2, .8), (400084, 8.75, .5) }[k]; double v = d.Between(.6, .7); var cry = T(id, at, s).Speed(v).Swell(.01, .2).Even();
            return Rows(1.7, (T(397054, .17, .5).Speed(.75).Even(), .6, 0), (cry, 1, .015), (Chest(k, .8, .85), .6, .02)).Drive(1.4);
        }, -12, 5);
        double[] shorts = [1.4, 1.88, 2.32, 2.8];
        book.Takes("ape_grunt", 7, (k, d) => Rows(.8, (T(186921, shorts[k % 4], .2).Speed(d.Between(.48, .62)).High(70).Even(), .8, .02), (T(488348, new[] { 1.4, 11, 18.3, 27.6 }[k % 4], .5).Speed(1.1).High(80).Swell(.02, .25).Even(), .7, 0), (T(479676, .95 + 4.72 * (k % 3), .5).Speed(.7).Swell(.03, .2).Even(), .4, .03)).Drive(1.3), -15, 5);
        // A chimpanzee that pants and hoots, at half its speed, is laughter. It begins low and does not stop where one expects it.
        (int Id, double At, double Long)[] hoots = [(400085, 1.35, 2.0), (400084, .6, 1.95), (400085, 3.4, 1.8), (400084, 6.75, 1.35), (400085, 5.95, 1.25)];
        book.Takes("ape_laugh", 5, (k, d) => { var h = hoots[k]; double v = d.Between(.5, .58); var x = T(h.Id, h.At, h.Long).Speed(v).High(70).Even(); double s = h.Long / v; return Rows(s + .4, (x, 1, 0), (((double[])x.Clone()).Speed(.75).Low(700)[..(int)(Min(s, s) * Dsp.Rate)], .5, .03)).Shape(t => .7 + .3 * t / s).Fade(.02, .3); }, -13, 5);
        book.Takes("ape_whimper", 3, (k, d) => Rows(3.4, (T(519518, new[] { 41.3, 83.8, 43.2 }[k], 2.9).Speed(d.Between(.88, 1)).High(80).Swell(.15, 1).Even(), 1, 0), (T(611286, near[k], .6).Speed(.6).Swell(.1, .4).Even(), .3, 2.2)), -17);
        // Three hundred kilos on two feet and one hand.
        var sand = Hits(543699, 14, 5, 27.5, .3, .5); var jar = Hits(397596, 7, 0, 10.9, .6, .8);
        book.Takes("ape_step", 8, (k, d) => Rows(.7, (sand[k % sand.Length].Speed(d.Between(.5, .62)).Low(1800).Even(), 1, 0), (jar[k % jar.Length].Speed(d.Between(.6, .75)).Low(240).Even(), .7, .004)), -18, 4);
        book.Takes("ape_fall", 4, (k, d) => Rows(1.5, (T(new[] { 346695, 187136, 614064, 346695 }[k], 0, 1.2).Speed(d.Between(.6, .72)).Even(), 1, 0), (jar[k].Speed(.5).Low(300).Even(), .8, .01), (T(540075, 0, .5).High(150).Speed(.6).Even(), .8, 0), (sand[k + 3].Speed(.6).High(120).Even(), .8, .16), (T(614064, 0, 1).Speed(.6).Even(), .5, .3)), -11, 5);
        book.Takes("slam_hit", 5, (k, d) => Rows(1.4, (T(626405, 0, .54).Speed(d.Between(.42, .52)).Even(), 1, 0), (jar[k].Speed(d.Between(.45, .55)).Even(), .9, 0), (T(217293 - k % 2, 0, .9).Speed(.7).High(140).Low(1800).Even(), 1.1, .005), (sand[k].Speed(.6).High(160).Even(), 1, .008)).Drive(1.7), -8, 5);
        book.Takes("slam_dirt", 5, (k, d) => { var y = Dsp.New(1.4); for (int i = 0; i < 9; i++) y.Mix(sand[d.Pick(sand.Length)].High(700).Speed(d.Between(.8, 1.5)).Even(), Pow(d.Unit(), 1.6) * .8, d.Between(.15, .8)); return y.Mix(T(631406, 1 + 3 * k, 1.1).High(600).Swell(.02, .8).Even(), 0, .6).Shape(t => Exp(-2.4 * t)); }, -18);
        book.Takes("arm_swing", 6, (k, d) => Rows(.9, (T(422512, 0, .37).Speed(d.Between(.42, .55)).Low(2600).Even(), 1, 0), (T(new[] { 485250, 485253, 485256, 485258, 485259, 485268 }[k], 0, .8).Speed(.6).Even(), .5, .1)), -15);
    }
}
