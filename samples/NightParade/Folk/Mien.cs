using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// The life in a face: breath, blinks, eyes that never quite rest, a head that follows, and a mouth that says what is written.
/// All of it comes from the time and from the words, so a picture of a moment is always the same picture. The game reads nothing of it.
/// </summary>
internal sealed class Mien
{
    private readonly Likeness _body;
    private readonly int _seed;
    private readonly FaceRig _face;
    private readonly float[] _shapes;
    private (string Text, MotionClip Clip, float Seconds)? _line;

    public Mien(Likeness body, int seed) { _body = body; _seed = seed; _face = new(body.Full); _shapes = new float[body.Full.Morphs.Count]; }

    /// <summary>One moment of a line that somebody plays: what the face does, where the eyes go away from you, and how the head turns, tips and leans.</summary>
    public readonly record struct Beat(float At, (string Shape, float Much)[] Face, Vector2 Eyes = default, Vector3 Head = default);
    /// <summary>A line as it is played: pieces of the words, each with its beginning and its length in seconds, and the beats between them.</summary>
    public sealed record Scene((string Words, float At, float Long)[] Words, Beat[] Beats)
    {
        public float Long => MathF.Max(Words[^1].At + Words[^1].Long, Beats[^1].At);
    }
    /// <summary>Lines that somebody has thought about. All others are only spoken.</summary>
    public static readonly Dictionary<string, Scene> Played = new()
    {
        // She finds it nearly funny. Then she has to look at it, and it is not.
        ["“They paid me with a comb.”"] = new([("They paid me", .25f, .95f), ("with a", 1.28f, .42f), ("comb", 2.45f, .62f)],
        [
            new(0, []),
            new(1.15f, [("mouthSmileLeft", .30f), ("mouthSmileRight", .16f), ("cheekSquintLeft", .22f), ("browOuterUpLeft", .25f)], default, new(0, .05f, .05f)),
            new(1.75f, [("mouthSmileLeft", .46f), ("mouthSmileRight", .30f), ("cheekSquintLeft", .35f), ("cheekSquintRight", .25f), ("browInnerUp", .20f)], default, new(.04f, .03f, .08f)),
            new(2.15f, [("mouthSmileLeft", .22f), ("mouthSmileRight", .08f), ("browInnerUp", .65f), ("browDownLeft", .15f), ("jawOpen", .07f)], new(.10f, -.55f), new(.06f, -.22f, .08f)),
            new(2.95f, [("browInnerUp", .85f), ("mouthFrownLeft", .25f), ("mouthFrownRight", .32f), ("mouthPressLeft", .5f), ("mouthPressRight", .5f)], new(.08f, -.58f), new(.05f, -.26f, .06f)),
            new(3.75f, [("browInnerUp", .75f), ("mouthFrownLeft", .20f), ("mouthFrownRight", .28f), ("mouthPressLeft", .55f), ("mouthPressRight", .6f), ("cheekSquintLeft", .15f)], new(.05f, -.50f), new(.03f, -.20f, .04f)),
            new(4.15f, [("browInnerUp", .60f), ("mouthPressLeft", .35f), ("mouthPressRight", .4f)], default, new(0, -.05f, .02f)),
            new(6.0f, [("browInnerUp", .30f), ("mouthPressLeft", .2f), ("mouthPressRight", .25f)])
        ]),
        // As it was recorded: she smiles over the first half, looks down at the comb, and asks the second half in earnest.
        ["“They paid me with a comb,” she says. “Where does one go with a comb?”"] = new([("They paid me with a comb", 0, 1.35f), ("Where does one go with a comb", 2.25f, 1.45f)],
        [
            new(0, []),
            new(.9f, [("mouthSmileLeft", .26f), ("mouthSmileRight", .14f), ("cheekSquintLeft", .2f), ("browOuterUpLeft", .25f)], default, new(0, .05f, .05f)),
            new(1.55f, [("mouthSmileLeft", .44f), ("mouthSmileRight", .30f), ("cheekSquintLeft", .35f), ("cheekSquintRight", .25f), ("browInnerUp", .2f)], new(.08f, -.52f), new(.05f, -.18f, .08f)),
            new(2.15f, [("mouthSmileLeft", .10f), ("browInnerUp", .65f), ("browDownLeft", .15f)], new(.08f, -.52f), new(.05f, -.22f, .08f)),
            new(2.75f, [("browInnerUp", .80f), ("eyeWideLeft", .15f), ("eyeWideRight", .12f)], default, new(0, -.02f, .10f)),
            new(3.85f, [("browInnerUp", .75f), ("mouthFrownLeft", .2f), ("mouthFrownRight", .28f), ("mouthPressLeft", .4f), ("mouthPressRight", .45f)], default, new(0, -.03f, .10f)),
            new(5.6f, [("browInnerUp", .30f), ("mouthPressLeft", .25f), ("mouthPressRight", .3f)], new(.04f, -.35f), new(.02f, -.12f, .03f))
        ]),
        // She says it past you first, to the table. Then she looks up, and leaves it standing there.
        ["“That is not what I saw,” says Oyuki."] = new([("That is not what I saw", .0f, 1.8f)],
        [
            new(0, [("browDownLeft", .15f), ("browDownRight", .15f)], new(.12f, -.45f), new(.10f, -.20f, 0)),
            new(.45f, [("browInnerUp", .30f), ("browDownLeft", .20f)], new(.10f, -.35f), new(.08f, -.14f, 0)),
            new(.80f, [("browInnerUp", .55f), ("eyeWideLeft", .22f), ("eyeWideRight", .18f)], default, new(0, .02f, -.03f)),
            new(1.75f, [("browInnerUp", .45f), ("browDownLeft", .35f), ("browDownRight", .30f), ("mouthPressLeft", .3f), ("mouthPressRight", .35f)], default, new(0, .03f, -.03f)),
            new(2.6f, [("browInnerUp", .35f), ("browDownLeft", .35f), ("browDownRight", .32f), ("mouthPressLeft", .6f), ("mouthPressRight", .65f), ("mouthFrownRight", .2f)], default, new(0, .01f, -.02f)),
            new(4.4f, [("browInnerUp", .20f), ("mouthPressLeft", .35f), ("mouthPressRight", .4f)])
        ])
    };

