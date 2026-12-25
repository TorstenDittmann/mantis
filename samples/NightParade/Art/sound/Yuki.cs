using static System.Math;
using static Tapes;

/// <summary>The woman of ice in Yunomori. Everything about her is quiet until it is there: her ice is real ice that somebody broke, and no tone in it is made up.</summary>
static class Yuki
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // Ice that somebody breaks on ice, blow after blow. A great piece that gives way under a boot. Icicles that rain on stone.
        double[] blows = [.10, 1.04, 2.04, 3.24, 3.96, 5.26, 7.02, 7.98, 8.78, 9.74], great = [.98, 3.13, 8.71, 12.78, 15.91];
        double[] Blow(int k, double long_ = .5) => T(398806, blows[k % 10], long_);
        // It comes under the ground: first single cracks, then more and more of them, nearer and higher, until it has to come out.
        book.Takes("ice_swell", 4, (k, d) =>
        {
            var y = Dsp.New(.95); for (int i = 0; i < 17; i++) { double u = i / 16.0, at = .74 * Pow(u, .62); y.Mix(Blow(i * 3 + k, .16).Speed(.55 + .5 * u + d.Between(-.05, .05)).High(110).Low(700 + 3600 * u * u).Fade(.002, .09).Even(), at, .16 + .84 * u * u); }
            return y.Mix(T(263906, 3.0 + .25 * k, .9).Speed(.72).Low(420).Fade(.5, .1).Even(), 0, .6);
        }, -15.5, 4);
        // And it is out. A great crack with the ground in it, blades that shoot past each other, and then small pieces, for a long time.
        book.Takes("ice_burst", 5, (k, d) =>
        {
            var y = Dsp.New(2.3).Mix(T(135446, great[k], .42).Speed(d.Between(.74, .84)).High(60).Low(8500).Fade(.002, .3).Even(), 0, 1).Mix(T(135446, great[(k + 1) % 5], .3).Speed(.36).High(35).Low(750).Low(1100).Shape(t => Exp(-4.5 * t)).Even(), .004, 1);
            for (int i = 0; i < 6; i++) y.Mix(Blow(k * 3 + i * 7, .3).Speed(d.Between(.85, 1.25)).High(300).Fade(.001, .2).Even(), .02 + .030 * i + d.Between(0, .02), .55 - .06 * i);
            return y.Mix(T(264420, k % 2 == 0 ? 4.2 : 8.7, 1.9).Speed(d.Between(.92, 1.08)).High(900).Fade(.12, 1.2).Even(), .24, .30);
        }, -13);
        // A flower of ice, as large as a hand.
        double[] creaks = [.30, .52, .80, 1.17, 1.48, 1.90]; book.Takes("ice_grow", 6, (k, d) => Dsp.New(.8).Mix(T(177216, creaks[k], .34).Speed(d.Between(.95, 1.2)).High(260).Fade(.03, .16).Even(), 0, .7).Mix(Blow(k + 2, .22).Speed(d.Between(1.2, 1.5)).High(700).Low(9000).Fade(.001, .16).Even(), .11, 1).Mix(T(264420, 5.0 + .2 * k, .5).High(1800).Fade(.02, .35).Even(), .17, .28), -18);
        // Steel in her, while she is a body: hard, short, and nothing in it that is flesh.
        book.Takes("ice_chip", 6, (k, d) => Dsp.New(.7).Mix(Blow(k * 3, .2).Speed(d.Between(1.05, 1.3)).High(220).Fade(.0005, .13).Even(), 0, 1).Mix(T(135446, great[k % 5], .2).Speed(1.25).High(160).Low(3200).Fade(.001, .14).Even(), 0, .7).Mix(T(264420, 11.0 + .17 * k, .5).High(1500).Fade(.01, .35).Even(), .06, .22), -15);
        // She does not walk, she is moved: snow that is brushed by something without weight.
        double[] brushed = [.44, 4.38, 5.14, 5.92, 6.70]; book.Takes("her_glide", 5, (k, d) => T(379331, brushed[k], .52).Speed(d.Between(.80, .90)).High(420).High(300).Low(4800).Bell(1500, .8, 3).Swell(.13, .30).Even(), -23);
        // The air goes to her first.
        book.Takes("her_draw", 3, (k, d) => { var x = T(579309, .5, 1.5); Array.Reverse(x); return x.Speed(1.7 + .12 * k).High(700).Low(6500).Swell(.62, .05).Even(); }, -24, 4);
        // And comes back: one second of white, a breath as wide as a street, with grains of ice in it that hit whatever stands there.
        book.Takes("her_wind", 3, (k, d) =>
        {
            var y = Dsp.New(2.1).Mix(T(121584, 1.2 + 2.6 * k, 1.9).Speed(.92).High(180).Low(7500).Swell(.10, 1.1).Even(), 0, .8).Mix(T(559063, .95, 1.6).Speed(k == 1 ? .82 : .9).High(120).Swell(.16, .8).Even(), .03, 1).Mix(T(535017, k == 1 ? 6.6 : 22.4, 1.7).Speed(1.1).High(500).Low(3800).Swell(.14, 1.0).Even(), 0, .4);
            for (int i = 0; i < 22; i++) y.Mix(Blow(i + k, .06).Speed(d.Between(1.6, 2.4)).High(2500).Fade(.0005, .04).Even(), .12 + .05 * i + d.Between(0, .04), d.Between(.06, .2)); return y;
        }, -14, 4);
        // The spring freezes, from the end of the street to the pool. What runs ahead under the ice is heard before the ice is there.
        double[] runs = [.53, .72, .90, 1.10, 1.46, 1.62]; book.Takes("freeze_run", 6, (k, d) => Dsp.New(1.5).Mix(T(177223, runs[k], .4).Speed(d.Between(.62, .78)).High(140).Fade(.003, .25).Even(), 0, .8).Mix(Blow(k * 3 + 1, .3).Speed(.6).High(90).Low(2600).Fade(.002, .2).Even(), .02, 1).Mix(Blow(k + 5, .2).Speed(.85).Low(4200).Fade(.002, .14).Even(), .19 + .05 * d.Unit(), .6).Mix(T(263918, .5 + .25 * k, .7).Speed(.7).High(120).Low(1500).Swell(.2, .5).Even(), .05, .4), -16);
        book.Bed("bed_freeze", 1, d =>
        {
            var x = Dsp.New(16).Mix(T(264991, 2, 16).High(1600).High(1200).Even(), 0, .55); for (int i = 0; i < 7; i++) x.Mix(T(263906, i % 2 == 0 ? 2.7 : 3.4, 2.9).Speed(.66 + .06 * (i % 4)).High(130).Low(3000).Swell(.8, .9).Even(), i * 2.1 + d.Between(0, .3), .6);
            x = x.Even().Drive(.9); return new Stereo(x, (double[])x.Clone()).Weave(1.5).L;
        }, -22, 3);
        // The shut gate on the road. A bar that has lain in ice for forty winters: the wood strains, the ice answers, and after one second it lets go.
        book.Takes("bar_frees", 2, (k, d) =>
        {
            var y = Dsp.New(2.6).Mix(T(590157, .3, 1.2).Speed(k == 0 ? .92 : 1.0).High(120).Low(3800).Fade(.12, .1).Even(), 0, .5); for (int i = 0; i < 6; i++) y.Mix(Blow(i * 3 + k, .2).Speed(.6 + .05 * i).High(120).Low(2600).Fade(.002, .12).Even(), .25 + .14 * i, .18 + .06 * i);
            return y.Mix(T(135446, great[k], .42).Speed(.8).High(70).Fade(.002, .3).Even(), 1.0, 1).Mix(T(94355, 3.55, .5).Speed(.55).Low(1400).Fade(.003, .5).Even(), 1.02, .6).Mix(T(264420, 4.2 + 4.5 * k, 1.5).High(900).Fade(.05, .9).Even(), 1.1, .3);
        }, -15);
        // And the gate itself, which has forgotten that it can turn. Five seconds, on two hinges.
        book.Takes("gate_opens", 1, (k, d) => Dsp.New(6.2).Mix(T(94355, 3.56, 2.5).Speed(.52).High(70).Low(3600).Swell(.2, 1.0).Even(), 0, .8).Mix(T(32265, 2.1, 2.3).Speed(.47).High(60).Low(2200).Swell(.5, 1.6).Even(), .5, .55).Mix(T(558193, .1, 3.0).Speed(.58).High(50).Low(1300).Swell(.4, 1.2).Even(), 0, .5), -17, 4);
        // A cord round a village, with a hundred little bells of brass, so that they hear when something small comes in. A stretch of it shakes at once, and two or three of them are late.
        double[] shaken = [2.9, 3.53, 4.78, 5.5, 7.74, 9.19, 11.17, 12.3, 13.53, 14.64, 15.98, 17.92], muffled = [.8, 1.66, 2.85, 3.58, 4.78, 5.46, 6.5, 7.82, 8.82, 9.5];
        book.Takes("cord_bells", 6, (k, d) =>
        {
            double[] One(int i) => (i % 3 == 2 ? T(235458, muffled[(i * 3 + k) % 10] - .005, .26) : T(123654, shaken[(i * 5 + k) % 12] - .005, .34)).Speed(d.Between(.78, 1.16)).High(900).Low(9500).Fade(.001, .2).Even();
            var y = Dsp.New(2.3); for (int i = 0; i < 8; i++) y.Mix(One(i), .012 + .035 * i + d.Between(0, .03), d.Between(.45, 1)); double[] late = [.62, 1.02, 1.63]; for (int i = 0; i < 3; i++) y.Mix(One(i + 8), late[i] + d.Between(-.08, .08), .42 - .1 * i); return y;
        }, -19, 4);
        // One's own breath, in the night in which it can kill. Taken in fast and kept. Let out slowly between the teeth. And when it can no longer be held: out, and in again at once.
        double[] in_ = [29.42, 31.55, 84.55, 91.45]; double[] Take(int k, double long_) => T(444726, in_[k % 4], long_).High(200).Low(8000);
        book.Takes("breath_hold", 4, (k, d) => Take(k, .62).Speed(d.Between(1.12, 1.25)).Swell(.12, .06).Even(), -23.5, 4);
        (double At, double Long)[] slow = [(45.85, .75), (50.45, 1.1), (56.5, 1.15), (6.4, .7)]; book.Takes("breath_let", 4, (k, d) => T(444726, slow[k].At, slow[k].Long).Speed(d.Between(.86, .96)).High(180).Low(5200).Swell(.09, .4).Even(), -23.5, 4);
        double[] hard = [28.2, 30.42, 32.42]; book.Takes("breath_burst", 3, (k, d) => Dsp.New(2.6).Mix(T(444726, hard[k], .72).High(150).Low(7500).Fade(.01, .25).Even(), 0, 1).Mix(Take(k + 2, .8).Speed(1.05).Swell(.12, .12).Even(), .74, .75).Mix(T(444726, slow[k].At, .7).Speed(1.05).High(160).Low(5500).Swell(.06, .35).Even(), 1.5, .5), -21, 4);
    }
}
