using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.DogBody;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>How a dog holds itself. Every number runs smoothly from one act to the next. Angles are in radians, up and right are positive.</summary>
internal struct DogPose
{
    /// <summary>Height of the heart against standing, how far the body leans ahead, and how the chest and the halves of the back slope.</summary>
    public float Heart, Lean, Rise, Loin, Rump;
    /// <summary>The way of the neck and of the nose, up from level. Look turns both to the side, Tilt lays the head on one shoulder.</summary>
    public float Neck, Nose, Look, Tilt, Jaw;
    /// <summary>Ears laid back from 0 to 1 and pricked below 0. Lids shut from 0 to 1. Tail: 1 curled over the back, 0 hanging, -1 between the legs.</summary>
    public float Ears, Shut, Tail, Wag;
    /// <summary>Where the paws rest against standing: ahead, lying flat, and apart. Lift holds up the right forepaw, Rake scratches with both, Digs throws earth back with one after the other, Grip lays them against a trunk that stands <see cref="Trunk"/> ahead.</summary>
    public float Fore, ForeFlat, Hind, HindFlat, Apart, Lift, Grip, Rake, Hang, Digs;
    /// <summary>How far a trunk is from the middle of a dog that stands up against it.</summary>
    public const float Trunk = .40f;
    /// <summary>Curled up to the right, rolled to its side, panting, trembling, bristling, shaking water off, and bent to the right.</summary>
    public float Curl, Roll, Pant, Shake, Bristle, Spin, Bend;

    // Half as high as against a tree, with its face before yours when you sit.
    private static void Up(ref DogPose p, float more) { p.Grip = 1; p.Heart = .20f + more; p.Lean = -.05f; p.Rise = .66f; p.Loin = .70f; p.Rump = .66f; }
    public static DogPose Stand => new() { Neck = .90f, Nose = -.06f, Tail = 1, Wag = .05f };

    private static Span<float> Numbers(ref DogPose p) => MemoryMarshal.Cast<DogPose, float>(MemoryMarshal.CreateSpan(ref p, 1));
    /// <summary>Pull a pose toward another one like a spring that does not swing: slow to start, quick between, soft at the end.</summary>
    public static void Follow(ref DogPose now, ref DogPose speed, DogPose want, float stiff)
    {
        var x = Numbers(ref now); var v = Numbers(ref speed); var to = Numbers(ref want); const float dt = 1 / 60f;
        for (int i = 0; i < x.Length; i++) { v[i] = (v[i] + stiff * stiff * dt * (to[i] - x[i])) / (1 + 2 * stiff * dt + stiff * stiff * dt * dt); x[i] += v[i] * dt; }
    }

