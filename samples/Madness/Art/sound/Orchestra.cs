using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using static System.Math;

/// <summary>One thing that plays: the recordings of its notes, each at a few strengths.</summary>
/// <param name="Folder">Where they are in the VSCO 2 Community Edition.</param>
/// <param name="Up">What to add to the octave in their names.</param>
/// <param name="Reach">How it is mixed: its gain, how far left or right it sits, and how long its first moment is.</param>
sealed record Player(string Folder, int Up = 2, double Gain = 1, double Pan = 0, double Attack = .06, string Not = "\n")
{
    private static readonly ConcurrentDictionary<string, List<(double Note, int Layer, string File)>> Lists = new();
    private static readonly ConcurrentDictionary<string, Lazy<Stereo>> Tapes_ = new();
    private static readonly Dictionary<char, int> Step = new() { ['C'] = 0, ['D'] = 2, ['E'] = 4, ['F'] = 5, ['G'] = 7, ['A'] = 9, ['B'] = 11 };

    public static string Home => Path.Combine(Tapes.Folder, "vsco");
    private List<(double Note, int Layer, string File)> All => Lists.GetOrAdd(Folder + Not, _ =>
    {
        var list = new List<(double, int, string)>();
        foreach (string file in Directory.GetFiles(Path.Combine(Home, Folder), "*.wav").Order(StringComparer.Ordinal))
        {
            string name = Path.GetFileNameWithoutExtension(file); if (name.Contains(Not)) continue; var m = Regex.Match(name, @"_([A-G])(#?)(-?\d)(?:_|$)"); if (!m.Success) continue;
            var v = Regex.Match(name, @"_v(\d)"); int layer = v.Success ? int.Parse(v.Groups[1].Value) : name.EndsWith("_p") || name.Contains("_pp") || name.Contains("_mp") ? 1 : name.Contains("_mf") ? 2 : 3; list.Add((Step[m.Groups[1].Value[0]] + (m.Groups[2].Length > 0 ? 1 : 0) + 12 * (int.Parse(m.Groups[3].Value) + Up), layer, file));
        }
        return list;
    });

    private static Stereo Read(string file) => Tapes_.GetOrAdd(file, f => new(() =>
    {
        var info = new System.Diagnostics.ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false }; foreach (string a in new[] { "-loglevel", "error", "-i", f, "-ac", "2", "-ar", $"{Dsp.Rate}", "-f", "f32le", "-" }) info.ArgumentList.Add(a);
        using var p = System.Diagnostics.Process.Start(info)!; using var all = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(all); p.WaitForExit(); var s = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(all.ToArray().AsSpan(0, (int)all.Length / 8 * 8)); var x = new Stereo(new double[s.Length / 2], new double[s.Length / 2]);
        double top = 0; for (int i = 0; i < x.L.Length; i++) { x.L[i] = s[2 * i]; x.R[i] = s[2 * i + 1]; top = Max(top, Max(Abs(x.L[i]), Abs(x.R[i]))); }
        // Leave out the silence before the bow touches the string.
        int first = 0; while (first < x.L.Length && Max(Abs(x.L[first]), Abs(x.R[first])) < top * .02) first++; first = Max(0, first - Dsp.Rate / 100); return new Stereo(x.L[first..], x.R[first..]);
    })).Value;

    /// <summary>One note. A pitch between two keys is as good as any other.</summary>
    /// <param name="force">From 0, hardly there, to 1.</param>
    public Stereo Note(double note, double seconds, double force, double attack, double release, Dice dice, Func<double, double>? bend = null)
    {
        var all = All; double near = all.Min(s => Abs(s.Note - note)); var fits = all.Where(s => Abs(s.Note - note) < near + .6).ToList(); int most = fits.Max(s => s.Layer), least = fits.Min(s => s.Layer); double want = least + force * (most - least); double best = fits.Min(s => Abs(s.Layer - want)); var pick = fits.Where(s => Abs(s.Layer - want) < best + .01).ToList();
        var (own, _, file) = pick[dice.Pick(pick.Count)]; var tape = Read(file); double speed = Pow(2, (note - own) / 12), length = seconds + release; var y = new Stereo(length); int n = tape.L.Length; double loopFrom = Min(1.6 * Dsp.Rate, n * .3), loopTo = Max(loopFrom + 1, Min(n - .9 * Dsp.Rate, n * .8)), blend = Min(.5 * Dsp.Rate, (loopTo - loopFrom) * .4); bool holds = loopTo - loopFrom > 1.2 * Dsp.Rate; double at = 0, other = -1;
        // Bring every recording to the same loudness first, so that the force decides.
        double level = Max(tape.L.Loudest(.3), tape.R.Loudest(.3)); double gain = level > 0 ? Dsp.Db(-32 + 20 * force) / level : 0; var soft = Biquad.Low(900 + 14000 * Pow(force, 1.3)); var soft2 = soft;
        static double Get(double[] x, double p) { int j = (int)p; if (j < 0 || j + 1 >= x.Length) return 0; double f = p - j; return x[j] * (1 - f) + x[j + 1] * f; }
        for (int i = 0; i < y.L.Length; i++)
        {
            double t = (double)i / Dsp.Rate, move = bend == null ? speed : speed * Pow(2, bend(t) / 12), l, r;
            if (holds && other < 0 && at > loopTo) other = loopFrom;
            if (other >= 0) { double u = (at - loopTo) / blend, a = Cos(Min(1, u) * PI / 2), b = Sin(Min(1, u) * PI / 2); l = a * Get(tape.L, at) + b * Get(tape.L, other); r = a * Get(tape.R, at) + b * Get(tape.R, other); other += move; if (u >= 1) { at = other; other = -1; } } else { l = Get(tape.L, at); r = Get(tape.R, at); }
            at += move; double e = (attack > 0 ? Dsp.Ease(t / attack) : 1) * (t > seconds ? Dsp.Ease(1 - (t - seconds) / release) : 1) * gain; y.L[i] = soft.Run(l) * e; y.R[i] = soft2.Run(r) * e;
        }
        return y;
    }
}

