using System.Numerics;
using System.Runtime.InteropServices;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// How a kappa holds itself. Every number can run into the next act. Lengths are in metres, angles in radians, hands count from
/// the feet: out to their own side, up, and ahead. The rules use these poses too, so there is only plain arithmetic in here.
/// </summary>
internal struct KappaPose
{
    /// <summary>The hips: down from standing, ahead, to the right. The back: leaning ahead, the chest a bit more, turned right, tilted right.</summary>
    public float Sink, Shift, Sway, Lean, Bend, Twist, Tilt;
    /// <summary>The head: up and ahead of its place, the nose down, looking right, laid on the right shoulder. Level holds it still while all below it moves.</summary>
    public float Up, Fore, Nod, Look, Cock, Level;
    /// <summary>The beak open, the lids shut, the throat blown up.</summary>
    public float Jaw, Shut, Puff;
    public float RightOut, RightUp, RightAhead, RightHand, LeftOut, LeftUp, LeftAhead, LeftHand;
    /// <summary>Fingers curled into a fist, or spread. Elbows away from the body.</summary>
    public float Curl, Spread, Elbows;
    /// <summary>Its arms are one arm that runs through its shoulders. 1 is all of it on the right side, -1 on the left.</summary>
    public float Slide;
    /// <summary>The feet apart, and the right one ahead. Swimming: 1 lies in the water and kicks.</summary>
    public float Apart, Stagger, Swim;
    /// <summary>Trembling, and how fast it breathes.</summary>
    public float Shake, Breath;

