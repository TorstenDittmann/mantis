using System.Text.Json.Nodes;
using static System.Math;

/// <summary>
/// What people say, from the takes that voices/record.py made. A person is recorded close and left alone. What is not a person gets a body: a chest
/// for the ape, water for the kappa, and almost none for whoever walks behind you.
/// </summary>
static class Said
{
    public static void Make(Book book, string takes, string script)
    {
        foreach (var line in JsonNode.Parse(System.IO.File.ReadAllText(script))!.AsArray())
        {
            double gap = (double?)line!["gap"] ?? .45; string id = $"{line["id"]}", who = $"{line["who"]}"; var parts = new[] { "", "a", "b" }.Select(p => Path.Combine(takes, $"{id}{p}.wav")).Where(System.IO.File.Exists).ToArray(); if (parts.Length == 0) continue;
            book.Said("say_x" + id, d =>
            {
                var all = parts.Select(p => Clean(Tapes.File(p))).ToArray(); var x = all[0]; if (all.Length > 1) x = Dsp.New((all[0].Length + all[1].Length) / (double)Dsp.Rate + gap).Mix(all[0]).Mix(all[1], all[0].Length / (double)Dsp.Rate + gap);
                x = who switch { "ape" => Ape(x), "kappa" => Kappa(x, d), "otter" => x.Speed(1.18).High(300), "monk" => x.Speed(1.5).High(420).Bell(2100, 1, 3), "walker" => x.Speed(1.12).High(300), "caller" => Street(x), "satori" => Before(x), "drowned" => Borrowed(x, d), "well" => Well(x), _ => x }; return new Stereo(x, x);
            }, who is "kappa" or "ape" or "drowned" ? -17 : who is "satori" or "guest" ? -22 : who is "miller" or "jinbei" or "smith" or "otter" or "well" ? -20 : $"{line["how"]}".StartsWith("loud") ? -18 : $"{line["how"]}".StartsWith("soft") ? -22 : Voiced(Clean(Tapes.File(parts[0]))) < .22 ? -26 : $"{line["how"]}".Contains("whisper") ? -23 : -19, 3);
        }
    }

    /// <summary>From the first word to the last, without the rumble of the room.</summary>
    private static double[] Clean(double[] x)
    {
        x = x.High(85); double floor = x.Loudest(.08) * .03; int step = Dsp.Rate / 100; double Level(int i) { double s = 0; for (int k = i; k < Min(x.Length, i + step); k++) s += x[k] * x[k]; return Sqrt(s / step); }
        int a = 0, b = x.Length - step; while (a < b && Level(a) < floor) a += step; while (b > a && Level(b) < floor) b -= step; return x[Max(0, a - 3 * step)..Min(x.Length, b + 12 * step)].Fade(.01, .08);
    }

    /// <summary>The voice of a girl, used by something that lives in water: a little too high, not quite steady, and what it comes out of is full.</summary>
    private static double[] Borrowed(double[] x, Dice d)
    {
        x = x.Speed(1.11); double p = 0, e = 0; var dry = (double[])x.Clone(); for (int i = 0; i < x.Length; i++) { p += Tau * (31 + 9 * Sin(Tau * 2.1 * i / Dsp.Rate)) / Dsp.Rate; x[i] *= .86 + .14 * Sin(p); }
        var pond = Tapes.Mono(213566, 2 + d.Between(0, 3), x.Length / (double)Dsp.Rate + .1).High(250).Low(3400).Even(); for (int i = 0; i < x.Length; i++) { e += (Abs(dry[i]) - e) * (Abs(dry[i]) > e ? .004 : .0002); if (i < pond.Length) x[i] += pond[i] * e * .8; }
        // Over the water it comes back once from the mill.
        x = x.Bell(700, 1, 3).High(220).Low(5600); return Dsp.New((double)x.Length / Dsp.Rate + .7).Mix(x).Mix(((double[])x.Clone()).Low(1500), .24, .12);
    }

