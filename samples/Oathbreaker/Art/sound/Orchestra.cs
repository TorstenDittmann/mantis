using System.Collections.Concurrent;
using System.Globalization;
using static System.Math;

/// <summary>One note. Times are in beats, the pitch is a MIDI number and Word is what a singer sings on it.</summary>
sealed record Note(double At, double Length, double Pitch, double Loud, int Voice = 0, string? Word = null);

/// <summary>
/// Reads music from text: "mf D3:2 F3:1 r:1 | A2+E3:4". A chord is split into voices from low to high. Words are added with =,
/// such as D4:1=fi. The signs ppp to fff set the strength and a bar line is only for the eye.
/// </summary>
static class Sheet
{
    private static readonly Dictionary<string, double> Signs = new() { ["ppp"] = .1, ["pp"] = .2, ["p"] = .32, ["mp"] = .45, ["mf"] = .6, ["f"] = .78, ["ff"] = .92, ["fff"] = 1 };
    public static List<Note> Read(string text, double shift = 0, double at = 0)
    {
        var notes = new List<Note>(); double loud = .6, length = 1;
        foreach (string token in text.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (token == "|") continue;
            if (Signs.TryGetValue(token, out double sign)) { loud = sign; continue; }
            string[] word = token.Split('='); string[] parts = word[0].Split(':'); if (parts.Length > 1) length = double.Parse(parts[1], CultureInfo.InvariantCulture);
            if (parts[0] != "r") { int v = 0; foreach (string name in parts[0].Split('+')) notes.Add(new(at, length, Pitch(name) + shift, loud, v++, word.Length > 1 ? word[1] : null)); }
            at += length;
        }
        return notes;
    }
    public static double Pitch(string name)
    {
        int step = "C.D.EF.G.A.B".IndexOf(name[0]), i = 1; if (step < 0) throw new FormatException($"Unknown note '{name}'.");
        for (; name[i] is '#' or 'b'; i++) step += name[i] == '#' ? 1 : -1;
        return 12 * (int.Parse(name[i..], CultureInfo.InvariantCulture) + 1) + step;
    }
    public static double Beats(string text) { double sum = 0, length = 1; foreach (string token in text.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)) { if (token == "|" || Signs.ContainsKey(token)) continue; string[] p = token.Split('=')[0].Split(':'); if (p.Length > 1) length = double.Parse(p[1], CultureInfo.InvariantCulture); sum += length; } return sum; }
    /// <summary>Say a passage several times.</summary>
    public static List<Note> Again(this List<Note> notes, int times, double every) => [.. Enumerable.Range(0, times).SelectMany(k => notes.Select(n => n with { At = n.At + k * every }))];
    public static List<Note> Move(this List<Note> notes, double beats = 0, double pitch = 0, double loud = 1) => [.. notes.Select(n => n with { At = n.At + beats, Pitch = n.Pitch + pitch, Loud = Min(1, n.Loud * loud) })];
    /// <summary>Let the strength follow a curve over beats.</summary>
    public static List<Note> Swell(this List<Note> notes, params (double Beat, double Gain)[] points) { var c = new Curve(points); return [.. notes.Select(n => n with { Loud = Min(1, n.Loud * c.At(n.At)) })]; }
}

/// <summary>The players sit here. Everything they play is kept dry and near, and the hall is added at the end.</summary>
sealed class Stage(double seconds, double beat, Dice dice)
{
    public readonly Stereo Near = new(seconds), Send = new(seconds);
    public double Beat => beat; public Dice Dice => dice; public double Seconds => seconds;
    /// <summary>Far players sound mostly through the hall.</summary>
    public void Put(Stereo x, double gain, double far, double at = 0) { Near.Add(x, at, gain * (1 - .75 * far)); Send.Add(x, at, gain * (.35 + .65 * far)); }
    public void Put(double[] x, double gain, double far, double pan, double at = 0) { Near.Add(x, at, gain * (1 - .75 * far), pan); Send.Add(x, at, gain * (.35 + .65 * far), pan * .7); }
    /// <summary>Dry and hall together, folded into a loop of the given length, or with its tail when loop is 0.</summary>
    public Stereo Finish(double loop, double hall = 3.4, double wet = .8, double dark = 4600, double size = 1.25)
    {
        var y = new Hall(hall, size, dark).Of(Send, loop > 0 ? hall : hall * 1.1).Scale(wet).Add(Near).Each(c => c.High(26));
        return loop > 0 ? y.Loop(loop) : y;
    }
}

enum Bow { Long, Short, Shiver, Bite, Glass }

/// <summary>A bowed instrument: how many players, how its box colours the string and how bright it can get.</summary>
sealed record Bowed(int Players, (double Hz, double Q, double Db)[] Box, double Top, double Bright, double Vibrato, double Width, double Gleam, double Level)
{
    public static readonly Bowed Basses = new(6, [(62, 3, 5), (104, 3, 4), (190, 2, 2), (420, 2, -4), (700, 2.5, 3), (1300, 2, 4), (70, 1, -3)], 4800, .9, .5, .35, 3, -15);
    public static readonly Bowed Cellos = new(9, [(98, 4, 4), (176, 4, 5), (222, 5, 3), (330, 3, -4), (450, 4, 3), (640, 3, -3), (980, 3, 3), (1500, 2, 5), (2300, 2, 4), (3200, 3, 2), (120, 1, -4)], 7800, 1.1, 1.0, .5, 4, -18.5);
    public static readonly Bowed Violas = new(8, [(220, 4, 4), (350, 4, 4), (520, 3, -3), (780, 3, 4), (1150, 2.5, 3), (1900, 2, 4), (2800, 2, 4), (4100, 3, 1)], 9000, 1.2, 1.1, .5, 6, -22);
    public static readonly Bowed Violins = new(12, [(280, 4, 4), (460, 4, 5), (570, 4, 3), (800, 3, -4), (1200, 2.5, 2), (2400, 2, 4), (3300, 1.8, 5), (5000, 3, 1)], 12500, 1.6, 1.6, .6, 10, -26);
    public static readonly Bowed Cello = Cellos with { Players = 1, Vibrato = 1.35, Width = 0 };
    public static readonly Bowed Viola = Violas with { Players = 1, Vibrato = 1.3, Width = 0 };
}