/// <summary>The orchestra that the score uses, all from the VSCO 2 Community Edition, which is CC0.</summary>
static class Orchestra
{
    public static readonly Player
        Violins = new("Strings/Violin Section/susVib", Gain: .9, Pan: -.45, Attack: .35), Violas = new("Strings/Viola Section/susvib", Gain: 1, Pan: .2, Attack: .3), Cellos = new("Strings/Cello Section/susvib", Gain: 1.1, Pan: .4, Attack: .25), Bass = new("Strings/Solo Contrabass/SusNV", Gain: 1.3, Pan: .25, Attack: .2),
        ViolinsShake = new("Strings/Violin Section/Trem", Gain: .8, Pan: -.45, Attack: .3), CellosShake = new("Strings/Cello Section/trem", Gain: 1, Pan: .4, Attack: .3, Not: "B2_v2"), Fiddle = new("Strings/Solo Violin/Arco Vib", 1, 1, -.15, .12), CellosShort = new("Strings/Cello Section/spic", Gain: 1.1, Pan: .35, Attack: 0), ViolasShort = new("Strings/Viola Section/spic", Gain: 1, Pan: .1, Attack: 0), BassShort = new("Strings/Solo Contrabass/Spic", Gain: 1.3, Pan: .2, Attack: 0), ViolinsShort = new("Strings/Violin Section/Spic", Gain: .9, Pan: -.4, Attack: 0),
        Horn = new("Brass/F Horn/sus", Gain: .9, Pan: -.3, Attack: .08), HornMute = new("Brass/F Horn/mute", Gain: .8, Pan: -.3, Attack: .04), Trombone = new("Brass/Tenor Trombone/sus", Gain: .9, Pan: .35, Attack: .05), Tuba = new("Brass/Tuba/sus", Gain: 1, Pan: .3, Attack: .06), Falls = new("Brass/OldTrombone/Fall", Gain: .9, Pan: .3, Attack: 0),
        Clarinet = new("Woodwinds/Clarinet/susLong", Gain: .9, Pan: .1, Attack: .05), Flute = new("Woodwinds/Flute/susNV", Gain: .8, Pan: -.1, Attack: .05), Bassoon = new("Woodwinds/Bassoon/sus", Gain: .9, Pan: .15, Attack: .04), Piano = new("Keys/Upright Nr1", 1, 1, -.2, 0), Harp = new("Strings/Harp", 1, 1, -.5, 0);

