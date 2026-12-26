using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>
/// What a hit looks like, in few large strokes: a splash in the colour of whoever is cut, an outline of ink that jumps around them for a few hundredths of a second, a ring of gold leaf for a blow
/// that was turned away in time, and a short plain dab for one that was only stopped. All of it is dry within a quarter of a second, before the next blow of anybody can begin.
/// </summary>
internal static class Paint
{
    /// <summary>How many ticks a splash, a ring and a dab live.</summary>
    public const float Splash = 15, Ring = 22, Dab = 9;
    private static readonly ShaderMaterial Ink = Assets.Load(typeof(ProjectGame).Assembly).Surface("blade_rim").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None, Fog = false });
    private static readonly PbrMaterial Thick = new(Vector4.One, 0, .75f), Gold = new(Vector4.One, .55f, .36f, new(.10f, .050f, .008f)), Iron = new(new(.80f, .84f, .86f, 1), 0, .8f);
    private static readonly Mesh[] Blots = [Blot(1), Blot(2), Blot(3)];
    private static readonly Mesh[] Leaves = [Leaf(1, Gold), Leaf(2, Gold), Leaf(3, Gold)];
    private static readonly Mesh Stroke = Dabbed();
    /// <summary>For the loading bar.</summary>
    public static IEnumerable<Mesh> Meshes => [.. Blots, .. Leaves, Stroke, Blots[0].WithShading(Ink)];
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
    // One piece of leaf, torn at both ends and crumpled, so that each of its flat places takes the light in its own way. Along Y, one long.
    private static Mesh Leaf(int seed, PbrMaterial of)
    {
        const int Many = 3; var v = new List<Vertex>(); var f = new List<uint>(); (Vector3 L, Vector3 R) Row(int i) { float t = i / (float)Many, broad = .055f + .10f * MathF.Sqrt(MathF.Sin(MathF.PI * (.08f + .84f * t))); return (new(-broad * (.65f + .7f * Any(i, seed)), t - .5f + .05f * (Any(i, seed + 5) - .5f), .05f * Any(i, seed + 7)), new(broad * (.65f + .7f * Any(i, seed + 20)), t - .5f + .05f * (Any(i, seed + 9) - .5f), .05f * Any(i, seed + 11))); }
        void Flat(Vector3 a, Vector3 b, Vector3 c, float tone) { var n = Vector3.Cross(b - a, c - a); n = n.Z < 0 ? -n : n; n = Vector3.Normalize(Vector3.Normalize(n) * .6f + Vector3.UnitZ); var paint = Vector4.Lerp(new(.62f, .27f, .035f, 1), new(.72f, .43f, .11f, 1), tone); uint at = (uint)v.Count; v.Add(new(a, n, paint, default)); v.Add(new(b, n, paint, default)); v.Add(new(c, n, paint, default)); f.AddRange([at, at + 1, at + 2]); }
        for (int i = 0; i < Many; i++) { var (a, b) = Row(i); var (c, d) = Row(i + 1); Flat(a, b, c, Any(i, seed + 30)); Flat(c, b, d, Any(i, seed + 31)); }
        return new([.. v], [.. f]) { Material = of };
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
    private static Matrix4x4 Facing(Vector3 at, Vector3 seen, Vector3 way, float wide, float high)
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
        var at = b.At + seen * MathF.Min(.30f, far * .3f); var way = b.Way; var back = new Vector4(b.Ink.X * .30f, b.Ink.Y * .30f, b.Ink.Z * .34f, 1); var front = new Vector4(b.Ink * 1.25f, 1); float thin = 1 - dry * dry;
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

    /// <summary>A blow that was turned away in time: twelve leaves of gold leave the place where steel met steel as one ring, and then each of them falls on its own.</summary>
    public static void Turned(Scene scene, Vector3 at, in Matrix4x4 eyes, float age)
    {
        if (age >= Ring) return; const float Opens = 13; float open = 1 - MathF.Pow(1 - MathF.Min(1, age / Opens), 3), free = MathF.Max(0, age - 7) / 60, last = Math.Clamp((Ring - age) / 11, 0, 1); var seen = Vector3.TransformNormal(Vector3.UnitZ, eyes); var leaves = new List<Instance>[] { [], [], [] };
        for (int i = 0; i < 12; i++)
        {
            // As long as they are one ring they lie along it. Then each turns over, sails a little to its side and sinks.
            float turn = (i + .35f * (Any(i, 9) - .5f)) * MathF.Tau / 12 + open * .35f, r = (.045f + .205f * open) * (.90f + .20f * Any(i, 7)), own = free * (9 + 8 * Any(i, 11)) * (Any(i, 12) > .5f ? 1 : -1); var (sin, cos) = MathF.SinCos(turn);
            var out_ = Vector3.TransformNormal(new(cos, sin, 0), eyes); var along = Vector3.TransformNormal(new(-sin, cos, 0), eyes); float size = (.75f + .5f * Any(i, 5)) * last, long_ = (.050f + .055f * open) * size, broad = (.125f + .060f * Any(i, 3)) * (.35f + .65f * MathF.Abs(MathF.Cos(own))) * size;
            var falls = along * (.10f * free * (Any(i, 13) - .5f)) - Vector3.UnitY * ((.25f + .5f * Any(i, 14)) * free + 1.6f * free * free); var lies = Vector3.Normalize(along + out_ * (.15f + MathF.Sin(own)));
            leaves[i % 3].Add(new(Facing(at + out_ * r + falls, Vector3.Normalize(seen + out_ * (.5f * MathF.Sin(age * .4f + i))), lies, broad, long_), Vector4.One));
        }
        for (int k = 0; k < 3; k++) scene.Batches.Add(new(Leaves[k], [.. leaves[k]]) { FirstPerson = true, Id = "gold", Passes = RenderPass.Color });
    }

    /// <summary>A blow that was only stopped: three short dabs without any gold, across the blade.</summary>
    public static void Stopped(Scene scene, Vector3 at, in Matrix4x4 eyes, float age)
    {
        if (age >= Dab) return; float t = age / Dab, open = 1 - (1 - t) * (1 - t); var seen = Vector3.TransformNormal(Vector3.UnitZ, eyes); var all = new Instance[3];
        for (int i = 0; i < 3; i++) { var (sin, cos) = MathF.SinCos(1.95f + (i - 1) * .75f); var way = Vector3.TransformNormal(new(cos, sin, 0), eyes); float long_ = (i == 1 ? .24f : .15f) * (.6f + .4f * open); all[i] = new(Facing(at + way * (.04f + long_ * .5f + .05f * open), seen, way, .095f * (1 - t * t), long_), Vector4.One); }
        scene.Batches.Add(new(Stroke, all) { FirstPerson = true, Id = "dab", Passes = RenderPass.Color });
    }
}
