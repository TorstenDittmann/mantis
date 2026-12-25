using static System.Math;
using static Tapes;

/// <summary>
/// What lives there. Every foe says four things before it can hurt anybody: it has heard you, it comes, it is about to strike, it has lost you. They
/// differ in shape and not only in tone, so that they are clear on a small speaker: a question that rises, a pulse that hurries, a breath that is drawn in
/// and stops, and two notes that fall and let go.
/// </summary>
static class Beasts
{
    private static double[] T(int id, double from, double length) => Tapes.Mono(id, from, length);
    private static double[] Swell(this double[] x, double up, double down) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Dsp.Ease(t / up) * Dsp.Ease((end - t) / down)); }

    public static void Make(Book book) { Elder(book); Shed(book); Dogs(book); Shoggoth(book); Others(book); }

    // ---- The Old Ones: reeds and glass, five at a time, over soft feet and leather

    public static double[] Reeds(Dice d, double seconds, Func<double, double> note, double breath = .35, double jar = .6, double apart = .3, int mouths = 4)
    {
        var y = Dsp.New(seconds);
        for (int k = 0; k < mouths; k++) { var tone = k % 2 == 0 ? Pipes.Bamboo : Pipes.Bamboo2; double off = k == 0 ? 0 : d.Between(-apart, apart), late = k == 0 ? 0 : d.Between(0, .035); y.Mix(Pipes.Play(tone.Read().High(170), tone.Note, seconds, t => note(t) + off, d.Unit()).Even(), late, k == 0 ? 1 : .55); }
        if (jar > 0) y.Mix(Pipes.Play(Pipes.Jar.Read(), Pipes.Jar.Note, seconds, t => note(t) - 12, d.Unit()).Even(), 0, jar);
        return y.Mix(T(500763, 1.4 + d.Unit(), seconds).High(800).Even(), 0, breath);
    }
    private static void Elder(Book book)
    {
        const double N = Pipes.Home; static double Up(double t, double a, double b) => Dsp.Ease((t - a) / (b - a));
        // It has heard you: one voice that rises and does not come down.
        book.Takes("elder_hears", 5, (k, d) => { double top = d.Between(6.6, 7.6), long_ = d.Between(.7, .9); return Reeds(d, long_, t => N + 4.8 + top * Up(t, .22, long_ - .1), .4, .3, .12, 2).Swell(.05, .12); }, -20);
        // A child's top of green stone with holes in its wings: a small ocarina of clay that speaks through four holes, one after the other, and each time a hole comes round it breathes.
        book.Takes("top_spins", 3, (k, d) =>
        {
            const double Whole = 9, Falls = 6; double[] word = [0, 7.2, 4.8, 0]; double off = d.Between(.2, .4); var clay = T(527520, .70, .36);
            static double Way(double t) => t < Falls ? 13 * t - .35 * t * t : 13 * Falls - .35 * Falls * Falls + 8.8 * (t - Falls) - 1.05 * (t - Falls) * (t - Falls);
            double Down(double t) => t < Falls ? .06 * t : .36 + 1.15 * (t - Falls) * (t - Falls); double Leans(double t) => t < Falls - .4 ? 0 : Dsp.Ease((t - Falls + .4) / 1.6);
            double Note(double t) { double u = t / .75; int n = (int)u % 4, b = (n + 3) % 4; return 81 + off + (t < .2 ? -2.5 * (1 - t / .2) : 0) + word[b] + (word[n] - word[b]) * Dsp.Ease((u - (int)u) / .14) - Down(t) + .8 * Leans(t) * Sin(Tau * 1.9 * t); }
            var hum = Pipes.Play(clay, 76.4, Whole, Note, d.Unit()).High(300).Even().Shape(t => (.62 + (.30 + .2 * Leans(t)) * Sin(Tau * Way(t))) * Dsp.Ease(t / .35) * (1 - .75 * Dsp.Ease((t - Falls) / 2.6)) * Dsp.Ease((8.75 - t) / .5));
            var low = Pipes.Play(clay, 76.4, Whole, t => Note(t) - 12 + .1, d.Unit()).High(200).Even().Shape(t => (.7 + .3 * Sin(Tau * Way(t) + 1.7)) * Dsp.Ease(t / .8) * (1 - .8 * Dsp.Ease((t - Falls) / 2.4)) * Dsp.Ease((8.6 - t) / .5));
            var stone = T(403637, 3.4 + 9.5 * k, Whole).High(350).Low(5200).Even().Shape(t => (.35 + .65 * Leans(t)) * (.55 + .45 * Sin(Tau * Way(t) * (1 + .0 * t))) * Dsp.Ease(t / .1) * Dsp.Ease((8.85 - t) / .12));
            return Rows(Whole + .1, (hum, 1, 0), (low, .35, 0), (stone, .30, 0)).Low(7000);
        }, -22, 4);
        // It comes: a chain of short notes that hurries.
        book.Takes("elder_comes", 6, (k, d) =>
        {
            var y = Dsp.New(1.7); double at = 0, gap = .24; double[] scale = [0, 2.4, 0, 4.8, 2.4, 7.2, 4.8, 9.6]; for (int i = 0; i < 8; i++) { double n = N + scale[(i + k) % 8]; y.Mix(Reeds(d, gap * .85, _ => n, .5, .5, .25, 3).Swell(.012, .05), at, .6 + .06 * i); at += gap; gap *= .87; }
            return y;
        }, -17);
        // It is about to strike: all five draw in, higher and higher, and then nothing.
        book.Takes("elder_draws", 5, (k, d) => { double s = d.Between(.62, .7); var x = Reeds(d, s, t => N + 2.4 + 14 * Pow(t / s, 2.2), .9, .2, .8, 5); return x.Shape(t => Pow(t / s, 1.5) * (t > s - .03 ? (s - t) / .03 : 1)); }, -15);
        // It has lost you: two notes that fall, slowly, further apart each time.
        book.Takes("elder_lost", 4, (k, d) => { double b = d.Between(.75, .95); return Rows(2.4, (Reeds(d, b, _ => N + 4.8, .3, .5, .1, 2).Swell(.08, .3), 1, 0), (Reeds(d, 1.35, t => N - .8 * Up(t, .5, 1.3), .4, .6, .12, 2).Swell(.1, .7), .8, b + .05)); }, -20);
        book.Takes("elder_hurt", 6, (k, d) => { double s = d.Between(.42, .65), a = d.Between(9, 14); return Reeds(d, s, t => N + a - 5 * t / s + 1.2 * Sin(Tau * 23 * t), 1.1, .5, 1.6, 5).Swell(.006, .22).Drive(1.6); }, -13);
        // Its breath leaves through all its openings at once, and the glass goes last.
        book.Takes("elder_dies", 3, (k, d) =>
        {
            double s = 3.4; var y = Reeds(d, s, t => N + 11 - 19 * Pow(t / s, .7) + (.4 + t) * Sin(Tau * (6 - 1.2 * t) * t), .9, .8, 1.3, 5); return y.Shape(t => Dsp.Ease(t / .01) * Pow(1 - t / s, 1.1)).Drive(1.3).Mix(T(501012, 0, 2).Speed(.55), 1.2, .35);
        }, -14);
        // Talking to its kin: gentle, never twice the same, and never the four notes.
        book.Takes("elder_talks", 8, (k, d) =>
        {
            var y = Dsp.New(2.6); double at = 0; double[] scale = [-2.4, 0, 2.4, 4.8, 7.2, 9.6]; double note = N + scale[d.Pick(6)]; int count = 3 + d.Pick(4);
            for (int i = 0; i < count && at < 2; i++) { double next = N + scale[d.Pick(6)], s = d.Between(.13, .5), from = note; y.Mix(Reeds(d, s, t => from + (next - from) * Up(t, s * .3, s * .7), .3, .45, .1, 3).Swell(.03, .06), at, d.Between(.6, 1)); at += s * d.Between(.85, 1.3); note = next; }
            return y;
        }, -19);
        // The same voices over a piece of work: low, short, unhurried. One says a thing, and there is no feeling in it that a man would know.
        book.Takes("elder_works", 9, (k, d) =>
        {
            var y = Dsp.New(2.4); double[] scale = [0, 2.4, 4.8, -2.4]; double at = .02, note = N - 12 + scale[k % 4]; int count = 2 + k % 3;
            for (int i = 0; i < count; i++) { double next = N - 12 + scale[d.Pick(4)], s = d.Between(.28, .52), from = note; y.Mix(Reeds(d, s, t => from + (next - from) * Up(t, s * .5, s * .9), .28, .7, .06, 2).Low(2400).Swell(.06, .12), at, i == 0 ? 1 : .8); at += s + d.Between(.04, .16); note = next; }
            return y;
        }, -24);
        // Leather wings that have not been opened for a long time, and arms that are whips.
        book.Takes("elder_wings", 6, (k, d) => Rows(.9, (T(498180, 24 + 3 * k, .8).Shape(t => Pow(Sin(PI * t / .8), 2)).Speed(d.Between(.8, 1)).Even(), 1, 0), (T(244979, .05, .4).Speed(d.Between(.45, .6)).Even(), .8, .08), (T(501012, .3 + .2 * k, .5).Speed(.7).Even(), .3, .1)), -17);
        book.Takes("elder_lash", 6, (k, d) => Rows(.6, (T(422512, 0, .3).Speed(d.Between(.65, .9)).Even(), 1, 0), (T(485274, 0, .3).Speed(d.Between(.6, .8)).Even(), .8, .07), (T(501012, 1.1, .3).Even(), .25, .1)), -15);
        book.Takes("elder_step", 8, (k, d) => Rows(.4, (Tapes.Hits(487080, 6, 0, 12.4)[k % 6].Low(700).Speed(d.Between(.8, 1)).Even(), 1, 0), (T(501012, .15 * k, .25).Even(), .22, .02), (T(589425, 0, .2).Speed(d.Between(.6, .8)).Low(1800).Even(), .25, .01)), -23);
    }

    // ---- What a shoggoth sheds: too small for the voice it has

    internal static double[] Wet(Dice d, double seconds, double speed) { var y = Dsp.New(seconds); double at = 0; int[] id = [589538, 589425, 589661, 433840]; double[] len = [.45, .2, .45, .7]; while (at < seconds) { int k = d.Pick(4); var x = T(id[k], 0, len[k]).Speed(speed * d.Between(.8, 1.25)).Even(); y.Mix(x, at, d.Between(.4, 1)); at += d.Between(.05, .22); } return y; }
    /// <summary>A man's voice in a throat of slime.</summary>
    private static double[] Stolen(Dice d, int id, double from, double length, double speed, double seconds) { var x = Pipes.Play(T(id, from, length).High(120), 0, seconds, t => 12 * Log2(speed) + 1.5 * Sin(Tau * 7 * t) - 3 * t); var w = Dsp.Drift(seconds, 26, d); return x.Even().Shape(t => .6 + .8 * Abs(w[Min(w.Length - 1, (int)(t * Dsp.Rate))])).Bell(700, 1.5, 6).Bell(1900, 2, 5); }
    private static void Shed(Book book)
    {
        book.Takes("shed_hears", 4, (k, d) => Rows(.7, (Stolen(d, 542008, .12, .7, 1.25 + .1 * k, .6).Swell(.12, .1), 1, 0), (Wet(d, .5, 1.2), .4, .05)), -20);
        book.Takes("shed_comes", 6, (k, d) => { var y = Dsp.New(1.3); double at = 0, gap = .2; for (int i = 0; i < 8; i++) { y.Mix(Wet(d, .14, 1.1), at, .6 + .05 * i); at += gap; gap *= .9; } return y.Mix(Stolen(d, 464678, .06, .28, 1.4, 1.1).Swell(.2, .2), .1, .3); }, -18);
        book.Takes("shed_draws", 4, (k, d) => { double s = .55; return Rows(s, (Wet(d, s, 1.6).Shape(t => Pow(t / s, 2)), .8, 0), (Stolen(d, 346310, 6 + 2 * k, .9, 1.1, s).Shape(t => Pow(t / s, 1.6)), 1, 0)).Fade(.01, .02); }, -16);
        book.Takes("shed_strikes", 5, (k, d) => Rows(.7, (Stolen(d, 542008, .2, .6, 1.5 + .12 * k, .45).Swell(.01, .2), 1, 0), (T(217328, .1, .5).Speed(1.3).Even(), .8, .06)), -14);
        book.Takes("shed_hurt", 5, (k, d) => Rows(.6, (T(217328, .1, .6).Speed(d.Between(1.1, 1.5)).Even(), 1, 0), (Stolen(d, 542008, .2, .6, 1.9, .4).Swell(.01, .2), .7, .03), (Wet(d, .4, 1), .4, .05)), -14);
        book.Takes("shed_dies", 3, (k, d) => Rows(2.2, (T(217328, .1, 1).Speed(.8).Even(), 1, 0), (Stolen(d, 542008, .15, .65, .9, 1.4).Swell(.02, 1), .7, .05), (Wet(d, 1.7, .7).Shape(t => 1 - t / 1.7), .6, .2), (T(456806, 3 + k, 1.8).Swell(.3, 1).Even(), .4, .4)), -15);
        book.Takes("shed_lost", 3, (k, d) => Rows(1.4, (Stolen(d, 542008, .15, .65, .72, 1.1).Swell(.2, .6), 1, 0), (Wet(d, .5, .8), .3, .7)), -21);
        book.Bed("shed_crawls", 2, d => Pipes.Mono(new Stereo(6.5).Add(Wet(d, 6.4, .95), 0, .8).Add(T(540301, 4, 6.5).Even(-3), 0, .8).Weave(.5)), -24, 3);
    }

    private static void Dogs(Book book)
    {
        book.Takes("dog_barks", 8, (k, d) => { var hits = Tapes.Hits(220902, 14, 0, 37, .25, .4); return hits[(k * 5 + 1) % hits.Length].High(110).Speed(d.Between(.84, .98)); }, -13);
        book.Takes("dog_growls", 5, (k, d) => T(404920, new[] { 5.6, 10.6, 20.2, 25.5, 41.0 }[k], 2.4).High(60).Swell(.15, .5), -17);
        book.Takes("dog_draws", 4, (k, d) => T(404920, new[] { 21.2, 26.2, 33.0, 62.8 }[k], .7).Speed(d.Between(1.1, 1.25)).Shape(t => .3 + t / .6).Fade(.03, .03), -15);
        book.Takes("dog_hurt", 4, (k, d) => { var h = Tapes.Hits(450183, 10, 20, 46, .3, .5); return h[(k * 3) % h.Length].High(200).Speed(d.Between(1.2, 1.4)); }, -15);
        book.Takes("dog_whines", 4, (k, d) => { var h = Tapes.Hits(450183, 8, 5, 18, .5, 1.1); return h[k * 2 % h.Length].High(300).Low(3500).Speed(d.Between(1.05, 1.2)).Swell(.04, .2); }, -23);
        // A whole team that howls, and one that has understood.
        book.Takes("dogs_howl", 3, (k, d) => T(450181, 1 + 5.5 * k, 8).High(180).Low(5000).Swell(1.2, 2.5), -19);
        book.Wide("dogs", d => Tapes.Wide(128240, 26, 34).Each(x => x.High(160)).Calm(.12, 3).Weave(3), -24, 3);
        book.Takes("dogs_fear", 3, (k, d) => T(450183, new[] { 21.0, 41.0, 52.0 }[k], 6).High(150).Swell(.2, 1.2), -15);
    }

    // ---- The shoggoth: a train in a tunnel, mud that boils, and more throats than anything needs

    private static void Shoggoth(Book book)
    {
        static double[] Slow(int id, double from, double length, double speed) => T(id, from, length).Speed(speed).Even(0, .3);
        // It rolls: the weight, the wet, and stone that gives way. Three beds, so that nearness can turn up the wet before the weight arrives.
        book.Bed("it_weight", 1, d => { var y = Dsp.New(17); y.Mix(Slow(513236, 0, 2.7, .33), 0, 1).Mix(Slow(513236, .2, 2.5, .29), 6.6, 1).Mix(Slow(513236, .1, 2.6, .36), 12.6, .9).Mix(T(455551, .3, 4.2).Speed(.25).Low(190).Even(0, .3), 0, .9).Mix(Slow(437851, 6, 8.5, .5).Low(160), 0, .8); return Loop(y, 15.5); }, -17, 4);
        book.Bed("it_wet", 1, d => { var y = Dsp.New(16); for (int k = 0; k < 3; k++) y.Mix(T(new[] { 456806, 352904, 540301 }[k], .3, 12).Speed(new[] { .72, .62, .6 }[k]).Even(0, 1), 0, new[] { .8, .7, .9 }[k]); return Loop(y.Mix(Wet(d, 15.5, .55), 0, .5), 14.5); }, -20, 4);
        // The voices inside it, that say nothing.
        book.Bed("it_throats", 1, d =>
        {
            var y = Dsp.New(20); for (int k = 0; k < 16; k++) { double note = Pipes.Home + new[] { -24, -12, -7.2, -4.8, 0, 2.4, 7.2 }[d.Pick(7)], s = d.Between(1.4, 3.6), to = d.Between(-3, 3); bool horn = d.Unit() < .4; var tape = horn ? T(507467, 1.8, 3) : d.Unit() < .5 ? Pipes.Jar.Read() : Pipes.Bamboo.Read(); double own = horn ? 64.5 : tape.Length > 5 * Dsp.Rate ? 42.4 : 59.9; y.Mix(Pipes.Play(tape, own, s, t => note + to * t / s + .5 * Sin(Tau * 5 * t), d.Unit()).Even().Swell(s * .4, s * .5), k * 1.05 + d.Between(0, .8), d.Between(.3, 1)); }
            return Loop(y, 18);
        }, -21, 4);
        // Its arms pull it along. One takes hold: a heavy wet cloth on wood, slowed until it weighs as much as a man, the push of it, and fingers that close. Short, because the
        // next one comes before it has rung out: this is the drum of the chase. What crumbles under it falls afterwards.
        var slaps = Hits(98155, 10, .3, 18.6, .5, .5); int[] squeeze = [589661, 589664, 589777, 589805], crumbs = [569738, 569739, 569740, 569741, 569742, 569743, 569744];
        book.Takes("it_grip", 10, (k, d) =>
        {
            double s = d.Between(.5, .62); var push = Dsp.New(.34); double low = d.Between(47, 56); for (int i = 0; i < push.Length; i++) { double t = (double)i / Dsp.Rate; push[i] = Sin(Tau * (low * t + 2.4 * (1 - Exp(-t * 26)))) * Exp(-t * 11) * Min(1, t * 700); }
            return Rows(.72, (slaps[k].Speed(s).Even(), 1, 0), (T(532139, 0, .5).Speed(d.Between(.42, .55)).Low(1400).Even(), .55, .004), (push.Even(), .62, 0), (T(569503, 0, .4).Speed(d.Between(.5, .62)).Low(900).Even(), .35, .002), (T(squeeze[k % 4], 0, .5).Speed(d.Between(.5, .7)).Even(), .42, .07)).Shape(t => .3 * Exp(-Max(0, t - .22) * 7) + .9 * Exp(-t * 15)).Drive(1.2).Fade(.001, .08);
        }, -11, 5);
        // The same arm when it is still far down the tunnel: the rock hands on the blow and keeps the rest.
        book.Takes("it_thud", 6, (k, d) => Rows(.9, (slaps[k].Speed(d.Between(.36, .44)).Low(420).Even(), 1, 0), (T(569502, 0, .7).Speed(d.Between(.38, .46)).Low(260).Even(), .8, .004)).Shape(t => .25 * Exp(-t * 4) + .9 * Exp(-t * 14)).Fade(.002, .1), -14, 4);
        book.Takes("it_crumbs", 7, (k, d) => Rows(1.5, (T(crumbs[k], d.Between(0, .5), 1.4).Speed(d.Between(.72, .95)).Even(), 1, 0), (T(crumbs[(k + 3) % 7], .2, .9).Speed(.55).Even(), .5, .1)).Shape(t => Dsp.Ease(t / .03) * Exp(-t * 1.6)).Fade(.004, .3), -21);
        // An arm that barred the way lets go: fingers off the rock, one after the other, and the wet length of it that is drawn back. And one that missed: only its air, and what it lost in passing.
        book.Takes("it_lets_go", 4, (k, d) => { var y = Dsp.New(1.7); double at = 0; for (int i = 0; i < 4; i++) { y.Mix(T(squeeze[(k + i) % 4], .02, .2).Speed(d.Between(.8, 1.2)).Even(), at, 1 - .15 * i); at += d.Between(.05, .12); } return y.Mix(T(squeeze[(k + 2) % 4], 0, .7).Speed(.48).Even().Shape(t => Dsp.Ease(t / .25) * Exp(-t * 1.4)), .3, .8).Mix(T(422512, 0, .35).Speed(.34).Even().Shape(t => Dsp.Ease(t / .3)), .25, .5).Mix(T(crumbs[k], .2, 1.1).Speed(.8).Even(), .1, .35); }, -16);
        book.Takes("it_misses", 5, (k, d) => Rows(1.2, (T(422512, 0, .35).Speed(d.Between(.5, .62)).Even(), 1, 0), (T(485274, 0, .3).Speed(.5).Low(900).Even(), .8, .1), (T(squeeze[k % 4], .1, .4).Speed(1.2).High(500).Even(), .35, .34), (T(squeeze[(k + 1) % 4], .1, .2).Speed(1.6).High(700).Even(), .25, .62)), -13);
        // The tunnel ahead of whoever runs from it says it once more, too late and too low.
        var pipe = new Hall(2.6, 1.1, 900, 1.35, .05);
        book.Takes("it_answers", 5, (k, d) => Pipes.Mono(pipe.Around(new Stereo(.8).Add(Rows(.7, (slaps[k + 4].Speed(.33).Low(700).Even(), 1, 0), (T(569502, 0, .6).Speed(.45).Low(400).Even(), .7, .01)), 0), 1.2, 2.2)).Low(800), -20);
        // A charge of dynamite in the crack of an arch: short, because what follows is a second of nothing.
        book.Takes("charge", 3, (k, d) => Rows(1.1, (T(162363, 0, .5).Even(), 1, 0), (T(258195, 0, .7).Speed(.9).Even(), .9, 0), (T(156500, 0, .8).Even(), .8, .003)).Shape(t => Exp(-Max(0, t - .12) * 9)).Drive(1.15), -8, 5);
        // Then all of it comes down, and dust after it for a long time.
        book.Takes("roof_falls", 3, (k, d) => Rows(7.5, (T(258195, 0, 2.6).Speed(.55).Even(), 1, 0), (T(569502, 0, 1).Speed(.42).Even(), 1, .0), (T(569503, 0, 1).Speed(.38).Even(), .95, .28 + .05 * k), (T(569507, 0, 1).Speed(.45).Even(), .85, .7), (T(620195, 0, 3.8).Speed(.7).Swell(.02, 2.6).Even(), .9, .05), (T(513236, 0, 2.8).Speed(.45).Swell(.05, 3).Even(), .8, .4), (T(569743, 0, 4.2).Speed(.8).Swell(.6, 2).Even(), .30, 1.7), (T(569744, 0, 2.4).Speed(.7).Swell(.3, 1.4).Even(), .25, 3.9)).Drive(1.1), -8, 5);
        // A man falls who was running: the ground takes all his breath at once, and the torch rolls on alone.
        book.Takes("winded", 3, (k, d) => Rows(1.6, (T(474647, new[] { 16.55, 14.2, 24.4 }[k], .45).Speed(1.12).High(140).Swell(.01, .25).Even(), 1, .05), (T(582433, new[] { 14.35, 18.1, 15.9 }[k], .8).High(200).Swell(.2, .3).Even(), .35, .7)), -17);
        book.Takes("torch_rolls", 2, (k, d) => Rows(5, (T(423750, 2.0, .5).High(90).Even(), .7, 0), (T(423750, 2.42, 4.4).High(140).Speed(k == 0 ? 1 : .92).Swell(.05, .5).Even(), 1, .4)), -20);
        // Its breath in the neck of a man: hot, wet, in and out, and close.
        book.Takes("it_pants", 6, (k, d) => { double p = d.Between(.6, .72), at = new[] { 14.2, 16.55, 19.3, 24.4, 14.2, 19.3 }[k]; return Rows(2.1, (T(474647, at, 1.05).Speed(p).Low(3800).Even(0, .3), 1, 0), (T(437937, 4 + k % 4, 1).Speed(.42).Low(700).Swell(.2, .5).Even(), .55, .25), (T(456806, 1 + 1.7 * k, 1.6).Speed(.8).Swell(.3, .7).Even(0, .4), .4, .15), (T(455551, .4 + .5 * k, .8).Speed(.4).Low(500).Even(0, .3), .5, .1)).Fade(.03, .3); }, -16);
        book.Takes("it_eye", 8, (k, d) => Rows(.6, (T(589425, 0, .25).Speed(d.Between(.5, .8)).Even(), 1, 0), (T(589538, .02, .4).Speed(d.Between(.6, .9)).Even(), .7, .04), (T(367720, .15, .3).Speed(d.Between(.7, 1)).Even(), .3, .02)), -20);
        book.Takes("it_lash", 5, (k, d) => Rows(1, (T(422512, 0, .35).Speed(d.Between(.4, .5)).Even(), 1, 0), (T(217328, .08, .7).Speed(d.Between(.55, .7)).Even(), .9, .28), (Wet(d, .5, .6), .4, .3)), -13);
        book.Takes("it_draws", 4, (k, d) => { double s = .9; return Rows(s, (T(455551, .4 + k, 1.4).Speed(1.5).Even(), .5, 0), (Pipes.Play(T(507467, 1.8, 3), 64.5, s, t => Pipes.Home - 12 + 15 * Pow(t / s, 2)).Even(), .8, 0), (Wet(d, s, .7), .5, 0)).Shape(t => Pow(t / s, 1.8)).Fade(.01, .03); }, -14);
        book.Takes("it_roars", 5, (k, d) => { var y = Rows(3.6, (T(571386, .1, 4).Speed(.9 + .06 * k).Even(), .8, 0), (Pipes.Play(T(507467, 1.5, 3.6), 64.5, 3, t => Pipes.Home - 10 + 6 * Sin(1.1 * t + k)).Even().Swell(.1, 1), .9, .05), (T(69570, new[] { 14.1, 16.4, 18.6, 20.7, 23.0 }[k], 2).Speed(.62).Even(), .8, .02), (Pipes.Play(Pipes.Bamboo.Read(), 59.9, 2.8, t => Pipes.Home + 12 + 3 * Sin(7 * t) - 3 * t).Even().Swell(.2, .9), .4, .1)); return y.Drive(1.5); }, -10, 5);
        book.Takes("it_hurt", 5, (k, d) => Rows(1.5, (T(217328, .08, 1).Speed(d.Between(.5, .65)).Even(), 1, 0), (Pipes.Play(T(507467, 2, 2.8), 64.5, 1.1, t => Pipes.Home + 5 - 9 * t + 2 * Sin(60 * t)).Even().Swell(.02, .5), .7, .04), (Wet(d, .8, .6), .6, .1)).Drive(1.3), -12, 5);
        // The beam finds an eye: it tears open, and the breath catches in a thin pipe that jumps upward. Then the lid falls, and what was seen through it is gone.
        book.Takes("it_flinches", 5, (k, d) => Rows(.85, (T(589425, 0, .25).Speed(d.Between(.75, .95)).Even(), 1, 0), (T(589538, .02, .4).Speed(d.Between(.9, 1.15)).Even(), .8, .03), (Pipes.Play(T(507467, 2, 2.8), 64.5, .42, t => Pipes.Home + 9 + 26 * Min(t, .16) + 1.6 * Sin(70 * t + k)).Even().Swell(.012, .3), .75, .05), (T(455551, .4 + .5 * k, .5).Speed(1.25).Even(0, .3), .35, .3)).Drive(1.15), -13, 5);
        book.Takes("it_shuts", 5, (k, d) => Rows(2.4, (slaps[k].Speed(d.Between(.3, .36)).Low(600).Even(), 1, 0), (T(569502, 0, .8).Speed(d.Between(.36, .42)).Low(240).Even(), .9, .01), (T(589538, .02, .4).Speed(.45).Even(), .7, .05), (Wet(d, .7, .45).Shape(t => 1 - t / .7), .5, .1), (Pipes.Play(T(507467, 1.8, 3), 64.5, 1.9, t => Pipes.Home - 5 - 11 * Pow(t / 1.9, .7)).Even().Swell(.05, 1.5), .42, .16)), -14.5, 4);
        book.Takes("it_bursts", 4, (k, d) => Rows(2.2, (T(217328, .08, 1.5).Speed(.45).Even(), 1, 0), (T(587269, .2, 2.4).Speed(d.Between(.7, .9)).Even(), .9, .02), (T(258195, 0, 1).Speed(.7).Low(300).Even(), .7, 0), (Wet(d, 1.6, .55).Shape(t => 1 - t / 1.6), .7, .3)), -11, 5);
        book.Takes("it_whimpers", 5, (k, d) => Stolen(d, 542008, .15, .65, .8 + .1 * k, 1.5).Swell(.15, .7).Low(3000), -21);
        // One breath of something as wide as the tunnel.
        // Something goes past in the hall, very heavy and soft: a weight that slides over stone. No voice and no notes. One is not sure of it.
        // It gets up in the mist: weight and no voice, the way ice moves under a ship. It grows for a second, stands for three, and sinks.
        book.Takes("it_looms", 4, (k, d) => { const double s = 5.6; var y = Rows(s, (T(513236, 0, 2.7).Speed(.34 + .03 * k).Low(260).Swell(1.3, 2.6).Even(), 1, 0), (T(49301, 20 + 3 * k, 5).Speed(.8).Low(170).Swell(1.4, 2).Even(), .9, 0), (T(52603, .4 + 1.3 * k, 1.9).Speed(.36).Low(480).Swell(1.4, 2.2).Even(), .55, .2), (T(620195, .4 * k, 1.8).Speed(.36).Low(650).Swell(.8, 1.8).Even(), .85, d.Between(.7, 1.1)), (T(620195, .5 + .4 * k, 1.5).Speed(.3).Low(500).Swell(.6, 1.6).Even(), .7, d.Between(2.2, 2.7)), (T(569502, 0, .9).Speed(.3).Low(320).Swell(.15, 1.5).Even(), 1, 1.2)); var heave = Dsp.Drift(s + .1, 1.6, d); return y.Shape(t => .45 + 1.1 * Abs(heave[(int)(t * Dsp.Rate)])).Swell(1.1, 1.8); }, -18, 4);
        // One goes through a crack, and one is the thing that goes: wet hide on stone, as a sack that is pulled through a gap. It follows the push. Then the last of it comes free.
        book.Bed("squeezes", 1, d => { var y = Dsp.New(9.5); for (int k = 0; k < 9; k++) y.Mix(T(k % 3 == 2 ? 540301 : 456806, 1 + .55 * k, .9).Speed(.48).High(130).Low(3800).Even(0, .5).Swell(.5, .8), k, d.Between(.7, 1)).Mix(T(52603, .4 + .6 * k, .8).Speed(.42).Low(900).Even(0, .5).Swell(.5, .8), .4 + k, d.Between(.5, .8)); y.Mix(T(513236, 0, 2.7).Speed(.3).Low(420).Even(0, .4), 0, .7).Mix(Wet(d, 9, .42).Low(2600), 0, .3); return Loop(y.Even().Drive(1.5), 8); }, -19, 4);
        book.Takes("squeeze_out", 3, (k, d) =>
        {
            var y = Dsp.New(3.4); y.Mix(T(456806, 1.6 + .8 * k, .5).Speed(.62).High(130).Even().Swell(.55, .08), 0, 1).Mix(T(589538, .02, .4).Speed(.5).Even(), .72, 1).Mix(Wet(d, .7, .45).Shape(t => 1 - t / .7), .74, .7).Mix(T(258195, 0, 1).Speed(.9).Low(160).Even(), .74, .5);
            double at = 1.1; while (at < 2.9) { y.Mix(T(513236, 1.2 * d.Unit(), .18).Speed(d.Between(1, 1.4)).Even().Fade(.005, .1), at, d.Between(.05, .22)); at += d.Between(.08, .35); } return y;
        }, -16);
        book.Bed("it_passes", 1, d => { var y = Dsp.New(9.5); for (int k = 0; k < 6; k++) y.Mix(T(52603, .4 + 1.1 * k, 1.3).Speed(.34).Low(420).Even(0, .5).Swell(.9, 1.3), k * 1.45, d.Between(.5, .8)); y.Mix(T(513236, 0, 2.7).Speed(.3).Low(150).Even(0, .4), 0, .8).Mix(T(455551, .3, 4.2).Speed(.45).Low(700).Even(0, .3), 0, .35); return Loop(y, 8); }, -24, 4);
        // A feeler before the face, six seconds: three pulls of wet skin, a lid that comes unstuck, almost nothing, and gone. Every time is that of the arm itself.
        book.Takes("it_feels", 3, (k, d) =>
        {
            var y = Dsp.New(6.1); double[] Skin(double from, double speed, double length) => T(new[] { 456806, 456806, 540301 }[k], from + (k == 1 ? 1.1 : 0), length * speed).Speed(speed).High(160).Even(0, .5);
            foreach (var (at, length, gain) in new[] { (0.0, .62, .75), (.66, .55, .9), (1.25, .5, 1.0) }) y.Mix(Skin(1 + 2.3 * at, .55, length).Swell(.7 * length, .08), at, gain).Mix(T(455551, .4 + at, length * .5).Speed(.5).High(220).Even().Swell(.8 * length, .06), at, .45);
            y.Mix(T(589538, .02, .4).Speed(.62).Even(), 2.1, .85).Mix(T(589538, .06, .3).Speed(.9).Low(5000).Even(), 2.27, .45).Mix(Wet(d, .5, .5).Shape(t => 1 - t / .5), 2.2, .4);
            double when = 2.75; while (when < 4.55) { y.Mix(T(589538, .02, .12).Speed(d.Between(1.3, 2)).Low(4200).Even(), when, d.Between(.05, .13)); when += d.Between(.22, .6); }
            y.Mix(T(474647, 14.2 + 2.9 * k, .95).Speed(.5).Low(1300).Even(0, .4).Swell(.9, .8), 2.75, .16);
            y.Mix(Skin(7, .95, .95).Swell(.12, .75), 4.7, .85).Mix(T(455551, 1.6, .9).Speed(1.0).High(200).Even(0, .3).Swell(.05, .7), 4.72, .4);
            return y.Fade(.01, .15);
        }, -27);
        book.Takes("it_breathes", 4, (k, d) => Rows(4.6, (T(474647, 14.2 + 2.9 * k, 2.2).Speed(.42).Low(1500).Even(0, .4), .9, 0), (T(455551, .4, 1.4).Speed(.35).Even(0, .4), .4, .2), (Pipes.Play(Pipes.Jar.Read(), 42.4, 4, t => Pipes.Home - 24 - 2 * Sin(PI * t / 4)).Even().Swell(1.4, 1.8), .35, .1)), -21);
        book.Takes("it_crushes", 4, (k, d) => Rows(3, (T(258195, 0, 2.5).Speed(d.Between(.8, .95)).Even(), 1, 0), (T(569503, 0, 1).Speed(.6).Even(), .7, 0), (T(569502, 0, 1).Speed(.5).Even(), .6, .12), (T(217328, .08, 1).Speed(.45).Even(), .8, .05), (T(513236, .4 * k, 1.6).Speed(.7).Even(), .4, .3)), -10, 5);
    }
    private static double[] Loop(double[] x, double seconds) => new Stereo(x[..Min(x.Length, (int)((seconds + 1) * Dsp.Rate))], new double[Min(x.Length, (int)((seconds + 1) * Dsp.Rate))]).Weave(1).L;

    private static void Others(Book book)
    {
        // Penguins as tall as a man, white, and blind. Geese have the throat for it when they are slowed down.
        double[] goose = [2.25, 3.05, 3.75, 4.35, 10.35, 11.05, 11.7, 12.45, 13.5, 14.5];
        book.Takes("penguin_calls", 8, (k, d) => Rows(1.4, (T(581155, goose[k], .62).Speed(d.Between(.52, .64)).Even(), 1, 0), (T(233099, .38 + .3 * (k % 2), .4).Speed(d.Between(.5, .6)).Even(), .4, .05), (T(437937, 4 + k, 1).Speed(.8).Low(900).Swell(.1, .4).Even(), .25, 0)).Fade(.02, .1), -17);
        book.Takes("penguin_fears", 5, (k, d) => { var y = Dsp.New(1.8); for (int i = 0; i < 5; i++) y.Mix(T(581155, goose[(k * 2 + i) % 10], .4).Speed(d.Between(.72, .9)).Even(), i * d.Between(.24, .34), d.Between(.6, 1)); return y; }, -14);
        book.Takes("penguin_steps", 6, (k, d) => Rows(.3, (T(432278, new[] { .15, .72, .92, 1.25, 1.72, 2.76 }[k], .22).Low(2200).Speed(d.Between(.7, .9)).Even(), 1, 0), (T(589425, 0, .2).Speed(.9).Even(), .3, .01)), -24);
        // An orca comes up beside the floe and breathes out.
        book.Takes("orca_breathes", 5, (k, d) => Rows(2.4, (T(482850, new[] { 6.0, 10.0, 15.1, 19.6, 5.4 }[k], 2.2).High(90).Swell(.04, 1.1).Even(0, .3), 1, 0), (T(474647, 5.8 + 2.9 * k, .8).Speed(.55).High(200).Even(), .7, 0)), -16);
        // Men. The voices of those who speak are in the lines.
        int[] grunt = [547201, 547196, 464678, 536750]; double[] slow = [.96, .92, 1.05, .95];
        book.Takes("man_hurt", 8, (k, d) => T(grunt[k % 4], 0, 1).High(90).Speed(slow[k % 4] * d.Between(.94, 1.08)), -15);
    }
}
