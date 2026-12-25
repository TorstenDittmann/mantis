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
        book.Bed("bed_wheel", 1, d => { var x = T(263583, 12, 58).High(120).Low(7500); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -26, 2);

        // One person with a broom, slowly, and between two strokes one hears that there is nobody else. The last stroke is not finished.
        double[] sweeps = [6.0, 7.1, 8.3, 9.4, 13.5, 14.7]; book.Takes("last_broom", 1, (k, d) =>
        {
            var y = Dsp.New(19); double at = .1; for (int i = 0; i < 9; i++) { y.Mix(T(490877, sweeps[(i * 5 + 1) % 6], i == 8 ? .5 : .95).Speed(d.Between(.76, .84)).High(300).Low(8000).Fade(.14, .3).Even(), at, i == 8 ? .5 : d.Between(.75, 1)); at += i is 3 or 7 ? d.Between(2.7, 3.2) : d.Between(1.45, 1.75); }
            return y;
        }, -27);

        // Benches on boards and on earth. Somebody has sat for a long time.
        (int, double, double)[] seats = [(419976, .72, 2.2), (509460, 5.7, 1.2), (509460, 11.6, 1.3), (509460, 7.65, 1.1), (35033, 25.6, 1.4), (35033, 45.0, 1.8), (509460, 2.55, 1.0)];
        book.Takes("bench", 7, (k, d) => Rows(2.4, (T(seats[k].Item1, seats[k].Item2, seats[k].Item3).Speed(d.Between(.66, .76)).High(110).Low(4500).Fade(.02, .3).Even(), 1, 0)), -20);
    }
}
