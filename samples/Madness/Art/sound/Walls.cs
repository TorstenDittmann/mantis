using static System.Math;
using static Tapes;

/// <summary>
/// The four histories in the walls. Everything in them is carved, so everything sounds of stone first: what moves grinds, what strikes is a mallet on rock,
/// and what dies runs out of the relief as sand. The real thing is under it, low and far, as if it came through the wall from the other side.
/// </summary>
static class Walls
{
    private static double[] T(int id, double from, double length) => Mono(id, from, length);
    private static double[] Swell(this double[] x, double up, double down) { double end = (double)x.Length / Dsp.Rate; return x.Shape(t => Dsp.Ease(t / up) * Dsp.Ease((end - t) / down)); }
    private static double[] Rows(double seconds, params (double[] X, double Gain, double At)[] parts) => Tapes.Rows(seconds, parts).Fade(0, Min(.3, .2 * seconds));
    // Where stone goes over stone without a pause, and where sand runs.
    private static readonly (int Id, double From, double Long)[] Drags = [(565110, 5.7, 1.4), (565110, 7.9, 2), (565110, 11.6, 2.4), (565110, 16.8, 1.5), (565110, 19.1, 2.6), (565110, 22.9, 2.4), (52603, 1.2, 5.6), (457529, 2.8, .9), (457529, 5.7, 1), (243699, .3, 2.6)];
    /// <summary>One pull of stone over stone. Slower is heavier.</summary>
    private static double[] Drag(int k, double speed) { var (id, from, length) = Drags[k % Drags.Length]; return T(id, from, length).High(60).Speed(speed).Even(0, .3); }
    private static double[] Sand(double from, double length, double speed) => T(326300, .5 + from, length).High(700).Speed(speed).Even(0, .3);
    /// <summary>A mallet on rock: the crack of it, and the block that takes it.</summary>
    private static double[] Blow(int k, double speed, double heavy)
    {
        var small = Hits(332163, 12, 0, 60, .5, .4); var big = Hits(268055, 9, 0, 18, .6, .45);
        return Rows(1.6, (small[k % small.Length].Speed(speed * 1.1).Even(), 1 - .5 * heavy, 0), (big[(k * 2 + 1) % big.Length].Speed(speed * .8).Even(), .4 + .6 * heavy, .002), (T(569502, 0, .9).Speed(speed * .55).Low(700).Even(), heavy, .003));
    }
    /// <summary>What the stroke of a chisel would leave if gold could ring: struck stone, and a bronze that goes on.</summary>
    private static double[] Ring(double note, double seconds, Dice d) { double hz = Dsp.Hz(note); var hit = Hits(332163, 12, 0, 60, .5, .4)[d.Pick(10)].High(400).Even(0, .02); return Dsp.Ring(hit[..Min(hit.Length, Dsp.Rate / 12)], seconds, [new(hz, seconds * .8, 1), new(hz * 2.76, seconds * .5, .45), new(hz * 5.4, seconds * .3, .22), new(hz * 1.004, seconds * .75, .6), new(hz * 8.9, seconds * .14, .1)]).Even(0, .1); }
    /// <summary>Waves that heave: each comes up slowly and falls back faster.</summary>
    private static double Heave(double t, double every, double late) { double u = (t / every + late) % 1; return .12 + .88 * Pow(u < .6 ? Dsp.Ease(u / .6) : Dsp.Ease((1 - u) / .4), 1.6); }
    private static Stereo Woven(double seconds, double blend, Action<Stereo> fill) { var s = new Stereo(seconds + blend); fill(s); return s.Weave(blend); }

    public static void Make(Book book) { Beds(book); Way(book); Wars(book); Others(book); }

