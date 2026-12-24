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

    public Mien(Likeness body, int seed) { _body = body; _seed = seed; _face = new(Likeness.Full); _shapes = new float[Likeness.Full.Morphs.Count]; }

    /// <summary>What a face says without words, as shapes from 0 to 1. She frowns a little even when she is content.</summary>
    public (string Shape, float Much)[] Mood { get; set; } = [("mouthPressLeft", .18f), ("mouthPressRight", .24f), ("browInnerUp", .12f)];

    /// <summary>How long one needs to say this, in seconds.</summary>
    public static float Long(string text) => .35f + Said(text).Sum(c => c is '.' or '?' or '!' ? .42f : c == ',' ? .22f : .066f);
    // Only what stands between quotes is said aloud.
    private static string Said(string text) { int a = text.IndexOf('“'), b = text.LastIndexOf('”'); return a >= 0 && b > a ? text[(a + 1)..b] : text; }

    private float Chance(int n, int salt) { uint h = (uint)(n * 374761393 + salt * 668265263 + _seed * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 65535f; }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>A slow wander between -1 and 1.</summary>
    private float Drift(float t, int salt) { int i = (int)Floor(t); return float.Lerp(Chance(i, salt), Chance(i + 1, salt), Ease(t - i)) * 2 - 1; }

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
    public void At(float time, Vector3? look, string? text = null, float since = 0)
    {
        Array.Clear(_shapes); foreach (var (shape, much) in Mood) Add(shape, much); float breath = Sin(time * Tau / 4.6f), loud = 0;
        if (text != null)
        {
            if (_line?.Text != text) { float seconds = Long(text); _line = (text, _face.Speak("line", MouthCues.FromText(Said(text), seconds), seconds + .3f, .12f), seconds); }
            var line = _line.Value;
            if (since < line.Seconds + .3f)
            {
                var mouth = new float[_shapes.Length]; line.Clip.SampleMorphs(mouth, since, loop: false); float into = Ease(since / .12f) * Ease((line.Seconds + .3f - since) / .3f);
                // An old mouth is lazy. It opens less than the words ask for, and lets one corner lead.
                for (int i = 0; i < mouth.Length; i++) { string name = Likeness.Full.Morphs[i]; float much = name == "jawOpen" ? .85f : name.EndsWith("Left") ? .80f : .68f; _shapes[i] = _shapes[i] * (1 - .6f * into) + mouth[i] * much * into; if (name == "jawOpen") loud = mouth[i] * into; }
            }
        }
        // While she thinks of the next word she looks past you, and then back.
        int turn = (int)Floor(time / 2.7f); bool away = Chance(turn, 3) > (text != null ? .66f : .72f); float aside = away ? Ease((time / 2.7f - turn) * 9) * Ease((turn + 1 - time / 2.7f) * 9) : 0;
        float left = 0, up = 0; var eye = new Vector3(0, 1.395f, .16f);
        if (look is { } to) { var way = to - eye; left = Atan2(way.X, Max(way.Z, .05f)); up = Atan2(way.Y, new Vector2(way.X, way.Z).Length()); }
        left += aside * (Chance(turn, 4) > .5f ? .30f : -.26f); up += aside * (Chance(turn, 5) * .30f - .24f);
        // The head goes most of the way, slower than the eyes, and never lies still.
        float over = Math.Clamp(left * .62f, -.95f, .95f) + .035f * Drift(time * .45f, 6), nod = Math.Clamp(up * .55f, -.4f, .35f) + .028f * Drift(time * .6f, 7) - .05f * loud * (.5f + Chance((int)(time * 1.7f), 8)) + .006f * breath;
        _body.Turn = new(over, nod, .05f * Drift(time * .35f, 9) + .06f * aside);
        // Eyes jump, and hold.
        const float Hold = .62f; int jump = (int)Floor(time / Hold); float t = Ease((time / Hold - jump) * Hold / .045f); var a = Small(jump - 1); var b = Small(jump); var small = Vector2.Lerp(a, b, t);
        var gaze = new Vector2(Math.Clamp(left - over + small.X, -.55f, .55f), Math.Clamp(up - nod + small.Y, -.42f, .32f)); _body.Gaze = gaze;
        // The lids go with the eyes.
        float low = Math.Clamp(-gaze.Y / .42f, 0, 1), blink = Blink(time); Add("eyeLookDownLeft", low * .8f); Add("eyeLookDownRight", low * .8f); Add("eyeWideLeft", Math.Clamp(gaze.Y * 1.6f, 0, .4f)); Add("eyeWideRight", Math.Clamp(gaze.Y * 1.6f, 0, .4f)); Add("eyeBlinkLeft", blink * (1 - .4f * low)); Add("eyeBlinkRight", blink * (1 - .4f * low));
        // Brows and lower lids work along with what is stressed.
        Add("browInnerUp", .30f * loud * Chance(turn, 10) + .05f + .05f * Drift(time * .8f, 11)); Add("browOuterUpLeft", .22f * loud * Chance(turn, 12)); Add("browDownLeft", .16f * loud * Chance(turn, 13)); Add("browDownRight", .16f * loud * Chance(turn, 13)); Add("cheekSquintLeft", .10f * loud); Add("eyeSquintLeft", .10f + .06f * Drift(time * .5f, 14)); Add("eyeSquintRight", .08f + .06f * Drift(time * .5f, 15));
        for (int i = 0; i < _shapes.Length; i++) _body[i] = Math.Clamp(_shapes[i], 0, 1);
        Vector2 Small(int n) => new((Chance(n, 16) - .5f) * .055f, (Chance(n, 17) - .5f) * .035f);
        void Add(string shape, float much) { int i = Likeness.Full.FindMorph(shape); if (i >= 0) _shapes[i] += much; }
    }
}