    /// <summary>What an act looks like after a time in seconds. <paramref name="own"/> differs from dog to dog.</summary>
    public static DogPose Of(string? act, float t, float own)
    {
        var p = Stand; float beat = t * (1 + own * .1f) + own * 3;
        switch (act)
        {
            case "sit": p.Heart = -.030f; p.Rise = .46f; p.Loin = .95f; p.Rump = 1.15f; p.Hind = .32f; p.HindFlat = 1; p.Fore = -.01f; p.Neck = 1.12f; p.Tail = .8f; p.Wag = .12f; break;
            // It has run all night to somebody. It stands on shaking legs for a breath, sits down, looks up and pants with the tongue out; now and then it shuts its mouth and swallows, as if it had something to say.
            case "arrives":
            {
                float down = Smooth(.35f, 1.0f, t), late = Max(0, t - 3.2f) % 5.2f, shut = Smooth(0, .18f, late) * (1 - Smooth(.75f, 1.0f, late)) * Smooth(3.2f, 3.3f, t), tired = 1 - .45f * Smooth(2, 14, t); p = Follow(p, Of("sit", t, own), down);
                p.Pant = (1 - shut) * (.75f + .25f * tired); p.Heart -= .020f * (1 - down); p.Neck -= .12f * (1 - Smooth(.2f, 1.4f, t)); p.Nose += .10f * down + .05f * shut; p.Rise += .012f * tired * Sin(t * 15 + .6f) * (1 - shut); p.Tilt = .07f * Sin(t * .8f + own * 5); p.Ears = .28f * (1 - shut) - .25f * shut; p.Shut = .22f * (1 - shut); p.Wag = .20f + .35f * Smooth(1.2f, 2.2f, t); p.Shake = .30f * (1 - down); break;
            }
            // Somebody reaches for its neck. The mouth shuts, the ears come up, and the head goes over to one side and after a while to the other.
            case "tilts": { float over = Smooth(.10f, .42f, t) - 1.75f * Smooth(2.6f, 2.95f, t) + 1.75f * Smooth(5.4f, 5.8f, t); p = Of("sit", t, own); p.Tilt = .40f * over; p.Look = -.05f * over; p.Nose += .09f; p.Neck += .04f; p.Ears = -.38f; p.Wag = .10f; break; }
            // Fingers are at its collar. It holds its chin up and out of the way, its ears go back a little, and it does not move at all.
            case "holds": p = Of("sit", t, own); p.Nose += .30f * Smooth(0, .4f, t); p.Neck += .05f; p.Tilt = .05f; p.Ears = .32f; p.Shut = .10f + .12f * Smooth(.2f, .8f, t); p.Wag = 0; break;
            case "lie": p.Heart = -.305f; p.Loin = -.04f; p.Rump = -.05f; p.Fore = .16f; p.ForeFlat = 1; p.Hind = .19f; p.HindFlat = 1; p.Apart = .02f; p.Neck = 1.0f; p.Tail = .8f; break;
            // It lies in the fork of a tree: the forelegs and the head hang down, the ears are flat, the tail is under the belly, and it trembles. When it whines, the nose comes up.
            case "taken": { float cry = Smooth(.9f, 1.15f, t) * (1 - Smooth(1.7f, 2.2f, t)); p.Heart = -.295f; p.Loin = .02f; p.Rump = .10f; p.Hang = 1; p.Fore = .05f; p.Hind = .05f; p.Apart = .02f; p.Neck = -.62f + .75f * cry; p.Nose = -.95f + 1.0f * cry; p.Tilt = .16f * (1 - cry); p.Look = .30f * Sin(own * 9) * (1 - cry); p.Jaw = .10f * cry; p.Ears = 1.1f; p.Tail = -.6f; p.Wag = 0; p.Shake = .7f; break; }
            case "sleep": p.Heart = -.308f; p.Fore = .16f; p.ForeFlat = 1; p.Hind = .19f; p.HindFlat = 1; p.Apart = .03f; p.Curl = .22f; p.Neck = -.16f; p.Nose = -.10f; p.Tilt = .22f; p.Look = .25f; p.Shut = 1; p.Ears = .35f; p.Tail = .85f; p.Wag = 0; break;
            // Up on its hind legs, the forefeet against a trunk as high as they come, and the nose at whoever sits up there. Every bark goes through the whole dog.
            case "tree": { p.Rake = 1; float bark = Smooth(.08f, .14f, t) * (1 - Smooth(.18f, .32f, t)) + Smooth(.45f, .51f, t) * (1 - Smooth(.55f, .70f, t)); p.Grip = 1; p.Heart = .30f + .02f * bark; p.Lean = -.15f; p.Rise = .95f; p.Loin = .98f; p.Rump = .92f; p.Neck = 1.25f + .10f * bark; p.Nose = .62f + .15f * bark; p.Jaw = .05f + .42f * bark; p.Ears = -.15f + .5f * bark; p.Tail = .8f; p.Wag = .10f; p.Bristle = .8f; break; }
            // It has heard something above and does not move: one forefoot up, the nose high, and it turns its ears from tree to tree.
            // It has found you, and there is wood between. The nose comes through, it pushes, and everything behind its ribs wags.
            case "bars": { p.Rake = .5f; float push = Smooth(-.2f, .8f, Sin(beat * 2.3f)); Up(ref p, .02f * push); p.Neck = .70f + .06f * push; p.Nose = -.10f; p.Tilt = .20f * Sin(beat * 1.3f); p.Look = .14f * Sin(beat * 1.9f); p.Ears = .55f; p.Tail = .85f; p.Wag = 1; p.Pant = .45f; p.Bend = .04f * Sin(beat * 5); break; }
            // Half gone already: it looks back over its shoulder, one foot up, and after a while it hops on the spot, because you are slow.
            case "come": { float hop = Smooth(.86f, 1, Sin(beat * 1.1f)); p.Heart = .008f - .05f * hop; p.Rise = -.10f * hop; p.Loin = -.10f * hop; p.Fore = .05f * hop; p.Neck = 1.0f - .25f * hop; p.Nose = .02f; p.Bend = -.10f; p.Lift = .9f * (1 - hop); p.Ears = -.15f; p.Tail = 1; p.Wag = .45f + .5f * hop; p.Pant = .5f; break; }
            // Ears up, mouth shut, nothing moves any more.
            case "hears": Up(ref p, .03f); p.Neck = 1.20f; p.Nose = .10f; p.Ears = -.45f; p.Tail = .7f; p.Wag = 0; break;
            case "warns": Up(ref p, 0); p.Neck = 1.05f; p.Nose = .15f; p.Jaw = .11f + .015f * Sin(t * 47); p.Ears = .25f; p.Tail = .45f; p.Wag = 0; p.Shake = .25f; p.Bristle = 1; break;
            case "frozen": p.Heart = -.085f; p.Lean = -.03f; p.Loin = .05f; p.Neck = .70f; p.Nose = .34f; p.Ears = 1; p.Tail = .05f; p.Wag = 0; p.Apart = .012f; p.Bristle = 1; break;
            case "harks": p.Neck = 1.0f; p.Nose = .30f + .12f * Sin(beat * .9f); p.Look = .55f * Sin(beat * .55f); p.Tilt = .20f * Sin(beat * .8f + 1); p.Lift = .8f; p.Ears = -.35f; p.Tail = .35f; p.Wag = 0; p.Bristle = .35f; break;
            // Nose down, sweeping over the ground. It stops for a breath where the scent is strong.
            case "track":
                p.Heart = -.045f; p.Rise = -.26f; p.Loin = .02f; p.Neck = -.74f + .05f * Sin(beat * 2.3f); p.Nose = -.92f + .07f * Sin(beat * 13) * Smooth(-.2f, .5f, Sin(beat * 2.1f));
                p.Look = .42f * Sin(beat * 2.6f) + .12f * Sin(beat * 6.1f); p.Tail = .88f; p.Wag = .22f; p.Ears = .10f; p.Bend = .16f * Sin(beat * 2.6f - .8f); break;
            // It has a find: everything stops, one paw stays in the air, and only the nose works.
            case "point":
                // From far off it is one straight line from the nose to the end of the tail.
                p.Heart = -.040f; p.Lean = .035f; p.Rise = -.10f; p.Neck = .04f; p.Nose = -.02f + .012f * Sin(beat * 15); p.Lift = Smooth(.08f, .35f, t); p.Tail = .33f; p.Wag = 0; p.Ears = -.45f; p.Hind = -.085f; break;
            // The scent is gone: nose up into the wind, then a look around.
            case "lost":
            {
                float up = Smooth(.1f, .8f, Sin(beat * 1.3f)); p = Follow(Of("track", t, own), p, up); p.Neck = float.Lerp(p.Neck, 1.15f, up); p.Nose = float.Lerp(p.Nose, .34f + .03f * Sin(beat * 14), up);
                p.Look = .75f * Sin(beat * .9f); p.Ears = -.2f * up; p.Tail = .75f; p.Wag = .1f; break;
            }
            // It waits for somebody slow: from paw to paw, with a small bow and an open mouth.
            case "wait": { float bow = Smooth(.55f, .9f, Sin(beat * 1.7f)); p.Heart = -.012f - .055f * bow; p.Loin = -.16f * bow; p.Fore = .05f * bow; p.Neck = 1.0f; p.Nose = .06f; p.Pant = .8f; p.Wag = .75f; p.Ears = -.1f; p.Lift = .35f * Smooth(.8f, 1, Sin(beat * 2.9f)); break; }
            // A hand on its head: it leans in and shuts its eyes.
            case "petted": p.Heart = -.014f; p.Neck = 1.02f; p.Nose = .30f + .05f * Sin(beat * 2.2f); p.Tilt = .20f * Sin(beat * 1.1f); p.Look = .14f * Sin(beat * 1.6f); p.Shut = .72f + .28f * Sin(beat * .8f); p.Ears = .80f; p.Wag = 1; p.Pant = .35f; p.Bend = .08f; break;
            // The nose under your hand: it pushes up twice, looks, and pushes again.
            case "nudge": { float push = Max(0, Sin(beat * 5.2f)) * Smooth(.1f, .5f, Sin(beat * 1.3f)); p.Lean = .03f + .02f * push; p.Neck = .86f + .16f * push; p.Nose = .12f + .42f * push; p.Tilt = .14f * Sin(beat * .7f); p.Ears = .35f; p.Wag = .85f; p.Tail = .9f; p.Lift = .5f * Smooth(.75f, .95f, Sin(beat * 1.3f + 2)); break; }
            // Its whole side against your leg, and its weight with it.
            // Sitting, with a hand on its head.
            case "stroked": { var hand = Of("petted", t, own); p = Of("sit", t, own); p.Neck += .06f; p.Nose = hand.Nose; p.Tilt = hand.Tilt; p.Look = hand.Look; p.Shut = hand.Shut; p.Ears = .8f; p.Wag = .8f; p.Pant = .2f; break; }
            case "lean": p.Heart = -.012f; p.Roll = .075f + .008f * Sin(beat * 1.1f); p.Bend = -.12f; p.Neck = 1.05f; p.Nose = .26f; p.Look = -.30f; p.Tilt = -.16f; p.Shut = .45f + .25f * Sin(beat * .6f); p.Ears = .55f; p.Wag = .3f; p.Pant = .2f; break;
            case "bark": { float b = t * 2.4f % 1, on = Sin(PI * Min(1, b * 3.2f)); p.Neck = .66f + .10f * on; p.Nose = .02f + .22f * on; p.Jaw = .06f + .48f * on; p.Heart = -.020f + .024f * on; p.Rise = .02f + .06f * on; p.Lean = .03f * on; p.Tail = .95f; p.Bristle = .6f; p.Ears = -.1f + .5f * on; break; }
            case "growl": p.Heart = -.055f; p.Rise = -.10f; p.Loin = .03f; p.Neck = .16f; p.Nose = -.08f; p.Jaw = .12f + .015f * Sin(t * 47); p.Ears = .75f; p.Tail = .70f; p.Wag = 0; p.Apart = .016f; p.Shake = .2f; p.Bristle = 1; break;
            // Danger is near: stiff on high legs, the back a hump with all its hair up, the head under it and the tail like a stick.
            case "danger": p.Heart = .012f; p.Lean = -.03f; p.Rise = -.42f; p.Loin = -.24f; p.Rump = .34f; p.Fore = -.01f; p.Hind = .09f; p.Neck = -.24f; p.Nose = .02f; p.Jaw = .13f + .015f * Sin(t * 47); p.Ears = .85f; p.Tail = .60f; p.Wag = 0; p.Apart = .03f; p.Shake = .2f; p.Bristle = 1; break;
            // A blow is on its way that it could spoil: down in front, loaded behind, and only waiting to be let go.
            case "poised": p.Heart = -.095f; p.Lean = -.055f; p.Rise = -.20f; p.Loin = -.10f; p.Fore = .09f; p.Hind = .05f; p.Neck = .30f; p.Nose = .02f; p.Ears = -.45f; p.Tail = .62f; p.Wag = .06f; p.Bristle = .8f; p.Bend = .03f * Sin(t * 13); p.Shake = .35f; break;
            // At its flank, not to hold it but to be seen: down on its elbows, up, a snap at the air, and back.
            case "snaps": { float b = t * 3.4f % 1, on = Sin(PI * Min(1, b * 1.7f)); p.Heart = -.11f + .10f * on; p.Rise = -.28f + .36f * on; p.Loin = -.12f; p.Fore = .10f; p.Neck = .45f + .25f * on; p.Nose = .10f + .2f * on; p.Jaw = .08f + .55f * on; p.Ears = .2f + .6f * on; p.Tail = .95f; p.Wag = 0; p.Bristle = 1; break; }
            // The head goes up in small jerks and comes down with everything, twice.
            case "sneeze": { float u = t < .95f ? t : t - .95f, up = Smooth(0, .5f, u), go = Smooth(.52f, .58f, u) * (1 - Smooth(.66f, .92f, u)); up *= 1 - Smooth(.50f, .56f, u); p.Neck = .90f + .22f * up - .95f * go; p.Nose = .02f + .42f * up - .62f * go; p.Jaw = .10f * up + .20f * go; p.Shut = Max(up, go); p.Ears = .35f * up + .9f * go; p.Heart = -.03f * go; p.Rise = -.12f * go; p.Tail = .85f; break; }
            // On its back in the snow with all four in the air: it goes over, wriggles, and comes up as if nothing had been.
            case "rolls": { float over = Smooth(.25f, .75f, t) * (1 - Smooth(3.6f, 4.2f, t)), down = Smooth(0, .35f, t) * (1 - Smooth(4.1f, 4.6f, t)), wild = over * Sin(t * 8.5f); p.Heart = -.29f * down; p.Hang = .62f * over; p.Fore = .12f * down; p.Hind = .12f * down; p.Roll = 2.05f * over + .16f * wild; p.Bend = .50f * wild; p.Neck = float.Lerp(p.Neck, .10f, down); p.Nose = .35f * over; p.Look = .5f * Sin(t * 8.5f + 1) * over; p.Jaw = .30f * over; p.Pant = over; p.Ears = .8f * over; p.Tail = .35f + .4f * (1 - over); p.Wag = .8f; break; }
            // By a fire: long on the ground, the chin on its paws. The eyes stay open for a while, one ear is always up.
            case "hearth": p = Of("lie", t, own); p.Fore = .20f; p.Neck = -.66f; p.Nose = -.02f; p.Look = .05f; p.Tail = .30f; p.Wag = .10f * Smooth(.92f, 1, Sin(beat * .5f)); p.Ears = .25f; p.Shut = Smooth(6, 14, t) * (.80f + .2f * Sin(beat * .4f)); break;
            case "leap": p.Heart = .02f; p.Rise = .16f; p.Neck = .30f; p.Nose = .10f; p.Jaw = .62f; p.Ears = 1; p.Tail = .45f; p.Bristle = 1; p.Wag = 0; break;
            // Teeth in a leg: it hangs back with all its weight and jerks.
            case "hang": { float jerk = Sin(t * 11) * Smooth(-.2f, .6f, Sin(t * 2.4f)); p.Heart = -.10f - .015f * jerk; p.Lean = -.07f + .025f * jerk; p.Rise = .10f; p.Loin = .16f; p.Fore = .12f; p.Hind = .09f; p.Neck = .52f; p.Nose = .20f; p.Look = .28f * jerk; p.Tilt = .3f * jerk; p.Jaw = .20f; p.Ears = 1; p.Tail = .55f; p.Bristle = 1; p.Apart = .03f; p.Wag = 0; break; }
            // Thrown off: nothing under the feet, and half on its side. Then it lies there for a breath and gathers its legs.
            case "thrown": { float over = Smooth(0, .22f, t); p.Hang = .85f * over; p.Roll = .40f * over; p.Bend = -.35f * over; p.Loin = .22f; p.Neck = .35f; p.Nose = .30f; p.Jaw = .34f; p.Ears = 1; p.Tail = .25f; p.Wag = 0; p.Bristle = 1; break; }
            case "drops": { float over = Smooth(0, .3f, t); p.Hang = .45f * over; p.Fore = .10f; p.Rise = .10f - .22f * over; p.Loin = .16f; p.Neck = .45f; p.Nose = -.30f; p.Ears = .8f; p.Tail = .9f; p.Wag = 0; break; }
            case "lands": { float up = Smooth(.02f, .30f, t); float low = 1 - up; p.Heart = -.25f * low; p.Fore = .14f * low; p.ForeFlat = low; p.Hind = .17f * low; p.HindFlat = low; p.Rise = -.06f; p.Neck = .30f; p.Nose = -.05f; p.Apart = .05f; p.Jaw = .12f; p.Ears = .9f; p.Tail = .3f; p.Wag = 0; p.Bristle = 1; break; }
            case "hurt": p.Heart = -.035f; p.Rise = -.05f; p.Loin = .08f; p.Rump = .18f; p.Neck = .42f; p.Nose = -.12f; p.Lift = .85f; p.Ears = .7f; p.Tail = .12f; p.Wag = 0; p.Pant = .5f; break;
            case "lick": p.Heart = -.03f; p.Rise = -.12f; p.Neck = -.30f; p.Nose = -1.15f + .10f * Sin(beat * 9); p.Look = .20f; p.Lift = 1; p.Jaw = .10f + .08f * Sin(beat * 9); p.Ears = .5f; p.Tail = .5f; p.Wag = 0; break;
            case "shake": { float on = Smooth(0, .25f, t) * (1 - Smooth(1.1f, 1.5f, t)); p.Spin = on; p.Heart = -.03f * on; p.Neck = .55f; p.Shut = on; p.Ears = .4f; p.Apart = .03f * on; p.Tail = .8f; p.Bristle = .5f * on; break; }
            case "dig": { float look = Smooth(.86f, .96f, Sin(beat * 1.5f)); p.Digs = 1 - look; p.Heart = -.075f + .012f * Sin(t * 20) * p.Digs; p.Rise = -.34f; p.Hind = -.03f; p.Apart = .025f; p.Neck = float.Lerp(-.62f, .30f, look); p.Nose = float.Lerp(-.90f, .05f, look); p.Look = .5f * look; p.Tail = .9f; p.Wag = .5f; break; }
            case "drink": p.Heart = -.09f; p.Rise = -.42f; p.Neck = -.88f; p.Nose = -.75f; p.Jaw = .10f + .08f * Sin(beat * 19); p.Tail = .7f; p.Apart = .02f; break;
            // Something sad lies there. It goes on, but it does not want to be the first: head and tail low, and now and then a look up from below.
            case "glum": { float glance = Smooth(.45f, .85f, Sin(beat * .7f)); p.Heart = -.035f; p.Rise = -.08f; p.Neck = .22f + .28f * glance; p.Nose = -.34f + .30f * glance; p.Tilt = .10f * Sin(beat * .5f); p.Ears = .75f; p.Tail = .04f; p.Wag = 0; break; }
            case "grieves": p = Of("lie", t, own); p.Neck = .05f + .22f * Smooth(.8f, 1, Sin(beat * .45f)); p.Nose = -.16f; p.Ears = .7f; p.Tail = .10f; p.Wag = 0; break;
            case "listen": p.Neck = 1.12f; p.Nose = .04f; p.Tilt = .40f * Smooth(.25f, .55f, Sin(t * 1.1f + own) * .5f + .5f); p.Ears = -.4f; p.Wag = 0; break;
            case "fear": p.Heart = -.085f; p.Loin = .20f; p.Rump = .55f; p.Hind = .05f; p.Neck = .15f; p.Nose = -.05f; p.Ears = 1; p.Tail = -1; p.Wag = 0; p.Shake = 1; p.Fore = .03f; break;
            // A wolf carries its head no higher than its back, and its tail hangs. Nothing in it asks to be liked.
            case "wolf": p.Shut = .16f; p.Neck = .50f; p.Nose = -.04f; p.Tail = .10f; p.Wag = 0; p.Ears = -.25f; p.Heart = -.01f; break;
            case "wolf-sits": p = Of("sit", t, own); p.Shut = .16f; p.Neck = .98f; p.Tail = .12f; p.Wag = 0; p.Ears = -.3f; break;
            case "howl": { float up = Smooth(0, 1.4f, t % 6) * (1 - Smooth(4.6f, 5.8f, t % 6)); p = Of("sit", t, own); p.Neck = 1.12f + .2f * up; p.Nose = -.05f + 1.12f * up; p.Jaw = .04f + .26f * up; p.Ears = .75f * up; p.Shut = .75f * up; p.Wag = 0; break; }
        }
        return p;
    }
    private static DogPose Follow(DogPose a, DogPose b, float t) { var x = Numbers(ref a); var y = Numbers(ref b); for (int i = 0; i < x.Length; i++) x[i] += (y[i] - x[i]) * t; return a; }
}

