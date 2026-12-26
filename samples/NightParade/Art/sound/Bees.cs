using static System.Math;
using static Tapes;

/// <summary>A tree full of bees, and the flint that makes the smoke for them.</summary>
static class Bees
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    /// <summary>Two pieces that follow each other are together as loud as one, so that a hum has no seam.</summary>
    private static double[] Seam(double[] x, double blend) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Sin(PI / 2 * Min(1, Min(t, end - t) / blend))); }

    public static void Make(Book book)
    {
        // A swarm at home in its tree, a third deeper than in its box, behind bark. One piece begins every 1.27 seconds. It stops as it is, without a tail: the silence is what one waits for.
        double[] from = [2.0, 4.3, 6.2, 10.4, 12.6, 14.4, 17.3, 18.4]; const double Low = .80, Round = 1.267, Blend = .133;
        book.Takes("bees", 8, (k, d) => Seam(T(546934, from[k], (Round + Blend) * Low).Speed(Low).High(85).Low(1900).Low(3200).Even(0, .4), Blend), -22, 4);
        // The same swarm outside, an octave higher, and three of them at one’s own ear.
        double[] near = [.55, 1.2, 1.9, 2.5];
        book.Takes("bees_angry", 8, (k, d) => { const double seconds = .80; var swarm = T(546934, from[k], seconds * 2 * Low).Speed(2 * Low).High(260).Low(6500).Even(0, .3); var one = T(k % 2 == 0 ? 584535 : 569154, near[k % 4] + (k % 2 == 0 ? 0 : .3), seconds * d.Between(1.35, 1.7)).High(220).Low(5200).Even(0, .3); double turn = d.Between(0, Tau); return Seam(Dsp.New(seconds).Mix(swarm, 0, .8).Mix(one.Shape(t => .45 + .4 * Sin(Tau * t * 2.1 + turn)), 0, .7).Drive(1.3), .133); }, -19, 4);
        // It comes, sits, and bites. Nothing answers.
        (int, double)[] comes = [(584535, 6.90), (584535, 9.10), (569154, 4.10), (584535, 4.50)];
        book.Takes("sting", 4, (k, d) => { var buzz = T(comes[k].Item1, comes[k].Item2, .24).Speed(d.Between(1.35, 1.6)).High(300).Low(6000).Shape(t => .25 + 5 * t).Fade(.01, .006).Even(); return Rows(.26, (buzz, .8, 0), (T(628950, 1.415, .03).High(900).Fade(.001, .02).Even(), .8, .145)); }, -19, 4);
        // Steel over the edge of a flint.
        var hits = Hits(499027, 6, 3, 27, .5, .35);
        book.Takes("strike", 6, (k, d) => ((double[])hits[k % hits.Length].Clone()).Speed(d.Between(.92, 1.05)).High(380).Low(9500).Fade(.001, .12).Even(), -19, 4);
    }
}
