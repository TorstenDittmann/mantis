using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Skies;

/// <summary>
/// What one stops for at night. Stars fall now and then where the sky is open, and in the night without a moon they fall like rain. Twice in a month a fireball,
/// which people call the dog of heaven, crosses the whole sky, throws shadows and is heard long after. And in dark nights fires stand in a row on the water,
/// where no boat is: they part, they run together, and nobody has ever come close to one.
/// </summary>
internal sealed class Wonders
{
    private const int Slot = 420;
    private static readonly ConditionalWeakTable<ProjectGame, Wonders> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); Wedding.Forget(w); }
    internal static Wonders Of(ProjectGame w) => Games.GetValue(w, _ => new());

    // The fireball: its first tick, where from and where to, seen from the one who looks.
    private long _dog = -1; private Vector3 _from, _to; private const int Burns = 270; private float _hour = -1;

    private static float Dice(long n, int what) => SeededNoise.At((int)(n % 1_000_000), what, 6091);
    /// <summary>The night of the month: 7 has no moon.</summary>
    private static int Of15(ProjectGame w) => Moon.Night(w) % 15;
    private static bool Open(ProjectGame w) => Air.Night(w) > .8f && Air.Over(w, w.Hunter.Feet) is { Clouds: < .34f, Rain: < .05f, Snow: < .05f, Row: 0, Thick: 0 };

    internal static void Tick(ProjectGame w)
    {
        Wedding.Tick(w); var n = Of(w); float was = n._hour; n._hour = w.Hour; bool now(float hour) => was < hour && w.Hour >= hour && w.Hour - was < .01f;
        if (Of15(w) == 4 && now(22.4f) || Of15(w) == 11 && now(3.2f)) if (Open(w)) n.Dog(w);
        if (n._dog >= 0) { long t = w.Tick - n._dog; if (t == Burns + 330) w.Cue("sky-dog", w.Hunter.Eyes + Vector3.Normalize(n._to) * 30, 1); if (t > Burns + 400) n._dog = -1; }
    }
    /// <summary>It crosses in front of whoever is there, from one side to the other and downward.</summary>
    internal void Dog(ProjectGame w)
    {
        _dog = w.Tick; float yaw = (float)w.Hunter.Yaw; Vector3 At(float side, float up) { float a = yaw + side; return Vector3.Normalize(new(-Sin(a) * Cos(up), Sin(up), -Cos(a) * Cos(up))); } _from = At(.80f, .60f); _to = At(-.50f, .11f);
    }

    // ---------------------------------------------------------------- drawing

    private readonly DynamicInstances _streaks = new([.. Enumerable.Repeat(new Instance(Matrix4x4.CreateScale(1e-5f), Vector4.One), 48)]), _glints = new([.. Enumerable.Repeat(new Instance(Matrix4x4.CreateScale(1e-5f), Vector4.One), 192)]), _fires = new([.. Enumerable.Repeat(new Instance(Matrix4x4.CreateScale(1e-5f), Vector4.One), 24)]);
    private int _used;
    private static readonly Mesh Needle = Thin(), Fire = Flame(.9f), Glint = Flame(.32f);
    private static Mesh Flame(float bright) => Solid.Sphere(1, 10, 8).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(1, .42f, .12f) * bright));

    /// <summary>A long thin double cone along X, from 0 to 1, thickest near its head.</summary>
    private static Mesh Thin()
    {
        var v = new List<Vertex>(); var ix = new List<uint>(); float[] at = [0, .5f, .93f, 1], wide = [0, .45f, 1, 0];
        for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) { float a = k * Tau / 4; var o = new Vector3(0, Cos(a), Sin(a)); v.Add(new(new Vector3(at[i], 0, 0) + o * wide[i], o, Vector4.One, default)); }
        for (uint i = 0; i < 3; i++) for (uint k = 0; k < 4; k++) { uint a = i * 4 + k, b = i * 4 + (k + 1) % 4, c = a + 4, d = b + 4; ix.AddRange([a, b, c, b, d, c, a, c, b, b, c, d]); }
        return new([.. v], [.. ix]) { Material = new(new(0, 0, 0, 1), 0, 1, new(.62f, .78f, .95f)) };
    }

    private void Streak(Vector3 eye, Vector3 tail, Vector3 head, float wide)
    {
        if (_used >= 48) return; const float away = 260; Vector3 a = eye + tail * away, b = eye + head * away, along = b - a; float length = along.Length(); if (length < .1f) return;
        var x = along / length; var y = Vector3.Normalize(Vector3.Cross(x, Vector3.Normalize(a - eye))); var z = Vector3.Cross(x, y); float w = wide * away;
        _streaks[_used++] = new(new Matrix4x4(along.X, along.Y, along.Z, 0, y.X * w, y.Y * w, y.Z * w, 0, z.X * w, z.Y * w, z.Z * w, 0, a.X, a.Y, a.Z, 1), Vector4.One);
    }

    public void Draw(Canvas canvas, ProjectGame w, in Spell air)
    {
        Wedding.Draw(canvas, w); float night = Air.Night(w); if (night < .5f || w.Hour is > 4.6f and < 12) return; double now = w.Tick - 1 + canvas.Blend; var eye = canvas.Eye; _used = 0;
        if (air is { Clouds: < .34f, Rain: < .05f, Snow: < .05f, Row: 0 })
        {
            // One in a minute or so, and in the night of the falling stars several at once from one point of the sky.
            bool rains = Of15(w) == 7 && w.Hour is > 22 or < 3; int each = rains ? 15 : Slot; long slot = (long)(now / each);
            for (long s = slot - 4; s <= slot; s++)
            {
                if (s < 0 || Dice(s, 1) > (rains ? .62f : .13f)) continue; float t = (float)(now - s * each - Dice(s, 2) * each * .5f) / 60, life = .35f + .5f * Dice(s, 3); if (t < 0 || t > life) continue;
                float a = Dice(s, 4) * Tau, up = .35f + .8f * Dice(s, 5), run = .22f + .25f * Dice(s, 6); var from = Vector3.Normalize(new(Cos(a) * Cos(up), Sin(up), Sin(a) * Cos(up))); var source = Vector3.Normalize(new Vector3(.35f, .85f, -.4f));
                var way = rains ? Vector3.Normalize(from - source * Vector3.Dot(from, source) + new Vector3(0, .001f, 0)) : Vector3.Normalize(Vector3.Cross(from, new(Cos(a * 7), .4f, Sin(a * 7)))); if (way.Y > .2f) way = -way;
                float p = t / life, head = run * p, tail = run * Max(0, p - .55f) * 1.3f; if (head - tail < .004f) continue; Streak(eye, Vector3.Normalize(from + way * Min(tail, head - .004f)), Vector3.Normalize(from + way * head), .0011f * Sin(PI * Min(1, p + .1f)) + .0002f);
            }
        }
        if (_dog >= 0 && now - _dog is > 0 and var since && since < Burns)
        {
            float p = (float)since / Burns, bright = Easing.Smooth(p * 6) * Easing.Smooth((1 - p) * 5) * (.75f + .25f * Sin((float)since * .9f)); Vector3 Way(float q) => Vector3.Normalize(Vector3.Lerp(_from, _to, Math.Clamp(q, 0, 1)));
            Streak(eye, Way(p - .16f), Way(p), .0050f * bright + .0004f); Streak(eye, Way(p - .34f), Way(p - .02f), .0018f * bright + .0002f);
            // It breaks before it goes out.
            for (int i = 0; i < 6; i++) { float off = (p - .62f) * (.10f + .05f * i); if (off <= 0) break; var side = new Vector3(Dice(i, 21) - .5f, -.3f * Dice(i, 22), Dice(i, 23) - .5f) * off * 2; Streak(eye, Vector3.Normalize(Way(p - .05f - off) + side * .8f), Vector3.Normalize(Way(p - off * .8f) + side), .0016f * bright + .0001f); }
            canvas.Lights.Add(LocalLight.Point(eye + Way(p) * 55, new Vector3(.62f, 1, .85f) * 1.7f * bright, 130, true) with { Scatter = 0, Falloff = .6f });
        }
        for (int i = _used; i < 48; i++) _streaks[i] = new(Matrix4x4.CreateScale(1e-5f) * Matrix4x4.CreateTranslation(eye), Vector4.One);
        if (_used > 0) canvas.Scene.Batches.Add(_streaks.Bind(Needle, RenderPass.Color) with { Layers = Shades.Fine, Id = "falling-stars" });
        Sea(canvas, w, (float)(now / 60), air);
    }

    /// <summary>The fires over the sea, in the three darkest nights of a month between midnight and three.</summary>
    private void Sea(Canvas canvas, ProjectGame w, float t, in Spell air)
    {
        if (Of15(w) is < 6 or > 8 || w.Hour is < .2f or > 3.2f || air.Rain > .2f) return; var eye = canvas.Eye; float seen = Easing.Smooth((w.Hour - .2f) / .25f) * Easing.Smooth((3.2f - w.Hour) / .25f);
        // In the bay they stand before the bend, where one looks from the beach of Amagaura. In the north they stand out on the open water, off the driftwood shore.
        bool north = eye.Z < 0; var (at, out_, wide, size) = north ? (new Vector3(-300, 0, -880), Vector3.Normalize(new(-.3f, 0, -.95f)), 95f, 1.5f) : (new Vector3(-168, 0, 724), Coast.Bay.Out, 34f, .75f);
        if (Exact.Far(eye, at) > (north ? 460 : 300)) return; var along = new Vector3(-out_.Z, 0, out_.X); float level = Coast.Tides.Level(w);
        for (int i = 0; i < 24; i++)
        {
            float a = Dice(i, 31), slow = t * (.05f + .05f * Dice(i, 32)), side = (Sin(slow + a * 20) * .55f + (i - 11.5f) / 11.5f * (.55f + .45f * Sin(t * .037f))) * wide;
            var fire = at + along * side + out_ * (wide * .35f * Sin(slow * .7f + i)) + new Vector3(0, level + size * (1.6f + .9f * Sin(t * .3f + i)), 0);
            // Whoever swims or rows toward one sees it go out.
            float burns = seen * Easing.Smooth(.5f + 1.2f * Sin(t * (.11f + .1f * a) + i * 2.4f)) * (.8f + .2f * Sin(t * 7 + i)) * Easing.Smooth((Exact.Far(eye, fire) - 45) / 30);
            _fires[i] = new(Matrix4x4.CreateScale(Max(1e-5f, size * burns)) * Matrix4x4.CreateTranslation(fire), Vector4.One);
            // Its light lies on the water in broken pieces, over more than half of the way to whoever looks. They come and go with the swell.
            var to = Exact.Unit(Exact.Flat(eye - fire)); float way = Exact.Far(eye, fire); var across = new Vector3(-to.Z, 0, to.X);
            for (int k = 0; k < 8; k++)
            {
                float f = .02f + .011f * k * (k + 1), here = burns * Max(0, Sin(t * (1.1f + .13f * k) + i * 2.1f + k * 2.6f) + .55f) * (1 - k / 9f);
                var lies = fire + to * (way * f) + across * (size * .5f * Sin(t * .8f + k * 1.7f + i)); lies.Y = level + .30f;
                _glints[i * 8 + k] = new(Matrix4x4.CreateScale(Max(1e-5f, .55f * size * here * (1 - .7f * f)), Max(1e-5f, (.10f + .0012f * way) * here), Max(1e-5f, way * .012f * here)) * Matrix4x4.CreateRotationY(Atan2(to.X, to.Z)) * Matrix4x4.CreateTranslation(lies), Vector4.One);
            }
        }
        canvas.Scene.Batches.Add(_fires.Bind(Fire, RenderPass.Color) with { Layers = Shades.Fine, Id = "fires-at-sea" });
        canvas.Scene.Batches.Add(_glints.Bind(Glint, RenderPass.Color) with { Layers = Shades.Fine, Id = "fires-on-the-water" });
    }
}
