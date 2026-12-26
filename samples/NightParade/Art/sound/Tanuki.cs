using static System.Math;
using static Tapes;

/// <summary>Somebody round, who can be six things and is proud of his belly.</summary>
static class Tanuki
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // A flat hand on a belly that has been filled for the winter: skin first, and then a small drum that gives way under it.
        int[] skins = [482580, 482595, 482580, 482595, 482580];
        book.Takes("tanuki_pon", 5, (k, d) => Dsp.New(.9)
            .Mix(T(skins[k]).Speed(d.Between(.74, .80)).High(60).Low(3200).Fade(.002, .14).Even(), 0, 1)
            .Mix(T(skins[(k + 1) % 5]).Speed(d.Between(.36, .40)).High(45).Low(700).Fade(.004, .4).Even(), .004, .6)
            .Mix(T(462019, 2.05, .16).Speed(d.Between(.75, .9)).High(200).Low(4200).Fade(.002, .1).Even(), 0, .38), -17);
        // What he was goes up in smoke, and a few leaves come down.
        double[] puffs = [.20, 3.06, 5.76];
        book.Takes("tanuki_puff", 3, (k, d) => Dsp.New(1.3)
            .Mix(T(440269, puffs[k], .55).Speed(d.Between(.62, .72)).High(110).Low(5200).Fade(.006, .3).Even(), 0, 1)
            .Mix(T(208111, .18, .7).Speed(d.Between(.8, .95)).High(60).Fade(.004, .3).Even(), 0, .7)
            .Mix(T(332602, .28, 1).Speed(d.Between(.8, .95)).High(1500).Fade(.05, .6).Even(), .05, .18), -19);
        // He yelps as a raccoon yelps, only smaller: the recording is a raccoon in a garden at night.
        double[] yelps = [.72, 1.52, 15.42, 35.52, 43.08, 48.26];
        book.Takes("tanuki_yip", 6, (k, d) => T(616622, yelps[k], .36).Speed(d.Between(1.18, 1.32)).High(380).Low(9000).Fade(.01, .12).Even(), -20);
    }
}
