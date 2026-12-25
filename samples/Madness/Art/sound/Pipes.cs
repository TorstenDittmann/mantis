using static System.Math;

/// <summary>
/// The call of four notes, up and down, in the rhythm of te-ke-li-li. Gedney whistles it as a man does, over an open fifth. Those it belongs to have five
/// of everything, and so has their scale: five equal steps to the octave, which no piano has. The other thing had it from them, and slides into every note.
/// </summary>
static class Pipes
{
    /// <summary>The four notes over the first, in semitones.</summary>
    public static readonly double[] Man = [0, 7, 5, 0], Old = [0, 7.2, 4.8, 0];
    private static readonly double[] Time = [.17, .19, .44, .62];
    /// <summary>The note that everything in the game is tuned to: D.</summary>
    public const double Home = 62;

    /// <summary>A long steady tone on a tape: where it is, how long, and which note.</summary>
    public readonly record struct Tone(int Id, double From, double Length, double Note)
    {
        public double[] Read() => Tapes.Mono(Id, From, Length);
    }
    public static readonly Tone Lips = new(413381, 6.42, .98, 85), Lips2 = new(413381, 5.38, .82, 84), Bamboo = new(499721, 4.3, 3.3, 59.9), Bamboo2 = new(499721, 2.1, 2.0, 59.9), Jar = new(31627, .8, 7.6, 42.4), Jar2 = new(31629, .7, 5.4, 39.7), Bottle = new(352797, .45, .85, 55.4),
        Trunk = new(507467, 3.45, 1.9, 0);

    /// <summary>Play a tone at a pitch that moves. When the tape runs out it goes back, blended.</summary>
    public static double[] Play(double[] tape, double note, double seconds, Func<double, double> at, double start = 0)
    {
        var y = Dsp.New(seconds); double blend = Min(.08 * Dsp.Rate, tape.Length / 4.0), p = start * (tape.Length - 2 * blend) , lead = -1;
        double Get(double q) { int j = (int)q; if (j < 1 || j + 2 >= tape.Length) return 0; double t = q - j, a = tape[j - 1], b = tape[j], c = tape[j + 1], d = tape[j + 2]; return ((((.5 * (d - a) + 1.5 * (b - c)) * t + a - 2.5 * b + 2 * c - .5 * d) * t) + .5 * (c - a)) * t + b; }
        for (int i = 0; i < y.Length; i++)
        {
            double speed = Pow(2, (at((double)i / Dsp.Rate) - note) / 12); if (lead < 0 && p > tape.Length - blend - 4) lead = 2;
            if (lead >= 0) { double u = (p - (tape.Length - blend - 4)) / blend; y[i] = Cos(u * PI / 2) * Get(p) + Sin(u * PI / 2) * Get(lead); lead += speed; if (u >= 1) { p = lead; lead = -1; } } else y[i] = Get(p);
            p += speed;
        }
        return y;
    }

    /// <summary>The whole call.</summary>
    /// <param name="slide">Seconds that it takes from one note to the next.</param>
    /// <param name="tie">How much of the sound stays between two notes: 0 is a tongue, 1 a slide without a break.</param>
    public static double[] Call(double[] tape, double note, double low, double[] steps, Dice dice, double pace = 1, double slide = .03, double tie = .25, double shake = .08, double late = .5, double attack = .03)
    {
        var starts = new double[5]; var long_ = new double[4]; for (int k = 0; k < 4; k++) { long_[k] = Max(Time[k], attack * 2.2) * pace * dice.Between(.94, 1.06); starts[k + 1] = starts[k] + long_[k] + .02 * pace; }
        double off = dice.Between(-.12, .12), rate = dice.Between(4.6, 5.8); double[] miss = [dice.Between(-.25, .1), dice.Between(-.2, .2), dice.Between(-.12, .12), dice.Between(-.2, .05)];
        double At(double t) { int k = 0; while (k < 3 && t >= starts[k + 1] - slide * .4) k++; double from = k == 0 ? low + steps[0] - 1.2 * Min(1, slide * 20) : low + steps[k - 1] + miss[k - 1], to = low + steps[k] + miss[k], u = Dsp.Ease((t - starts[k] + slide * .4) / slide); double held = Max(0, t - starts[k] - .12); return from + (to - from) * u + off + shake * Min(1, held * 4) * Sin(Tau * rate * t); }
        double Gain(double t)
        {
            double g = 0; for (int k = 0; k < 4; k++) { double a = t - starts[k], b = starts[k] + long_[k] - t; if (a < 0 || b < -late) continue; double up = Dsp.Ease(a / attack), down = b > 0 ? 1 : Dsp.Ease(1 + b / (k == 3 ? late : .035)); g = Max(g, (k is 1 ? 1 : .86) * up * down); if (k < 3 && a > attack) g = Max(g, tie * Dsp.Ease((a - attack) / .02)); }
            return g;
        }
        return Play(tape, note, starts[4] + late, At, dice.Between(0, .3)).Shape(Gain);
    }

