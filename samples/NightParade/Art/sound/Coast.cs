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
        // Hands against the silence. One woman clapped alone in a dry room; nobody here claps for joy, so the sharp edge is gone and the palms are half closed. Inside, the boards and the paper of the house answer.
        double[] claps = [1.764, 2.466, 2.806, 3.424, 7.763, 9.424, 13.63, 16.806, 18.102, 19.382, 20.012, 20.631, 21.572, 7.297, 9.064, 17.779, 18.752, 21.262, 3.124, 6.656, 6.35, 6.043, 15.205, 17.44];
        double[] Hands(Dice d, int k, double speed, double low, double soft) => Tapes.Mono(460821, claps[k] - .004, .13).Speed(speed * d.Between(.97, 1.03)).High(210).Low(low).Bell(speed > 1.2 ? 1500 : 850, .9, 3).Fade(soft, .06).Even();
        double[] House(Dice d, double[] x) => Dsp.New(.62).Mix(x, .002).Walls(d, .42, .005, .040, 9, 3000).Walls(d, .30, .031, .150, 11, 1700).Mix(((double[])x.Clone()).Bell(330, 1.6, 6).Low(700), .011, .6).Fade(.001, .25);
        book.Takes("coast_clap", 8, (k, d) => House(d, Hands(d, k, .90, 4200, .004)), -21);
        book.Takes("coast_clap_child", 8, (k, d) => House(d, Hands(d, k + 13, 1.38, 5600, .002)), -25);
        // Old Tome, outside: dry skin, no strength, and no wall that helps.
        book.Takes("coast_clap_old", 8, (k, d) => Dsp.New(.5).Mix(Hands(d, (k * 3 + 1) % 24, .76, 2700, .006), .002).Mix(Hands(d, (k * 3 + 1) % 24, .76, 1100, .01), .19, .03), -23);
        // The shell that tells the boats that they may go. One real shell, blown on a roof in the morning: it begins too low and finds its note, and the bay gives it back from two shores, the far one with less in it.
        double[] Bay(Dice d, double[] x, double room, double answer) => Dsp.New(room).Mix(x, .01).Walls(d, answer, .40, .74, 16, 1100).Walls(d, answer * .5, 1.05, 1.60, 16, 650).Fade(.01, .8);
        (int Tape, double At, double Long, double Speed)[] calls = [(78974, .36, 5.95, .78), (64830, 1.15, 6.4, .66), (78974, .36, 5.95, .74)];
        book.Takes("coast_conch", 3, (k, d) => Bay(d, Tapes.Mono(calls[k].Tape, calls[k].At, calls[k].Long).Speed(calls[k].Speed).High(120).Low(5200).Bell(500, 1, 3).Even().Fade(.03, .12), 11.6, .16), -15);
        // The first breath after nine years: the lips slip, and the note breaks before it is one.
        int[] tries = [570667, 570666, 570663];
        book.Takes("coast_conch_try", 3, (k, d) => Bay(d, Tapes.Mono(tries[k], 0, k == 1 ? .5 : .34).Speed(k == 1 ? .66 : .62).High(120).Low(3600).Even().Fade(.02, .14), 2.6, .15), -21);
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
