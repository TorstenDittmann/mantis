using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What a recorded line does to a face. The recording says when and how strongly somebody speaks, and the text says which shapes his mouth makes.
/// In a pause the mouth rests, a loud word opens it wider, and the brows and the head go along with what he stresses.
/// </summary>
internal sealed class Lips
{
    public MouthCue[] Cues { get; }
    private readonly float[] _loud;

    public Lips(Line line)
    {
        var text = MouthCues.FromText(Plain(line.Text), 1); int steps = Math.Max(1, (int)(line.Seconds * 60)); _loud = new float[steps]; var clip = Takes.Get("say_" + line.Id);
        if (clip == null) { Array.Fill(_loud, .7f); Cues = [.. text.Select(c => c with { Seconds = c.Seconds * line.Seconds })]; return; }
        var samples = clip.Samples; int each = clip.Rate * clip.Channels / 60; for (int i = 0; i < steps; i++) { float sum = 0; int from = i * each, to = Math.Min(samples.Length, from + each); for (int k = from; k < to; k++) sum += samples[k] * samples[k]; _loud[i] = Sqrt(sum / Math.Max(1, each)); }
        float most = Max(1e-4f, _loud.Order().ElementAt((int)(steps * .93f))); for (int i = 0; i < steps; i++) _loud[i] = Min(1.3f, _loud[i] / most);
        // The text runs only while there is a voice.
        var said = new float[steps + 1]; for (int i = 0; i < steps; i++) said[i + 1] = said[i] + (_loud[i] > .10f ? .5f + .5f * _loud[i] : 0); float all = Max(1e-4f, said[^1]); var cues = new List<MouthCue>();
        foreach (var cue in text)
        {
            int at = 0; while (at < steps - 1 && said[at + 1] < cue.Seconds * all) at++; float seconds = at / 60f; if (cues.Count > 0 && seconds <= cues[^1].Seconds) seconds = cues[^1].Seconds + .004f;
            // He closes his mouth in a pause, and opens it a moment before he goes on.
            if (cues.Count > 0) { int from = (int)(cues[^1].Seconds * 60), quiet = from; while (quiet < at && _loud[quiet] > .10f) quiet++; if (at - quiet > 11) cues.Add(new(quiet / 60f + .03f, Viseme.Rest)); }
            cues.Add(cue with { Seconds = seconds, Strength = cue.Strength * Math.Clamp(.40f + .75f * At(at / 60f), .4f, 1.15f) });
        }
        Cues = [.. cues];
    }

    /// <summary>How loud he is, from 0 to about 1, a little smoothed.</summary>
    public float At(float seconds)
    {
        int at = (int)(seconds * 60); float sum = 0, all = 0; for (int k = -4; k <= 4; k++) if (at + k >= 0 && at + k < _loud.Length) { float w = 5 - Abs(k); sum += _loud[at + k] * w; all += w; } return all > 0 ? sum / all : 0;
    }
    private static string Plain(string text) { while (text.IndexOf('(') is >= 0 and var a && text.IndexOf(')', a) is > 0 and var b) text = text.Remove(a, b - a + 1); return text.Any(char.IsLetter) ? text : "mm"; }
}
