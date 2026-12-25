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
    private static readonly PbrMaterial Thin = new(Vector4.One, 0, .7f) { Translucency = new(.6f), TranslucencyDepth = .2f }, Spark = new(new(0, 0, 0, 1), 0, 1, new(.60f, .78f, .06f));
    private readonly Mesh _maple = Maple(), _speck = Speck(), _petal = Petal(), _fly = Solid.Sphere(1, 6, 4).With(Spark);
    // Every leaf keeps its place in the array from picture to picture, or the renderer takes one for another and smears it over the sky. Those one does not see are nothing in size.
    private const int Near = 1000, Far = 3600, Flies = 900, Drops = 260;
    private static Vector4[] Dice(int count, int seed) => [.. Enumerable.Range(0, count).Select(i => new Vector4(SeededNoise.At(i, 1, seed), SeededNoise.At(i, 2, seed), SeededNoise.At(i, 3, seed), SeededNoise.At(i, 4, seed)))];
    private static readonly Vector4[] Close = Dice(Near, 71), Away = Dice(Far, 80), Swarm = Dice(Flies, 77);
    private readonly Flight _leaves = new(Near), _specks = new(Far), _petals = new(Near + Far), _flies = new(Flies), _bursts = new(Drops);

    /// <summary>One kind of small thing in the air. It keeps its places from picture to picture, for a thousand new ones in each would give the collector a megabyte to clear away every time.</summary>
    private sealed class Flight(int count)
    {
        private readonly DynamicInstances _all = new([.. Enumerable.Repeat(new Instance(Matrix4x4.CreateScale(1e-5f), Vector4.One), count)]); private readonly bool[] _now = new bool[count], _seen = new bool[count]; private bool _any;
        public void Set(int i, in Instance one) { _all[i] = one; _now[i] = _any = true; }
        public void Put(Scene scene, Mesh mesh, string id, Vector3 eye)
        {
            if (!_any) return; _any = false;
            for (int i = 0; i < _now.Length; i++) { if (!_now[i] && (_seen[i] || Vector3.DistanceSquared(_all[i].Model.Translation, eye) > 60 * 60)) _all[i] = new(Matrix4x4.CreateScale(1e-5f) * Matrix4x4.CreateTranslation(eye), Vector4.One); (_seen[i], _now[i]) = (_now[i], false); }
            scene.Batches.Add(_all.Bind(mesh, RenderPass.Color) with { Layers = Shades.Fine, Id = id });
        }
    }

    // Five fingers of a maple leaf, a little cupped, seen from both sides.
    private static Mesh Maple()
    {
        var v = new List<Vertex> { new(default, Vector3.UnitY, Vector4.One, default) }; var ix = new List<uint>();
        float[] reach = [.62f, .30f, .95f, .34f, 1.15f, .34f, .95f, .30f, .62f, .12f];
        for (int i = 0; i < reach.Length; i++) { float a = -2.35f + i * .5222f; if (i == 9) a = MathF.PI; var p = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * reach[i]; p.Y = .22f * p.LengthSquared(); v.Add(new(p, Vector3.Normalize(new(-.4f * p.X, 1, -.4f * p.Z)), Vector4.One, default)); }
        for (uint i = 0; i < 10; i++) { uint a = 1 + i, b = 1 + (i + 1) % 10; ix.AddRange([0, a, b, 0, b, a]); }
        return new([.. v], [.. ix]) { Material = Thin };
    }
    // From eleven metres on a leaf is a few pixels, and one sees only that it turns. There are thousands of them.
    private static Mesh Speck()
    {
        var v = new List<Vertex>(); foreach (var (x, z, y) in new[] { (0f, 1.05f, .2f), (.60f, 0, .1f), (0, -.65f, .1f), (-.60f, 0, .1f) }) v.Add(new(new(x, y, z), Vector3.UnitY, Vector4.One, default));
        return new([.. v], [0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2]) { Material = Thin };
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
        const float long_ = .2f; float time = canvas.Time; var eye = canvas.Eye; int count = Math.Min(Drops, (int)(Drops * rain));
        for (int i = 0; i < count; i++)
        {
            float clock = time / long_ + SeededNoise.At(i, 1, 83); int turn = (int)MathF.Floor(clock); float age = clock - turn;
            // Closer to the feet there are more.
            float a = MathF.Tau * SeededNoise.At(i, turn, 84), far = 1.1f + 12 * MathF.Pow(SeededNoise.At(i, turn, 85), 1.6f);
            var p = new Vector3(eye.X + MathF.Sin(a) * far, 0, eye.Z + MathF.Cos(a) * far); if (!canvas.Sees(p with { Y = eye.Y - 1.5f }, .5f, 14)) continue;
            p.Y = MathF.Max(Ground.Height(p.X, p.Z), Isle.Sea); if (MathF.Abs(p.Y - eye.Y) > 6 || Under(p)) continue;
            float wide = .03f + .07f * age, high = .11f * 4 * age * (1 - age) * (.6f + .7f * SeededNoise.At(i, turn, 86));
            _bursts.Set(i, new(Matrix4x4.CreateScale(wide, high + .004f, wide) * Matrix4x4.CreateTranslation(p), Vector4.One));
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
        if (air.Rain > .02f) Rain(canvas, air.Rain);
        float time = canvas.Time; bool dark = w.Hour is < 5.4f or > 18.6f;
        if (dark && air.Rain < .2f) Glow(canvas, w, time);
        // A near box with single leaves that one can follow, and a far one that shows the gusts between the trees.
        Fall(canvas, w, air, time, Close, 32, 7, 0); Fall(canvas, w, air, time, Away, 96, 24, 1);
        var (scene, eye) = (canvas.Scene, canvas.Eye); _leaves.Put(scene, _maple, "leaves", eye); _specks.Put(scene, _speck, "far-leaves", eye); _petals.Put(scene, _petal, "petals", eye); _flies.Put(scene, _fly, "fireflies", eye); _bursts.Put(scene, _burst, "bursts", eye);
    }

    /// <summary>What the wind carries. Gusts travel with it: in one the air is full, behind it hardly anything falls.</summary>
    private void Fall(Canvas canvas, ProjectGame w, in Spell air, float time, Vector4[] dice, float wide, float tall, int far)
    {
        var eye = canvas.Eye; int moved = w.Season;
        for (int i = 0; i < dice.Length; i++)
        {
            var (a, b, c, d) = (dice[i].X, dice[i].Y, dice[i].Z, dice[i].W); float sink = .55f + .5f * d, sway = 1.1f + b;
            var p = new Vector3(
                Around(a * wide + air.Wind.X * time * (.8f + .4f * c) + .55f * MathF.Sin(time * sway + a * 40), eye.X, wide), Around(c * tall - sink * .9f * time - .16f * MathF.Sin(2 * (time * sway + a * 40)), eye.Y + tall * .2f, tall),
                Around(b * wide + air.Wind.Y * time * (.8f + .4f * a) + .55f * MathF.Cos(time * sway * .83f + c * 40), eye.Z, wide));
            float away = Vector3.Distance(p, eye); if (away < 1.5f || far == 1 && away < 11 || !canvas.Sees(p, .3f, wide)) continue;
            var season = Turned(Isle.At(p), moved); bool petal = season == Region.White; if (!petal && (season != Region.Red || i > dice.Length * .6f)) continue;
            float gust = Easing.Smooth((Wave(p.X - air.Wind.X * time, p.Z - air.Wind.Y * time) - .16f - .5f * d) / .12f); if (gust <= 0) continue;
            float above = p.Y - MathF.Max(Ground.Height(p.X, p.Z), Isle.Sea); if (above < .04f || above > 17 || Under(p)) continue;
            var turn = Matrix4x4.CreateFromYawPitchRoll(a * 6 + time * (.6f + b), .45f * MathF.Sin(time * sway + a * 40) + (d > .8f ? 3 * time * (.6f + b) : 0), .5f * MathF.Cos(time * sway * 1.3f + c * 40));
            // It grows out of nothing at the edge of the box, so that none appears. Far away it is drawn larger, or it would be smaller than a pixel.
            float edge = gust * Easing.Smooth((away - 1.5f) / 1.3f) * Easing.Smooth((wide / 2 - MathF.Max(MathF.Abs(p.X - eye.X), MathF.Abs(p.Z - eye.Z))) / (wide * .1f)) * Easing.Smooth((tall / 2 - MathF.Abs(p.Y - eye.Y - tall * .2f)) / 1.5f) * (far == 1 ? Easing.Smooth((away - 11) / 4) : 1);
            float size = (petal ? .019f : .028f) * (.75f + .5f * d) * edge * (1 + MathF.Max(0, away - 4) * (petal ? .22f : .30f)); if (size < .002f) continue;
            var one = new Instance(Matrix4x4.CreateScale(size) * turn * Matrix4x4.CreateTranslation(p), new(petal ? Vector3.Lerp(new(.90f, .50f, .60f), new(.92f, .74f, .78f), b) : Vector3.Lerp(new(.55f, .06f, .015f), new(.62f, .26f, .03f), b), 1));
            if (petal) _petals.Set(far * Near + i, one); else if (far == 1) _specks.Set(i, one); else _leaves.Set(i, one);
        }
    }

    // From 0 to 1, with hills about fifteen metres wide.
    private static float Wave(float x, float z) => .5f + .25f * MathF.Sin(x * .19f + 1.7f * MathF.Sin(z * .11f)) + .25f * MathF.Sin(z * .23f + 1.3f * MathF.Sin(x * .13f + 2));

    /// <summary>Fireflies rise from the grass and rest. They shine together, about every four seconds, and the light runs over the marsh in a wave.</summary>
    private void Glow(Canvas canvas, ProjectGame w, float time)
    {
        if (canvas.Scene.Weather is { SnowCover: > .15f }) return; const float wide = 72; var eye = canvas.Eye; int moved = w.Season;
        for (int i = 0; i < Flies; i++)
        {
            var (a, b, c, d) = (Swarm[i].X, Swarm[i].Y, Swarm[i].Z, Swarm[i].W);
            var at = new Vector3(Around(a * wide + 1.3f * MathF.Sin(time * .23f + b * 50) + .4f * MathF.Sin(time * .9f + d * 40), eye.X, wide), 0, Around(b * wide + 1.3f * MathF.Cos(time * .19f + a * 50) + .4f * MathF.Cos(time * .8f + c * 40), eye.Z, wide));
            if (!canvas.Sees(at with { Y = eye.Y }, 3, wide) || Turned(Isle.At(at), moved) != Region.Rain) continue;
            // They keep to swarms, and a few of them fly alone.
            if (Wave(at.X * 1.6f, at.Z * 1.6f) < .42f && d < .85f) continue; if (Blade.Marsh.Edge(at.X, at.Z) < 6) continue; float land = Ground.Height(at.X, at.Z); if (land <= Isle.Sea) continue;
            at.Y = land + .25f + 2.3f * c * c + .3f * MathF.Sin(time * .7f + d * 30); float beat = Part(time / 4 + .10f * d + .035f * (at.X + at.Z * .6f) / 4), shine = Easing.Smooth(beat / .10f) * (1 - Easing.Smooth((beat - .22f) / .33f));
            if (d > .85f) shine = Easing.Smooth((MathF.Sin(time * 1.3f + d * 90) - .1f) / .6f); float far = Vector3.Distance(at, eye); if (shine < .04f || far < 1.1f || Under(at)) continue;
            _flies.Set(i, new(Matrix4x4.CreateScale((.016f + .0012f * far) * (.35f + .65f * shine) * Easing.Smooth((wide / 2 - MathF.Max(MathF.Abs(at.X - eye.X), MathF.Abs(at.Z - eye.Z))) / 5)) * Matrix4x4.CreateTranslation(at), Vector4.One));
        }
    }

    /// <summary>The season that lies on a region. Each great hunt that ends moves all of them on by one: autumn, winter, spring, summer.</summary>
    public static Region Turned(Region at, int moved)
    {
        if (at == Region.Dark) return at;
        ReadOnlySpan<Region> year = [Region.Red, Region.Shut, Region.White, Region.Rain];
        return year[(year.IndexOf(at) + moved) % 4];
    }
}
