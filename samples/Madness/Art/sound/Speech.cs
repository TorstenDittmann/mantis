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
        ["c13.four"] = new(Place.Tunnel, -22), ["c13.slime"] = new(Place.Tunnel, -20), ["c13.voice"] = new(Place.Tunnel, -15), ["c13.hurt"] = new(Place.Tunnel, -15), ["c13.down"] = new(Place.Tunnel, -15), ["c13.which"] = new(Place.Tunnel, -15), ["c13.birds"] = new(Place.Tunnel, -18), ["c13.roof"] = new(Place.Tunnel, -14), ["c13.torches"] = new(Place.Tunnel, -14), ["c13.look"] = new(Place.Tunnel, -15), ["c13.subway"] = new(Place.Tunnel, -18),
        // A whole chapter, where no scene says otherwise. How loud: see Loudness.
        ["c01"] = new(Place.Open, 0), ["c02"] = new(Place.Open, 0), ["c03"] = new(Place.Open, 0), ["c03.range"] = new(Place.Cabin, 0), ["c03.peaks"] = new(Place.Cabin, 0), ["c03.down"] = new(Place.Cabin, 0),
        ["c02.rope.2"] = new(Place.Hall, 0), ["c03.dark"] = new(Place.Hall, 0), ["c03.bones"] = new(Place.Hall, 0), ["c03.cut"] = new(Place.Hall, 0), ["c03.echo"] = new(Place.Hall, 0), ["c03.star"] = new(Place.Hall, 0), ["c03.barrel"] = new(Place.Hall, 0), ["c03.roof"] = new(Place.Hall, 0), ["c03.fourteen"] = new(Place.Hall, 0),
        ["c05"] = new(Place.Cabin, 0), ["c06"] = new(Place.Open, 0), ["c06.tent"] = new(Place.Tent, 0), ["c06.tent.2"] = new(Place.Open, 0), ["c06.book"] = new(Place.Tent, 0), ["c06.tins"] = new(Place.Tent, 0), ["c06.furs"] = new(Place.Tent, 0), ["c06.world"] = new(Place.Tent, 0), ["c06.told"] = new(Place.Tent, 0), ["c06.honest"] = new(Place.Tent, 0),
        ["c07"] = new(Place.Cabin, 0), ["c08"] = new(Place.Open, 0), ["c09"] = new(Place.Hall, 0), ["c10"] = new(Place.Hall, 0), ["c12"] = new(Place.Tunnel, 0), ["c13"] = new(Place.Tunnel, 0),
        // Behind the pass they sit side by side. The last thing he says is said into the dark, and nothing stands around it.
        ["c14"] = new(Place.Open, 0), ["c14.pit"] = new(Place.Cabin, 0), ["c14.rim"] = new(Place.Cabin, 0), ["c14.wings"] = new(Place.Cabin, 0), ["c14.eyes"] = new(Place.Cabin, 0), ["c14.promise"] = new(Place.Cabin, 0), ["c14.dont"] = new(Place.Cabin, 0), ["c14.undying"] = new(Place.Page, -20),
    };

    public static void Make(Book book, string here)
    {
        string list = Path.Combine(here, "voices", "chosen.json"), takes = Path.Combine(Tapes.Folder, "..", "voice"); if (!File.Exists(list)) return;
        var told = JsonDocument.Parse(File.ReadAllText(Path.Combine(here, "voices", "directions.json"))).RootElement;
        foreach (var (id, take) in JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(list))!)
        {
            string path = Path.Combine(takes, $"{id}.{take}.wav"); if (!File.Exists(path)) continue; string scene = id; while (!Ways.ContainsKey(scene) && scene.Contains('.')) scene = scene[..scene.LastIndexOf('.')];
            var way = Ways.GetValueOrDefault(scene, new(Place.Open, -20)); book.Said($"say_{id}", d => Put(Trim(Tapes.File(path)), id.EndsWith(".page") ? Place.Page : way.Place, d), way.Loud != 0 ? way.Loud : Loudness(id, told), 5, 32000);
        }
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
