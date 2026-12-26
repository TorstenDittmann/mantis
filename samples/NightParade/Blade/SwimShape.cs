using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>What one sees of oneself in deep water: both arms in their stroke, the breath that goes up in bubbles, and the small things that hang in the water and show that one moves. It follows the ticks and changes nothing.</summary>
internal sealed class SwimShape
{
    private static readonly ConditionalWeakTable<ProjectGame, SwimShape> All = [];
    private static Mesh Bubble => field ??= Solid.Sphere(1, 10, 7).With(new PbrMaterial(new(.34f, .42f, .40f, 1), 0, .05f));
    private static Mesh Mote => field ??= Solid.Sphere(1, 5, 4).With(new PbrMaterial(new(.30f, .28f, .16f, 1), 0, .9f));
    public static IEnumerable<Mesh> Meshes => [Bubble, Mote];

    private struct Air { public Vector3 At, Before, Way; public float Size, Turn; }
    private readonly List<Air> _air = []; private long _tick = -1; private int _seed; private bool _under;
    private float Dice() => (SeededNoise.Hash(_seed++, 77, 5) & 0xffff) / 65535f;

    // ---------------------------------------------------------------- the arms

    /// <summary>One stroke of the right hand before the eyes, X to the right and Z towards one: together under the chin, far ahead, out to the side, and in again low.</summary>
    private static readonly (float T, Vector3 At, Vector3 Fingers, Vector3 Back)[] Path =
    [
        (0, new(.085f, -.215f, -.30f), new(-.22f, .22f, -1), new(.45f, .85f, .20f)),
        (.32f, new(.075f, -.105f, -.60f), new(.02f, .06f, -1), new(.10f, 1, .05f)),
        (.52f, new(.40f, -.095f, -.50f), new(.62f, .10f, -.78f), new(-.45f, .62f, -.64f)),
        (.72f, new(.40f, -.29f, -.22f), new(.45f, -.35f, -.80f), new(.10f, .75f, -.65f)),
        (1, new(.085f, -.215f, -.30f), new(-.22f, .22f, -1), new(.45f, .85f, .20f)),
    ];
    private static Vector3 Through(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    private static (Vector3 At, Vector3 Fingers, Vector3 Back) Reach(float t)
    {
        int i = 0; while (i < 3 && t > Path[i + 1].T) i++; int n = Path.Length - 1; float u = Math.Clamp((t - Path[i].T) / (Path[i + 1].T - Path[i].T), 0, 1); var (a, b, c, d) = (Path[(i + n - 1) % n], Path[i], Path[i + 1], Path[(i + 2) % n]);
        return (Vector3.Lerp(Through(a.At, b.At, c.At, d.At, u), Vector3.Lerp(b.At, c.At, u), .25f), Vector3.Lerp(b.Fingers, c.Fingers, Easing.Smooth(u)), Vector3.Lerp(b.Back, c.Back, Easing.Smooth(u)));
    }

    /// <summary>True when the water has both hands, and then they are drawn.</summary>
    public static bool Hands(Canvas canvas, ProjectGame w, Limbs limbs, in Matrix4x4 eyes)
    {
        var h = w.Hunter; float free = Easing.Smooth(float.Lerp(h.ArmsBefore, h.Arms_, canvas.Blend)); if (free <= .01f) return false; float time = canvas.Time, from = h.StrokeBefore, to = h.Stroke; if (to < from - .5f) to += 1; float t = float.Lerp(from, to, canvas.Blend); t -= MathF.Floor(t);
        // Whoever only hangs in the water holds the hands open before the breast, and they go a little with it.
        float rests = h.Stroke == 0 && h.StrokeBefore == 0 ? 1 : 1 - Math.Clamp(MathF.Min(t, 1 - t) / .10f, 0, 1); rests = Easing.Smooth(rests) * (h.Stroke == 0 ? 1 : .35f); var (at, fingers, back) = Reach(t); var low = new Vector3(0, -.45f * (1 - free), .10f * (1 - free));
        void Take(bool left)
        {
            float s = left ? 1.7f : 0; var hangs = new Vector3(.23f + .025f * MathF.Sin(time * 1.1f + s), -.235f + .02f * MathF.Sin(time * 1.4f + s), -.44f); var on = Vector3.Lerp(at, hangs, rests) + low + new Vector3(0, left ? .006f : 0, left ? .012f : 0);
            var turn = Limbs.Facing(Vector3.Normalize(Vector3.Lerp(fingers, new(-.25f, .22f + .06f * MathF.Sin(time * 1.2f + s), -1), rests)), Vector3.Normalize(Vector3.Lerp(back, new(.25f, .95f, .1f), rests)));
            var flat = Curls.Of("flat"); var loose = Curls.Of("loose"); float soft = .22f + .45f * rests + .25f * Easing.Smooth(Math.Clamp((t - .74f) / .12f, 0, 1)); var curl = new float[flat.Length]; for (int i = 0; i < curl.Length; i++) curl[i] = float.Lerp(flat[i], loose[i], MathF.Min(1, soft));
            if (left) limbs.Hand = (on, turn, curl, 1); else limbs.Right = (on, turn, curl, 1);
        }
        Take(false); Take(true); limbs.Bare = true; (limbs.Twist, limbs.Wide, limbs.Wring, limbs.Off, limbs.Over, limbs.Falls) = (0, .20f, 0, 0, 0, 0); limbs.Inside = limbs.Sticks = false; limbs.Shoulders = new Vector3(0, -.43f, .16f) + low; limbs.Wet = 1;
        limbs.Draw(canvas.Scene, Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }

    // ---------------------------------------------------------------- what hangs in the water

    private void Let(Vector3 at, Vector3 way, int many, float wide, float size)
    {
        for (int i = 0; i < many && _air.Count < 520; i++) { var off = new Vector3(Dice() - .5f, Dice() - .5f, Dice() - .5f) * 2 * wide; float s = size * (.25f + Dice() * Dice() * 1.1f); _air.Add(new() { At = at + off, Before = at + off, Way = way + off * .020f, Size = s, Turn = Dice() * MathF.Tau }); }
    }
    private void Step(Hunter h)
    {
        var mouth = h.Eyes + h.Sight * .16f - new Vector3(0, .13f, 0); bool under = h.Under;
        // Whoever goes in takes air down in the sleeves, and it comes out all at once.
        if (under && !_under) { Let(h.Eyes + h.Sight * .45f, new(0, -.010f, 0), 320, .42f, .0085f); } _under = under;
        if (under)
        {
            long t = h.Dives; if (t % 150 is >= 0 and < 22 && t > 60 && t % 2 == 0) Let(mouth, h.Sight * .012f, 2, .03f, .009f); if (h.Choke > .5f && t % 9 == 0) Let(mouth, h.Sight * .02f, 5, .04f, .010f);
            if (h.Stroke is > .36f and < .70f && t % 3 == 0) { var side = Exact.Right(h.Ahead); Let(h.Eyes + h.Sight * .45f + side * ((t / 3 % 2 == 0 ? 1 : -1) * .36f) - new Vector3(0, .12f, 0), h.Sight * -.004f, 1, .05f, .005f); }
        }
        for (int i = _air.Count - 1; i >= 0; i--)
        {
            var b = _air[i]; b.Before = b.At; b.Turn += .21f; float up = .0035f + .30f * MathF.Sqrt(b.Size) * .10f; b.Way = Vector3.Lerp(b.Way, new(.0012f * MathF.Sin(b.Turn), up, .0012f * MathF.Cos(b.Turn * 1.3f)), .06f); b.At += b.Way; if (b.At.Y > h.Surface - .01f) _air.RemoveAt(i); else _air[i] = b;
        }
    }

    private static readonly Vector3 Box = new(3.4f, 2.2f, 3.4f); private const int Motes = 420;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var h = w.Hunter; if (!h.Swims && h.Rose > 240) return; var n = All.GetValue(w, _ => new()); if (n._tick < 0 || w.Tick < n._tick || w.Tick > n._tick + 8) { n._tick = w.Tick - 1; n._air.Clear(); } for (; n._tick < w.Tick; n._tick++) n.Step(h);
        if (n._air.Count > 0) canvas.Scene.Batches.Add(new(Bubble, [.. n._air.Select(b => { float s = b.Size * .5f, wobble = 1 + .22f * MathF.Sin(b.Turn * 2); return new Instance(Matrix4x4.CreateScale(s * wobble, s * (b.Size > .008f ? .72f : 1), s * wobble) * Matrix4x4.CreateTranslation(Vector3.Lerp(b.Before, b.At, canvas.Blend)), Vector4.One); })]) { Id = "breath", Passes = RenderPass.Color });
        if (canvas.Eye.Y >= h.Surface) return; var all = new List<Instance>(Motes); var eye = canvas.Eye; float time = canvas.Time;
        for (int i = 0; i < Motes; i++)
        {
            float R(int k) => (SeededNoise.Hash(i, 913, k) & 0xffff) / 65535f; var at = new Vector3(R(1), R(2), R(3)) * Box + new Vector3(.05f * MathF.Sin(time * .3f + 9 * R(4)), -.012f * time, .05f * MathF.Cos(time * .23f + 9 * R(5))); var d = at - eye; d -= new Vector3(MathF.Round(d.X / Box.X) * Box.X, MathF.Round(d.Y / Box.Y) * Box.Y, MathF.Round(d.Z / Box.Z) * Box.Z);
            float far = d.Length(); if (far < .22f || eye.Y + d.Y > h.Surface - .02f || Vector3.Dot(d, canvas.Front) < 0) continue; float s = (.0010f + .0016f * R(6) * R(7)) * Math.Clamp((far - .22f) * 3, 0, 1) * Math.Clamp((1.7f - far) * 3, 0, 1) * (.7f + .5f * far); if (s > .0002f) all.Add(new(Matrix4x4.CreateScale(s * (1 + R(8)), s, s) * Matrix4x4.CreateRotationY(time * .4f + 9 * R(9)) * Matrix4x4.CreateTranslation(eye + d), Vector4.One));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Mote, [.. all]) { Id = "silt", Passes = RenderPass.Color });
    }

