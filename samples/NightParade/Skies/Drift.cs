using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Skies;

/// <summary>
/// What hangs and falls in the air of a region: maple leaves, cherry petals, fireflies, and rain that bursts on the ground. Each one lives in a box that repeats
/// around the eyes, and where it is follows from the time alone.
/// </summary>
internal sealed class Drift
{
    private const float Wide = 34, Tall = 13;
    private static readonly PbrMaterial Thin = new(Vector4.One, 0, .7f) { Translucency = new(.6f), TranslucencyDepth = .2f }, Spark = new(new(0, 0, 0, 1), 0, 1, new(.55f, .75f, .12f));
    private readonly Mesh _maple = Maple(), _petal = Petal(), _fly = Solid.Sphere(1, 6, 4).With(Spark);
    private readonly List<Instance> _leaves = [], _petals = [], _flies = [], _bursts = [];

    // Five fingers of a maple leaf, a little cupped, seen from both sides.
    private static Mesh Maple()
    {
        var v = new List<Vertex> { new(default, Vector3.UnitY, Vector4.One, default) }; var ix = new List<uint>();
        float[] reach = [.62f, .30f, .95f, .34f, 1.15f, .34f, .95f, .30f, .62f, .12f];
        for (int i = 0; i < reach.Length; i++) { float a = -2.35f + i * .5222f; if (i == 9) a = MathF.PI; var p = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * reach[i]; p.Y = .22f * p.LengthSquared(); v.Add(new(p, Vector3.Normalize(new(-.4f * p.X, 1, -.4f * p.Z)), Vector4.One, default)); }
        for (uint i = 0; i < 10; i++) { uint a = 1 + i, b = 1 + (i + 1) % 10; ix.AddRange([0, a, b, 0, b, a]); }
        return new([.. v], [.. ix]) { Material = Thin };
    }
    private static Mesh Petal()
    {
        var v = new List<Vertex>(); foreach (var (x, z, y) in new[] { (0f, -1f, 0f), (.62f, -.1f, .18f), (.38f, .85f, .25f), (0, .62f, .12f), (-.38f, .85f, .25f), (-.62f, -.1f, .18f) }) v.Add(new(new(x, y, z), Vector3.UnitY, Vector4.One, default));
        uint[] ix = [0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 5, 4]; return new([.. v], ix) { Material = Thin };
    }

    // Seven drops on their way out from where one fell.
    private readonly Mesh _burst = Burst();
    private static Mesh Burst()
    {
        var v = new List<Vertex>(); var ix = new List<uint>();
        for (int i = 0; i < 7; i++)
        {
            float a = i * .8976f + .5f * SeededNoise.At(i, 1, 5), far = .6f + .4f * SeededNoise.At(i, 2, 5), up = .5f + .5f * SeededNoise.At(i, 3, 5), size = .07f + .06f * SeededNoise.At(i, 4, 5);
            var at = new Vector3(MathF.Sin(a) * far, up, MathF.Cos(a) * far); uint first = (uint)v.Count;
            foreach (var d in new[] { Vector3.UnitX, Vector3.UnitY * 1.8f, Vector3.UnitZ, -Vector3.UnitX, -Vector3.UnitY, -Vector3.UnitZ }) v.Add(new(at + d * size, Vector3.Normalize(d), Vector4.One, default));
            foreach (uint k in new uint[] { 0, 1, 2, 2, 1, 3, 3, 1, 5, 5, 1, 0, 2, 4, 0, 3, 4, 2, 5, 4, 3, 0, 4, 5 }) ix.Add(first + k);
        }
        return new([.. v], [.. ix]) { Material = new PbrMaterial(new(.75f, .8f, .82f, 1), 0, .12f) };
    }

    /// <summary>Drops burst on what lies around, each one a fifth of a second long and then somewhere else.</summary>
    private void Rain(Canvas canvas, float rain)
    {
        const float long_ = .2f; float time = canvas.Time; var eye = canvas.Eye; int count = (int)(260 * rain);
        for (int i = 0; i < count; i++)
        {
            float clock = time / long_ + SeededNoise.At(i, 1, 83); int turn = (int)MathF.Floor(clock); float age = clock - turn;
            // Closer to the feet there are more.
            float a = MathF.Tau * SeededNoise.At(i, turn, 84), far = 1.1f + 12 * MathF.Pow(SeededNoise.At(i, turn, 85), 1.6f);
            var p = new Vector3(eye.X + MathF.Sin(a) * far, 0, eye.Z + MathF.Cos(a) * far); if (!canvas.Sees(p with { Y = eye.Y - 1.5f }, .5f, 14)) continue;
            p.Y = MathF.Max(Ground.Height(p.X, p.Z), Isle.Sea); if (MathF.Abs(p.Y - eye.Y) > 6 || Under(p)) continue;
            float wide = .03f + .07f * age, high = .11f * 4 * age * (1 - age) * (.6f + .7f * SeededNoise.At(i, turn, 86));
            _bursts.Add(new(Matrix4x4.CreateScale(wide, high + .004f, wide) * Matrix4x4.CreateTranslation(p), Vector4.One));
        }
    }

    private static float Part(float x) => x - MathF.Floor(x);
    /// <summary>The copy of a point in a repeating box that lies around the eye.</summary>
    private static float Around(float at, float eye, float size) => eye + (Part((at - eye) / size + .5f) - .5f) * size;

