using static System.Math;
using static Tapes;

/// <summary>Amagaura as one hears it from the road: a rope that knocks on a pole, cloth in the wind, water between stilts. And its tower: oil, a shutter, a light. For the baths of Yunomori a tub of cedar.</summary>
static class Bay
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // A wet rope against wood. The pole is thin at the top, and all of it answers.
        double[] ropes = [29.51, 51.56, 64.35, 66.85, 77.15, 56.85]; var posts = Hits(463653, 8, 7, 60, .5, .30);
        book.Takes("flag_rope", 6, (k, d) => Rows(.45, (T(216907, ropes[k] - .01, .3).Speed(d.Between(.74, .86)).High(300).Low(4200).Fade(.002, .2).Shape(t => Exp(-10 * t)).Even(), .7, 0), (posts[k].Speed(d.Between(1.15, 1.35)).High(280).Low(3200).Fade(.001, .12).Even(), 1, 0)), -22, 4);
        (int Id, double At, double Long)[] flaps = [(386796, .22, 1.1), (386796, 4.42, 1.5), (386794, .36, 1.0), (386794, 2.68, 1.05), (386796, 1.42, 1.3)];
        book.Takes("flag_flap", 5, (k, d) => T(flaps[k].Id, flaps[k].At, flaps[k].Long).Speed(d.Between(.70, .82)).High(120).Low(4200).Swell(.05, .5).Even(), -21, 3);
        // Water that goes in among the stilts and does not find the way out at once.
        book.Bed("bed_stilts", 1, d => { var x = T(574869, 4, 37).High(110).Low(5200).Even(); return new Stereo(x, (double[])x.Clone()).Weave(4).L; }, -22, 2);

        // Oil is thicker than water: it comes as one string and makes no drops.
        book.Takes("tower_oil", 3, (k, d) => Rows(2.4, (T(51431, 1.2 + 1.9 * k, 1.3).Speed(d.Between(.50, .56)).High(140).Low(2300).Swell(.25, .6).Even(), 1, 0), (posts[k].Speed(.8).High(300).Low(2600).Fade(.002, .1).Even(), .35, .02)), -23, 3);
        // The shutter is a heavy disc of wood on a peg that nobody has greased since the autumn.
        double[] slides = [1.0, 3.6, 6.2, 8.6];
        book.Takes("tower_shutter", 4, (k, d) => Rows(1.5, (T(444793, slides[k], 1.2).Speed(d.Between(.72, .82)).High(90).Low(4200).Swell(.12, .4).Even(), 1, 0), (T(596513, 2.0 + 2.2 * k, .9).Speed(.8).High(180).Low(3200).Swell(.2, .5).Even(), .45, .1)), -20, 4);
        (int Id, double At)[] ends = [(444793, 10.28), (450375, 7.36), (450375, 24.41)];
        book.Takes("tower_shuts", 3, (k, d) => T(ends[k].Id, ends[k].At - .01, .7).Speed(d.Between(.66, .76)).High(60).Low(3600).Fade(.002, .45).Even(), -18, 4);

        // A tub of cedar is set down on wet stone, and what was left in it runs over the floor.
        double[] runs = [1.6, 2.92, 1.6, 2.92, 1.6], at = [1.88, 4.83, 3.84, 5.73, 7.66];
        book.Takes("tub", 5, (k, d) => Bathes(Rows(1.3, (T(389459, .40, .6).Speed(new[] { .78, .92, .70, .85, 1.0 }[k]).High(110).Low(3600).Fade(.002, .35).Even(), 1, 0), (T(389459, .40, .3).Speed(new[] { 1.05, .8, .95, 1.1, .75 }[k]).High(200).Fade(.002, .2).Even(), k % 2 == 0 ? .5 : 0, .17), (T(545595, at[k], .6).Speed(.9).High(300).Low(6000).Swell(.05, .4).Even(), .35, .25))), -20, 4);

        // The wooden fish of the monastery, the same one, never struck twice in the same spot. It was carved for a prayer, and it carries through walls.
        book.Takes("wooden_fish", 6, (k, d) => T(607215, 0, 1.2).Speed(new[] { .78, .80, .765, .79, .775, .81 }[k]).High(120).Low(new[] { 4200, 3400, 3800, 3000, 4600, 3600 }[k]).Fade(.0005, .5).Even(), -20, 4);

        // Two who call over the water. It takes the edge off every word, and what is left is how long somebody holds it.
        double[] calls = [1.35, 4.00, 7.75, 10.75];
        book.Takes("call_father", 4, (k, d) => Over(T(557375, calls[k] - .08, 1.35).Speed(d.Between(.90, .95)).High(170).Low(2600).Fade(.03, .25).Even()), -18, 4);
        double[] small = [1.12, 1.20, 1.05]; book.Takes("call_child", 3, (k, d) => Over(T(443760, 1.90, 1.12).Speed(small[k]).High(260).Low(3000).Fade(.03, .2).Even()), -19, 4);
    }
    // The hill behind the bay says it once more, long after and without its edge.
    private static double[] Over(double[] x) { var far = ((double[])x.Clone()).Low(1100); return Rows(x.Length / 48000.0 + .9, (x, 1, 0), (far, .16, .62)); }
    // A room of wet boards and stone, four paces wide.
    private static double[] Bathes(double[] x) { var y = (double[])x.Clone(); foreach (var (late, loud) in new[] { (.019, .42), (.031, .36), (.047, .28), (.071, .22), (.103, .15), (.149, .10) }) for (int i = (int)(late * 48000); i < y.Length; i++) y[i] += loud * x[i - (int)(late * 48000)]; return y; }
}
