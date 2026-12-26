using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>Your arms and the sword between them, as you see them. The sword is where the rules have it, and everything here that moves it more rests while it cuts.</summary>
internal static class Arms
{
    private static readonly Limbs Limbs = new(); private static (float Wet, float At) _soaked;
    private static readonly Mesh Spark = Solid.Turned([new(0, -.62f), new(.30f, -.30f), new(.95f, .16f), new(.70f, .36f), new(0, .50f)], 6).With(new PbrMaterial(new(.02f, .008f, .002f, 1), 0, 1, new(1.7f, .72f, .17f))), Ember = Solid.Turned([new(0, -.62f), new(.30f, -.30f), new(.95f, .16f), new(.70f, .36f), new(0, .50f)], 6).With(new PbrMaterial(new(.02f, .004f, .001f, 1), 0, 1, new(.80f, .17f, .025f)));

    /// <summary>Close the hands once around everything they hold.</summary>
    public static void Grips() { Limbs.Around(default, Vector3.UnitY, Vector3.UnitX); Limbs.Around(default, Vector3.UnitY, Vector3.UnitX, .0125f); new Limbs().Rods(new Scene(), Matrix4x4.Identity, new(.3f, -.1f, -.4f), new(-.3f, -.1f, -.4f), Scroll.Roll); }

