using System.Text.RegularExpressions;
using static System.Math;

/// <summary>
/// What the Old Ones say in chapter 11. No actor could play them, so no actor does: they pipe, and the words stand below the picture. But it is a language.
/// Every word has its own tune and keeps it, one note for each syllable on the five steps of their scale, so that "wake" is the same three times and
/// "stars" sounds like "star". "Voice" and "word" are the four notes that Gedney whistles. That is what they mean, and he never knew.
/// </summary>
static class Tongue
{
    private const double N = Pipes.Home;
    // How slowly, how much breath, how high, and how far away the walls are.
    private readonly record struct Way(string Id, string Says, double Pace = 1, double Breath = .4, double Up = 0, double Wet = .22, double Loud = -20);
    private static readonly Way[] All =
    [
        new("c11.wake", "cold", 2.4, .9, -7.2), new("c11.wake.2", "the air is thin. it is the wrong air", 1.5, .8, -4.8), new("c11.wake.3", "small warm animals. they scream", 1.2, .6),
        new("c11.table", "this one was opened. while it slept", 1.45, .5, -4.8), new("c11.table.2", "with small knives. with great care", 1.5, .5, -4.8), new("c11.table.3", "they wished to know", 1.7, .5, -4.8),
        new("c11.kin", "wake. the sky is wrong", 1.25, .4), new("c11.kin.2", "wake. we have slept too long", 1.25, .4), new("c11.six", "six do not answer", 1.7, .6, -4.8), new("c11.six.2", "upright then. and the star. there is time for that", 1.3, .4, -2.4),
        new("c11.lamp", "one of them holds a light", 1.05, .5), new("c11.lamp.2", "it is afraid. so is this one", 1.2, .6), new("c11.word.2", "it has our word", 1, .4, 2.4), new("c11.word.3", "where did it hear our word", .95, .4, 2.4), new("c11.answer.2", "it says the word. and does not know what it says", 1.25, .4),
        new("c11.learn", "they opened one of us. to learn", 1.4, .4, -4.8), new("c11.learn.2", "we open one of them", 1.6, .4, -7.2), new("c11.flight", "the star have moved", 1.5, .5, 2.4, .1), new("c11.flight.2", "the mountains have not", 1.5, .5, 0, .1),
        new("c11.home", "no lamp", 1.9, .6, -2.4, .7), new("c11.home.2", "no voice", 1.9, .6, -4.8, .7), new("c11.home.3", "ice. up to the third floor", 1.4, .5, -4.8, .6), new("c11.house", "this was a door. someone lived here who sang", 1.4, .4, 0, .6), new("c11.deep", "the last wall says where they went", 1.25, .4, 0, .6), new("c11.deep.2", "down. to the water", 1.6, .4, -4.8, .6),
        new("c11.names", "the small ones counted us", 1.3, .4, 0, .4), new("c11.names.2", "we have names", 1.7, .3, 2.4, .5), new("c11.voice.2", "there. someone calls", 1.1, .5, 2.4, .5), new("c11.voice.3", "someone is alive", 1, .4, 4.8, .5), new("c11.false", "it has our voice", 1.3, .8, -2.4, .4), new("c11.false.2", "it has no one's face", 1.5, .8, -4.8, .4),
        new("c11.fallen", "the roof has come down here", 1.3, .4, -2.4, .5), new("c11.fallen.2", "that stops only what has bones", 1.3, .4, -4.8, .5), new("c11.echo", "that was our own voice", 1.45, .5, -2.4, .5), new("c11.young", "they left in order. the young ones first", 1.35, .4, 0, .5), new("c11.lights", "they took their lamp with them", 1.3, .4, 0, .5), new("c11.lights.2", "they meant to light them again", 1.55, .5, -4.8, .5),
        new("c11.image", "someone stands in the ice", 1.35, .4, 0, .4), new("c11.image.2", "so that is what they saw", 1.5, .5, -4.8, .4),
        new("c11.toy", "this was made for small arms", 1.3, .4, 0, .4), new("c11.toy.2", "it still knows our word", 1.25, .4, 2.4, .4),
        new("c11.lost", "we made you", 1.5, .2, 4.8, .9, -14),
    ];
    private static readonly double[] Scale = [-4.8, -2.4, 0, 2.4, 4.8, 7.2, 9.6];
    private static readonly HashSet<string> Small = ["the", "is", "a", "it", "of", "to", "and", "with", "do", "for", "have", "has", "was", "so"];