static class Orchestra
{
    // ---------------------------------------------------------------- strings

    /// <summary>
    /// A row of string players. Each draws their own bow over their own string: a saw wave whose corner is rough with rosin,
    /// a little out of tune and out of time with the neighbour, with a vibrato that wakes up after the note has begun.
    /// </summary>
    public static void Strings(this Stage stage, Bowed kind, List<Note> notes, double gain, double pan = 0, double far = .4, Bow bow = Bow.Long, double glide = .07)
    {
        int voices = notes.Count == 0 ? 0 : notes.Max(n => n.Voice) + 1; var sum = new Stereo(stage.Seconds); var dice = stage.Dice;
        for (int v = 0; v < voices; v++)
        {
            var line = notes.Where(n => n.Voice == v).OrderBy(n => n.At).ToList(); int players = Max(1, kind.Players / (voices > 2 ? 2 : 1));
            for (int p = 0; p < players; p++) Player(stage, kind, line, bow, glide, sum, players == 1 ? 0 : kind.Width * (2.0 * p / (players - 1) - 1), players, new(dice.Pick(int.MaxValue)));
        }
        int box = 11; double lowest = kind.Box[0].Hz; sum.Each(c => c.Wood(lowest * 1.6, Min(9000, kind.Top), 46, .9, box++));
        foreach (var (hz, q, db) in kind.Box) sum.Each(c => c.Bell(hz, q, db));
        sum.Each(c => c.Through(Biquad.ShelfHigh(1500, kind.Gleam)).Low(kind.Top, .6).Low(kind.Top * 1.9, .6));
        double a = (pan + 1) * PI / 4; sum.L.Scale(Cos(a) * Sqrt(2)); sum.R.Scale(Sin(a) * Sqrt(2)); stage.Put(sum, gain * Dsp.Db(kind.Level + bow switch { Bow.Short => 9, Bow.Bite => 5, Bow.Glass => 3, Bow.Shiver => -1, _ => 0 }), far);
    }

    private static void Player(Stage stage, Bowed kind, List<Note> line, Bow bow, double glide, Stereo into, double pan, int players, Dice dice)
    {
        int n = into.L.Length; double beat = stage.Beat, tune = players == 1 ? 0 : (.05 + .02 * kind.Gleam / 6) * dice.Gauss(), late = players == 1 ? 0 : .012 + .011 * dice.Gauss(), phase = dice.Unit(), rate = dice.Between(4.9, 6.1), wobblePhase = dice.Between(0, Tau);
        var drift = Dsp.Drift(stage.Seconds, .9, dice); var shake = Dsp.Drift(stage.Seconds, 3.1, dice); double left = Cos((pan + 1) * PI / 4) / Sqrt(players), right = Sin((pan + 1) * PI / 4) / Sqrt(players);
        double pitch = double.NaN, rosin = 0, s1 = 0, s2 = 0, g = 0, a1 = 1, k = 1.25, shiverPhase = dice.Unit(), shiver = dice.Between(10.5, 13.5), dc = 0;
        for (int j = 0; j < line.Count; j++)
        {
            var note = line[j]; double start = note.At * beat + late + (bow is Bow.Short or Bow.Bite ? .3 : 1) * .006 * dice.Gauss(), end = (note.At + note.Length) * beat + late;
            bool tied = bow == Bow.Long && j + 1 < line.Count && line[j + 1].At * beat < end + .03, from = bow == Bow.Long && j > 0 && line[j - 1].At + line[j - 1].Length > note.At - .03 / beat;
            double attack = bow switch { Bow.Short => .012, Bow.Bite => .02, Bow.Shiver => .06, Bow.Glass => .5, _ => .05 + .14 * (1 - note.Loud) }, release = bow switch { Bow.Short => .09, Bow.Bite => .12, Bow.Glass => .9, _ => tied ? .06 : .2 };
            if (bow == Bow.Short) end = Min(end, start + .13); if (bow == Bow.Bite) end = Min(end, start + .6 * note.Length * beat + .08);
            double loud = note.Loud * dice.Between(.92, 1.06), tone = Dsp.Hz(note.Pitch) is var hz ? Log2(hz) : 0; if (double.IsNaN(pitch) || !from) pitch = tone;
            int first = Max(0, (int)(start * Dsp.Rate)), last = Min(n, (int)((end + release) * Dsp.Rate)); double pull = 1 - Exp(-1 / (glide * .35 * Dsp.Rate)), level = 0;
            for (int i = first; i < last; i++)
            {
                double t = (double)i / Dsp.Rate - start, e = Min(1, t / attack), r = t > end - start ? Max(0, 1 - (t - (end - start)) / release) : 1; e = e * e * (3 - 2 * e) * r * r * (3 - 2 * r);
                if (from && t < .12) e = Max(e * 1, 0) * .0 + (.55 + .45 * Min(1, t / .1)) * r;
                double body = bow switch { Bow.Short => Exp(-t / .07), Bow.Bite => .55 + .45 * Exp(-t / .11), Bow.Shiver => .42 + .58 * Abs(Sin(PI * (shiverPhase += (shiver + 1.6 * shake[i]) / Dsp.Rate))), _ => 1 + .1 * shake[i] };
                level = e * body * loud; pitch += (tone - pitch) * pull;
                double vib = kind.Vibrato * (bow is Bow.Short or Bow.Glass ? .1 : 1) * Dsp.Ease((t - .16) / .5) * (.6 + .5 * loud) * .0095 * Sin(wobblePhase += Tau * (rate + .5 * shake[i]) / Dsp.Rate);
                double step = Pow(2, pitch + (tune + .05 * drift[i]) / 12 + vib) / Dsp.Rate; phase += step; if (phase >= 1) phase -= 1;
                // The saw of a stick and a slip, smoothed where it jumps.
                double x = 2 * phase - 1; if (phase < step) { double u = phase / step; x -= u + u - u * u - 1; } else if (phase > 1 - step) { double u = (phase - 1) / step; x -= u * u + u + u + 1; }
                // The hair of the bow hisses most right after each slip.
                rosin += .42 * (dice.White() - rosin); double hair = rosin * (.10 + .55 * Exp(-9 * phase)) * (1 + 1.6 * Exp(-t / .05)) * (bow is Bow.Glass ? 3.2 : bow is Bow.Short or Bow.Bite ? 1 + 2.5 * Exp(-t / .03) : 1);
                if ((i & 15) == 0) { double cut = 700 + kind.Bright * (Pow(2, pitch) * 2.2 + 1500 + 6500 * Pow(level, 1.3)) * (bow == Bow.Glass ? 1.6 : 1); g = Tan(PI * Min(cut, 18000) / Dsp.Rate); a1 = 1 / (1 + g * (g + k)); }
                double input = x + hair, v3 = input - s2, v1 = a1 * (s1 + g * v3), v2 = s2 + g * v1; s1 = 2 * v1 - s1; s2 = 2 * v2 - s2;
                double y = (bow == Bow.Glass ? v2 * .35 + (input - k * v1 - v2) * .3 + v1 : v2) * level; dc += .002 * (y - dc); y -= dc; into.L[i] += y * left; into.R[i] += y * right;
            }
        }
    }