    /// <summary>What a face says without words, as shapes from 0 to 1. She frowns a little even when she is content.</summary>
    public (string Shape, float Much)[] Mood { get; set; } = [("mouthPressLeft", .18f), ("mouthPressRight", .24f), ("browInnerUp", .12f)];

    /// <summary>From 0 to 1: how much somebody has gone rigid, because they stare at what cannot be there. And how deeply somebody sleeps.</summary>
    public float Still { get; set; } public float Asleep { get; set; }
    public bool Blind { get; set; }
    /// <summary>From 0 to 1: asleep with open eyes. The lids hang, the mouth is loose, the eyes stay where they are and look at nothing.</summary>
    public float Dreams { get; set; }

    /// <summary>Where the eyes are, in the space of the body.</summary>
    public Vector3 Eye { get; init; } = new(0, 1.395f, .16f);

    /// <summary>How long one needs to say this, in seconds.</summary>
    public static float Long(string text) => Heard(text) is { } heard ? Spoken.Each * (heard.TrimEnd('0', '1').Length + 1) : Played.TryGetValue(text, out var scene) ? scene.Long : .35f + Said(text).Sum(c => c is '.' or '?' or '!' ? .42f : c == ',' ? .22f : .080f);
    /// <summary>How loud a recorded line is over its length, or null where nobody has recorded it.</summary>
    private static string? Heard(string text) => Spoken.Lines.GetValueOrDefault(Sounds.Voices.Family(text)[4..]);
    private static float Loud(string heard, float since) { float f = since / Spoken.Each - .5f; int i = (int)Floor(f); return float.Lerp(One(i), One(i + 1), f - i) / 9; float One(int k) => k < 0 || k >= heard.Length ? 0 : heard[k] - '0'; }
    /// <summary>
    /// The mouth for a recording. Its long silences are where the sentences end, so every sentence gets its own piece of the sound, and within a piece the letters go by only while there is a voice.
    /// </summary>
    private static MouthCue[] Follow(string said, string heard)
    {
        var words = said.Split(['.', ',', '?', '!', ';', ':', '…'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries); var spans = new List<(int From, int To)>();
        for (int i = 0; i < heard.Length; i++) if (heard[i] > '1') { if (spans.Count > 0 && i - spans[^1].To <= 3) spans[^1] = (spans[^1].From, i + 1); else spans.Add((i, i + 1)); }
        if (spans.Count == 0 || words.Length == 0) return [new(0, Viseme.Rest)];
        // Only the longest silences count, and no more of them than there are ends of sentences.
        while (spans.Count > words.Length) { int k = Enumerable.Range(0, spans.Count - 1).MinBy(i => spans[i + 1].From - spans[i].To); spans[k] = (spans[k].From, spans[k + 1].To); spans.RemoveAt(k + 1); }
        var all = new List<MouthCue> { new(0, Viseme.Rest) }; int next = 0; float letters = words.Sum(w => w.Length), long_ = spans.Sum(p => p.To - p.From), spent = 0, told = 0;
        for (int k = 0; k < spans.Count; k++)
        {
            // Where two sentences are said in one breath they share its piece.
            spent += spans[k].To - spans[k].From; int first = next; do told += words[next++].Length; while (next < words.Length && words.Length - next > spans.Count - 1 - k && (k == spans.Count - 1 || (told + words[next].Length / 2f) / letters < spent / long_));
            var open = Enumerable.Range(spans[k].From, spans[k].To - spans[k].From).Where(i => heard[i] > '2').ToArray(); if (open.Length == 0) continue; float each = open.Length * Spoken.Each;
            float When(float t) { float f = Math.Clamp(t / each, 0, 1) * open.Length; int i = Math.Min((int)f, open.Length - 1); return (open[i] + f - i) * Spoken.Each; }
            float begins = MathF.Max(all[^1].Seconds + .01f, open[0] * Spoken.Each - .05f); all.Add(new(begins, Viseme.Rest)); foreach (var cue in MouthCues.FromText(string.Join(" ", words[first..next]), each)) if (When(cue.Seconds) is var at && at > all[^1].Seconds + .005f) all.Add(cue with { Seconds = at });
            float ends = MathF.Max(all[^1].Seconds + .01f, spans[k].To * Spoken.Each); all.Add(new(ends, Viseme.Rest));
        }
        return [.. all];
    }
    // Only what stands between quotes is said aloud.
    private static string Said(string text) { string said = ""; for (int a = text.IndexOf('“'); a >= 0; a = text.IndexOf('“', a + 1)) { int b = text.IndexOf('”', a); if (b < 0) break; said += text[(a + 1)..b] + " "; } return said == "" ? text : said.TrimEnd(); }

    private float Chance(int n, int salt) { uint h = (uint)(n * 374761393 + salt * 668265263 + _seed * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 65535f; }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>A slow wander between -1 and 1.</summary>
    private float Drift(float t, int salt) { int i = (int)Floor(t); return (float.Lerp(Chance(i, salt), Chance(i + 1, salt), Ease(t - i)) * 2 - 1) * (1 - .85f * Still); }

    // One blink in each stretch of a few seconds, sometimes two. Down fast, up slowly.
    private float Blink(float time)
    {
        const float Each = 3.4f; int n = (int)Floor(time / Each); float most = 0;
        for (int k = n - 1; k <= n; k++) { float at = k * Each + .3f + 2.6f * Chance(k, 1); most = Max(most, One(time - at)); if (Chance(k, 2) > .8f) most = Max(most, One(time - at - .34f)); }
        return most;
        static float One(float t) => t is < 0 or > .34f ? 0 : t < .09f ? Ease(t / .09f) : t < .12f ? 1 : 1 - Ease((t - .12f) / .22f);
    }

    /// <summary>
    /// Bring the face to a moment. Look is a point in the space of the body, or null when nobody is there. Text is what is said, begun so many seconds ago.
    /// </summary>
    public void At(float time, Vector3? look, string? text = null, float since = 0, Vector3? faced = null)
    {
        if (since < 0) text = null; Array.Clear(_shapes); foreach (var (shape, much) in Mood) Add(shape, much); float breath = Sin(time * Tau / 4.6f), loud = 0;
        if (text != null)
        {
            if (_line?.Text != text) { float seconds = Long(text); _line = (text, _face.Speak("line", Cues(text, seconds), seconds + .3f, .075f), seconds); }
            var line = _line.Value;
            if (since < line.Seconds + .3f)
            {
                var mouth = new float[_shapes.Length]; line.Clip.SampleMorphs(mouth, since, loop: false); float into = Ease(since / .12f) * Ease((line.Seconds + .3f - since) / .3f); float voice = Heard(text) is { } sound ? Loud(sound, since) : .72f;
                // An old mouth is lazy. It opens less than the words ask for, and lets one corner lead.
                for (int i = 0; i < mouth.Length; i++) { string name = _body.Full.Morphs[i]; float much = name.StartsWith("mouthPress") || name.StartsWith("mouthRoll") ? 1.5f : name == "jawOpen" ? .30f + .76f * voice : name.EndsWith("Left") ? .80f : .68f; _shapes[i] = _shapes[i] * (1 - .6f * into) + mouth[i] * much * into; if (name == "jawOpen") loud = mouth[i] * into; }
            }
        }
        // Somebody who plays a line decides where she looks. Between the beats everything eases.
        Beat now = default; bool playing = false;
        if (text != null && Played.TryGetValue(text, out var scene) && since < scene.Long)
        {
            playing = true; var beats = scene.Beats; int k = 0; while (k + 2 < beats.Length && beats[k + 1].At <= since) k++; float go = Ease((since - beats[k].At) / (beats[k + 1].At - beats[k].At));
            foreach (var (shape, much) in beats[k].Face) Add(shape, much * (1 - go)); foreach (var (shape, much) in beats[k + 1].Face) Add(shape, much * go);
            // The eyes go first and the head comes after them.
            now = new(since, [], Vector2.Lerp(beats[k].Eyes, beats[k + 1].Eyes, Ease((since - beats[k].At) / .16f)), Vector3.Lerp(beats[k].Head, beats[k + 1].Head, go));
        }
        // While she thinks of the next word she looks past you, and then back.
        int turn = (int)Floor(time / 2.7f); bool away = Still < .5f && Asleep < .5f && Chance(turn, 3) > (text != null ? .66f : .72f); float aside = away && !playing ? Ease((time / 2.7f - turn) * 9) * Ease((turn + 1 - time / 2.7f) * 9) : 0;
        float left = 0, up = 0; var eye = Eye;
        if (look is { } to) { var way = to - eye; left = Atan2(way.X, Max(way.Z, .05f)); up = Atan2(way.Y, new Vector2(way.X, way.Z).Length()); }
        // The eyes are there at once. The head is still where it looked before, and comes after them.
        float across = left, high = up; if (faced is { } old) { var way = old - eye; across = Atan2(way.X, Max(way.Z, .05f)); high = Atan2(way.Y, new Vector2(way.X, way.Z).Length()); }
        across += aside * (Chance(turn, 4) > .5f ? .30f : -.26f); high += aside * (Chance(turn, 5) * .30f - .24f);
        left += aside * (Chance(turn, 4) > .5f ? .30f : -.26f); up += aside * (Chance(turn, 5) * .30f - .24f);
        // The head goes most of the way, slower than the eyes, and never lies still.
        float over = Math.Clamp(across * .62f, -.95f, .95f) + .035f * Drift(time * .45f, 6), nod = Math.Clamp(high * .55f, -.4f, .35f) + .028f * Drift(time * .6f, 7) - .05f * loud * (.5f + Chance((int)(time * 1.7f), 8)) + .006f * breath;
        over += now.Head.X; nod += now.Head.Y; left += now.Eyes.X; up += now.Eyes.Y;
        _body.Turn = new(over, nod, .05f * Drift(time * .35f, 9) + .06f * aside + now.Head.Z);
        // Eyes jump, and hold.
        const float Hold = .62f; int jump = (int)Floor(time / Hold); float t = Ease((time / Hold - jump) * Hold / .045f); var a = Small(jump - 1); var b = Small(jump); var small = Vector2.Lerp(a, b, t);
        var gaze = new Vector2(Math.Clamp(left - over + small.X, -.55f, .55f), Math.Clamp(up - nod + small.Y, -.42f, .32f)); _body.Gaze = gaze;
        // The lids go with the eyes.
        float low = Math.Clamp(-gaze.Y / .42f, 0, 1), blink = Blink(time) * (Still > .5f && Chance((int)Floor(time / 3.4f), 21) < .7f ? 0 : 1); Add("eyeLookDownLeft", low * .8f); Add("eyeLookDownRight", low * .8f); Add("eyeWideLeft", Math.Clamp(gaze.Y * 1.6f, 0, .4f)); Add("eyeWideRight", Math.Clamp(gaze.Y * 1.6f, 0, .4f)); Add("eyeBlinkLeft", blink * (1 - .4f * low)); Add("eyeBlinkRight", blink * (1 - .4f * low));
        // Brows and lower lids work along with what is stressed.
        Add("browInnerUp", .30f * loud * Chance(turn, 10) + .05f + .05f * Drift(time * .8f, 11)); Add("browOuterUpLeft", .22f * loud * Chance(turn, 12)); Add("browDownLeft", .16f * loud * Chance(turn, 13)); Add("browDownRight", .16f * loud * Chance(turn, 13)); Add("cheekSquintLeft", .10f * loud); Add("eyeSquintLeft", .10f + .06f * Drift(time * .5f, 14)); Add("eyeSquintRight", .08f + .06f * Drift(time * .5f, 15));
        if (Still > 0) { Add("eyeWideLeft", .45f * Still); Add("eyeWideRight", .40f * Still); Add("browInnerUp", .45f * Still); Add("browOuterUpLeft", .20f * Still * Chance(1, 22)); Add("jawOpen", .10f * Still * Chance(2, 22)); }
        if (Blind) { Add("eyeBlinkLeft", 1); Add("eyeBlinkRight", 1); Add("browInnerUp", .12f); }
        if (Dreams > 0) { _body.Gaze = Vector2.Lerp(gaze, new(0, .06f), Dreams); for (int i = 0; i < _shapes.Length; i++) _shapes[i] *= 1 - Dreams; Add("eyeBlinkLeft", .30f * Dreams); Add("eyeBlinkRight", .36f * Dreams); Add("jawOpen", (.13f + .02f * breath) * Dreams); Add("mouthLowerDownLeft", .12f * Dreams); }
        if (Asleep > 0) { _body.Gaze = Vector2.Lerp(gaze, new(0, -.3f), Asleep); _body.Turn = Vector3.Lerp(_body.Turn, new(.5f, -.1f, .12f), Asleep); foreach (string s in (string[])["eyeBlinkLeft", "eyeBlinkRight"]) { int i = _body.Full.FindMorph(s); _shapes[i] = float.Lerp(_shapes[i], 1, Asleep); } Add("jawOpen", .16f * Asleep); }
        for (int i = 0; i < _shapes.Length; i++) _body[i] = Math.Clamp(_shapes[i], 0, 1);
        static MouthCue[] Cues(string text, float seconds)
        {
            if (Heard(text) is { } heard) return Follow(Said(text), heard);
            if (!Played.TryGetValue(text, out var scene)) return MouthCues.FromText(Said(text), seconds);
            var all = new List<MouthCue> { new(0, Viseme.Rest) }; foreach (var (words, at, each) in scene.Words) { if (at > all[^1].Seconds + .1f) all.Add(new(MathF.Max(all[^1].Seconds + .01f, at - .06f), Viseme.Rest)); all.AddRange(MouthCues.FromText(words, each).Select(c => c with { Seconds = c.Seconds + at }).Where(c => c.Seconds > all[^1].Seconds)); }
            return [.. all];
        }
        Vector2 Small(int n) => new((Chance(n, 16) - .5f) * .055f, (Chance(n, 17) - .5f) * .035f);
        void Add(string shape, float much) { int i = _body.Full.FindMorph(shape); if (i >= 0) _shapes[i] += much; }
    }
}
