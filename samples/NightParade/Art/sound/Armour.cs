using static System.Math;
using static Tapes;

/// <summary>A man in lacquered plates, tied with cord, who has stood in ice for a very long time.</summary>
static class Armour
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        double[] moves = [.12, .80, 1.44], crumbs = [2.78, 13.6, 17.72, 19.9, 5.7, 3.6]; int[] plates = [1418, 1419, 1421, 1422, 1425, 1427], mail = [384889, 384883];
        // He lifts his arms: small plates run against each other, slower than on a living man, and rime falls off.
        book.Takes("plates_move", 6, (k, d) => Rows(1.1, (T(443746, moves[k % 3], .62).Speed(d.Between(.5, .62)).High(260).Low(6500).Even(), 1, 0), (T(443746, moves[(k + 1) % 3], .5).Speed(d.Between(.72, .85)).High(400).Low(7000).Even(), .5, d.Between(.12, .2)), (T(463386, crumbs[k] + 2, .5).High(900).Low(9000).Swell(.05, .3).Even(), .28, .15)), -20, 4);
        // A blade on frozen plates: it cracks, it does not ring, and it is heavy behind the crack.
        book.Takes("plates_hit", 6, (k, d) => Rows(.8, (T(plates[k], 0, .33).Strike().Speed(d.Between(.62, .74)).Low(7500).Even(), 1, 0), (T(205744, .05, .3).Strike().Speed(d.Between(.6, .7)).Low(1800).Even(), .7, 0), (T(139964, crumbs[k], .35).High(1200).Shape(t => Exp(-8 * t)).Even(), .4, .02), (T(443746, moves[k % 3] + .1, .4).Speed(.7).High(500).Low(6500).Even(), .3, .09)), -15, 4);
        // Each step: the ice takes the weight and complains, and then the skirt of plates falls back against his legs.
        book.Takes("plates_step", 8, (k, d) => Rows(.95, (T(139964, crumbs[k % 6] - .03, .42).Speed(d.Between(.6, .72)).High(90).Low(5200).Even(), 1, 0), (T(205744, .05, .3).Strike().Speed(d.Between(.42, .5)).Low(420).Even(), .8, .02), (T(443746, moves[k % 3] + .08, .45).Speed(d.Between(.58, .7)).High(350).Low(6000).Even(), .5, .13)), -18, 4);
    }
}
