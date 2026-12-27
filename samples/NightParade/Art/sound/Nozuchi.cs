using static System.Math;
using static Tapes;

/// <summary>The one that listens. It has no eyes, and whoever meets it reads it with the ears: wet skin, wet hair, and a mouth into which the air goes.</summary>
static class Nozuchi
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    /// <summary>Something wet that is pressed, from the long tape of squeezing.</summary>
    private static double[] Wet(double at, double long_, double speed) => T(485484, at, long_).Speed(speed).High(140).Low(4200).Even();

    public static void Make(Book book)
    {
        // The mouth unfolds: thick wet leather that has been lying on itself. There is no voice in it.
        double[] folds = [4.55, 6.75, 8.75, 11.75]; book.Takes("noz_open", 4, (k, d) => Dsp.New(1.7).Mix(T(559003, folds[k], .72).Speed(.52 + .03 * k).High(90).Low(2600).Swell(.35, .5).Even(), 0, .5).Mix(Wet(31 + 2.1 * k, .8, .62).Swell(.3, .6), .05, 1).Mix(T(433840, .02, .5).Speed(.55).High(200).Low(5000).Fade(.05, .3).Even(), .62, .55), -19);
        // It draws the air in, slowly, through something as wide as a funnel. A little of it flutters, and then it holds still, because it listens.
        double[] ins = [8.25, 2.75, 5.35]; book.Takes("noz_sniff", 4, (k, d) => Dsp.New(2.4).Mix(T(361869, ins[k % 3], .92).Speed(.50 + .04 * k).High(110).Low(3200).Bell(420, 1.3, 7).Swell(1.0, .25).Even(), 0, .9).Mix(T(437099, .4 + .3 * k, .5).Speed(.42).High(60).Low(1200).Swell(.5, .3).Even(), .3, .28).Mix(Wet(50 + k, .25, .8).Swell(.05, .15), 1.75, .20), -21);
        // Short and from very far down, with water in it: then it is already on its way.
        book.Takes("noz_roar", 4, (k, d) => Dsp.New(1.5).Mix(T(519596, k % 2 == 0 ? 4.25 : 8.05, .75).Speed(.58 + .04 * k).High(45).Low(3600).Fade(.03, .4).Even(), 0, 1).Mix(T(257858, k < 2 ? 16.25 : 16.6, .5).Speed(.40).High(50).Low(1800).Fade(.02, .5).Even(), .02, .7).Mix(Wet(34 + k, .7, .6).Fade(.02, .5), .04, .55).Mix(T(519596, 4.5, .4).Speed(.30).Low(260).Fade(.02, .6).Even(), 0, .6).Drive(1.3), -12, 4);
        // The whole body draws tight, like a rope that has been in the water.
        double[] pulls = [2.7, 3.2, 12.0, 14.6]; book.Takes("noz_curl", 4, (k, d) => Dsp.New(1.5).Mix((k < 2 ? T(574143, pulls[k], .6) : T(174638, pulls[k], .8)).Speed(.50).High(80).Low(2200).Swell(.3, .4).Even(), 0, .9).Mix(T(574153, 2 + k, .7).Speed(.6).High(90).Low(1600).Swell(.4, .4).Even(), .1, .6).Mix(Wet(60 + 2 * k, .7, .55).Swell(.3, .5), .1, .6), -18);
        // It rolls: weight that comes round and round on soft ground, and hair that slaps into the mud with every turn.
        double[] rolls = [20.4, 21.6, 40.9, 42.1, 25.2, 46.0]; book.Takes("noz_roll", 6, (k, d) => Dsp.New(1.0).Mix(T(438478, 2.4 + .3 * k, .7).Speed(.85).High(35).Low(420).Swell(.12, .45).Even(), 0, 1).Mix(T(438687, rolls[k], .6).Speed(.60).High(60).Low(900).Swell(.08, .4).Even(), 0, .6).Mix(Wet(20.5 + 1.4 * k, .4, .55).Low(2400).Fade(.01, .35), .10, .6).Mix(T(451980, 3.9, .5).Speed(.55).Low(1500).Fade(.01, .4).Even(), .12, .35), -15);
        // Into the rock. The blow of a wet sack as heavy as an ox, and the stone hums for a moment.
        book.Takes("noz_crash", 2, (k, d) => Dsp.New(2.6).Mix(T(438687, k == 0 ? 8.05 : 8.95, .26).Speed(.55).High(35).Low(2600).Fade(.001, .35).Even(), 0, 1).Mix(T(487080, k == 0 ? 4.75 : 9.25, .3).Speed(.35).Low(700).Fade(.001, .6).Even(), 0, .8).Mix(Wet(70 + k, .6, .6).Fade(.003, .7), .005, .8)
            .Mix(T(375539, .1, 1.1).Speed(.44).High(55).Low(360).Fade(.02, 1.9).Even(), .02, .38).Mix(T(381547, 1.0, 1.4).Speed(.8).High(250).Low(5000).Fade(.1, 1.1).Even(), .30, .20), -10, 4);
        // On its back, with no air. It does not ask for anything.
        double[] moans = [16.2, 16.45, 16.7]; book.Takes("noz_moan", 3, (k, d) => Dsp.New(3.4).Mix(T(257858, moans[k], .75).Speed(.27 + .02 * k).High(45).Low(900).Swell(.5, 1.4).Even(), 0, .9).Mix(T(180148, 1.3, 1.5).Speed(.55).High(80).Low(1500).Swell(.5, 1.2).Even(), .1, .4).Mix(Wet(80 + k, .3, .7).Swell(.1, .2), 2.2, .16), -19);
        // Wet hair over grass that is already lying flat.
        book.Takes("noz_crawl", 6, (k, d) => Dsp.New(1.2).Mix(T(594510, 3.0 + .25 * k, .9).Speed(.72).High(260).Low(5200).Swell(.35, .5).Even(), 0, .8).Mix(T(478380, 9 + 1.3 * k, .8).Speed(.62).High(160).Low(2600).Swell(.3, .5).Even(), 0, .4).Mix(Wet(40 + 1.6 * k, .6, .6).Low(1800).Swell(.25, .4), .1, .35), -22);
        // Asleep round the spring. One would like to say content.
        double[] sleeps = [1.25, 5.9, 11.25]; book.Takes("noz_sleep", 3, (k, d) => Dsp.New(5.2).Mix(T(180148, sleeps[k], 1.7).Speed(.62).High(60).Low(1100).Swell(.7, 1.3).Even(), 0, .8).Mix(T(275388, 1.70, .19).Speed(.13).High(60).Low(700).Swell(.7, .6).Even(), 3.1, .5), -24);
        // The bamboo is whole again. It has filled and tipped, and comes back down on its stone: one clear knock that has the whole garden round it, and then water that runs in anew.
        double[] knocks = [16.45, 22.0, 37.35]; book.Takes("noz_knock", 3, (k, d) =>
        {
            var hit = Slice(T(67046, knocks[k] - .15, .6).High(200).Strike(.5), 0, .24).Speed(.62).Fade(.0008, .3).Even(); var y = Dsp.New(3.4).Mix(hit, 0, 1).Mix(T(487080, 1.57, .2).Speed(1.3).High(500).Low(5000).Fade(.0008, .12).Even(), 0, .3);
            foreach (var (after, gain, dark) in new[] { (.043, .20, 3200.0), (.071, .16, 2600), (.118, .12, 2200), (.19, .09, 1700), (.31, .06, 1300), (.47, .035, 1000) }) y.Mix(((double[])hit.Clone()).Low(dark), .0 + after * (1 + .06 * k), gain);
            return y.Mix(T(478672, 1.2, 2.2).Speed(1.05).High(500).Low(7000).Swell(.6, 1.0).Even(), .8, .08);
        }, -17, 5);
    }
}
