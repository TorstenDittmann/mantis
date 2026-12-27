using static System.Math;
using static Tapes;

/// <summary>What people do with their hands once it is over: new boards for a pier, a pot on a fire, a hoe, and a door that somebody shuts before it is dark.</summary>
static class Hands
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // A mallet of wood on a board that lies on two beams with the sea under it: the mallet, the board, and the boards beside it that are not nailed down yet.
        var loose = Hits(463653, 6, 7, 60, .5, .26);
        book.Takes("mallet_board", 6, (k, d) => Rows(.95, (T(386227, new[] { .0, 2.978, 5.982, 8.982 }[k % 4], .5).Speed(d.Between(.82, .98)).High(80).Low(5200).Shape(t => Exp(-5 * t)).Even(), 1, 0),
            (T(569723, 0, .3).Speed(d.Between(.62, .74)).High(90).Low(2600).Fade(.001, .12).Even(), .55, .002), (loose[k % loose.Length].Speed(d.Between(.86, 1.05)).High(250).Low(4200).Fade(.004, .25).Even(), .20, .018)), -18, 4);

        // Barley and fish, thick, and the fire under it kept low. It does not boil, it turns over.
        book.Bed("bed_pot", 1, d => { var x = T(456382, 5.3, 8.1).Speed(.80).High(130).Low(3000).Even().Drive(1.1); return new Stereo(x, (double[])x.Clone()).Weave(2.5).L; }, -25, 3);

        // The iron goes into earth that has been turned before, and then it draws the earth toward the feet.
        double[] irons = [4.518, 6.876, 9.710, 10.694, 13.628, 15.642], draws = [.36, 1.24, 1.98, 2.66, 3.50, 4.28];
        book.Takes("hoe", 6, (k, d) => Rows(1.35, (T(420051, irons[k], .30).Speed(d.Between(.84, .96)).High(80).Low(6000).Fade(.002, .16).Even(), 1, 0), (T(593403, 1.822, .3).Speed(d.Between(.55, .65)).High(60).Low(900).Fade(.002, .2).Even(), .55, 0),
            (T(461921, draws[k], .62).Speed(d.Between(.74, .84)).High(160).Low(6800).Swell(.10, .30).Even(), .60, .14), (T(541528, .42 + .3 * k, .5).Speed(.8).High(300).Low(5200).Swell(.05, .3).Even(), .22, .45)), -20, 4);

        // One wooden door as broad as a man, in a groove that forty years have made smooth. It takes three seconds and gets nowhere faster in the middle than a hand does. Shut, it meets the post. Open, it only stops.
        double[] Runs(int k, double speed) => T(62453, k == 1 ? 4.0 : 1.35, 1.95).Speed(speed).High(75).Low(3600).Swell(.35, .5).Even(); double[] Grain(int k) => T(447137, .24, .56).Speed(.30 + .02 * k).High(200).Low(4200).Swell(.5, .7).Even();
        book.Takes("door_shuts", 3, (k, d) => Rows(3.5, (Runs(k, .68 + .02 * k), 1, 0), (Grain(k), .22, .45), (T(569723, 0, .3).Speed(.60 + .04 * k).High(80).Low(2400).Fade(.001, .14).Even(), .75, 2.72), (T(104002, .02 * k, .14).Speed(1.1).High(220).Fade(.002, .1).Even(), .3, 2.80)), -21, 4);
        book.Takes("door_opens", 3, (k, d) => Rows(3.3, (Runs(k + 1, .70 + .02 * k), 1, 0), (Grain(k), .22, .40), (T(569723, 0, .3).Speed(.52 + .03 * k).High(80).Low(1200).Fade(.002, .14).Even(), .28, 2.74)), -23, 4);
    }
}
