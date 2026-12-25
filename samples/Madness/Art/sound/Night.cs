using static System.Math;
using static Tapes;

/// <summary>What only the last night in Lake's camp needs: a lamp, a knife, a rope that something holds on to, walls of snow, a load that shifts, and dogs that are fewer each time.</summary>
static class Night
{
    private static double[] T(int id, double from, double length) => Tapes.Mono(id, from, length);
    private static double[] Swell(this double[] x, double up, double down) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Dsp.Ease(t / up) * Dsp.Ease((end - t) / down)); }
    private static double[] Loop(double[] x, double blend) => new Stereo(x, new double[x.Length]).Weave(blend).L;

    public static void Make(Book book) { Table(book); Walls(book); Load(book); Line(book); Dogs(book); }

    // One warm tent. The lamp and the stove are all that is left of the world of people.
    private static void Table(Book book)
    {
        book.Bed("lamp", 1, d => Loop(T(159386, 2, 24).High(300), 2), -30, 3);
        book.Bed("stove", 1, d => { var y = T(426225, 2, 12.5).Low(420); var tick = Hits(248237, 5, 0, 3.4, .1, .08); for (int i = 0; i < 7; i++) y.Mix(tick[i % 5].Speed(d.Between(.5, .8)).Even(-9), .8 + 1.5 * i + d.Between(0, .9), .25); return Loop(y, 1.5); }, -30, 3);
        // The flame needs air: a stroke of the pump, and the valve that falls shut.
        var strokes = new Lazy<double[][]>(() => Hits(124035, 6, 8, 17, .4, .5));
        book.Takes("pump", 6, (k, d) => Rows(.6, (strokes.Value[k % strokes.Value.Length].Speed(1.1).High(220).Even(), 1, 0), (T(248239, new[] { .8, 1.1, 1.3, 1.85, 2.0, .9 }[k], .1).Even(), .2, .3)), -25);
        book.Takes("gutter", 3, (k, d) => { double p = 0; return T(159386, 3 + 5 * k, 2.4).Speed(.7).Low(2600).Shape(t => { p += 2 * PI * (9 + 5 * Sin(t * 3.1 + k)) / Dsp.Rate; return Dsp.Ease(t / .1) * Dsp.Ease((2.8 - t) / .9) * (.35 + .65 * Pow(.5 + .5 * Sin(p), 2)); }); }, -26);
        // A knife in something that is tough like leather and wet below it: the skin holds, gives, and then the blade slides.
        double[] skin = [.2, .9, 1.6, 2.3, 6.4, 7.1, 7.7];
        book.Takes("knife", 7, (k, d) => Rows(1.5,
            (T(536187, skin[k], .75).Speed(d.Between(.62, .8)).Swell(.12, .3).Even(), .75, 0),
            (T(382258, new[] { 1.0, 3.1, 6.6, 9.9, 13.1, 14.9, 3.2 }[k], .3).Speed(d.Between(.55, .7)).Low(2400).Even(), .4, .38),
            (T(589661, .05, .7).Speed(d.Between(.55, .75)).Swell(.1, .4).Low(3000).Even(), .8, .42),
            (T(559697, new[] { 1.1, 1.5, 2.1, 2.4, 2.8, 3.1, 3.4 }[k], .22).High(1800).Swell(.05, .1).Even(), .12, .3)), -23);
        // What runs out of it falls into a pan.
        var drops = new Lazy<double[][]>(() => Hits(499569, 10, 0, 11.8, .25, .4));
        // The lamp by its handle, the small complaint of it whenever somebody moves it.
        double[] swings = [1.1, 2.6, 4.3, 5.1, 7.2, 8.4, 10.7, 13.8]; book.Takes("handle", 8, (k, d) => Rows(1.1, (T(516739, swings[k], .9).High(400).Swell(.03, .3).Even(), 1, 0), (T(433750, 1.32, .4).Speed(d.Between(.8, 1.05)).Low(5200).Swell(.05, .15).Even(), k % 2 == 0 ? .22 : 0, .12)), -27);
        // All flames at once: the air takes them, and what is left is tin that cools.
        // The last page. A stranger's mitten closes the book: oilcloth, all the paper at once, and one soft heavy clap. Then somebody bends over the lamp and blows, and the wick takes a moment.
        book.Takes("book_shut", 2, (k, d) => Tapes.Rows(1.5, (Tapes.Mono(484936, .3, .7).Speed(.8).High(180).Even().Shape(t => Dsp.Ease(t / .5)), .45, 0), (Tapes.Mono(330638, 4.6 + 3.7 * k, .9).Speed(.75).Even().Shape(t => Dsp.Ease(t / .4)), .4, .1), (Tapes.Mono(483985, 0, .4).Speed(.62).Even(), 1.1, .62), (Tapes.Mono(483999, 0, .4).Speed(.7).Low(2600).Even(), .7, .624), (Tapes.Mono(422621, 1, .5).Speed(.8).Low(1800).Even().Shape(t => Dsp.Ease(t / .02) * Math.Exp(-t * 7)), .35, .64)), -19);
        book.Takes("lamp_out", 2, (k, d) => Tapes.Rows(2, (Tapes.Mono(540800, .2 + .5 * k, .62).High(260).Low(5200).Even().Shape(t => Dsp.Ease(t / .1) * Dsp.Ease((.6 - t) / .16)), 1, 0), (Tapes.Mono(422621, 1 + .15 * k, .6).Speed(.7).Low(1500).Even().Shape(t => Dsp.Ease(t / .02) * Math.Exp(-t * 6)), .9, .42), (Tapes.Mono(348766, 3, 1).High(1500).Even().Shape(t => Dsp.Ease(t / .1) * Math.Exp(-t * 4)), .12, .55)), -23);
        // It was not in the room before. It has no gust and no direction, and it is only there because the page is getting cold.
        book.Takes("frost_wind", 1, (k, d) => { var y = Tapes.Mono(45642, .3, 10.5).Speed(.62).High(220).Low(2600).Even(0, 1); y.Mix(Pipes.Play(Pipes.Bamboo.Read(), 59.9, 15, t => Pipes.Home + .5 * Math.Sin(t * .5) - .04 * t).Low(1200).Even(0, 1), 0, .22).Mix(Tapes.Mono(326300, .8, 2.2).Speed(.5).High(2500).Even(0, .5).Shape(t => Dsp.Ease(t / 2) * Dsp.Ease((4.4 - t) / 2)), 7, .16); return y.Shape(t => Dsp.Ease(t / 6)).Fade(.5, 2.5); }, -33);
        // Far away, through a wall of snow, it goes on. And then it does not.
        book.Takes("drill_far", 1, (k, d) => { var x = Tapes.Mono(437810, 12, 14).Speed(1.5).Band(240, .5).Even(0, .5); var g = Tapes.Mono(545544, 1.8, 3.2).Speed(.55).Even(0, .5); var y = Dsp.New(4.1).Mix(x[..(int)(4.1 * Dsp.Rate)], 0, .8).Mix(g, 0, .8).Mix(g, 2.2, .7); return y.Shape(t => 1 + .3 * Math.Sin(Math.Tau * 6 * t)).Low(420).Low(620).Shape(t => Dsp.Ease(t / 1.4)).Fade(.05, .012); }, -27);
        book.Takes("snuffed", 2, (k, d) => Rows(1.6, (T(567083, 1.55 + .85 * k, .42).Speed(1.15).Low(2600).Swell(.02, .3).Even(), 1, 0), (T(159386, 4, .5).Speed(.6).Low(1500).Swell(.01, .4).Even(), .6, .05), (T(592042, 0, .3).Strike().Speed(1.9).Even(), .10, .62), (T(592042, 0, .3).Strike().Speed(2.1).Even(), .07, 1.05)), -19);
        // The end on the table. Somebody breathes with what is left of him.
        (double At, double Long)[] left = [(13.0, 1.1), (14.35, .9), (15.9, 1.2), (18.1, 1.0), (19.4, 1.7), (9.3, 2.3)]; book.Takes("breath_ends", 6, (k, d) => T(582433, left[k].At, left[k].Long).High(180).Low(4200).Speed(.93).Swell(.08, .3), -21);
        book.Takes("pan", 8, (k, d) => Rows(.6, (drops.Value[k % drops.Value.Length].Speed(d.Between(.6, .78)).Low(3200).Even(), 1, 0), (T(217328, .08, .2).Speed(1.3).Even(), .35, 0)), -29);
        double[] steel = [.3, .72, 1.68, 2.13];
        book.Takes("steel", 4, (k, d) => Rows(.7, (T(557762, steel[k], .4).Strike().Even(), 1, 0), (T(592042, 0, .4).Strike().Speed(1.5).Even(), .2, .02)), -24);
        // It moves where the light is not. Nothing falls, nothing calls: weight that is laid down differently.
        book.Takes("stir", 6, (k, d) => Rows(2.2,
            (T(127555, new[] { .6, 1.3, 1.95, 3.2, 3.8, 5.3 }[k], .55).Speed(.42).Low(1700).Swell(.25, .5).Even(), 1, 0),
            (T(589425, 0, .2).Speed(.35).Low(1500).Swell(.05, .2).Even(), .5, .5),
            (T(136493, 5 + 6.4 * k, 1.1).Speed(.7).Swell(.3, .5).Even(), .45, .25),
            (T(481105, 11.18, .5).Speed(.55).Low(500).Even(), .35, .95 + d.Between(0, .2))), -25);
        // The arm pulls back under the light.
        book.Takes("flinches", 3, (k, d) => Rows(1.5, (T(547665, .28, .3).Strike().Speed(.45).Low(2600).Even(), .7, 0), (T(217328, .08, .5).Strike().Speed(.6).Swell(.001, .5).Even(), .8, .01), (T(127555, 4.4 + .3 * k, .4).Speed(.6).Swell(.02, .35).Even(), .8, .04), (T(481105, 1.02, .5).Strike().Speed(.6).Even(), .8, .12)), -16);
    }

    private static void Walls(Book book)
    {
        // Snow that the wind has packed squeaks under the saw like nothing else does.
        book.Takes("saw_snow", 4, (k, d) => { var y = Dsp.New(2.4); for (int i = 0; i < 4; i++) y.Mix(Rows(.6, (T(540143, .28 + .56 * ((i + k) % 8), .5).Speed(.8).Band(900, .5).Swell(.1, .15).Even(), 1, 0), (T(586066, new[] { 1.0, 4.2, 8.4, 11.1 }[(i + k) % 4], .45).Speed(.6).Swell(.1, .15).Even(), .55, 0), (T(450847, .4 + 1.9 * i, .5).Swell(.1, .2).Even(), .8, 0)), i * .52 + d.Between(0, .04), d.Between(.75, 1)); return y; }, -20);
        // The spade goes in under the boot, and comes out again with its load and a little of its own voice.
        book.Takes("spade_in", 6, (k, d) => Rows(.8, (T(268056, new[] { 3.11, 7.03, 10.68, 14.23, 17.98, 21.62 }[k], .55).Low(3200).Speed(d.Between(.78, .9)).Swell(.02, .3).Even(), 1, 0), (T(450847, .2 + 2.2 * (k % 4), .5).Speed(.7).Swell(.12, .2).Even(), .8, .06)), -19);
        book.Takes("spade_out", 6, (k, d) => Rows(1.1, (T(268056, new[] { .42, 4.80, 8.68, 12.55, 19.42, 23.62 }[k], .8).Speed(d.Between(.86, .96)).Swell(.05, .45).Even(), 1, 0), (T(586066, new[] { 1.4, 4.6, 5.4, 8.8, 9.6, 11.3 }[k], .5).Speed(.8).Swell(.08, .25).Even(), .5, .1)), -20);
        book.Takes("block", 6, (k, d) => Rows(1, (T(483985, 0, .4).Strike().Speed(.5).Even(), 1, .05), (T(450847, .2 + 2.2 * (k % 4), .5).Speed(.8).Even(), .7, .02), (T(586066, new[] { 1.4, 4.6, 5.4, 8.8, 9.6, 11.3 }[k], .35).Speed(.5).Swell(.04, .2).Even(), .4, .12)), -17);
        book.Takes("course", 3, (k, d) => { var y = Dsp.New(2); for (int i = 0; i < 4; i++) y.Mix(Rows(.6, (T(483985, 0, .4).Strike().Speed(.62).Low(1400).Even(), 1, 0), (T(268056, new[] { 6.95, 10.3, 13.9, 17.4 }[(i + k) % 4], .4).Strike().Low(1800).Even(), .35, 0), (T(450847, .3 + 2 * i, .4).Even(), .5, .01)), i * .38 + d.Between(0, .06), 1 - .12 * i); return y; }, -18);
        // The wall goes over: a groan of packed snow, then every block for itself, then only powder that the wind takes away.
        var chunks = new Lazy<double[][]>(() => Hits(451984, 12, 1, 60, .42, .55));
        book.Takes("wall_falls", 3, (k, d) =>
        {
            var y = Dsp.New(5).Mix(T(586066, 4.0, 1.4).Speed(.35).Low(1200).Swell(.3, .6).Even(), 0, .4).Mix(T(620195, 0, 3.8).Swell(.7, 2.4).Even(), .55, .4); double at = .75;
            for (int i = 0; i < 11; i++) { double strong = d.Between(.45, 1) * (1 - i * .06); y.Mix(T(483985, 0, .4).Strike().Speed(d.Between(.34, .6)).Low(900).Even(), at, strong); y.Mix(chunks.Value[(i + 4 * k) % 12].Speed(d.Between(.45, .75)).Even(), at, .7 * strong); at += i < 4 ? d.Between(.05, .14) : d.Between(.12, .42); } return y;
        }, -13, 5);
        // A gust: one hears it cross the plain, then it stands in the cloth.
        book.Takes("gust", 5, (k, d) => Rows(6.5,
            (T(146914, 6 + 11 * k, 6.5).Speed(d.Between(.82, .95)).High(45).Shape(t => Pow(Dsp.Ease(t / 1.3), 2) * Dsp.Ease((6.4 - t) / 3.6)).Even(0, .4), 1, 0),
            (T(45642, 1 + 1.6 * k, 5).Speed(.8).High(350).Shape(t => Dsp.Ease((t - .7) / .9) * Dsp.Ease((5.8 - t) / 3)).Even(0, .4), .22, 0),
            (T(574564, 24 + 8 * k, 5).High(1900).Shape(t => Dsp.Ease((t - .5) / .9) * Dsp.Ease((5 - t) / 3)).Even(0, .4), .3, .3)), -14);
        // A tent from outside: wet canvas on a tight rope, which the wind beats like a drum that nobody can play.
        book.Bed("canvas", 2, d => { var y = T(569539, 8 + 20 * d.Unit(), 19).High(70).Even(-14, .4); double at = .3; double[] slaps = [.45, 1.35, 3.6, 4.55, 5.2]; while (at < 17.4) { int n = 1 + d.Pick(5); for (int i = 0; i < n && at < 17.8; i++) { y.Mix(T(386796, slaps[d.Pick(5)], .4).Speed(d.Between(.38, .6)).Swell(.012, .2).Even(), at, d.Between(.25, 1)); if (d.Unit() < .4) y.Mix(T(483999, 0, .4).Strike().Speed(.55).Low(500).Even(), at + .01, .6); at += d.Between(.11, .3); } at += d.Between(.25, 1.5); } return Loop(new Stereo(y, y).Calm(-16, 3, .003, .15).L, 1.2); }, -24, 3);
        // The tarpaulin over the eight.
        book.Takes("tarpaulin", 5, (k, d) => { var y = Dsp.New(2.6); double at = .02; for (int i = 0; i < 5; i++) { y.Mix(T(386796, new[] { .45, 1.35, 3.6, 4.55, 5.2 }[(i + k) % 5], .5).Speed(d.Between(.45, .62)).Swell(.015, .2).Even(), at, d.Between(.5, 1) * (1 - .13 * i)); at += d.Between(.22, .5); } return y.Mix(T(495400, .5, 1.5).Speed(.75).Low(3500).Even(), 0, .5); }, -17);
    }

    private static void Load(Book book)
    {
        // Ropes and wood under far too much weight.
        book.Takes("load_creaks", 6, (k, d) => Rows(1.8, (T(231438, 101 + 4.3 * k, 1.1).Speed(d.Between(.6, .75)).High(120).Swell(.1, .5).Even(), 1, 0), (T(145786, new[] { 2.6, 5.9, 9.0, 13.2, 16.7, 22.5 }[k], .9).Speed(.7).Swell(.1, .4).Even(), .6, .15)), -22);
        book.Takes("load_shifts", 3, (k, d) => Rows(2.2, (T(231438, 108 + 5 * k, 1.2).Speed(.5).Swell(.05, .5).Even(), .9, 0), (T(481105, new[] { 1.02, 11.18, 19.3 }[k], .6).Strike().Speed(.55).Even(), 1, .35), (T(127555, 1.9 + .6 * k, .5).Speed(.45).Low(1800).Even(), .8, .45), (T(214871, .1, .9).Speed(.55).Swell(.05, .5).Even(), .45, .1)), -15);
        book.Takes("sledge_slams", 5, (k, d) => Rows(1.4, (T(481105, new[] { 1.02, 11.18, 19.3 }[k % 3], .6).Strike().Speed(d.Between(.5, .62)).Even(), 1, 0), (T(483985, 0, .4).Strike().Speed(.45).Even(), 1, 0), (T(450847, .2 + 1.8 * k, .6).Speed(.8).Even(), .5, .03), (T(231438, 104 + 3 * k, .7).Speed(.7).Swell(.02, .4).Even(), .4, .15)), -13);
        book.Takes("sledge_tips", 3, (k, d) => Rows(2.6, (T(214871, .1, 1.1).Speed(.45).Swell(.1, .4).Even(), .6, 0), (T(483985, 0, .4).Strike().Speed(.38).Even(), 1.1, .7), (T(481105, new[] { 11.18, 19.3, 1.02 }[k], .6).Strike().Speed(.5).Even(), 1, .72), (T(450847, 2 + 2 * k, 1.2).Speed(.75).Swell(.01, .8).Even(), .7, .74), (T(127555, 2.6, .6).Speed(.4).Low(1500).Even(), .6, 1.0)), -12);
        book.Takes("knot", 4, (k, d) => Rows(1.1, (T(273530, new[] { .55, 1.6, 3.0, 4.05 }[k], .6).Swell(.05, .2).Even(), 1, 0), (T(145786, 3 + 5 * k, .6).Swell(.05, .3).Even(), .5, .35)), -20);
    }

    private static void Line(Book book)
    {
        // A line that somebody else holds. It hums up the arm before the ear knows it: a slack string, struck far away, and hemp that takes a weight.
        book.Takes("thrum", 6, (k, d) => Rows(3,
            (T(140695, new[] { .28, 4.5, 8.3 }[k % 3], 1.9).Speed(k < 3 ? .42 : .36).Low(700).Shape(t => Dsp.Ease(t / .012) * Exp(-t * 1.25) * (1 + .35 * Sin(2 * PI * 7.3 * t))).Even(), 1, 0),
            (T(547862, new[] { 9.6, 14.5, 30.6, 36.5, 47.5, 31.4 }[k], 1.1).Speed(.6).Swell(.03, .6).Even(), .55, .02)), -19);
// A pull that runs along the rope from far away. The game plays it four times, each time nearer, and the last one is in the hand.
        book.Takes("rope_runs", 6, (k, d) => Rows(.7, (T(547862, new[] { 9.8, 14.8, 30.9, 36.8, 47.8, 31.6 }[k], .45).Speed(d.Between(1.05, 1.25)).Swell(.015, .3).Even(), 1, 0), (T(140695, new[] { .28, 4.5, 8.3 }[k % 3], .7).Speed(.6).Low(1100).Shape(t => Exp(-t * 7)).Even(), .8, .01)), -21);
                book.Takes("rope_burns", 3, (k, d) => Rows(1.3, (T(273530, .55 + 1.2 * k, .5).Speed(.8).Swell(.01, .3).Even(), 1, 0), (T(501012, .3 * k, .6).Speed(1.1).Even(), .8, .02), (T(483999, 0, .4).Strike().Speed(.7).Even(), .7, .2)), -15);
        book.Takes("grip", 4, (k, d) => Rows(1, (T(483999, 0, .3).Strike().Speed(1.1).Even(), 1, 0), (T(547862, new[] { 9.6, 14.5, 30.6, 36.5 }[k], .9).Speed(.9).Swell(.04, .5).Even(), .7, .06)), -18);
        // The first step of something else. Snow that is pressed much too slowly, by much too much; then, one after another, what it has instead of toes.
        var boots = new Lazy<double[][]>(() => Hits(451984, 12, 1, 60, .42, .55));
        book.Takes("first_step", 3, (k, d) =>
        {
            // It is set down, it takes the weight, and only then the snow gives way below it.
            var y = Dsp.New(4.4).Mix(boots.Value[k].Speed(.62).Low(3000).Even(), .02, .4).Mix(boots.Value[k + 3].Speed(.3).Low(3800).Swell(.12, .5).Even(), .55, 1).Mix(T(483985, 0, .4).Strike().Speed(.26).Low(170).Even(), .62, 1.25);
            double at = 1.95; for (int i = 0; i < 5; i++) { y.Mix(boots.Value[(k + 6 + i) % 12].Speed(.8 - .05 * i).Low(4200).Even(), at, .5 - .06 * i); at += .19 + .05 * i; } return y;
        }, -15);
    }

    private static void Dogs(Book book)
    {
        // Nine dogs behind a wall of snow and forty metres of storm.
        var plain = new Hall(1.6, 1.1, 1700, 1, .09, 5); var barks = new Lazy<double[][]>(() => Hits(555351, 14, 4, 88, .45, .45));
        double[] Far(double[] x) => plain.Around(new(x, x), .8, 1.4, .3).L.Low(2300).High(170);
        double[] One(int i, double voice) => barks.Value[i % barks.Value.Length].Speed(voice).Even();
        book.Takes("pack_barks", 9, (k, d) => { double voice = d.Between(.72, 1.12); var y = Dsp.New(1.9); double at = .02; for (int i = 0; i < 1 + k % 3; i++) { y.Mix(One(3 * k + i, voice * d.Between(.97, 1.03)), at, 1 - .15 * i); at += d.Between(.3, .5); } return Far(y); }, -19);
        // In the middle of a bark. It does not end, it is ended.
        book.Takes("pack_ends", 4, (k, d) => { double voice = d.Between(.8, 1); var y = Dsp.New(1.5).Mix(One(k, voice), .02, .9).Mix(One(k + 5, voice), .36, 1); var cry = T(160474, new[] { 6.6, 7.3, 7.9, 8.3 }[k], .34).Speed(.95).Even(); cry.Fade(.004, .018); return Far(y.Mix(cry, .74, 1)); }, -17);
        book.Takes("tug", 5, (k, d) => Rows(1, (T(172628, .1 * k, .5).Speed(.6).Low(1800).Swell(.02, .2).Even(), .5, .05), (T(231438, 103 + 4 * k, .6).Speed(.9).Even(), .8, 0), (T(501012, .3 * k, .4).Even(), .5, .1)), -19);
    }
}