    private static Mesh Dome => field ??= Vault();
    private static Mesh Vault()
    {
        const int Around = 32, Rows = 12; var v = new List<Vertex>(); var f = new List<uint>();
        for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Around; i++) { float a = i * MathF.Tau / Around, b = MathF.PI * .54f * j / Rows; var d = new Vector3(MathF.Sin(a) * MathF.Sin(b), MathF.Cos(b), MathF.Cos(a) * MathF.Sin(b)); v.Add(new(d, -d, Vector4.One, default)); }
        for (uint j = 0; j < Rows; j++) for (uint i = 0; i < Around; i++) { uint a = j * (Around + 1) + i, b = a + Around + 1; f.AddRange([a, a + 1, b, a + 1, b + 1, b, a, b, a + 1, a + 1, b, b + 1]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One) };
    }
    /// <summary>
    /// Called when the air is in the picture. The engine lays sky and haze over the finished picture, and so over the water in front of the eyes. Down there is no air, and the sky one sees through the surface is a vault behind the nearest trees.
    /// </summary>
    public static void Sky(Canvas canvas, ProjectGame w)
    {
        if (!w.Hunter.Under || canvas.Eye.Y >= w.Hunter.Surface) return; var scene = canvas.Scene; if (scene.Atmosphere is { } air) scene.Atmosphere = air with { Density = 0, Clouds = null, Mist = null, Volumes = [], Distance = 60 };
        scene.Weather = null; float stops = scene.HdrExposure ?? 0, light = .9f * MathF.Pow(2, -stops) * (Skies.Air.Dark(w) ? .10f : 1); canvas.Scene.Batches.Add(new(Dome, [new(Matrix4x4.CreateScale(70) * Matrix4x4.CreateTranslation(canvas.Eye), new(light * .80f, light * .92f, light, 1))]) { Id = "sky-from-below", Passes = RenderPass.Color, Layers = Shades.Fine });
        scene.HdrExposure = stops + .9f * w.Hunter.Used;
    }

    /// <summary>What a water looks like once the eyes are in it. From above one sees only mud or sky, and from within one sees as far as one has got used to it.</summary>
    public static WaterLook Below(ProjectGame w, in WaterLook above)
    {
        float used = MathF.Round(w.Hunter.Used * 24) / 24; used = 1 - (1 - used) * (1 - used); float far = float.Lerp(1.5f, Blade.Hands.Given(w, "breath") ? .34f : .60f, used);
        return above with { Turbidity = MathF.Min(above.Turbidity, far), Absorption = Vector3.Min(above.Absorption, new(.42f, .20f, .46f)), Scatter = Vector3.Max(above.Scatter, new(.014f, .027f, .012f)), Caustics = .8f };
    }
}
