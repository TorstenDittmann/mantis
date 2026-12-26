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
    }
}
