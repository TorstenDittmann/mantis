using static System.Math;
using static Tapes;

/// <summary>The hall of roots under its hill, and the woman on the rainy road.</summary>
static class Hollow
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // Young roots that push up out of the ground: fibre that is bent and does not break, and the earth that gives way to it in crumbs.
        double[] bends = [2.7, 3.2, 12.0, 14.6, 13.2], stems = [16.45, 19.1, 16.9, 18.55, 10.85]; book.Takes("roots_grow", 5, (k, d) => Dsp.New(2.8).Mix(T(574143, bends[k], .7).Speed(.36 + .02 * k).High(110).Low(1700).Swell(.6, .9).Even(), 0, 1).Mix(T(545600, stems[k], .45).Speed(.42).High(120).Low(3200).Fade(.01, .3).Even(), .35 + .1 * k, .45)
            .Mix((k % 2 == 0 ? T(569738, .1 + .2 * k, 1.4) : T(569743, .3 + .5 * k, 1.6)).Speed(.72).High(160).Low(4200).Swell(.25, .9).Even(), .30, .42), -22);
        // A knife goes through something as thick as an arm that is alive: skin, wet flesh, and in the middle wood.
        book.Takes("roots_cut", 3, (k, d) => Dsp.New(2.4).Mix(T(385965, .28, 1.2).Speed(.60 - .04 * k).High(90).Low(2600).Shape(t => .35 + .65 * Exp(-2.2 * t)).Swell(.06, .8).Even(), 0, 1).Mix(T(383110, new[] { 21.9, 24.8, 13.3 }[k], .6).Speed(.55).High(80).Low(1800).Fade(.01, .4).Even(), .12, .4).Mix(T(109359, new[] { 0, .3, .52 }[k], .2).Speed(.45).Low(2400).Fade(.002, .2).Even(), 1.12, .9)
            .Mix(T(485484, 34 + 2 * k, .7).Speed(.6).High(140).Low(1800).Swell(.2, .6).Even(), 1.2, .22), -16);
        // The beat of the hall. It comes out of the ground, one feels it in the soles, and behind it something runs through the wood.
        book.Takes("roots_beat", 3, (k, d) => Dsp.New(1.9).Mix(T(474656, new[] { 1.78, 4.15, 6.5 }[k], .34).Speed(.62).High(28).Low(190).Fade(.02, .25).Even(), 0, 1).Mix(T(485484, 40 + 2 * k, .7).Speed(.40).High(60).Low(240).Swell(.4, .9).Even(), .15, .07), -17);
        // Under the hill. Earth on all sides, and the snow above it: only the lowest of the wind is left, and here and there a crumb.
        book.Bed("bed_roots", 1, d => { var x = T(437099, 2, 12).Low(150).High(35).Even(); var y = Dsp.New(15).Mix(T(87781, 40, 15).Low(220).High(40).Even(), 0, 1); for (int i = 0; i < 6; i++) y.Mix(T(569738, new[] { .15, .36, 1.13, 1.33, 2.0, .8 }[i], .12).Speed(.7).Low(1100).Fade(.004, .08).Even(), .8 + 2.3 * i + d.Between(-.9, .9), d.Between(.04, .10)); return new Stereo(y, (double[])y.Clone()).Weave(2).L; }, -30, 2);

        // Rain on hair that is long, heavy and full: single drops that make no ring, and what runs out of the ends.
        book.Bed("bed_wet_hair", 1, d => { var y = Dsp.New(13).Mix(T(86344, 3, 13).High(180).Low(1500).Even(), 0, .5); for (int i = 0; i < 46; i++) y.Mix(T(391113, new[] { .92, 7.12, 21.74 }[i % 3] - .012, .16).Speed(d.Between(.5, .72)).High(120).Low(1900).Fade(.002, .1).Even(), d.Between(.1, 12.6), d.Between(.12, .4)); return new Stereo(y, (double[])y.Clone()).Weave(2).L; }, -20, 2);
        // A wet body that is pulled over mud, in one long haul and a stop.
        double[] hauls = [6.0, 12.0, 18.0, 23.3, 27.4]; book.Takes("wet_drag", 5, (k, d) => Dsp.New(2.1).Mix(T(578493, hauls[k], 1.3).Speed(.74).High(60).Low(1300).Swell(.35, .6).Even(), 0, 1).Mix(T(485484, 20 + 5.1 * k, 1.1).Speed(.68).High(120).Low(3000).Swell(.3, .5).Even(), .05, .75).Mix(T(438687, new[] { 8.05, 8.95, 20.4, 21.6, 25.2 }[k], .3).Speed(.5).Low(500).Fade(.01, .3).Even(), 1.25, .55), -18);
        // Cloth in one's arms that is only cloth. Then it draws a breath, very small, and lets it go again.
        book.Takes("cloth_breathes", 2, (k, d) => Dsp.New(3.6).Mix(T(493279, .2, .9).Speed(.7).High(150).Low(3200).Swell(.2, .7).Even(), 0, .35).Mix(T(442656, k == 0 ? 7.75 : 4.55, .5).Speed(.92).High(350).Low(6000).Swell(.1, .2).Even(), 1.35, 1).Mix(T(442656, k == 0 ? 9.55 : 9.55, .75).Speed(.9).High(350).Low(5000).Swell(.12, .3).Even(), 2.15, .7), -22);
        // Two wings of seven metres and one stroke of them: feathers that spread, and then the air that is under them.
        double[] beats = [.02, .72, 1.42, 2.20, 3.05, 3.95, 4.62, 9.10]; book.Takes("abbot_wings", 6, (k, d) => Dsp.New(1.9).Mix(T(572216, beats[k] + .13, .55).Speed(.62 + .015 * k).High(34).Low(5200).Fade(.03, .35).Even(), 0, 1), -16);
        // A tongue as long as an arm, on a footprint in the mud.
        double[] licks = [12.85, 13.72, 17.42, 26.95, 27.55]; book.Takes("lick", 5, (k, d) => Dsp.New(1.1).Mix(T(505548, licks[k], .42).Speed(.52 + .02 * k).High(130).Low(4200).Fade(.02, .25).Even(), 0, 1).Mix(T(485484, 50 + 2 * k, .4).Speed(.6).High(150).Low(2600).Swell(.15, .3).Even(), .08, .5), -22);
        // A dipper that goes under and comes up full, and what it holds in a bowl of bronze.
        book.Takes("scoop", 3, (k, d) => Dsp.New(1.3).Mix(T(342932, new[] { 18.85, 21.5, 24.25 }[k], .6).Speed(1.12).High(180).Low(5200).Swell(.06, .4).Even(), 0, 1).Mix(T(609899, 11.9 + .2 * k, .6).High(300).Fade(.02, .3).Even(), .45, .35), -22);
        book.Takes("pour", 3, (k, d) => T(609899, new[] { 4.1, 6.2, 8.3 }[k], 2.1).Speed(.84).High(180).Low(7000).Swell(.12, .7).Even(), -23);
        // Somebody knocks from inside on a gate that is as thick as a hand: slowly, three times, and one hears more of the gate than of the knock.
        (int Id, double At)[] fists = [(336391, .31), (592999, .10), (336391, .74), (592999, .375), (336391, 1.14), (592999, .61), (336391, 1.77)];
        book.Takes("gate_knock", 4, (k, d) => { var y = Dsp.New(3.0); double at = 0; for (int i = 0; i < 3; i++) { var (id, from) = fists[(k * 2 + i) % 7]; y.Mix(T(id, from, .185).Strike().Speed(d.Between(.54, .62)).High(120).Low(1600).Fade(.002, .16).Even(), at, i == 2 ? 1.1 : .9); at += d.Between(.58, .72); } return y; }, -19, 4);
        // A whole street at night in which nothing is awake. The air goes in for a long time, and out for a longer one.
        double In(double t) => .5 - .5 * Cos(6.283185307 * t / 12); double Out(double t) => .5 - .5 * Cos(6.283185307 * (t - 4.5) / 12);
        book.Bed("bed_still_street", 1, d => { var low = T(502180, 20, 39).High(48).Low(420).Even(); var high = T(324493, 22, 39).High(260).Low(1700).Even(); var x = Dsp.New(39).Mix(low.Shape(t => .35 + .65 * In(t)), 0, 1).Mix(high.Shape(t => .08 + .92 * Out(t) * Out(t)), 0, .55); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -31, 3);
    }
}