    // ---------------------------------------------------------------- choir

    /// <summary>Where a throat rings for each vowel, for basses, tenors, altos and sopranos.</summary>
    private static readonly Dictionary<char, (double[] Hz, double[] Db, double[] Wide)>[] Throats =
    [
        new() { ['a'] = ([600, 1040, 2250, 2450, 2750], [0, -7, -9, -9, -20], [60, 70, 110, 120, 130]), ['e'] = ([400, 1620, 2400, 2800, 3100], [0, -12, -9, -12, -18], [40, 80, 100, 120, 120]), ['i'] = ([250, 1750, 2600, 3050, 3340], [0, -24, -16, -22, -28], [60, 90, 100, 120, 120]), ['o'] = ([400, 750, 2400, 2600, 2900], [0, -11, -21, -20, -40], [40, 80, 100, 120, 120]), ['u'] = ([350, 600, 2400, 2675, 2950], [0, -16, -32, -28, -36], [40, 80, 100, 120, 120]), ['m'] = ([240, 900, 2200, 2700, 3000], [0, -30, -38, -42, -50], [60, 180, 200, 220, 220]) },
        new() { ['a'] = ([650, 1080, 2650, 2900, 3250], [0, -6, -7, -8, -22], [80, 90, 120, 130, 140]), ['e'] = ([400, 1700, 2600, 3200, 3580], [0, -14, -12, -14, -20], [70, 80, 100, 120, 120]), ['i'] = ([290, 1870, 2800, 3250, 3540], [0, -15, -18, -20, -30], [40, 90, 100, 120, 120]), ['o'] = ([400, 800, 2600, 2800, 3000], [0, -10, -12, -12, -26], [70, 80, 100, 130, 135]), ['u'] = ([350, 600, 2700, 2900, 3300], [0, -18, -17, -14, -26], [40, 60, 100, 120, 120]), ['m'] = ([260, 950, 2300, 2800, 3200], [0, -30, -36, -40, -48], [60, 180, 200, 220, 220]) },
        new() { ['a'] = ([800, 1150, 2800, 3500, 4950], [0, -4, -20, -36, -60], [80, 90, 120, 130, 140]), ['e'] = ([400, 1600, 2700, 3300, 4950], [0, -20, -26, -32, -60], [60, 80, 120, 150, 200]), ['i'] = ([350, 1700, 2700, 3700, 4950], [0, -20, -26, -32, -60], [50, 100, 120, 150, 200]), ['o'] = ([450, 800, 2830, 3500, 4950], [0, -9, -16, -28, -55], [70, 80, 100, 130, 135]), ['u'] = ([325, 700, 2530, 3500, 4950], [0, -12, -28, -38, -64], [50, 60, 170, 180, 200]), ['m'] = ([300, 1000, 2500, 3300, 4500], [0, -28, -38, -44, -60], [70, 180, 200, 220, 220]) },
        new() { ['a'] = ([800, 1150, 2900, 3900, 4950], [0, -6, -28, -20, -50], [80, 90, 120, 130, 140]), ['e'] = ([350, 2000, 2800, 3600, 4950], [0, -20, -15, -36, -56], [60, 100, 120, 150, 200]), ['i'] = ([270, 2140, 2950, 3900, 4950], [0, -12, -26, -26, -44], [60, 90, 100, 120, 120]), ['o'] = ([450, 800, 2830, 3800, 4950], [0, -11, -22, -22, -50], [70, 80, 100, 130, 135]), ['u'] = ([325, 700, 2700, 3800, 4950], [0, -16, -32, -36, -60], [50, 60, 170, 180, 200]), ['m'] = ([320, 1000, 2600, 3600, 4800], [0, -28, -38, -44, -60], [70, 180, 200, 220, 220]) },
    ];

    /// <summary>
    /// Singers. Part is 0 for basses to 3 for sopranos. A word such as "ser" is sung as its vowel, with the consonants
    /// spoken around it by everyone not quite together. Without a word they sing on `vowel`.
    /// </summary>
    public static void Choir(this Stage stage, int part, List<Note> notes, double gain, double pan = 0, double far = .7, string vowel = "a", int singers = 9, double breath = .05, double glide = .09, double vibrato = 1)
    {
        var sum = new Stereo(stage.Seconds); int voices = notes.Count == 0 ? 0 : notes.Max(n => n.Voice) + 1;
        for (int v = 0; v < voices; v++) { var line = notes.Where(n => n.Voice == v).OrderBy(n => n.At).ToList(); for (int p = 0; p < singers; p++) Singer(stage, Throats[part], line, sum, singers == 1 ? 0 : .8 * (2.0 * p / (singers - 1) - 1), singers, vowel, breath, glide, vibrato, new(stage.Dice.Pick(int.MaxValue))); }
        double a = (pan + 1) * PI / 4; sum.L.Scale(Cos(a) * Sqrt(2)); sum.R.Scale(Sin(a) * Sqrt(2)); stage.Put(sum, gain * Dsp.Db(new[] { -9.0, -9, -14, -15 }[part] + (singers == 1 ? 5 : 0)), far);
    }