    private static void Beds(Book book)
    {
        // The wall itself. Slabs that creep, never two alike, and grains that find their way down between them.
        book.Wide("wall_stone", d => Woven(24, 3, s =>
        {
            double at = 0; for (int k = 0; at < 25; k++) { double speed = d.Between(.34, .6); var x = Drag(d.Pick(10), speed); double long_ = (double)x.Length / Dsp.Rate; s.Add(x.Swell(long_ * .35, long_ * .4), at, d.Between(.4, 1), d.Between(-.8, .8)); at += d.Between(.6, 1.7); }
            for (int k = 0; k < 16; k++) s.Add(Sand(d.Between(0, 1), 1.6, d.Between(.8, 1.4)).Swell(.4, .7), d.Between(0, 24), d.Between(.1, .3), d.Between(-1, 1));
        }), -23, 4);
        // A sea that is a relief: the heave of it is boulders, and only in the troughs does one hear that there was water.
        book.Wide("wall_sea", d => Woven(27, 3, s =>
        {
            for (int side = 0; side < 3; side++) { double late = side * .37; double every = new[] { 9.0, 6.75, 13.5 }[side]; var y = Dsp.New(30); double at = -.5; for (int k = 0; at < 29; k++) { var x = (k % 3 == 0 ? T(513236, .1, 2.6).Speed(.36) : Drag(k * 3 + side, .3)).Low(1500).Even(0, .3); y.Mix(x.Swell(.8, 1.2), Max(0, at), d.Between(.6, 1)); at += d.Between(1.6, 2.6); } s.Add(y.Shape(t => Heave(t, every, late)), 0, .8, new[] { -.7, .7, 0 }[side]); }
            var water = Wide(279048, 60, 30).Each(x => x.Low(1100).Even(0, 1)); s.Add(water.Each(x => x.Shape(t => Heave(t, 13.5, .5))), 0, .45); var deep = T(193822, 30, 30).Low(190).Even(0, 1); s.Add(((double[])deep.Clone()).Shape(t => Heave(t, 9, 0)), 0, .55, -.6).Add(deep.Shape(t => Heave(t, 6.75, .37)), 0, .55, .6);
            for (int k = 0; k < 9; k++) s.Add(Sand(d.Between(0, .8), 2, .7).Swell(.8, 1.2), 3 * k + d.Between(0, 2), .16, d.Between(-1, 1));
        }), -21, 4);
        // The land goes down, and the water with it.
        book.Wide("wall_sinks", d => Woven(18, 3, s =>
        {
            for (int n = 0; n < 3; n++) { int k = n; s.Add(Slice(T(620195, .1, 3.6).Speed(.17), 0, 21).Low(900).Even(0, 1).Shape(t => Heave(t, new[] { 4.5, 6, 3.6 }[k], .3 * k)), 0, .7, .8 * (k - 1)); } var fall = T(251401, .2, 9).Speed(.42).Low(500); s.Add(Slice(fall, 0, 21).Even(0, 1), 0, .5);
            double at = 0; for (int k = 0; at < 20; k++) { s.Add(Drag(d.Pick(10), d.Between(.26, .42)).Swell(.5, 1), at, d.Between(.5, 1), d.Between(-1, 1)); at += d.Between(.5, 1.3); }
            for (int k = 0; k < 9; k++) s.Add(Blow(k, d.Between(.28, .42), 1).Low(1600), 2 * k + d.Between(0, 1.4), d.Between(.6, 1.3), d.Between(-.9, .9));
        }), -19, 4);
        // A sky of cut lines. The wind catches in each of them, and what it takes along is stone dust.
        book.Wide("wall_sky", d => Woven(24, 4, s =>
        {
            s.Add(T(234537, 8, 28).High(140).Even(0, 1), 0, .8, -.6).Add(T(234537, 4, 28).Speed(1.12).High(170).Even(0, 1), 0, .7, .6);
            for (int k = 0; k < 11; k++) { double note = Pipes.Home + 12 + new[] { 0, 7.2, 4.8, 14.4 }[d.Pick(4)]; double l = d.Between(3, 5); s.Add(Pipes.Play(Pipes.Bamboo.Read(), 59.9, l, t => note + .4 * Sin(t * .9), d.Unit()).Low(2400).Even(0, .5).Swell(l * .45, l * .5), d.Between(0, 23), .16, d.Between(-1, 1)); }
            for (int k = 0; k < 20; k++) s.Add(Sand(d.Between(0, 1.2), 1.4, d.Between(.8, 1.3)).Swell(.5, .6), d.Between(0, 25), d.Between(.1, .35), d.Between(-1, 1));
        }), -22, 4);
        // Before the gate there is nothing but the size of the place.
        book.Wide("wall_still", d => Woven(22, 4, s => { s.Add(T(193822, 60, 27).Low(110).Even(0, 1), 0, 1); for (int k = 0; k < 7; k++) s.Add(Sand(d.Between(0, 1), 1.6, .7).Low(3500).Swell(.7, 1), 3.3 * k + d.Between(0, 2), .10, d.Between(-1, 1)); }), -30, 4);
        // The great slab goes down. This is what the player hears while it does: too heavy to stop, and it catches on its own frame.
        book.Bed("wall_gate", 1, d => { var y = Dsp.New(10); for (int k = 0; k < 7; k++) y.Mix(Drag(6 + k % 4, .24 + .05 * (k % 3)).Swell(.25, .7), k * 1.35, 1); for (int k = 0; k < 5; k++) y.Mix(T(513236, .2, 2.4).Speed(.27).Low(300).Even(0, .4), k * 1.8, 1); for (int k = 0; k < 14; k++) y.Mix(Blow(k, d.Between(.35, .55), .7).Low(1300), d.Between(0, 8.4), d.Between(.1, .4)); return new Stereo(y, new double[y.Length]).Weave(1.4).L; }, -15, 4);
        // Under the city: what drips has dripped into the same hole for a very long time, and two great discs turn on each other.
        book.Wide("wall_tunnel", d => Woven(24, 3, s =>
        {
            s.Add(Wide(438826, 2, 28).Each(x => x.High(150).Speed(.8).Even(0, 1)), 0, .5); s.Add(T(193822, 60, 28).Low(130).Even(0, 1), 0, .22);
            for (int k = 0; k < 8; k++) { double side = k % 2 == 0 ? -.75 : .75; s.Add((k % 2 == 0 ? T(513236, .1, 2.6).Speed(.4) : Drag(6, .55)).Low(1800).Even(0, .3).Swell(1.4, 1.8), k * 3, .55, side); }
        }), -24, 4);
        // Snow that is sand on stone. It is so thin that one hears one's own breath above it.
        book.Wide("wall_snow", d => Woven(22, 3, s => { for (int k = 0; k < 46; k++) { double l = d.Between(1, 2.2); s.Add(Sand(d.Between(0, .6), l, d.Between(1, 1.6)).High(1400).Swell(l * .4, l * .5), d.Between(0, 23), d.Between(.1, .6), d.Between(-1, 1)); } s.Add(T(199325, .3, 5.8).High(900).Speed(.7).Even(0, .5).Swell(1, 1.5), 4, .3, -.4).Add(T(199325, .8, 5.4).High(900).Speed(.62).Even(0, .5).Swell(1, 1.5), 14, .3, .5); }), -31, 4);
        // The fall between the stars. Nothing is there to make a sound, so it is only the speed, felt in the stone.
        book.Wide("wall_fall", d => Woven(18, 3, s => { s.Add(T(234537, 10, 28).Speed(1.3).High(260).Even(0, 1).Shape(t => Heave(t, 5.25, 0)), 0, .5, -.6).Add(T(234537, 12, 32).Speed(1.45).High(260).Even(0, 1).Shape(t => Heave(t, 7, .5)), 0, .45, .6); for (int k = 0; k < 9; k++) s.Add(Sand(d.Between(0, .6), 2.2, d.Between(1, 1.5)).Swell(.9, .9), k * 2.2, .5, d.Between(-1, 1)); for (int k = 0; k < 8; k++) s.Add(Drag(k, .7).High(300).Swell(.8, .8), k * 2.5, .35, d.Between(-1, 1)); }), -22, 4);
    }

