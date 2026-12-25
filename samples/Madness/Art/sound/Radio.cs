using static System.Math;

/// <summary>
/// The wireless of 1930: a carbon microphone, a sender that is driven too hard, short waves that come back from the sky in two ways at once and cancel
/// each other, a speaker in a wooden box, and all that is in the air besides.
/// </summary>
static class Radio
{
    /// <param name="noise">How much of the sky is in it, where 1 is as loud as the voice.</param>
    /// <param name="fade">How deep the signal sinks, from 0 to 2.</param>
    public static Stereo Air(double[] voice, Dice dice, double noise = .22, double fade = .7, double before = .35, double after = .45)
    {
        double seconds = before + after + (double)voice.Length / Dsp.Rate; var x = Dsp.New(seconds).Mix(((double[])voice.Clone()).Even(-6, .3), before);
        // The microphone and the sender: little below 300 Hz and above 2.7 kHz, and bent.
        x.High(330).High(260).Bell(1150, 1.1, 5).Bell(2100, 1.6, 4).Low(2800); double level = 0; for (int i = 0; i < x.Length; i++) { level = Max(Abs(x[i]), level * .9997); x[i] *= 1 / (.18 + level); }
        x.Drive(1.7);
        // Two ways through the sky: the second comes a moment later, and that moment changes. What falls together is gone for a while.
        var way = Dsp.Drift(seconds, .55, dice); var slow = Dsp.Drift(seconds, .33, dice); var y = Dsp.New(seconds);
        for (int i = 0; i < y.Length; i++) { double p = i - (.0009 + .0006 * way[i]) * Dsp.Rate; int j = (int)Floor(p); double f = p - j, other = j >= 0 && j + 1 < x.Length ? x[j] * (1 - f) + x[j + 1] * f : 0; y[i] = (x[i] + .62 * Min(1.2, fade) * other * Sin(2.2 * slow[i] + 1)) * (1 - Min(.8, .42 * fade * (1 + slow[i]))); }
        y.Even(-6, .3);
        // The sky itself, from real receivers, louder when the signal sinks.
        var sky = Loop(Tapes.Mono(583364), seconds, dice).Even(-6, .5); var hiss = Loop(Tapes.Mono(387110), seconds, dice).Even(-6, .5); var whistle = Dsp.Drift(seconds, .25, dice); double phase = 0;
        for (int i = 0; i < y.Length; i++)
        {
            double sunk = .55 + .45 * Min(1.5, fade) * (1 + slow[i]); phase += Tau * (1450 + 380 * whistle[i]) / Dsp.Rate;
            y[i] += noise * sunk * (.8 * sky[i] + .55 * hiss[i] + .035 * Sin(phase));
        }
        // The speaker and its box.
        y.High(240).Bell(420, 2, 4).Bell(900, 3, -3).Low(3300).Low(3900).Drive(.9); int edge = (int)(.012 * Dsp.Rate); for (int i = 0; i < edge; i++) { y[i] *= (double)i / edge; y[^(i + 1)] *= (double)i / edge; }
        return new(y, y);
    }
    private static double[] Loop(double[] tape, double seconds, Dice dice) { var y = Dsp.New(seconds); double at = 0; while (at < seconds) { double most = (double)tape.Length / Dsp.Rate, piece = Min(most, seconds - at + .1), from = dice.Between(0, Max(0, most - piece)); y.Mix(Tapes.Slice(tape, from, piece).Fade(at > 0 ? .05 : .001, .05), at); at += piece - .05; if (piece < .2) break; } return y; }
}