    private static readonly string Vowels = "aeioum";
    private static void Singer(Stage stage, Dictionary<char, (double[] Hz, double[] Db, double[] Wide)> throat, List<Note> line, Stereo into, double pan, int singers, string vowel, double breath, double glide, double vibrato, Dice dice)
    {
        int n = into.L.Length; double beat = stage.Beat, tune = singers == 1 ? 0 : .07 * dice.Gauss(), late = singers == 1 ? 0 : .02 + .016 * dice.Gauss(), size = 1 + (singers == 1 ? 0 : .035 * dice.Gauss()), phase = dice.Unit(), rate = dice.Between(4.8, 5.9), wobble = dice.Between(0, Tau);
        double left = Cos((pan + 1) * PI / 4) / Sqrt(singers), right = Sin((pan + 1) * PI / 4) / Sqrt(singers); var drift = Dsp.Drift(stage.Seconds, 1.3, dice); var shake = Dsp.Drift(stage.Seconds, 4.2, dice);
        double[] hz = new double[5], amp = new double[5], wide = new double[5], z1 = new double[5], z2 = new double[5], b0 = new double[5], c1 = new double[5], c2 = new double[5]; bool set = false; double pitch = double.NaN, tilt = 0, air = 0, last1 = 0;
        for (int j = 0; j < line.Count; j++)
        {
            var note = line[j]; string word = note.Word ?? vowel; int at = word.IndexOfAny(['a', 'e', 'i', 'o', 'u']); if (at < 0) at = word.IndexOf('m'); char now = word[at], next = at + 1 < word.Length && Vowels.Contains(word[at + 1]) ? word[at + 1] : now; string before = word[..at], after = next == now ? word[(at + 1)..] : "";
            double start = note.At * beat + late, end = (note.At + note.Length) * beat + late; bool from = j > 0 && line[j - 1].At + line[j - 1].Length > note.At - .02, to = j + 1 < line.Count && line[j + 1].At < note.At + note.Length + .02;
            double attack = from ? .05 : .09 + .16 * (1 - note.Loud), release = to ? .05 : .28, loud = note.Loud * dice.Between(.93, 1.05), tone = Log2(Dsp.Hz(note.Pitch)); if (double.IsNaN(pitch) || !from) pitch = tone - .06 / 12;
            // The voice stops for hard consonants, and hums through soft ones.
            double gap = before.IndexOfAny(['t', 'd', 'b', 'q', 'p', 'k']) >= 0 ? .07 : before.IndexOfAny(['f', 's']) >= 0 ? .09 : 0; double hum = before.IndexOfAny(['m', 'v', 'n', 'r']) >= 0 ? .09 : 0; bool closes = after.EndsWith('m') || after.EndsWith('n');
            Speak(into, before, start, loud, left, right, dice); if (after.Length > 0 && !closes) Speak(into, after, end - .06, loud * .6, left, right, dice);
            int first = Max(0, (int)(start * Dsp.Rate)), stop = Min(n, (int)((end + release) * Dsp.Rate)); double pull = 1 - Exp(-1 / (glide * .35 * Dsp.Rate)); double skirt = 0;
            for (int i = first; i < stop; i++)
            {
                double t = (double)i / Dsp.Rate - start, rest = end - start - t, e = Dsp.Ease((t - gap) / attack) * (rest < 0 ? Dsp.Ease(1 + rest / release) : 1); if (from && gap == 0) e = Max(e, rest < 0 ? 0 : .7);
                if (from && gap > 0 && t < gap) e = Max(e, .6 * (1 - Dsp.Ease(t / .025)));
                pitch += (tone - pitch) * pull;
                if ((i & 31) == 0)
                {
                    // Move the throat toward the sound of the moment.
                    char mouth = t < hum ? 'm' : closes && rest < .16 ? 'm' : t > .45 * (end - start) ? next : now; var (fh, fd, fw) = throat[mouth]; double speed = set ? .02 : 1; set = true;
                    for (int f = 0; f < 5; f++)
                    {
                        hz[f] += (fh[f] * size - hz[f]) * speed; amp[f] += (Dsp.Db(fd[f] + (f == 0 ? 0 : 9 * (loud - .6))) - amp[f]) * speed; wide[f] += (fw[f] * 1.15 - wide[f]) * speed;
                        // A singer opens the throat when the note climbs over its first ring.
                        double centre = f == 0 ? Max(hz[0], Pow(2, pitch) * 1.02) : hz[f], r = Exp(-PI * wide[f] / Dsp.Rate); c1[f] = 2 * r * Cos(Tau * centre / Dsp.Rate); c2[f] = -r * r; b0[f] = (1 - r) * amp[f] * Sqrt(1 + r * r - 2 * r * Cos(2 * Tau * centre / Dsp.Rate));
                    }
                }
                double vib = vibrato * Dsp.Ease((t - .25) / .7) * (.0135 + .008 * loud) * Sin(wobble += Tau * (rate + .5 * shake[i]) / Dsp.Rate);
                double step = Pow(2, pitch + (tune + .09 * drift[i] + .03 * shake[i]) / 12 + vib) / Dsp.Rate; phase += step; if (phase >= 1) phase -= 1;
                double x = 2 * phase - 1; if (phase < step) { double u = phase / step; x -= u + u - u * u - 1; } else if (phase > 1 - step) { double u = (phase - 1) / step; x -= u * u + u + u + 1; }
                // The folds close with a snap: brighter than a plain saw, softer when sung softly.
                double snap = x - last1; last1 = x; tilt += (.08 + .5 * loud) * (snap - tilt); air += .6 * (dice.White() - air); double source = -tilt * 5.5 + .25 * x + breath * air * (1.2 - loud) * (.5 + phase);
                double y = 0; for (int f = 0; f < 5; f++) { double w = b0[f] * source + c1[f] * z1[f] + c2[f] * z2[f]; z2[f] = z1[f]; z1[f] = w; y += (f & 1) == 0 ? w : -w; }
                skirt += .002 * (y - skirt); y = (y - skirt) * e * (.35 + .65 * loud) * loud * 9; into.L[i] += y * left; into.R[i] += y * right;
            }
        }
    }