    private static void Way(Book book)
    {
        var stone = new Hall(2.4, 1.2, 2600);
        double[] Far(double[] x, double wet) => Pipes.Mono(stone.Around(new Stereo((double)x.Length / Dsp.Rate).Add(x, 0), wet, 2.6));
        // The figures begin to move. One tick of a chisel, then others, and sand that they lose by it.
        book.Takes("wall_stirs", 3, (k, d) => { var y = Dsp.New(4.5); double at = 0; for (int i = 0; i < 9; i++) { y.Mix(Blow(i * 3 + k, d.Between(1.1, 1.5), .1), at, .15 + .07 * i); at += .75 * Pow(.86, i) * d.Between(.8, 1.2); } return y.Mix(Sand(.1, 2.4, .8).Swell(1.4, 1.2), .8, .5).Mix(Drag(4 + k, .4).Swell(1.5, 1.4), 1.1, .7); }, -17);
        // The wall opens, over the three seconds that the eyes need to go through it.
        book.Takes("wall_opens", 2, (k, d) => { var y = Dsp.New(6.4); for (int i = 0; i < 6; i++) y.Mix(Drag(6 + (i + k) % 4, .5 - .05 * i).Swell(.5, 1), .55 * i, .35 + .13 * i); y.Mix(T(513236, 0, 2.8).Speed(.5).Low(700).Even(0, .4).Swell(2.5, 1.4), .3, 1).Mix(T(620195, 0, 3.7).Speed(.75).Low(1600).Swell(.6, 2).Even(0, .4), 2.7, .8).Mix(Sand(0, 2.8, .7).Swell(1.5, 2), 2, .5); return y.Mix(Blow(3 + k, .5, 1), 2.7, .9); }, -13, 5);
        book.Takes("wall_closes", 2, (k, d) => { var y = Dsp.New(4.6); for (int i = 0; i < 4; i++) y.Mix(Drag(6 + i, .42 + .08 * i).Swell(.6, .5), .42 * i, 1 - .1 * i); return Far(y.Mix(Blow(5 + k, .42, 1), 2.15, 1.5).Mix(Sand(.2, 2, .9).Swell(.1, 1.7), 2.3, .5).Fade(0, .5), .35); }, -14, 5);
    }