    /// <summary>Gedney, with the breath that goes past his lips.</summary>
    public static double[] Whistle(Dice dice, double pace = 1, double breath = .05, double low = 86)
    {
        var tone = Call(Lips.Read().High(900), Lips.Note, low, Man, dice, pace, .035, .12, .16, .07, .018); var air = Dsp.New((double)tone.Length / Dsp.Rate).Mix(Tapes.Mono(540800, 0, 3).High(1500), 0, 1); double level = tone.Loudest(.1) / Max(1e-9, air.Loudest(.1));
        int n = Dsp.Rate / 50; double held = 0; for (int i = 0; i < tone.Length; i++) { held = Max(Abs(tone[i]), held * Exp(-1.0 / n)); air[i] *= level * breath * Min(1, held * 6); }
        return tone.Mix(air);
    }

    /// <summary>An Old One, or a hollow that the wind plays like one: bamboo and glass blown through five openings that are never quite together.</summary>
    public static Stereo Choir(Dice dice, double low, double pace = 1, double breath = .3, double slide = .06, double spread = .05, double jars = .7, int mouths = 5, double attack = .05)
    {
        var y = new Stereo(1.9 * pace + 1.6); int seed = dice.Pick(1 << 30);
        for (int k = 0; k < mouths; k++)
        {
            var own = new Dice(seed); var tone = k % 2 == 0 ? Bamboo : Bamboo2; double detune = k == 0 ? 0 : dice.Between(-.14, .14);
            var x = Call(tone.Read().High(170), tone.Note, low + detune, Old, own, pace, slide, .35, .05 + .03 * k, .9, attack).Even(); if (k >= 3) x = x.Low(1400);
            y.Add(x, k == 0 ? 0 : dice.Between(0, spread), k == 0 ? 1 : .5, k == 0 ? 0 : dice.Between(-.8, .8));
        }
        for (int k = 0; k < 2 && jars > 0; k++) { var own = new Dice(seed); var tone = k == 0 ? Jar : Jar2; y.Add(Call(tone.Read(), tone.Note, low - 12 + dice.Between(-.06, .06), Old, own, pace, slide * 1.5, .5, .03, 1.1, attack * 1.6).Even(), dice.Between(0, spread), jars * .7, k == 0 ? -.4 : .4); }
        if (breath > 0) { var own = new Dice(seed); var air = Tapes.Mono(500763, 1.6, 4).High(700); var gate = Call(Bamboo.Read(), Bamboo.Note, low, Old, own, pace, slide, .4, 0, .9, attack); double held = 0, top = gate.Peak(); var a = Dsp.New(y.Seconds); for (int i = 0; i < Min(air.Length, Min(a.Length, gate.Length)); i++) { held = Max(Abs(gate[i]), held * .9994); a[i] = air[i] * held / top; } y.Add(a.Even(), 0, breath); }
        return y;
    }

    /// <summary>The wind over the mouths of the caves. It is always the same recording, so that one knows it again.</summary>
    private static Stereo Wind()
    {
        var d = new Dice(1931); var y = Choir(d, Home, 1.75, .55, .08, .05, .55, attack: .08); var air = Tapes.Mono(500763, 1.6, 6); double end = y.Seconds; return y.Add(air.Low(1600).Shape(t => Pow(Sin(PI * Clamp(t / Min(end, 5), 0, 1)), 1.5)).Even(), 0, .4);
    }