    public static void Draw(Canvas canvas, ProjectGame game, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        var h = game.Hunter; float blend = canvas.Blend, time = canvas.Time;
        var c = Carry.Between(h.SwordBefore, h.Sword, blend);
        var g = h.Gait.Now; var b = h.Gait.Before;
        float way = float.Lerp(b.Way, g.Way, blend), pace = MathF.Min(1, float.Lerp(b.Pace, g.Pace, blend) / Hunter.Run), late = float.Lerp(b.Late, g.Late, blend), low = float.Lerp(b.Low, g.Low, blend), lean = float.Lerp(b.Lean, g.Lean, blend);
        var poise = Poise.Between(h.PoiseBefore, h.Poise, blend); float free = poise.Free, step = way * MathF.PI / (pace > .7f ? 1.35f : .85f), breath = MathF.Sin(time * 1.7f);
        // Breath, steps and turns.
        var move = new Vector3(.010f * pace * MathF.Sin(step) - late * .30f, .0035f * breath - .016f * pace * MathF.Abs(MathF.Sin(step)) - low * .25f - .05f * MathF.Abs(lean), .008f * pace * MathF.Cos(step * 2)) * free;
        var turn = new Vector3(-late * .9f + .012f * pace * MathF.Sin(step) + .10f * lean, .006f * MathF.Sin(time * 1.7f - .6f) - low * .8f, 0) * free;
        c = Carry.Upright(c with { Hilt = c.Hilt + move, Point = c.Point + turn });
        // Steel that meets a body shudders in the hands.
        if (h.Blows.Count > 0 && game.Tick - h.Blows[^1].Tick + canvas.Turns is >= 0 and < 16 and var since)
        {
            float shock = MathF.Exp(-since / 4) * (h.Blows[^1].Heavy ? 1.5f : 1), s = MathF.Sin(since * 2.4f) * shock; shock *= MathF.Min(1, since * .8f);
            c = Carry.Upright(new(c.Hilt + new Vector3(.004f * s, .003f * s, -.012f * shock), c.Point + new Vector3(0, .018f * s, 0) + c.Edge * (-.014f * s), c.Edge));
        }
        if (h.Act == Act.Stuck) c = Carry.Upright(c with { Hilt = c.Hilt + new Vector3(MathF.Sin(time * 67), MathF.Sin(time * 79), 0) * .0022f, Point = c.Point + new Vector3(MathF.Sin(time * 53), MathF.Cos(time * 61), 0) * .004f });
        // Cold hands shiver, in short fits.
        if (Pass.Cold.Seen(game, blend) is > .3f and var ice && h.Act != Act.Cut) { float fit = ice * (.35f + .65f * MathF.Pow(MathF.Abs(MathF.Sin(time * .83f)), 3)); c = Carry.Upright(c with { Hilt = c.Hilt + new Vector3(MathF.Sin(time * 58), MathF.Sin(time * 71), 0) * (.0011f * fit), Point = c.Point + new Vector3(MathF.Sin(time * 49), MathF.Cos(time * 63), 0) * (.0022f * fit) }); }
        // A blow that is held makes the hands tremble.
        if (h.Act == Act.Draw && h.Heavy) c = c with { Hilt = c.Hilt + new Vector3(MathF.Sin(time * 71), MathF.Sin(time * 83), 0) * .0014f };
        Limbs.Twist = Math.Clamp((.10f - c.Hilt.X) * 1.15f, -.45f, .55f); float lift = (1 - poise.Falls) * Math.Clamp((c.Hilt.Y + .06f) / .28f, 0, 1); Limbs.Shoulders = new(0, -.235f + .003f * breath + .10f * lift, .10f - .05f * MathF.Max(0, c.Hilt.Z - .5f) - .10f * lift);
        float high = Math.Clamp((c.Hilt.Y - .02f) / .16f, 0, 1); Limbs.Falls = poise.Falls; high *= high * (3 - 2 * high); Limbs.Over = high;
        // They go up a little higher than the rules have them, out of the picture, since nothing is hit up there.
        c = c with { Hilt = c.Hilt + new Vector3(0, .17f, -.12f) * high };
        Limbs.Wring = poise.Wring;
        Limbs.Time = time;
        // Who went under is wet to the shoulders, and hemp needs a minute and a half to dry.
        float since_ = time - _soaked.At; if (since_ is < 0 or > 1) since_ = 0; _soaked = (MathF.Max(0, h.Wet > .5f && h.Act is Act.Down or Act.Held or Act.Thrown ? 1 : _soaked.Wet - since_ / 90), time); if (h.Slippery > 0 && _soaked.Wet < .7f) _soaked.Wet = MathF.Min(.7f, _soaked.Wet + since_ / 20); Limbs.Wet = _soaked.Wet;
        Limbs.Cold = Pass.Cold.Seen(game, blend); Limbs.Blood = h.Blood; Limbs.Stained = h.Blood * .35f;
        var eyes = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -front.X, -front.Y, -front.Z, 0, eye.X, eye.Y, eye.Z, 1);
        // Somebody who reads has both hands on the scroll.
        var scroll = Words.Scroll; scroll.Move(game.Reading && game.Stage == Stage.Play, game.Leafed, time);
        if (scroll.Open > Scroll.Lift) { scroll.Draw(canvas, Limbs, eyes); return; }
        if (scroll.Seen) { float gone = scroll.Open / Scroll.Lift; c = c with { Hilt = c.Hilt + new Vector3(.05f, -.42f, .05f) * gone * gone }; }
        // The water needs both hands.
        if (SwimShape.Hands(canvas, game, Limbs, eyes) || RopeShape.Hands(canvas, game, Limbs, eye, eyes)) return;
        if (h.Bow.Out || h.Bow.Change > 0)
        {
            float t = MathF.Min(1, (h.Bow.Change + blend) / (Bow.Takes / 2f)); if (h.Bow.Out) { BowShape.Draw(canvas, Limbs, h, eyes, move, 0); return; }
            // The sword goes home, or comes from there.
            if (t >= 1) t = MathF.Max(0, 2 - (h.Bow.Change + blend) / (Bow.Takes / 2f)); c = c with { Hilt = c.Hilt + new Vector3(-.12f, -.50f, .05f) * t * t };
        }
        if (h.Hook.Out || h.Hook.Change > 0)
        {
            if (h.Hook.Out) { h.Hook.Draw(canvas, Limbs, move * .5f, eyes); return; }
            float t = MathF.Min(1, (h.Hook.Change + blend) / (Hook.Takes / 2f)); if (t >= 1) t = MathF.Max(0, 2 - (h.Hook.Change + blend) / (Hook.Takes / 2f)); c = c with { Hilt = c.Hilt + new Vector3(-.12f, -.50f, .05f) * t * t };
        }
        // Nobody kneels with a sword before a god.
        if (h.Seated && game.Running is Great.Offering) return;
        // Who sits at a meal has other things in the hands.
        if (Yokai.Otama.Of(game).Meal is { } meal && game.Running is Yokai.Otama && meal.Hands(canvas, Limbs, eyes)) return;
        // Who pulls on a rope or throws out water has no hand left for a sword.
        if (Haul.Draw(canvas, game, Limbs, eye, eyes)) return;
        // Who sits in the tea hut has hung the sword up outside.
        if (White.TeaHut.Holds(canvas, game, Limbs, eyes)) return;
        if (Mountain.Hall.Hands(canvas, game, Limbs, eyes) || Tale.Reading.Hands(canvas, game, Limbs, eyes) || Tale.Doors.Holds(canvas, game, Limbs, eyes)) return;
        // Who lies in a bed has the sword beside it.
        if (h.Seated && (h.Low < .6f || Hounds.Monkeys.Of(game).Sits || Hounds.Grave.Of(game).Sits)) return;
        Limbs.Inside = h.Inside; Limbs.Goes = h.Way == Way.Thrust ? 0 : h.Goes + .06f; Limbs.Sticks = h.Act == Act.Stuck; Limbs.Flesh = false;
        // The hunt knows a head only as a capsule. The steel is seen where the skin of the face really is, a little way in.
        if (poise.Flesh > 0 && h.Goes > 0 && h.Way != Way.Thrust && Skin(game, h, blend) is { } skin)
        {
            // The hands come from the right and a little from below, so that the steel crosses the face and does not run through it.
            var d = skin - eye; var at = new Vector3(Vector3.Dot(d, right), Vector3.Dot(d, up), Vector3.Dot(d, front)); const float Seen = .60f;
            float lies = poise.Flesh * Math.Clamp((at.Z - .15f) * 12, 0, 1) * Math.Clamp((1.5f - at.Z) * 5, 0, 1); lies *= lies * (3 - 2 * lies);
            if (lies > 0)
            {
                var to = -Vector3.Normalize(new Vector3(.86f, -.34f, 0) - Vector3.Normalize(at) * .50f); var hilt = at - to * Seen;
                // The arms reach only so far. What is further away has less of the blade in it.
                var arm = new Vector3(.16f, -.28f, 0); var from = hilt - arm; if (from.Length() > .62f) hilt = arm + Vector3.Normalize(from) * .62f; float far = Vector3.Distance(at, hilt);
                if (far > Strokes.Long - .06f) { hilt = at + (hilt - at) * ((Strokes.Long - .06f) / far); far = Strokes.Long - .06f; }
                c = Carry.Between(c, Carry.Upright(new(hilt, at - hilt, new(-.25f, -.35f, .90f))), lies); if (h.Inside) (Limbs.Goes, Limbs.Flesh) = (far + .05f, true);
            }
        }
        // In the air the steel goes out to the side, and at an edge it lies flat on the rock beside the other hand.
        if (h.Act == Act.Ready && Easing.Smooth(MathF.Max(float.Lerp(h.WindBefore, h.Wind, blend), Holds(h, blend))) is > 0 and var wind) c = Carry.Between(c, Carry.Upright(new(new Vector3(.40f, -.27f + .008f * MathF.Sin(time * 23), .40f), Vector3.Normalize(new Vector3(.62f, .16f + .02f * MathF.Sin(time * 17), .62f)), new(.3f, -.9f, .1f))), wind);
        Limbs.Off = float.Lerp(h.LooseBefore, h.Loose, blend);
        float thrown = game.Paper is { } paper ? paper.Ticks - 1 + blend : 99; _rod = default; Limbs.Hand = CharmShape.Hand(thrown) ?? Lantern(h, canvas, eye, right, up, front) ?? Wards(h, blend) ?? Wings(h, eye, right, up, front, blend, time) ?? Pass.Cold.Hand(game, blend, time);
        Limbs.Moon = Moonlit(game, h, c, eyes, blend); Limbs.Draw(canvas.Scene, c, eyes); Rodded(canvas.Scene, eyes); if (game.Paper is { } held) CharmShape.Hold(canvas.Scene, held.Name, thrown, eyes);
        if (h.Putting is >= 0 and var put) { float up1 = MathF.Min(1, (put + blend) / Strokes.Seeks); Limbs.Scabbard(canvas.Scene, Strokes.Home with { Hilt = Strokes.Home.Hilt - new Vector3(0, .30f * (1 - up1) * (1 - up1), 0) }, eyes); }
        Swept.Draw(canvas, h, move, eyes);
        if (h.SinceParry < 22) Sparks(canvas.Scene, Vector3.Transform(Eye(c.Hilt + c.Point * .42f), eyes), eyes, h.SinceParry + blend);
    }

    /// <summary>How much of a light close by your own hands take, 1 at most: less while the eye is wide open in the dark, so that they never burn out white.</summary>
    public static float Eased(Canvas canvas) => MathF.Min(1, MathF.Pow(2, 4.4f - (canvas.Scene.HdrExposure ?? 0)));
    /// <summary>Then what you hold belongs to its own layer alone, or the whole light would still find it.</summary>
    public static void Alone(Canvas canvas) { if (Eased(canvas) < 1) for (int i = 0; i < canvas.Scene.Batches.Count; i++) if (canvas.Scene.Batches[i] is { FirstPerson: true, Layers: 1 | Limbs.Layer } b) canvas.Scene.Batches[i] = b with { Layers = Limbs.Layer }; }

    /// <summary>At night the moon draws the edge of sleeve and steel, and the lantern shines back from the ground. Both are for your arms alone.</summary>
    public static void Light(Canvas canvas, ProjectGame game, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        float ease = Eased(canvas);
        // Nor does a lantern hang before the eyes of somebody in a bed or in the bath.
        if (game.Hunter.Seated && game.Hunter.Low < .6f) return;
        if (game.Reading || Words.Scroll.Seen) { Words.Scroll.Light(canvas, eye, right, up, front, game.Reading, game.Hour); return; }
        if (game.Hunter.Bow.Out)
        {
            // The bow stands in front of you, so the moon comes from the left and above, and the lantern from the hip.
            var bow = eye + front * .62f - up * .12f; canvas.Lights.Add(LocalLight.Point(bow - right * .62f + up * .60f - front * .10f, new Vector3(.50f, .68f, 1) * .038f * ease, 1.9f) with { Scatter = 0, Layers = Limbs.Layer });
            canvas.Lights.Add(LocalLight.Point(eye - up * .62f - right * .42f + front * .26f, new Vector3(1, .56f, .24f) * .026f * ease, 1.5f) with { Scatter = 0, Layers = Limbs.Layer }); return;
        }
        if (game.Hunter.Hook.Out)
        {
            // The hands are far apart on the pole, so the moon stands high over both.
            var pole = eye + front * .55f - up * .20f; canvas.Lights.Add(LocalLight.Point(pole - right * .30f + up * .85f, new Vector3(.50f, .68f, 1) * .048f * ease, 1.9f) with { Scatter = 0, Specular = .30f, Layers = Limbs.Layer }); return;
        }
        var h = Carry.Between(game.Hunter.SwordBefore, game.Hunter.Sword, canvas.Blend).Hilt; var hands = eye + right * h.X + up * h.Y + front * h.Z;
        canvas.Lights.Add(LocalLight.Point(hands + up * .42f + front * .34f + right * Math.Clamp(h.X * -5, -.30f, .30f), new Vector3(.50f, .68f, 1) * .024f * ease, 1.3f) with { Scatter = 0, Specular = .30f, Layers = Limbs.Layer });
        // Steel on steel lights up who stands before you, for as long as a spark lives.
        if (game.Hunter.SinceParry < 16) { float age_ = game.Hunter.SinceParry + canvas.Blend; canvas.Lights.Add(LocalLight.Point(hands + front * .30f + up * .22f, new Vector3(1, .74f, .46f) * (.075f * MathF.Exp(-age_ / 4.5f)), 6.5f) with { Scatter = .15f }); }
        // The moment of contact flashes: light runs from the steel over the hair, the wound and what flies out of it.
        if (game.Hunter.Blows.Count > 0 && game.Hunter.Blows[^1] is { } blow && (game.Tick - blow.Tick + canvas.Turns) is >= 0 and < 26 and var age)
            {
                // It stands nearer to you than to the wound, or it would shine inside a large head and light the teeth from behind.
                float off = Math.Clamp(Vector3.Distance(eye, blow.At) - .22f, .34f, .95f); canvas.Lights.Add(LocalLight.Point(blow.At + Vector3.Normalize(eye - blow.At) * off + up * .10f, new Vector3(1, .72f, .48f) * (off * off / .1156f * (blow.Heavy ? .017f : .011f) * Great.SatoriFight.Pale(game)) * MathF.Exp(-age / 9), 1.6f) with { Scatter = 0 });
            }
        canvas.Lights.Add(LocalLight.Point(hands - up * .34f - front * .12f - right * .34f, new Vector3(1, .56f, .24f) * .014f * ease, 1.0f) with { Scatter = 0, Layers = Limbs.Layer });
    }

    // On your back the left hand comes up between you and it, and then it pushes you off the ground.
    private static (Vector3, Quaternion, float[], float)? Wards(Hunter h, float blend)
    {
        if (h.Act != Act.Thrown) return null; float t = h.Ticks - 1 + blend; float S(float a, float b) { float k = Math.Clamp((t - a) / (b - a), 0, 1); return k * k * (3 - 2 * k); }
        float comes = S(4, 16), pushes = S(Hunter.Flies + Hunter.Lies - 10, Hunter.Flies + Hunter.Lies + 4), goes = S(Hunter.Flies + Hunter.Lies + 14, Hunter.Flies + Hunter.Lies + Hunter.Rises), shakes = MathF.Sin(t * .9f) * .004f;
        var at = Vector3.Lerp(new(.17f + shakes, -.07f, -.46f), new(.30f, -.40f, -.36f), pushes); var turn = Quaternion.Slerp(Limbs.Facing(new(-.22f, .92f, -.30f), new(.15f, .30f, 1)), Limbs.Facing(new(-.25f, -.10f, -1), new(.1f, 1, -.1f)), pushes);
        return (at, turn, Curls.Of("open"), comes * (1 - goes));
    }

    private static float Holds(Hunter h, float blend) => h.Pulled(blend) is >= 0 and var t ? MathF.Min(1, t * 6) * Math.Clamp((1 - t) * 4, 0, 1) : 0;
    /// <summary>The left hand in the leap: out to the side like the tip of a wing, and at an edge on the rock, until you stand on it.</summary>
    private static (Vector3, Quaternion, float[], float)? Wings(Hunter h, Vector3 eye, Vector3 right, Vector3 up, Vector3 front, float blend, float time)
    {
        float wind = Easing.Smooth(float.Lerp(h.WindBefore, h.Wind, blend)), holds = Holds(h, blend); if (wind <= .01f && holds <= .01f) return null;
        var at = new Vector3(.40f, -.20f + .012f * MathF.Sin(time * 19), -.52f); var turn = Limbs.Facing(new(.62f, .16f, -.76f), new(.05f, 1, .20f));
        if (holds > 0) { var d = h.Lip - front * .10f - eye; var on = new Vector3(Math.Clamp(-Vector3.Dot(d, right) + .13f, -.05f, .30f), Math.Clamp(Vector3.Dot(d, up) + .03f, -.42f, .22f), -Math.Clamp(Vector3.Dot(d, front), .34f, .56f)); at = Vector3.Lerp(at, on, holds); turn = Quaternion.Slerp(turn, Limbs.Facing(new(-.10f, .06f, -1), new(0, 1, .15f)), holds); }
        return (at, turn, Curls.Of("open"), MathF.Max(wind, holds));
    }

    // The lantern hangs from a stick as long as a forearm. The left hand holds it low, and swings it like a rod when it throws.
    private const float Stick = .40f; private static Vector3 _hook = new(.30f, -.14f, -.84f);
    private static readonly Mesh Rod = Rods(), Tip = Solid.Sphere(.0062f, 12, 8).With(new PbrMaterial(new(.05f, .042f, .036f, 1), .8f, .45f));
    private static Mesh Rods() { var points = new List<Vector2>(); for (int i = 0; i <= 40; i++) { float t = i / 40f, knot = MathF.Exp(-MathF.Pow((t * 4 % 1 - .5f) * 22, 2)); points.Add(new(.0088f - .0030f * t + .0011f * knot, t * (Stick + .07f) - .07f)); } points.Insert(0, new(0, -.07f)); points.Add(new(0, Stick)); return Solid.Turned([.. points], 14).With(new PbrMaterial(new(.19f, .115f, .052f, 1), 0, .42f)); }
    private static (Vector3, Quaternion, float[], float)? Lantern(Hunter h, Canvas canvas, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        float lifts = float.Lerp(h.LiftsBefore, h.Lifts, canvas.Blend); if (lifts <= 0) return null; var lamp = h.Lamp; float free = lifts * lifts * (3 - 2 * lifts), swing = 0;
        if (lamp.Where == LampAt.Hand || lamp.Where == LampAt.Hip && lamp.Held > 0) { var d = canvas.Between(lamp.Before, lamp.At) - eye; _hook = new(-Vector3.Dot(d, right), Vector3.Dot(d, up), -Vector3.Dot(d, front)); }
        else if (lamp.Where == LampAt.Thrown) swing = MathF.Min(1, (lamp.Since + canvas.Blend) / 9);
        // The rod follows through, down across the body.
        float ease = 1 - (1 - swing) * (1 - swing); var hook = Vector3.Lerp(_hook, new(.10f, -.40f, -.74f), ease); var elbow = new Vector3(.38f, -.52f, -.12f); var way = Vector3.Normalize(hook - elbow);
        var grip = hook - way * Stick; var (at, turn, curl) = Limbs.Around(grip, way, new(.85f, .45f, .30f)); _rod = (grip, way, free); return (at, turn, curl, free);
    }
    private static (Vector3 Grip, Vector3 Way, float Free) _rod;
    private static void Rodded(Scene scene, in Matrix4x4 eyes)
    {
        if (_rod.Free < .5f) return; var way = new Vector3(-_rod.Way.X, _rod.Way.Y, _rod.Way.Z); var grip = new Vector3(-_rod.Grip.X, _rod.Grip.Y, _rod.Grip.Z) - new Vector3(0, (1 - _rod.Free) * .5f, 0); var at = Canvas.Upright(way) * Matrix4x4.CreateTranslation(grip) * eyes;
        scene.Batches.Add(new(Rod, [new(at, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = "rod" }); scene.Batches.Add(new(Tip, [new(Matrix4x4.CreateTranslation(0, Stick, 0) * at, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = "rod-tip" });
    }

    /// <summary>Where the blade opened the bare face of the ape, on the skin as it is drawn.</summary>
    private static Vector3? Skin(ProjectGame game, Hunter h, float blend)
    {
        if (!game.Ape.Here || h.Blows is not [.., { } blow]) return null; var motion = game.Ape.Motion;
        // The nearest one, chosen once for each blow. While the head turns another one may come nearer, and the steel must not leap to it.
        if (_wound.Blow != blow.Tick || _wound.Cut is { } old && !motion.Cuts.Contains(old))
        {
            _wound = (blow.Tick, null); float near = .80f;
            foreach (var cut in motion.Cuts) { if (cut.Bone != Great.ApeBones.Skull) continue; var b = cut.Now(motion.Now, default); float far = Vector3.Distance(new(b.X, b.Y, b.Z), blow.At); if (far < near) (near, _wound.Cut) = (far, cut); }
        }
        if (_wound.Cut is not { } it) return null; var (was, now) = (it.Now(motion.Was, default), it.Now(motion.Now, default)); return Vector3.Lerp(new(was.X, was.Y, was.Z), new(now.X, now.Y, now.Z), blend);
    }
    private static (long Blow, Great.ApeMotion.Gash? Cut) _wound;
    /// <summary>The head follows a blow a little.</summary>
    public static float Roll(Hunter h, float blend)
    {
        return float.Lerp(h.PoiseBefore.Roll, h.Poise.Roll, blend) * .020f + float.Lerp(h.Gait.Before.Lean, h.Gait.Now.Lean, blend) * .035f;
    }
    // At night, and as long as no lamp of your own burns, the moon runs along the edge of a blade that is raised. When it turns, the bright place runs with it.
    private static readonly Vector3 High = Vector3.Normalize(new(-.45f, .72f, -.52f));
    private static (float, float) Moonlit(ProjectGame game, Hunter h, in Carry c, in Matrix4x4 eyes, float blend)
    {
        float dark = Math.Clamp(MathF.Max(6.2f - game.Hour, game.Hour - 18.4f) * 1.5f, 0, 1), up = Math.Clamp((c.Point.Y + .05f) * 4, 0, 1); if (h.Act is Act.Cut or Act.Draw || h.Guarding) up = 1; if (dark * up <= 0) return default;
        var blade = Vector3.Normalize(Vector3.TransformNormal(Eye(c.Point), eyes)); var edge = Vector3.Normalize(Vector3.TransformNormal(Eye(c.Edge), eyes));
        return (dark * up * (h.Lamp.Lit && h.Lamp.Yours ? .25f : 1), .5f + 1.1f * Vector3.Dot(blade, High) - .5f * Vector3.Dot(edge, High));
    }
    private static Vector3 Eye(Vector3 v) => new(v.X, v.Y, -v.Z);

    // Iron on steel, in strokes of a loaded brush: first a star of short broad ones around the place, then a few that fly on arcs of their own and grow thin.
    private static void Sparks(Scene scene, Vector3 at, in Matrix4x4 eyes, float age)
    {
        var bright = new List<Instance>(); var dark = new List<Instance>(); float t = age / 60; const float Air = 7, Down = 9;
        static float A(int i, float k) => MathF.Abs(MathF.Sin(i * 12.9898f + k * 78.233f) * 43758.547f) % 1;
        void Stroke(List<Instance> to, Vector3 a, Vector3 b, float thick) { var d = a - b; float l = d.Length(); if (l > .0004f && thick > .0002f) to.Add(new(Matrix4x4.CreateScale(thick, l, thick) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((a + b) / 2), Vector4.One)); }
        for (int i = 0; i < 9 && age < 7; i++)
        {
            float turn = (i + .6f * A(i, 9)) * MathF.Tau / 9, k = age / 7, long_ = .05f + .13f * A(i, 7); var way = Vector3.TransformNormal(new Vector3(MathF.Cos(turn), MathF.Sin(turn), .3f * (A(i, 8) - .5f)), eyes); float outer = long_ * (1 - (1 - k) * (1 - k) * .7f), inner = long_ * (.10f + .90f * k * k);
            Stroke(i % 3 == 2 ? dark : bright, at + way * outer, at + way * inner, .0085f * (1 - k) * (.6f + .7f * A(i, 6)));
        }
        for (int i = 0; i < 13; i++)
        {
            float life = .11f + .20f * A(i, 1); if (t > life) continue;
            var way = Vector3.TransformNormal(new Vector3(A(i, 2) * 2 - 1.2f, A(i, 3) * 1.6f - .3f, -(A(i, 4) * 1.4f - .4f)), eyes) * (1.5f + 6 * A(i, 5) * A(i, 5)); var from = at;
            Vector3 At(float s) => from + way * ((1 - MathF.Exp(-Air * s)) / Air) - Vector3.UnitY * (Down * s * s);
            Stroke(t > life * .55f ? dark : bright, At(t), At(MathF.Max(0, t - .024f)), .0044f * (1 - t / life) * (.6f + .8f * A(i, 6)) + .0008f);
        }
        if (bright.Count > 0) scene.Batches.Add(new(Spark, [.. bright]) { FirstPerson = true, Id = "sparks", Passes = RenderPass.Color }); if (dark.Count > 0) scene.Batches.Add(new(Ember, [.. dark]) { FirstPerson = true, Id = "embers", Passes = RenderPass.Color });
    }
}