    private static void Wars(Book book)
    {
        var sea = new Hall(3.4, 1.6, 700); double[] Under(double[] x, double wet) => Pipes.Mono(sea.Around(new Stereo((double)x.Length / Dsp.Rate).Add(x, 0), wet, 3.2));
        // Somewhere else in the war something falls.
        book.Takes("wall_far", 7, (k, d) => Under(Rows(1.8, (Blow(k, d.Between(.3, .42), 1).Low(420), 1, 0), (T(258195, 0, 1.6).Speed(.5).Low(200).Even(), .7, 0)), 1.1), -20);
        // An arm draws back: that is the second in which it can be cut. It tightens, so the pitch goes up.
        book.Takes("wall_curls", 5, (k, d) => { var x = Drag(k * 2 + 1, .5); double l = (double)x.Length / Dsp.Rate; return Pipes.Play(x, 0, 1.06, t => -2 + 9 * Dsp.Ease(t / 1.05), .1).Even().Mix(Pipes.Play(Pipes.Trunk.Read(), 0, 1.06, t => -20 + 8 * t).Low(900).Even(), 0, .55).Shape(t => .15 + .85 * Pow(t / 1.06, 1.3)).Fade(.03, .03); }, -13);
        // And lets go: a rope as thick as a house, which is stone.
        book.Takes("wall_lashes", 6, (k, d) => Rows(1.8, (T(422512, 0, .35).Speed(d.Between(.36, .46)).Even(), .9, 0), (Drag(k + 2, 1.5).Swell(.02, .2), .5, 0), (Blow(k, d.Between(.5, .62), .9), 1.2, .24), (T(620195, .1, 2).Speed(.9).Swell(.01, 1.2).Even(), .45, .26), (Sand(.3, 1.1, 1.1).Swell(.02, .8), .3, .3)).Shape(t => Exp(-Max(0, t - .5) * 2.2)).Drive(1.15), -10, 5);
        // The disturbance goes in, and nothing comes back: matter closes over it.
        book.Takes("wall_closes_over", 4, (k, d) => Rows(1.1, (Drag(k + 3, .9).Swell(.02, .5), .8, .05), (T(217328, .08, .7).Speed(.45).Low(700).Even(), 1, 0), (Sand(.2, .7, .8).Swell(.05, .5), .35, .1)), -17);
        // Cut: the arm cracks through, and falls in pieces.
        book.Takes("wall_cuts", 5, (k, d) => { var y = Rows(2.6, (Blow(k + 1, d.Between(.75, .9), .5), 1.2, 0), (T(569503, 0, .5).Speed(.7).Even(), .8, .01), (Sand(.1, 1.7, 1).Swell(.02, 1.3), .5, .06)); for (int i = 0; i < 5; i++) y.Mix(Blow(i + k, d.Between(.8, 1.3), .3), .35 + .22 * i + d.Between(0, .1), .35 * Pow(.8, i)); return y; }, -11, 5);
        // The five points of the star. One stands on the note of the game, and each of the others on the next step of the old scale.
        for (int n = 0; n < 5; n++) { double note = Pipes.Home + 12 + new[] { 0, 4.8, 7.2, 12, 16.8 }[n]; int row = n; book.Takes($"wall_point{n + 1}", 2, (k, d) => Rows(2.8, (Ring(note, 2.6, d), 1, 0), (Pipes.Play(Pipes.Bamboo.Read(), 59.9, 1.4, t => note, d.Unit()).Even().Swell(.05, 1), .35, .02), (Blow(row + k, 1.3, .1), .5, 0)), -18); }
        // It closes: all five at once, and what they close on is unmade.
        book.Takes("wall_star", 3, (k, d) => { var y = Dsp.New(5); foreach (double step in new[] { 0, 4.8, 7.2, 12, 16.8 }) y.Mix(Ring(Pipes.Home + step, 4.2, d), d.Between(0, .012), .5); return y.Mix(T(258195, 0, 2.4).Speed(.6).High(45).Even(), 0, .8).Mix(Blow(k, .42, 1), .004, 1.2).Mix(T(162363, 0, .4).Speed(.7).Low(2000).Even(), 0, .7).Mix(Sand(0, 2.9, .75).Swell(.05, 3), .15, .5).Shape(t => .12 + .88 * Exp(-Max(0, t - .35) * 1.9)).Drive(1.15).Fade(0, .8); }, -9, 5);
        // What does not belong here goes out of the world: first the blow, then the figure runs out of the relief as sand, and for a long time.
        book.Takes("wall_banished", 4, (k, d) => { var y = Dsp.New(6.5); y.Mix(Blow(k, .5, 1), 0, 1.1).Mix(T(620195, 0, 3.7).Speed(.8).Swell(.01, 3).Even(0, .2), .05, .8).Mix(Pipes.Play(Pipes.Trunk.Read(), 0, 2.4, t => -8 - 9 * t).Even().Swell(.03, 1.6), .02, .5); for (int i = 0; i < 4; i++) y.Mix(Sand(.2 * i, 2.3, .8 + .1 * i).Swell(.5, 2), .3 + .9 * i, .7 - .13 * i); return y.High(50); }, -13, 5);
        // Through it, as if there was nothing: the shot comes out behind it.
        book.Takes("wall_through", 4, (k, d) => Rows(1.3, (T(422512, .02, .33).Speed(d.Between(.5, .65)).Even(), .8, 0), (Sand(.3, .8, 1.3).Swell(.03, .6), .7, .03), (Pipes.Play(Pipes.Bamboo.Read(), 59.9, .8, t => 80 - 9 * t).Even().Swell(.05, .5), .3, .02)), -17);
        // The winged ones: slates that beat. A swarm of them in the height, and one that comes down.
        double[] Slates(Dice d, double seconds, Func<double, double> rate) { var hits = Hits(544394, 1, 0, .7, .1, .3).Concat(Hits(544392, 1, 0, .6, .1, .3)).Concat(Hits(544387, 1, 0, .6, .1, .3)).ToArray(); var y = Dsp.New(seconds + .3); for (double t = 0; t < seconds; t += 1 / rate(t) * d.Between(.85, 1.15)) y.Mix(hits[d.Pick(hits.Length)].Speed(d.Between(1.1, 1.7)).High(350).Even(0, .03), t, d.Between(.4, 1)); return y; }
        book.Takes("wall_swarm", 3, (k, d) => Under(Slates(d, 3.4, t => 30).Mix(Slates(d, 3.2, t => 23), .1).Shape(t => Dsp.Ease(t / 1.2) * Dsp.Ease((3.7 - t) / 1.4)).Low(4200), .5), -17);
        book.Takes("wall_dives", 6, (k, d) => { var y = Slates(d, 1.7, t => 14 + 17 * t); return y.Shape(t => .2 + .8 * t / 1.7).Mix(T(422512, 0, .35).Speed(.3).Even().Swell(.4, .2), .7, .8).Mix(Pipes.Play(Pipes.Trunk.Read(), 0, 1.8, t => 10 - 7 * t * t).High(200).Even().Swell(.8, .3), 0, .6).Fade(.05, .2); }, -13);
        // One of the player's own is taken: a call that is torn out of the scale and carried up.
        book.Takes("wall_taken", 4, (k, d) => Rows(2.2, (Blow(k, .8, .5), .8, 0), (Pipes.Play(Pipes.Jar.Read(), 42.4, 1.9, t => Pipes.Home + 5 + 5 * t + 1.2 * Sin(26 * t), d.Unit()).Even().Swell(.03, 1.3), 1, .06), (Slates(d, 1.4, t => 20).Swell(.05, .9), .4, .1)), -14);
        // A head of stone comes off. Nobody calls here any more, and one hears it fall.
        book.Takes("wall_headless", 4, (k, d) => { var y = Rows(3, (Blow(k + 2, .66, .8), 1.2, 0), (T(569503, 0, .7).Speed(.6).Even(), .7, .01)); double at = .75; for (int i = 0; i < 4; i++) { y.Mix(Blow(i + k, .8 + .05 * i, .6), at, .6 * Pow(.55, i)); at += .34 * Pow(.7, i); } return y.Mix(Sand(.4, 1.6, .8).Swell(.1, 1.2), .2, .35); }, -12, 5);
        // The city loses another wall. The new land comes down on whoever swims under it.
        book.Takes("wall_tears", 4, (k, d) => Under(Rows(3.4, (T(620195, 0, 3.6).Speed(.62).Swell(.05, 2).Even(), 1, 0), (Drag(6 + k, .34).Swell(.1, 1.2), .9, 0), (Blow(k, .45, 1), .8, .3), (Blow(k + 4, .52, 1), .6, .9)), .5), -14);
        book.Takes("wall_slab", 5, (k, d) => Rows(2, (Blow(k, d.Between(.4, .5), 1), 1.2, 0), (Drag(k, .5).Swell(.01, .9), .5, .04), (Sand(.4, 1, .8).Swell(.02, .8), .3, .08)), -11, 5);
        // They grow again. It sounds like something that one winds up.
        book.Takes("wall_regrows", 3, (k, d) => { var y = Dsp.New(1.7); for (int i = 0; i < 11; i++) y.Mix(Blow(i + k, 1 + .05 * i, .15), .13 * i, .3 + .04 * i); return y.Mix(Drag(k + 4, .6).Swell(.6, .4), 0, .9); }, -20);
        // It comes down on the city from above.
        book.Takes("wall_arrives", 3, (k, d) => Under(Rows(4.6, (Pipes.Play(Pipes.Trunk.Read(), 0, 4, t => -14 - 4 * Dsp.Ease(t / 3.4) + .3 * Sin(9 * t)).Even().Swell(1.4, 1.4), 1, 0), (Drag(6, .3).Swell(1.2, 2), .9, .1), (T(513236, 0, 2.8).Speed(.6).Low(500).Even().Swell(1.2, 1.5), .9, .2)), .7), -13);
        // The gate is down. The blow of it goes through the whole mountain, and after it there is nothing for a while.
        book.Takes("wall_shut", 2, (k, d) => Pipes.Mono(new Hall(5.5, 2.4, 1500, 1.4).Around(new Stereo(3.4).Add(Rows(3.2, (T(162363, 0, .5).Speed(.5).Low(900).Even(), .9, 0), (T(258195, 0, 2.6).Speed(.4).Even(), 1, 0), (Blow(1 + k, .3, 1), 1.3, .004), (Blow(4 + k, .36, 1), .7, .11), (T(620195, 0, 3.7).Speed(.9).Swell(.02, 2.6).Even(), .35, .15)).Drive(1.15), 0), .5, 6)), -8, 5);
        // From the other side. It is one of them, with what it has for a hand, and the slab is so thick that only the lowest part of it comes through.
        book.Takes("wall_knock", 5, (k, d) => Pipes.Mono(new Hall(3.2, 2, 500, 1.2).Around(new Stereo(1.4).Add(Rows(1.3, (Blow(k, d.Between(.44, .5), 1).Low(360), 1, 0), (T(481105, new[] { 1.02, 11.18, 19.3 }[k % 3], .2).Speed(.4).Low(260).Even(), .5, .004)), 0), .35, 3)), -16, 4);
        // A group of them calls out of the dark, each for itself, and no two in the same time.
        book.Takes("wall_afraid", 3, (k, d) => { var s = new Stereo(5.5); for (int i = 0; i < 7; i++) { var tape = i % 2 == 0 ? Pipes.Bamboo : Pipes.Jar; s.Add(Pipes.Call(tape.Read(), tape.Note, Pipes.Home + (i % 3 == 0 ? 0 : 4.8), Pipes.Old, d, d.Between(.8, 1.15), .05, .35, .35, .5, .05).Even(0, .3), .1 + i * .42 + d.Between(0, .3), d.Between(.4, .9)); } return Pipes.Mono(new Hall(3.8, 1.9, 1900).Around(s, .8, 3.4, .5)); }, -20);
    }

