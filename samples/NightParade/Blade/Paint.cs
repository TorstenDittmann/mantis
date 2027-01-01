using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>
/// What a hit looks like, in few large strokes: a splash in the colour of whoever is cut, an outline of ink that jumps around them for a few hundredths of a second, sparks and one short stroke of light for a blow
/// that was turned away in time, and a short plain dab for one that was only stopped. All of it is dry within a quarter of a second, before the next blow of anybody can begin.
/// </summary>
internal static class Paint
{
    /// <summary>How many ticks a splash, the sparks and a dab live.</summary>
    public const float Splash = 15, Sparks = 34, Dab = 9;
    private static readonly ShaderMaterial Ink = Assets.Load(typeof(ProjectGame).Assembly).Surface("blade_rim").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None, Fog = false });
    private static readonly PbrMaterial Thick = new(Vector4.One, 0, .75f), Iron = new(new(.80f, .84f, .86f, 1), 0, .8f);
    internal static readonly Mesh[] Blots = [Blot(1), Blot(2), Blot(3)];
    // Sparks cool from almost white over gold to red. Each heat is a mesh of its own, and a spark goes from one to the next.
    private static readonly Mesh[] Heats = [Drawn(new(.95f, .80f, .52f, 1), new(.15f, .070f, .012f)), Drawn(new(.80f, .42f, .08f, 1), new(.17f, .058f, .006f)), Drawn(new(.50f, .13f, .03f, 1), new(.07f, .012f, .002f))];
    private static readonly Mesh Stroke = Dabbed(), Light = Drawn(new(.98f, .92f, .74f, 1), new(.42f, .29f, .11f));
    /// <summary>For the loading bar.</summary>
    public static IEnumerable<Mesh> Meshes => [.. Blots, .. Heats, Light, Stroke, Give.Gash, Earth, Pale_, Blots[0].WithShading(Ink)];
    /// <summary>The same ink around a body that bends, for the loading bar.</summary>
    public static Mesh Inked(Mesh mesh) => mesh.WithShading(Ink);

    private static float Any(int i, float k) { float x = MathF.Abs(MathF.Sin(i * 12.9898f + k * 78.233f) * 43758.547f); return x - MathF.Floor(x); }
    // A blot that was thrown toward +Y: round where it struck, with a few fat fingers of different length where it went. One wide and one high.
    private static Mesh Blot(int seed)
    {
        const int Round = 72; var v = new List<Vertex> { new(Vector3.Zero, Vector3.UnitZ, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < Round; i++)
        {
            float a = i * MathF.Tau / Round; var (sin, cos) = MathF.SinCos(a); float r = .27f + .03f * MathF.Sin(a * 3 + seed);
            for (int k = 0; k < 10; k++)
            {
                // Most fingers point where the blade went, one or two of them far and the rest short. A few stubs lie to the sides and back.
                float to = k < 7 ? MathF.PI / 2 + (Any(seed * 10 + k, 1) - .5f) * 1.5f : MathF.PI * (1.05f + .33f * (k - 7)) + .5f * Any(seed * 10 + k, 1), long_ = Any(seed * 10 + k, 2), far = k < 7 ? .12f + .62f * long_ * long_ * long_ : .05f + .08f * long_;
                float off = MathF.Abs(MathF.IEEERemainder(a - to, MathF.Tau)) / (.09f + .13f * Any(seed * 10 + k, 3)); r = MathF.Max(r, .25f + far * MathF.Exp(-off * off * 1.3f));
            }
            float deep = .30f + .55f * Any(i / 3, seed + 60); v.Add(new(new(cos * r * .80f, sin * r * (sin > 0 ? 1.25f : .80f), 0), Vector3.UnitZ, new(deep, deep, deep, 1), default)); f.AddRange([0, (uint)i + 1, (uint)((i + 1) % Round) + 1]);
        }
        // And three pieces that have left it already.
        for (int k = 0; k < 3; k++)
        {
            float a = MathF.PI / 2 + (Any(seed + 40 + k, 4) - .5f) * 1.5f, far = .62f + .40f * Any(seed + 40 + k, 5), size = .030f + .035f * Any(seed + 40 + k, 6); uint c = (uint)v.Count; var (sin, cos) = MathF.SinCos(a); Vector3 out_ = new(cos, sin, 0), side = new(-sin, cos, 0); v.Add(new(out_ * far, Vector3.UnitZ, Vector4.One, default));
            for (int i = 0; i < 10; i++) { var (y, x) = MathF.SinCos(i * MathF.Tau / 10); v.Add(new(out_ * (far + x * size * (x > 0 ? 1.1f : 2.6f)) + side * (y * size), Vector3.UnitZ, Vector4.One, default)); f.AddRange([c, c + 1 + (uint)i, c + 1 + (uint)((i + 1) % 10)]); }
        }
        return new([.. v], [.. f]) { Material = Thick };
    }
    // One thin pull of the brush, thickest a third behind its front and pointed at both ends. Along Y, one long and one wide.
    internal static Mesh Drawn(Vector4 paint, Vector3 shines)
    {
        const int Many = 8; var v = new List<Vertex>(); var f = new List<uint>();
        for (int i = 0; i <= Many; i++)
        {
            float t = i / (float)Many, broad = 1.92f * t * MathF.Sqrt(1 - t) * .65f; v.Add(new(new(-broad, t - .5f, 0), Vector3.UnitZ, paint, default)); v.Add(new(new(broad, t - .5f, 0), Vector3.UnitZ, paint, default));
            if (i > 0) { uint a = (uint)i * 2 - 2; f.AddRange([a, a + 1, a + 2, a + 2, a + 1, a + 3]); }
        }
        return new([.. v], [.. f]) { Material = new(Vector4.One, 0, 1, shines) };
    }
    // A dab: set down broad and lifted to a point, pale with a rim of ink on one side. Along Y, one long.
    private static Mesh Dabbed()
    {
        const int Many = 12; var v = new List<Vertex>(); var f = new List<uint>(); Vector4 ink = new(.03f, .035f, .085f, 1), pale = Vector4.One;
        for (int i = 0; i <= Many; i++)
        {
            float t = i / (float)Many, broad = .36f * MathF.Pow(t + .015f, .32f) * MathF.Pow(1 - t, .85f), bend = .16f * t * t; int k = 0;
            foreach (var (x, tone) in new[] { (-1f, ink), (-.62f, ink), (-.62f, pale), (1f, pale) }) v.Add(new(new(bend + x * broad, t - .5f, .001f * k++), Vector3.UnitZ, tone, default));
            if (i > 0) { uint a = (uint)i * 4 - 4; foreach (uint o in (uint[])[0, 2]) f.AddRange([a + o, a + o + 1, a + o + 4, a + o + 4, a + o + 1, a + o + 5]); }
        }
        return new([.. v], [.. f]) { Material = Iron };
    }
    // A flat thing that is seen from the front, with its Y along a way.
    internal static Matrix4x4 Facing(Vector3 at, Vector3 seen, Vector3 way, float wide, float high)
    {
        var y = way - seen * Vector3.Dot(way, seen); y = y.LengthSquared() < .01f ? Vector3.Normalize(Vector3.Cross(seen, Vector3.UnitX)) : Vector3.Normalize(y); var x = Vector3.Cross(y, seen);
        return new(x.X * wide, x.Y * wide, x.Z * wide, 0, y.X * high, y.Y * high, y.Z * high, 0, seen.X, seen.Y, seen.Z, 0, at.X, at.Y, at.Z, 1);
    }

    /// <summary>The splash where a blade landed.</summary>
    /// <param name="age">Ticks since then.</param>
    public static void Splashes(Canvas canvas, in Landed b, float age)
    {
        if (age is < 0 or >= Splash || b.Force < 3) return; var seen = canvas.Eye - b.At; float far = seen.Length(); if (far < .05f) return; seen /= far;
        // It is there at once, stands for a moment, and runs out into its fingers. From very near it is smaller, so that the one who was hit stays in sight.
        float grown = 1 - MathF.Pow(1 - MathF.Min(1, (age + 1) / 4), 3), dry = Math.Clamp((age - 5) / (Splash - 5), 0, 1), size = (b.Heavy ? .62f : .50f) * Math.Clamp(far / 1.3f, .55f, 1.5f) * grown; int which = (int)(b.Tick % 3);
        float near = MathF.Min(.30f, far * .3f), comes = b.Who?.Fills == true ? MathF.Min(.95f, far * .55f) : near; size *= (far - comes) / (far - near);
        // A great one has jaws, sleeves and gills before the place that was hit. There it comes farther towards the eyes, and looks as large as before.
        var at = b.At + seen * comes; var way = b.Way; var back = new Vector4(b.Ink.X * .30f, b.Ink.Y * .30f, b.Ink.Z * .34f, 1); var front = new Vector4(b.Ink * 1.25f, 1); float thin = 1 - dry * dry;
        canvas.Scene.Batches.Add(new(Blots[which], [new(Facing(at + way * (.10f * dry * size), seen, way, size * 1.12f * thin, size * (1.12f + .25f * dry)), back)]) { Id = "splash", Passes = RenderPass.Color });
        if (dry < .8f) canvas.Scene.Batches.Add(new(Blots[(which + 1) % 3], [new(Facing(at + seen * .012f - way * (.05f * size), seen, way, size * .60f * (thin - .2f * dry), size * (.70f - .1f * dry)), front)]) { Id = "splash", Passes = RenderPass.Color });
    }

    /// <summary>Whoever was hit just now stands in an outline of ink for a moment. Call it right after they were drawn.</summary>
    /// <param name="first">The first of the batches they are made of.</param>
    public static void Outline(Canvas canvas, ProjectGame game, Foe foe, int first)
    {
        if (game.Hunter.Blows is not { Count: > 0 } all || all[^1].Who != foe) return; var b = all[^1]; if (game.Tick - b.Tick + canvas.Turns is < 0 or >= 6) return; int last = canvas.Scene.Batches.Count; float wide = (b.Heavy ? .050f : .036f) * Math.Clamp(Vector3.Distance(canvas.Eye, b.At) / 1.5f, .6f, 4);
        for (int i = first; i < last; i++)
        {
            var batch = canvas.Scene.Batches[i]; if ((batch.Passes & RenderPass.Color) == 0 || batch.Mesh.Stored != null || batch.Mesh.Shading?.Shader.Vertex != null) continue;
            canvas.Scene.Batches.Add(batch with { Mesh = Inked(batch.Mesh), Passes = RenderPass.Color, Id = "ink", Data = null, Instances = [.. batch.Instances.Select(o => o with { Color = new(wide, 0, 0, 1) })] });
        }
    }

    /// <summary>A blow that was turned away in time: one short stroke of light where steel met steel, gone at once, and sparks that fly along it, fall and go out. Whoever struck stays in sight.</summary>
    /// <param name="which">Another number is another throw of sparks.</param>
    public static void Turned(Scene scene, Vector3 at, in Matrix4x4 eyes, float age, int which)
    {
        if (age is < 0 or >= Sparks) return; var seen = Vector3.TransformNormal(Vector3.UnitZ, eyes); float t = age / 60, lean = 1.95f + .5f * (Any(which % 97, 1) - .5f);
        if (age < 5)
        {
            var (sin, cos) = MathF.SinCos(lean); var way = Vector3.TransformNormal(new(cos, sin, 0), eyes); float grown = MathF.Min(1, (age + 1.5f) / 2.5f), thin = 1 - age / 5;
            scene.Batches.Add(new(Light, [new(Facing(at + way * (.02f + .008f * age), seen, way, .016f * thin, .21f * grown), Vector4.One)]) { FirstPerson = true, Id = "light", Passes = RenderPass.Color });
        }
        var hot = new List<Instance>[] { [], [], [] };
        for (int i = 0; i < 18; i++)
        {
            // Two of three go on the way the blow went, the others back. They leave fast, the air holds them, and then they sink.
            int own = i + which % 89 * 18; float lives = Sparks * (.45f + .55f * Any(own, 2)); if (age >= lives) continue; float turn = lean + (i % 3 == 0 ? MathF.PI : 0) + 1.5f * (Any(own, 3) - .5f), fast = 1.4f + 4.2f * Any(own, 4) * Any(own, 5), held = MathF.Exp(-7 * t);
            var (sin, cos) = MathF.SinCos(turn); var out_ = Vector3.TransformNormal(Vector3.Normalize(new(cos, sin, -.9f * Any(own, 6))), eyes); var flies = out_ * (fast * held) - Vector3.UnitY * (4.5f * t); float left = 1 - age / lives;
            var on = at + out_ * (fast * (1 - held) / 7) - Vector3.UnitY * (2.25f * t * t); float long_ = Math.Clamp(flies.Length() * .020f, .016f, .060f), broad = (.0034f + .0034f * Any(own, 7)) * (.45f + .65f * left);
            hot[left > .66f ? 0 : left > .33f ? 1 : 2].Add(new(Facing(on, seen, flies, broad, long_), Vector4.One));
        }
        for (int k = 0; k < 3; k++) if (hot[k].Count > 0) scene.Batches.Add(new(Heats[k], [.. hot[k]]) { FirstPerson = true, Id = "spark", Passes = RenderPass.Color });
    }

    private static readonly Mesh Earth = Drawn(new(.33f, .24f, .15f, 1), default), Pale_ = Drawn(new(.46f, .56f, .62f, 1), new(.010f, .015f, .018f));
    /// <summary>For how many ticks earth flies.</summary>
    public const float Flung = 40;
    /// <summary>Something heavy has come down here: earth jumps up around it in a few broad dabs, flies out in a ring and falls. On wet ground every other one is water.</summary>
    /// <param name="wide">How wide the thing is that fell, in metres.</param>
    public static void Fling(Canvas canvas, Vector3 at, float age, float wide, bool wet, int which)
    {
        if (age is < 0 or >= Flung || !canvas.Sees(at, wide + 2, 45)) return; float t = age / 60; List<Instance> earth = [], water = [];
        // Eleven jets, unequal. In each the pieces fly one after the other: the first are small and fast, the last large and slow.
        for (int jet = 0; jet < 11; jet++) for (int k = 0; k < 7; k++)
        {
            int one = jet + which * 11, own = 300 + one * 7 + k; float a = (jet + .7f * Any(one, 1)) / 11 * MathF.Tau + .22f * (Any(own, 1) - .5f), first = 1 - k / 7f, strong = .55f + .75f * Any(one, 2), up = (1.3f + 2.7f * first) * strong, out_ = (.7f + 1.5f * first) * (.7f + .6f * Any(one, 3)); var (sin, cos) = MathF.SinCos(a); var go = new Vector3(cos * out_, up - 9.8f * t, sin * out_);
            var p = at + new Vector3(cos * (wide * .5f + out_ * t), .05f + up * t - 4.9f * t * t, sin * (wide * .5f + out_ * t)); if (p.Y < Ground.Height(p.X, p.Z) - .02f) continue; var seen = Vector3.Normalize(canvas.Eye - p); float size = (.012f + .026f * (1 - first) + .014f * Any(own, 5)) * Math.Clamp((Flung - age) / 12, 0, 1);
            (wet && (jet + k) % 3 != 0 ? water : earth).Add(new(Facing(p, seen, go, size, size * (2.2f + .9f * go.Length())), Vector4.One));
        }
        if (earth.Count > 0) canvas.Scene.Batches.Add(new(Earth, [.. earth]) { Id = "fling", Passes = RenderPass.Color }); if (water.Count > 0) canvas.Scene.Batches.Add(new(Pale_, [.. water]) { Id = "fling", Passes = RenderPass.Color });
    }

    /// <summary>A blow that was only stopped: three short dabs without any gold, across the blade.</summary>
    public static void Stopped(Scene scene, Vector3 at, in Matrix4x4 eyes, float age)
    {
        if (age >= Dab) return; float t = age / Dab, open = 1 - (1 - t) * (1 - t); var seen = Vector3.TransformNormal(Vector3.UnitZ, eyes); var all = new Instance[3];
        for (int i = 0; i < 3; i++) { var (sin, cos) = MathF.SinCos(1.95f + (i - 1) * .75f); var way = Vector3.TransformNormal(new(cos, sin, 0), eyes); float long_ = (i == 1 ? .24f : .15f) * (.6f + .4f * open); all[i] = new(Facing(at + way * (.04f + long_ * .5f + .05f * open), seen, way, .095f * (1 - t * t), long_), Vector4.One); }
        scene.Batches.Add(new(Stroke, all) { FirstPerson = true, Id = "dab", Passes = RenderPass.Color });
    }
}
