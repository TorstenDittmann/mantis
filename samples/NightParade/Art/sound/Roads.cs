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
        // A wheel with an iron rim that burns, on the hard road over the pass. One loop is eight turns, and in every turn the rim has the same bad place: that is how one hears how fast it comes. The fire is torn round with it.
        book.Bed("bed_firewheel", 1, d =>
        {
            const double Turn = .608; const int Turns = 8; double all = Turn * Turns; var y = Dsp.New(all + 1.2);
            y.Mix(T(480026, .8, 6.4).Speed(.98).High(60).Low(5200).Even(), 0, .8).Mix(T(437092, 7.5, 5.2).Speed(.74).High(45).Low(700).Even(), 0, .75);
            // The bad place, and a smaller one across from it.
            var knock = Hits(554732, 16, 1, 50, .5, .45); double[] iron = Slice(T(609757, 5.0, 2).High(300).Strike(.5), 0, .3);
            for (int i = 0; i < Turns + 1; i++) { y.Mix(((double[])knock[4].Clone()).Speed(.42).Low(1400).Even(), i * Turn, 1.5 * d.Between(.92, 1.05)).Mix(((double[])iron.Clone()).Speed(.62).Low(3400).Fade(.001, .2).Even(), i * Turn, .30).Mix(((double[])knock[9].Clone()).Speed(.55).Low(1200).Even(), (i + .54) * Turn, .5); }
            var fire = Dsp.New(all + 1.2).Mix(T(513280, 60, 6.6).High(180).Low(7000).Even(), 0, .8).Mix(T(234548, 2, 8).Speed(1.25).High(90).Low(2200).Even(), 0, .9);
            for (int i = 0; i < fire.Length; i++) { double at = i / (double)Dsp.Rate / Turn; y[Min(i, y.Length - 1)] += fire[i] * (.42 + .58 * Pow(.5 + .5 * Cos(2 * PI * (at - .2)), 2)); }
            return new Stereo(y, (double[])y.Clone()).Loop(all).L;
        }, -17, 4);
        // Rain in which nobody hears anybody. It stands so thick that single drops are gone.
        book.Bed("bed_downpour", 1, d => { var y = Dsp.New(11).Mix(T(486265, 14.5, 11).High(90).Low(7500).Even(), 0, 1).Mix(T(486265, 2, 11).Speed(.82).High(60).Low(3000).Even(), 0, .7); return new Stereo(y, (double[])y.Clone()).Weave(2).L; }, -23, 2);
        // The foot of a spear on the ground. He does it as he was taught, so it is the same every time: wood, the earth under it, and the iron shoe.
        book.Takes("spear_foot", 3, (k, d) => { var knock = Hits(554732, 16, 1, 50, .5, .45); return Dsp.New(.9).Mix(((double[])knock[6].Clone()).Speed(.50 + .006 * k).High(60).Low(2600).Even(), 0, 1).Mix(T(438478, 2.4, .5).Speed(.8).High(40).Low(260).Shape(t => Exp(-16 * t)).Fade(.004, .1).Even(), 0, .8).Mix(Slice(T(609757, 5.0, 2).High(900).Strike(.5), 0, .25).Speed(.9).Low(5000).Fade(.001, .22).Even(), .002, .10); }, -16);
        // A fan of wood and paper, as tall as two men, that is turned on its pole: the pole groans in its socket, the leaf pushes the air away, and then it stands.
        double[] sweeps = [.15, .60, 4.35, 5.15]; book.Takes("tall_fan", 4, (k, d) => Dsp.New(2.6).Mix(T(94355, 3.75 + .32 * k, .75).Speed(.46 + .02 * k).High(90).Low(1900).Swell(.35, .5).Even(), 0, .5).Mix(T(386796, sweeps[k], 1.0).Speed(.62).High(70).Low(1500).Swell(.55, .8).Even(), .15, 1).Mix(Hits(554732, 16, 1, 50, .5, .45)[3 + k].Speed(.40).High(50).Low(1500).Even(), 1.62 + .04 * k, .55), -19);
    }
}