    // Consonants: air through a narrow place, or a stop that bursts.
    private static void Speak(Stereo into, string sounds, double at, double loud, double left, double right, Dice dice)
    {
        foreach (char c in sounds)
        {
            (double hz, double q, double len, double gain, bool burst) = c switch { 's' => (6200, 1.6, .10, .22, false), 'f' => (4200, .5, .09, .10, false), 't' => (4600, 1, .035, .3, true), 'd' => (3400, 1, .025, .2, true), 'b' => (700, 1, .02, .25, true), 'q' or 'k' => (1900, 1.6, .035, .3, true), 'p' => (1000, .8, .025, .25, true), 'h' => (1500, .5, .08, .08, false), _ => (0.0, 1.0, 0.0, 0.0, false) };
            if (gain == 0) continue;
            var noise = Dsp.White(len, dice).Band(hz * dice.Between(.93, 1.07), q).Shape(t => burst ? Exp(-t / (len * .3)) : Sin(PI * Min(1, t / len))); double start = at + dice.Between(-.012, .012) + (burst ? .045 : 0);
            into.L.Mix(noise, start, gain * loud * left * 2); into.R.Mix(noise, start, gain * loud * right * 2);
        }
    }

    // ---------------------------------------------------------------- struck strings

    private static readonly ConcurrentDictionary<string, Lazy<double[]>> Kept = [];
    private static double[] Keep(string key, Func<Dice, double[]> make) => Kept.GetOrAdd(key, k => new(() => make(new(Dice.Seed(k))))).Value;

    private static double[] Struck(double pitch, double loud, int take, double hard, double ring)
    {
        int power = (int)Round(loud * 8); double bright = Clamp(hard * .6 + .5 * power / 8.0, 0, 1);
        return Keep(FormattableString.Invariant($"cimbalom/{pitch:F2}/{power}/{take}/{hard:F2}/{ring:F2}"), dice =>
        {
            double f0 = Dsp.Hz(pitch), stiff = .00011 * Pow(2, (pitch - 60) / 14), last = 5.2 * Pow(2, (57 - pitch) / 22) * ring, strike = dice.Between(.085, .105); var force = Dsp.New(.012); force.Push(0, .0011 - .00095 * bright, 1);
            var modes = new List<Mode>();
            foreach (double cents in new[] { -2.1, -.6, .5, 1.9 })
                for (int n = 1; n <= 44; n++)
                {
                    double hz = f0 * n * Sqrt(1 + stiff * n * n) * Pow(2, (cents + .4 * dice.Gauss()) / 1200); if (hz > 15000) break;
                    double t60 = last / (1 + .012 * n * n * f0 / 220 + .10 * n) * dice.Between(.85, 1.15); modes.Add(new(hz, t60, Sin(PI * n * strike) / Pow(n, .55)));
                    // Two ways of swinging die at different speeds, so the tone falls fast and then sings on.
                    if (n < 14) modes.Add(new(hz * 1.0007, t60 * .28, 1.4 * Sin(PI * n * strike) / Pow(n, .5)));
                }
            var y = Dsp.Ring(force, Min(7, last * 1.1), modes);
            var board = Dsp.White(.12, dice).Shape(t => Exp(-t / .012)); foreach (var (hz, q) in new[] { (145.0, 4.0), (310, 5), (560, 5) }) y.Mix(((double[])board.Clone()).Band(hz, q), 0, .5 * bright);
            y.Mix(Dsp.White(.02, dice).High(2500).Shape(t => Exp(-t / .0016)), 0, .16 * bright);
            return y.Bell(190, 2, 2).Bell(420, 2.5, 3).Bell(1050, 1.5, 2).High(60).Level(1);
        });
    }
    /// <summary>One struck note by itself.</summary>
    public static double[] Hammer(double pitch, double loud, double hard = .35) => (double[])Struck(pitch, loud, 0, hard, 1).Clone();

    /// <summary>
    /// A cimbalom: four steel strings for every note, struck near one end by a thin hammer, over a flat board of spruce.
    /// Hard from 0, wrapped in cotton, to 1, bare wood.
    /// </summary>
    public static void Cimbalom(this Stage stage, List<Note> notes, double gain, double pan = .2, double far = .3, double hard = .6, double ring = 1, double loose = .006)
    {
        int count = 0;
        foreach (var note in notes)
        {
            var tone = Struck(note.Pitch, note.Loud, count++ % 3, hard, ring);
            double place = pan + .25 * (note.Pitch - 62) / 24, at = note.At * stage.Beat + loose * stage.Dice.Gauss(); stage.Put(tone, 1.7 * gain * Pow(note.Loud, 1.3), far, Clamp(place, -.9, .9), Max(0, at));
        }
    }
    /// <summary>Two hammers in quick turns on one note or between two, as cimbalom players hold a long note.</summary>
    public static List<Note> Roll(IEnumerable<Note> notes, double perBeat) => [.. notes.SelectMany(n => Enumerable.Range(0, Max(1, (int)Round(n.Length * perBeat))).Select(k => n with { At = n.At + k / perBeat, Length = 1 / perBeat, Loud = n.Loud * (k == 0 ? 1 : .62 + .1 * (k & 1)) * (.8 + .4 * Sin(PI * k / Max(1, n.Length * perBeat))) }))];

