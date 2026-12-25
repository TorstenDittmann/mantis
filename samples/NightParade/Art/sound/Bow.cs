using static System.Math;
using static Tapes;

/// <summary>The long bow, what its arrows end in, the back of the hunter on the ground, and his feet in deep water.</summary>
static class Bow
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    /// <summary>A stick that is held at one end and goes on trembling.</summary>
    private static double[] Shaft(double speed, double beat, double fade) => T(130532).Speed(speed).High(70).Shape(t => (.55 + .45 * Cos(Tau * beat * t)) * Exp(-fade * t)).Even();

    public static void Make(Book book)
    {
        // Hemp against bamboo, high above the hand: one dry crack. Then the whole bow hums, and it is over before one breathes in.
        double[] shots = [2.72, 11.62, 20.82, 30.02, 39.9, 48.95, 57.75, 66.35]; book.Takes("string", 8, (k, d) => Rows(.9, (T(394185, .075, .16).Speed(d.Between(.92, 1.06)).High(180).Fade(.002, .05).Even(), 1, 0), (T(347884, shots[k], .4).Speed(d.Between(.86, .96)).High(260).Low(9000).Strike(.2).Even(), .7, .004),
            (Shaft(d.Between(.42, .47), 0, 5), .4, .012), (Shaft(d.Between(.63, .7), 11, 7), .16, .02)), -16, 5);
        // The bow is bent: hemp and bamboo, slowly.
        book.Takes("bow_draw", 3, (k, d) => T(490556, new[] { 0, .05, .0 }[k], new[] { 1.1, 1.75, 1.45 }[k]).Speed(d.Between(.82, .95)).High(200).Low(5000).Fade(.05, .3).Even(), -27);
        // Feathers for a tenth of a second, then something soft that is not empty. No steel. The shaft trembles.
        (int, double)[] soft = [(207804, .02), (207804, 1.02), (207805, 4.06), (207804, 3.04), (207805, 5.1), (207805, 7.26), (207805, 9.1)]; book.Takes("arrow_flesh", 7, (k, d) => Rows(.95, (T(soft[k].Item1, soft[k].Item2 + .15, .42).Speed(d.Between(.8, .9)).High(60).Low(5200).Even(), 1, 0), (T(534946, .165, .3).Speed(.72).Low(1500).Even(), .75, .085), (Shaft(d.Between(.5, .56), 24, 7), .2, .1)), -17, 5);
        // The same arrow in a trunk: short, hard, and the shaft sings.
        book.Takes("arrow_wood", 5, (k, d) => Rows(1.1, (T(534956, .09, .32).Speed(d.Between(.88, 1.04)).High(80).Even(), 1, 0), (Shaft(d.Between(.6, .68), 26, 4.2), .4, .02), (Shaft(d.Between(.9, 1.02), 31, 5), .18, .02)), -17, 5);
        // On one's back. The body first, the arm after it, the lacquer of the scabbard, and what lay on the ground.
        var knock = Hits(554732, 16, 1, 50, .5, .45); book.Takes("back_down", 5, (k, d) => Rows(1.3, (T(584414, k % 2 == 0 ? .68 : 2.5, k % 2 == 0 ? .53 : .5).Speed(d.Between(.72, .82)).High(35).Low(4200).Even(), 1, 0), (((double[])knock[k * 3 % knock.Length].Clone()).Speed(d.Between(1.15, 1.3)).High(400).Shape(t => Exp(-20 * t)).Even(), .3, .07), (((double[])knock[(k * 3 + 1) % knock.Length].Clone()).Speed(1.35).High(400).Shape(t => Exp(-24 * t)).Even(), .16, .19)), -15, 5);
        // The litter comes down on one corner first. Its joints take what is in it.
        book.Takes("litter_down", 2, (k, d) => Rows(1.8, (((double[])knock[4 + k].Clone()).Speed(.45).High(50).Even(), 1, 0), (((double[])knock[7 + k].Clone()).Speed(.5).High(50).Even(), .8, .13), (T(584414, .68, .5).Speed(.6).Low(900).Even(), .7, .01), (T(509536, k == 0 ? 5.2 : 8.0, .9).Speed(.8).High(150).Low(4500).Fade(.04, .4).Even(), .4, .16)), -15, 5);
        // Water to the thigh: the leg pushes it away, and it closes behind.
        double[] steps = [18.85, 21.5, 24.25, .55, 4.85, 12.4, 13.5, 7.6]; book.Takes("wade", 8, (k, d) => T(342932, steps[k], .95).Speed(d.Between(.74, .86)).High(110).Low(6500).Swell(.08, .5).Even(), -21);
    }
}