    private static float S(double a) => SinCos(a).Sin;
    private static float Soft(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Up to 1 and back down between three moments.</summary>
    private static float Hill(float a, float b, float c, float d, float x) => Soft(a, b, x) * (1 - Soft(c, d, x));

    public static KappaPose Stand => new() { Lean = .10f, Level = 1, RightOut = .24f, RightUp = .34f, RightAhead = .17f, RightHand = .75f, LeftOut = .24f, LeftUp = .36f, LeftAhead = .15f, LeftHand = .8f, Curl = .30f, Elbows = .6f, Breath = 1, Jaw = .02f };

    public static KappaPose Mix(in KappaPose a, in KappaPose b, float t)
    {
        var c = a; var other = b; var x = MemoryMarshal.Cast<KappaPose, float>(MemoryMarshal.CreateSpan(ref c, 1)); var y = MemoryMarshal.Cast<KappaPose, float>(MemoryMarshal.CreateSpan(ref other, 1));
        for (int i = 0; i < x.Length; i++) x[i] += (y[i] - x[i]) * t; return c;
    }
    private void Hands(float out_, float up, float ahead, float hand) { (RightOut, RightUp, RightAhead, RightHand) = (LeftOut, LeftUp, LeftAhead, LeftHand) = (out_, up, ahead, hand); }

    /// <summary>What an act looks like after some seconds.</summary>
    public static KappaPose Of(string act, float t)
    {
        var p = Stand;
        switch (act)
        {
            // It keeps low, the hands hang ready, and the weight goes from one foot to the other.
            case "stalk": p.Sink = .055f; p.Lean = .30f; p.Fore = .03f; p.Hands(.25f, .40f, .30f, .35f); p.RightUp += .03f * S(t * 2.1); p.LeftUp += .03f * S(t * 2.1 + 2); p.Sway = .025f * S(t * 1.6); p.Spread = .5f; p.Curl = .22f; p.Apart = .03f; p.Elbows = 1; break;
            // It sits on its heels with something small in its lap. One hand holds, the other pulls a straw through, and it looks closely.
            case "sews": { float pull = Hill(.2f, 1.0f, 1.15f, 1.6f, t % 2.4f); p.Sink = .245f; p.Lean = .48f; p.Bend = .12f; p.Nod = .42f; p.Fore = .03f; p.LeftOut = .10f; p.LeftUp = .27f; p.LeftAhead = .27f; p.LeftHand = .5f; p.RightOut = .10f + .13f * pull; p.RightUp = .28f + .12f * pull; p.RightAhead = .28f + .03f * pull; p.RightHand = .4f; p.Curl = .55f; p.Elbows = .9f; p.Apart = .07f; p.Breath = .6f; p.Shut = .12f; break; }
            // Only the eyes and the dish show above the water.
            case "lurk": p.Sink = .30f; p.Lean = .35f; p.Hands(.30f, .22f, .16f, .2f); p.Apart = .06f; p.Up = -.02f; p.Shut = .15f; p.Breath = .4f; break;
            // Sideways a child of a wrestler: one leg up, stamp, hands on the knees.
            case "sumo":
            {
                float k = t % 3.2f, lift = Hill(.35f, .95f, 1.20f, 1.38f, k), stamp = Hill(1.32f, 1.42f, 1.5f, 2.1f, k); p.Sink = .10f - .06f * lift + .10f * stamp; p.Lean = .42f; p.Apart = .11f; p.Sway = -.10f * lift; p.Tilt = -.34f * lift; p.Hands(.235f, .335f, .17f, .9f); p.RightUp += .14f * lift; p.RightOut += .06f * lift; p.Jaw = .05f + .22f * stamp; p.Puff = .8f * lift; p.Elbows = 1.2f; p.Curl = .5f; break;
            }
            // Somebody holds a light up to it: one hand before the eyes, the face turned away, and the other one feels for the way back.
            case "shade": p.Sink = .05f; p.Lean = .06f; p.Shift = -.05f; p.Look = .42f; p.Nod = .16f; p.Shut = .55f; p.RightOut = .055f; p.RightUp = .865f + .012f * S(t * 3.1); p.RightAhead = .37f; p.RightHand = -1.5f; p.LeftOut = .30f; p.LeftUp = .34f; p.LeftAhead = -.06f; p.Spread = .9f; p.Curl = .12f; p.Elbows = 1.1f; p.Jaw = .08f; p.Apart = .05f; p.Stagger = -.06f; break;
            case "ready": p.Sink = .15f; p.Lean = .62f; p.Apart = .10f; p.RightOut = .18f; p.RightUp = .10f; p.RightAhead = .27f; p.RightHand = 1.1f; p.LeftOut = .22f; p.LeftUp = .34f; p.LeftAhead = .16f; p.Curl = .85f; p.Elbows = .9f; break;
            // The long arm: it draws back until the other one hangs far out, and then all of the arm is on one side.
            case "reach":
            {
                float back = Hill(0, .42f, .50f, .56f, t), out_ = Hill(.52f, .64f, .98f, 1.35f, t); p.Sink = .06f + .05f * back; p.Lean = .30f - .20f * back + .30f * out_; p.Twist = .75f * back - .55f * out_; p.Slide = -.85f * back + 1f * out_; p.RightOut = .24f + .16f * back - .20f * out_; p.RightUp = .52f + .10f * back + .02f * out_; p.RightAhead = .18f - .20f * back + .72f * out_; p.RightHand = .2f - .5f * out_; p.LeftOut = .26f + .10f * back - .02f * out_; p.LeftUp = .42f - .05f * back; p.LeftAhead = .18f + .34f * back - .16f * out_; p.Spread = 1; p.Curl = .05f + .5f * Soft(.66f, .80f, t); p.Stagger = -.10f * back + .16f * out_; p.Shift = -.05f * back + .10f * out_; p.Jaw = .10f * back + .30f * out_; p.Elbows = .8f; break;
            }
            // A push with both palms, as wrestlers open a bout.
            case "push": { float back = Hill(0, .38f, .46f, .52f, t), on = Hill(.48f, .58f, .72f, 1.15f, t); p.Sink = .16f * back + .04f * on; p.Lean = .35f + .28f * back + .30f * on; p.Hands(.17f + .04f * back, .50f - .02f * back + .14f * on, .20f - .10f * back + .30f * on, -.5f - .4f * on); p.Shift = -.05f * back + .13f * on; p.Curl = .05f; p.Spread = 1; p.Apart = .07f; p.Stagger = .12f * on; p.Jaw = .06f + .34f * on; p.Puff = back; p.Elbows = 1.1f; break; }
            case "swipe": { float back = Hill(0, .28f, .34f, .42f, t), on = Soft(.34f, .50f, t) * (1 - Soft(.66f, .95f, t)); p.Sink = .06f; p.Lean = .28f + .12f * on; p.Twist = .70f * back - .75f * on; p.RightOut = .26f + .18f * back - .42f * on; p.RightUp = .46f + .22f * back - .06f * on; p.RightAhead = .16f - .08f * back + .24f * on; p.RightHand = -.3f; p.LeftAhead = .20f; p.LeftUp = .42f; p.Spread = .8f; p.Curl = .18f; p.Slide = .35f * on; p.Jaw = .08f + .2f * on; p.Stagger = .08f * on; break; }
            // Like a frog: down, long, and down again.
            case "leap": { float down = Hill(0, .30f, .38f, .46f, t), air = Hill(.40f, .50f, .82f, .92f, t), land = Hill(.86f, .93f, .98f, 1.35f, t); p.Sink = .19f * down - .05f * air + .20f * land; p.Lean = .45f * down + .85f * air + .55f * land; p.Hands(.22f, .20f + .30f * air, .20f + .26f * air, .8f - .9f * air); p.Spread = 1; p.Curl = .1f; p.Swim = .75f * air; p.Apart = .06f; p.Jaw = .3f * air; p.Level = 1 - .5f * air; break; }
            // The bow. It must. It knows. The hands come too late.
            // Its habits. It feels for the rim of the dish with both hands, tips a finger into the water, and listens whether it still stands still.
            case "mind": { float k = t % 5.2f, on = Hill(.2f, .9f, 3.0f, 3.7f, k), dab = Hill(1.3f, 1.5f, 1.55f, 1.8f, k) + Hill(2.1f, 2.3f, 2.35f, 2.6f, k); p.Sink = .03f; p.Hands(.24f - .065f * on, .34f + .475f * on, .16f - .13f * on, .75f - 2.0f * on); p.RightUp += .045f * dab; p.RightOut -= .05f * dab; p.LeftUp -= .02f * on; p.Curl = .3f - .15f * on; p.Elbows = 1.2f; p.Shut = .45f * on; p.Look = .22f * Hill(3.6f, 4.0f, 4.6f, 5.1f, k); p.Lean = .10f - .06f * on; break; }
            // One hand under the edge of the shell, where it always itches.
            case "scratch": { float k = t % 4.6f, on = Hill(.1f, .6f, 2.9f, 3.5f, k), rub = on * S(k * 15); p.Sink = .05f + .02f * on; p.Tilt = .16f * on; p.Twist = .30f * on; p.Slide = -.22f * on; p.LeftOut = .24f - .055f * on; p.LeftUp = .36f + .06f * on + .025f * rub; p.LeftAhead = .15f + .015f * on; p.LeftHand = .8f - .5f * on; p.Curl = .3f + .25f * on; p.Shut = .55f * on; p.Jaw = .05f * on + .03f * rub * on; p.Sway = -.03f * on; p.Elbows = 1.3f; break; }
            // It has learned: it only nods, and keeps an eye on you.
            case "nod": { float down = Hill(.35f, .9f, 1.1f, 1.8f, t); p.Level = 1 - .9f * down; p.Nod = .34f * down; p.Lean = .10f + .32f * down; p.Hands(.17f, .33f, .10f, 1.25f); p.Apart = -.02f; p.Elbows = .5f; break; }
            // It drinks with the top of its head: down on all fours, until the dish goes under.
            case "dip": { float down = Hill(0, .45f, 1.15f, 1.6f, t); p.Sink = .20f * down; p.Lean = .3f + .9f * down; p.Nod = 1.15f * down; p.Level = 1 - down; p.Up = -.05f * down; p.Hands(.24f, .10f, .34f, .3f); p.Apart = .06f; p.Elbows = 1.2f; p.Shut = .9f * down; break; }
            case "bow":
            {
                float sees = Hill(0, .25f, .60f, .85f, t), down = Hill(.75f, 1.75f, 3.1f, 4.2f, t), knows = Hill(1.45f, 1.65f, 3.0f, 3.6f, t); p.Level = 1 - .95f * down; p.Shut = .30f * sees + .85f * Hill(.9f, 1.4f, 1.5f, 1.62f, t); p.Up = .02f * sees; p.Nod = -.10f * sees + 1.02f * down; p.Lean = .10f + .95f * down; p.Sink = .02f + .03f * down; p.Fore = .03f * down; p.Shift = -.07f * down;
                p.Hands(.17f, .33f, .10f, 1.25f); p.RightUp += .04f * knows; p.LeftUp += .06f * knows; p.RightAhead += .33f * knows; p.LeftAhead += .31f * knows; p.RightOut -= .09f * knows; p.LeftOut -= .09f * knows; p.RightHand -= 1.75f * knows; p.LeftHand -= 1.75f * knows; p.Shut -= .7f * knows; p.Curl = .10f + .25f * knows; p.Elbows = .5f; p.Jaw = .20f * knows; p.Shake = .6f * knows; p.Apart = -.02f; break;
            }
            // Without its water: it can hardly hold its own head.
            case "dry": p.Sink = .17f; p.Lean = .70f + .04f * S(t * 1.1); p.Nod = .35f + .06f * S(t * 1.1 + 1); p.Level = .3f; p.Hands(.21f, .045f, .30f, .75f); p.LeftUp = .06f; p.LeftAhead = .24f; p.Shut = .45f; p.Jaw = .13f + .05f * S(t * 5); p.Breath = 2.4f; p.Shake = .5f; p.Curl = .2f; p.Apart = .05f; p.Elbows = 1; break;
            case "plead": p.Sink = .20f; p.Lean = .38f; p.Nod = -.34f; p.Hands(.045f, .43f, .30f, -.55f); p.LeftOut = .03f; p.Curl = .12f; p.Shut = .10f; p.Shake = .35f; p.Breath = 1.8f; p.Elbows = .7f; p.Up = -.03f; p.Jaw = .05f + .05f * Math.Max(0, S(t * 7)) * Soft(.1f, .5f, S(t * 1.3)); break;
            // Struck: the hands go to the dish before anything else.
            case "hurt": { float on = Hill(0, .07f, .25f, .7f, t); p.Sink = .05f * on; p.Lean = .10f - .30f * on; p.Twist = .30f * on; p.Hands(.15f, .34f + .53f * on, .15f - .02f * on, .75f - 2.1f * on); p.Jaw = .35f * on; p.Shut = .8f * on; p.Nod = -.12f * on; p.Elbows = 1.2f; p.Shake = on; break; }
            // The shell to the front, and nothing else to cut.
            case "shell": p.Sink = .22f; p.Lean = 1.00f; p.Bend = .25f; p.Up = -.075f; p.Fore = -.03f; p.Hands(.13f, .13f, .20f, 1.0f); p.Curl = .8f; p.Shut = .6f; p.Apart = -.02f; p.Shake = .15f; break;
            case "swim": p.Swim = 1; p.Lean = 1.22f; p.Sink = .12f; p.Nod = -.55f; p.Level = .5f; { float k = (t * .9f) % 1, pull = Hill(.05f, .35f, .45f, .95f, k); p.Hands(.10f + .30f * pull, .40f, .46f - .52f * pull, .1f + .7f * pull); } p.Spread = 1; p.Curl = 0; break;
            // What it likes best in the world.
            case "eat": { float bite = Hill(0, .12f, .16f, .30f, t % .62f); p.Sink = .20f; p.Lean = .20f; p.Hands(.045f, .545f, .235f, -.9f); p.LeftUp = .50f; p.Curl = .85f; p.Jaw = .04f + .22f * bite; p.Shut = .35f + .2f * bite; p.Puff = .4f; p.Elbows = .9f; p.Apart = .05f; break; }
            case "peek": p.Cock = .05f * S(t * .9); p.Look = .25f * S(t * .5); p.Sink = .09f; p.Fore = .05f; p.Lean = .24f; p.Hands(.16f, .40f, .22f, .5f); p.Curl = .4f; break;
            case "dead": p.Sink = .30f; p.Lean = 1.45f; p.Nod = .30f; p.Level = 0; p.Tilt = .25f; p.Hands(.30f, .03f, .38f, .2f); p.LeftAhead = .05f; p.Shut = 1; p.Jaw = .16f; p.Breath = 0; p.Curl = .35f; p.Up = -.05f; break;
        }
        return p;
    }
    /// <summary>How quickly a body goes over into an act, as a share in each tick.</summary>
    public static float Pace(string act) => act switch { "reach" or "push" or "swipe" or "hurt" or "leap" => .42f, "bow" => .30f, "shell" => .22f, "sumo" => .25f, "dead" or "dry" => .09f, _ => .13f };
}
