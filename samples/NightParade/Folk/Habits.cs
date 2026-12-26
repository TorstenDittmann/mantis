using System.Numerics;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What somebody does without knowing it while one stands before them: one habit each, for the hands and for the face, that comes from their work or from what happened to them.
/// It comes and goes by the clock, so a picture of a moment is always the same picture. The game reads nothing of it.
/// </summary>
internal static class Habits
{
    /// <param name="Every">Seconds from one time to the next.</param>
    /// <param name="Long">How long it takes.</param>
    /// <param name="Hands">The arms at a share of the way through, from 0 to 1. They come from wherever they hang, and go back there.</param>
    /// <param name="Face">Shapes of the face, all at their most in the middle.</param>
    /// <param name="Eyes">Where the eyes go meanwhile, to the left and up, in radians.</param>
    /// <param name="Head">How the head turns, nods up and tips meanwhile.</param>
    private sealed record Habit(float Every, float Long, Func<Stance, float, Stance> Hands, (string Shape, float Much)[] Face, Vector2 Eyes = default, Vector3 Head = default);

    private static readonly Dictionary<string, Habit> Of = new()
    {
        // The hand goes to her belt, where the comb is that they paid her with. The thumb counts its teeth.
        ["oyuki"] = new(11, 3.4f, (s, t) => { float teeth = .012f * Sin(t * PI * 7); return s.Arm(false, new(-.085f + teeth, .985f, .205f), new(.93f, .16f, -.10f), new(.05f, -.10f, -1), .50f).Arm(true, new(.075f, .930f, .215f), new(-.93f, .10f, .05f), new(-.05f, .25f, -1), .30f); }, [("mouthPressLeft", .25f), ("browInnerUp", .25f)], new(.10f, -.30f), new(-.05f, -.10f, -.07f)),
        // She pulls her sleeves over her hands, one after the other. In the litter it was cold.
        ["chiyo"] = new(9, 3.2f, (s, t) => { float pull = .045f * Sin(t * PI * 3); return s.Arm(true, new(.055f, .905f - Max(0, pull), .225f), new(-.95f, -.12f, .20f), new(.10f, -.35f, -.90f), .75f).Arm(false, new(-.055f, .900f + Min(0, pull), .235f), new(.95f, -.12f, .20f), new(-.10f, -.35f, -.90f), .75f); }, [("mouthPressLeft", .3f), ("mouthPressRight", .3f), ("browInnerUp", .3f)], new(-.06f, -.38f), new(0, -.10f, .03f)),
        // His thumb goes over the burnt palm. He turns the good eye to you, and the other one closes.
        ["genzo"] = new(10, 3.6f, (s, t) => { float rub = .010f * Sin(t * PI * 8); return s.Arm(true, new(.085f, .935f, .235f), new(-.80f, .05f, .55f), new(-.10f, .92f, -.30f), .25f).Arm(false, new(-.020f + rub, .985f, .235f + rub), new(.85f, -.30f, .35f), new(.10f, -.95f, -.10f), .45f); }, [("eyeSquintRight", .7f), ("eyeBlinkRight", .42f), ("cheekSquintRight", .5f), ("browDownRight", .35f)], default, new(-.16f, -.02f, .05f)),
        // He knocks the flour off his hands, which has not been on them since the wheel stands, and looks to the pond.
        ["miller"] = new(8, 2.6f, (s, t) => { float clap = .016f + .034f * Abs(Cos(t * PI * 4)), slip = .020f * Sin(t * PI * 4); return s.Arm(true, new(clap + .012f, 1.005f + slip, .215f), new(-.10f, .50f, .85f), new(-1, 0, 0), .08f).Arm(false, new(-clap - .012f, 1.005f - slip, .215f), new(.10f, .50f, .85f), new(1, 0, 0), .08f); }, [("browInnerUp", .35f), ("mouthPressRight", .3f)], new(.42f, .02f), new(.12f, .02f, 0)),
        // She has nothing in her fingers and tries its teeth all the same. The lips go in over the gums.
        ["suma"] = new(9, 3.6f, (s, t) => { float along = .022f * Sin(t * PI * 5); return s.Arm(true, new(.070f, 1.010f, .235f), new(-.75f, .30f, .60f), new(-.30f, .20f, -.90f), .62f).Arm(false, new(-.060f + along, 1.030f, .240f), new(.78f, .20f, .55f), new(.30f, -.55f, -.70f), .55f); }, [("mouthRollLower", .6f), ("mouthRollUpper", .6f), ("eyeSquintLeft", .3f), ("eyeSquintRight", .3f)], new(0, -.30f), new(0, -.07f, .04f)),
        // She dries her hands on her apron, whether they are wet or not.
        ["otama"] = new(8, 2.4f, (s, t) => { float down = .050f * Sin(t * PI * 4); return s.Arm(true, new(.110f, .800f + down, .165f), new(-.25f, -.90f, .30f), new(-.10f, -.15f, -.95f), .15f).Arm(false, new(-.110f, .800f - down, .165f), new(.25f, -.90f, .30f), new(.10f, -.15f, -.95f), .15f); }, [("mouthSmileLeft", .28f), ("cheekSquintLeft", .2f)], default, new(0, -.02f, .10f)),
        // He strokes his chin downward before he says what a thing costs.
        ["tadasuke"] = new(10, 3.2f, (s, t) => s.Arm(false, new(.012f, 1.205f - .032f * (.5f - .5f * Cos(t * Tau * 2)), .158f), new(.16f, .96f, -.16f), new(.05f, .16f, -1), .42f, new(-.6f, -1, .1f)), [("mouthPressLeft", .4f), ("mouthPressRight", .4f), ("browDownLeft", .2f), ("browDownRight", .2f)], new(.05f, -.18f), new(.03f, .05f, -.03f)),
        // The right shoulder still carries the pole. He rolls it and holds it.
        ["jinbei"] = new(9, 3.0f, (s, t) => s.Bend("chest", -.06f, .02f, .06f * Sin(t * PI * 2)).Arm(true, new(-.082f, 1.150f, .120f), new(-.88f, .28f, -.40f), new(-.30f, -.10f, -.95f), .30f, new(.35f, -1, .25f)), [("eyeSquintLeft", .3f), ("eyeSquintRight", .4f), ("mouthFrownRight", .3f)], new(-.12f, -.22f), new(-.08f, -.04f, -.08f)),
        // As everybody does who has taken a hot kettle by the handle: he blows on his fingers and shakes them out.
        ["shichi"] = new(9, 2.8f, (s, t) => { float shakes = Smooth((t - .55f) * 6) * .03f * Sin(t * PI * 16); return s.Arm(false, new(-.008f + shakes, 1.165f - .05f * Smooth((t - .5f) * 6), .215f), new(.35f, .90f, -.05f), new(.10f, .10f, -1), .38f); }, [("mouthPucker", .55f), ("browInnerUp", .3f)], new(-.05f, -.30f), new(-.03f, -.06f, .03f)),
        // Hands behind her back, and up on her toes, because something behind you is more interesting.
        ["suzu"] = new(7, 2.8f, (s, t) => s.Hips(new(0, .018f * Sin(t * PI) * Sin(t * PI * 3) + .010f, .012f)).Bend("chest", .10f * Sin(t * Tau)).Arm(true, new(.035f, .885f, -.165f), new(-.85f, -.45f, -.10f), new(0, -.10f, -1), .45f, new(.9f, -.2f, -.6f)).Arm(false, new(-.035f, .900f, -.170f), new(.85f, -.45f, -.10f), new(0, -.10f, -1), .45f, new(-.9f, -.2f, -.6f)), [("mouthSmileLeft", .3f), ("mouthSmileRight", .3f), ("browOuterUpLeft", .3f), ("browOuterUpRight", .3f)], new(.34f, .10f), new(.14f, .05f, .10f))
    };

