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

    /// <summary>Read a recording as it is, or at another pitch and the same pace.</summary>
    public static double[] Read(string file, double pitch = 1)
    {
        var info = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false };
        string filter = FormattableString.Invariant($"aresample={Dsp.Rate}") + (pitch == 1 ? "" : FormattableString.Invariant($",asetrate={Dsp.Rate * pitch},aresample={Dsp.Rate},atempo={1 / pitch}"));
        foreach (string a in new[] { "-loglevel", "error", "-i", file, "-af", filter, "-ac", "1", "-f", "f32le", "-" }) info.ArgumentList.Add(a);
        using var process = Process.Start(info)!; using var bytes = new MemoryStream(); process.StandardOutput.BaseStream.CopyTo(bytes); process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"ffmpeg cannot read {file}."); return [.. MemoryMarshal.Cast<byte, float>(bytes.ToArray()).ToArray().Select(v => (double)v)];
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
