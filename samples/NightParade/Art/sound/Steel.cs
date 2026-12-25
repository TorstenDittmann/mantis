using static System.Math;
using static Tapes;

/// <summary>
/// The blade. What sells a cut is not the edge, it is that something heavy has stopped it. So the weight is a sound of its own, dry and in the chest
/// of the player, and the wet comes a moment later, when the blade is already on its way out.
/// </summary>
static class Steel
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    private static readonly int[] Slices = [217300, 217301, 217303, 217314, 395365, 395370], Wet = [540076, 540077, 217321, 532139, 159661, 217328], Swings = [485250, 485253, 485256, 485258, 485259, 485268, 485272, 485273, 485275];

    public static void Make(Book book)
    {
        var drum = Hits(371857, 10, 0, 29.4, 1.5, 1.6); var jar = Hits(397596, 7, 0, 10.9, .6, .8); var ring = Hits(276874, 11, 0, 10.3, .4, .7); var clash = Hits(397169, 14, 0, 36, .8, 1.6);
        // One onset and nothing after it: the edge is through before one has understood that it was there.
        book.Takes("cut_edge", 8, (k, d) => Rows(.42, (T(Slices[k % 6], 0, .4).Strike().High(420).Speed(new[] { .86, 1.04, .94, 1, .9, 1.08, 1.02, .88 }[k]).Even(), 1, 0), (T(493510 + 8 * (k % 2), .1, .3).Strike().High(900).Speed(d.Between(.9, 1.15)).Even(), .5, 0), (ring[k % 11].Strike().High(3000).Shape(t => Exp(-30 * t)).Even(), .16, 0)).Shape(t => t < .04 ? 1 : Exp(-17 * (t - .04))), -12, 5);
        // A hand on the leather of a saddle, meat dropped on earth, a heavy jar, and the skin of a deep drum. All of it is over in a sixth of a second: whoever hits ten times in a row must not get tired of it.
        double[] hide = [.1, .88, 2.13, 3.04, 3.97];
        double[] Weight(int k, Dice d) => Rows(.4, (T(267922, hide[k % 5], .45).Strike().Speed(new[] { .74, .86, .8, .7, .9, .92, .68, .76 }[k % 8]).High(45).Low(3200).Even(), 1.1, 0), (T(626405, 0, .54).Strike().Speed(d.Between(.66, .8)).High(90).Low(1800).Even(), .4, 0), (T(new[] { 540075, 540076, 540077, 395365, 395370, 217293, 217292, 540076 }[k % 8], 0, .4).Strike().High(180).Low(3400).Speed(d.Between(.7, .85)).Even(), .8, 0), (jar[k % jar.Length].Strike().High(150).Speed(d.Between(.8, .95)).Low(900).Even(), .4, 0), (drum[k % drum.Length].Strike(.2).Speed(d.Between(.66, .8)).Low(130).Shape(t => Exp(-16 * t)).Even(), .5, 0)).Shape(t => t < .05 ? 1 : Exp(-15 * (t - .05))).Drive(1.6);
        book.Takes("cut_weight", 8, Weight, -9, 5); book.Takes("stab_weight", 3, (k, d) => Weight(k + 2, d).Shape(t => Min(1, Exp(-16 * (t - .06)))), -8, 5);
        book.Takes("cut_wet", 8, (k, d) => Rows(.8, (T(Wet[k % 6], 0, .9).Strike(.2).Speed(d.Between(.68, .9)).High(240).Even(), 1, 0), (T(539538, new[] { 10.8, 11.5, 12.6, 13.6 }[k % 4], .5).Speed(.8).Even(), .6, .03)).Fade(.004, .2), -16);
        book.Takes("cut_bone", 5, (k, d) => Rows(.4, (T(new[] { 109359, 183450, 183450, 183453, 109359 }[k], new[] { .78, .08, 1.45, .1, 1.02 }[k], .3).Strike().Speed(d.Between(.6, .75)).Low(4200).Shape(t => Exp(-9 * t)).Even(), 1, 0)), -15);
        book.Takes("spill", 6, (k, d) => { var y = Dsp.New(1); for (int i = 0; i < 7; i++) y.Mix(T(159661, d.Between(0, .6), .16).High(700).Speed(d.Between(.9, 1.5)).Fade(.003, .08).Even(), Pow(d.Unit(), 1.4) * .7, d.Between(.2, 1)); return y; }, -24);
        // The first stab: a long point that finds its way in, and then holds.
        book.Takes("stab_in", 4, (k, d) => Rows(.9, (T(new[] { 411742, 411743, 411742, 539538 }[k], k == 3 ? 9.15 : 0, .9).Strike(.2).Speed(d.Between(.7, .85)).Even(), 1, 0), (T(217328, 0, .8).Strike(.2).Speed(.75).High(160).Even(), .9, .03), (T(Slices[k], 0, .5).High(700).Speed(.8).Even(), .5, 0), (jar[k].Strike(.2).Speed(.7).Low(600).Even(), .5, .06)).Shape(t => Min(1, Exp(-13 * (t - .08)))), -7, 5);
        book.Takes("heart", 3, (k, d) => T(565613, new[] { .24, 1.26, 4.03 }[k], .6).High(35).Low(400).Drive(2).Fade(.01, .2), -24);
        book.Takes("stab_grip", 3, (k, d) => Rows(1.1, (T(596513, 9 + 3 * k, .8).Speed(.6).Low(2600).Fade(.1, .3).Even(), 1, 0), (T(539539, 19 + k, .8).Speed(.7).Low(2200).Fade(.1, .4).Even(), .5, .05)), -21);
        book.Takes("blade_swing", 8, (k, d) => Rows(.6, (T(Swings[k], 0, .8).Speed(d.Between(.95, 1.15)).Even(), 1, 0), (T(422512, 0, .37).Speed(d.Between(.8, 1)).Even(), .35, .06)), -18);
        // Steel on something as hard as steel. The ring stays in the wood for a while.
        // Each take is another blow with another blade, and rings on other notes. Under it horn cracks, for it is mostly a claw, and a short push into the wrists.
        (int Tape, double At, double Speed)[] blows = [(151462, 1.08, .8), (619238, 0, .7), (151458, 5.5, .92), (619225, 0, .84), (151462, 13.05, .72), (619239, 0, .78), (151458, 11.65, .68), (619226, 0, .6)]; double[] horn = [1, 3.15, 4.4, 6.8, 8.5, 10.1, 11.8, 14.7];
        book.Takes("steel_parry", 8, (k, d) => Rows(.85, (T(blows[k].Tape, blows[k].At, .75).Strike().Speed(blows[k].Speed).High(260).Even(), 1, 0), (T(blows[(k + 3) % 8].Tape, blows[(k + 3) % 8].At, .4).Strike().Speed(blows[(k + 3) % 8].Speed * .62).Shape(t => Exp(-16 * t)).Even(), .4, 0), (T(264205, horn[k], .3).Strike().Speed(d.Between(.42, .55)).Shape(t => Exp(-18 * t)).Even(), .55, 0), (T(267922, hide[k % 5], .3).Strike().Speed(d.Between(.8, 1)).Low(420).Shape(t => Exp(-20 * t)).Even(), .6, 0)).Shape(t => t < .06 ? 1 : Exp(-6.5 * (t - .06))).Drive(1.3).Fade(.0005, .15), -5.5, 5);
        book.Takes("steel_block", 6, (k, d) => Rows(.9, (ring[(k + 2) % 11].Strike().Speed(d.Between(.6, .72)).Low(5200).Shape(t => Exp(-9 * t)).Even(), 1, 0), (Hits(487080, 6, 0, 12.4)[k % 6].Speed(.8).Low(1500).Even(), .8, 0)), -12, 5);
        book.Takes("steel_ready", 3, (k, d) => T(593485, new[] { 2.7, 3.3, 3.8 }[k], .5).High(400).Fade(.1, .2), -27);
        book.Takes("steel_sheathe", 3, (k, d) => T(593485, 2.6, 1.95).High(200).Speed(d.Between(.95, 1.08)).Fade(.1, .1), -23); book.Takes("steel_click", 3, (k, d) => k == 0 ? T(593485, 5.85, .3) : k == 1 ? T(593484, 4.07, .3) : T(593485, 1.55, .25), -18);
        // What one feels more than hears.
        book.Takes("sub", 5, (k, d) => Rows(1.3, (drum[k * 2 % drum.Length].Strike(.2).Speed(d.Between(.42, .5)).Low(110).Even(), 1, 0)).Drive(1.4), -9, 5);
        book.Takes("foot_leaves", 10, (k, d) => { var a = Hits(k % 2 == 0 ? 119765 : 475496, 12, 1, 28, .35, .5); return Rows(.6, (a[k].Speed(d.Between(.88, 1)).Even(), 1, 0), (Hits(543699, 12, 5, 27.5, .3, .4)[k].Speed(.9).Low(500).Even(), .7, 0)).Shape(t => t < .07 ? 1 : Exp(-10 * (t - .07))); }, -26);
        // Straw soles: on a road of earth and grit, on boards, and in water up to the ankle.
        int[] dirt = [504350, 504227, 504351, 504231, 504226, 504210]; double[] grit = [11.4, 12.8, 14.05, 15.3, 16.5];
        book.Takes("foot_dirt", 10, (k, d) => Rows(.5, (T(dirt[k % 6], .04, .42).Speed(d.Between(.86, .96)).Even(), 1, 0), (T(490951, grit[k % 5], .4).High(500).Speed(d.Between(.9, 1)).Even(), .3, .005)), -26);
        var floor = Hits(342543, 16, 0, 15, .35, .4); int[] creak = [164520, 164500, 164504, 164508, 164513, 164510];
        book.Takes("foot_board", 10, (k, d) => Rows(.8, (floor[k * 3 % floor.Length].Speed(d.Between(.75, .85)).Low(3000).Even(), 1, 0), (T(creak[k % 6], .1, .6).Speed(d.Between(.7, .85)).Low(3800).Even(), k % 3 == 0 ? .5 : .12, .05)), -25);
        double[] snow = [0.21, 1.17, 4.71, 5.52, 6.35, 8.9, 10.17, 29.81];
        book.Takes("foot_snow", 8, (k, d) => T(451980, snow[k], .46).Speed(d.Between(.92, 1)).High(70).Low(6500).Fade(.006, .2).Even(), -26);
        var wade = Hits(265582, 14, 0, 24, .5, .6); book.Takes("foot_wet", 8, (k, d) => wade[k].Speed(d.Between(.85, 1)).High(120).Even(), -22);
        book.Takes("leaves", 7, (k, d) => T(k < 2 ? 106130 : 106129, k < 2 ? .1 : 1.2 * k, .9).Speed(d.Between(.8, .95)).Fade(.03, .4), -23); book.Takes("cloth", 7, (k, d) => T(100413, .8 + 1.6 * k, .7).Fade(.08, .25), -25);
    }
}
