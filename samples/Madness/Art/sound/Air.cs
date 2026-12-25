/// <summary>Wind, cloth, and what a room sounds like when nobody moves.</summary>
static class Air
{
    public static void Make(Book book)
    {
        // Four strengths of the same wind on a wide plain. The game fades from one into the next.
        Bed("wind_calm", 147777, 60, 55, -31, s => s.Speed(.9).Each(x => x.High(45).Low(1500)));
        Bed("wind_fresh", 147777, 50, 60, -25, s => s.Each(x => x.High(45).Through(Biquad.ShelfHigh(5200, -5))));
        Bed("wind_gale", 146914, 0, 72, -21, s => s.Each(x => x.High(38)));
        Bed("wind_storm", 146914, 2, 60, -18, s => s.Speed(.8).Each(x => x.High(36).Bell(700, .7, 3)));
        // Snow that runs along the ground is all hiss.
        Bed("drift", 574564, 20, 50, -30, s => s.Each(x => x.High(1900).High(1900)));
        // A wire, a guy rope and an edge of rock sing.
        Bed("whistle", 45642, .2, 10.6, -27, s => s.Each(x => x.High(320)), 1.6);
        Bed("tent", 569539, 2, 56, -23, s => s.Each(x => x.High(50)));
        Bed("tent_calm", 569537, 2, 50, -29, s => s.Each(x => x.High(50)));
        Bed("walls", 438895, 1, 50, -27, s => s.Each(x => x.High(40).Low(1400)));
        Bed("chimney", 482285, 2, 50, -25, s => s.Each(x => x.High(40)));
        Bed("cave", 402929, 5, 90, -33, s => s.Each(x => x.High(60)));
        // A large room that is empty: air that has not moved for a long time.
        Bed("deep", 553080, 21, 32, -34, s => s.Speed(.7).Each(x => x.High(38).Low(900)), 4);
        // Miles away the ice gives way, or a stone falls in a hall that nobody sees.
        var valley = new Hall(5.5, 2.4, 1800, 1.3, .12, 11); var halls = new Hall(6.5, 1.9, 2400, 1.2, .06, 7);
        book.Takes("ice_far", 6, (k, d) => { double[] at = [2.35, 3.2, 5.0, 5.75, 6.4, 1.45]; var x = Tapes.Mono(507890, at[k], .5).Speed(d.Between(.16, .24)).Low(900).Fade(.01, .8); return valley.Around(new(x, x), .9, 4, .3).L; }, -27, 3);
        book.Takes("stone_far", 6, (k, d) => { var x = Of(Tapes.Hits(558812, 10, 62.5, 80.8, .5, .6), k + 2).Speed(d.Between(.42, .7)).Low(1800); return halls.Around(new(x, x), 1, 5, .12).L; }, -28, 3);
        book.Takes("drip", 12, (k, d) => Of(Tapes.Hits(580931, 12, 0, 15.4, .7, 1.1), k).High(180), -26);
        book.Takes("flap", 8, (k, d) => Of(Tapes.Hits(569537, 8, 1, 57, 1.2, .8), k).High(60), -23);

        static double[] Of(double[][] cuts, int k) => cuts[k % cuts.Length];
        void Bed(string name, int id, double from, double length, double loudness, Func<Stereo, Stereo> tone, double blend = 5) => book.Wide($"bed_{name}", d => tone(Tapes.Wide(id, from, length + blend)).Calm(-20, 2.5).Weave(blend), loudness, 3);
    }
}