    /// <summary>What has the call from them. Beasts and pipes at once, with a throat too large for it.</summary>
    public static Stereo Throat(Dice dice, double low, double pace = 1.15, double rage = .5)
    {
        int seed = dice.Pick(1 << 30); var y = new Stereo(1.7 * pace + 2.2); double[] bent = [0, 7.2 + dice.Between(-.7, .4), 4.8 + dice.Between(-.5, .8), dice.Between(-2.6, -.8)];
        double[] Beast(int id, double from, double length, double note, double at, double drive) => Call(Tapes.Mono(id, from, length).High(90), note, at, bent, new Dice(seed), pace, .13, .8, .25, 1.4, .06).Even().Drive(drive);
        y.Add(Beast(507467, 1.75, 3.1, Trumpet, low + 12, .8 + rage), 0, .30 + .5 * rage, -.2); y.Add(Beast(507467, 1.9, 2.9, Trumpet, low + .3, .9 + rage), .04, .5 + .3 * rage, .35).Add(Beast(507467, 2.1, 2.6, Trumpet, low - 12.2, 1.1 + rage), .02, .9, 0);
        for (int k = 0; k < 4; k++) { var tone = k % 2 == 0 ? Bamboo : Jar; y.Add(Call(tone.Read(), tone.Note, low + (k % 2 == 0 ? 12 : 0) + dice.Between(-.35, .35), bent, new Dice(seed + k / 2), pace, .11, .7, .3, 1.2, .07).Even(), dice.Between(0, .09), .55 - .2 * rage, dice.Between(-.9, .9)); }
        // It bubbles: the wet of it shakes the tone.
        var wet = Dsp.Drift(y.Seconds, 21, dice); var slow = Dsp.Drift(y.Seconds, 5, dice); for (int i = 0; i < y.L.Length; i++) { double g = 1 + .45 * wet[i] + .3 * slow[i]; y.L[i] *= g; y.R[i] *= .85 * g + .15; }
        return y;
    }
    /// <summary>The note of the elephant's cry, in the stretch that is used.</summary>
    private const double Trumpet = 64.5;

    public static double[] Mono(Stereo x) { var y = new double[x.L.Length]; for (int i = 0; i < y.Length; i++) y[i] = .5 * (x.L[i] + x.R[i]); return y; }
    public static Stereo Dark(this Stereo x, double hz) => x.Each(c => c.Low(hz));

