using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>Your arms and the sword between them, as you see them. The sword is where the rules have it, and everything here that moves it more rests while it cuts.</summary>
internal static class Arms
{
    private static readonly Limbs Limbs = new();
    private static readonly Mesh Spark = Solid.Box(new(1)).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(6.5f, 4.8f, 2.6f)));

    public static void Draw(Canvas canvas, ProjectGame game, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        var h = game.Hunter; float blend = canvas.Blend, time = canvas.Time;
        var c = Carry.Between(h.SwordBefore, h.Sword, blend);
        var g = h.Gait.Now; var b = h.Gait.Before;
        float way = float.Lerp(b.Way, g.Way, blend), pace = MathF.Min(1, float.Lerp(b.Pace, g.Pace, blend) / Hunter.Run), late = float.Lerp(b.Late, g.Late, blend), low = float.Lerp(b.Low, g.Low, blend), lean = float.Lerp(b.Lean, g.Lean, blend);
        float free = Free(h, blend), step = way * MathF.PI / (pace > .7f ? 1.35f : .85f), breath = MathF.Sin(time * 1.7f);
        // Breath, steps and turns.
        var move = new Vector3(.010f * pace * MathF.Sin(step) - late * .30f, .0035f * breath - .016f * pace * MathF.Abs(MathF.Sin(step)) - low * .25f - .05f * MathF.Abs(lean), .008f * pace * MathF.Cos(step * 2)) * free;
        var turn = new Vector3(-late * .9f + .012f * pace * MathF.Sin(step) + .10f * lean, .006f * MathF.Sin(time * 1.7f - .6f) - low * .8f, 0) * free;
        c = Carry.Upright(c with { Hilt = c.Hilt + move, Point = c.Point + turn });
        // Steel that meets a body shudders in the hands.
        if (h.Blows.Count > 0 && game.Tick - h.Blows[^1].Tick + blend is >= 0 and < 16 and var since)
        {
            float shock = MathF.Exp(-since / 4) * (h.Blows[^1].Heavy ? 1.5f : 1), s = MathF.Sin(since * 2.4f) * shock;
            c = Carry.Upright(new(c.Hilt + new Vector3(.004f * s, .003f * s, -.012f * shock), c.Point + new Vector3(0, .018f * s, 0) + c.Edge * (-.014f * s), c.Edge));
        }
        if (h.Act == Act.Stuck) c = Carry.Upright(c with { Hilt = c.Hilt + new Vector3(MathF.Sin(time * 67), MathF.Sin(time * 79), 0) * .0022f, Point = c.Point + new Vector3(MathF.Sin(time * 53), MathF.Cos(time * 61), 0) * .004f });
        // A blow that is held makes the hands tremble.
        if (h.Act == Act.Draw && h.Heavy) c = c with { Hilt = c.Hilt + new Vector3(MathF.Sin(time * 71), MathF.Sin(time * 83), 0) * .0014f };
        Limbs.Twist = Math.Clamp((.10f - c.Hilt.X) * 1.15f, -.45f, .55f); float lift = Math.Clamp((c.Hilt.Y + .06f) / .28f, 0, 1); Limbs.Shoulders = new(0, -.235f + .003f * breath + .10f * lift, .10f - .05f * MathF.Max(0, c.Hilt.Z - .5f) - .10f * lift);
        Limbs.Wring = h.Act is Act.Cut or Act.Stuck || h.Guarding || h.SinceParry < 12 ? 1 : h.Act is Act.Draw ? .8f : .25f;
        Limbs.Blood = h.Blood; Limbs.Stained = h.Blood * .35f;
        var eyes = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -front.X, -front.Y, -front.Z, 0, eye.X, eye.Y, eye.Z, 1);
        // Somebody who reads has both hands on the scroll.
        var scroll = Words.Scroll; scroll.Move(game.Reading && game.Stage == Stage.Play, game.Leafed, time);
        if (scroll.Open > Scroll.Lift) { scroll.Draw(canvas, Limbs, eyes); return; }
        if (scroll.Seen) { float gone = scroll.Open / Scroll.Lift; c = c with { Hilt = c.Hilt + new Vector3(.05f, -.42f, .05f) * gone * gone }; }
        Limbs.Inside = h.Inside; Limbs.Sticks = h.Act == Act.Stuck;
        Limbs.Off = h.Act is Act.Ready && !h.Guarding ? float.Lerp(h.LooseBefore, h.Loose, blend) : 0;
        float thrown = game.Paper is { } paper ? paper.Ticks - 1 + blend : 99; Limbs.Hand = CharmShape.Hand(thrown) ?? Lantern(h, canvas, eye, right, up, front);
        Limbs.Draw(canvas.Scene, c, eyes); if (game.Paper is { } held) CharmShape.Hold(canvas.Scene, held.Name, thrown, eyes);
        if (h.Putting is >= 0 and var put) { float up1 = MathF.Min(1, (put + blend) / Strokes.Seeks); Limbs.Scabbard(canvas.Scene, Strokes.Home with { Hilt = Strokes.Home.Hilt - new Vector3(0, .30f * (1 - up1) * (1 - up1), 0) }, eyes); }
        if (h.SinceParry < 22) Sparks(canvas.Scene, Vector3.Transform(Eye(c.Hilt + c.Point * .42f), eyes), eyes, h.SinceParry + blend);
    }

    /// <summary>At night the moon draws the edge of sleeve and steel, and the lantern shines back from the ground. Both are for your arms alone.</summary>
    public static void Light(Canvas canvas, ProjectGame game, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        if (game.Reading || Words.Scroll.Seen) { Words.Scroll.Light(canvas, eye, right, up, front, game.Reading, game.Hour); return; }
        var h = game.Hunter.Sword.Hilt; var hands = eye + right * h.X + up * h.Y + front * h.Z;
        canvas.Lights.Add(LocalLight.Point(hands + up * .42f + front * .34f + right * (h.X > 0 ? -.30f : .30f), new Vector3(.50f, .68f, 1) * .055f, 1.3f) with { Scatter = 0, Layers = Limbs.Layer });
        canvas.Lights.Add(LocalLight.Point(hands - up * .34f - front * .12f - right * .34f, new Vector3(1, .56f, .24f) * .030f, 1.0f) with { Scatter = 0, Layers = Limbs.Layer });
    }

    // The left hand closes around the handle of the lantern, wherever the rules have it, and swings through when it has thrown it.
    private static readonly float[] Handle = Curls.Of("handle");
    private static (Vector3, Quaternion, float[], float)? Lantern(Hunter h, Canvas canvas, Vector3 eye, Vector3 right, Vector3 up, Vector3 front)
    {
        float lifts = float.Lerp(h.LiftsBefore, h.Lifts, canvas.Blend); if (lifts <= 0) return null; var lamp = h.Lamp; float free = lifts * lifts * (3 - 2 * lifts);
        if (lamp.Where == LampAt.Hand || lamp.Where == LampAt.Hip && lamp.Held > 0)
        {
            var d = canvas.Between(lamp.Before, lamp.At) - eye; var at = new Vector3(-Vector3.Dot(d, right), Vector3.Dot(d, up), -Vector3.Dot(d, front)); float back = Math.Clamp((lamp.Winds + canvas.Blend) / 6, 0, 1) * (lamp.Winds > 0 ? 1 : 0);
            _held = at + new Vector3(0, .012f, 0); _turned = Limbs.Facing(Vector3.Lerp(new(-.35f, .10f, -.93f), new(-.10f, .75f, -.60f), back), Vector3.Lerp(new(.10f, .98f, .15f), new(.10f, .55f, .85f), back));
            return (_held, _turned, Handle, free);
        }
        if (lamp.Where == LampAt.Thrown)
        {
            // Open fingers follow it.
            float t = MathF.Min(1, (lamp.Since + canvas.Blend) / 9), ease = 1 - (1 - t) * (1 - t); return (Vector3.Lerp(_held, new(.02f, -.20f, -.62f), ease), Quaternion.Slerp(_turned, Limbs.Facing(new(-.25f, -.45f, -.85f), new(.1f, .85f, -.45f)), ease), Curls.Of("open"), free);
        }
        // Back to the grip, below the picture.
        return (Vector3.Lerp(new(-.02f, -.40f, -.36f), _held, free * .6f), _turned, Handle, free);
    }
    private static Vector3 _held = new(.30f, 0, -.62f); private static Quaternion _turned = Quaternion.Identity;

    /// <summary>How much of what only the picture does is shown: nothing while the blade cuts.</summary>
    private static float Free(Hunter h, float blend) => h.Act switch { Act.Cut or Act.Down or Act.Stuck => 0, Act.Draw => MathF.Max(0, 1 - (h.Ticks + blend) / 6), Act.Recover => MathF.Min(1, (h.Ticks + blend) / 16), _ => 1 };

    /// <summary>The head follows a blow a little.</summary>
    public static float Roll(Hunter h, float blend)
    {
        float side = h.Way switch { Way.Right => 1, Way.Left => -1, _ => 0 } * (h.Heavy ? 1.6f : 1), t = h.Ticks + blend;
        float cut = h.Act switch { Act.Draw => -.35f * MathF.Min(1, t / 9), Act.Cut => -.35f + 1.35f * MathF.Min(1, t / 7), Act.Recover => MathF.Exp(-t / 5), _ => 0 };
        return side * cut * .020f + float.Lerp(h.Gait.Before.Lean, h.Gait.Now.Lean, blend) * .035f;
    }
    private static Vector3 Eye(Vector3 v) => new(v.X, v.Y, -v.Z);

    // Iron on steel. Every spark flies on its own arc, and is as long as it is quick.
    private static void Sparks(Scene scene, Vector3 at, in Matrix4x4 eyes, float age)
    {
        var all = new List<Instance>(); float t = age / 60; const float Air = 7, Down = 9;
        for (int i = 0; i < 26; i++)
        {
            float A(float k) => MathF.Abs(MathF.Sin(i * 12.9898f + k * 78.233f) * 43758.547f) % 1;
            float life = .07f + .14f * A(1); if (t > life) continue;
            var way = Vector3.TransformNormal(new Vector3(A(2) * 2 - 1.2f, A(3) * 1.6f - .3f, -(A(4) * 1.4f - .4f)), eyes) * (1.5f + 8 * A(5) * A(5)); var from = at;
            Vector3 At(float s) => from + way * ((1 - MathF.Exp(-Air * s)) / Air) - Vector3.UnitY * (Down * s * s);
            // A trail of three pieces, so that it bends as it falls.
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = At(MathF.Max(0, t - .007f * k)), b = At(MathF.Max(0, t - .007f * (k + 1))); var d = a - b; float l = d.Length(); if (l < .0004f) continue;
                float thin = .00105f * (1 - t / life) * (1 - .28f * k) + .00018f; all.Add(new(Matrix4x4.CreateScale(thin, l * 1.04f, thin) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((a + b) / 2), Vector4.One));
            }
        }
        if (all.Count > 0) scene.Batches.Add(new(Spark, [.. all]) { FirstPerson = true });
    }
}