    private static void Others(Book book)
    {
        // The coming. Gold strokes in the rock that ring when they go past.
        book.Takes("wall_stroke", 8, (k, d) => { double note = Pipes.Home + 12 + new[] { 0, 7.2, 4.8, 12, 16.8, 19.2, 9.6, 24 }[k]; return Rows(2.4, (Ring(note, 2.2, d).Shape(t => Dsp.Ease(t / .22)), 1, 0), (Sand(.3, .7, 1.4).Swell(.25, .4), .5, 0), (T(422512, 0, .35).Speed(.6).High(300).Even().Swell(.15, .2), .3, .05)); }, -20);
        book.Takes("wall_rock_passes", 4, (k, d) => Pipes.Play(T(513236, .1, 2.6).Mix(Drag(k + 6, 1).Even(), 0, .8), 0, 2.1, t => -3 - 8 * Dsp.Ease((t - .7) / .7), .1 * k).Even().Shape(t => Exp(-Pow((t - 1) / .42, 2))).Fade(.05, .2), -13);
        book.Takes("wall_shatters", 5, (k, d) => { var y = Rows(2.8, (Blow(k, .7, .9), 1.2, 0), (T(620195, 0, 2.6).Speed(1.1).Swell(.01, 1.8).Even(), .6, .02), (Sand(.2, 1.8, 1).Swell(.05, 1.4), .5, .1)); for (int i = 0; i < 6; i++) y.Mix(Blow(i + k, d.Between(.9, 1.5), .2), .15 + .2 * i + d.Between(0, .1), .3 * Pow(.82, i)); return y; }, -10, 5);
        // To burn is to be worn down here: the surface goes off as grit.
        book.Takes("wall_burns", 3, (k, d) => Rows(2.4, (T(184889, 1 + 1.3 * k, 1.6).Speed(.7).Low(5000).Even().Swell(.2, 1.4), .5, 0), (Sand(.1, 2, .9).Swell(.1, 1.5), 1, 0), (T(450835, .6, 1.8).Speed(.6).Even().Swell(.05, 1.2), .6, 0)), -15);
        // Clay is what everything begins as: it is wet, and there is grit in it.
        book.Takes("wall_kneads", 6, (k, d) => Rows(1.1, (T(new[] { 589661, 589664, 589777, 589805 }[k % 4], 0, .7).Speed(d.Between(.45, .6)).Even().Swell(.05, .4), 1, 0), (Drag(k, .8).Swell(.2, .5), .45, 0), (T(217328, .08, .6).Speed(.5).Low(900).Even(), .4, .05)), -18);
        book.Takes("wall_sets", 4, (k, d) => Rows(2.2, (Drag(6 + k, .6).Swell(.1, .3)[..(int)(.8 * Dsp.Rate)].Fade(.05, .05), .8, 0), (Blow(k, .5, 1), 1.2, .72), (Sand(.4, 1, 1).Swell(.02, .8), .3, .76)), -13);
        book.Takes("wall_slips", 3, (k, d) => Rows(2.4, (Drag(k + 7, .9).Swell(.05, .4), 1, 0), (Blow(k + 2, .6, 1), 1, .55), (Blow(k + 5, .75, .6), .5, .95), (Sand(.1, 1.5, 1).Swell(.05, 1), .4, .4)), -13);
        // It is taught a form, and keeps it.
        book.Takes("wall_shaped", 3, (k, d) => Rows(3, (Ring(Pipes.Home, 2.4, d), .7, .1), (Ring(Pipes.Home + 7.2, 2.2, d), .5, .28), (T(589664, 0, .7).Speed(.45).Even(), .7, 0), (Blow(k, .8, .4), .6, .1)), -16);
        // The hot spring: first a knock in the ground, then boiling water that has stones in it.
        book.Takes("wall_boils", 3, (k, d) => { var y = Dsp.New(5); y.Mix(T(new[] { 456806, 352904, 540301 }[k], 1, 5).Speed(.8).Even(0, .5).Swell(.25, 2), 0, 1).Mix(T(631770, 22.5, 4.5).Even(0, .5).Swell(.2, 2), 0, .7); for (int i = 0; i < 16; i++) y.Mix(Blow(i, d.Between(.8, 1.5), .3), .1 + d.Between(0, 2.8), d.Between(.1, .4)); return y.Fade(0, 1); }, -13);
        // The cold. A gust is announced: far away sand begins to run over a wall.
        book.Takes("wall_gust", 3, (k, d) => { var y = Dsp.New(8.5); for (int i = 0; i < 7; i++) y.Mix(Sand(d.Between(0, .6), 2.2, d.Between(.7, 1)).High(900).Swell(1, 1), i * .95, .3 + .7 * Sin(PI * (i + 1) / 8)); return y.Mix(T(234537, 10 + 6 * k, 8.4).High(180).Even(0, 1).Swell(2.6, 3), 0, .8); }, -17);
        // A flame that is carved goes out as a pinch of dust, and comes back as a stroke of gold.
        book.Takes("wall_snuffs", 4, (k, d) => Rows(1.1, (T(422621, 1 + .15 * k, .6).Swell(.02, .4).Even(), .7, 0), (Sand(.5, .8, 1.3).Swell(.02, .6), 1, .02), (Blow(k, 1.4, .05), .25, 0)), -20);
        book.Takes("wall_kindles", 4, (k, d) => Rows(2.2, (Blow(k, 1.3, .1), .5, 0), (Ring(Pipes.Home + 24 + new[] { 0, 7.2, 4.8, 12 }[k], 1.8, d), .5, .01), (T(450835, .6, 1.8).Speed(.8).Low(3000).Even().Swell(.15, 1.2), .7, .03)), -21);
        // One lies down and does not get up. It takes no time, and it is not loud.
        book.Takes("wall_lies", 4, (k, d) => Rows(2, (Drag(k, .7).Swell(.2, .5), .5, 0), (Blow(k + 3, .6, .7).Low(1500), .9, .42), (Sand(.4, 1.3, .8).Swell(.1, 1), .4, .5)), -19);
        // Something is in the dark that was never carved. So it is the one thing here that has no stone in it.
        book.Takes("wall_dread", 3, (k, d) => Pipes.Mono(new Hall(4.5, 2.2, 700, 1.4).Around(new Stereo(4).Add(Pipes.Play(Pipes.Trunk.Read(), 0, 3.8, t => -19 - 1.6 * Dsp.Ease(t / 3) + .25 * Sin(4.4 * t), .2 * k).Low(500).Even(0, .5).Swell(1.3, 1.6), 0).Add(T(new[] { 456806, 352904, 540301 }[k], 2, 3.8).Speed(.5).Low(700).Even(0, .5).Swell(1.5, 1.2), .2, .45), .8, 4)), -19);
    }
}
