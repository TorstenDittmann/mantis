using static System.Math;
using static Tapes;

/// <summary>What the four regions sound like when nobody is there. Cicadas and frogs, birds, a wind that has nothing left to move, rain, the sea.</summary>
static class Seasons
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    private static Stereo Wide(int id, double left, double right, double seconds, Func<double[], double[]> change) => new(change(T(id, left, seconds)), change(T(id, right, seconds)));

    public static void Make(Book book)
    {
        var far = new Hall(2.8, 2, 2600, 1.1, .05);
        // Summer. In the day the air itself seems to sing, at night the fields do.
        book.Wide("bed_cicadas", d => Wide(352642, 9.2, 23, 13.5, x => x.High(1800).Low(11000)).Calm(-30, 2.4, .05, .6).Weave(2.5), -31, 2);
        book.Wide("bed_frogs", d => Wide(346536, .5, 28, 26, x => x.High(260).Low(9000)).Weave(3), -31, 2);
        book.Wide("bed_katydids", d => Wide(38770, 4.95, 5.6, 7.2, x => x.High(1500)).Weave(1.4), -36, 2);
        // Spring. Many small voices at a distance, and one near by that sings for itself.
        book.Wide("bed_birds", d => Wide(474836, .5, 39, 36, x => x.High(900).Low(9500)).Calm(-30, 2, .08, .7).Weave(4), -34, 2);
        book.Takes("nightingale", 6, (k, d) =>
        {
            var (from, length) = new[] { (4.0, 2.5), (9.1, 4.3), (15.9, 1.7), (19.8, 4.1), (26.3, 2), (30.6, 4.4) }[k]; var x = T(235728, from, length).High(900).Fade(.02, .1); var y = far.Around(new(x, (double[])x.Clone()), .4, 2.4, .7); var m = new double[y.L.Length]; for (int i = 0; i < m.Length; i++) m[i] = .5 * (y.L[i] + y.R[i]); return m;
        }, -24);
        // Autumn by day. A crow and bulbuls from Japan, a woodpecker at its tree, tits, a bird of prey very high up, and what falls from oaks.
        double[] Heard(double[] x, double wet) { var y = far.Around(new(x, (double[])x.Clone()), wet, 2, .7); var m = new double[y.L.Length]; for (int i = 0; i < m.Length; i++) m[i] = .5 * (y.L[i] + y.R[i]); return m; }
        (double, double)[] kaa = [(0, .5), (.74, .52), (1.48, .54), (2.18, .56), (2.98, .56)]; book.Takes("crow", 5, (k, d) => Heard(T(250094, kaa[k].Item1, kaa[k].Item2).High(350).Low(7500).Fade(.012, .16).Even(), .3), -13);
        (double, double)[] hiyo = [(2.1, 1.25), (17.4, 1.4), (19.1, 2.1), (44.9, .95), (48.7, .95), (54.6, 1.05), (58.85, 2.5)]; book.Takes("bulbul", 7, (k, d) => Heard(T(361918, hiyo[k].Item1, hiyo[k].Item2).High(1500, .6).High(1300).Fade(.03, .2).Even(), .3), -16);
        (double, double)[] tsupi = [(.1, .56), (.72, 1.3), (2.35, .32), (3.68, .5), (5.2, .9), (6.8, .62), (9.1, .7), (12.85, .65), (13.55, 1.2)]; book.Takes("tit", 9, (k, d) => Heard(T(459954, tsupi[k].Item1, tsupi[k].Item2).High(2200, .6).High(1800).Low(11000).Fade(.02, .1).Even(), .2), -18);
        book.Takes("woodpecker", 6, (k, d) => Heard(T(389304, k % 2 == 0 ? .8 : 6.76, 1.7).Speed(1.2 + .09 * k).High(260).Fade(.01, .2).Even(), .45), -17);
        book.Takes("kite", 4, (k, d) => Heard((k % 2 == 0 ? T(194678, 1.63, 1.4) : T(194678, 4.18, .85)).Speed(k < 2 ? .86 : .93).High(1000).Low(5200).Fade(.02, .25).Even(), .7), -15);
        var nuts = Hits(515392, 10, 1, 46, .5, .3, over: 2.5); var leaf = Hits(405134, 6, .4, 19.5, .4, .3, over: 1.6); book.Takes("acorn", 9, (k, d) => (k % 3 == 2 ? leaf[k / 3 % leaf.Length] : nuts[k % nuts.Length]).Speed(d.Between(.85, 1.1)).High(300).Even(), -20);
        book.Wide("bed_leaves", d => Wide(405133, .3, 10.5, 14, x => x.High(900)).Calm(-40, 5, .0008, .06).Weave(3), -36, 2);
        book.Bed("bed_hoppers", 1, d => { var x = T(476104, .7, 4.4).High(3000); return new Stereo(x, (double[])x.Clone()).Calm(-34, 2, .05, .3).Weave(.6).L; }, -28, 2);
        // Winter. The low howl comes from edges of rock, and between two gusts one hears that nothing else is there.
        book.Wide("bed_frost", d => new Stereo(36).Add(Wide(30444, .5, 37, 36, x => x.High(110).Low(1500))).Add(Wide(547472, 2, 3, 18.5, x => x.High(160).Low(2600)).Weave(2), 0, .35).Weave(4), -29, 3);
        // Rain on leaves and earth, and drops from an eave for whoever stands under one.
        book.Wide("bed_rain", d => Wide(87781, 30, 66, 30, x => x.High(170).Low(8000)).Calm(-28, 2.4, .05, .6).Weave(3), -26, 2);
        book.Bed("bed_eaves", 1, d => { var x = T(240079, .2, 13.4).High(200); return new Stereo(x, (double[])x.Clone()).Weave(1).L; }, -26, 3);
        // Melt water from three gutters of the bath yard. Each keeps its own pace and falls on something else: on snow that has gone to ice, on a stone, into a full tub.
        double[] falls = [.806, 2.157, 2.932, 8.339, 9.665, 10.808, 12.306, 13.538, 14.489, 15.486, 17.042, 18.491, 20.517, 23.2, 30.286, 31.67, 34.896, 36.725, 38.633, 40.315]; double[] pace = [1.16, .73, 1.92], pitch = [1.22, .95, .66], rings = [2600, 1500, 620];
        for (int g = 0; g < 3; g++)
        {
            int k = g; book.Wide($"bed_drops_{k}", d =>
            {
                int count = (int)Round(21 / pace[k]); double each = 21 / (double)count; var x = Dsp.New(21); void Fall(double at, double gain)
                {
                    var one = T(414104, falls[(int)(d.Unit() * 19.99)] - .008, .34).Speed(pitch[k] * d.Between(.93, 1.08)).High(190).Bell(rings[k], 2.2, 7).Low(9000).Fade(.002, .2).Even(); int from = (int)(at * Dsp.Rate); for (int i = 0; i < one.Length; i++) x[(from + i) % x.Length] += one[i] * gain;
                }
                for (int i = 0; i < count; i++) { double at = i * each + d.Between(0, .12) * each; Fall(at, d.Between(.55, 1)); if (k == 2 || d.Unit() < .12) Fall(at + d.Between(.16, .3), d.Between(.15, .4)); }
                return new(x, x);
            }, -37, 3);
        }
        // A frozen lake. Its crack runs away under the ice faster than sound, high tones ahead of the low ones, so one hears a long falling note. Then it breaks dry, here.
        double[] runs = [.62, .74, .52]; book.Takes("ice_sing", 3, (k, d) => { var x = T(497048, 3.58, 4.3).High(70).Speed(runs[k]).Fade(.004, 2.4); return x.Low(7000).Bell(900, .7, 4).Level(1).Drive(1.8); }, -14.5, 3);
        (int Tape, double At)[] dry = [(554856, 4.98), (554856, 8.2), (625740, 1.55), (268862, 10.05), (554856, 11.75), (268862, 24.5)];
        book.Takes("ice_crack", 6, (k, d) => Dsp.New(1.3).Mix(T(dry[k].Tape, dry[k].At, .5).Speed(.78).High(120).Fade(.002, .3).Even(), 0, 1).Mix(T(dry[(k + 2) % 6].Tape, dry[(k + 2) % 6].At, .5).Speed(.42).Low(1400).Fade(.004, .5).Even(), .012, .7).Level(1).Drive(3), -14);
        // It opens: the sheet gives way in three pieces, the water comes up over the ears, and above it nothing is left but one's own blood and bubbles.
        book.Takes("ice_break", 2, (k, d) => Dsp.New(.52).Mix(T(268862, 24.4, .7).Speed(.7).High(70).Fade(.002, .4).Even(), 0, 1).Mix(T(625740, k == 0 ? 14.2 : 20.6, .7).Speed(.85).Fade(.002, .4).Even(), .1, .7).Mix(T(268862, 10.0, .8).Speed(.5).Low(1800).Fade(.004, .5).Even(), .2, .8).Fade(.002, .3), -15);
        book.Takes("under", 2, (k, d) =>
        {
            // The splash closes over the head within a third of a second. After one second the head is out again.
            var x = T(434978, .05, 1.8).Speed(k == 0 ? .9 : .82).High(40); double low = 0, low2 = 0; for (int i = 0; i < x.Length; i++) { double t = i / (double)Dsp.Rate, cut = t < .16 ? 9000 : 380 + 8600 * Exp(-(t - .16) * 11), a = 1 - Exp(-Tau * cut / Dsp.Rate); low += (x[i] - low) * a; low2 += (low - low2) * a; x[i] = low2; }
            return Dsp.New(1.5).Mix(x.Fade(.003, .7).Even(), 0, 1).Mix(T(411617, .05, 1.2).High(28).Fade(.08, .5).Even(), .18, .6).Mix(T(191555, 9 + 4 * k, 1.1).High(60).Low(620).Fade(.2, .4).Even(), .25, .5);
        }, -16);
        // A lantern of paper falls into deep snow: a soft fold, and the flame drowns.
        book.Takes("lamp_out", 2, (k, d) => Dsp.New(2.1).Mix(T(521530, 2.34, .34).Low(2400).Fade(.01, .15).Even(), 0, .5).Mix(T(155660, .02, .95).Speed(k == 0 ? .82 : .92).High(900).Low(8500).Fade(.01, .5).Even(), .16, 1).Mix(T(21065, 3.36, 1.6).High(1800).Low(9000).Fade(.03, 1.3).Even(), .22, .45), -20);
        // A snowstorm in a wood: the howl over the ridge, the firs that bend under it, and grains of ice against the hood.
        book.Wide("bed_blizzard", d => new Stereo(26).Add(new Stereo(T(481148, 3, 30).High(70).Low(5200), T(481148, 33, 30).High(70).Low(5200))).Add(new Stereo(T(567105, 8, 30).High(90), T(567105, 34, 30).High(90)), 0, .9).Add(new Stereo(T(567296, 3, 30).High(1800), T(567296, 5.5, 30).High(1800)), 0, .55).Weave(4), -22, 3);
        // The own dog, a long way off in that storm. Only the middle of its voice comes through, from two hillsides, and the wind takes a piece out of every bark.
        book.Takes("bark_far", 6, (k, d) =>
        {
            var one = ((double[])Tapes.File($"ogg/bark_{k}.ogg").Clone()).High(420).High(420).Low(1500).Low(1700).Even(); var y = Dsp.New(1.5); double eats = d.Between(.05, .2);
            foreach (var (at, gain) in new[] { (0, 1.0), (.043, .5), (.091, .42), (.17, .3), (.29, .2), (.46, .11) }) y.Mix(((double[])one.Clone()).Low(1700 - 1800 * at), at, gain);
            return y.Shape(t => 1 - .75 * Exp(-Pow((t - eats) / .045, 2))).Fade(.03, .5);
        }, -15);
        // Wolves above the pass. A young dog howled alone on a mountain, with the whole arc of a wolf in its voice: up, held, broken once, and down. Slower it is a larger chest, and the valley says the end of it again.
        double[] Bend(double[] x, double speed, double low, double rise, double drop) { double end = (double)x.Length / Dsp.Rate / speed, p = 0; var y = new List<double>(); while (p < x.Length - 2) { int j = (int)p; y.Add(x[j] + (p - j) * (x[j + 1] - x[j])); double t = (double)y.Count / Dsp.Rate, gone = p / x.Length; p += speed * (low + (1 - low) * Dsp.Ease(t / rise)) * (1 - drop * Dsp.Ease((gone - .82) / .18)); } return [.. y]; }
        double[] Valley(double[] x, double wet) { double s = (double)x.Length / Dsp.Rate; var y = Dsp.New(s + 2.6).Mix(x, 0, 1).Mix(((double[])x.Clone()).Low(1300), .93, .22).Mix(((double[])x.Clone()).Low(800), 1.72, .13); return Heard(y.Fade(.01, 1.2), wet); }
        (int Tape, double At, double Long, double Speed, double Low)[] cries = [(539161, 13.22, 4.95, .92, .66), (539161, 19.42, 4.7, .97, .72), (539161, 24.98, 4.4, .88, .60), (539161, 30.95, 4.2, .93, .90), (479635, 3.52, 3.3, .66, .62)];
        double[] Cry(int k, double speed) { var c = cries[k]; return Bend(T(c.Tape, c.At, c.Long).High(170).High(170).Low(3400).Fade(.42, .35), c.Speed * speed, c.Low, .85, .22).Even(); }
        book.Takes("howl", 5, (k, d) => Valley(Cry(k, d.Between(.98, 1.03)), .55), -15, 3);
        // Another one, older, a third below. It waits until the first is nearly done.
        book.Takes("howl_answer", 3, (k, d) => Valley(Cry(new[] { 1, 4, 0 }[k], .80).Low(1900), .7), -17, 3);
        // The same three from thirty steps away: the breath in the throat is there, and the valley answers only softly.
        book.Takes("howl_near", 3, (k, d) => { var c = cries[new[] { 1, 0, 2 }[k]]; var x = Bend(T(c.Tape, c.At, c.Long).High(140).High(140).Low(7500).Fade(.3, .3), c.Speed * .84, c.Low, .85, .22).Even(); double s = (double)x.Length / Dsp.Rate; return Heard(Dsp.New(s + 2).Mix(x, 0, 1).Mix(((double[])x.Clone()).Low(1100), .31, .12).Mix(((double[])x.Clone()).Low(700), 1.05, .07).Fade(.01, 1), .12); }, -16, 3);
        // The whale without flesh. Her breath is the breath of a horse, three times as large: it bursts out, streams, sinks back, and then a deep hollow one goes in. Nobody hears it closer than ten metres.
        double[] outs = [.53, 1.88, 3.22], blows = [6.22, 17.78]; book.Takes("whale_breath", 3, (k, d) =>
        {
            var y = Dsp.New(5.2).Mix(T(400702, blows[k % 2], .62).Speed(.40).High(60).Low(5200).Fade(.01, .9).Even(), 0, 1).Mix(T(275388, outs[k], .46).Speed(.28 + .02 * k).High(70).Low(4200).Fade(.03, 1.1).Even(), .04, .9);
            y.Mix(T(400702, blows[(k + 1) % 2], .5).Speed(.31).High(40).Low(420).Fade(.02, 1.1).Even(), .03, .8); var back = T(275388, 1.70, .19).Speed(.17).High(90).Low(1500).Bell(240, 2, 9).Swell(.5, .35).Even(); return Heard(y.Mix(back, 2.15, .42).Fade(0, .6), .3);
        }, -14);
        book.Takes("whale_breath_small", 3, (k, d) => Heard(Dsp.New(3.2).Mix(T(400702, blows[k % 2], .55).Speed(.72).High(170).Low(7000).Fade(.008, .4).Even(), 0, 1).Mix(T(275388, outs[k], .42).Speed(.55).High(160).Low(6000).Fade(.02, .4).Even(), .03, .8).Mix(T(275388, 1.70, .19).Speed(.33).High(220).Low(2600).Swell(.25, .2).Even(), 1.05, .32), .3), -17);
        // She calls: one moan that rises, as a cow calls, but out of a chest as large as a room. It comes through the rock, and the highest of it stays in the water.
        double[] Deep(double[] x, double low, double wet) => Heard(x.Low(low).Low(low * 1.4).Even(), wet);
        book.Takes("whale_call", 3, (k, d) => { var x = Bend(T(513563, 4.36, 2.16).High(120).Fade(.12, .12), .80 + .03 * k, .40, 1.7, 0); return Deep(Dsp.New((double)x.Length / Dsp.Rate + 2.6).Mix(x.Fade(.25, .4).Even(), 0, 1).Mix(((double[])x.Clone()).Low(400), .37, .3).Mix(((double[])x.Clone()).Low(260), 1.1, .18), 720, .5); }, -14, 4);
        // The calf has the same call, but it does not know yet how it ends.
        book.Takes("whale_answer", 2, (k, d) => { var x = Bend(T(546479, k == 0 ? .16 : 1.36, k == 0 ? .80 : .58).High(150).Fade(.06, .08), k == 0 ? .86 : .70, .52, .62, .34); return Deep(Dsp.New((double)x.Length / Dsp.Rate + 2.4).Mix(x.Fade(.12, .2).Even(), 0, 1).Mix(((double[])x.Clone()).Low(800), .33, .28).Mix(((double[])x.Clone()).Low(500), .95, .15), 1700, .5); }, -18, 4);
        // A bone of an ear, as large as a fist, in the rain. Somebody blows over a small jug, twice, not quite the same note.
        book.Takes("ear_hum", 3, (k, d) => { double on = 1.0 + .06 * k; double[] One(double from, double speed) => T(31634, from, 3.5 * speed).Speed(speed * on).High(120).Low(2400).Even(0, .3); return Dsp.New(3.6).Mix(One(1.0 + .3 * k, 2.02), 0, 1).Mix(One(1.6 + .3 * k, 2.055), 0, .7).Fade(0, .1)[..(int)(3.4 * Dsp.Rate)].Swell(.9, 1.5); }, -26, 4);
        // Ribs that knock against each other and against the rock, under water that is not there.
        book.Takes("whale_bones", 5, (k, d) => Heard(Dsp.New(1.9).Mix(T(275467, new[] { 2.6, 3.85, 5.05, 6.17, 7.35 }[k] - .03, .3).Strike().Speed(.30 + .03 * k).High(70).Low(1900).Fade(0, .4).Even(), 0, 1).Mix(T(275467, 8.52 - .03, .3).Strike().Speed(.42).High(90).Low(1500).Fade(0, .3).Even(), .13 + .05 * d.Unit(), .45), .3), -19);
        // Two sticks of hard wood, struck against each other by the last watchman. Nothing carries further through falling snow.
        double[] rods = [2.6, 3.85, 5.05, 6.17, 7.35, 8.52], claves = [.49, 2.14, 3.78, 5.2]; book.Takes("clappers", 5, (k, d) => Heard(Dsp.New(1.6).Mix(T(275467, rods[k] - .03, .3).Strike().Speed(.80).High(350).Low(8500).Fade(0, .15).Even(), 0, 1).Mix(T(517609, claves[k % 4], .3).Strike().Speed(.55).High(500).Low(6000).Fade(0, .12).Even(), .001, .6).Fade(0, .8), .16), -15);
        // And the own dog, which has never done this before.
        (int Tape, double At, double Long, double Speed)[] tried = [(539161, 5.68, 3.1, 1.22), (155317, .36, 2.2, .96), (539161, 30.95, 2.9, 1.24)]; book.Takes("howl_dog", 3, (k, d) => Dsp.New(3.2).Mix(Bend(T(tried[k].Tape, tried[k].At, tried[k].Long).High(210).Low(6500).Fade(.05, .4), tried[k].Speed, .74, .3, .15).Even(), 0, 1).Walls(d, .12, .02, .09, 7, 2400), -18);
        // Snow over a crack gives way: no edge and no ring, only a breath of the whole slope, and then it falls for a long time.
        book.Takes("snow_gives", 3, (k, d) => Dsp.New(3.2).Mix(T(450848, 0, .5).Speed(d.Between(.36, .44)).Low(900).Fade(.02, .5).Even(), 0, 1).Mix(T(620195, .25, 3.2).Speed(d.Between(.8, .95)).High(50).Low(2200).Fade(.12, 2.2).Even(), .1, .7).Mix(T(451980, new[] { 3.9, 7.4, 20.6 }[k], 1).Speed(.6).Low(2600).Fade(.05, .8).Even(), .05, .35), -17);
        // Somebody hums while she works, behind a wall of cedar. A wall takes the breath and the consonants, and leaves the tune.
        book.Bed("bed_hum", 1, d => T(183565, .08, 18.6).Speed(.93).High(120).Low(1500).Low(1900).Bell(330, .8, 3).Fade(.05, .7), -29, 3);
        // Two breaths into a cold fist: no voice in them, near, and a little wet.
        book.Takes("blow_hands", 4, (k, d) => (k % 2 == 0 ? T(340986, .16, .68) : T(340988, .04, .72)).Speed(k < 2 ? .92 : 1.03).High(140).Low(4200).Bell(420, .9, 4).Fade(.09, .3), -25);
        book.Bed("bed_shore", 1, d => { var x = T(587248, 17, 34).High(60).Low(7000); return new Stereo(x, (double[])x.Clone()).Weave(4).L; }, -22, 2);
        // Bamboo that knocks against bamboo.
        book.Bed("bed_bamboo", 1, d => { var x = T(67046, .3, 24).High(150).Low(6000).Speed(.8); return new Stereo(x, (double[])x.Clone()).Weave(1.5).L; }, -24, 2);
        // What is left of a fireball when it is long gone: it rolls along the whole sky and never cracks. Underneath, very low, is the voice of a dog.
        book.Wide("sky_dog", d =>
        {
            double[] Ear(double from, double late) => Dsp.New(8).Mix(T(574391, 2.9, 6.6).High(38).Low(1500).Bell(190, .8, 4).Fade(1.1, 2.6), late, 1).Mix(T(417527, from, 6.4).High(38).Low(700).Bell(150, .8, 3).Even().Shape(t => Sin(PI * Min(1, t / 6.4)) * (.75 + .25 * Sin(t * 2.3 + from))), .5, .5);
            var far = Dsp.New(8).Mix(T(155317, .36, 2.2).Speed(.42).High(60).Low(480).Even().Fade(1.2, 2.6), .7, .14);
            var y = new Stereo(Ear(38.2, 0).Mix(far, 0, 1), Ear(44.9, .13).Mix(far, .02, 1)); return y;
        }, -24, 3);
    }
}
