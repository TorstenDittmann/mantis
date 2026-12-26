using static Tapes;

/// <summary>The hunter's dog, when the rain has been enough for him.</summary>
static class Dog
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // It begins at the head and ends at the tail: ears first and dry, then all of the wet coat, then only the tag on the collar. The drops fly out of the middle of it.
        double[] coats = [4.60, 4.66, 4.56], drops = [1.98, 26.68, 55.13, 27.53, 5.03, 77.18];
        book.Takes("dog_shake", 3, (k, d) =>
        {
            var y = Dsp.New(1.9).Mix(T(435368, .14, .75).Speed(d.Between(1.1, 1.25)).High(90).Fade(.02, .3).Even(), 0, .55);
            y.Mix(T(632413, coats[k], 1.5).Speed(d.Between(.96, 1.06)).High(110).Low(9000).Swell(.22, .35).Even(), .06, 1);
            y.Mix(T(505822, .78, 1.02).Speed(d.Between(.84, .94)).High(300).Low(8000).Swell(.15, .3).Even(), .12 + .05 * k, .5);
            for (int i = 0; i < 9; i++) y.Mix(T(i % 2 == 0 ? 496303 : 391113, i % 2 == 0 ? drops[(i / 2 + k * 2) % 6] : 19.54, .2).Speed(d.Between(1.2, 1.9)).High(700).Fade(.002, .1).Even(), .3 + .14 * i + d.Between(0, .1), .16);
            return y;
        }, -20, 4);
        // One sneeze. She does it twice, and neither time on purpose.
        (int Id, double From, double Long, double Speed)[] sneezes = [(548465, .485, .50, .86), (424949, 1.15, .48, .94), (584067, .12, .44, .90), (548465, .485, .50, .78)];
        book.Takes("dog_sneeze", 4, (k, d) => T(sneezes[k].Id, sneezes[k].From, sneezes[k].Long).Speed(sneezes[k].Speed * d.Between(.97, 1.03)).High(190).Low(8500).Fade(.006, .16).Even(), -21, 4);
        // On her back in the snow: the coat rubs from one side to the other, slower each time, and at every turn comes a small grunt that nobody was meant to hear.
        double[] rubs = [28.3, 39.0, 20.9], grunts = [25.74, 26.76, 28.0, 29.36, 31.9, 41.33, 41.56, 32.52];
        book.Takes("dog_rolls", 3, (k, d) =>
        {
            double turn = d.Between(-.3, .3); var y = Dsp.New(3.1).Mix(T(452040, rubs[k], 2.4).Speed(.82).High(120).Low(3400).Even().Shape(t => .22 + .78 * System.Math.Pow(System.Math.Sin(System.Math.PI * t / (.50 + .05 * t) + turn), 2)), .02, 1);
            for (int i = 0; i < 4; i++) y.Mix(T(137981, grunts[(k * 3 + i * 2 + (i > 1 ? 1 : 0)) % 8], .34).Speed(d.Between(1.12, 1.3)).High(95).Low(1900).Fade(.03, .14).Even(), .28 + .62 * i + d.Between(-.06, .06), i == 0 ? .5 : d.Between(.42, .75));
            return y.Fade(.08, .5);
        }, -24, 4);
        // Somebody whistles for a dog, high on a mountain: short, and then long and down, thinner than one's own. The slope across the valley says it once more, and the one behind it once again.
        book.Takes("whistle_far", 2, (k, d) =>
        {
            var x = T(415500, 0, .88).Speed(k == 0 ? .90 : .86).High(900).Low(3400).Fade(.02, .12).Even(); double[] Far(double low) => ((double[])x.Clone()).High(900).Low(low).Swell(.05, .3);
            return Dsp.New(4.6).Mix(x, 0, 1).Mix(Far(2600), .09, .22).Mix(Far(2200), .21, .16).Mix(Far(1900), 1.15, .20).Mix(Far(1700), 1.27, .13).Mix(Far(1500), 2.45, .08).Mix(Far(1400), 2.63, .05);
        }, -22, 3);
    }
}
