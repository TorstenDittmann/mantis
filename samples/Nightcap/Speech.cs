using System.Text;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// How a line sounds and moves the mouth in the language the player reads. It belongs to drawing and sound only: a
/// line takes another time in every language, so nothing here may reach the simulation.
/// </summary>
internal sealed class Speech(FaceRig rig)
{
    private readonly Dictionary<string, MotionClip> _mouths = [];
    private readonly Dictionary<(string, float), SoundClip> _voices = [];

    // Hiragana from U+3041. Katakana has the same order 96 places later.
    private static readonly string[] Kana = ("a a i i u u e e o o ka ga ki gi ku gu ke ge ko go sa za shi ji su zu se ze so zo ta da chi ji - tsu zu te de to do " +
        "na ni nu ne no ha ba pa hi bi pi fu bu pu he be pe ho bo po ma mi mu me mo ya ya yu yu yo yo ra ri ru re ro wa wa i e o n vu ka ke").Split(' ');
    private static readonly string[] Syllables = ["ka", "to", "mi", "su", "ne", "ho", "ku", "shi", "ma", "re", "ko", "na"];

    public MotionClip Mouth(string text) => _mouths.TryGetValue(text, out var clip) ? clip : _mouths[text] = rig.Speak("line", Cues(text));

    public SoundClip Say(string text, float pitch) => _voices.TryGetValue((text, pitch), out var clip) ? clip
        : _voices[(text, pitch)] = Voice.Say(Cues(text), pitch, text.EndsWith('?') || text.EndsWith('\uff1f') ? 1.25f : .88f);

    /// <summary>The broadcast: every caption is read out when it shows, through an old loudspeaker.</summary>
    public SoundClip Broadcast(Captions captions, TextTable texts, float seconds)
    {
        const int Rate = SoundClip.SampleRate;
        var samples = new float[(int)(seconds * Rate)];
        foreach (var line in captions.All)
        {
            float longest = line.End - line.Start;
            var cues = Cues(texts.Get(line.Text), longest);
            Voice.Say(cues, 118, .9f).Samples.CopyTo(samples.AsSpan((int)(line.Start * Rate)));
        }
        float low = 0, high = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float hiss = SeededNoise.At(i, 1) - .5f, crackle = SeededNoise.At(i / 7, 2) > .9994f ? hiss * 1.2f : 0;
            float x = samples[i] * .9f + hiss * .045f + crackle;
            // Only the middle of the voice gets through.
            low += (x - low) * .5f;
            high += (low - high) * .1f;
            samples[i] = MathF.Tanh((low - high) * 2.2f) * .5f * Math.Min(1, Math.Min(i, samples.Length - i) / (.15f * Rate));
        }
        return new(samples);
    }

    // The cues are estimated from English spelling, so other scripts are spelled out first.
    private static MouthCue[] Cues(string text, float longest = float.PositiveInfinity)
    {
        string spelled = Spell(text);
        return MouthCues.FromText(spelled, MathF.Min(longest, MathF.Max(.4f, MouthCues.FromText(spelled, 1).Length * .078f)));
    }

    private static string Spell(string text)
    {
        var result = new StringBuilder();
        foreach (char c in text)
        {
            int kana = c is >= '\u30a1' and <= '\u30f6' ? c - 0x30a1 : c is >= '\u3041' and <= '\u3096' ? c - 0x3041 : -1;
            if (kana >= 0) result.Append(Kana[kana].Replace("-", ""));
            // The sound of a kanji is not in the letter. Two syllables look right enough.
            else if (c is >= '\u4e00' and <= '\u9fff') result.Append(Syllables[c % 12]).Append(Syllables[c / 12 % 12]);
            else result.Append(c switch { '\u3001' => ',', '\u3002' => '.', '\uff01' => '!', '\uff1f' => '?', _ => c });
        }
        return result.ToString();
    }
}
