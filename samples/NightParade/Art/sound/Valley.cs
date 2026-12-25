using static System.Math;
using static Tapes;

/// <summary>The night around it, one's own body, and the drums.</summary>
static class Valley
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    /// <summary>The dry sound with its place around it, in one channel.</summary>
    private static double[] In(double[] x, Hall hall, double wet, double tail, double dry = 1) { var y = hall.Around(new(x, (double[])x.Clone()), wet, tail, dry); var m = new double[y.L.Length]; for (int i = 0; i < m.Length; i++) m[i] = .5 * (y.L[i] + y.R[i]); return m; }
    /// <summary>Two stretches of one recording, so that the ears hear a place and not a point.</summary>
    private static Stereo Wide(int id, double left, double right, double seconds, Func<double[], double[]> change) => new(change(T(id, left, seconds)), change(T(id, right, seconds)));

    public static void Make(Book book)
    {
        var far = new Hall(2.6, 1.9, 2300, 1.1, .06);
        book.Wide("bed_wind", d => Wide(344975, .5, 19.5, 21, x => x.High(150, .5).High(90).Low(3200)).Calm(-30, 3, .08, .9).Weave(3), -27, 3);
        book.Wide("bed_insects", d => new Stereo(27).Add(Wide(353551, 2, 34, 27, x => x.High(1700))).Add(Wide(390285, .2, .9, 24.5, x => x.High(1500)).Weave(2), 0, .8).Weave(4), -31, 4);
        book.Wide("bed_bells", d => Wide(353554, .5, 6.5, 6.2, x => x.High(3000)).Weave(.8), -34, 4);
        book.Takes("owl", 4, (k, d) => k switch { 0 => In(T(454842, .1, 5).High(200), far, .7, 2.4, .4), 1 => In(T(465697, .1, 4).High(200), far, .7, 2.4, .4), 2 => In(T(115607, 1, 5).High(180), far, .7, 2.4, .4), _ => In(T(454842, 5.5, 5).High(200), far, .7, 2.4, .4) }, -24);
        // A stag in autumn, two valleys away. Whoever hears it for the first time thinks it is a woman.
        book.Takes("stag", 3, (k, d) => In(T(new[] { 263489, 263487, 263488 }[k], k == 0 ? 2.2 : 0, 6).High(620).Low(4200).Speed(d.Between(1.02, 1.12)).Fade(.3, .8), far, .9, 2.6, .25), -26);

        // Oneself: through the nose, because it must not hear it. A little quicker than one would like.
        book.Bed("self_breath", 1, d => { var x = T(33939, 8.6, 13.8).High(140).Low(5200); return new Stereo(x, x).Calm(-32, 2.6, .05, .4).L.Fade(.2, .3); }, -27, 3);
        book.Bed("self_hurt", 1, d => T(33939, 1.6, 5.9).High(120).Fade(.05, .1), -20, 3); book.Bed("self_heart", 1, d => { var s = new Stereo(T(565613, .3, 13).Low(170).Low(300), T(565613, .3, 13).Low(170).Low(300)); return s.Weave(.6).L; }, -21, 3);
        Drums(book);
    }

    private static void Drums(Book book)
    {
        // Eight bars of four. The large drum leaves holes on purpose: one falls into them.
        const double Beat = 60 / 104.0; const int Bars = 8; double whole = Bars * 4 * Beat; var hall = new Hall(1.9, 1.5, 3400, 1.2, .03);
        var skin = Hits(371857, 10, 0, 29.4, 1.5, 2.2); var strike = T(170804, .02, .39);
        Stereo Ring(Stereo x, double wet) { var y = hall.Around(x, wet, 3); return y.Loop(whole); }
        double[] Big(Dice d, double f) => Stack((skin[d.Pick(skin.Length)].Strike(.2).Speed(d.Between(.58, .61)).Even(), f, 0), (strike.Speed(d.Between(.92, .98)).Fade(0, .15).Even(), .8 * f * f, 0));
        double[] Small(Dice d, double f) => Stack((skin[d.Pick(skin.Length)].Strike(.2).Speed(d.Between(1.25, 1.32)).Shape(t => Exp(-6 * t)).Even(), f, 0), (T(d.Unit() < .5 ? 218461 : 53403, 0, .3).Speed(.7).Even(), .25 * f, 0));
        book.Wide("drums_low", d =>
        {
            var y = new Stereo(whole + 1); for (int bar = 0; bar < Bars; bar++) foreach (var (at, f) in (bar % 4) switch { 0 => new[] { (0.0, 1.0), (2.5, .6) }, 1 => [(0, .8), (1.5, .5), (2, .7)], 2 => [(0, 1), (2.5, .6)], _ => [(0, .8), (1.5, .55), (2, .7), (3, .75), (3.5, .9)] }) y.Add(Big(d, f), (bar * 4 + at) * Beat + d.Between(0, .008), 1, d.Between(-.15, .15)); return Ring(y, .35);
        }, -17, 5);
        book.Wide("drums_high", d =>
        {
            var y = new Stereo(whole + 1); double[] f = [.9, .3, .45, .6, .3, .35, .7, .3]; for (int i = 0; i < Bars * 8; i++) { double g = f[i % 8]; if (i / 8 % 4 == 3 && i % 8 > 3) g = .5 + .12 * (i % 8 - 3); y.Add(Small(d, g * d.Between(.85, 1.1)), (i + (i % 2 == 1 ? .06 : 0)) * .5 * Beat + d.Between(0, .012), 1, i % 2 == 0 ? .35 : -.4); } return Ring(y, .25);
        }, -20, 5);
    }
}