    private static int Syllables(string word) { string w = Regex.Replace(word, "[^a-z]", ""); if (w.EndsWith("ed") && w.Length > 4 && w[^3] is not ('t' or 'd')) w = w[..^2]; else if (w.EndsWith('e') && w.Length > 3) w = w[..^1]; return Max(1, Regex.Matches(w, "[aeiouy]+").Count); }
    /// <summary>The tune of a word. It comes from the letters, so it is the same wherever the word stands.</summary>
    private static (double[] Notes, double[] Long) Word(string word)
    {
        if (word is "voice" or "word") return ([0, 7.2, 4.8, 0], [.5, .55, 1.1, 1.3]); var d = new Dice(Dice.Seed("tongue/" + word)); int n = Syllables(word) + (Small.Contains(word) ? 0 : 1); var notes = new double[n]; var longs = new double[n]; int at = 1 + d.Pick(5);
        for (int i = 0; i < n; i++) { notes[i] = Scale[at]; longs[i] = Small.Contains(word) ? .55 : i == n - 1 ? d.Between(1.2, 1.7) : d.Between(.6, 1); int step = 1 + d.Pick(3); at = d.Unit() < .5 && at - step >= 0 || at + step > 6 ? Max(0, at - step) : at + step; }
        return (notes, longs);
    }

    public static void Make(Book book)
    {
        var place = new Hall(4.6, 1.8, 2400, 1.3, .06);
        foreach (var way in All) book.Said("say_" + way.Id, d =>
        {
            var y = Dsp.New(18); double at = .04, unit = .19 * way.Pace, before = double.NaN;
            foreach (string part in way.Says.Split(". "))
            {
                var words = part.Split(' '); double fall = 0;
                for (int k = 0; k < words.Length; k++)
                {
                    var (notes, longs) = Word(words[k]); bool small = Small.Contains(words[k]); double loud = small ? .55 : 1, seconds = longs.Sum() * unit, first = double.IsNaN(before) || k == 0 ? notes[0] - 1.2 : before; if (k == words.Length - 1) { seconds *= 1.35; fall = .7; }
                    // One breath for a word. The notes slide into each other as if the pipe were soft, and the last of a sentence sinks a little.
                    double unitNow = seconds / longs.Sum(); double At(double t) { double begin = 0, from = first; for (int i = 0; i < notes.Length; i++) { double l = longs[i] * unitNow; if (t < begin + l || i == notes.Length - 1) return N + way.Up + from + (notes[i] - from) * Dsp.Ease((t - begin) / Min(.09, l * .5)) - fall * Dsp.Ease((t - seconds * .7) / (seconds * .3)) + .10 * Min(1, (t - begin) * 3) * Sin(Tau * 4.6 * t); begin += l; from = notes[i]; } return N; }
                    double Push(double t) { double begin = 0, g = .7; foreach (double l0 in longs) { double l = l0 * unitNow; if (t >= begin) g = .62 + .38 * Exp(-(t - begin) * 3.2) * Dsp.Ease((t - begin) / .03); begin += l; } return g * Dsp.Ease(t / .035) * Dsp.Ease((seconds - t) / Min(.16, seconds * .3)); }
                    y.Mix(Beasts.Reeds(d, seconds, At, .4 * way.Breath, way.Up < 0 ? .75 : .45, .09, 3).Shape(Push), at, loud); before = notes[^1]; at += seconds + (small ? .02 : .06) * way.Pace;
                }
                at += .42 * way.Pace;
            }
            // Whoever reads what it says needs a moment, too.
            double whole = Max(at + .1, .9 + way.Says.Length / 14.0); return place.Around(new Stereo(whole).Add(y[..(int)(whole * Dsp.Rate)], 0), way.Wet, way.Wet > .3 ? 2.6 : 1.2);
        }, way.Loud, 4);
    }
}