    private static bool Under(Vector3 p)
    {
        foreach (var b in Ground.In((int)MathF.Floor(p.X / 16), (int)MathF.Floor(p.Z / 16)).Blocks)
        {
            if (b.Top < p.Y) continue;
            var (x, z) = b.Inside(p); if (MathF.Abs(x) < b.Half.X + .1f && MathF.Abs(z) < b.Half.Z + .1f) return true;
        }
        return false;
    }

    public void Draw(Canvas canvas, ProjectGame w, in Spell air)
    {
        _leaves.Clear(); _petals.Clear(); _flies.Clear(); _bursts.Clear(); if (air.Rain > .02f) Rain(canvas, air.Rain);
        float time = canvas.Time; var eye = canvas.Eye; bool dark = w.Hour is < 5.4f or > 18.6f;
        for (int i = 0; i < 460; i++)
        {
            float a = SeededNoise.At(i, 1, 71), b = SeededNoise.At(i, 2, 71), c = SeededNoise.At(i, 3, 71), d = SeededNoise.At(i, 4, 71);
            float sink = .55f + .5f * d, sway = 1.1f + b;
            var p = new Vector3(
                Around(a * Wide + air.Wind.X * time * (.8f + .4f * c) + .55f * MathF.Sin(time * sway + a * 40), eye.X, Wide), 0,
                Around(b * Wide + air.Wind.Y * time * (.8f + .4f * a) + .55f * MathF.Cos(time * sway * .83f + c * 40), eye.Z, Wide));
            var season = Turned(Isle.At(p), w.Season); float land = MathF.Max(Ground.Height(p.X, p.Z), Isle.Sea);
            if (season == Region.Rain)
            {
                // Fireflies rise from the grass, rest, and shine in turns.
                if (!dark || i > 110 || air.Rain > .2f || land <= Isle.Sea) continue;
                var at = new Vector3(Around(a * Wide + 1.3f * MathF.Sin(time * .23f + b * 50), eye.X, Wide), 0, Around(b * Wide + 1.3f * MathF.Cos(time * .19f + a * 50), eye.Z, Wide)); at.Y = Ground.Height(at.X, at.Z) + .25f + 1.7f * c * c + .3f * MathF.Sin(time * .7f + d * 30);
                float shine = Easing.Smooth((MathF.Sin(time * 1.9f + 6.3f * (d + .35f * MathF.Sin(at.X * .3f))) - .1f) / .6f); if (shine < .04f || Under(at)) continue;
                float far = Vector3.Distance(at, eye); if (far < 1.1f) continue;
                _flies.Add(new(Matrix4x4.CreateScale((.011f + .0011f * far) * (.35f + .65f * shine)) * Matrix4x4.CreateTranslation(at), Vector4.One)); continue;
            }
            bool petal = season == Region.White; if (!petal && season != Region.Red || i > (petal ? 460 : 260)) continue;
            p.Y = Around(c * Tall - sink * (petal ? .8f : 1) * time - .16f * MathF.Sin(2 * (time * sway + a * 40)), eye.Y + 2.5f, Tall);
            float above = p.Y - land; if (above < .04f || above > 15 || Vector3.DistanceSquared(p, eye) < 2.3f || !canvas.Sees(p, .3f, Wide) || Under(p)) continue;
            var turn = Matrix4x4.CreateFromYawPitchRoll(a * 6 + time * (.6f + b), .45f * MathF.Sin(time * sway + a * 40) + (d > .8f ? 3 * time * (.6f + b) : 0), .5f * MathF.Cos(time * sway * 1.3f + c * 40));
            // It grows out of nothing at the edge of the box, so that none appears.
            float edge = Easing.Smooth((Vector3.Distance(p, eye) - 1.5f) / 1.3f) * Easing.Smooth((Wide / 2 - MathF.Max(MathF.Abs(p.X - eye.X), MathF.Abs(p.Z - eye.Z))) / 3) * Easing.Smooth((Tall / 2 - MathF.Abs(p.Y - eye.Y - 2.5f)) / 1.5f), size = (petal ? .016f : .028f) * (.75f + .5f * d) * edge;
            var at2 = new Instance(Matrix4x4.CreateScale(size) * turn * Matrix4x4.CreateTranslation(p), new(petal ? new Vector3(.82f, .62f, .66f) : Vector3.Lerp(new(.55f, .06f, .015f), new(.62f, .26f, .03f), b), 1));
            (petal ? _petals : _leaves).Add(at2);
        }
        void Put(Mesh mesh, List<Instance> all, string id) { if (all.Count > 0) canvas.Scene.Batches.Add(new(mesh, [.. all]) { Passes = RenderPass.Color, Id = id }); }
        Put(_maple, _leaves, "leaves"); Put(_petal, _petals, "petals"); Put(_fly, _flies, "fireflies"); Put(_burst, _bursts, "bursts");
    }

    /// <summary>The season that lies on a region. Each great hunt that ends moves all of them on by one: autumn, winter, spring, summer.</summary>
    public static Region Turned(Region at, int moved)
    {
        if (at == Region.Dark) return at;
        ReadOnlySpan<Region> year = [Region.Red, Region.Shut, Region.White, Region.Rain];
        return year[(year.IndexOf(at) + moved) % 4];
    }
}