    /// <summary>One's own voice, out of a well: a little lower and slower than one called, a round shaft around it that hums along with it, and the water at the bottom.</summary>
    private static double[] Well(double[] x)
    {
        x = x.Speed(.88).High(110).Low(3000).Bell(185, 2.2, 6).Bell(560, 2.6, 4); var y = Dsp.New((double)x.Length / Dsp.Rate + 1.9).Mix(x); var ring = ((double[])x.Clone()).Low(1700);
        // The stones of the shaft are all as far away as each other, so that it comes back from all sides at once, and again.
        double[] late = [.011, .017, .023, .031, .046, .062, .083, .118, .157, .211, .286, .377, .495, .640, .830, 1.07]; for (int i = 0; i < late.Length; i++) { y.Mix(ring, late[i], .42 * Pow(.80, i) * (i % 3 == 1 ? -1 : 1)); if (i % 4 == 3) ring = ((double[])ring.Clone()).Low(1500 - 60 * i); }
        return y;
    }

    /// <summary>Whoever hears thoughts is with every word a moment ahead of it. One hears it twice, and the first time is hardly there.</summary>
    private static double[] Before(double[] x)
    {
        x = x.High(95).Bell(210, .8, 2.5).Low(9000); return Dsp.New((double)x.Length / Dsp.Rate + .16).Mix(((double[])x.Clone()).High(500).Low(3800), 0, .13).Mix(x, .15);
    }

    /// <summary>Called out of a door over wet fields: the air has taken the bottom and the top, and the houses on both sides of the street answer.</summary>
    private static double[] Street(double[] x)
    {
        x = x.High(260).Low(4200); var back = ((double[])x.Clone()).High(400).Low(2200);
        return Dsp.New((double)x.Length / Dsp.Rate + 1.1).Mix(x).Mix(back, .19, .20).Mix(((double[])back.Clone()).Low(1700), .43, .13).Mix(((double[])back.Clone()).Low(1200), .82, .06);
    }

    /// <summary>How much of it has a tone. A whisper has none, and must stay as quiet as a whisper is.</summary>
    private static double Voiced(double[] x)
    {
        int size = Dsp.Rate / 25, all = 0, tone = 0; double loud = x.Loudest(.08) * .15; for (int at = 0; at + size * 2 < x.Length; at += size)
        {
            double e = 0; for (int i = 0; i < size; i += 3) e += x[at + i] * x[at + i]; if (Sqrt(e / (size / 3)) < loud) continue; all++; double best = 0;
            for (int lag = Dsp.Rate / 420; lag < Dsp.Rate / 70; lag += 2) { double c = 0, f = 0; for (int i = 0; i < size; i += 3) { c += x[at + i] * x[at + i + lag]; f += x[at + i + lag] * x[at + i + lag]; } best = Max(best, c / Sqrt(e * f + 1e-12)); }
            if (best > .75) tone++;
        }
        return all == 0 ? 1 : (double)tone / all;
    }

    /// <summary>The words of something that weighs as much as four men: lower, and an octave under it a chest that hums along.</summary>
    private static double[] Ape(double[] x)
    {
        var low = x.Speed(.84); var chest = ((double[])low.Clone()).Low(420); double s = 0, sign = 1, last = 0; for (int i = 0; i < chest.Length; i++) { if (last < 0 && chest[i] >= 0) sign = -sign; last = chest[i]; s = chest[i] * sign; chest[i] = s; }
        return low.Mix(chest.Low(260).High(38), 0, .8).Bell(180, .8, 3).Low(7000).Drive(1.2);
    }

    /// <summary>A throat that is never quite empty.</summary>
    private static double[] Kappa(double[] x, Dice d)
    {
        double p = 0; for (int i = 0; i < x.Length; i++) { p += Tau * (23 + 6 * Sin(Tau * 1.3 * i / Dsp.Rate)) / Dsp.Rate; x[i] *= .8 + .2 * Sin(p); } 
        // What stands in the throat moves with the words, and only with them.
        x = x.Speed(.94); var pond = Tapes.Mono(213566, 1.3 + d.Between(0, 4), x.Length / (double)Dsp.Rate * .7 + .1).Speed(.7).High(90).Low(2600).Even(); double e = 0; for (int i = 0; i < x.Length; i++) { e += (Abs(x[i]) - e) * (Abs(x[i]) > e ? .004 : .0003); if (i < pond.Length) x[i] += pond[i] * e * 1.1; }
        return x.Bell(260, .9, 3).Bell(900, 1.1, 4).High(75).Low(6800);
    }
}
