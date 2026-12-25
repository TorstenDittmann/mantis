using System.Text.Json;
using static System.Math;

/// <summary>
/// The lines of the actors. voices/chosen.json says which take of each line was kept; the takes lie beside the recordings, in voice/ID.TAKE.wav. Here each gets
/// the place where it is said: the cloth of a tent close around it, the open plain that gives nothing back, or a storm that somebody shouts through.
/// </summary>
static class Speech
{
    private enum Place { Page, Tent, Open, Storm, Tunnel, Cabin, Hall }
    /// <param name="Loud">What the ear hears: a whisper lies ten decibels below a shout, not forty as in life.</param>
    private readonly record struct Way(Place Place, double Loud);
    private static readonly Dictionary<string, Way> Ways = new()
    {
        ["c04.page"] = new(Place.Page, -21), ["c04.knife"] = new(Place.Tent, -21), ["c04.brain"] = new(Place.Tent, -23), ["c04.alive"] = new(Place.Tent, -22), ["c04.head"] = new(Place.Tent, -21), ["c04.wing"] = new(Place.Tent, -21), ["c04.under"] = new(Place.Tent, -22), ["c04.flinch"] = new(Place.Tent, -20), ["c04.quiet"] = new(Place.Tent, -21), ["c04.fewer"] = new(Place.Open, -22),
        ["c04.wind"] = new(Place.Open, -16), ["c04.barking"] = new(Place.Storm, -16), ["c04.rope"] = new(Place.Storm, -16), ["c04.empty"] = new(Place.Open, -22), ["c04.they"] = new(Place.Open, -22), ["c04.they.2"] = new(Place.Open, -13), ["c04.lake"] = new(Place.Open, -20), ["c04.last"] = new(Place.Open, -24), ["c04.dogs.3"] = new(Place.Open, -17), ["c04.looking"] = new(Place.Open, -19),
        ["c13.four"] = new(Place.Tunnel, -22), ["c13.slime"] = new(Place.Tunnel, -20), ["c13.slime.4"] = new(Place.Tunnel, -15), ["c13.voice"] = new(Place.Tunnel, -15), ["c13.hurt"] = new(Place.Tunnel, -15), ["c13.down"] = new(Place.Tunnel, -15), ["c13.which"] = new(Place.Tunnel, -15), ["c13.birds"] = new(Place.Tunnel, -18), ["c13.roof"] = new(Place.Tunnel, -14), ["c13.torches"] = new(Place.Tunnel, -14), ["c13.look"] = new(Place.Tunnel, -15), ["c13.subway"] = new(Place.Tunnel, -18),
        // A whole chapter, where no scene says otherwise. How loud: see Loudness.
        ["c01"] = new(Place.Open, 0), ["c02"] = new(Place.Open, 0), ["c03"] = new(Place.Open, 0), ["c03.range"] = new(Place.Cabin, 0), ["c03.peaks"] = new(Place.Cabin, 0), ["c03.down"] = new(Place.Cabin, 0),
        ["c02.rope.2"] = new(Place.Hall, 0), ["c02.thin"] = new(Place.Hall, 0), ["c02.opens"] = new(Place.Hall, 0), ["c02.gone"] = new(Place.Hall, 0), ["c03.dark"] = new(Place.Hall, 0), ["c03.bones"] = new(Place.Hall, 0), ["c03.cut"] = new(Place.Hall, 0), ["c03.echo"] = new(Place.Hall, 0), ["c03.star"] = new(Place.Hall, 0), ["c03.barrel"] = new(Place.Hall, 0), ["c03.roof"] = new(Place.Hall, 0), ["c03.fourteen"] = new(Place.Hall, 0),
        ["c05"] = new(Place.Cabin, 0), ["c06"] = new(Place.Open, 0), ["c06.tent"] = new(Place.Tent, 0), ["c06.tent.2"] = new(Place.Open, 0), ["c06.book"] = new(Place.Tent, 0), ["c06.tins"] = new(Place.Tent, 0), ["c06.furs"] = new(Place.Tent, 0), ["c06.world"] = new(Place.Tent, 0), ["c06.told"] = new(Place.Tent, 0), ["c06.honest"] = new(Place.Tent, 0),
        ["c07"] = new(Place.Cabin, 0), ["c08"] = new(Place.Open, 0), ["c09"] = new(Place.Hall, 0), ["c10"] = new(Place.Hall, 0), ["c12"] = new(Place.Tunnel, 0), ["c13"] = new(Place.Tunnel, 0),
        // Behind the pass they sit side by side. The last thing he says is said into the dark, and nothing stands around it.
        ["c14"] = new(Place.Open, 0), ["c14.pit"] = new(Place.Cabin, 0), ["c14.rim"] = new(Place.Cabin, 0), ["c14.wings"] = new(Place.Cabin, 0), ["c14.eyes"] = new(Place.Cabin, 0), ["c14.promise"] = new(Place.Cabin, 0), ["c14.dont"] = new(Place.Cabin, 0), ["c14.undying"] = new(Place.Page, -20),
    };

