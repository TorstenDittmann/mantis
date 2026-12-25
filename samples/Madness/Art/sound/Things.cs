using static System.Math;
using static Tapes;

/// <summary>All that hands, weapons, weather and engines do to things.</summary>
static class Things
{
    /// <summary>One shot of an old petrol engine, from a recording in which each can be told from the next.</summary>
    private static double[] Shot(Dice d, double speed) => T(407396, new[] { 1.13, 1.47, 1.81, 2.14, 2.83, 3.18, 3.52, 3.87, 4.38, 5.06, 5.40, 6.24, 6.57, 6.91, 7.26, 7.77 }[d.Pick(16)], .2).Speed(speed).Even().Shape(t => Exp(-Max(0, t - .035) * 13)).Fade(.005, .06);
    private static double[] Rattle(double seconds, Dice d) { var y = Dsp.New(seconds); for (double at = 0; at < seconds - .2; at += d.Between(.05, .12)) y.Mix(T(340499, .28, .12).Speed(d.Between(.7, 1.3)).Fade(.002, .06).Even(), at, d.Between(.1, 1)); return y; }

    private static double[] T(int id, double from, double length) => Tapes.Mono(id, from, length);
    private static double[] Swell(this double[] x, double up, double down) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Dsp.Ease(t / up) * Dsp.Ease((end - t) / down)); }
    private static double[] Loop(double[] x, double blend) => new Stereo(x, new double[x.Length]).Weave(blend).L;

    public static void Make(Book book) { Blows(book); Fire(book); Hands(book); Ground(book); Engines(book); Body(book); }

    private static void Blows(Book book)
    {
        book.Takes("swing", 6, (k, d) => Rows(.5, (T(422512, 0, .3).Speed(d.Between(.75, 1)).Even(), 1, 0), (T(485274, 0, .3).Speed(d.Between(.7, .9)).Even(), .5, .05), (T(330638, 5 + k, .3).Even(), .12, 0)), -20);
        // What a blow or a bullet does to each kind of ground. The first instant tells what it was, the rest tells what falls.
        void Hit(string what, Func<int, Dice, double[]> make, double loud = -13) => book.Takes($"hit_{what}", 6, make, loud);
        Hit("stone", (k, d) => Rows(1, (T(new[] { 522402, 569503, 569502 }[k % 3], 0, .9).Strike().Speed(d.Between(.9, 1.1)).Even(), 1, 0), (T(489924, 0, .5).Strike().Speed(d.Between(.9, 1.15)).High(500).Even(), .45, 0), (T(422621, 1 + .15 * k, .6).Swell(.02, .4).Even(), .22, .1)));
        Hit("ice", (k, d) => Rows(1.1, (T(177223, new[] { 0, .5, .85 }[k % 3], .3).Strike().Speed(d.Between(.7, .95)).Even(), 1, 0), (T(507890, 1.4 + .8 * k, .7).Swell(.01, .5).Speed(d.Between(.85, 1.1)).Even(), .6, .02), (T(569503, 0, .4).Strike().Speed(.8).Low(900).Even(), .6, 0)));
        Hit("snow", (k, d) => Rows(.6, (T(483985, 0, .4).Strike().Speed(d.Between(.6, .8)).Low(900).Even(), 1, 0), (T(450847, .2 + 2.2 * (k % 4), .4).Swell(.01, .3).Speed(1.2).Even(), .55, .01)), -17);
        Hit("wood", (k, d) => Rows(.8, (T(481105, new[] { 1.02, 11.18, 19.3 }[k % 3], .6).Strike().Speed(d.Between(.92, 1.1)).Even(), 1, 0), (Tapes.Hits(487080, 6, 0, 12.4)[k].Speed(1.1).Even(), .5, 0)));
        Hit("metal", (k, d) => Rows(1.4, (T(522510, 0, 1.4).Strike().Speed(d.Between(.8, 1.15)).Even(), 1, 0), (T(592042, 0, 1).Strike().Speed(d.Between(.8, 1)).Even(), .6, 0)));
        Hit("cloth", (k, d) => Rows(.5, (T(483999, 0, .4).Strike().Speed(d.Between(.8, 1)).Even(), 1, 0), (T(330638, 5 + .8 * k, .4).Swell(.01, .25).Even(), .5, 0), (T(389805, new[] { .22, .47, .74 }[k % 3], .15).Even(), .3, .01)), -18);
        Hit("flesh", (k, d) => Rows(.8, (T(522091, 0, .5).Strike().Speed(d.Between(.8, 1)).Even(), 1, 0), (T(217328, .08, .5).Strike().Speed(d.Between(.9, 1.2)).Even(), .6, 0), (T(new[] { 493510, 493518, 621977 }[k % 3], new[] { .4, .75, .1 }[k % 3], .4).Even(), .3, .01)), -12);
        Hit("slime", (k, d) => Rows(.8, (T(217328, .08, .6).Strike().Speed(d.Between(.6, .8)).Even(), 1, 0), (T(589425, 0, .2).Strike().Speed(.6).Even(), .7, 0), (T(589661, 0, .45).Speed(d.Between(.7, 1)).Even(), .5, .06)));
        Hit("water", (k, d) => T(438846, 1 + 2.3 * k, .9).Speed(.8).Swell(.004, .5).Even(), -17);
        // A bullet that misses the ear: a snap, and the air that closes behind it.
        book.Takes("whizz", 5, (k, d) => Rows(.6, (T(394099, 0, .4).Speed(d.Between(1.7, 2)).High(1200).Even(), 1, 0), (T(148827, new[] { .32, 1.87, 2.97, 3.99, 5.26 }[k], .4).High(900).Speed(d.Between(1.15, 1.35)).Swell(.012, .26).Even(), .45, .006)), -15);
        book.Takes("ricochet", 5, (k, d) => T(148827, new[] { .3, 1.85, 2.95, 3.97, 5.24 }[k], .55).High(300).Speed(d.Between(.8, 1)).Fade(.002, .3), -18);
        // The handle against the arms of something, and what holds the player.
        book.Takes("guard", 5, (k, d) => Rows(.6, (T(481105, new[] { 1.02, 11.18, 19.3 }[k % 3], .6).Strike().Speed(1.3).Even(), 1, 0), (T(422512, .05, .25).Speed(.8).Even(), .4, 0), (T(501012, .3 * k, .4).Even(), .3, .05)), -15);
        book.Takes("grabs", 4, (k, d) => Rows(.9, (T(483978, 0, .4).Speed(.8).Even(), .9, 0), (T(501012, .2 + .3 * k, .8).Speed(.8).Even(), .7, .05), (T(172628, .3, .5).Speed(.8).Even(), .35, .1)), -14);
        book.Takes("body_falls", 4, (k, d) => Rows(.9, (T(483999, 0, .4).Speed(.6).Even(), 1, 0), (T(483985, 0, .4).Speed(.55).Even(), .7, .14), (T(330638, 3 + 2 * k, .6).Swell(.02, .4).Even(), .4, 0)), -16);
    }

    private static void Fire(Book book)
    {
        book.Takes("match", 4, (k, d) => Rows(1.5, (T(k % 2 == 0 ? 248237 : 556211, k % 2 == 0 ? 3.18 : .18, 1.2).Swell(.002, .5).Even(), 1, 0)), -20);
        book.Bed("fizz", 1, d => Loop(T(348766, 2.6, 7).High(900), 1), -22, 3);
        book.Bed("flare_burns", 1, d => Loop(Rows(6, (T(348767, .3, 5.8), 1, 0)), .8), -22, 3);
        book.Takes("ignites", 4, (k, d) => Rows(2.6, (T(450835, .6, 2.4).Speed(d.Between(.55, .7)).Even(), 1, 0), (T(258195, 0, .8).Speed(1.1).Low(500).Even(), .8, 0), (T(479301, 6, 1.6).Speed(.8).Swell(.05, 1).Even(), .4, .05)), -13);
        book.Takes("glass", 5, (k, d) => Rows(1.4, (T(new[] { 163051, 163056, 529144, 233606, 320167 }[k], new[] { .1, .1, 0, .12, .3 }[k], 1.2).Speed(d.Between(.95, 1.1)).Even(), 1, 0)), -14);
        // Near, it is a blow to the chest and stones that come down for a long time. Far, it is only the valley.
        book.Takes("blast", 4, (k, d) => Rows(6, (T(162363, 0, .5).Even(), 1, 0), (T(156500, 0, 6).Speed(d.Between(.9, 1.1)).Even(), 1, .004), (T(258195, 0, 2.4).Speed(d.Between(.8, 1)).Even(), .9, 0), (T(251401, .1, 5).Even(), .5, .02), (T(507890, 1.3, 5.5).Speed(.75).Swell(.6, 3).Even(), .22, .5)).Drive(1.1), -7, 5);
        book.Takes("blast_far", 4, (k, d) => (k % 2 == 0 ? T(475780, .05 * k, 11) : T(251401, .05, 11)).Speed(d.Between(.75, .9)).Low(1100).Swell(.01, 5), -15);
    }

    private static void Hands(Book book)
    {
        double[] rustle = [1.2, 4.6, 8.3, 11.9, 14.8, 17.6];
        book.Takes("touch", 6, (k, d) => Rows(.4, (T(330638, rustle[k], .35).Swell(.02, .2).Even(), 1, 0), (T(483999, 0, .3).Speed(1.2).Even(), .3, .03)), -27);
        book.Takes("take", 6, (k, d) => Rows(.8, (T(330638, rustle[k], .5).Swell(.02, .3).Even(), .8, 0), (T(248239, new[] { .8, 1.1, 1.3, 1.85, 2.0, .9 }[k], .25).Speed(.6).Even(), .5, .06), (Tapes.Hits(487080, 6, 0, 12.4)[k].Speed(1.4).Even(), .5, .1)), -22);
        book.Takes("pull", 4, (k, d) => Rows(1, (T(501012, .2 * k, 1).Speed(.75).Even(), 1, 0), (Tapes.Hits(487080, 6, 0, 12.4)[k].Even(), .7, .35), (T(592042, 0, .5).Speed(1.2).Even(), .2, .36)), -19);
        book.Takes("wipe", 5, (k, d) => T(450847, new[] { 1.0, 2.8, 5.3, 7.7, 9.9 }[k], .9).Speed(1.35).High(500).Swell(.08, .3), -23);
        book.Takes("write", 5, (k, d) => T(370789, 8 + 9 * k, 1.5).High(250).Swell(.03, .2), -24);
        book.Takes("page", 5, (k, d) => k == 0 ? T(484936, .3, 1.2) : T(388782, new[] { 0, .2, 4.0, 7.9, 9.3 }[k], 1.2).High(200).Swell(.02, .3), -23);
        book.Takes("camera", 3, (k, d) => T(338219, 0, .65).Speed(d.Between(.92, 1.02)), -18);
        book.Takes("click", 3, (k, d) => Tapes.Hits(248237, 5, 0, 3.4, .1, .08)[k].Speed(1.3), -27);
        book.Takes("tear", 5, (k, d) => k < 2 ? T(172628, 0, 1.2).Speed(.75 + .1 * k) : T(172622, 0, .4).Speed(.4 + .08 * k), -14);
        book.Takes("latch", 3, (k, d) => Rows(.8, (T(592042, 0, .4).Speed(1.3).Even(), .5, 0), (Tapes.Hits(487080, 6, 0, 12.4)[k + 1].Even(), 1, .05)), -19);
        // A rope that takes weight.
        book.Takes("rope", 5, (k, d) => T(547862, new[] { 9.6, 14.5, 30.6, 36.5, 47.5 }[k], 1.4).High(150).Swell(.05, .4), -21);
        // A tin that rolls by itself, in chapter 10.
        book.Takes("tin_rolls", 2, (k, d) => { var ring = T(592042, .02, .5).High(600).Even(); var y = Dsp.New(3.4); double at = 0, gap = .055; while (at < 3.1) { y.Mix(ring.Speed(d.Between(1.5, 1.9)), at, .35 * d.Between(.5, 1) * (1 - at / 3.3)); at += gap * d.Between(.7, 1.3); gap *= 1.022; } return y.Mix(T(427787, 0, .4).Even(), 3.1, .3); }, -23);
    }

    private static void Ground(Book book)
    {
        // A crack that starts at the feet and runs for miles.
        book.Takes("crack", 4, (k, d) =>
        {
            var y = Dsp.New(5.5).Mix(T(177223, 0, .3).Speed(.45).Even(), 0, 1).Mix(T(569503, 0, .8).Speed(.5).Even(), 0, .8).Mix(T(258195, 0, 2).Speed(.8).Low(260).Swell(.004, 1.6).Even(), 0, .6); double at = .12, gap = .05;
            for (int i = 0; i < 30 && at < 4.6; i++) { double u = at / 5; y.Mix(T(177223, new[] { 0, .5, .85 }[d.Pick(3)], .25).Speed(d.Between(.35, .6) * (1 + .7 * u)).Low(6000 * Exp(-2.6 * u)).Even(), at, .75 * Exp(-2 * u) * d.Between(.4, 1)); at += gap * d.Between(.5, 1.6); gap *= 1.11; }
            return y.Mix(T(507890, 2 + k, 1).Swell(.02, .8).Even(), .05, .4);
        }, -11, 5);
        book.Takes("chip", 6, (k, d) => Rows(.6, (T(177223, new[] { .5, .85, 1.05 }[k % 3], .2).Speed(d.Between(1, 1.3)).Even(), 1, 0), (T(422621, .8 + .2 * k, .4).Swell(.01, .3).Even(), .35, .04)), -19);
        // A small hard tool on stone, a long way down a tunnel. The room behind it was recorded with it.
        book.Takes("chisel", 6, (k, d) => Rows(1.5, (T(k % 2 == 0 ? 70877 : 70876, 0, k % 2 == 0 ? .70 : .56).Speed(d.Between(.88, 1.12)).Even(0, .15), 1, 0), (T(513236, .3 * k, .3).Speed(1.5).High(900).Even().Fade(.01, .2), .10, .12)).High(260).Low(4200), -20);
        book.Takes("rubble", 5, (k, d) => Rows(2.4, (T(513236, .3 * k, 1.6).Speed(.9).Swell(.02, .9).Even(), .8, 0), (T(569502, 0, 1).Speed(.8).Even(), 1, 0), (T(569507, 0, 1).Speed(.9).Even(), .8, .2 + .1 * k), (T(422621, .6, 1.8).Swell(.05, 1).Even(), .3, .25)), -14);
        book.Takes("collapse", 3, (k, d) => Rows(6, (T(258195, 0, 2.6).Speed(.6).Even(), 1, 0), (T(513236, 0, 2.8).Speed(.5).Swell(.05, 2).Even(), 1, .1), (T(620195, 0, 3.8).Speed(.8).Swell(.1, 2).Even(), .7, .2), (T(569502, 0, 1).Speed(.45).Even(), 1, .05 + .2 * k), (T(569503, 0, 1).Speed(.4).Even(), .9, .9), (T(569507, 0, 1).Speed(.5).Even(), .7, 1.7)), -9, 5);
        book.Takes("snow_falls", 3, (k, d) => T(620195, 0, 3.8).Speed(.7 + .12 * k).Swell(.2, 2), -18);
        // A door of stone that has not moved since before there were men.
        book.Takes("stone_door", 3, (k, d) => Rows(4.6, (T(161227, new[] { 1.4, 4.6, 11.4 }[k], 2.2).Speed(.5).Swell(.3, .5).Even(0, .3), 1, 0), (T(513236, 0, 2.6).Speed(.65).Swell(.4, 1).Low(500).Even(0, .3), .8, 0), (T(465807, 0, .9).Speed(.7).Even(), 1.1, 3.4)), -14);
        book.Takes("splash", 4, (k, d) => Rows(1.6, (T(438846, 3 + 4.4 * k, 1.5).Swell(.005, .9).Even(), 1, 0), (T(483985, 0, .4).Speed(.5).Even(), .6, 0)), -15);
        // Oars, and the hull that answers.
        book.Bed("oars", 1, d => Loop(T(438846, 3, 26).High(140), 1.5), -23, 3);
        book.Bed("sledge", 1, d => { var y = Dsp.New(9.4); double at = 0; foreach (var (a, l) in new[] { (2.5, 1.7), (5.0, 1.7), (.4, 1.6), (7.7, 1.3), (2.6, 1.6), (5.2, 1.5) }) { y.Mix(T(450847, a, l).Speed(.85).Fade(.2, .2), at, 1); at += l / .85 - .2; } return Loop(y, .6); }, -20, 3);
        // The hum of the wire that nobody answers on.
        book.Bed("wire", 1, d => Loop(T(45642, 0, 11).Speed(.5).Band(190, 1.2).Mix(T(272165, 3, 8).Speed(.5).Low(300), 0, .06), 2), -28, 3);
    }

    private static void Engines(Book book)
    {
        // Inside a cabin of canvas and wood, four engines that are not quite together.
        book.Wide("engine_in", d => Tapes.Wide(437850, 2.4, 21).Add(Tapes.Wide(437812, 30, 21).Speed(.97), 0, .5).Each(x => x.Low(6500).High(32)).Weave(3), -20, 4);
        book.Wide("engine_run", d => new Stereo(26).Add(Tapes.Wide(437806, 20, 26)).Each(x => x.High(32)).Weave(3), -20, 4);
        book.Bed("engine_out", 1, d => Loop(T(437810, 9.5, 24), 3), -18, 3);
        book.Takes("engine_starts", 2, (k, d) => k == 0 ? T(437851, 3.1, 7).Swell(.02, 2.5) : T(437835, 11, 14).Speed(1.3).Swell(.05, 3), -16);
        // One cylinder after the other gives up.
        book.Takes("engine_coughs", 5, (k, d) => { var y = Dsp.New(1.6); double at = 0; int n = 3 + d.Pick(4); for (int i = 0; i < n; i++) { y.Mix(T(437810, 10 + 2 * i + k, .13).Fade(.004, .05).Even(), at, d.Between(.4, 1)).Mix(T(162363, 0, .3).Speed(d.Between(1.1, 1.5)).Low(1700).Even(), at, d.Between(.2, .7)); at += d.Between(.07, .3); } return y; }, -14);
        book.Takes("engine_dies", 2, (k, d) => { var tape = T(437810, 10 + 6 * k, 9); double s = 5; return Pipes.Play(tape, 0, s, t => -22 * Pow(t / s, 1.6)).Shape(t => (1 - .7 * t / s) * (t > 1.6 ? .52 + .48 * Tanh(3 * Sin(Tau * (8 - 1.1 * t) * t)) : 1)).Low(3500).Fade(.05, .8); }, -16);
        // The wind on the wires, when the engines are out.
// The pass. The mouths of the caves in one wall, before the wind comes out of them: bottles and a real whistling wind, on steps of the old scale. The game bends it upward.
        book.Bed("cave_pipes", 1, d =>
        {
            const double Long = 13; var y = Dsp.New(Long); foreach (var (step, gain, seed) in new[] { (0.0, 1.0, 0), (7.2, .8, 1), (4.8, .5, 2), (-4.8, .6, 3), (12.0, .35, 4) }) { var tone = seed % 2 == 0 ? T(447750, 1.2, 2.8) : Pipes.Bamboo.Read(); double own = seed % 2 == 0 ? 79.8 : 59.9; var drift = Dsp.Drift(Long + 1, .7, d); double note = Pipes.Home + 12 + step; y.Mix(Pipes.Play(tone, own, Long, t => note + .3 * drift[(int)(t * Dsp.Rate)], d.Unit()).Even(), 0, gain * (seed % 2 == 0 ? .6 : 1)); }
            var breath = Dsp.Drift(Long, 2.2, d); y = y.Shape(t => 1 + .35 * breath[Min(breath.Length - 1, (int)(t * Dsp.Rate))]); return Loop(y.Mix(T(45642, .3, 10.8).High(300).Even(), 0, .9).Mix(T(45642, .3, 10.8).Speed(.83).High(260).Even(), 0, .7), 1.5);
        }, -17, 4);
        // The hole they have drilled, a hand wide and very deep: more breath than tone.
        book.Bed("bore_breath", 1, d => { var y = T(414146, 36, 9).Speed(.5).High(45).Even(0, .5).Mix(T(414146, 104, 8).Speed(.42).High(45).Even(0, .5), 0, .7).Mix(T(45642, .3, 10.8).Speed(.7).Band(700, .5).Even(0, .5), 0, .3); var pull = Dsp.Drift(19, .22, d); return Loop(Slice(y, 0, 17).Shape(t => .35 + 1.1 * Abs(pull[(int)(t * Dsp.Rate)])), 1.5); }, -21, 4);
        // The engine of the drill has one cylinder. Every shot stands alone, none comes when one waits for it, some fail, and the one after that is louder.
        book.Bed("chug", 1, d => { var y = Dsp.New(17); double at = 0; bool failed = false; for (int i = 0; at < 16.4; i++) { bool fails = !failed && d.Unit() < .11; y.Mix(Shot(d, d.Between(.80, .88)), at, fails ? .22 : failed ? 1.35 : d.Between(.8, 1.05)); failed = fails; at += .205 * (1 + .10 * Sin(at * 1.7)) * d.Between(.95, 1.06); } return Loop(y.Mix(Rattle(17, d), 0, .3), 1.5); }, -15, 4);
        book.Takes("chug_starts", 3, (k, d) => { var y = Dsp.New(4.6); double at = .1, gap = .52; for (int i = 0; at < 4.2; i++) { y.Mix(Shot(d, .55 + .3 * Min(1, i / 9.0)), at, i % 4 == 1 ? .35 : Min(1, .5 + .07 * i)); at += gap * d.Between(.85, 1.2); gap = Max(.205, gap * .87); } return y.Fade(.01, .5); }, -15);
        book.Takes("chug_dies", 3, (k, d) => { var y = Dsp.New(4.4); double at = 0, gap = .21; for (int i = 0; i < 11 + k; i++) { y.Mix(Shot(d, Max(.38, .84 - .042 * i)), at, i is 6 or 9 ? 1.4 : 1 - .05 * i); at += gap * d.Between(.9, 1.15); gap *= 1.13; } return y.Mix(Rattle(4.4, d).Shape(t => Max(0, 1 - t / 2.6)), 0, .35).Fade(.01, .6); }, -15);
        // The bit in old ice: it grinds, it catches, it lets go.
        book.Bed("bores", 1, d => { var y = Dsp.New(17); for (int i = 0; i < 5; i++) y.Mix(Slice(T(450858, new[] { 2.9, 6.6, 13.2, 9.8, 4.4 }[i], 2.6).Speed(.55), 0, 4.4).High(140).Low(5200).Fade(.6, .7).Even(0, .5), i * 3.5, d.Between(.7, 1)); for (int i = 0; i < 15; i++) y.Mix(T(620195, .3 * (i % 8), .5).Speed(d.Between(.8, 1.3)).Fade(.005, .2).Even(), d.Between(0, 16), d.Between(.15, .5)); return Loop(y.Shape(t => 1 + .28 * Sin(Tau * 2.45 * t)), 1.5); }, -17, 4);
        // The blow, with the frame that takes it, and the end of a wing that goes along the rock.
        book.Bed("gust_frame", 1, d => Loop(T(146914, 4, 15).Low(700).Even().Mix(T(500008, .8, 14).Speed(1.05).High(70).Even(), 0, .8).Mix(T(360656, 6.2, 7.6).High(200).Even(), 0, .3).Mix(T(360656, 6.2, 7.6).Speed(.9).High(200).Even(), 7, .3), 2), -13, 4);
        book.Bed("scrape_metal", 1, d => { var y = T(552026, 6.4, 2.2).Speed(.42).Even(); y.Mix(T(552026, 2.1, 1.3).Speed(.5).Even(), .6, .8).Mix(T(552026, .1, 1.5).Speed(.45).Even(), 2.4, .7); for (int k = 0; k < 8; k++) y.Mix(T(340499, .28, .3).Speed(d.Between(.5, .8)).Even(), k * .6 + d.Between(0, .25), d.Between(.5, .9)); return Loop(y.Mix(T(569743, 0, 4.2).Even(), .3, .4), .8); }, -13, 4);
        // Nobody writes, and still a pencil draws: one slow line without a breath.
        book.Takes("drawing", 1, (k, d) => { var line = T(620030, .15, 4.0).Speed(.62).High(160).Even(); var y = Dsp.New(11.4); for (int i = 0; i < 3; i++) y.Mix(line.Swell(i == 0 ? .3 : .9, .9), i * 5.4, .8); return y.Fade(.2, .25); }, -24);
        // Air that rises sings in the wires of the wings, and rock beside the plane gives the engines back.
        book.Bed("wires", 1, d => Loop(Rows(22, (T(45642, .2, 10.4).Speed(.72).High(420).Swell(.8, 1.5).Even(), 1, 0), (T(45642, 1.2, 9.2).Speed(.70).High(420).Swell(1.5, 1.5).Even(), .9, 9.5), (T(45642, .6, 10).Speed(1.08).High(700).Swell(2, 2).Even(), .4, 2), (T(45642, 2, 8.4).Speed(1.05).High(700).Swell(2, 2).Even(), .4, 12)), 3), -22, 3);
        book.Bed("rock_back", 1, d => { var x = T(437810, 9.5, 24).Speed(.98).Low(1500); var y = Dsp.New(x.Length / (double)Dsp.Rate + .6); y.Mix(x, 0, .5); y.Mix(x, .173, .8); y.Mix(x, .291, .6); y.Mix(x, .437, .4); return Loop(y[(Dsp.Rate / 2)..^(int)(.6 * Dsp.Rate)], 3); }, -20, 3);
                book.Bed("wing_wind", 1, d => { var x = T(234537, 6, 22).High(120); var y = Dsp.New(x.Length / (double)Dsp.Rate); y.Mix(x.Low(380).Low(380), 0, 1); y.Mix(x.High(2400).High(2400), 0, 1.6); return Loop(y, 3); }, -20, 3);
        book.Takes("shudders", 4, (k, d) => { var y = Dsp.New(1.4); double at = 0; for (int i = 0; i < 9; i++) { y.Mix(Tapes.Hits(487080, 6, 0, 12.4)[d.Pick(6)].Speed(d.Between(1, 1.5)).Even(), at, d.Between(.3, .8)); at += d.Between(.05, .16); } return y.Mix(T(501012, .3 * k, 1.2).Speed(.6).Even(), 0, .6); }, -17);
        book.Takes("crash", 2, (k, d) => Rows(4.5, (T(258195, 0, 2).Even(), 1, 0), (T(592042, 0, 1).Speed(.6).Even(), .8, .05), (T(481105, 1.02, .8).Speed(.6).Even(), 1, .1), (T(172628, 0, 1.2).Speed(.6).Even(), .7, .3), (T(620195, 0, 3.5).Swell(.05, 2).Even(), .8, .2), (T(163025, .3, 1).Even(), .4, .15)), -9, 5);
        // The drill of chapter 2: a motor, a chain and rock that is ground to flour.
        book.Bed("drill", 1, d => { var grind = Slice(T(545544, 1.8, 3.2).Speed(.75), 0, 4.2); var y = Dsp.New(8.2); y.Mix(Slice(T(437810, 12, 14).Speed(1.6), 0, 8.2).Band(260, .5).Even(0, .5), 0, .8); for (int i = 0; i < 3; i++) y.Mix(((double[])grind.Clone()).Fade(.3, .3).Even(0, .5), i * 2.7 - .3, .6); return new Stereo(Loop(y.Shape(t => 1 + .3 * Sin(Tau * 7 * t)), 1), Dsp.New(7.2)).Calm(.5, 4, .002, .1).L; }, -16, 3);
    }

    private static void Body(Book book)
    {
        // The arm of the Old Ones is no gun: it shakes what holds a thing together. A note that is drawn tight, a push that the chest feels, and nothing that burns.
        book.Takes("disturb", 5, (k, d) => Rows(1.6, (Pipes.Play(Pipes.Jar.Read(), 42.4, 1.2, t => 38 + 26 * Exp(-t * 9)).Even().Swell(.004, .8), 1, 0), (Pipes.Play(T(498468, .75, .9), 65.4, .9, t => 86 - 30 * t + d.Unit()).Even().Swell(.003, .6), .35, 0), (T(258195, 0, 1).Low(170).Even(), .9, .01), (T(422512, .05, .3).Speed(.5).Even(), .5, .02)).Shape(t => Exp(-Max(0, t - .1) * 3.4)).Drive(1.2), -11, 5);
        book.Takes("static", 6, (k, d) => T(583364, 1 + 1.3 * k, 1.1).High(300).Low(3400).Swell(.01, .1), -24);
        // The heart is felt more than heard, so it has a click for small speakers.
        book.Takes("heart", 4, (k, d) => Rows(.7, (T(540985, 0, .32).Speed(d.Between(.85, .92)).Low(220).Even(), 1, 0), (T(540985, .33, .3).Speed(d.Between(.88, .95)).Low(190).Even(), .7, .30), (T(483985, 0, .2).Speed(.7).Band(420, 1).Even(), .12, 0)), -22);
        double[] pair = [.55, 3.2, 6.0, 8.55, 11.6, 14.3, 16.9, 21.6];
        book.Takes("breath_calm", 6, (k, d) => T(320258, new[] { 1.0, 5.9, 7.3, 10.2, 12.0, 13.5 }[k], 1.3).High(300).Swell(.2, .4), -31);
        book.Takes("breath_hard", 8, (k, d) => T(474647, pair[k], 1.2).High(170).Speed(d.Between(.96, 1.05)).Swell(.03, .25), -23);
        book.Takes("breath_runs", 8, (k, d) => T(260187, .55 + .815 * k, .8).High(170).Speed(.84).Swell(.03, .15), -22);
        // A blow that lands on the player: the body, and what the ear does after it.
        book.Takes("wound", 5, (k, d) => { var y = Rows(1.6, (T(522091, 0, .5).Speed(.7).Even(), 1, 0), (T(483978, 0, .4).Speed(.6).Even(), .8, 0), (T(172622, .1, .3).Speed(.8).Even(), .3, .02)); return y.Mix(T(498468, .8, .9).Speed(2.6).Swell(.02, .3).Even(), .05, .05); }, -12);
    }
}
