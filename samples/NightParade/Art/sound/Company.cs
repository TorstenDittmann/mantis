using static System.Math;
using static Tapes;

/// <summary>What people do with their weight: two swordsmen who lose it for a moment, nine monks who have their voices back, a house that stands over the tide, and the hold of a ship that will not sail again.</summary>
static class Company
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // One foot goes back and catches everything, the sole drags after it, and the cloth arrives last.
        double[] catches = [.44, 1.74, .84, 1.74, .44];
        book.Takes("stagger", 5, (k, d) => Rows(.95, (T(575313, catches[k], .85).Speed(d.Between(.78, .92)).High(55).Low(5200).Fade(.002, .25).Even(), 1, 0), (T(452633, 4.0 + 7.3 * k, .5).Speed(.8).High(200).Low(4800).Swell(.05, .25).Even(), .30, .08)), -25, 4);
        // The breath that a blow presses out of somebody. He did not want to give it away.
        double[] pressed = [78.65, 82.40, 85.90, 88.50, 95.40];
        book.Takes("pressed", 5, (k, d) => T(444726, pressed[k] - .02, .75).Speed(d.Between(.88, .95)).High(110).Low(5200).Fade(.004, .3).Even(), -18, 4);
        // The blade loses its line: it slides along something, turns over in the hand, and rings a little too long.
        (int Id, double At, double Long)[] slides = [(585245, .18, .9), (585241, .08, .8), (342392, .02, 1.3), (585245, .18, .9)];
        book.Takes("steel_drops", 4, (k, d) => Rows(1.5, (T(slides[k].Id, slides[k].At, slides[k].Long).Speed(k == 3 ? .68 : d.Between(.78, .90)).High(260).Low(9000).Fade(.002, .4).Even(), 1, 0), (T(342392, .05, 1.2).Speed(new[] { .62, .70, .55, .66 }[k]).High(300).Low(5200).Swell(.08, .7).Even(), .35, .06)), -14, 4);

        // Nine men behind a wall of wood. No word comes through, only that they say it together, and that one of them is always a little late.
        book.Bed("bed_sutra", 1, d =>
        {
            var a = T(149093, 4, 48).High(90).Low(1500).Even(); var y = Rows(44, (a, 1, 0), (T(149093, 52, 50).Speed(.94).High(90).Low(1300).Even(), .7, 0), (T(149093, 30, 46).Speed(.89).High(80).Low(1100).Even(), .55, 0));
            return new Stereo(y, (double[])y.Clone()).Weave(4).L;
        }, -22, 2);

        // The same nine on their mats in the open yard: no wall between, and the sky above instead of a roof.
        book.Bed("bed_sutra_open", 1, d =>
        {
            var y = Rows(44, (T(149093, 4, 48).High(90).Low(3600).Even(), 1, 0), (T(149093, 52, 50).Speed(.94).High(90).Low(2800).Even(), .6, 0));
            return new Stereo(y, (double[])y.Clone()).Weave(4).L;
        }, -22, 2);
        // Men who are of two minds. One hears who is angry and not what he says: each turn is two stretches of speech laid over one another, without the top on which the words stand.
        double[] loud = [.1, 2.5, 4.75], calm = [9.9, 40.1, 47, 51.4];
        book.Takes("argue_high", 6, (k, d) => Rows(2.5, (T(491831, loud[k % 3], 2.3).Speed(k < 3 ? .86 : .78).High(130).Low(1900).Even().Fade(.05, .25), 1, 0), (T(491831, loud[(k + 1) % 3] + .3, 1.9).Speed(.8).High(130).Low(1200).Even().Fade(.1, .3), .45, .12)), -20, 3);
        book.Takes("argue_low", 6, (k, d) => Rows(2.5, (T(382581, calm[k % 4], 2.2).Speed(k < 4 ? .84 : .74).High(110).Low(1700).Even().Fade(.06, .3), 1, 0), (T(382581, calm[(k + 2) % 4] + .2, 1.9).Speed(.76).High(110).Low(1100).Even().Fade(.1, .3), .5, .15)), -20, 3);
        // Two who whisper, because there is somebody on the roof.
        double[] hush = [1.3, 2.7, 4.1, 5.3, 2.0];
        book.Takes("monk_whisper", 5, (k, d) => Rows(2.1, (T(517868, hush[k], 1.7).Speed(k % 2 == 0 ? .84 : .92).High(700).Low(6500).Even().Fade(.05, .3), 1, 0)), -24, 3);

        // Under a floor on stilts the sea has a room of its own, and the boards say when it is full.
        book.Bed("bed_isa", 1, d =>
        {
            var sea = T(571022, 16, 46).High(70).Low(3200).Even(); var y = Dsp.New(44).Mix(sea, 0, 1); double[] creaks = [3, 9.5, 20, 33];
            for (int i = 0; i < 4; i++) y.Mix(T(452107, 20 + 31 * i, 1.6).Speed(.8).High(120).Low(2200).Swell(.3, .6).Even(), creaks[i] + d.Between(0, 2), .22);
            return new Stereo(y, (double[])y.Clone()).Weave(4).L;
        }, -28, 2);
        // The hold of a ship that lies on dry land. Its ribs settle a little further every year, and the wind comes in between the planks and through the grating.
        book.Bed("bed_hold", 1, d =>
        {
            var y = Dsp.New(44).Mix(T(212076, 30, 46).High(60).Low(1700).Even(), 0, .7); double[] groans = [3, 13, 24, 34];
            for (int i = 0; i < 4; i++) y.Mix(T(452107, 44 + 31 * i, 3.2).Speed(.62).High(45).Low(1500).Swell(.6, 1.2).Even(), groans[i] + d.Between(0, 2), .75);
            return new Stereo(y, (double[])y.Clone()).Weave(4).L;
        }, -24, 2);
        // A pump of wood and leather: the bar goes down, something below it draws breath, and the water is late.
        double[] strokes = [1.42, 5.27, 7.07, 9.77], bars = [1.0, 3.6, 6.2, 8.6];
        book.Takes("pump_stroke", 4, (k, d) => Rows(1.5, (T(515292, strokes[k], 1.15).Speed(d.Between(.74, .80)).High(90).Low(2600).Swell(.05, .4).Even(), 1, 0), (T(444793, bars[k], .9).Speed(.8).High(90).Low(3000).Swell(.06, .4).Even(), .7, .02)), -20, 4);

        // The scroll that takes a beast: Great.Binding. Long paper from a roller in less than half a second, and back.
        double[] runs = [.15, 1.75, 2.9], snaps = [1.18, 5.12, 9.72];
        book.Takes("scroll_open", 3, (k, d) => Rows(.8, (T(522185, runs[k], 1.0).Speed(2.1).High(300).Low(11000).Swell(.06, .1).Even(), 1, 0), (T(409789, .3, .6).Speed(1.25).High(250).Even().Fade(.02, .1), .7, .02), (T(112579, snaps[k], .3).High(180).Low(8000).Even().Fade(.004, .15), .5, .36)), -20, 4);
        book.Takes("scroll_close", 3, (k, d) => Rows(.8, (T(522185, runs[2 - k] + .1, 1.0).Speed(2.3).High(350).Low(9000).Even().Fade(.02, .05), .9, 0), (T(k < 2 ? 131341 : 131335, 0, .3).High(160).Low(5000).Even().Fade(.003, .15), .8, .41)), -21, 4);
        // Cord that is pulled until it holds, and a brush that is already wet.
        double[] pulls = [10.5, 11.7, 21.0];
        book.Takes("scroll_knot", 3, (k, d) => Rows(1.5, (T(596513, pulls[k], 1.35).High(140).Low(6500).Swell(.5, .15).Even(), 1, 0), (T(487810, .55 + .4 * k, .9).Speed(.7).High(250).Low(4500).Swell(.5, .25).Even(), .45, .15)), -22, 4);
        // What had weight becomes wet, and the paper drinks it: a broad brush that gets slower, and the small dry sound of something that soaks.
        book.Takes("scroll_ink", 2, (k, d) => Rows(1.5, (T(487810, .7 + .9 * k, 1.1).Speed(.55).High(90).Low(3200).Swell(.12, .9).Even(), 1, 0), (T(369689, 5.4, 1.3).High(900).Low(9000).Swell(.35, .7).Even(), .55, .1), (T(522185, 2.2, .9).Speed(.6).High(70).Low(900).Swell(.1, .8).Even(), .5, 0)), -20, 4);

        // On the roads: a small bell on a staff, a pole that bends under two tubs, a frame of wood under forty bundles, and a goat.
        book.Takes("staff_bell", 5, (k, d) => { double[] Ring(double pitch) => T(499431, 18.95, 1.3).Speed(pitch).High(500).Low(12000).Even().Fade(.002, .5); return Rows(1.5, (Ring(1), 1, 0), (Ring(1.057), d.Between(.3, .5), d.Between(.05, .09)), (Ring(.972), d.Between(.2, .35), d.Between(.12, .2))); }, -22, 4);
        book.Takes("pole_creak", 6, (k, d) => T(335891, 11 + 1.4 * k, .62).Speed(d.Between(.9, 1.1)).High(250).Low(5000).Swell(.2, .3).Even(), -23, 3);
        double[] packs = [4.72, 10.15, 14.75, 18.55, 21.8]; book.Takes("frame_creak", 5, (k, d) => T(280239, packs[k], .6).Speed(.85).High(140).Low(4500).Even().Fade(.02, .2), -22, 3);
        double[] bleats = [.36, 3.05, 5.75, 8.3]; book.Takes("goat_bleat", 4, (k, d) => T(273911, bleats[k], .95).High(220).Low(9000).Even().Fade(.02, .15), -19, 4);
        double[] bites = [.45, 1.75, 3.55, 7.0, 17.5]; book.Takes("goat_rip", 5, (k, d) => Rows(.8, (T(414539, bites[k], .7).High(300).Low(9000).Even().Fade(.03, .15), 1, 0), (T(560274, .5 + .25 * k, .28).High(400).Low(8000).Even().Fade(.02, .1), .6, .04)), -23, 3);

        // The island of the birds: Coast.Birds. As long as nobody lands it mutters; then all of it goes up at once, and the noise stays in the air above one's head.
        double[] lifts = [2.6, 17.4, 21.6];
        book.Takes("colony_up", 3, (k, d) => Rows(6.5, (T(463381, lifts[k], 5.5).Speed(.86).High(120).Low(7500).Swell(.12, 3.4).Even(), 1, 0), (T(463381, lifts[(k + 1) % 3] + .4, 4.5).Speed(1.12).High(200).Low(8500).Swell(.3, 2.6).Even(), .8, .22), (T(463381, lifts[(k + 2) % 3], 4).Speed(.7).High(90).Low(5000).Swell(.5, 2.4).Even(), .7, .55), (T(537853, 4 + 8 * k, 6).High(1100).Low(9000).Swell(.5, 2.5).Even(), .9, .15), (T(317676, 59.5 + 1.5 * k, 5).High(1100).Low(8000).Swell(.35, 2).Even(), .8, .3)), -20, 4);
        book.Bed("colony_air", 1, d =>
        {
            var y = Rows(27, (T(537853, 1, 28).High(1100).Low(9500).Even(), 1, 0), (T(537853, 2, 27).Speed(.89).High(1000).Low(8000).Even(), .8, 0), (T(317676, 30, 30).High(1150).Low(8500).Even(), .8, 0), (T(317676, 58, 32).Speed(1.08).High(1150).Low(8500).Even(), .6, 0), (T(463381, 14, 28).High(250).Low(6000).Even(), .30, 0));
            return new Stereo(y, (double[])y.Clone()).Weave(3).L;
        }, -22, 3);
        book.Bed("colony_sits", 1, d =>
        {
            var y = Rows(27, (T(537853, 2, 27).Speed(.89).High(900).Low(4200).Even(), 1, 0), (T(630433, 8, 28).High(800).Low(4500).Even(), .6, 0));
            return new Stereo(y, (double[])y.Clone()).Weave(3).L;
        }, -28, 2);

        // White.Days and Folk.Mornings. An axe goes through a round of wood, and the two halves fall beside the block, one after the other.
        double[] splits = [17.52, 63.23, 69.95, 72.01];
        book.Takes("axe_split", 4, (k, d) => Rows(1.7, (T(533571, splits[k] - .04, .75).Speed(d.Between(.84, .92)).High(70).Low(8000).Fade(.002, .35).Even(), 1, 0), (T(386222, new[] { 0, 3.0, 12.02, 15.0 }[k] - .01, .3).Speed(.8).High(60).Low(4200).Fade(.002, .15).Even(), .55, .02), (Hits(512874, 4, 20, 55, .4, .45)[k].Speed(.95).High(110).Low(5000).Even().Fade(.002, .2), .42, d.Between(.20, .27)), (Hits(512874, 8, 20, 60, .4, .45)[k + 4].Speed(1.1).High(130).Low(4500).Even().Fade(.002, .2), .28, d.Between(.40, .55))), -18, 4);
        // Ten pegs of oak in dry sand, drawn slowly toward the feet.
        double[] draws = [4.15, 5.43, 7.27, 9.70]; book.Takes("rake_sand", 4, (k, d) => Rows(1.5, (T(496721, draws[k], .62).Speed(.55).High(350).Low(7000).Swell(.15, .5).Even(), 1, 0), (T(496721, draws[3 - k], .6).Speed(.48).High(300).Low(4500).Swell(.3, .5).Even(), .6, .18)), -23, 3);
        // A spade of wood goes into the snow and comes up full. What it throws lands on a heap, or in hot water, where it is gone with a hiss.
        double[] digs = [.36, 2.49, 5.64, 7.63, 9.76]; book.Takes("snow_shovel", 5, (k, d) => T(201888, digs[k], .8).Speed(d.Between(.82, .95)).High(160).Low(6500).Swell(.05, .35).Even(), -21, 4);
        double[] lands = [45.38, 52.1, 58.69, 65.77]; double[] Lands(int k, double low) => T(615841, lands[k], .5).Speed(.62).High(60).Low(low).Fade(.006, .4).Even(); book.Takes("snow_lands", 4, (k, d) => Lands(k, 2400), -24, 3);
        book.Takes("snow_hisses", 4, (k, d) => Rows(2.1, (Lands(k, 900), .55, 0), (T(334672, .3 + 1.1 * k, 2.0).High(1200).Low(9500).Swell(.07, 1.7).Even(), 1, .05), (T(334672, 5 + k, 1.6).Speed(.6).High(250).Low(2200).Swell(.1, 1.1).Even(), .5, .06)), -23, 4);
    }
}
