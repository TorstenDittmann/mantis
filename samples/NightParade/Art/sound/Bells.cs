using static System.Math;
using static Tapes;

/// <summary>The bell that rings by itself, and the nail with which one writes into it.</summary>
static class Bells
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // The bell that rings by itself is a real one, from a village of Hida: one stroke, and a hum that comes and goes for as long as one wants to listen. From inside one hears the bronze itself.
        book.Takes("lone_bell", 1, (k, d) => T(397352, 0.317, 19).Speed(.93).High(38).Fade(.001, 8).Even(), -13);
        // A nail on bronze: three strokes down, one across.
        book.Takes("scratch_bronze", 1, (k, d) => { var x = Dsp.New(2.6); double[] from = [.32, 3.08, 4.30, 6.35], long_ = [.42, .36, .50, .46]; for (int i = 0; i < 4; i++) x.Mix(T(547054, from[i], long_[i]).Speed(1.25).High(1400).Low(9000).Fade(.02, .08).Even(), .06 + i * .56, .8 + .06 * i); return x.Mix(T(397352, 2.0, 2.6).High(300).Fade(.3, 1).Even(), 0, .16); }, -21);
    }
}
