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
        // Winter. The low howl comes from edges of rock, and between two gusts one hears that nothing else is there.
        book.Wide("bed_frost", d => new Stereo(36).Add(Wide(30444, .5, 37, 36, x => x.High(110).Low(1500))).Add(Wide(547472, 2, 3, 18.5, x => x.High(160).Low(2600)).Weave(2), 0, .35).Weave(4), -29, 3);
        // Rain on leaves and earth, and drops from an eave for whoever stands under one.
        book.Wide("bed_rain", d => Wide(87781, 30, 66, 30, x => x.High(170).Low(8000)).Calm(-28, 2.4, .05, .6).Weave(3), -26, 2);
        book.Bed("bed_eaves", 1, d => { var x = T(240079, .2, 13.4).High(200); return new Stereo(x, (double[])x.Clone()).Weave(1).L; }, -26, 3);
        book.Bed("bed_shore", 1, d => { var x = T(587248, 17, 56).High(60).Low(7000); return new Stereo(x, (double[])x.Clone()).Weave(4).L; }, -22, 2);
        // Bamboo that knocks against bamboo.
        book.Bed("bed_bamboo", 1, d => { var x = T(67046, .3, 33).High(150).Low(6000).Speed(.8); return new Stereo(x, (double[])x.Clone()).Weave(1.5).L; }, -24, 2);
    }
}
