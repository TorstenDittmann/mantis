using static System.Math;
using static Tapes;

/// <summary>Amagaura: what knocks out on the water when it is still, and the noise that a village makes so that nobody has to hear it.</summary>
static class Coast
{
    /// <summary>The same tone for longer. It is walked through more slowly in pieces of a twentieth of a second, and each piece begins where it fits the end of the last one best.</summary>
    private static double[] Hold(double[] x, double seconds)
    {
        int piece = (int)(.09 * Dsp.Rate), hop = piece / 2, seek = Dsp.Rate / 80, need = (int)(seconds * Dsp.Rate), last = x.Length - piece - seek - 1; if (need <= x.Length || last < 1) return x;
        var y = new double[need + piece]; int from = 0;
        for (int at = 0; at < need; at += hop)
        {
            int want = (int)((double)at / need * last);
            if (at > 0)
            {
                // Where the last piece would have gone on.
                int ends = Min(from + hop, x.Length - hop - 1); double best = double.MinValue; int pick = want;
                for (int s = 0; s < seek; s += 2) { double fit = 0; for (int i = 0; i < hop; i += 4) fit += x[ends + i] * x[want + s + i]; if (fit > best) (best, pick) = (fit, want + s); }
                want = pick;
            }
            from = want; for (int i = 0; i < piece; i++) y[at + i] += x[from + i] * (at == 0 && i < hop ? 1 : .5 - .5 * Cos(Tau * i / piece));
        }
        return y[..need];
    }

    public static void Make(Book book)
    {
        var knock = Hits(554732, 16, 1, 50, .5, .45); var drum = Hits(371857, 10, 0, 29.4, 1.5, 2.2); var iron = Hits(609757, 12, 5, 18, .5, .56);
        // A hull is a box with air in it. It answers low and hollow, and the hills on both sides say it once more.
        book.Takes("hull_knock", 6, (k, d) =>
        {
            var wood = ((double[])knock[(k * 3 + 1) % knock.Length].Clone()).Speed(d.Between(.50, .54)).High(75).Low(1900).Shape(t => Exp(-9 * t)).Even(); var hold = ((double[])drum[k % drum.Length].Clone()).Strike(.12).Speed(.92).High(60).Low(420).Shape(t => Exp(-9 * t)).Even();
            return Rows(2.6, (wood, 1, 0), (hold, .55, .004), (((double[])wood.Clone()).Low(900), .13, .41), (((double[])wood.Clone()).Low(600), .07, .78));
        }, -16, 5);
        // Pots and lids, beaten with whatever lay next to them.
        book.Takes("coast_pot", 8, (k, d) => Rows(1.1, (((double[])iron[(k * 5 + 2) % iron.Length].Clone()).Speed(d.Between(.95, 1.5)).High(420).Low(5200).Shape(t => Exp(-9 * t)).Even(), 1, 0), (((double[])knock[(k * 2) % knock.Length].Clone()).Speed(1.25).High(200).Low(3500).Shape(t => Exp(-16 * t)).Even(), .5, 0)), -20);
        // The drum of the shrine, with an old skin.
        book.Takes("coast_drum", 5, (k, d) => Rows(1.8, (((double[])drum[(k * 2 + 1) % drum.Length].Clone()).Strike(.12).Speed(d.Between(.76, .80)).High(45).Low(1500).Shape(t => Exp(-3.6 * t)).Even(), 1, 0), (((double[])knock[(k + 5) % knock.Length].Clone()).Speed(.8).Low(2400).Shape(t => Exp(-22 * t)).Even(), .22, 0)), -17);
        // An old man hums the song of the rowers, alone, over a net. One man hummed seven notes; each keeps its own beginning and its own tremble, and is only moved a little to where the
        // tune needs it. Four lines, each as long as four beats of the drum. The last one comes home.
        (double At, double Long, double Hz)[] notes = [(.10, .60, 116), (.71, .56, 143.5), (1.29, .94, 161), (2.26, .55, 120.5), (2.83, .48, 145), (3.35, .28, 172), (3.64, .68, 160.5)];
        const double Low = 98.0, Second = 103.8, Fourth = 130.8, Fifth = 138.6, Seventh = 155.6;
        (double Hz, double Beat)[][] lines = [[(Fourth, 0), (Fourth, .9), (Fifth, 1.5), (Fourth, 2.5)], [(Low, 0), (Second, .95), (Fourth, 1.5), (Fifth, 2.3), (Fourth, 2.75)], [(Seventh, 0), (Fifth, .95), (Fourth, 1.5), (Second, 2.4)], [(Fourth, 0), (Second, .8), (Low, 1.5), (Low, 2.4)]];
        for (int line = 0; line < 4; line++) { var tune = lines[line]; book.Takes("coast_hum" + (line + 1), 2, (k, d) =>
        {
            var y = Dsp.New(3.6); int was = -1;
            for (int j = 0; j < tune.Length; j++)
            {
                // A note lasts until the next one. Only at the end of a line he needs air.
                var (hz, beat) = tune[j]; double lasts = ((j + 1 < tune.Length ? tune[j + 1].Beat : 3.15) - beat) * .9 + .06;
                int n = Enumerable.Range(0, notes.Length).Where(i => i != was && i != 5).MinBy(i => Abs(Log(notes[i].Hz / hz)) - .16 * notes[i].Long); was = n; double cents = d.Between(-14, 14);
                y.Mix(Hold(Mono(368817, notes[n].At + .05, notes[n].Long - .1).Speed(hz / notes[n].Hz * Pow(2, cents / 1200)), lasts).Even().Fade(j == 0 ? .09 : .05, j + 1 < tune.Length ? .08 : .3), .05 + beat * .9 + d.Between(-.02, .03), beat == 0 ? .9 : d.Between(.75, 1));
            }
            // An old chest, and lips that stay closed.
            return y.High(85).Low(1700).Low(2600).Bell(260, .9, 3);
        }, -24, 3); }
    }
}
