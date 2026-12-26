using static System.Math;
using static Tapes;

/// <summary>People on the road: a runner with a bell at his belt, and two sacks of salt on one back.</summary>
static class Roads
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // A small bell on a cord. It never rings out, because it knocks against the hip, and with every second step it is a little different.
        double[] rings = [2.76, 4.48, 5.00, 9.84, 10.20, 14.32]; book.Takes("runner_bell", 6, (k, d) =>
        {
            var hit = T(185713, rings[k] - .02, .42).High(700).Low(9000).Strike(.35); return Dsp.New(.8).Mix(Slice(hit, 0, .38).Speed(d.Between(.53, .56)).Fade(.001, .26).Even(), 0, 1).Mix(Slice(hit, 0, .3).Speed(d.Between(.58, .61)).Fade(.001, .2).Even(), d.Between(.075, .10), .42);
        }, -20);
        // Short, through the mouth, two steps in and two steps out. He has done it for twenty years.
        book.Bed("runner_breath", 1, d => { var x = T(609482, 1.42, 10.0).High(160).Low(5200).Speed(.93); return new Stereo(x, (double[])x.Clone()).Weave(.06).L; }, -21, 3);
        // Leather that has a weight on it and gives a little with every step.
        double[] pulls = [6.35, 9.45, 12.25, 15.0, 18.55, 22.1]; book.Takes("salt_straps", 6, (k, d) => T(174638, pulls[k], .52).Speed(d.Between(.66, .76)).High(150).Low(4200).Swell(.12, .3).Even(), -22);
    }
}
