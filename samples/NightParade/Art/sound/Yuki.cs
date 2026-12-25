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
        // The court of the castle, where one night has stood still for forty years. Whatever one takes out of it holds on for a moment, lets go, and leaves a few grains behind.
        book.Takes("still_lets_go", 3, (k, d) => { var y = Dsp.New(1.3).Mix(T(177216, creaks[k + 1], .30).Speed(1.35).High(500).Swell(.10, .10).Even(), 0, .35).Mix(Blow(k * 3 + 1, .22).Speed(1.55 + .1 * k).High(500).Fade(.0005, .14).Even(), .20, 1).Mix(T(135446, great[k], .2).Speed(1.6).High(700).Fade(.001, .14).Even(), .205, .4);
            for (int i = 0; i < 7; i++) y.Mix(Blow(i + k * 2, .05).Speed(d.Between(2.0, 2.7)).High(2500).Fade(.0005, .04).Even(), .30 + .07 * i * (1 + .12 * i), .30 * Exp(-.35 * i)); return y; }, -19);
        // Five fingers off a shaft, one after the other. Each is stiff, and the last one lets the spear go.
        book.Takes("still_fingers", 1, (k, d) => { double[] when = [.02, .19, .34, .47, .66]; var y = Dsp.New(1.7); for (int i = 0; i < 5; i++) y.Mix(T(177216, creaks[i], .14).Speed(1.05 + .06 * i).High(300).Low(5000).Swell(.05, .05).Even(), when[i], .4).Mix(Blow(i * 3 + 2, .16).Speed(1.15 + .08 * i).High(350).Low(6500).Fade(.0008, .10).Even(), when[i] + .06, i == 4 ? 1 : .62);
            for (int i = 0; i < 6; i++) y.Mix(Blow(i + 3, .05).Speed(d.Between(1.9, 2.6)).High(2500).Fade(.0005, .04).Even(), .80 + .09 * i, .26 * Exp(-.3 * i)); return y; }, -19);
        // A stone as heavy as a man that hangs in the air. It has to be pushed out of its place, and the place breaks.
        book.Takes("still_stone", 1, (k, d) => Dsp.New(1.4).Mix(T(263906, 3.0, .5).Speed(.62).High(60).Low(1800).Swell(.12, .2).Even(), 0, .7).Mix(T(135446, great[1], .42).Speed(.72).High(60).Fade(.002, .3).Even(), .10, 1).Mix(Blow(4, .4).Speed(.7).High(110).Fade(.001, .25).Even(), .12, .6).Mix(T(264420, 8.7, 1.0).High(900).Fade(.05, .7).Even(), .2, .28), -16);
        // And it lies in the snow, where it should have come down forty years ago: a dull blow with weight in it, and snow that it throws aside.
        book.Takes("stone_lands", 1, (k, d) => Dsp.New(2.0).Mix(T(487080, 4.75, .3).Speed(.42).Low(520).Fade(.002, .4).Even(), 0, 1).Mix(T(450848, 0, .5).Speed(.42).Low(700).Fade(.004, .5).Even(), 0, .9).Mix(T(451980, 3.9, .8).Speed(.62).High(150).Low(4200).Fade(.008, .7).Even(), .01, .55).Mix(T(620195, .25, 1.6).High(200).Low(3000).Fade(.05, 1.2).Even(), .06, .22), -13);
        // A harp of ice on the pass. Each string is a wine glass that somebody tuned with water and struck, and the same glass under a wet finger is what goes on ringing. Its notes are the scale of all the music here, E F A B C.
        (double Note, int Struck, double Its, int Sung, double Sings)[] glasses = [(329.63, 255619, 313.3, 256226, 292.5), (349.23, 255615, 351.2, 256223, 350.1), (440, 255661, 416.1, 256240, 467.3), (493.88, 255658, 495.6, 256240, 467.3), (523.25, 255665, 523.9, 256246, 524.5), (659.26, 255663, 590.1, 256248, 664.7), (698.46, 255652, 744.6, 256247, 698.8), (880, 255650, 836.0, 256231, 834.6), (987.77, 255657, 988.2, 256238, 986.4), (1046.5, 255654, 1049.4, 256235, 1045.2)];
        // A finger that goes round a glass makes the tone come and go with each round. Ice has no finger, so most of that is evened out.
        double[] Still(double[] x) { int half = Dsp.Rate / 16; double sum = 0, all = 0; foreach (double v in x) all += v * v; double floor = .06 * Sqrt(all / x.Length); var y = new double[x.Length]; for (int i = -half; i < x.Length; i++) { if (i + half < x.Length) sum += x[i + half] * x[i + half]; if (i - half > 0) sum -= x[i - half - 1] * x[i - half - 1]; if (i >= 0) y[i] = x[i] / (Pow(Max(0, sum) / (2 * half), .43) + floor); } return y; }
        double[] Sings(int i, double from, double long_) { var g = glasses[i]; return Still(T(g.Sung, from, long_ * 1.2).Speed(g.Note / g.Sings).High(g.Note * .6).Low(7000).Even()).Even(0, .3); }
        for (int i = 0; i < glasses.Length; i++)
        {
            int n = i; var g = glasses[n]; book.Takes("harp_" + (char)('a' + n), 2, (k, d) => Dsp.New(4.2)
                .Mix(T(g.Struck, 0, 4).Speed(g.Note / g.Its).High(g.Note * .5).Low(k == 0 ? 9000 : 7000).Drive(1.6).Even(), 0, 1)
                .Mix(Sings(n, 4 + 5.5 * k, 4).Shape(t => Dsp.Ease(t / .05) * Exp(-t * (.75 + .06 * n))), .012, .55)
                .Mix(Blow(n + 3 * k, .07).Speed(d.Between(1.5, 1.9)).High(1500).Low(9000).Fade(.0005, .05).Even(), 0, .30)
                .Mix(T(264420, 5.0 + .13 * n + .6 * k, .5).High(2400).Fade(.02, .4).Even(), .05, .07).Fade(0, 1.2), -13.5);
        }
        // The last string is hair. A string of silk, two octaves below the others, and somebody who seems to sing in it.
        book.Takes("harp_hair", 2, (k, d) => Dsp.New(6.5).Mix(T(24565, .02, 6.4).High(50).Low(2600).Fade(.004, 2).Even(), 0, 1).Mix(T(24566, .02, 6).High(90).Low(1500).Fade(.05, 2).Even(), .02, .45)
            .Mix(Still(T(256226, 6 + 5 * k, 3.2).Speed(.5 * 329.63 / 292.5).Low(1300).Even()).Even(0, .3).Swell(1.3, 2.6), .35, .30).Fade(0, 1.6), -12.5);
        // When nobody moves, the wind plays it: no stroke, only the glasses, one after the other and never quite awake.
        book.Takes("harp_wind", 2, (k, d) =>
        {
            var y = Dsp.New(6); int[] which = k == 0 ? [0, 3, 5, 2, 8] : [2, 4, 5, 1, 9]; for (int i = 0; i < 5; i++) y.Mix(Sings(which[i], 9 + i, 2.6).Swell(.9, 1.5), .15 + .62 * i, .55 - .06 * i);
            return y.Mix(T(121584, 1.2 + 2.6 * k, 4).Speed(.8).High(300).Low(3500).Swell(1.2, 1.8).Even(), 0, .35).Fade(.2, 1);
        }, -24, 3);
        // And in the end all of it comes down. First one, then the ones beside it, then the great pieces on the stone, and at last the water that was under it.
        book.Takes("harp_falls", 1, (k, d) =>
        {
            var y = Dsp.New(6.5).Mix(T(135446, great[1], .42).Speed(.9).High(70).Fade(.002, .3).Even(), 0, .6);
            for (int i = 0; i < 16; i++) { double u = i / 15.0; y.Mix(T(glasses[9 - i * 7 % 10].Struck, 0, 1.2).Speed(d.Between(.7, 1.5)).High(300).Drive(1.6).Fade(0, .8).Even(), .25 + 2.2 * Pow(u, .7) + d.Between(0, .08), .10 + .16 * u); y.Mix(Blow(i * 3, .4).Speed(1.15 - .55 * u + d.Between(-.08, .08)).High(140).Fade(.001, .25).Even(), .3 + 2.2 * Pow(u, .7) + d.Between(0, .06), .25 + .45 * u); }
            y.Mix(T(264420, 3.85, 3).Speed(.9).High(700).Fade(.05, 1.2).Even(), .5, .4).Mix(T(135446, great[3], .5).Speed(.42).High(35).Low(900).Fade(.002, .35).Even(), 2.42, 1).Mix(T(135446, great[4], .42).Speed(.7).High(60).Fade(.002, .3).Even(), 2.5, .9);
            return y.Mix(T(264420, 7.75, 2.2).Speed(.8).High(500).Fade(.02, 1.4).Even(), 2.5, .5).Mix(T(434978, .05, 1.8).Speed(.8).High(60).Low(6500).Fade(.01, 1).Even(), 2.55, .6).Even().Drive(.7);
        }, -10);
        // Forty men who have stood in the ice for a long time breathe out together. Seven real breaths, slowed, over and under each other, none of them quite at the same moment.
        (int Tape, double At, double Long)[] breaths = [(318083, 2.03, 1.15), (318091, .78, 1.5), (540800, 5.18, 1.2), (513854, .16, 1.5), (513854, 3.74, 1.6), (361869, 3.64, 1.1), (540800, 9.38, 1.2)];
        book.Takes("ice_breath", 3, (k, d) =>
        {
            var y = Dsp.New(5.2); for (int i = 0; i < 40; i++) { var b = breaths[(i * 3 + k) % 7]; double late = .55 * Pow(d.Unit(), 1.4), far = d.Between(0, 1); y.Mix(T(b.Tape, b.At, b.Long).Speed(d.Between(.42, .66)).High(160).Low(3800 - 2400 * far).Fade(.16, .7).Even(), late, d.Between(.5, 1) * (1 - .5 * far)); }
            return y.Walls(d, .30, .03, .24, 14, 2200).Shape(t => 1 - .75 * Dsp.Ease((t - 1.6) / 1.9)).Fade(.05, 1.2);
        }, -20, 4);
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
