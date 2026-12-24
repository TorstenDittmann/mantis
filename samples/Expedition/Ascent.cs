using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Climbing the wall. The body follows the player's stick, and the hands and feet follow the body: one at a time lets go and
/// takes the best ledge near where it should be. Nothing here is a clip, so she can climb any line up, down or across.
/// Places are in the scan's coordinates, with Y counted from the ground at the foot of the wall for the body alone.
/// </summary>
internal sealed class Ascent
{
    /// <summary>One hand or foot: where it holds on, and the way to the next hold. T is 1 while it holds.</summary>
    public record struct Limb(Vector3 At, Vector3 From, Vector3 To, float T, float Ledge);

    public const float Sides = 1.7f;
    private const float Up = .60f, Across = .46f, Reach = .39f;
    // Left hand, right hand, left foot, right foot. She faces the wall, so her left is at -X.
    private static readonly Vector2[] Wish = [new(-.23f, 1.72f), new(.23f, 1.72f), new(-.16f, .36f), new(.16f, .36f)];

    public readonly Limb[] Limbs = new Limb[4];
    private readonly float _ground;
    private Vector2 _speed;
    private int _last, _since;

    /// <summary>The soles' height above the ground at the foot of the wall, and how far across.</summary>
    public Vector2 Place { get; private set; }
    /// <summary>How far out the soles are, and how far she leans back from the wall.</summary>
    public float Out { get; private set; }
    public float Lean { get; private set; }
    public float Speed => _speed.Length();
    /// <summary>The limb that took a new hold in this tick, or -1.</summary>
    public int Took { get; private set; } = -1;
    public int Moves { get; private set; }

    /// <param name="ground">Height of the ground in the scan's coordinates.</param>
    /// <param name="limbs">Where her hands and soles are before she takes hold.</param>
    public Ascent(Vector2 place, float ground, float out_, ReadOnlySpan<Vector3> limbs)
    {
        _ground = ground;
        Place = place;
        Out = out_;
        for (int i = 0; i < 4; i++)
        {
            Limbs[i] = new(limbs[i], limbs[i], limbs[i], 1, 0);
            if (i > 1) continue;
            // One hand goes up to the rock, and the other follows. Her boots stay on the ground until they carry less.
            var hold = Take(i, Desired(i, default), null, out float ledge);
            Limbs[i] = Limbs[i] with { To = hold, T = i * -.55f, Ledge = ledge };
        }
    }

    private Vector2 Desired(int limb, Vector2 lead) => new Vector2(Place.X, Place.Y + _ground) + Wish[limb] + lead;

    private Vector3 Take(int limb, Vector2 wish, Vector3? but, out float ledge)
    {
        float depth = Out + Tan(Lean) * (wish.Y - _ground - Place.Y) - Climber.Reach - .04f, length = Length(limb) * .90f;
        // Judge the reach from where she will be when the hold bears her weight.
        var joint = Joint(limb, (wish - Desired(limb, default)) * .6f);
        // Hands and feet do not cross, and a foot stays out of the ground.
        float middle = Place.X, side = limb is 0 or 2 ? -1 : 1;
        for (int i = 0; ; i++)
        {
            var hold = Wall.Hold(wish, (limb < 2 ? .24f : .20f) + .03f * i, depth, joint, length, limb < 2 ? .13f : .26f, limb < 2, but, out ledge);
            if (side < 0 ? hold.X > middle - .04f : hold.X < middle + .04f) hold = new(middle + side * .06f, hold.Y, Wall.Face(middle + side * .06f, hold.Y));
            if (hold.Y < _ground + .06f) hold = new(hold.X, _ground + .06f, Wall.Face(hold.X, _ground + .06f));
            if (i == 10 || Vector3.Distance(hold, joint) < length) return hold;
            // Too far. Look closer to the shoulder or the hip.
            wish = Vector2.Lerp(wish, new(joint.X + side * .08f, joint.Y + (limb < 2 ? .05f : -.12f)), .16f);
        }
    }

    private static float Length(int limb) => limb < 2 ? .66f : .98f;

    /// <summary>The shoulder or hip of a limb, if she were a little further.</summary>
    private Vector3 Joint(int limb, Vector2 further)
    {
        float side = limb is 0 or 2 ? -1 : 1, high = limb < 2 ? 1.48f : .94f;
        return new(Place.X + further.X + side * (limb < 2 ? .17f : .10f), Place.Y + further.Y + _ground + high * Cos(Lean), Out + high * Sin(Lean) + (limb < 2 ? -.02f : .02f));
    }

