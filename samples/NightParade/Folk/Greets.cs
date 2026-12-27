using System.Numerics;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What people do when you come near, so that one sees from the road how one stands with them. Whoever has something to thank you for bows low, children wave, most only nod, whoever is afraid shrinks back, whoever works or bathes looks up for a moment, and whoever is done with you turns their back, also while you walk round them.
/// It is only the picture: they stand where the game has them, and it reads nothing of it.
/// </summary>
internal static class Greets
{
    /// <summary>What it is about somebody at the moment.</summary>
    internal sealed class State { public bool Waits = true; public float Since = 99, Away, Shrinks; }

    /// <summary>For the pictures: how far away the eye is taken to be, instead of where it is.</summary>
    internal static float? Comes;
    // From how far one greets, and how far one has to go before it happens again.
    private const float Hails = 12, Calls = 16, Nears = 8, Leaves = 20, Turns = 9;
    // Whoever lives on guests bows to everybody who comes down the street, whatever they think of them.
    // Whoever gave a contract that is over does it too, until the first word about it has been said.
    private static readonly HashSet<string> Hosts = ["isaku", "shino", "otama", "tokuji", "goro", "tami"];

    private static float Up(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    private static float Held(float t, float down, float stays, float up) => Up(0, down, t) * (1 - Up(down + stays, down + stays + up, t));

    /// <summary>The same moment, with what coming near does to it.</summary>
    public static People.Moment Near(Canvas canvas, People.Moment now, State state, string who, float dt)
    {
        // Whoever was not seen for a while greets you round the next corner too.
        if (dt is < 0 or > 20) state.Waits = true;
        if (!(now.Idles || now.Keeps || Comes != null) || now.Asleep || now.Lamp || now.Takes != null || now.Clings > 0 || now.Glides || now.Headless || now.Still > .3f && !now.Bathes) { state.Away = state.Shrinks = 0; state.Since = 99; Far(canvas, now, state); return now; }
        // Whoever works, sits or walks only looks up and nods. The hands stay where they are.
        bool busy = now.Bathes || now.Sits || now.Holds || now.Stance != null || now.Speed > .1f || now.Does != Work.None;
        if (dt is < 0 or > .5f) dt = 0; float far = Far(canvas, now, state); var temper = Tempers.Now(who); bool child = Bodies.Of(who) == Figure.Child, waves = child && !busy && temper is (Temper.Glad or Temper.Warm);
        var there = canvas.Eye - now.Feet; float eye = Atan2(there.X, there.Z), aside = IEEERemainder(eye - Atan2(now.Ahead.X, now.Ahead.Z), Tau); bool host = (Hosts.Contains(who) || Tempers.World is { } w && Tale.Givers.Waits(w, who)) && temper is not (Temper.Cold or Temper.Afraid), before = Abs(aside) < 1.7f || far < 4 || host;
        bool talks = now.Says != null; if (state.Waits && !talks && before && far < (host ? Calls : waves || temper is Temper.Glad ? Hails : Nears) && canvas.Sees(now.Feet + new Vector3(0, 1.2f, 0), 0, 30)) { state.Waits = false; state.Since = 0; }
        if (talks) state.Since = MathF.Max(state.Since, 90); state.Since += dt; float t = state.Since;

        float away = !busy && temper == Temper.Cold && far < Turns ? talks ? .42f : 1 : 0, shrinks = !busy && temper == Temper.Afraid && far < Nears ? talks ? .4f : 1 : 0; state.Away += (away - state.Away) * (1 - Exp(-dt * 2.6f)); state.Shrinks += (shrinks - state.Shrinks) * (1 - Exp(-dt * 5));
        if (state.Away > .01f)
        {
            // Always over the same shoulder, the one that is nearer to where they look already.
            var to = canvas.Eye - now.Feet; float you = Atan2(to.X, to.Z), at = Atan2(now.Ahead.X, now.Ahead.Z), off = IEEERemainder(at - you, Tau), back = you + (off < 0 ? -2.45f : 2.45f), turn = at + IEEERemainder(back - at, Tau) * state.Away; now = now with { Ahead = new(Sin(turn), 0, Cos(turn)) };
        }
        if (state.Shrinks > .01f) { float s = state.Shrinks; now = now with { Bow = now.Bow - .10f * s }; }
        // Whoever looks along the street looks up for it, and turns to you a little.
        bool faces = host && !now.Sits && !now.Bathes; /* A host turns round for a guest, with the broom in the hand. */
        if (t < (faces ? 4.6f : 3.2f) && temper != Temper.Cold) { now = now with { Look = canvas.Eye }; if (!busy || faces) { float turn = Atan2(now.Ahead.X, now.Ahead.Z) + (faces ? aside * Held(t, .9f, 2.5f, 1.2f) : Math.Clamp(aside, -.7f, .7f) * Held(t, .5f, 1.8f, .9f)); now = now with { Ahead = new(Sin(turn), 0, Cos(turn)) }; } }
        var (low, nod) = temper switch { Temper.Glad => (.62f, .25f), Temper.Relieved => (.36f, .20f), Temper.Warm => (.24f, .18f), Temper.Cold or Temper.Afraid => (0, 0), Temper.Wary or Temper.Stern => (0, .16f), Temper.Grieves => (.14f, .22f), _ => (.10f, .22f) };
        if (host) low = MathF.Max(low, .42f); if (waves) low = 0; if (busy) low *= host && !now.Sits ? .8f : .3f; float deep = Held(faces ? MathF.Max(0, t - .8f) : t, .70f, low > .5f ? .75f : .25f, .85f); return now with { Bow = now.Bow + low * deep, Nod = now.Nod + nod * deep };
    }

    private static float Far(Canvas canvas, in People.Moment now, State state) { float far = Comes ?? Vector2.Distance(new(canvas.Eye.X, canvas.Eye.Z), new(now.Feet.X, now.Feet.Z)); if (far > Leaves || Comes is > 8.5f) state.Waits = true; return far; }

    /// <summary>What the hands do meanwhile, over whatever they do already, or null.</summary>
    public static Action<Stance>? Hands(State state, string who)
    {
        float t = state.Since; var temper = Tempers.Now(who); bool child = Bodies.Of(who) == Figure.Child;
        if (child && temper is (Temper.Glad or Temper.Warm))
        {
            float up = Held(t, .40f, 1.9f, .60f); if (up < .01f) return null; float swings = Sin(t * 11) * Up(.25f, .5f, t);
            return s => s.Part(up, q => q.Bend("chest", 0, -.05f, -.05f).Arm(false, new(-.235f + .055f * swings, 1.50f, .10f), new(.40f * swings, 1, .05f), new(0, .05f, 1), .04f, new(-1, -.35f, -.10f)));
        }
        // The hands lie one over the other while the back is down.
        if (temper is Temper.Glad or Temper.Relieved) { float down = Held(t, .60f, 1, .85f); if (down > .01f) return s => s.Part(down, q => q.Arm(true, new(.045f, .775f, .165f), new(-.45f, -.85f, .15f), new(-.1f, 0, -1), .10f).Arm(false, new(-.045f, .760f, .180f), new(.45f, -.85f, .15f), new(.1f, 0, -1), .10f)); }
        if (state.Shrinks > .01f) { float s_ = state.Shrinks; return s => s.Part(s_, q => q.Hips(new(.015f, -.045f, -.075f), -.30f, -.05f).Bend("chest", -.10f, .12f).Bend("neck", .30f, .12f).Leg(false, new(-.085f, .062f, -.20f), new(-.3f, 0, 1), new(-.45f, 0, 1)).Arm(true, new(.060f, 1.130f, .205f), new(-.15f, 1, .10f), new(-.15f, 0, 1), .15f, new(.8f, -1, 0)).Arm(false, new(-.105f, 1.060f, .150f), new(.20f, 1, .05f), new(.15f, 0, 1), .20f, new(-.8f, -1, 0))); }
        return null;
    }
}
