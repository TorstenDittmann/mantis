using static System.Math;
using static Tapes;

/// <summary>What the island does for a hunter in the great fights: a kiln that draws, the small bells under the eaves, incense, and the cloth over a mirror.</summary>
static class Favours
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // The moss is out of its mouth, and the kiln draws. A breath in through the whole length of the hill, and then the fire that it feeds. The next one begins before this one has ended.
        double[] roars = [1.0, 7.4, 13.2, 19.5, 26.3], draws = [.86, 1.72, 4.38, 6.16, 8.92];
        book.Takes("kiln_roars", 5, (k, d) => Rows(3.9, (T(554855, roars[k], 2.6).Speed(d.Between(.66, .74)).High(32).Low(1500).Swell(1.1, 1.9).Even(), 1, .1), (T(363091, 1.5 + 5 * k, 2.2).Speed(.58).High(40).Low(700).Swell(1.0, 2.0).Even(), .55, .15),
            (T(386164, .25, 2.2).Speed(.52 + .02 * k).High(45).Low(520).Swell(1.5, 2.0).Even(), .32, .1), (T(567083, draws[k], .46).Speed(.36 + .02 * k).High(170).Low(2100).Swell(.45, .55).Even(), .50, 0)), -19, 4);

        // Small bells of iron under the eaves of a temple, that only the wind rings. They are not tuned to each other, and none of them rings long.
        double Dies(double t, double fast) => Exp(-fast * t); double[] small = [.92, 1.04, .86, 1.12, .98, 1.18];
        book.Takes("eaves_bell", 6, (k, d) => { double[] One(double speed, double fast) => T(181970, .004, 2.6).Speed(speed).High(420).Shape(t => Dies(t, fast)).Fade(.001, .4).Even();
            return Rows(2.4, (One(small[k], 2.6), 1, 0), (One(small[(k + 2) % 6] * 1.06, 4.2), .30, d.Between(.16, .30)), (One(small[k], 5), .22, d.Between(.46, .74)), (T(391113, .92 - .012, .12).Speed(1.7).High(900).Fade(.001, .06).Even(), .10, 0)); }, -21, 4);

        // Incense takes the glow and not a flame: it catches, hisses for the length of a breath, and is quiet.
        book.Takes("incense", 3, (k, d) => Rows(1.9, (T(468076, new[] { .86, 11.2, 1.0 }[k], .75).Speed(.78 + .05 * k).High(700).Low(7000).Swell(.12, .65).Even(), 1, 0), (T(147016, 3.0 + 4 * k, 1.5).Speed(1.1).High(900).Low(6000).Swell(.4, .7).Even(), .25, .2)), -27, 4);

        // An old cloth comes off a mirror as tall as a man, in one pull, and falls down in its folds.
        double[] whips = [5.08, 2.44, 8.34, .06];
        book.Takes("mirror_cloth", 4, (k, d) => Rows(1.5, (T(185044, 1.1 + .06 * k, .62).Speed(1.15).High(180).Low(6500).Swell(.18, .15).Even(), .6, 0), (T(330638, whips[k], .42).Speed(d.Between(.82, .94)).High(90).Low(5200).Swell(.03, .28).Even(), 1, .34), (T(330638, 3.0 + .5 * k, .6).Speed(.8).High(140).Low(2400).Swell(.08, .4).Even(), .35, .70)), -21, 4);
    }
}