/// <summary>What a dog is about in a tick, as far as its body shows it.</summary>
/// <param name="Watch">What it looks at, in the world.</param>
internal readonly record struct DogIntent(Vector3 Feet, float Yaw, string? Act = null, int Since = 0, Vector3? Watch = null, float Fond = 0);

/// <summary>
/// Moves the body of one dog. Each paw stands on its own spot of the ground until it is lifted to the next one, so nothing slides:
/// walk, trot and gallop come from the speed, and on the spot it steps when it has to. Nothing here reaches the rules.
/// </summary>
internal sealed class DogMotion(int seed = 0)
{
    public Bone[] Bones { get; } = (Bone[])Rest.Clone();
    public Bone[] Before { get; } = (Bone[])Rest.Clone();
    public (Vector3 At, float Turn) Place { get; private set; }
    public (Vector3 At, float Turn) PlaceBefore { get; private set; }
    public float Bristle => _now.Bristle;
    /// <summary>The paws that came down in this tick, in the world. For prints, dust and steps.</summary>
    public List<(Vector3 At, bool Fore, bool Right)> Landed { get; } = [];
    public float Speed => _speed;

    /// <summary>Stand still between two ticks.</summary>
    public void Hold() { Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; }

    private struct Paw { public Vector3 Down, From, At; public float Step, Rate; public bool Air; }
    private readonly Paw[] _paws = new Paw[4];
    private readonly bool[] _long = new bool[4];
    private readonly float _own = seed * .618034f % 1;
    private readonly float[] _tail = new float[TailCount], _tailSpeed = new float[TailCount], _ears = new float[2], _earSpeed = new float[2];
    private bool _started; private int _tick = seed * 531; private DogPose _now = DogPose.Stand, _rate;
    private float _speed, _pull, _turn, _phase, _go, _look, _peer, _fore, _hind, _wag, _headYaw, _headUp, _gazeX, _gazeY;
    private Vector3 _tag, _tagSpeed;

