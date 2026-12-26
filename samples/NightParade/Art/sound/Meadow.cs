using static System.Math;
using static Tapes;

/// <summary>What lives by day in the meadows and at the water, and goes away when somebody comes.</summary>
static class Meadow
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // One crane calls over a lake, and the woods on the other side say it once more. The answer of the second bird is a layer of its own in the game.
        double[] calls = [5.12, 21.49, 34.71, 45.73, 62.24]; book.Takes("crane_call", 5, (k, d) => T(548491, calls[k], 2.9).High(420).Low(9000).Fade(.004, 1.1).Even(), -20, 4);
        // The sow blows once through her nose, hard and short, and puts a foot down with it.
        (int Id, double At, double Long)[] blows = [(233147, .325, .3), (233163, .075, .27), (233165, .205, .42), (233181, 2.44, .3), (233181, .22, .3), (233181, 1.28, .5)]; double[] hits = [6.0, 6.63, 7.48, 7.05, 6.24, 7.26];
        double[] Hoof(int k, double speed) => T(479703, hits[k % 6] - .02, .2).Speed(speed).High(50).Low(2600).Shape(t => Min(1, t / .006) * Exp(-15 * t)).Even();
        book.Takes("boar_huff", 6, (k, d) => Rows(.8, (T(blows[k].Id, blows[k].At, blows[k].Long).Speed(d.Between(.68, .78)).High(110).Fade(.003, .12).Even(), 1, 0), (Hoof(k, d.Between(.7, .8)), .6, .09)), -16, 4);
        // A real one on the edge of a wood, and pigs of a farm for the others.
        (int Id, double At, double Long, double Speed)[] cries = [(425241, 3.95, 1.35, 1), (479657, 2.62, 1.3, 1.12), (479657, .92, 1.35, 1.18), (233175, .33, 1.15, 1.05)];
        book.Takes("boar_squeal", 4, (k, d) => T(cries[k].Id, cries[k].At, cries[k].Long).Speed(cries[k].Speed).High(380).Fade(.01, .25).Even(), -19, 4);
        // Ninety kilos on four small feet, on earth.
        book.Takes("boar_hoof", 6, (k, d) => Rows(.42, (Hoof(k, d.Between(.8, .95)), 1, 0), (Hoof(k + 2, d.Between(.9, 1.05)), .55, .075)), -17, 4);
        // A hind gives the alarm: one hoarse bark, and nobody grazes any more.
        double[] barks = [3.3, 8.1, 11.6, 17.42, 19.8]; book.Takes("hind_bark", 5, (k, d) => T(203593, barks[k], .75).High(520).Low(2600).Fade(.03, .3).Even(), -20, 4);
    }
}
