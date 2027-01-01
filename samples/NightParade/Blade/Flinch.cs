using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;

namespace MantisProject.Blade;

/// <summary>
/// What a human body does when it is cut, on top of how far it gives way (<see cref="Give"/>). The head goes with the steel first. Then one foot steps back and catches the weight, and after a heavy cut the free hand goes to where it hurts and stays there for a while.
/// Only the picture knows it. The same for everybody who is drawn by <see cref="People"/>.
/// </summary>
/// <param name="Head">How far the head is thrown, from 0 to 1.</param>
/// <param name="Hand">How far the hand is at the wound.</param>
/// <param name="Step">How far the foot has gone back.</param>
/// <param name="Way">Where the blow went, level, in the numbers of a body: X is its left.</param>
/// <param name="Wound">Where it landed, in the same numbers.</param>
internal readonly record struct Flinch(float Head, float Hand, float Step, Vector3 Way, Vector3 Wound)
{
    private const float Lasts = 84;
    public bool Any => Head > .002f || Hand > .002f || Step > .002f;
    /// <summary>How much of it is in the face.</summary>
    public float Pain => MathF.Max(MathF.Min(1, Head * 1.4f), Hand * .85f);

    public static Flinch Of(Canvas canvas, ProjectGame game, Foe foe, float tall = 1)
    {
        var blows = game.Hunter.Blows; for (int i = blows.Count - 1; i >= 0; i--)
        {
            var b = blows[i]; if (b.Who != foe || b.Hard && !b.Heavy) continue; float age = game.Tick - b.Tick + canvas.Turns; if (age is < 0 or >= Lasts) return default; static float Ease(float x) => Easing.Smooth(Math.Clamp(x, 0, 1));
            float much = b.Heavy ? 1 : .5f; var ahead = Vector3.Normalize(foe.Ahead with { Y = 0 } + new Vector3(0, 0, 1e-5f)); var left = -Exact.Right(ahead); var away = (b.At - game.Hunter.Eyes) with { Y = 0 };
            var way = b.Way with { Y = 0 } + (away.LengthSquared() > 1e-4f ? Vector3.Normalize(away) : -ahead) * .75f; way = way.LengthSquared() > 1e-4f ? Vector3.Normalize(way) : -ahead;
            // The place on the body, as it was when the steel was there. A cut in the leg or the head does not pull the hand there, it stays at the ribs.
            float side = Math.Clamp(b.On.X / tall, -.13f, .13f), up = Math.Clamp((b.At.Y - foe.Feet.Y) / tall, .86f, 1.16f);
            return new(much * Ease((age + 1) / 3) * MathF.Exp(-MathF.Max(0, age - 7) / 8), b.Heavy ? Ease((age - 7) / 9) * (1 - Ease((age - 56) / 26)) : 0, much * Ease((age - 2) / 9) * (1 - Ease((age - 44) / 18)),
                new(Vector3.Dot(way, left), 0, Vector3.Dot(way, ahead)), new(-side, up, .125f));
        }
        return default;
    }

    /// <summary>Does it with a body that stands. Call it last, for the hand leaves whatever it holds.</summary>
    /// <param name="hand">Whether the left hand may go to the wound.</param>
    public Stance Does(Stance s, bool hand = true)
    {
        if (!Any) return s; var way = Way; float head = Head, step = Step, free = hand ? Hand : 0; var at = Wound;
        if (step > 0)
        {
            // The foot that is farther in that direction goes, or the blow would cross the legs.
            bool left = way.X > 0; string foot = left ? "foot.L" : "foot.R"; var one = s.At("foot.L"); var two = s.At("foot.R"); s = s.Hips(way * (.07f * step) + new Vector3(0, -.045f * step, 0));
            var to = (left ? one : two) + way * (.24f * step) + new Vector3(0, .07f * MathF.Sin(MathF.PI * MathF.Min(1, step)), 0) * (head > .05f ? 1 : 0); float out_ = left ? .30f : -.30f;
            s = s.Leg(left, to, Vector3.Normalize(new(out_, 0, 1)), Vector3.Normalize(new(out_ * 1.4f, 0, 1))).Leg(!left, left ? two : one, Vector3.Normalize(new(-out_ * .6f, 0, 1)), Vector3.Normalize(new(-out_ * .8f, 0, 1)));
        }
        // Back or forward, and over to the side, with the shoulders a little behind the head. Later the back bends over the wound.
        s = s.Bend("chest", way.X * .16f * head, way.Z * .16f * head + .25f * Hand, -way.X * .12f * head).Bend("neck", way.X * .42f * head, way.Z * .50f * head + .24f * Hand, -way.X * .40f * head - .13f * Hand);
        if (free > 0) s = s.Arm(true, Vector3.Lerp(s.At("hand.L"), at + new Vector3(.045f, -.02f, .125f), free), new(-.95f, .12f, .10f), new(0, .05f, -1), .30f, new(.75f, -.8f, .15f));
        return s;
    }
}