    // When each leg swings in a walk, a trot and a gallop: left fore, right fore, left hind, right hind.
    private static readonly float[] Walks = [.75f, .25f, .5f, 0], Trots = [.5f, 0, 0, .5f], Leaps = [.50f, .62f, 0, .12f];
    private static float Turned(float a) => a - Round(a / Tau) * Tau;

    public void Tick(in DogIntent it, Func<Vector3, Vector3> floor)
    {
        _tick++; Landed.Clear(); Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place;
        bool jumped = !_started || Vector3.Distance(it.Feet, Place.At) > 1.5f;
        var moved = jumped ? default : it.Feet - Place.At; float turned = jumped ? 0 : Turned(it.Yaw - Place.Turn);
        Place = (it.Feet, it.Yaw); if (jumped) PlaceBefore = Place;
        float time = _tick / 60f, pace = new Vector2(moved.X, moved.Z).Length() * 60, was = _speed;
        _speed += (pace - _speed) * (jumped ? 1 : .18f); _pull += (Math.Clamp((_speed - was) * 60, -14, 14) - _pull) * .15f; if (jumped) _pull = 0;
        _turn += (Math.Clamp(turned * 60, -5, 5) - _turn) * .15f; _go += ((pace > .08f ? 1 : 0) - _go) * .16f;

        bool rests = it.Act is "sit" or "lie" or "hearth" or "rolls" or "grieves" or "sleep" or "howl" or "wolf-sits"; string? act = rests && _go > .5f ? null : it.Act; float still = 1 - _go;
        var want = DogPose.Of(act, it.Since / 60f, _own);
        if (act is null or "sit" or "lie" or "listen")
        {
            // Alive while it does nothing: it looks around, its ears turn, it shifts its weight.
            float Wander(float every, int salt) { float x = time / every + _own * 17; int i = (int)x; float A(int n) => Grain.At(new(n * 1.37f + salt, _own * 91, salt * 2.3f)) * 2 - 1; return float.Lerp(A(i), A(i + 1), Smooth(0, .22f, x - i)); }
            want.Look += Wander(2.6f, 1) * .85f * still; want.Nose += Wander(3.4f, 2) * .18f * still; want.Ears += Max(0, Wander(1.3f, 3)) * .4f; want.Loin += Wander(4.1f, 4) * .02f * still; want.Bend += Wander(5.3f, 5) * .05f * still;
            want.Wag += it.Fond * .8f; want.Pant += it.Fond * .3f; want.Ears += .25f * it.Fond;
        }

        // ---- What it watches: the eyes go first, the head follows, and the body only if it has to
        float peer = 0, up = 0; bool nose = act is "track" or "lost" or "dig" or "sneeze" or "rolls" or "hearth" or "drink" or "lick" or "sleep" or "howl" or "petted";
        if (it.Watch is { } what && !nose)
        {
            var way = what - it.Feet - new Vector3(0, .64f + want.Heart, 0); float side = Turned(Atan2(way.X, -way.Z) - it.Yaw);
            if (Abs(side) < 2.5f) { peer = act == "come" ? Math.Clamp(side, -1.75f, 1.75f) : Math.Clamp(side, -1.45f, 1.45f); up = Math.Clamp(Atan2(way.Y, new Vector2(way.X, way.Z).Length()), -.6f, .8f); want.Look *= .15f; want.Nose *= .4f; want.Bend += Math.Clamp(peer, -1, 1) * .10f * still; }
        }
        _look += (peer - _look) * .13f; _peer += (up - _peer) * .13f; want.Look += _look; want.Nose += _peer * .75f; want.Neck += _peer * .15f;

        // ---- Gaits
        float run = Smooth(3.9f, 5.2f, _speed), trot = Smooth(1.25f, 1.9f, _speed) * (1 - run), walk = 1 - run - trot;
        float stride = walk * (.40f + .32f * Min(1.4f, _speed)) + trot * (.52f + .19f * _speed) + run * (.75f + .185f * _speed), duty = walk * .64f + trot * .47f + run * .30f;
        duty = Min(duty, .44f / stride); float beat = pace / 60 / stride; _phase = (_phase + beat) % 1;
        // In a gallop the body rocks around its middle: up in front while the hind legs push, and the back folds in the air.
        float one = Sin(Tau * _phase), two = Sin(Tau * 2 * _phase), rock = Cos(Tau * (_phase - .10f));
        want.Heart += _go * (trot * (.014f * two - .012f) + walk * .008f * two + run * (.030f * one - .030f)); want.Rise += _go * (run * .15f * rock + trot * .02f * two); want.Loin += _go * run * -.27f * Cos(Tau * (_phase - .02f)); want.Rump += _go * run * -.30f * Cos(Tau * (_phase + .06f));
        want.Neck += _go * walk * (nose ? .015f : .045f) * Sin(Tau * 2 * _phase + .9f); want.Rise += _go * walk * .022f * Sin(Tau * 2 * _phase + 1.7f); want.Neck -= _go * (nose ? 0 : .20f * trot + .55f * run) + run * _go * .10f * rock; want.Nose += _go * (nose ? 0 : .04f * two * walk + .02f * two * trot); want.Ears += _go * run * .65f; want.Tail -= run * _go * .30f + trot * _go * .06f; want.Pant += _go * (nose ? 0 : trot * .35f + run * .8f);
        // Weight: it leans into a start, sits back into a stop and lies into a turn.
        want.Lean += _pull * .0035f; want.Heart -= Abs(_pull) * .0022f; want.Rise -= _pull * .008f;

        float stiff = act is "bark" or "snaps" or "poised" or "sneeze" or "leap" or "hang" or "thrown" or "drops" or "lands" or "point" ? 22 : act is "track" or "growl" or "lost" ? 13 : rests ? 7 : act == "sleep" ? 4 : 11; if (_go > .4f && run > .3f) stiff = Max(stiff, 24);
        if (jumped) { _now = want; _rate = default; _look = peer; _started = true; } else DogPose.Follow(ref _now, ref _rate, want, stiff);

        // ---- Paws
        var ahead = new Vector3(Sin(it.Yaw), 0, -Cos(it.Yaw)); var right = new Vector3(-ahead.Z, 0, ahead.X); float restful = Max(_now.ForeFlat, _now.HindFlat);
        for (int l = 0; l < 4; l++)
        {
            bool fore = l < 2; ref var paw = ref _paws[l]; float side = l % 2 == 0 ? -1 : 1, narrow = 1 - _go * (.30f * trot + .45f * run + .15f * walk);
            Vector3 Home(Vector3 feet, float yaw) { var f = new Vector3(Sin(yaw), 0, -Cos(yaw)); var r = new Vector3(-f.Z, 0, f.X); var j = Joints[l / 2][3]; return feet + r * (side * (j.X * narrow + _now.Apart)) + f * (-j.Z + (fore ? _now.Fore : _now.Hind)); }
            var home = floor(Home(it.Feet, it.Yaw)); if (Abs(home.Y - it.Feet.Y) > .45f) home.Y = it.Feet.Y;
            if (jumped) { paw = new() { Down = home, At = home }; continue; }
            // In the air the paws go where the body goes. On the ground they stay where they stepped.
            if (act is "thrown" or "drops" or "taken") { paw.Down += moved; paw.From += moved; paw.At += moved; }
            float when = (_phase + walk * Walks[l] + trot * Trots[l] + run * Leaps[l]) % 1, off = new Vector2(paw.Down.X - home.X, paw.Down.Z - home.Z).Length();
            bool gait = pace > .25f && _go > .12f;
            if (!paw.Air)
            {
                bool mate = _paws[3 - l].Air, other = _paws[l ^ 1].Air || _paws[(l + 2) % 4].Air;
                bool due = _long[l] || (gait ? when >= duty && when < duty + (1 - duty) * .5f || off > .30f : off > (restful > .3f ? .035f : .055f) && !other && (!mate || off > .12f) || off > .20f);
                if (due) { paw.Air = true; paw.From = paw.Down; paw.Step = 0; }
            }
            paw.Rate = gait ? Max(beat / (1 - duty), .02f) : 1 / 15f;
            if (paw.Air)
            {
                paw.Step = Min(1, paw.Step + paw.Rate); float rest = (1 - paw.Step) / paw.Rate / 60, half = gait ? stride * duty * .5f / Max(.3f, pace) : 0;
                var to = floor(Home(it.Feet + new Vector3(moved.X, 0, moved.Z) * 60 * (rest + half), it.Yaw + _turn * Min(.25f, rest + half))); if (Abs(to.Y - it.Feet.Y) > .45f) to.Y = it.Feet.Y;
                float u = paw.Step, slide = u * u * (3 - 2 * u), high = gait ? walk * .045f + trot * .080f + run * .115f : Min(.045f, .02f + off * .2f);
                paw.At = Vector3.Lerp(paw.From, to, slide) + new Vector3(0, high * Sin(PI * Pow(u, .8f)), 0);
                if (paw.Step >= 1) { paw.Air = false; paw.Down = paw.At = to; Landed.Add((to, fore, side > 0)); }
            }
            else paw.At = paw.Down;
        }
        float a = floor(it.Feet + ahead * .18f).Y - it.Feet.Y, b = floor(it.Feet - ahead * .26f).Y - it.Feet.Y;
        a = Math.Clamp(a, -.3f, .3f); b = Math.Clamp(b, -.3f, .3f); _fore = jumped ? a : _fore + (a - _fore) * .2f; _hind = jumped ? b : _hind + (b - _hind) * .2f;

        var p = _now; float breath = act == "frozen" ? 0 : Sin(time * (p.Pant > .3f ? 15 : act == "sleep" ? 1.5f : act is "track" ? 9 : 2.6f) + _own * 6); p.Jaw += Min(1, p.Pant) * (.20f + .035f * breath);
        if (p.Shake > .01f) { p.Heart += p.Shake * .0025f * Sin(time * 61); p.Look += p.Shake * .02f * Sin(time * 53); }
        float blink = (time + _own * 5) % 4.1f; p.Shut = Math.Clamp(Max(p.Shut, blink < .15f ? Sin(blink / .15f * PI) : 0), 0, 1); _wag += .11f + .27f * Min(1, p.Wag);
        Solve(p, time, breath, walk, _go, floor);
        if (jumped) Bones.CopyTo(Before.AsSpan());
    }