    /// <summary>The hands at one moment of it, for a picture.</summary>
    public static Action<Stance>? At(string id, float through) => Of.TryGetValue(id, out var h) ? s => h.Hands(s, through) : null;
    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>Where somebody is in it: how far through, and how much of it is there. Whoever lies does it at once, because the hands do not know that they should be still.</summary>
    /// <param name="near">How close you are, from 0 to 1. Nobody does it for the empty street.</param>
    private static (float Through, float Much) Now(string id, float time, float near, float? lied = null)
    {
        if (!Of.TryGetValue(id, out var h) || near <= 0) return default; float t;
        if (lied is { } since && since < h.Long) t = since / h.Long; else { float clock = time + id.Sum(c => c) * .37f, turn = Floor(clock / h.Every); t = (clock - turn * h.Every - .8f) / h.Long; } if (t is <= 0 or >= 1) return default;
        return (t, Smooth(t * h.Long / .75f) * Smooth((1 - t) * h.Long / .85f) * near);
    }
    public static Action<Stance>? Hands(string id, float time, float near, float? lied = null)
    {
        var (t, much) = Now(id, time, near, lied); if (much <= 0) return null; var h = Of[id]; return s => s.Part(much, own => h.Hands(own, t));
    }
    public static (float Much, (string Shape, float Much)[] Face, Vector2 Eyes, Vector3 Head) Face(string id, float time, float near, float? lied = null)
    {
        var (_, much) = Now(id, time, near, lied); return much <= 0 ? (0, [], default, default) : (much, Of[id].Face, Of[id].Eyes, Of[id].Head);
    }
}
