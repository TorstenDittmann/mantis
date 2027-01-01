using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;

namespace MantisProject.Blade;

internal static partial class AskersShape
{
    // How far somebody has gone over from walking to fighting, and where the feet are in their small steps. Only for the picture.
    private sealed class Seen { public float Holds, Leans, Step, At = -1, Said; public Vector3 Feet; public string Says = ""; }
    private static readonly Seen[] Known = [new(), new(), new()]; private static readonly string[] Names = ["sakon", "yahei", "rintaro"];
    /// <summary>The roots and the cloth, for the works that run beside the game. The three themselves come by as soon as somebody sees their lantern: see <see cref="People"/>.</summary>
    public static IEnumerable<Action> Ahead() => ((House[])[Root, .. Meal]).Select(h => (Action)(() => { while (h.Ahead()) { } }));
    /// <summary>In the numbers of a body X is its left.</summary>
    private static Vector3 Own(Vector3 v) => new(-v.X, v.Y, v.Z);

    /// <summary>One of the three, with what he holds.</summary>
    private static void Man(Canvas canvas, ProjectGame w, Askers t, Asker man)
    {
        var p = ManPose.Between(man.Was, man.Pose, canvas.Blend); int role = man.Role; var seen = Known[role]; float dt = canvas.Time - seen.At; if (dt is < 0 or > .5f) { seen.Holds = -1; seen.Feet = p.Feet; dt = 0; } seen.At = canvas.Time;
        bool fights = t.Mood is Asks.Ready or Asks.Fights && !man.Out, sits = man.Mood == Bears_.Kneels, falls = man.Lies; if (seen.Holds < 0) seen.Holds = fights || falls ? 1 : 0; seen.Holds = Math.Clamp(seen.Holds + (fights || falls ? dt : -dt) / .42f, 0, 1); float k = falls ? 1 : Easing.Smooth(seen.Holds);
        // As long as he asks, the tall one leans on his sheathed sword like on a stick.
        bool leans = role == 0 && !man.Armed && !man.Out && t.Mood is Asks.Waits or Asks.Asks or Asks.Lets && role == 0; seen.Leans = seen.At < 0 || dt == 0 && seen.Holds is 0 or 1 && leans ? leans ? 1 : 0 : Math.Clamp(seen.Leans + (leans ? dt : -dt) / .5f, 0, 1); float rests = Easing.Smooth(seen.Leans) * (1 - k); Vector3 cap = new(-.36f, .84f - .08f * p.Bow, .13f + .10f * p.Bow), stands = new(-.52f, .02f, .22f);
        // Forward and to the side with the same small steps, and the feet never cross.
        var went = p.Feet - seen.Feet; seen.Feet = p.Feet; float ahead = Vector3.Dot(went, p.Ahead), aside = Vector3.Dot(went, Exact.Right(p.Ahead)), gone = MathF.Sqrt(ahead * ahead + aside * aside); seen.Step = (seen.Step + gone / .52f) % 1; float goes = dt > 0 ? Math.Clamp(gone / dt / 1.2f, 0, 1) : 0; var way = gone > 1e-5f ? new Vector3(-aside, 0, ahead) / gone : Vector3.UnitZ;
        Vector3 Foot(bool left) { float at = (seen.Step + (left ? .5f : 0)) % 1, swing = at < .5f ? 1 - 4 * at : 4 * at - 3, lift = at < .5f ? 0 : MathF.Sin((at - .5f) * MathF.Tau); return (left ? new Vector3(.12f, .06f, -.20f) : new Vector3(-.10f, .06f, .21f)) + goes * (way * (.13f * swing) + new Vector3(0, .05f * lift, 0)); }
        string name = People.Has(Names[role]) ? Names[role] : "kyuzo", id = name + "/ask"; bool beaten = t.Mood == Asks.Beaten && role == 0 && t.Ticks < 335; float looks = beaten ? Easing.Smooth(Math.Clamp((t.Ticks - 30) / 40f, 0, 1)) * (1 - Easing.Smooth(Math.Clamp((t.Ticks - 300) / 30f, 0, 1))) : 0; bool lamp = role == 1 && t.Lit && !t.Set;
        var steel = p.Steel with { Hilt = Own(p.Steel.Hilt), Point = Vector3.Normalize(Own(p.Steel.Point)) }; float shakes = role == 2 && t.Mood == Asks.Fights ? .006f * MathF.Sin(canvas.Time * 41) : 0;
        float dazzled = man.Out ? 0 : Easing.Smooth(Raised.Shown(canvas, w, man)); var flinch = man.Out ? default : Flinch.Of(canvas, w, man, p.Tall);
        void Stands(Stance s)
        {
            if (falls) { Down(s, p.Low, p.Fall); return; }
            if (k > 0) s = s.Hips(new Vector3(0, -.055f - .30f * MathF.Max(0, p.Low - .1f), 0) * k, (-.30f + p.Twist * -.35f) * k); if (p.Bow != 0 || p.Twist != 0 || k > 0) s = s.Bend("spine", (.10f - p.Twist * .35f) * k, MathF.Min(p.Bow, .7f) * .45f + MathF.Max(0, p.Bow - .7f) * .55f).Bend("chest", (.14f - p.Twist * .45f) * k, p.Bow * .5f);
            if (k > 0) foreach (bool left in (bool[])[true, false]) s = s.Leg(left, Vector3.Lerp(s.At(left ? "foot.L" : "foot.R"), Foot(left), k), Vector3.Normalize(new(left ? .28f : -.12f, 0, 1)), Vector3.Normalize(new(left ? .45f : -.10f, 0, 1)));
            if (rests > 0)
            {
                // The weight on the stick, the hip out to the other side, one hand on the end of the grip and the other at the belt.
                s = s.Hips(new Vector3(.075f, -.022f, 0) * rests, 0, 0, .10f * rests).Bend("spine", 0, .05f * rests, -.13f * rests).Bend("chest", 0, .05f * rests, -.10f * rests).Bend("neck", 0, 0, .10f * rests).Leg(true, Vector3.Lerp(s.At("foot.L"), new(.19f, .06f, .10f), rests), new(.3f, 0, 1), new(.4f, 0, 1));
                s = s.Arm(false, Vector3.Lerp(s.At("hand.R"), cap + new Vector3(.015f, .05f, -.075f), rests), new(-.15f, -.25f, .95f), new(0, -1, -.2f), .55f * rests, new(-.9f, -.3f, -.5f)).Arm(true, Vector3.Lerp(s.At("hand.L"), new(.19f, .95f, .06f), rests), new(-.55f, -.25f, .80f), new(-.8f, 0, -.6f), .5f * rests, new(1, .05f, -.35f));
            }
            if (man.Armed)
            {
                var on = Vector3.Lerp(s.At("hand.R"), steel.Hilt, k); s = s.Hold(false, on, steel.Point, new(.55f, -.45f, .5f), 1, new(-.55f, -1, -.25f));
                if (role == 0 && man.Mood != Bears_.Reels) s = s.Hold(true, Vector3.Lerp(s.At("hand.L"), steel.Hilt - steel.Point * .135f, k), steel.Point, new(-.55f, -.45f, .5f), 1, new(.55f, -1, -.20f)); else if (role == 0) s = s.Arm(true, new(.36f, .98f, .16f), new(.5f, .1f, .8f), new(-.3f, -.9f, .2f), .2f);
            }
            if (lamp) s = s.Hold(true, new(.26f, .99f + .30f * p.Hands - .4f * p.Low, .284f), new(0, .12f, 1), Vector3.Normalize(Vector3.Lerp(new(-.25f, -.95f, .10f), new(-.80f, -.40f, .10f), p.Hands)), 1, new(.6f, -1, -.35f));
            if (role == 2 && p.Hands > .02f) { float h = Easing.Smooth(p.Hands); var shake = new Vector3(shakes, shakes * .7f, 0); s = s.Hold(false, Vector3.Lerp(s.At("hand.R"), Likeness.Sash + Out * .20f + shake, h), Out, new(.75f, -.55f, .1f), h, new(-.8f, -.7f, .1f)).Hold(true, Vector3.Lerp(s.At("hand.L"), Likeness.Sash + Out * .03f + shake, h), Out, new(-.55f, -.70f, .25f), h, new(.7f, -.5f, -.5f)); }
            // He looks at his hand. It is all there.
            if (looks > 0) s = s.Arm(false, Vector3.Lerp(s.At("hand.R"), new(-.085f, 1.055f, .255f), looks), new(.30f, .35f, .88f), new(.15f, .80f, -.55f), .25f + .10f * MathF.Sin(canvas.Time * 2.2f), new(-.6f, -1, -.1f));
            // A raised lantern: the free hand goes up before the eyes, and the head away from it.
            if (dazzled > 0) { var wrist = Vector3.Lerp(s.At("hand.L"), new(.07f, 1.35f, .29f), dazzled); s = s.Bend("neck", .34f * dazzled, .16f * dazzled, -.10f * dazzled); if (!lamp) s = s.Arm(true, wrist, new(-.85f, .50f, -.05f), new(0, .15f, 1), .18f, new(.9f, -.7f, .15f)); }
            s = flinch.Does(s, !lamp);
        }
        if (w.VoiceTicks > 0 && Askers.By(w.Voice) == role) { if (seen.Says != w.Voice) (seen.Says, seen.Said) = (w.Voice, canvas.Time); } else seen.Says = "";
        Vector3 sees = looks > .3f ? p.World(new(.08f, 1.06f, .27f)) : t.Mood is Asks.Mourns && role > 0 ? t.Men[0].Feet : t.Mood == Asks.Shares && t.Ticks > 90 ? t.Cloth : canvas.Eye;
        bool stance = flinch.Any || dazzled > 0 || k > 0 || rests > 0 || lamp || looks > 0 || role == 2 && p.Hands > .02f; People.Draw(canvas, new(id, p.Feet, p.Ahead, falls ? null : sees, Sits: sits, Bow: stance ? 0 : p.Bow, Says: seen.Says == "" ? null : seen.Says, Since: canvas.Time - seen.Said, Holds: stance, Asleep: falls && p.Fall > .7f, Stance: stance && !sits ? Stands : null, Treads: 1 - k, Pain: MathF.Max(flinch.Pain, .5f * dazzled)));
        // What hangs in the belt: a scabbard, and the grip in it as long as it is there.
        var waist = People.Waist(id); if (rests > .5f) { var top = p.World(Own(cap)); var foot = p.World(Own(stands)); var down = Vector3.Normalize(foot - top); Steel(canvas, Grip(top + down * .14f * p.Tall, down, p.Ahead), "ask-belt0", false, true, 1, true); }
        else if (!sits && !falls && Vector3.Distance(canvas.Eye, p.Feet) < 40) { var place = Grip(Likeness.Sash + Out * .19f, -Out, new(0, 1, .3f)) * waist; bool inside = !man.Armed && !(role == 0 && t.Thrown.Age > -9000); Steel(canvas, place, "ask-belt" + role, false, true, role == 1 ? .64f : 1, inside); }
        if (man.Armed) Steel(canvas, Grip(p.World(p.Steel.Hilt), Way(p, p.Steel.Point), Way(p, p.Steel.Edge)), "ask-blade" + role, large: role == 1 ? .64f : 1);
    }
    /// <summary>Where the grip of a sword in the belt points: forward, up a little, and in front of the body.</summary>
    private static readonly Vector3 Out = Vector3.Normalize(new Vector3(-.30f, .22f, .93f));
    /// <summary>First the knees, and then he lies on his back.</summary>
    private static void Down(Stance s, float low, float fall)
    {
        float kneels = Math.Clamp(low / .8f, 0, 1) * (1 - fall); Vector3 L(Vector3 stands, Vector3 knees, Vector3 lies) => Vector3.Lerp(Vector3.Lerp(stands, knees, kneels), lies, fall);
        s.Hips(new(0, -.42f * kneels - .70f * fall, -.05f * kneels), 0, .16f * kneels - MathF.PI / 2 * fall).Bend("chest", 0, .30f * kneels - .06f * fall).Bend("neck", .3f * fall, .4f * kneels - .10f * fall)
            .Leg(true, L(new(.11f, .06f, -.1f), new(.12f, .07f, -.40f), new(.15f, .08f, .72f)), L(Vector3.UnitZ, new(.2f, -.6f, 1), Vector3.UnitY), L(Vector3.UnitZ, new(0, -.9f, .3f), new(.4f, .9f, .1f)), L(-Vector3.UnitY, new(0, -.3f, -.9f), Vector3.UnitZ)).Leg(false, L(new(-.10f, .06f, .1f), new(-.12f, .07f, -.38f), new(-.10f, .08f, .64f)), L(Vector3.UnitZ, new(-.2f, -.6f, 1), new(-.3f, 1, 0)), L(Vector3.UnitZ, new(0, -.9f, .3f), new(-.4f, .9f, .1f)), L(-Vector3.UnitY, new(0, -.3f, -.9f), Vector3.UnitZ))
            .Arm(true, L(new(.26f, .72f, .06f), new(.10f, .72f, .16f), new(.42f, .05f, -.30f)), L(-Vector3.UnitY, new(-.8f, .2f, .4f), new(.8f, 0, -.5f)), L(-Vector3.UnitX, new(0, 0, -1), Vector3.UnitY), .35f).Arm(false, L(new(-.26f, .72f, .06f), new(-.10f, .66f, .18f), new(-.34f, .05f, .02f)), L(-Vector3.UnitY, new(.8f, .2f, .4f), new(-.5f, 0, .8f)), L(Vector3.UnitX, new(0, 0, -1), Vector3.UnitY), .4f);
    }
    private static Vector3 Way(in ManPose p, Vector3 own) => Exact.Right(p.Ahead) * own.X + new Vector3(0, own.Y, 0) + p.Ahead * own.Z;
}