    private static Vector3 Way(float yaw, float up) { var (s, c) = SinCos(yaw); var (h, f) = SinCos(up); return new(s * f, h, -c * f); }
    private static Vector3 Right(float yaw) => new(Cos(yaw), 0, Sin(yaw));
    private static float Up(Vector3 from, Vector3 to) { var w = to - from; return Atan2(w.Y, Abs(w.Z)); }
    private static Vector3 Knee(Vector3 from, Vector3 to, float one, float two, Vector3 pole)
    {
        var way = to - from; float far = Math.Clamp(way.Length(), Abs(one - two) + .002f, one + two - .0005f);
        way = Vector3.Normalize(way); float a = (one * one - two * two + far * far) / (2 * far), h = Sqrt(Max(0, one * one - a * a)); pole -= way * Vector3.Dot(pole, way);
        return from + way * a + (pole.LengthSquared() < 1e-8f ? default : Vector3.Normalize(pole)) * h;
    }
    private static readonly float ChestUp = Up(Heart, Withers), BackUp = -Up(Heart, Middle) * -1, RumpUp = Up(Middle, Root), SnoutUp = Up(Nape, Snout);
    private static readonly float ChestLong = Vector3.Distance(Heart, Withers), BackLong = Vector3.Distance(Heart, Middle), RumpLong = Vector3.Distance(Middle, Root), NeckLong = Vector3.Distance(Withers, Nape);