    /// <summary>One recording of something that has no notes, such as a gong.</summary>
    public static Stereo Hit(string file, double speed = 1, double db = -14) { var x = Files(file).Speed(speed); double l = Max(x.L.Loudest(.3), x.R.Loudest(.3)); return x.Scale(l > 0 ? Dsp.Db(db) / l : 0); }
    private static readonly ConcurrentDictionary<string, Lazy<Stereo>> _files = new();
    private static Stereo Files(string file) => _files.GetOrAdd(file, f => new(() =>
    {
        var info = new System.Diagnostics.ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false }; foreach (string a in new[] { "-loglevel", "error", "-i", Path.Combine(Player.Home, f + ".wav"), "-ac", "2", "-ar", $"{Dsp.Rate}", "-f", "f32le", "-" }) info.ArgumentList.Add(a);
        using var p = System.Diagnostics.Process.Start(info)!; using var all = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(all); p.WaitForExit(); if (p.ExitCode != 0) throw new FileNotFoundException(f); var s = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(all.ToArray().AsSpan(0, (int)all.Length / 8 * 8)); var x = new Stereo(new double[s.Length / 2], new double[s.Length / 2]); for (int i = 0; i < x.L.Length; i++) { x.L[i] = s[2 * i]; x.R[i] = s[2 * i + 1]; } return x;
    })).Value;
}

/// <summary>A sheet of paper on which players write their notes, at one speed. What rings on over the end comes back at the beginning, so that every piece loops.</summary>
sealed class Sheet(double beat, double beats, Dice dice)
{
    public double Beat => beat;
    public double Seconds => beat * beats;
    public readonly Stereo Sound = new(beat * beats);
    public Dice Dice => dice;

    public Sheet Put(Stereo x, double at, double gain = 1, double pan = 0)
    {
        int n = Sound.L.Length, first = (int)(at * beat * Dsp.Rate); double l = gain * Min(1, 1 - pan), r = gain * Min(1, 1 + pan); if (first < 0) first += n; for (int i = 0; i < x.L.Length; i++) { int k = (first + i) % n; Sound.L[k] += x.L[i] * l; Sound.R[k] += x.R[i] * r; } return this;
    }
    /// <summary>One note from a beat on, for so many beats.</summary>
    public Sheet Note(Player who, double at, double note, double length, double force, double? attack = null, double release = .5, Func<double, double>? bend = null, double loose = .012)
    {
        double off = dice.Between(-loose, loose) / beat; return Put(who.Note(note + dice.Between(-.04, .04), length * beat, Clamp(force * dice.Between(.94, 1.06), 0, 1), attack ?? who.Attack, release, dice, bend), at + off, who.Gain, who.Pan * .6);
    }
    /// <summary>A tune as text: "D4:2 A4:.5 -:1" with C4 as the middle. Tied notes overlap a little, as they do when a hand plays them.</summary>
    /// <param name="shape">How loud, over the whole tune from 0 to 1.</param>
    public Sheet Tune(Player who, double at, string notes, double force, double move = 0, Func<double, double>? shape = null, double over = .08, double? attack = null, double release = .35, Func<double, double>? tune = null)
    {
        var parts = notes.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(':')).ToArray(); double all = parts.Sum(p => double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture)), now = 0;
        foreach (var p in parts) { double length = double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); if (p[0] != "-") { double n = Name(p[0]) + move; Note(who, at + now, tune?.Invoke(n) ?? n, length + over / beat, force * (shape?.Invoke(now / all) ?? .8 + .2 * Sin(PI * now / all)), attack, release); } now += length; }
        return this;
    }
    /// <summary>Notes that are held together: "D2 A2 F3".</summary>
    public Sheet Chord(Player who, double at, string notes, double length, double force, double attack = 1.2, double release = 1.6) { foreach (string n in notes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) Note(who, at, Name(n), length, force * dice.Between(.85, 1.05), attack * dice.Between(.7, 1.3), release, loose: .06); return this; }
    public static double Name(string s) { int step = "C D EF G A B".IndexOf(s[0]), i = 1; if (s[i] == '#') { step++; i++; } else if (s[i] == 'b') { step--; i++; } return step + 12 * (int.Parse(s[i..]) + 1); }
}