    /// <summary>A plucked string of the low strings.</summary>
    public static void Pluck(this Stage stage, List<Note> notes, double gain, double pan = -.2, double far = .35)
    {
        int count = 0;
        foreach (var note in notes)
        {
            int take = count++ % 4, power = (int)Round(note.Loud * 6);
            var tone = Keep(FormattableString.Invariant($"pluck/{note.Pitch:F2}/{power}/{take}"), dice =>
            {
                double f0 = Dsp.Hz(note.Pitch); var modes = new List<Mode>(); var force = Dsp.New(.02); force.Push(0, .0011 - .0007 * power / 6, 1);
                for (int p = 0; p < 4; p++) { double tune = Pow(2, 6 * dice.Gauss() / 1200); for (int n = 1; n < 26; n++) { double hz = f0 * n * tune * (1 + .00005 * n * n); if (hz < 6000) modes.Add(new(hz, 1.3 * Pow(2, (45 - note.Pitch) / 20) / (1 + .22 * n), Sin(PI * n * .19) / Pow(n, .8))); } }
                return Dsp.Ring(force, 2.4, modes).Mix(Dsp.White(.05, dice).Low(1400).High(200).Shape(t => Exp(-t / .004)), 0, .02).Wood(150, 4000, 30, .8, 3).Bell(180, 3, 4).Bell(98, 3, 3).Level(1);
            });
            stage.Put(tone, 1.5 * gain * Pow(note.Loud, 1.2), far, pan, Max(0, note.At * stage.Beat + .009 * stage.Dice.Gauss()));
        }
    }

    // ---------------------------------------------------------------- organ

    /// <summary>
    /// A pipe organ. Stops name the ranks: b 32 foot, B 16 foot pedal, P principal 8, F flute 8, O octave 4, Q twelfth, S fifteenth, M mixture, R reed 16, V voix celeste.
    /// </summary>
    public static void Organ(this Stage stage, List<Note> notes, string stops, double gain, double far = .75, double pan = 0)
    {
        Parallel.ForEach(notes.Select((n, i) => (Note: n, Seed: stage.Dice.Pick(int.MaxValue))).ToArray(), item =>
        {
            var note = item.Note; var dice = new Dice(item.Seed); double start = note.At * stage.Beat, length = note.Length * stage.Beat; var y = new Stereo(length + .35);
            foreach (char stop in stops)
            {
                (double foot, double[] harmonics, double level, double chiff)[] ranks = stop switch
                {
                    'b' => [(.25, [1, .5, .22, .1, .05], 1.1, .1)], 'B' => [(.5, [1, .45, .3, .14, .1, .05, .04], .9, .15)], 'F' => [(1, [1, .06, .16, .02, .04], .8, .35)],
                    'P' => [(1, [1, .62, .42, .26, .2, .13, .1, .07, .05, .04, .03, .02], .6, .25)], 'O' => [(2, [1, .5, .34, .2, .13, .08, .05, .03], .36, .3)], 'Q' => [(3, [1, .4, .2, .08], .16, .2)], 'S' => [(4, [1, .4, .2, .1], .2, .3)],
                    'M' => [(6, [1, .3, .12], .09, .1), (8, [1, .3, .1], .1, .1), (12, [1, .2], .055, .1)], 'V' => [(1.0045, [1, .7, .5, .34, .24, .16, .1, .07, .05], .3, .05), (.9975, [1, .7, .5, .34, .24, .16, .1, .07, .05], .3, .05)],
                    'R' => [(.5, [.6, .8, 1, .95, .85, .75, .66, .55, .46, .4, .33, .28, .23, .19, .16, .13, .11, .09, .07, .06], .24, 0)], _ => []
                };
                foreach (var (foot, harmonics, level, chiff) in ranks)
                {
                    double f0 = Dsp.Hz(note.Pitch) * foot * Pow(2, 1.6 * dice.Gauss() / 1200); if (f0 > 9000) continue; double side = .75 * dice.White(), speak = Clamp(9 / f0, .012, .16) + .012; var pipe = Dsp.New(y.Seconds); var sway = Dsp.Drift(y.Seconds, 2.4, dice);
                    for (int h = 0; h < harmonics.Length; h++)
                    {
                        double hz = f0 * (h + 1); if (hz > 14000) break; double phase = dice.Between(0, Tau), a = level * harmonics[h] * dice.Between(.8, 1.2), wake = speak * (1 + .25 * h);
                        double re = Cos(phase), im = Sin(phase), cr = 1, ci = 0, e = 0, slope = 0;
                        for (int i = 0; i < pipe.Length; i++)
                        {
                            // The pitch and the strength change slowly, so look at them every 32 samples and turn a pointer in between.
                            if ((i & 31) == 0)
                            {
                                double t = (double)i / Dsp.Rate, turn = Tau * hz * (1 + .0006 * sway[i] - .012 * Exp(-t / speak * 2)) / Dsp.Rate, soon = t + 32.0 / Dsp.Rate, size = Sqrt(re * re + im * im); if (t > length + .22) break; (cr, ci, re, im) = (Cos(turn), Sin(turn), re / size, im / size);
                                slope = (Dsp.Ease(soon / wake) * (soon > length ? Dsp.Ease(1 - (soon - length) / .22) : 1) * a * (1 + .04 * sway[i]) - e) / 32;
                            }
                            e += slope; (re, im) = (re * cr - im * ci, re * ci + im * cr); pipe[i] += e * im;
                        }
                    }
                    if (chiff > 0) { var spit = Dsp.White(.09, dice).Band(Min(9000, f0 * 3.1), 2).Shape(t => Dsp.Ease(t / .006) * Exp(-t / .022)); pipe.Mix(spit, 0, chiff * level * .9); }
                    pipe.Mix(Dsp.White(y.Seconds, dice).Band(Min(8000, f0 * 2.2 + 400), .8).Shape(t => t > length ? Max(0, 1 - (t - length) / .1) : Dsp.Ease(t / .05)), 0, .006 * level); y.Add(pipe, 0, 1, side * .7 + pan);
                }
            }
            lock (stage) stage.Put(y, gain * note.Loud * .056, far, start);
        });
    }

    // ---------------------------------------------------------------- brass