    private void Solve(in DogPose p, float time, float breath, float walk, float go, Func<Vector3, Vector3> floor)
    {
        var roll = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, p.Roll * 1.45f);
        void Put(int i, Vector3 at, Quaternion turn, Vector3 size) => Bones[i] = Bones[i] with { Translation = at, Rotation = Quaternion.Normalize(turn), Scale = size };
        void Set(int i, (Vector3 At, Quaternion Turn) f, float sx = 1, float sy = 1) => Put(i, f.At, f.Turn, new(sx, sy, sx));
        // Right of a piece of the body, rolled around its own length.
        Vector3 Across(float yaw, float lean) => Right(yaw) * Cos(lean) + Vector3.UnitY * Sin(lean);
        float slope = Atan2(_fore - _hind, .44f) * (1 - Math.Clamp(p.Grip, 0, 1)), sway = go * walk * .5f * Sin(Tau * _phase), bend = Math.Clamp(_turn * .10f, -.38f, .38f) + p.Bend, curl = p.Curl, bank = Math.Clamp(_turn * _speed * .022f, -.30f, .30f), wring = time * 34;
        float spin = p.Spin * .42f;
        var heart = new Vector3(sway * .012f + curl * -.08f - bank * .10f, Heart.Y + p.Heart + _fore * .95f + _hind * .05f, Heart.Z - p.Lean);
        float chest = ChestUp + p.Rise + slope, chestYaw = bend * .8f + curl * .55f, back = p.Loin + slope, backYaw = -bend * .5f + curl * -.75f, rump = RumpUp * -1 + p.Rump + slope, rumpYaw = backYaw - bend * .8f + curl * -.75f;
        var withers = heart + Way(chestYaw, chest) * ChestLong; var middle = heart - Way(backYaw, back + (Heart.Y - Middle.Y) / BackLong * -1) * BackLong; var root = middle - Way(rumpYaw, rump) * RumpLong;
        float full = 1 + (p.Pant > .3f ? .012f : .018f) * breath;
        var chestAt = Frame(heart, withers, Across(chestYaw, -bank + spin * Sin(wring) + sway * .05f)); var hipAt = Frame(middle, root, Across(rumpYaw, -bank * .8f + spin * Sin(wring - 1.1f) - sway * .11f));
        Set(Chest, chestAt, full); Set(Loin, Frame(middle, heart, Across(backYaw, -bank + spin * Sin(wring - .5f))), 1 + .010f * breath); Set(Pelvis, hipAt);

