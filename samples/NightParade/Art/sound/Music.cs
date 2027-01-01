using System.Globalization;
using static System.Math;
using static Tapes;

/// <summary>
/// What is played on the island: strings that somebody plucks and a flute of bamboo. The strings are those of a kayageum, note by note, the flute
/// is a shakuhachi. All of it stands in one old scale, E F A B C, whose half steps are what makes it sad. Each phrase is short, and between two of
/// them the game leaves long gaps, because the gap is part of it.
/// </summary>
static class Music
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    private static readonly (int Note, int Id)[] Strings = [(36, 24557), (38, 24561), (40, 24565), (43, 24571), (47, 24554), (48, 24558), (50, 24562), (52, 24566), (53, 24569), (55, 24572), (57, 24552), (59, 24555), (62, 24563), (65, 24570), (67, 24573), (71, 24556), (74, 24564)];

    private static int Note(string name) => "C D EF G A B".IndexOf(name[0]) + (name.Contains('#') ? 1 : 0) + 12 * (name[^1] - '0' + 1);

    /// <summary>Read a recording at a speed that changes, for a string that is pressed or a flute that is tilted.</summary>
    private static double[] Bent(double[] x, double seconds, Func<double, double> semitones)
    {
        var y = Dsp.New(seconds); double p = 1;
        for (int i = 0; i < y.Length && p < x.Length - 3; i++) { int j = (int)p; double t = p - j, a = x[j - 1], b = x[j], c = x[j + 1], d = x[j + 2]; y[i] = ((((.5 * (d - a) + 1.5 * (b - c)) * t + a - 2.5 * b + 2 * c - .5 * d) * t + .5 * (c - a)) * t) + b; p += Pow(2, semitones((double)i / Dsp.Rate) / 12); }
        return y;
    }

    /// <summary>One string. A soft one is darker, not only quieter. Bend is how many semitones the left hand presses it down after the stroke.</summary>
    private static double[] Pluck(int note, double force, double bend, Dice d)
    {
        var (from, id) = Strings.MinBy(s => Abs(s.Note - note) + (s.Note > note ? .3 : 0)); double off = note - from + d.Between(-.04, .04); var x = T(id).Strike(.12);
        x = Bent(x, Min(7, (double)x.Length / Dsp.Rate / Pow(2, off / 12)), t => off + (bend == 0 ? 0 : bend * Dsp.Ease((t - .18) / .16) * (1 - Dsp.Ease((t - .9) / .5)) + .12 * Sin(Tau * 5.2 * t) * Dsp.Ease((t - 1.2) / .6) * Exp(-.8 * t)));
        return x.Low(1400 + 7600 * force * force).Fade(.001, .4).Even(0, .2).Scale(force);
    }

    /// <summary>"0 E2 .8, 1.4 B3 .5 1": when, which string, how hard, and how far it is pressed. A ~ after the note repeats it, faster and faster.</summary>
    private static Stereo Koto(string score, double seconds, Dice d)
    {
        var y = new Stereo(seconds);
        foreach (string one in score.Split(','))
        {
            var w = one.Trim().Split(' '); double at = double.Parse(w[0], CultureInfo.InvariantCulture), force = double.Parse(w[2], CultureInfo.InvariantCulture), bend = w.Length > 3 ? double.Parse(w[3], CultureInfo.InvariantCulture) : 0; bool runs = w[1][0] == '~'; int note = Note(w[1].TrimStart('~'));
            void Put(double t, double f, double b) => y.Add(Pluck(note, f, b, d), Max(0, t + d.Between(-.012, .012)), 1, Clamp((note - 55) / 40.0, -.5, .5));
            if (!runs) { Put(at, force * d.Between(.93, 1.05), bend); continue; }
            double gap = .62; for (int i = 0; i < 11; i++) { Put(at, force * (.55 + .45 * Sin(PI * (i + 1) / 12.0)), 0); at += gap; gap = Max(.085, gap * .78); }
        }
        return y;
    }

    /// <summary>"A4 2.4 .6, C5 3 .8": which note, how long, how much air. A - is a breath.</summary>
    private static double[] Flute(string score, double seconds, Dice d)
    {
        var y = Dsp.New(seconds); double at = .1;
        foreach (string one in score.Split(','))
        {
            var w = one.Trim().Split(' '); double length = double.Parse(w[1], CultureInfo.InvariantCulture); if (w[0] == "-") { at += length; continue; }
            double air = double.Parse(w[2], CultureInfo.InvariantCulture); int note = Note(w[0]); var (from, id, skip) = note >= 70 ? (72.21, 499709, .8) : (64.46, 499726, .15); double off = note - from, slow = d.Between(4.3, 4.9);
            // It arrives from below, stands still, begins to tremble only late, and falls away at the end.
            var x = Bent(T(id, skip), length + .25, t => off - .85 * Exp(-t / .07) + .3 * Sin(Tau * slow * t * (1 + .06 * t)) * Dsp.Ease((t - .42 * length) / (.4 * length)) - .7 * Dsp.Ease((t - length + .1) / .35));
            x = x.Even(0, .3).Shape(t => air * (.55 + .45 * Sin(PI * Min(1, t / length))) * (1 - Dsp.Ease((t - length + .12) / .33))).Fade(.07, .05).Low(1800 + 5200 * air); y.Mix(x, at); at += length + .03;
        }
        return y;
    }

    public static void Make(Book book)
    {
        var valley = new Hall(3.4, 2.1, 2600, 1.15, .05); var room = new Hall(2.1, 1.3, 3600, 1.1, .025);
        void Strings(string family, int k, double seconds, string score, double wet = .32) => book.Wide($"{family}_{k}", d => { var dry = Koto(score, seconds + 3, d).Each(x => x.Fade(0, 3.5)); return room.Around(dry, wet, 2.5); }, -23, 3);
        // On the road at first light. It is not sure yet whether it wants to be a tune.
        Strings("tune_dawn", 0, 13, "0 E2 .7, .05 E3 .4, 1.9 B3 .45, 2.6 C4 .5, 3.5 B3 .4, 5.4 A3 .5 1, 7.2 F3 .45, 8.1 E3 .55, 10.4 B2 .35");
        Strings("tune_dawn", 1, 14, "0 A2 .6, 1.2 E4 .5, 2 F4 .55, 2.9 E4 .4, 4.6 C4 .45, 5.3 B3 .5 1, 7.6 ~A3 .4, 11.2 E3 .5");
        Strings("tune_dawn", 2, 12, "0 B3 .5, .9 C4 .4, 1.5 E4 .55, 3.4 F4 .5, 4 E4 .4, 4.7 C4 .35, 5.9 B3 .5, 7.8 E3 .5, 7.86 B2 .4, 9.8 E2 .45");
        Strings("tune_dawn", 3, 15, "0 E3 .45, 1.6 F3 .5, 2.4 A3 .45, 3.2 B3 .55, 5.6 E4 .5, 6.3 C4 .45, 7 B3 .4, 7.7 A3 .4, 8.6 F3 .45, 9.7 E3 .5, 11.8 A2 .45, 11.86 E3 .35");
        Strings("tune_dawn", 4, 13, "0 E3 .5, 1.3 B3 .4, 1.36 E4 .45, 3.8 F4 .4, 4.5 E4 .5, 6.7 C4 .4, 7.3 B3 .45, 7.9 A3 .4, 10.2 E3 .5, 10.25 E2 .5");
        Strings("tune_dawn", 5, 14, "0 A3 .5 1, 2.4 E3 .45, 3.1 F3 .45, 5.2 A3 .5, 5.8 B3 .4, 6.4 C4 .5, 9 E4 .55, 9.9 B3 .4, 12 A2 .5, 12.05 A3 .35");
        // The line on top of the picture: something new, a step that is done, and the same said once more with a damped string.
        void Line(string family, int k, double seconds, string score, double damp = 0) => book.Wide($"{family}_{k}", d => { var dry = Koto(score, seconds, d).Each(x => (damp > 0 ? x.Shape(t => Exp(-t / damp)) : x).Fade(0, .8)); return room.Around(dry, .22, 1.2); }, -26, 3);
        Line("goal_new", 0, 2.6, "0 E3 .5"); Line("goal_new", 1, 2.6, "0 B2 .5, .05 B3 .3"); Line("goal_new", 2, 2.6, "0 A3 .45"); Line("goal_new", 3, 2.6, "0 E3 .45, .06 B3 .3");
        Line("goal_done", 0, 3, "0 B3 .5, .21 E4 .5"); Line("goal_done", 1, 3, "0 A3 .45, .20 B3 .5"); Line("goal_done", 2, 3, "0 C4 .45, .19 B3 .4, .40 E4 .5"); Line("goal_done", 3, 3, "0 B3 .5, .22 E3 .5");
        Line("goal_plain", 0, 1.2, "0 E3 .4, .24 E3 .4", .10); Line("goal_plain", 1, 1.2, "0 B3 .4, .24 B3 .4", .09); Line("goal_plain", 2, 1.2, "0 A3 .4, .26 A3 .4", .10);
        // A contract taken is a word given: the low string first, and what it stands on after it.
        Line("contract_taken", 0, 4.4, "0 E2 .6, .34 B2 .45, .68 E3 .5, 1.10 F3 .4"); Line("contract_taken", 1, 4.4, "0 A2 .6, .34 E3 .45, .68 A3 .5, 1.10 B3 .4"); Line("contract_taken", 2, 4.4, "0 B2 .6, .34 E3 .45, .68 B3 .5, 1.10 C4 .4");
        // In a town by day, where somebody practises behind a wall and begins again.
        Strings("tune_town", 0, 12, "0 E4 .5, .5 F4 .4, 1 E4 .4, 1.5 C4 .45, 2 B3 .5, 3 A3 .4, 3.5 B3 .45, 4 C4 .45, 4.5 E4 .5, 6 B3 .5, 6.02 E3 .4, 7.6 E4 .4, 8.1 F4 .4, 8.6 E4 .4, 9.1 C4 .4, 9.6 B3 .5, 9.63 E3 .4", .2);
        Strings("tune_town", 1, 12, "0 A3 .5, .5 B3 .45, 1 C4 .5, 1.75 B3 .4, 2 A3 .45, 3 F3 .5, 3.5 A3 .4, 4 E3 .55, 6 A3 .45, 6.5 B3 .45, 7 C4 .5, 7.5 E4 .55, 8.3 F4 .5, 8.6 E4 .45, 9.2 C4 .4, 10 B3 .5 1", .2);
        Strings("tune_town", 2, 11, "0 ~B3 .45, 3.4 C4 .5, 3.9 B3 .45, 4.4 A3 .45, 5.4 E3 .5, 5.43 A2 .4, 7.4 F3 .45, 7.9 E3 .45, 8.9 E2 .5", .2);
        Strings("tune_town", 3, 12, "0 B3 .5, .5 C4 .4, 1 E4 .5, 2 F4 .45, 2.5 E4 .4, 3 C4 .45, 4 B3 .5, 4.03 E3 .4, 6 A3 .4, 6.5 B3 .4, 7 A3 .4, 7.5 F3 .45, 8 E3 .5, 9.5 B2 .4, 10 E3 .5", .2);
        Strings("tune_town", 4, 13, "0 E3 .5, .02 E4 .4, 1.5 C4 .4, 2 B3 .45, 3.5 E3 .4, 3.52 C4 .4, 5 B3 .4, 5.5 A3 .45, 7 F3 .5, 7.5 A3 .4, 8 B3 .5 1, 10.5 E4 .4, 11 B3 .4, 11.5 E3 .45", .2);
        Strings("tune_town", 5, 11, "0 F4 .5, .5 E4 .45, 1 F4 .4, 1.5 E4 .45, 2 C4 .4, 2.5 B3 .5, 4.5 F4 .4, 5 E4 .4, 5.5 C4 .4, 6 A3 .5, 7.5 ~E3 .4", .2);
        // Far away at night, on some ridge, and one never finds out who it is.
        void Far(int k, double seconds, string score) => book.Wide($"tune_night_{k}", d => { var x = Flute(score, seconds, d).High(220); return valley.Around(new(x, (double[])x.Clone()), .75, 3.6, .35); }, -27, 3);
        Far(0, 15, "E4 3.2 .6, F4 .7 .5, E4 2.6 .55, - .9, A4 2.1 .7, B4 3.4 .75"); Far(1, 16, "B4 3 .7, C5 .8 .7, B4 1.6 .6, A4 2.4 .6, - .8, F4 1.2 .5, E4 4 .6"); Far(2, 14, "E5 4.2 .75, C5 1 .6, B4 3 .6, - .7, A4 .7 .5, B4 3 .5"); Far(3, 15, "A4 2 .6, F4 1 .5, E4 3 .6, - 1, E4 1 .5, F4 1.4 .6, E4 4 .5");
        Far(4, 15, "B4 1 .5, C5 .6 .5, E5 3.4 .7, - .8, C5 .8 .5, B4 1.2 .55, A4 4 .6"); Far(5, 14, "E4 4.4 .65, - 1.2, B4 .8 .5, A4 1 .55, F4 .8 .5, E4 3.4 .55"); Far(6, 16, "A4 3 .65, B4 .6 .5, A4 1.8 .6, - 1, E5 2.6 .7, C5 .8 .5, B4 3.6 .6"); Far(7, 15, "F4 .8 .5, E4 3.4 .6, - .7, E4 .7 .5, A4 1 .6, B4 4.6 .7, A4 .7 .4, E4 1.4 .5");
        // The page behind the hunt. Strings and flute meet for the first time.
        book.Wide("tune_page", d =>
        {
            var dry = Koto("0 E2 .75, .06 B2 .5, 3 E3 .4, 4.4 B3 .45, 5.1 C4 .5, 6 B3 .45, 8 A3 .5 1, 9.8 F3 .45, 10.7 E3 .5, 13 A2 .6, 13.06 E3 .4, 15 C4 .45, 15.7 E4 .5, 16.6 F4 .5, 17.4 E4 .4, 19.4 B3 .5, 21.5 ~B3 .35, 25.4 A2 .5, 27 F3 .45, 28 E3 .5, 28.06 B2 .4, 30.6 E2 .55", 38, d).Each(x => x.Fade(0, 4)); var air = Dsp.New(38).Mix(Flute("E4 3.6 .5, F4 .8 .5, E4 2.8 .5, - 1.3, B4 3 .65, C5 .9 .65, B4 2.2 .6, A4 3.4 .55, - 1.4, E4 5 .5", 27, d), 9.2, .55);
            var y = room.Around(dry, .34, 3); return y.Add(valley.Around(new(air, (double[])air.Clone()), .55, 3, .45).Speed(1), 0, .8);
        }, -23, 3);
        // Before everything: one gong, and a string that waits.
        book.Wide("tune_title", d =>
        {
            var y = Koto("5 E3 .4, 7.4 F3 .45, 8.4 E3 .4, 11 B2 .5, 13.4 A3 .45 1, 16.4 ~E3 .35, 20.6 E2 .6, 24 B3 .4, 24.8 C4 .45, 25.8 B3 .4, 28.6 F3 .4, 29.8 E3 .5", 37, d).Each(x => x.Fade(0, 4)); var gong = T(375537, .3).Speed(.865).Even(); y.Add(gong, 0, .8); y.Add(gong, 20.5, .45);
            var air = Dsp.New(37).Mix(Flute("B4 4 .5, C5 .9 .5, B4 3.6 .5", 9, d), 12, .4); return room.Around(y, .4, 3).Add(valley.Around(new(air, (double[])air.Clone()), .7, 3, .3), 0, .8);
        }, -23, 3);
    }
}