    /// <summary>Trombones and horns: the harder they are blown, the more the wave steepens and the brighter they get.</summary>
    public static void Brass(this Stage stage, List<Note> notes, double gain, double pan = .3, double far = .55, int players = 4, double edge = 1)
    {
        var sum = new Stereo(stage.Seconds); int voices = notes.Count == 0 ? 0 : notes.Max(n => n.Voice) + 1;
        for (int v = 0; v < voices; v++)
            for (int p = 0; p < players; p++)
            {
                var dice = new Dice(stage.Dice.Pick(int.MaxValue)); double tune = .05 * dice.Gauss(), late = .012 + .01 * dice.Gauss(), phase = dice.Between(0, Tau), side = .5 * (players == 1 ? 0 : 2.0 * p / (players - 1) - 1); var drift = Dsp.Drift(stage.Seconds, 1.7, dice); var buzz = Dsp.Drift(stage.Seconds, 60, dice); double lp = 0, lp2 = 0, hp = 0;
                foreach (var note in notes.Where(n => n.Voice == v))
                {
                    double start = note.At * stage.Beat + late, length = note.Length * stage.Beat, attack = .035 + .05 * (1 - note.Loud), release = .11; int first = Max(0, (int)(start * Dsp.Rate)), last = Min(sum.L.Length, (int)((start + length + release) * Dsp.Rate));
                    for (int i = first; i < last; i++)
                    {
                        double t = (double)i / Dsp.Rate - start, e = Dsp.Ease(t / attack) * (t > length ? Dsp.Ease(1 - (t - length) / release) : 1) * (.74 + .3 * Exp(-t / .09) + .1 * Dsp.Ease(t / Max(.3, length))), blow = e * note.Loud * (1 + .06 * drift[i]);
                        phase += Tau * Dsp.Hz(note.Pitch + tune + .05 * drift[i] - .5 * Exp(-t / .02)) / Dsp.Rate * (1 + .0015 * buzz[i]);
                        double step = Dsp.Hz(note.Pitch) / Dsp.Rate, p1 = phase / Tau - Floor(phase / Tau), x = 2 * p1 - 1; if (p1 < step) { double u = p1 / step; x -= u + u - u * u - 1; } else if (p1 > 1 - step) { double u = (p1 - 1) / step; x -= u * u + u + u + 1; }
                        // The harder it is blown, the steeper the wave runs up on itself in the bore, and the brighter it gets.
                        double lean = (260 + Dsp.Hz(note.Pitch) * 1.4 + edge * 6800 * Pow(blow * (1 + .5 * Exp(-t / .05)), 1.7)); double cut = 1 - Exp(-Tau * Min(lean, 15000) / Dsp.Rate); x = (x + .08 * dice.White() * e) * blow; lp += cut * (x - lp); lp2 += cut * (lp - lp2); hp += .008 * (lp2 - hp); double y = (lp2 - hp) / Sqrt(players); sum.L[i] += y * (1 - side) * .7; sum.R[i] += y * (1 + side) * .7;
                    }
                }
            }
        sum.Each(c => c.Bell(520, 1.6, 4).Bell(1300, 1.8, 3).Low(9000)); double a = (pan + 1) * PI / 4; sum.L.Scale(Cos(a) * Sqrt(2)); sum.R.Scale(Sin(a) * Sqrt(2)); stage.Put(sum, gain * .2, far);
    }

    // ---------------------------------------------------------------- skins, bells and metal

    private static readonly double[] Skin = [1, 1.594, 2.136, 2.296, 2.653, 2.918, 3.156, 3.501, 3.6, 3.652, 4.06, 4.154, 4.6, 4.9, 5.4, 6.1];
    /// <summary>A big drum: a slack skin over a barrel. The blow stretches it, so the note starts a little high.</summary>
    public static double[] Drum(double hz, double power, double last, int take) => Keep(FormattableString.Invariant($"drum/{hz:F1}/{power:F2}/{last:F2}/{take}"), dice =>
    {
        double seconds = last * 1.5 + .1; var y = Dsp.New(seconds); double spot = dice.Between(.2, .5);
        for (int m = 0; m < Skin.Length; m++)
        {
            double f = hz * Skin[m] * dice.Between(.985, 1.015), t60 = last / (1 + .55 * m) * dice.Between(.85, 1.15), a = (m == 0 ? 1 : .75 * Pow(power, .5) * Abs(Cos(m * spot * 2.2)) / (1 + .16 * m)), phase = 0, k = 6.9 / t60;
            for (int i = 0; i < y.Length; i++) { double t = (double)i / Dsp.Rate, e = Exp(-k * t); if (e < 1e-4) break; phase += Tau * f * (1 + .13 * power * Exp(-t / .045)) / Dsp.Rate; y[i] += a * e * Sin(phase) * Min(1, t / .0008); }
        }
        y.Mix(Dsp.White(.12, dice).Low(1800 + 2600 * power).High(120).Shape(t => Exp(-t / (.005 + .004 * power))), 0, .8 * power).Mix(Dsp.White(.3, dice).Low(420).Shape(t => Exp(-t / .05)), 0, .9 * power);
        return y.Level(1).Drive(1 + .7 * power).Level(1).Fade(0, .05);
    });
    /// <summary>Notes for a drum: the pitch is ignored and the strength decides how it is hit.</summary>
    public static void Drums(this Stage stage, List<Note> notes, double hz, double last, double gain, double pan = 0, double far = .5, double loose = .006)
    {
        int k = 0; foreach (var n in notes) stage.Put(Drum(hz, Round(n.Loud * 6) / 6, last, k++ % 4), 1.4 * gain * Pow(n.Loud, 1.4), far, pan, Max(0, n.At * stage.Beat + loose * stage.Dice.Gauss()));
    }
    /// <summary>A kettledrum, tuned.</summary>
    public static void Timpani(this Stage stage, List<Note> notes, double gain, double pan = -.25, double far = .6)
    {
        int k = 0;
        foreach (var n in notes)
        {
            var tone = Keep(FormattableString.Invariant($"timpani/{n.Pitch}/{Round(n.Loud * 6)}/{k++ % 3}"), dice =>
            {
                double f0 = Dsp.Hz(n.Pitch); var force = Dsp.New(.02); force.Push(0, .004 - .0025 * n.Loud, 1); var modes = new List<Mode>(); foreach (var (r, g, t) in new[] { (1.0, 1.0, 2.6), (1.504, .75, 2.1), (1.742, .22, .5), (2.0, .5, 1.7), (2.245, .16, .4), (2.494, .3, 1.2), (2.98, .2, .9), (3.46, .12, .7) }) { modes.Add(new(f0 * r, t, g * dice.Around(1.3))); modes.Add(new(f0 * r * 1.004, t * .8, .4 * g)); }
                return Dsp.Ring(force, 3.4, modes).Level(1).Mix(Dsp.White(.1, dice).Low(900).Shape(t => Exp(-t / .012)).Level(1), 0, .16 * n.Loud).Level(1);
            });
            stage.Put(tone, 1.2 * gain * Pow(n.Loud, 1.3), far, pan, Max(0, n.At * stage.Beat + .005 * stage.Dice.Gauss()));
        }
    }