    public static void Make(Book book)
    {
        var plain = new Hall(1.1, .8, 3000, 1, .03); var cave = new Hall(4.6, 1.6, 2600, 1.3, .06); var peaks = new Hall(9, 2.6, 1500, 1.3, .35); var close = new Hall(.7, .5, 4200, 1, .01);
        // Gedney. Each time he means something else by it.
        book.Said("say_c01.juno.2", d => plain.Around(new Stereo(1.8).Add(Whistle(d, .92)), .10, .8), -21, 4);
        book.Said("say_c03.whistle", d => plain.Around(new Stereo(1.9).Add(Whistle(d, 1)), .14, .9), -21, 4);
        book.Said("say_c03.echo", d => cave.Around(new Stereo(2).Add(Whistle(d, 1.1, .08)), .45, 2.6), -22, 4);
        book.Said("say_c04.last.2", d => close.Around(new Stereo(2.4).Add(Last(d)), .12, .5), -25, 4);
        // The same recording, as it was heard by something without ears like ours.
        book.Said("say_c11.word", d => { var x = Last(new(Dice.Seed("say_c04.last.2"))).Speed(.94); return cave.Around(new Stereo(2.8).Add(x.Low(3000).Bell(1500, 3, 6)), .7, 3); }, -23, 4);
        // What answers him.
        book.Said("say_c03.whistle.2", d => peaks.Around(Choir(d, Home + 12, 1.35, .2, .1, .08, .4, attack: .1).Dark(2400), 1.3, 6, .12), -25, 4);
        book.Said("say_c03.echo.2", d => cave.Around(Choir(d, Home, 1.1, .3, .08, .08, .8, attack: .09).Dark(2600), 1.2, 4.5, .25), -23, 4);
        book.Said("say_c04.last.3", d => close.Around(Choir(d, Home, 1.04, .5, .05, .03, .7), .16, .8), -19, 4);
        book.Said("say_c11.answer", d => cave.Around(Choir(d, Home, 1.18, .35, .07, .05, .6, attack: .1), .35, 3), -21, 4);
        book.Said("say_c11.voice", d => peaks.Around(Throat(d, Home - 12, 1.45, .2).Dark(900), 1.5, 6, .15), -22, 4);
        // First it is only the wind, note for note as it played in the caves of the pass. Then the same notes have a throat.
        book.Said("say_c13.voice", d => { var x = new Stereo(8.6).Add(Wind().Dark(3200), 0, .55).Add(Wind(), 3.5, .5).Add(Throat(d, Home, 1.75, .35), 3.5, .8).Add(Throat(d, Home, 1.1, 1), 6.4, 1.25).Each(c => c.Shape(t => Dsp.Ease((8.7 - t) / .7))); return cave.Around(x, .3, 1.4); }, -13, 5);
        book.Said("wind_calls", _ => peaks.Around(Wind(), .28, 5, .9), -17, 4);
        // The wireless: twice in exactly the same way.
        foreach (string id in new[] { "c05.signal", "c05.signal.4" }) book.Said("say_" + id, _ => { var d = new Dice(5); var x = Mono(Choir(d, Home + 12, 1.1, .1, .05, .03, .3)); return Radio.Air(x, d, .5, 1.1, 1.2); }, -20, 4);

        // Without words: from somewhere on the ice, near and far.
        book.Takes("piping", 6, (k, d) => Mono(close.Around(Choir(d, Home + (k % 3 == 2 ? 4.8 : 0), d.Between(.98, 1.2), .45, .06, .04, .7), .15, .8)), -16, 5);
        book.Takes("piping_far", 5, (k, d) => Mono(peaks.Around(Choir(d, Home + (k % 2) * 4.8, d.Between(1.1, 1.3), .2, .1, .09, .5, attack: .1).Dark(2200), 1.2, 5, .15)), -19);
        book.Takes("piping_it", 5, (k, d) => Mono(close.Around(Throat(d, Home - (k % 2) * 4.8, d.Between(1, 1.25), .35 + .13 * k), .2, 1)), -13, 5);
        book.Takes("piping_it_far", 4, (k, d) => Mono(peaks.Around(Throat(d, Home - 12, d.Between(1.2, 1.5), .3).Dark(1100), 1.2, 5, .1)), -17);
        // The mouths of the caves in the pass: single notes of the old scale that swell and pass, and now and then all four.
        book.Wide("pipes", d =>
        {
            const double Long = 64; var y = new Stereo(Long + 8); double[] scale = [-12, -7.2, -2.4, 0, 2.4, 4.8, 7.2, 9.6];
            for (int k = 0; k < 26; k++)
            {
                double at = (k + d.Between(.1, .9)) * Long / 26, length = d.Between(3, 7), note = Home + scale[d.Pick(scale.Length)]; var tone = d.Unit() < .5 ? Jar : d.Unit() < .5 ? Bamboo : Jar2; var wander = Dsp.Drift(length + 1, .8, d);
                var x = Play(tone.Read(), tone.Note, length, t => note + .22 * wander[(int)(t * Dsp.Rate)] - .7 * Exp(-t * 2.2), d.Unit()).Even(); x.Shape(t => Pow(Sin(PI * Clamp(t / length, 0, 1)), 1.6)); y.Add(x.Low(d.Between(700, 2400)), at, (tone.Note < 50 ? .55 : 1) * d.Between(.25, .8), d.Between(-.9, .9));
            }
            y.Add(Choir(d, Home, 1.7, 0, .12, .1, .5, attack: .13).Dark(1700), 21, .6).Add(Choir(d, Home + 12, 1.6, 0, .12, .1, .3, attack: .13).Dark(1500), 49.5, .4);
            return new Hall(7, 2.4, 1900, 1.3, .12).Around(y, .9, 0, .35).Weave(8);
        }, -24, 4);
    }

    /// <summary>With no breath left: the first notes are mostly air, and the last one does not come out whole.</summary>
    private static double[] Last(Dice dice)
    {
        var x = Whistle(dice, 1.32, .5, 84.6); double end = (double)x.Length / Dsp.Rate; var shiver = Dsp.Drift(end, 11, dice);
        return x.Shape(t => (1 + .5 * shiver[Min(shiver.Length - 1, (int)(t * Dsp.Rate))]) * (t > end - .55 ? Dsp.Ease((end - t) / .55) * .8 : .75 + .25 * t));
    }
}
