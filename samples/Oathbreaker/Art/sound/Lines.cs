using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using static System.Math;

/// <summary>
/// What becomes of the spoken lines. Art/sound/voices holds the dry recordings under the ids of Story/Script.cs, and record.py there made
/// them. Here everyone gets the place that he speaks from.
/// </summary>
static class Lines
{
    /// <summary>Every line that has been recorded, and who says it.</summary>
    public static (string Id, string Who)[] Cast(string file)
    {
        using var cast = JsonDocument.Parse(File.ReadAllText(file)); return [.. cast.RootElement.GetProperty("lines").EnumerateArray().Select(l => (l.GetProperty("id").GetString()!, l.GetProperty("who").GetString()!)).Where(l => File.Exists(Path.Combine(Path.GetDirectoryName(file)!, l.Item1 + ".ogg")))];
    }

    /// <summary>Read a recording as it is, or at another pitch and pace.</summary>
    public static double[] Read(string file, double pitch = 1, double pace = 1)
    {
        var info = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false };
        string filter = FormattableString.Invariant($"aresample={Dsp.Rate}") + (pitch == 1 && pace == 1 ? "" : FormattableString.Invariant($",asetrate={Dsp.Rate * pitch},aresample={Dsp.Rate},atempo={pace / pitch}"));
        foreach (string a in new[] { "-loglevel", "error", "-i", file, "-af", filter, "-ac", "1", "-f", "f32le", "-" }) info.ArgumentList.Add(a);
        using var process = Process.Start(info)!; using var bytes = new MemoryStream(); process.StandardOutput.BaseStream.CopyTo(bytes); process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"ffmpeg cannot read {file}."); return [.. MemoryMarshal.Cast<byte, float>(bytes.ToArray()).ToArray().Select(v => (double)v)];
    }

    /// <summary>What was cried and not said: grunts, pain, moans and roars. The files in voices/cries are named after the sound and a number.</summary>
    public static (string Family, string[] Files)[] Cries(string folder) => [.. Directory.GetFiles(folder, "*.ogg").GroupBy(f => { string n = Path.GetFileNameWithoutExtension(f); return n[..n.LastIndexOf('_')]; }).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (g.Key, g.OrderBy(f => f.Length).ThenBy(f => f, StringComparer.Ordinal).ToArray()))];

    /// <summary>
    /// A cry, from the throat it belongs to. It begins at once, because it answers a blow. Everybody has more than one throat: the knight a chest,
    /// his brothers what they drank, and the dead and Radu whatever is left of them, which is lower than any man.
    /// </summary>
    public static double[] Cry(Dice dice, string family, string file)
    {
        // Pitch, strength and the highest tone of every throat, how hard they press, and how far inside a helmet.
        ((double Pitch, double Strength, double Top)[] Throats, double Drive, double Helmet, double Most) body = family switch
        {
            "effort" => ([(1, 1, 9000), (.5, .22, 260)], 0, .22, .62),
            "hurt" => ([(1, 1, 9000), (.5, .22, 260)], 0, .22, .85),
            "dying" => ([(1, 1, 9000), (.5, .26, 260)], 0, .22, 3),
            "brother_effort" or "brother_hurt" => ([(.94, 1, 8000), (.5, .30, 700)], 0, .34, .8),
            "brother_dying" => ([(.94, 1, 8000), (.5, .36, 700)], 0, .34, 3),
            "radu_effort" or "radu_hurt" => ([(.92, 1, 9000), (.5, .50, 900)], 0, 0, 1),
            "radu_roar" => ([(.80, 1, 7000), (.58, .9, 5000), (.40, .7, 1800)], 2.2, 0, 4),
            "radu_burning" => ([(.95, 1, 9000), (.66, .7, 5000), (.45, .4, 1500)], 1.4, 0, 4),
            "moan" or "gone" or "sleeper" => ([(.84, 1, 7000), (.56, .55, 2400)], 1.1, 0, 3),
            "lunge" => ([(.88, 1, 8000), (.60, .65, 3500)], 1.6, 0, 1.1),
            "yelp" => ([(1.05, 1, 9000), (.76, .5, 4000)], 1.2, 0, .8),
            "shriek" => ([(1.14, 1, 11000), (1.52, .35, 12000), (.78, .4, 4000)], 1.7, 0, 1.6),
            _ => ([(1, 1, 9000)], 0, 0, 6),
        };
        var (throats, drive, helmet, most) = body;
        // A larger creature takes longer for the same cry.
        double pace = family switch { "radu_roar" => .55, "radu_burning" => .85, "moan" or "gone" => .85, _ => 1 };
        double[] whole = []; int from = 0, until = 0; double loud = 0;
        foreach (var (pitch, strength, top) in throats)
        {
            var x = Read(file, pitch, pace).High(pitch < .55 ? 32 : 65).Low(top); if (whole.Length == 0) { whole = new double[x.Length]; loud = x.Loudest(.1); (from, until) = Within(x, most); }
            double l = x.Loudest(.1); if (l > 0) whole.Mix(x, 0, strength * loud / l);
        }
        var y = whole[from..until].Fade(.003, Min(.16, .3 * (until - from) / Dsp.Rate)); if (drive > 0) y.Level(1).Drive(drive);
        if (family is "radu_roar" or "radu_burning") y = Dsp.New((double)y.Length / Dsp.Rate + .5).Mix(y).Mix(Voices.Roar(dice, (double)y.Length / Dsp.Rate).Level(1), 0, .35);
        return (family.StartsWith("radu", StringComparison.Ordinal) ? y.Walls(dice, .1) : y).Behind(helmet);
    }

    /// <summary>Where a cry begins, and where it is over: at the first pause after its loudest moment, or after so many seconds.</summary>
    private static (int From, int Until) Within(double[] x, double most)
    {
        const int Step = Dsp.Rate / 200; var level = new double[x.Length / Step]; for (int i = 0; i < level.Length; i++) { double all = 0; for (int k = 0; k < Step; k++) { double v = x[i * Step + k]; all += v * v; } level[i] = Sqrt(all / Step); }
        double top = level.Max(); int at = Array.IndexOf(level, top), from = 0; while (from < at && level[from] < .06 * top) from++;
        // A long cry may take a breath. A short one ends with it.
        int until = at, quiet = 0, pause = most > 1.5 ? 200 : 24; for (int i = at; i < level.Length; i++) if (level[i] > .04 * top) (until, quiet) = (i, 0); else if (++quiet > pause) break;
        return (Max(0, from - 1) * Step, Min(x.Length, Min((until + 3) * Step, from * Step + (int)(most * Dsp.Rate))));
    }

    /// <summary>
    /// A voice as it comes from the mouth. An octave below it something else speaks along: for the knight it is his chest, and for Radu it is
    /// whatever he drank. The brothers speak from inside their helmets.
    /// </summary>
    public static Stereo Speak(string who, string file) { var x = Mouth(who, file); return new(x, x); }
    private static double[] Mouth(string who, string file)
    {
        var (deep, chest, helmet) = who switch { "radu" => (.34, 3.0, 0.0), "knight" => (.30, 3.5, .10), "ilie" => (.20, 2.0, .30), "matei" => (.06, 0.0, .26), "toma" => (.12, 0.0, .26), _ => (0.0, 0.0, 0.0) };
        var x = Read(file).High(55); double loud = x.Loudest(.4);
        if (chest > 0) x.Bell(130, .8, chest); x.Bell(320, 1, -2).Bell(3400, .9, 1.5);
        if (deep > 0) { var below = Read(file, .5).High(28).Low(who == "radu" ? 700 : 240).Low(who == "radu" ? 1400 : 300); double b = below.Loudest(.4); if (b > 0) x.Mix(below, 0, deep * loud / b); }
        return x.Press(.42).Behind(helmet);
    }

    /// <summary>The knight tells how it began and how it ends. He is close, and what he tells is as large as a church.</summary>
    public static Stereo Tell(string file)
    {
        var x = Mouth("knight", file); double tail = 3.2; var y = new Hall(3.4, 1.25, 3600, 1.3, .045).Of(new Stereo(x, (double[])x.Clone()), tail).Each(c => c.High(170).Low(5200));
        return y.Scale(.30).Add(x);
    }

    /// <summary>The same words without a voice, for the walls. Radu says every line twice, once with his mouth and once with his house.</summary>
    public static Stereo Whisper(Dice dice, string file)
    {
        const int Bands = 26; var x = Read(file).High(90); var y = new double[x.Length]; var air = new double[x.Length]; for (int i = 0; i < air.Length; i++) air[i] = dice.White();
        for (int b = 0; b < Bands; b++)
        {
            double hz = 180 * Pow(8600 / 180.0, b / (Bands - 1.0)), q = 5.2; var (take, give, twice) = (Biquad.Band(hz, q), Biquad.Band(hz, q), Biquad.Band(hz, q)); double level = 0, tilt = Pow(hz / 900, .35);
            for (int i = 0; i < x.Length; i++) { double v = Abs(take.Run(x[i])); level += (v - level) * (v > level ? .010 : .0016); y[i] += twice.Run(give.Run(air[i])) * level * tilt; }
        }
        y = y.High(260).Low(8200); return new(y, y);
    }

    /// <summary>Bring what is soft closer to what is loud, as somebody does who speaks close to the ear.</summary>
    public static double[] Press(this double[] x, double how)
    {
        double level = 0, top = x.Loudest(.05) + 1e-9; var y = new double[x.Length]; int ahead = Dsp.Rate / 250;
        for (int i = 0; i < x.Length; i++) { double v = Abs(i + ahead < x.Length ? x[i + ahead] : 0); level += (v - level) * (v > level ? .004 : .00018); y[i] = x[i] * Pow(Max(level / top, .06), -how); }
        return y;
    }
}