    /// <summary>A cast bell. Its strike note lies an octave over the hum, and the third in it is minor.</summary>
    public static double[] Bell(double hz, double last, double hard, int take = 0) => Keep(FormattableString.Invariant($"bell/{hz:F1}/{last:F1}/{hard:F2}/{take}"), dice =>
    {
        var modes = new List<Mode>();
        foreach (var (r, g, t) in new[] { (.5, .55, 1.0), (1.0, .7, .62), (1.183, .85, .5), (1.506, .35, .34), (2.0, 1.0, .36), (2.514, .4, .2), (2.662, .42, .19), (3.011, .5, .17), (4.166, .45, .12), (5.433, .36, .08), (6.796, .28, .055), (8.215, .2, .04), (9.7, .15, .03), (11.3, .11, .024) })
        { modes.Add(new(hz * r, last * t, g * Pow(hard, Max(0, r - 2) * .22))); modes.Add(new(hz * r * (1 + .0011 * dice.Between(.6, 1.6)), last * t * .9, .7 * g * Pow(hard, Max(0, r - 2) * .22))); }
        var force = Dsp.New(.02); force.Push(0, .0009 - .0006 * hard, 1); force.Push(.0021, .0006, .3 * hard);
        return Dsp.Ring(force, last * 1.05, modes).Level(1).Mix(Dsp.White(.05, dice).Band(2600, .7).Shape(t => Exp(-t / .006)).Level(1), 0, .22 * hard).Fade(0, .4).Level(1);
    });
    public static void Bells(this Stage stage, List<Note> notes, double gain, double last = 9, double hard = .6, double pan = .1, double far = .85) { foreach (var n in notes) stage.Put(Bell(Dsp.Hz(n.Pitch), last, hard), gain * n.Loud, far, pan, n.At * stage.Beat); }

    /// <summary>A tam-tam: hundreds of notes that wake one after another, the high ones last.</summary>
    public static double[] Gong(double lowest, double seconds, double bloom, int take = 0) => Keep(FormattableString.Invariant($"gong/{lowest:F0}/{seconds:F1}/{bloom:F2}/{take}"), dice =>
    {
        var y = Dsp.New(seconds);
        for (int m = 0; m < 260; m++)
        {
            double u = m / 260.0, hz = lowest * Pow(130, Pow(u, .8)) * dice.Between(.97, 1.03); if (hz > 14000) continue; double t60 = seconds * .9 / (1 + Pow(hz / 900, .8)), wake = .004 + bloom * Pow(u, 1.2) * dice.Between(.6, 1.4), phase = dice.Between(0, Tau), a = dice.Around(2) / Pow(1 + hz / 260, .62), w = Tau * hz / Dsp.Rate, k = 6.9 / t60, cr = Cos(w), ci = Sin(w), re = Cos(phase), im = Sin(phase), fall = Exp(-k / Dsp.Rate), rise = Exp(-1 / (wake * Dsp.Rate)), e = a, r = 1;
            for (int i = 0; i < y.Length && e > 3e-4 * a; i++) { (re, im) = (re * cr - im * ci, re * ci + im * cr); e *= fall; r *= rise; y[i] += e * (1 - r) * im; }
        }
        return y.Level(1).Fade(.001, .5);
    });
    /// <summary>The sound played backwards, to lead into a strike.</summary>
    public static double[] Backwards(this double[] x, double seconds) { var y = x[..Min(x.Length, (int)(seconds * Dsp.Rate))]; Array.Reverse(y); return y.Fade(.05, .004); }

    /// <summary>A hurdy-gurdy: a wheel that never stops on two drone strings, and a loose bridge that buzzes when the hand jerks.</summary>
    public static void Wheel(this Stage stage, double[] pitches, double[] jerks, double gain, double pan = -.35, double far = .35)
    {
        var dice = stage.Dice; var y = Dsp.New(stage.Seconds); double jerk = 0; int next = 0; var turn = Dsp.Drift(stage.Seconds, 2.2, dice); double[] phase = [.. pitches.Select(_ => dice.Unit())]; double buzz = 0, bz1 = 0, bz2 = 0;
        for (int i = 0; i < y.Length; i++)
        {
            double t = (double)i / Dsp.Rate; if (next < jerks.Length && t >= jerks[next] * stage.Beat) { jerk = 1; next++; }
            jerk *= .99988; double x = 0, slip = 0; for (int s = 0; s < pitches.Length; s++) { double step = Dsp.Hz(pitches[s] + .02 * turn[i]) / Dsp.Rate; phase[s] += step; if (phase[s] >= 1) { phase[s] -= 1; slip += 1; } x += (2 * phase[s] - 1) * (1 + .05 * Sin(Tau * 1.7 * t + s)); }
            buzz = .75 * buzz + slip * jerk; double v = buzz * (1 + .4 * dice.White()); bz1 += .35 * (v - bz1); bz2 += .06 * (bz1 - bz2); y[i] = x / pitches.Length * (.6 + .35 * turn[i]) + 1.9 * (bz1 - bz2);
        }
        stage.Put(y.High(110).Wood(170, 6000, 40, .9, 21).Bell(420, 3, 5).Bell(900, 3, 4).Bell(2100, 2, 5).Low(6500), gain * .18, far, pan);
    }
}