    public static void Make(Book book, string here)
    {
        string list = Path.Combine(here, "voices", "chosen.json"), takes = Path.Combine(Tapes.Folder, "..", "voice"); if (!File.Exists(list)) return;
        var told = JsonDocument.Parse(File.ReadAllText(Path.Combine(here, "voices", "directions.json"))).RootElement;
        var chosen = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(list))!; Aped(book, takes, chosen);
        foreach (var (id, take) in chosen)
        {
            string path = Path.Combine(takes, $"{id}.{take}.wav"); if (!File.Exists(path)) continue; string scene = id; while (!Ways.ContainsKey(scene) && scene.Contains('.')) scene = scene[..scene.LastIndexOf('.')];
            var way = Ways.GetValueOrDefault(scene, new(Place.Open, -20)); book.Said($"say_{id}", d => Put(Trim(Tapes.File(path)), id.EndsWith(".page") ? Place.Page : way.Place, d), way.Loud != 0 ? way.Loud : Loudness(id, told), 5, 32000);
        }
    }

    /// <summary>What the thing has shed says with voices that it has heard: the same recording as in chapter 4, so that every word is right, and the tune is that of the four notes.</summary>
    private static void Aped(Book book, string takes, Dictionary<string, int> chosen)
    {
        foreach (var (id, of) in new[] { ("c12.false", "c04.knife"), ("c12.false.4", "c04.knife"), ("c12.false2", "c04.last") })
        {
            string path = Path.Combine(takes, $"{of}.{chosen.GetValueOrDefault(of)}.wav"); if (!File.Exists(path)) continue;
            // Both times exactly the same, down to the last bubble. No man does that.
            book.Said($"say_{id}", _ =>
            {
                var d = new Dice(Dice.Seed(of)); var x = Trim(Tapes.File(path)); var y = Turned(x, .8, 1.12); var under = Turned(x, 0, .56).Low(900); double s = (double)y.Length / Dsp.Rate; var film = Dsp.Drift(s + .1, 24, d);
                y = Dsp.New(s + .4).Mix(y.Even().Shape(t => .8 + .35 * Abs(film[(int)(t * Dsp.Rate)])).Bell(700, 1.4, 3), .12).Mix(under.Even(), .12, .28).Mix(Beasts.Wet(d, .3, .9).Fade(.05, .15), 0, .16).Mix(Beasts.Wet(d, .4, .7).Fade(.1, .3), s, .13); return Put(y, Place.Tunnel, d);
            }, -20, 5, 32000);
        }
    }

    /// <summary>The same words at the same pace with another tune: the four notes, one after the other. Whole periods of the voice are moved, so the mouth stays that of the man.</summary>
    /// <param name="turn">How far the four notes lie apart: 1 as they are piped, 0 is a single one.</param>
    private static double[] Turned(double[] x, double turn, double shift)
    {
        const int Hop = Dsp.Rate / 100; int frames = x.Length / Hop + 1; var period = new double[frames]; var low = ((double[])x.Clone()).Low(900); double top = low.Loudest(.05);
        for (int f = 0; f < frames; f++)
        {
            int from = f * Hop - 720, best = 0; double most = 0, power = 0; if (from < 0 || from + 1440 + 800 >= x.Length) continue; for (int i = 0; i < 1440; i++) power += low[from + i] * low[from + i]; if (Sqrt(power / 1440) < top * .06) continue;
            for (int lag = 200; lag <= 780; lag += 2) { double a = 0, b = 0; for (int i = 0; i < 1440; i += 2) { a += low[from + i] * low[from + i + lag]; b += low[from + i + lag] * low[from + i + lag]; } a = 2 * a / Sqrt(power * 2 * b + 1e-12) * (1 - lag * .00006); if (a > most) (most, best) = (a, lag); }
            if (most > .55) period[f] = best;
        }
        var voiced = period.Where(p => p > 0).Order().ToArray(); if (voiced.Length == 0) return x; double middle = voiced[voiced.Length / 2]; for (int f = 1; f < frames - 1; f++) if (period[f] > 0 && (period[f] > middle * 1.7 || period[f] < middle * .59)) period[f] = middle;
        // Where nothing is sung, pieces of ten milliseconds stay where they are.
        double Period(double at) { double p = period[Clamp((int)(at / Hop), 0, frames - 1)]; return p > 0 ? p : 480; } double Wanted(double at) { double p = period[Clamp((int)(at / Hop), 0, frames - 1)]; return p > 0 ? middle * Pow(middle / p, .3) / shift / Pow(2, turn * Tune(at) / 12) : 480; }
        var sung = new double[frames]; for (int f = 1; f < frames; f++) sung[f] = sung[f - 1] + (period[f] > 0 ? 1.0 / voiced.Length : 0); double Tune(double at) { double where = Min(sung[Clamp((int)(at / Hop), 0, frames - 1)], .999) * 4; int note = (int)where; return note == 0 ? Pipes.Old[0] : Pipes.Old[note - 1] + (Pipes.Old[note] - Pipes.Old[note - 1]) * Dsp.Ease((where - note) / .3); }
        var marks = new List<int>(); for (double at = 0; at < x.Length;) { double p = Period(at); int peak = (int)at; if (period[Clamp((int)(at / Hop), 0, frames - 1)] > 0) for (int i = (int)(at - p * .25); i < at + p * .25; i++) if (i >= 0 && i < x.Length && low[i] > low[Min(peak, x.Length - 1)]) peak = i; if (marks.Count == 0 || peak > marks[^1] + p * .4) marks.Add(peak); at = peak + p; }
        var y = new double[x.Length]; var sum = new double[x.Length]; int near = 0;
        for (double at = 0; at < x.Length; at += Wanted(at))
        {
            while (near + 1 < marks.Count && Abs(marks[near + 1] - at) <= Abs(marks[near] - at)) near++; int half = (int)Min(Period(marks[near]), Wanted(at)), to = (int)at;
            for (int i = -half; i <= half; i++) { int a = marks[near] + i, b = to + i; if (a < 0 || a >= x.Length || b < 0 || b >= y.Length) continue; double w = .5 + .5 * Cos(PI * i / half); y[b] += x[a] * w; sum[b] += w; }
        }
        for (int i = 0; i < y.Length; i++) y[i] /= Max(sum[i], .5); return y;
    }

    /// <summary>The direction given to the actor says how loud he spoke.</summary>
    private static double Loudness(string id, JsonElement told)
    {
        string how = told.TryGetProperty(id, out var x) && x.TryGetProperty("how", out var h) ? h.GetString()! : "";
        bool Any(params string[] words) => words.Any(how.Contains);
        return id.EndsWith(".page") ? -21 : Any("scream", "bellow") ? -13 : Any("shout") ? -14 : Any("calling", "raised", "loud", "groan") ? -17 : Any("whisper", "breath,", "very quiet") ? -23 : Any("very low", "softly", "hushed", "himself") ? -22 : -20;
    }

    /// <summary>What comes out of a throat without words: every good take of a cry plays, so they are families like all other sounds.</summary>
    public static void Cries(Book book, string here)
    {
        string list = Path.Combine(here, "voices", "cries.json"), takes = Path.Combine(Tapes.Folder, "..", "voice"); if (!File.Exists(list)) return;
        foreach (var (family, files) in JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(list))!) if (files.All(f => File.Exists(Path.Combine(takes, f + ".wav"))))
            book.Takes(family, files.Length, (k, d) => { var x = Trim(Tapes.File(Path.Combine(takes, files[k] + ".wav"))); return Put(x[..Min(x.Length, 2 * Dsp.Rate)].Fade(.004, .1), Place.Open, d).L; }, family.EndsWith("gasps") ? -23 : -17);
    }

    private static Stereo Put(double[] x, Place place, Dice dice)
    {
        // The warmth of a close microphone, a little less of what hisses, and a hand that holds the loud words.
        x.High(70).Bell(210, .9, 1.5).Bell(3100, .8, 1.5).Bell(7200, 1.6, -3); var y = new Stereo(x, x).Calm(-20, 1.8, .006, .12).L;
        if (place == Place.Tent) y = y.Walls(dice, .16, .003, .014, 8, 2600);
        if (place == Place.Storm) { y.High(260).Low(3100).Drive(1.3); var slap = ((double[])y.Clone()).Low(1500); y = Dsp.New((double)y.Length / Dsp.Rate + .5).Mix(y).Mix(slap, .19, .16).Mix(slap, .37, .07); double p = 0; var gust = Dsp.Drift((double)y.Length / Dsp.Rate + .1, 1.4, dice); y.Shape(t => { p = gust[Min(gust.Length - 1, (int)(t * Dsp.Rate))]; return .75 + .25 * p; }); }
        // An aeroplane's cabin: tin and canvas close to the head. One of the city's rooms: the word is clear, and the stone gives a little of it back.
        if (place == Place.Cabin) y = y.Walls(dice, .2, .0015, .008, 9, 3000).Bell(420, 1.1, 2).High(110);
        if (place == Place.Hall) return new Hall(1.1, .8, 2600, 1.05, .018).Around(new(y.Walls(dice, .14, .009, .03, 6, 3200), y.Walls(dice, .14, .01, .034, 6, 3200)), .08, .9);
        // Wet rock on all sides: every word comes back once from the walls, and a little of it from far down.
        if (place == Place.Tunnel) return new Hall(1.7, 1.2, 2300, 1.15, .024).Around(new(y.Walls(dice, .2, .008, .03, 7, 3400), y.Walls(dice, .2, .009, .034, 7, 3400)), .13, .9);
        return new(y, y);
    }
    private static double[] Trim(double[] x) { double top = x.Peak() * .012; int a = 0, b = x.Length; while (a < b && Abs(x[a]) < top) a++; while (b > a && Abs(x[b - 1]) < top * .6) b--; a = Max(0, a - (int)(.05 * Dsp.Rate)); b = Min(x.Length, b + (int)(.12 * Dsp.Rate)); return x[a..b].Fade(.01, .05); }
}