        // ---- Neck and head share a look
        float neckYaw = chestYaw + p.Look * .48f + curl * 1.05f, headYaw = neckYaw + p.Look * .52f + curl * .75f, neckUp = p.Neck + slope * .3f + p.Rise * .3f;
        // Held up, the neck sinks between the shoulders and grows short and thick. Down at a scent it is long.
        float drawn = float.Lerp(1, .64f, Smooth(-.35f, .75f, neckUp)); var nape = withers + Way(neckYaw, neckUp) * NeckLong * drawn; Set(Neck, Frame(withers, nape, Across(neckYaw, -bank * .5f + spin * 1.2f * Sin(wring + .5f))), 1 + .22f * (1 - drawn), drawn);
        // A nose at the ground stays above it, whatever the ground does.
        var nose = Way(headYaw, p.Nose + SnoutUp); if (p.Neck < .1f) { var tip = nape + nose * Vector3.Distance(Nape, Snout) * HeadSize; float least = Local(floor(World(tip))).Y + .028f; if (tip.Y < least) { float lift = least - tip.Y; nape.Y += lift * .5f; nose = Vector3.Normalize(nose + new Vector3(0, lift * 2.4f, 0)); Set(Neck, Frame(withers, nape, Right(neckYaw)), 1, Vector3.Distance(withers, nape) / NeckLong); } }
        var face = Quaternion.CreateFromAxisAngle(nose, p.Tilt + p.Spin * .75f * Sin(wring + .9f)); var skull = Frame(nape, nape + nose, Vector3.Transform(Right(headYaw), face)); Put(Skull, skull.At, skull.Turn, new(HeadSize));
        var bind = Bind[Skull]; var turn = Quaternion.Normalize(skull.Turn * Quaternion.Conjugate(bind.Turn)); Vector3 On(Vector3 at) => nape + Vector3.Transform(at - bind.At, turn) * HeadSize; var big = new Vector3(HeadSize);
        var side = Vector3.Transform(Vector3.UnitX, turn); var open = Quaternion.CreateFromAxisAngle(side, .060f * (1 - Smooth(0, .12f, p.Jaw)) - p.Jaw); var jaw = Quaternion.Normalize(open * turn); var hinge = On(Hinge);
        Put(Jaw, hinge, Quaternion.Normalize(jaw * Bind[Jaw].Turn), big);
        // The tongue hangs out over the teeth when it pants.
        float lolls = Smooth(.12f, .30f, p.Jaw) * Smooth(.25f, .7f, p.Pant); Put(Tongue, hinge + Vector3.Transform(Bind[Tongue].At - Hinge + new Vector3(.003f * lolls, .003f * lolls, -.019f * lolls), jaw) * HeadSize, Quaternion.Normalize(jaw * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -lolls * (.75f + .08f * breath))), new Vector3(1, 1, 1 + .75f * lolls) * HeadSize);

        // ---- Ears lag behind the head, and the eyes run ahead of it
        float headTurn = _started ? Turned(headYaw - _headYaw) * 60 : 0, headLift = (p.Nose - _headUp) * 60; _headYaw = headYaw; _headUp = p.Nose;
        float gazeX = Math.Clamp(headTurn * .10f + (p.Look > 0 ? 1 : -1) * Smooth(.3f, 1.2f, Abs(p.Look)) * .18f, -.40f, .40f), gazeY = Math.Clamp(headLift * .06f, -.22f, .22f); _gazeX += (gazeX - _gazeX) * .3f; _gazeY += (gazeY - _gazeY) * .3f;
        for (int s = 0; s < 2; s++)
        {
            float to = s == 0 ? 1 : -1, flick = Max(0, Sin(time * 1.7f + s * 2.6f + _own * 20) - .95f) * 7, laid = Math.Clamp(p.Ears, -.45f, 1.15f), goal = -headLift * .02f - _pull * .008f + p.Spin * .6f * Sin(wring + s * 2);
            _earSpeed[s] += ((goal - _ears[s]) * 420 - _earSpeed[s] * 22) / 60; _ears[s] += _earSpeed[s] / 60; laid += Math.Clamp(_ears[s], -.4f, .4f);
            var q = Quaternion.CreateFromYawPitchRoll(to * (laid * .60f + flick * .35f), laid * .95f, to * (.05f + laid * .30f)); Put(Ear + s, On(Side(EarAt, s)), Quaternion.Normalize(turn * q), big);
            // The brows rise when it looks up or asks for something, one a little before the other.
            float ask = .0022f * Math.Clamp(_gazeY * 3 + .8f * _peer + .6f * Sin(time * .9f + s * .5f) * Sin(time * .37f), -1, 1.3f) - .0016f * p.Bristle; Put(Brow + s, On(Side(BrowAt, s)) + Vector3.Transform(new Vector3(to * .3f * ask, ask, 0), turn) * HeadSize, turn, big);
            var eye = On(Side(EyeAt, s)); Put(Lid + s, eye, Quaternion.Normalize(turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.0f - p.Shut * 1.9f + Min(0, _gazeY) * .5f)), big * (.93f + .07f * Smooth(0, .2f, p.Shut)));
            Put(Eye + s, eye, Quaternion.Normalize(turn * Quaternion.CreateFromYawPitchRoll(to * -.10f - _gazeX, _gazeY + .06f, 0)), big);
        }

        // ---- The tail: a curl over the back whose pieces follow each other
        float tailUp = p.Tail < 0 ? float.Lerp(-1.05f, -1.75f, -p.Tail) : float.Lerp(-1.05f, .95f, Smooth(0, .9f, p.Tail)), curlUp = p.Tail < 0 ? p.Tail * -.30f : .74f * p.Tail * p.Tail + .06f, tailYaw = rumpYaw + curl * -.35f, at_ = 0; var at = root;
        for (int k = 0; k < TailCount; k++)
        {
            float goal = p.Wag * .34f * Sin(_wag - k * .40f) + curl * -.30f - _turn * .035f + p.Tail * .10f; _tailSpeed[k] += ((goal - _tail[k]) * (380 - k * 28) - _tailSpeed[k] * 17) / 60; _tail[k] += _tailSpeed[k] / 60; at_ += _tail[k] * (k == 0 ? 1.6f : .55f);
            float u = tailUp + curlUp * k - _pull * .006f * k; var way = Vector3.Transform(-Way(tailYaw, -u), Quaternion.CreateFromAxisAngle(Vector3.UnitY, at_)); var next = at + way * TailPiece; Set(Tail + k, Frame(at, next, Right(tailYaw - at_))); at = next;
        }

        // ---- The tag at the collar swings
        var neck = Bones[Neck]; var knot = neck.Translation + Vector3.Transform(Vector3.Transform(Knot - Bind[Neck].At, Quaternion.Conjugate(Bind[Neck].Turn)), neck.Rotation); var knotWorld = World(knot); const float cord = .035f;
        if (!_started || Vector3.Distance(_tag, knotWorld) > .5f) (_tag, _tagSpeed) = (knotWorld - Vector3.UnitY * cord, default);
        _tagSpeed = _tagSpeed * .965f - Vector3.UnitY * (9.8f / 60); var hang = _tag + _tagSpeed / 60 - knotWorld; hang = hang.LengthSquared() < 1e-8f ? -Vector3.UnitY : Vector3.Normalize(hang); var swung = knotWorld + hang * cord; _tagSpeed = (swung - _tag) * 60; if (_tagSpeed.Length() > 4) _tagSpeed *= 4 / _tagSpeed.Length(); _tag = swung;
        var hung = Vector3.Normalize(Local(swung) - knot); Set(Tag, (knot, Quaternion.Normalize(Between(-Vector3.UnitY, hung) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -neckYaw))));

        // ---- Legs
        for (int l = 0; l < 4; l++)
        {
            bool fore = l < 2; int s = l % 2; float outward = s == 0 ? -1 : 1, yaw = fore ? chestYaw : rumpYaw; var j = Joints[l / 2]; var hub = fore ? chestAt : hipAt; var home = Bind[fore ? Chest : Pelvis];
            var from = hub.At + Vector3.Transform(Vector3.Transform(Side(j[0], s) - home.At, Quaternion.Conjugate(home.Turn)), hub.Turn); var paw = Local(_paws[l].At); float step = _paws[l].Step, air = _paws[l].Air ? Sin(PI * step) : 0, flat = fore ? p.ForeFlat : p.HindFlat, ground = paw.Y; paw.Y += j[3].Y;
            // A shoulder blade slides with the reach of its leg.
            float reach = Math.Clamp(-(paw.Z - j[3].Z), -.3f, .3f); if (fore) from += new Vector3(0, .02f * Abs(reach), -reach * .23f); else from.Z -= reach * .08f;
            var top = hub.At + Vector3.Transform(Vector3.Transform(Side(BladeAt, s) - home.At, Quaternion.Conjugate(home.Turn)), hub.Turn) + new Vector3(0, .010f * Abs(reach) * 3, reach * .10f);
            float held = fore && s == 1 ? p.Lift : 0; if (held > 0) { paw = Vector3.Lerp(paw, from + Way(yaw, 0) * .075f + new Vector3(0, -.175f, 0), held); air = Max(air, held * .9f); }
            if (fore && p.Digs > .02f) { float round = (time * 3.4f + s * .5f) % 1, throws = Smooth(0, .55f, round) * (1 - Smooth(.62f, 1, round)), lift = Sin(PI * Smooth(.55f, 1, round)); paw = Vector3.Lerp(paw, paw + new Vector3(0, .01f + .075f * lift, -.10f + .24f * throws), Min(1, p.Digs)); air = Max(air, .8f * lift * p.Digs); }
            float grip = fore ? Math.Clamp(p.Grip, 0, 1) : 0; if (grip > 0) { paw = Vector3.Lerp(paw, new(paw.X * .85f, .56f + p.Heart * 1.33f + (s == 0 ? .05f : 0), -DogPose.Trunk + .02f), grip); air = 0; float rake = time * 3.1f + s * .5f; rake -= Floor(rake); paw.Y += p.Rake * grip * (.05f - .13f * Smooth(.15f, .55f, rake) + .13f * Smooth(.6f, 1, rake)); paw.Z += p.Rake * grip * .05f * Sin(PI * Smooth(.6f, 1, rake)); }
            // Over a branch all four hang down on both sides of it, and swing a little, each by itself.
            float over_ = p.Hang; if (over_ > 0) { float swing = .035f * Sin(time * 1.3f + l * 1.7f), down = Vector3.Distance(j[0], j[1]) + Vector3.Distance(j[1], j[2]) + Vector3.Distance(j[2], j[3]); paw = Vector3.Lerp(paw, from + Way(yaw, 0) * ((fore ? .07f : -.05f) + swing) + Right(yaw) * outward * .045f + new Vector3(0, -down * .90f, 0), over_); air = .35f * over_; reach = 0; }
            // Wrist and hock fold in the air, stretch behind when they push off, and lie down with a dog that rests.
            var bone = Side(j[2] - j[3], s); float push = Max(0, -reach) * (1 - air), fold = fore ? air * (step < .55f || held > 0 ? 1.15f : .5f) - reach * .55f * (1 - air) + flat * 1.50f : -air * .30f + reach * 1.5f * (1 - air) + flat * 1.25f; fold = fore ? -fold : fold; if (fore) fold = held > 0 || air > 0 || flat > 0 ? fold : reach * .5f;
            var x = Right(yaw); var tip = Quaternion.CreateFromAxisAngle(x, fore ? Math.Clamp(fold, -1.7f, .5f) * -1 * (flat > .3f ? 1 : -1) : fold); var wrist = paw + Vector3.Transform(Vector3.Transform(bone, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -yaw)), tip);
            if (grip > 0) wrist = paw + Vector3.Transform(bone, Quaternion.CreateFromAxisAngle(x, grip * 1.35f)); else if (flat < .5f && over_ < .5f) wrist.Y = Max(wrist.Y, ground + .05f);
            // No leg grows. What is too far first straightens the wrist, then the shoulder gives, and then a paw in the air comes nearer and one on the ground lets go.
            _long[l] = false;
            if (flat < .3f && over_ < .5f && grip <= 0)
            {
                float whole = (Vector3.Distance(j[0], j[1]) + Vector3.Distance(j[1], j[2])) * 1.02f;
                if (Vector3.Distance(from, wrist) > whole)
                {
                    float shin = Vector3.Distance(wrist, paw); var bent = wrist; var straight = paw + Vector3.Normalize(from - paw) * shin; float low = 0, high = 1;
                    for (int k = 0; k < 7; k++) { float t = (low + high) * .5f; wrist = paw + Vector3.Normalize(Vector3.Lerp(bent, straight, t) - paw) * shin; if (Vector3.Distance(from, wrist) > whole) low = t; else high = t; }
                    var way = Vector3.Normalize(wrist - from); float over = Max(0, Vector3.Distance(from, wrist) - whole), gives = Min(over, fore ? .035f : .015f); from += way * gives; over -= gives;
                    if (over > 0) { _long[l] = !_paws[l].Air && over > .004f; if (!_paws[l].Air) over = Max(0, over - .02f); paw -= way * over; wrist -= way * over; }
                }
            }
            if (fore) Set(Scapula + s, Frame(top, from, Right(yaw)), 1, Vector3.Distance(top, from) / Vector3.Distance(BladeAt, j[0]));
            var pole = fore ? -Way(yaw, 0) + new Vector3(outward * .20f, -.15f, 0) : Way(yaw, .15f + .55f * flat) + Right(yaw) * outward * (.15f + .30f * flat); float upper = Vector3.Distance(j[0], j[1]), lower = Vector3.Distance(j[1], j[2]); var knee = Knee(from, wrist, upper, lower, pole);
            // A knee never rises to the hip of a dog that stands on it. The shin gives a little instead.
            if (!fore && flat < .3f && over_ < .5f) { var d = knee - from; float low = -.075f, y = d.Y; float over = y - low; if (over > -.03f) { y = low - .03f + .03f * (1 - Exp(-(over + .03f) / .03f)); var level = new Vector2(d.X, d.Z); level *= Sqrt(Max(0, upper * upper - y * y)) / Max(.001f, level.Length()); var under = Vector3.Lerp(knee, from + new Vector3(level.X, y, level.Y), 1 - flat / .3f); float gave = Vector3.Distance(under, wrist) / lower - 1.08f; if (gave > 0) { float whole = Vector3.Distance(knee, wrist) / lower - 1.08f; under = Vector3.Lerp(under, knee, Math.Clamp(gave / Max(.001f, gave - whole), 0, 1)); } knee = under; } }
            if (flat > .3f) knee.Y = Max(knee.Y, ground + .035f);
            // Lying, the thigh spreads on the ground beside the belly, with the knee outside.
            float lies = fore ? 0 : flat * Smooth(-.18f, -.29f, p.Heart); if (lies > 0) knee = Vector3.Lerp(knee, new(knee.X + outward * .035f, Min(knee.Y, ground + .115f), knee.Z), lies);
            int b = Leg + l * 4; Set(b, Frame(from, knee, x), 1 + .25f * lies, Vector3.Distance(from, knee) / upper); Set(b + 1, Frame(knee, wrist, x), 1, Vector3.Distance(knee, wrist) / lower); Set(b + 2, Frame(wrist, paw, x), 1, Vector3.Distance(wrist, paw) / Vector3.Distance(j[2], j[3]));
            var toes = Vector3.Transform(j[4] - j[3], Quaternion.CreateFromAxisAngle(Vector3.UnitX, grip > 0 ? grip * 1.35f : -air * (fore ? 1.0f : .8f) - push * .5f)); toes = Vector3.Transform(toes, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -yaw)); Set(b + 3, Frame(paw, paw + toes, x));
        }
        // Right over, it lies on its back and not under the ground.
        float rests = .172f * (1 - Cos(Min(PI, p.Roll * 1.45f))) * Smooth(.6f, 1.6f, p.Roll);
        if (p.Roll > .01f) for (int i = 0; i < DogBody.Bones; i++) Put(i, Vector3.Transform(Bones[i].Translation, roll) + new Vector3(0, rests, 0), roll * Bones[i].Rotation, Bones[i].Scale);
    }

    private static Quaternion Between(Vector3 a, Vector3 b) { float d = Vector3.Dot(a, b); if (d < -.9999f) return Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI); var c = Vector3.Cross(a, b); return Quaternion.Normalize(new(c, 1 + d)); }
    /// <summary>From the world to the dog, which looks north at the origin, and back.</summary>
    private Vector3 Local(Vector3 at) => Vector3.Transform(at - Place.At, Quaternion.CreateFromAxisAngle(Vector3.UnitY, Place.Turn));
    private Vector3 World(Vector3 at) => Vector3.Transform(at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Place.Turn)) + Place.At;
    /// <summary>A bone of the body in the world, as it is drawn.</summary>
    public Vector3 Point(int bone) => World(Bones[bone].Translation);
    /// <summary>The same, somewhere between the last tick and this one.</summary>
    public Vector3 Point(int bone, float blend) => Vector3.Lerp(Vector3.Transform(Before[bone].Translation, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -PlaceBefore.Turn)) + PlaceBefore.At, Point(bone), blend);
    /// <summary>Whether a paw stands on the ground, and where it is drawn. Left fore, right fore, left hind, right hind. For tests.</summary>
    internal (bool Stands, Vector3 At, Vector3 Meant) Foot(int l) => (!_paws[l].Air, Point(DogBody.Leg + l * 4 + 3), _paws[l].Down);
}