    private float Stretch(int limb, Vector2 further) => Vector3.Distance(Joint(limb, further), Limbs[limb].At) / Length(limb);

    public void Step(Vector2 stick, float highest, float dt)
    {
        Took = -1;
        // She waits for a limb that lags behind instead of tearing it off its hold.
        var toward = stick.LengthSquared() > .01f ? Vector2.Normalize(stick) * .05f : default;
        float strain = 0;
        for (int i = 0; i < 4; i++) strain = Max(strain, Stretch(i, toward));
        float free = 1 - Ease(.97f, 1.10f, strain);
        var goal = new Vector2(stick.X * Across, stick.Y * Up) * free;
        // She reaches first and then pushes up with her legs, so the body waits for every new hold.
        float moving = Moving();
        goal *= moving > 0 ? .42f + .9f * Ease(.5f, 1, moving) : 1.35f;
        _speed += (goal - _speed) * (1 - Exp(-dt / .13f));
        var place = Place + _speed * dt;
        Place = new(Math.Clamp(place.X, -Sides, Sides), Math.Clamp(place.Y, 0, highest));

        // Below an overhang she leans back, and on a slab she lies against it. Her hips and head keep clear of the rock.
        float y = Place.Y + _ground, low = Wall.Body(Place.X, y + .40f), middle = Wall.Body(Place.X, y + .95f), high = Wall.Body(Place.X, y + 1.50f);
        float lean = Math.Clamp(Atan((high - low) / 1.1f) * .9f, -.42f, .46f), tan = Tan(lean);
        float near = Max(low + Climber.Reach + .03f, Max(middle + .25f - .95f * tan, high + .27f - 1.5f * tan));
        // The first pull towards the rock is slower, while her boots are still on the ground.
        float pull = 1 - Exp(-dt / (Moves < 3 ? .7f : .3f));
        Lean += (lean - Lean) * pull;
        Out += (near - Out) * pull;

        _since++;
        for (int i = 0; i < 4; i++)
        {
            ref var l = ref Limbs[i];
            if (l.T >= 1) continue;
            // Long reaches take longer. The hand leaves quickly and settles onto the hold.
            l.T = Min(1, l.T + dt / (Reach * (.72f + .75f * Vector3.Distance(l.From, l.To))));
            float s = 1 - Pow(1 - Max(l.T, 0), 1.7f), lift = Sin(PI * s);
            s = s * s * (3 - 2 * s);
            l.At = Vector3.Lerp(l.From, l.To, s) + new Vector3(0, .03f * lift, (i < 2 ? .075f : .09f) * lift);
            // Around whatever stands out on the way.
            l.At = l.At with { Z = Max(l.At.Z, Wall.Face(l.At.X, l.At.Y) + (i < 2 ? .05f : .07f) * lift) };
            if (l.T >= 1)
            {
                l.At = l.To;
                Took = i;
                Moves++;
            }
        }
        if (Moving() > 0 && (Moving() < .74f || Holding < 3)) return;
        // The limb that is farthest behind goes next. Not the same one twice while others wait.
        int next = -1;
        float worst = stick.LengthSquared() > .01f ? .14f : .30f;
        var ahead = stick * new Vector2(.18f, .32f) + _speed * .15f;
        for (int i = 0; i < 4; i++)
        {
            if (Limbs[i].T < 1) continue;
            float behind = Vector2.Distance(new(Limbs[i].At.X, Limbs[i].At.Y), Desired(i, ahead * .5f)) - (i == _last ? .16f : 0) + 1.6f * Max(0, Stretch(i, ahead * .3f) - .80f);
            if (behind <= worst) continue;
            (next, worst) = (i, behind);
        }
        if (next < 0) return;
        var to = Take(next, Desired(next, ahead), _speed.Length() > .03f || strain > 1 ? Limbs[next].At : null, out float ledge);
        if (Vector3.Distance(to, Limbs[next].At) < .05f && _since < 40) return;
        Limbs[next] = Limbs[next] with { From = Limbs[next].At, To = to, T = 0, Ledge = ledge };
        (_last, _since) = (next, 0);
    }

    /// <summary>How far the limb that let go last has come, or 0 while all four hold on.</summary>
    private float Moving()
    {
        float t = 0;
        foreach (var l in Limbs) if (l.T < 1) t = Min(t == 0 ? 1 : t, Max(l.T, .001f));
        return t;
    }

    public int Holding => Limbs.Count(l => l.T >= 1);

    private static float Ease(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
