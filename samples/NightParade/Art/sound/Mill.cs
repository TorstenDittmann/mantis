using static System.Math;
using static Tapes;

/// <summary>The wheel at the pond, and people who get up from a long table.</summary>
static class Mill
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // Wood that is older than whoever turns it. A blade takes the weight: a knock deep in the post, and the arm answers.
        double[] arms = [.85, 3.85, 5.2, 7.15, 8.0, 9.45, 10.15, 11.35, 12.6]; var knock = Hits(554732, 16, 1, 50, .5, .45); var drum = Hits(371857, 10, 0, 29.4, 1.5, 2.2);
        book.Takes("wheel_blade", 8, (k, d) => Rows(1.5, (((double[])knock[k * 2 % knock.Length].Clone()).Speed(d.Between(.42, .47)).High(70).Low(2600).Shape(t => Exp(-7 * t)).Even(), 1, 0),
            (((double[])drum[k % drum.Length].Clone()).Strike(.12).Speed(.7).Low(500).Shape(t => Exp(-6 * t)).Even(), .5, 0), (T(509536, arms[k], .85).Speed(d.Between(.6, .72)).High(120).Low(4200).Fade(.08, .3).Even(), .34, .16)), -17);
        // Once in a turn the axle turns in its bed, dry.
        book.Takes("wheel_axle", 4, (k, d) => Rows(3.2, (T(509536, new[] { 11.4, 12.6, 5.1, 9.9 }[k], 1.9).Speed(d.Between(.5, .56)).High(90).Low(3200).Fade(.15, .5).Even(), 1, 0), (T(567536, new[] { 7.5, 9.0, 4.2, 13.7 }[k], 1).Speed(.6).High(150).Low(2600).Fade(.05, .3).Even(), .4, .5)), -19);
        // What a blade lifts, and what it lets fall again.
        var slaps = Hits(207371, 12, 0, 28.5, 1.4, .7); book.Takes("wheel_water", 7, (k, d) => Rows(1.7, (slaps[(k * 3 + 1) % slaps.Length].Speed(d.Between(.5, .6)).Low(3800).Even(), .8, 0), (T(263583, 3 + 9.3 * k, 1.6).High(180).Low(7000).Swell(.25, .8).Even(), .55, .1)), -24);
        book.Bed("bed_wheel", 1, d => { var x = T(263583, 12, 33).High(120).Low(7500); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -26, 2);

        // The wrong way round. The arms bend against their grain, and the axle climbs in its bed: slower and deeper than it ever sounds by itself.
        var rope = T(596513); book.Takes("wheel_back", 6, (k, d) => Rows(2.4, (T(509536, arms[(k * 2 + 1) % arms.Length], .95).Speed(d.Between(.4, .46)).High(60).Low(3000).Swell(.35, .8).Even(), 1, 0), (T(567536, new[] { 7.5, 9.0, 4.2, 13.7 }[k % 4], 1).Speed(.44).High(80).Low(2200).Swell(.4, .9).Even(), .7, .12),
            (((double[])knock[(k * 2 + 1) % knock.Length].Clone()).Speed(.32).High(45).Low(1200).Shape(t => Exp(-5 * t)).Even(), .8, .05), (((double[])rope.Clone())[..Min(rope.Length, Dsp.Rate)].Speed(.7).High(200).Low(4000).Even(), .3, .3)), -15, 5);
        // A pond that has been held up all summer and is let go.
        book.Takes("flood", 2, (k, d) => Rows(4, (T(442773, 0, 1.6).Speed(.5 + .05 * k).High(40).Low(2600).Even(), 1, .1), (((double[])drum[k].Clone()).Strike(.12).Speed(.4).Low(220).Even(), .9, .08), (T(263583, 24 + 11 * k, 2.3).Speed(.7).High(50).Low(1400).Swell(.4, 2.2).Even(), .4, .3), (slaps[(k * 5 + 2) % slaps.Length].Speed(.42).Low(2200).Even(), .5, .9)), -16, 5);
        book.Bed("bed_flood", 1, d => { var x = T(263583, 2, 23).Speed(.7).High(60).Low(2600); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -22, 2);
        // Oak into oak: the head of the wedge, the post that carries it down to the stones, and what it has split. Then the wheel wants to go on and can not.
        book.Takes("wedge", 4, (k, d) => Rows(1.5, (((double[])knock[(k * 3 + 2) % knock.Length].Clone()).Speed(d.Between(.55, .62)).High(70).Fade(.004, .1).Even(), .8, 0), (((double[])drum[(k * 2 + 1) % drum.Length].Clone()).Strike(.12).Speed(.6).Low(420).Shape(t => Exp(-5 * t)).Even(), .8, 0), (T(109359, new[] { .0, .3, .52, .78 }[k], .2).Speed(.6).Even(), .45, .02), (slaps[k].Speed(.7).Even(), .3, .06)), -15, 5);
        book.Takes("wheel_jam", 2, (k, d) => Rows(3.6, (T(509536, arms[k + 3], .8).Speed(.62).High(90).Low(4500).Shape(t => .4 + 1.8 * t).Fade(.05, .02).Even(), .8, 0), (T(569687 + k, 0, 1.4).Speed(.7).Even(), .9, .42), (((double[])drum[k + 4].Clone()).Strike(.12).Speed(.42).Low(300).Even(), 1, .44), (((double[])knock[k + 5].Clone()).Speed(.33).High(45).Even(), 1, .44), (T(263583, 40, 2.6).High(150).Low(6000).Swell(.1, 2).Even(), .5, .6)), -13, 5);

        // One frog, once. Who sits at the pond hears how many there still are.
        double[] quak = [0, .385, .955], tree = [31.72, 32.99, 34.10, 35.80, 36.69, 37.76]; book.Takes("frog", 12, (k, d) => k > 5 ? T(633207, tree[k - 6], .24).High(700).Low(7000).Fade(.012, .09).Even() : T(361117, quak[k % 3], .385).Speed(k < 3 ? d.Between(.8, .86) : d.Between(.94, 1.0)).High(180).Fade(.01, .04).Even(), -18);
        // An otter with the end of a cucumber: small teeth, wet, in a hurry.
        double[] bites = [.1, .68, 1.36, 2.05], crisp = [3.4, 5.0, 6.6, 7.8]; book.Takes("chew", 6, (k, d) => Rows(.75, (T(412310, bites[k % 4], .45).Speed(d.Between(1.2, 1.4)).High(220).Even(), .7, 0), (T(446493, crisp[k % 4] - .05, .3).Speed(1.25).High(300).Fade(.01, .06).Even(), .8, .02), (T(446493, crisp[(k + 1) % 4] - .05, .3).Speed(1.4).High(300).Fade(.01, .06).Even(), .55, .24)), -24);
        // One person with a broom, slowly, and between two strokes one hears that there is nobody else. The last stroke is not finished.
        double[] sweeps = [6.0, 7.1, 8.3, 9.4, 13.5, 14.7]; book.Takes("last_broom", 1, (k, d) =>
        {
            var y = Dsp.New(19); double at = .1; for (int i = 0; i < 9; i++) { y.Mix(T(490877, sweeps[(i * 5 + 1) % 6], i == 8 ? .5 : .95).Speed(d.Between(.76, .84)).High(300).Low(8000).Fade(.14, .3).Even(), at, i == 8 ? .5 : d.Between(.75, 1)); at += i is 3 or 7 ? d.Between(2.7, 3.2) : d.Between(1.45, 1.75); }
            return y;
        }, -27);

        // The kappa in a fight. Bare wet feet, a bowl of water on its head that answers to every step, and before each of its blows a sound of its own.
        (int, double)[] soles = [(166975, .01), (166977, .01), (166970, .02), (166976, .07), (570787, .54)]; double[] Sole(int k, double speed) => T(soles[k % 5].Item1, soles[k % 5].Item2, .5).Speed(speed).High(90).Even();
        book.Takes("kappa_foot", 8, (k, d) => Rows(.6, (Sole(k, d.Between(.72, .86)), 1, 0), (((double[])drum[k % drum.Length].Clone()).Strike(.05).Speed(1.1).Low(300).Shape(t => Exp(-16 * t)).Even(), .3, 0)), -20);
        // A dog that wants to get at something rakes its claws over lacquered bars: three or four clicks, and the drag between them. On cedar bark it is rough and has no clicks.
        double[] rake = [.28, .68, 1.07, .28, .68, 1.07], drag = [1.9, 2.42, 6.35, 7.0, 8.1, 9.3], paws = [.48, .87, 1.18, 1.62, 1.98, 2.36];
        book.Takes("claws", 6, (k, d) => Dsp.New(.62).Mix(T(584652, rake[k], .4).Speed(k < 3 ? 1.02 : .88).High(180).Low(8500).Fade(.004, .1).Even(), 0, 1).Mix(T(611116, drag[k], .46).High(700).Low(7500).Fade(.02, .14).Even(), .015, .3), -24);
        book.Takes("claws_bark", 6, (k, d) => Dsp.New(.62).Mix(T(625281, paws[k], .36).Speed(.8).High(170).Low(6000).Fade(.008, .12).Even(), 0, 1).Mix(T(497921, 2.5 + .33 * k, .42).Speed(d.Between(.75, .9)).High(300).Low(5000).Fade(.05, .2).Even(), 0, .55), -22);
        // The cats of Momiji: one that asks, in six ways, one that hisses, and one that purrs with every breath, in and out. "purr" may be called all the time, a new breath begins when the last one ends.
        (int Tape, double At, double Long)[] asks = [(476485, .13, .82), (476489, .18, .84), (476488, .24, .82), (476484, .12, 1), (476483, .30, .84), (476482, .23, .98)];
        book.Takes("meow", 6, (k, d) => T(asks[k].Tape, asks[k].At, asks[k].Long).High(280).Low(8500).Fade(.012, .09), -23);
        book.Takes("hiss", 3, (k, d) => (k == 1 ? T(532226, 7.36, .75) : T(532225, 2.24, .68)).Speed(k == 2 ? .9 : 1).High(350).Low(9000).Fade(.01, .18), -21);
        double[] breaths = [6.05, 9.75, 19.5]; book.Takes("purr", 3, (k, d) => T(624162, breaths[k], 3.9).High(28).Low(2600).Bell(140, .8, 3).Fade(.25, .45), -27);
        // A soup bowl breaks on stone somewhere behind two people on the road. No edge comes that far, only the clack, three or four shards, and the wall of a house that says it again.
        book.Takes("bowl_far", 2, (k, d) =>
        {
            var one = Dsp.New(1.6).Mix(T(507807, 48.85, .75).Speed(.70 + .07 * k).High(260).Low(3000).Fade(.002, .35).Even(), 0, 1).Mix(T(632337, 1.17, .3).Speed(.62).Low(1100).Fade(.002, .2).Even(), .01, .4);
            return Dsp.New(2.2).Mix(((double[])one.Clone()), 0, 1).Mix(((double[])one.Clone()).Low(1500), .087, .3).Mix(((double[])one.Clone()).Low(1000), .21, .16);
        }, -20);
        // Somebody washes small hard beans in a basket: "sho", a long rub with the flat of the hand, and "ki", a short one back. Far off one hears the basket, close behind the ear each bean.
        double[] rubs = [2.62, 5.62, 8.42, 13.0], backs = [3.92, 6.5, 9.62, 11.72]; double[] turns = [1.55, 3.05, 4.6, 6.15, 7.65];
        book.Takes("beans", 8, (k, d) => Dsp.New(.62).Mix(T(272230, rubs[k % 3], .34).Speed(d.Between(1.05, 1.2)).High(500).Fade(.03, .1).Even(), 0, .8).Mix(T(578414, turns[k % 5], .4).Speed(d.Between(1.1, 1.3)).High(350).Fade(.05, .12).Even(), .01, .8).Mix(T(272230, backs[(k + k / 4) % 3], .3).Speed(d.Between(1.45, 1.6)).High(700).Fade(.015, .08).Even(), .3, .75).Mix(T(578414, turns[(k + 2) % 5] + .1, .22).Speed(1.5).High(600).Fade(.015, .08).Even(), .3, .5), -20);
        book.Takes("beans_near", 8, (k, d) => Dsp.New(.62).Mix(T(364687, .4 + .2 * k, .3).High(2600).Fade(.03, .1).Even(), 0, 1).Mix(T(364687, k % 2 == 0 ? 2.65 : 3.45, .2).Speed(1.2).High(3000).Fade(.01, .08).Even(), .3, .8).Mix(T(398893, new[] { 2.2, 3.32, 4.4, 7.6 }[k % 4], .28).Speed(1.3).High(1800).Fade(.02, .1).Even(), .02, .4), -27);
        // A monk who becomes as tall as a cedar while one looks: wet, heavy cloth that is drawn up and up, and wood that takes a load in the middle of it.
        book.Takes("grows", 5, (k, d) => Dsp.New(3.1).Mix(T(495400, .05 + .06 * k, 2.2).Speed(d.Between(.62, .72)).High(60).Low(2100).Fade(.35, .9).Even(), 0, 1).Mix(T(481905, new[] { .45, 4.85, 5.95, 7.7, 11.3 }[k], .6).Speed(.45).High(45).Low(1200).Fade(.12, .5).Even(), .25, .8).Mix(T(583286, new[] { 1.95, 5.2, 8.7, 3.5, 7.1 }[k], 1).Speed(d.Between(.26, .32)).High(40).Low(900).Fade(.4, 1.2).Even(), .2, .7).Fade(.05, 1), -17);
        // Whoever has looked up at him until he falls over hears it from up there: a chest as wide as a gate. It falls, becomes slower, and does not quite end.
        book.Takes("monk_laugh", 2, (k, d) =>
        {
            var x = (k == 0 ? T(466032, .1, 3.6) : T(540026, .1, 5.1)).Speed(.70 + .04 * k).High(48).Low(5200).Even().Fade(.03, .5); double s = x.Length / (double)Dsp.Rate;
            return Dsp.New(s + 1.1).Mix(x, 0, 1).Mix(((double[])x.Clone()).Speed(.5).Low(320).High(35)[..(int)(s * Dsp.Rate)].Fade(.05, 1), 0, .35).Mix(((double[])x.Clone()).Low(1500), .34, .22).Mix(((double[])x.Clone()).Low(900), .73, .11);
        }, -13);
        // A basket tips over on the road: all of them at once, and then the last ones, each on its own way.
        double[] grains = [1.63, 5.46, 8.23, 12.14, 15.31, 16.19, 18.9, 22.59, 25.42, 30.14, 33.72, 42.54, 47.31, 62.12];
        double[] Last(Dice d) { var x = Dsp.New(2.6); double at = .12; for (int i = 0; i < 26; i++) { x.Mix(T(510289, grains[(int)d.Between(0, 13.99)] - .006, .045).Speed(d.Between(.42, .62)).High(500).Low(5200).Fade(.001, .05).Even(), at, d.Between(.25, .8) * (1 - .55 * at / 2.4)); at += d.Between(.012, .05) * (1 + 3.2 * at); if (at > 2.4) break; } return x; }
        book.Takes("beans_fall", 3, (k, d) => Dsp.New(2.8).Mix(T(539273, new[] { 9.15, 10.75, 15.15 }[k], .55).Speed(.92).High(300).Low(6500).Fade(.01, .3).Even(), 0, 1).Mix(Last(d), 0, .9), -19);
        // A bronze bell that lies half in the sand: the sand takes the edge and half of the ring, and what is left hums in the ground.
        double[] Bronze(double speed, double long_) => T(118849, 24, 7.6).Speed(speed)[..(int)(long_ * Dsp.Rate)];
        book.Takes("sand_bell", 1, (k, d) => Dsp.New(7.4).Mix(Bronze(.70, 7).High(45).Low(2400).Shape(s => .60 + .40 * Exp(-1.4 * s)).Fade(.002, 2.8).Even(), 0, 1).Mix(T(134915, 2.24, .3).Speed(.5).Low(500).Fade(.002, .3).Even(), 0, .5), -15);
        // Small bells on the rope over the mountain: the same bronze, as light as a plum. The strip of paper makes them strike twice.
        double[] tones = [6.0, 6.75, 7.5, 8.0, 9.0, 10.1]; double[] Plum(double speed) { var x = T(118849, 24, 7.6).Speed(speed); return x.Fade(.001, .8 * x.Length / Dsp.Rate).High(700).Even(); }
        book.Takes("chime", 6, (k, d) => Dsp.New(2.2).Mix(Plum(tones[k]), 0, 1).Mix(Plum(tones[k] * 1.006), .09 + .05 * (k % 3), .35), -24);
        // What answers lies under the water: no stroke, only the hum, which comes and goes with the swell.
        book.Takes("sea_bell", 2, (k, d) => Dsp.New(9.6).Mix(Bronze(.70 - .035 * k, 9.4).High(40).Low(620).Low(900).Shape(s => .72 + .28 * Sin(2 * PI * .43 * s + k)).Fade(.28, 4.5).Even(), 0, 1).Mix(Bronze(.70 - .035 * k, 8).High(300).Low(800).Fade(.5, 5).Even(), .55, .25), -17);
        // The gong of an army, hung on a rope: a soft hammer, the low hum at once, and the shimmer of a thin disc that swells after the stroke. Two hands' breadths of mud have not harmed it.
        book.Takes("marsh_gong", 2, (k, d) => Dsp.New(8.6).Mix(Bronze(.92 + .02 * k, 8).High(70).Low(3400).Shape(s => .55 + .45 * Exp(-1.1 * s)).Fade(.004, 3.6).Even(), 0, 1).Mix(Bronze(1.37 + .03 * k, 5.2).High(500).Low(5200).Shape(s => (1 - Exp(-9 * s)) * Exp(-.7 * s)).Fade(.02, 2.4).Even(), .01, .42).Mix(T(134915, 2.24, .3).Speed(.42).Low(420).Fade(.002, .3).Even(), 0, .5).Fade(.002, 1.5), -14);
        // The same bronze with a foot on it, under mud and water.
        book.Takes("marsh_dull", 3, (k, d) => Dsp.New(1.5).Mix(Bronze(1.1 + .07 * k, 1.4).High(90).Low(700).Shape(s => Exp(-4.2 * s)).Fade(.004, .5).Even(), 0, 1).Mix(T(134915, 2.24, .3).Speed(.55).Low(700).Fade(.002, .2).Even(), 0, .5), -21);
        // Somebody knocks with one knuckle on a door that is as high as a knee.
        book.Takes("little_knock", 1, (k, d) => T(134915, .05, .78).Speed(1.75).High(380).Low(6000).Fade(.002, .06).Even(), -22);
        // Straw as thick as a man, bound with rope, turns by a hand's breadth.
        double[] strokes = [.17, .98, 1.88, 2.8, 3.7], pulls = [.1, .65, 1.22, 2.72];
        book.Takes("straw_turn", 3, (k, d) => Dsp.New(1.9).Mix(T(118975, strokes[k], .45).Speed(.36).High(160).Low(4200).Fade(.25, .6).Even(), 0, 1).Mix(T(118975, strokes[k + 1], .42).Speed(.5).High(400).Fade(.12, .4).Even(), .55, .5).Mix(T(391946, pulls[k], .42).Speed(.4).Low(1500).Fade(.2, .4).Even(), .2, .7), -17);
        book.Takes("straw", 3, (k, d) => T(118975, strokes[k + 2], .4).Speed(1.15 + .1 * k).High(300).Fade(.03, .2).Even(), -26);
        // A rope over a branch lets a basket down: three times through the hands, and then wicker on grass.
        book.Takes("rope_down", 1, (k, d) => Dsp.New(2.5).Mix(T(391946, .08, .5).Speed(.85).Even(), 0, .8).Mix(T(391946, .65, .46).Speed(.85).Even(), .52, .9).Mix(T(391946, 1.22, .62).Speed(.9).Even(), 1.0, .8).Mix(T(288943, 0, .9).Low(3000).Fade(.002, .4).Even(), 1.62, .7), -19);
        // Six pairs of small round feet, all of stone, and not one of them in step.
        book.Takes("stone_feet", 1, (k, d) => { var x = Dsp.New(3.4); double[] hits = [1.57, 4.75, 9.25, 10.85]; double at = .02; for (int i = 0; i < 17; i++) { x.Mix(T(487080, hits[i % 4], .16).Speed(d.Between(.8, 1.15)).High(110).Low(1300).Fade(.002, .1).Even(), at, d.Between(.45, 1) * (1 - .035 * i)); at += i % 6 == 5 ? d.Between(.26, .34) : d.Between(.07, .17); } return x; }, -16);
        // The litter is taken up while one sees nothing: cloth over a mat of reed falls shut, four men breathe in under one weight, and the pole bends.
        book.Takes("curtain", 2, (k, d) => Dsp.New(1.2).Mix(T(595722, k == 0 ? 5.35 : 7.95, .8).Speed(k == 0 ? 1.15 : 1).High(160).Fade(.02, .3).Even(), 0, 1).Mix(T(288940, k == 0 ? 2.85 : 1.85, .45).Speed(.9).High(200).Fade(.02, .2).Even(), .12, .5), -24);
        (int Tape, double At, double Long)[] lifts = [(519200, .78, .5), (444726, 9.2, .7), (519200, 1.68, .6), (444726, 6.45, .6), (519200, 3.02, .45), (444726, 11.75, .8)];
        book.Takes("heave", 6, (k, d) => T(lifts[k].Tape, lifts[k].At, lifts[k].Long).Speed(d.Between(.86, .95)).High(110).Low(4200).Fade(.03, .2).Even(), -26);
        (int Tape, double At, double Long)[] bends = [(583286, 1.95, .9), (159645, 1.3, .8), (583286, 5.2, 1.1), (159645, 4.15, .5), (583286, 8.7, 1)];
        book.Takes("pole", 5, (k, d) => Dsp.New(1.7).Mix(T(bends[k].Tape, bends[k].At, bends[k].Long).Speed(d.Between(.5, .6)).High(120).Low(2600).Fade(.08, .4).Even(), 0, 1).Mix(T(509536, new[] { 5.2, 7.15, 8.0, 9.45, 10.15 }[k], .8).Speed(.7).High(90).Low(3000).Fade(.05, .4).Even(), .03, .6), -24);
        // A thick little cup falls from a hand on old boards. One dull crack, and a piece of it rocks until it lies.
        book.Takes("cup_break", 2, (k, d) => Dsp.New(2.3).Mix(T(507807, 48.85, .75).Speed(.80 + .05 * k).High(110).Low(4600).Fade(.002, .3).Even(), 0, 1).Mix(T(632337, 1.17, .3).Speed(.7).Low(1500).Fade(.002, .2).Even(), .02, .5)
            .Mix(T(104670, 15.35 + .2 * k, 1.7).Speed(.85).High(260).Low(4200).Fade(.12, .9).Even(), .42, .16), -21);
        // A tray on the floor: first the wood, then the bowls on it find their places.
        double[] bowls = [1.83, 4.9, 7.97], cereal = [2.38, 7.9, 12.42]; book.Takes("tray", 4, (k, d) => Dsp.New(1.1).Mix(T(377051, .97, .22).Speed(.78 + .04 * k).Low(3200).Fade(.002, .1).Even(), 0, 1).Mix(T(528894, bowls[k % 3], .3).Speed(d.Between(.9, 1.05)).High(200).Low(5000).Fade(.003, .15).Even(), d.Between(.05, .09), .35)
            .Mix(T(218335, cereal[(k + 1) % 3], .35).Speed(d.Between(.95, 1.15)).High(300).Low(5200).Fade(.003, .2).Even(), d.Between(.13, .2), .26), -25);
        double[] drops = [.45, 1.7, 3.3, 4.55, 7.65, 9.15, 10.0, 11.0]; book.Takes("dish", 8, (k, d) => T(104670, drops[k], .7).Speed(d.Between(.6, .72)).High(160).Low(5200).Fade(.02, .25).Even(), -25);
        // Something turns over at the bottom of the pond and lets one breath go. Low, once, and there is nothing to see.
        book.Takes("gulp", 5, (k, d) => Rows(1.9, (T(119908, .62 + .07 * k, .75).Speed(d.Between(.36, .44)).High(45).Low(900).Fade(.03, .5).Even(), 1, 0), (T(104670, drops[(k * 3 + 1) % 8], .6).Speed(d.Between(.5, .6)).Low(2600).Fade(.02, .25).Even(), .4, 1.0 + .1 * k)), -21);
        // A thumb over what somebody has scratched into wood or stone.
        book.Takes("rub", 4, (k, d) => T(490877, sweeps[k], .5).Speed(d.Between(1.35, 1.6)).High(700).Low(6000).Fade(.06, .15).Even(), -27);
        double[] clicks = [.42, 2.78, 6.78, 8.78, 12.68, 14.55]; double[] Beak(int k, double seconds, double speed) => T(560772, clicks[k % 6] - .02, seconds * speed).Speed(speed).High(140).Low(6500).Even(); double[] Air(int k, double seconds) => T(538697, new[] { .2, 1.6, 5.1, 7.8, 9.3 }[k % 5], .7).Speed(.7 / seconds).High(250).Low(5000).Shape(t => Min(1, t / seconds * 1.2)).Fade(.03, .05).Even();
        // The claws: two short clicks and a breath between them.
        book.Takes("kappa_swipe", 5, (k, d) => Rows(.7, (Beak(k, .16, 1.25), 1, 0), (Air(k, .2), .5, .06), (Beak(k + 1, .1, 1.45), 1, .22)), -17);
        // The arm that grows: joint after joint.
        book.Takes("kappa_reach", 5, (k, d) => { var y = Dsp.New(.9); double at = 0; for (int i = 0; i < 6; i++) { y.Mix(T(i % 2 == 0 ? 27455 : 27453, i % 2 == 0 ? .055 : .12, .16).Speed(d.Between(.6, .72) + i * .05).High(120).Fade(.001, .06).Even(), at, .5 + .1 * i); at += .125 - i * .013; } return y.Mix(Air(k + 2, .5), 0, .45); }, -19);
        // The leap: a rattle that climbs, and both feet leave the mud.
        book.Takes("kappa_leap", 5, (k, d) => Rows(1.1, (Beak(k + 2, .42, 1.6).Shape(t => .3 + 1.7 * t), 1, 0), (Sole(k, .6), 1, .4), (Air(k, .3), .35, .1)), -15);
        // The wrestler: a long low croak, for as long as a leg is in the air.
        book.Takes("kappa_sumo", 4, (k, d) => Rows(1.6, (T(251938).Speed(d.Between(.36, .42)).Low(2600).Fade(.1, .3).Even(), 1, .05), (Sole(k + 1, .6), .7, 0), (Beak(k + 3, .5, .7), .35, .5)), -17);
        // Without water it drags its shell.
        book.Takes("kappa_drag", 5, (k, d) => Rows(1.1, (T(481861, 1.6 + 1.7 * k, .8).Speed(.8).High(200).Low(3800).Swell(.2, .3).Even(), 1, 0), (Air(k, .6), .5, .3)), -21);
        book.Takes("kappa_fill", 3, (k, d) => Rows(2, (T(119908, .6, 1.4).Speed(d.Between(.8, .95)).High(90).Even(), 1, 0), (T(104670, 14, 2).Speed(.75).High(150).Fade(.4, .5).Even(), .6, .4)), -18);

        // A bough under the weight of an ape: it cracks, it groans, and needles fall. In the dark that is the only warning.
        double[] trunks = [57.4, 59.2, 61.0, 62.7, 64.5]; double[] needles = [4.2, 9.6, 15.0, 22.8, 28.0];
        book.Takes("bough", 5, (k, d) => Rows(1.7, (T(k % 2 == 0 ? 452109 : 452570, k % 2 == 0 ? .47 : .01, .3).Speed(d.Between(.5, .62)).High(90).Shape(t => Exp(-5 * t)).Even(), .8, 0), (T(584893, trunks[k], .8).Speed(.65).High(70).Low(5000).Fade(.005, .3).Even(), 1.3, .02), (T(509536, new[] { 3.85, 7.15, 9.45, 11.35, 12.6 }[k], .8).Speed(.55).Low(2400).Fade(.05, .3).Even(), 1.1, .06), (T(538890, needles[k], 1.3).High(900).Swell(.15, .7).Even(), .4, .15)), -13);
        // Somebody blows on embers, or on a candle.
        double[] puffs = [1.75, 3.55, 1.95, 3.8]; book.Takes("blow", 4, (k, d) => Rows(1.1, (T(573035, puffs[k], .8).Speed(d.Between(.9, 1.1)).High(260).Low(6500).Swell(.12, .45).Even(), 1, 0)), -24);
        book.Takes("embers", 4, (k, d) => Rows(1.2, (T(471158, .3 + .28 * k, 1).Speed(d.Between(.8, 1)).High(300).Low(8000).Fade(.02, .4).Even(), 1, .1)), -26);

        // The room above the teahouse. A child with bare feet, a stair that says which of its steps is the old one, a dog that drinks, and a procession on a mountain where nobody lives.
        var feet = Hits(273360, 14, 0, 45, .5, .5); book.Takes("foot_small", 7, (k, d) => Rows(.4, (((double[])feet[k * 2 % feet.Length].Clone()).Speed(d.Between(1.05, 1.2)).High(110).Low(5000).Shape(t => Exp(-7 * t)).Even(), 1, 0)), -27);
        (double, double)[] steps = [(.35, .5), (2.1, .55), (3.5, .55), (5.1, .6), (12.3, .75), (18.0, .5)]; book.Takes("stair", 6, (k, d) => Rows(1, (T(553210, steps[k].Item1, steps[k].Item2).Speed(d.Between(.85, .95)).High(90).Low(5500).Fade(.01, .2).Even(), 1, 0), (((double[])feet[(k * 2 + 1) % feet.Length].Clone()).High(100).Low(3000).Shape(t => Exp(-8 * t)).Even(), .6, 0)), -23);
        book.Takes("lap", 2, (k, d) => T(461842, 2.1 + 2.6 * k, 4.4).High(180).Low(7500).Fade(.05, .6).Even(), -24);
        var hills = new Hall(3.4, 2.4, 1600, 1.3, .06); book.Takes("parade_far", 1, (k, d) => { var x = T(39051, 9.5, 24).Speed(.8).High(70).Low(1100).Swell(6, 10); var y = hills.Around(new(x, (double[])x.Clone()), .3, 3, .9); var m = new double[y.L.Length]; for (int i = 0; i < m.Length; i++) m[i] = .5 * (y.L[i] + y.R[i]); return m; }, -28);

        // Benches on boards and on earth. Somebody has sat for a long time.
        (int, double, double)[] seats = [(419976, .72, 2.2), (509460, 5.7, 1.2), (509460, 11.6, 1.3), (509460, 7.65, 1.1), (35033, 25.6, 1.4), (35033, 45.0, 1.8), (509460, 2.55, 1.0)];
        book.Takes("bench", 7, (k, d) => Rows(2.4, (T(seats[k].Item1, seats[k].Item2, seats[k].Item3).Speed(d.Between(.66, .76)).High(110).Low(4500).Fade(.02, .3).Even(), 1, 0)), -20);
    }
}
