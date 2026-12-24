using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>Draws the island: the ground, close and far, the sea, the woods, and in grey whatever is built on it.</summary>
internal sealed class Land
{
    private const float Close = 200, Woods = 430;
    private const int Patch = 64;
    private static readonly PbrMaterial Plain = new(Vector4.One, 0, .85f), Water = new(new(.05f, .06f, .07f, 1), .1f, .12f);
    private readonly Terrain _near = new(Isle.Shape, 1, 260), _far = new(Low, 8, 220);
    private readonly TerrainGeometry _nearShape, _farShape;
    private readonly Mesh _trunk = Solid.Cone(1, .55f, 1, 8).With(Plain), _crown = Solid.Cone(1, 1, 8).With(Plain), _stone = Solid.Sphere(1, 9, 6).With(Plain), _box = Solid.Box(new(1)).With(Plain), _post = Solid.Cylinder(1, 1, 10).With(Plain), _water = Solid.Box(new(1)).With(Water);
    private readonly Batch _sea;
    private readonly Batch[] _stream;
    private readonly Dictionary<(int, int), (Batch[] Close, Batch[] Far)> _patches = [];
    private readonly Dictionary<string, Batch> _places = [];
    private Vector3 _was = new(1e6f);

    public Land()
    {
        _nearShape = new(_near, Tint) { Material = Plain };
        _farShape = new(_far, Tint) { Material = Plain };
        _sea = new(_water, [new(Matrix4x4.CreateScale(9000, 1, 9000) * Matrix4x4.CreateTranslation(Isle.Middle + new Vector3(0, Isle.Sea - .5f, 0)), Vector4.One)]) { StaticTransforms = true };
        static Matrix4x4 Box(Vector3 size, Vector3 at, float turn = 0) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
        _stream =
        [
            // The den: a black mouth between two rocks. The camp: a roof on two posts, a box, a cold hearth.
            new(_box, [
                new(Box(new(6, 4.5f, .5f), Ground.On(Valley.Cave, 2) + new Vector3(0, 0, -.9f)), new(.01f, .01f, .012f, 1)), new(Box(new(9, 1.6f, 4), Ground.On(Valley.Cave, 5.1f)), new(.25f, .255f, .27f, 1)),
                new(Box(new(3.8f, .08f, 2.2f), Ground.On(Valley.Camp + new Vector3(1, 0, -2), 2.05f)), Canvas.Wood), new(Box(new(.9f, .45f, .5f), Ground.On(Valley.Camp + new Vector3(-.4f, 0, -.4f), .2f), .3f), Canvas.Wood),
                .. Enumerable.Range(0, 7).Select(i => new Instance(Box(new(.22f), Ground.On(Valley.Camp + new Vector3(-1.6f + .5f * MathF.Sin(i * .9f), 0, 1.2f + .5f * MathF.Cos(i * .9f)), .08f), i), new(.3f, .3f, .3f, 1)))
            ]) { StaticTransforms = true },
            // The water of the stream lies a little under its banks.
            new(_water, [.. Enumerable.Range(-9, 20).Select(i => { float x = i * 5; float z = Valley.StreamZ + (SeededNoise.Value(new Vector2(x / 14, 3), 8) - .5f) * 5; return new Instance(Box(new(5.4f, .1f, 4.2f), Ground.On(new(x, 0, z), .12f)), Vector4.One); })]) { StaticTransforms = true }
        ];
    }

    /// <summary>The far land lies a little lower, so that it never comes through the close one.</summary>
    private static float Low(float x, float z)
    {
        float h = Isle.Shape(x, z);
        foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(-7, 0), (7, 0), (0, -7), (0, 7)]) h = MathF.Min(h, Isle.Shape(x + a, z + b));
        return h - 1;
    }

    private static readonly Vector3[] Grass = [new(.23f, .15f, .08f), new(.07f, .15f, .05f), new(.17f, .2f, .1f), new(.6f, .63f, .68f), new(.1f, .1f, .11f)], Leaves = [new(.42f, .09f, .02f), new(.05f, .13f, .035f), new(.55f, .34f, .38f), new(.42f, .46f, .5f), new(.09f, .1f, .1f)];

    /// <summary>The colour of a season at a point. The regions flow into each other where they meet.</summary>
    private static Vector3 Of(Vector3[] colors, Vector3 p)
    {
        float wave = (SeededNoise.Value(new Vector2(p.X / 40, p.Z / 40), 33) - .5f) * 80;
        float east = Math.Clamp((p.X - Isle.Middle.X + wave) / 120 + .5f, 0, 1), north = Math.Clamp((Isle.Middle.Z - p.Z + wave) / 120 + .5f, 0, 1), dark = Math.Clamp((320 - Far(p, Isle.Middle) + wave * .4f) / 60, 0, 1);
        return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(colors[2], colors[1], east), Vector3.Lerp(colors[3], colors[0], east), north), colors[4], dark);
    }

    private static Vector4 Tint(Vector3 p, Vector3 n)
    {
        float road = Math.Clamp((MathF.Min(Isle.RoadOff(p.X, p.Z), p.X > -140 && p.Z > -380 ? Valley.Near(p).Off + .6f : 99) - 1.4f) / 1.6f, 0, 1), speck = SeededNoise.Value(new Vector2(p.X * .8f, p.Z * .8f), 9);
        var c = Of(Grass, p);
        c = Vector3.Lerp(new(.16f, .16f, .165f), c, Math.Clamp((n.Y - .62f) / .16f, 0, 1));
        c = Vector3.Lerp(new(.36f, .33f, .27f), c, Math.Clamp((p.Y - Isle.Sea - 1.2f) / 1.4f, 0, 1));
        c = Vector3.Lerp(new(.24f, .2f, .15f), c, road);
        return new(c * (.8f + .4f * speck), 1);
    }

    public void Draw(Canvas canvas, ProjectGame w)
    {
        var scene = canvas.Scene; var eye = canvas.Eye;
        // After a jump everything close has to be there at once. While one walks, a little comes in every picture.
        bool jump = Vector3.Distance(eye, _was) > 60; _was = eye;
        _near.Stream(new(eye.X, eye.Z), Close, jump ? int.MaxValue : 1);
        _far.Stream(new(Isle.Middle.X, Isle.Middle.Z), 1500, jump ? int.MaxValue : 1);
        _farShape.AppendVisible(scene, 1280, 720);
        _nearShape.AppendVisible(scene, 1280, 720);
        scene.Batches.Add(_sea);
        if (Far(eye, Valley.Camp) < 420) scene.Batches.AddRange(_stream);

        int x0 = (int)MathF.Floor((eye.X - Woods) / Patch), z0 = (int)MathF.Floor((eye.Z - Woods) / Patch), many = (int)(Woods * 2 / Patch) + 1, left = jump ? int.MaxValue : 1;
        for (int i = x0; i <= x0 + many; i++)
            for (int k = z0; k <= z0 + many; k++)
            {
                var middle = new Vector3((i + .5f) * Patch, eye.Y, (k + .5f) * Patch);
                float far = Far(middle, eye);
                if (far > Woods) continue;
                if (!_patches.TryGetValue((i, k), out var patch)) { if (left-- <= 0) continue; _patches[(i, k)] = patch = Grow(i, k); }
                if (far < 130) scene.Batches.AddRange(patch.Close); else scene.Batches.AddRange(patch.Far);
            }
        if (_patches.Count > 500) foreach (var key in _patches.Keys.Where(q => Far(new((q.Item1 + .5f) * Patch, 0, (q.Item2 + .5f) * Patch), eye) > Woods * 1.5f).ToArray()) _patches.Remove(key);

        foreach (var place in Isle.Places)
        {
            if (Far(place.At, eye) > 900) continue;
            if (!_places.TryGetValue(place.Id, out var batch))
            {
                static Instance Of(Block b) => new(Matrix4x4.CreateScale(b.Half * 2) * new Matrix4x4(-b.Front.Z, 0, b.Front.X, 0, 0, 1, 0, 0, b.Front.X, 0, b.Front.Z, 0, 0, 0, 0, 1) * Matrix4x4.CreateTranslation(b.Middle), b.Color);
                _places[place.Id] = batch = new(_box, [.. place.Plan.Blocks.Where(b => b.Color.W > 0).Select(Of)]) { StaticTransforms = true };
            }
            if (batch.Instances.Length > 0) scene.Batches.Add(batch);
        }
    }

    /// <summary>The trees and stones of one patch of the wood, with all branches for close and one cone for far.</summary>
    private (Batch[], Batch[]) Grow(int i, int k)
    {
        List<Instance> trunks = [], crowns = [], stones = [], posts = [], cones = [];
        const int n = Patch / 16;
        for (int x = i * n; x < i * n + n; x++)
            for (int z = k * n; z < k * n + n; z++)
                foreach (var p in Ground.In(x, z).Pillars)
                {
                    float wide = .8f + p.Radius;
                    if (p.Kind == Pillar.Boulder) stones.Add(new(Matrix4x4.CreateScale(p.Radius * 1.04f, p.Height, p.Radius * 1.04f) * Matrix4x4.CreateRotationY(p.Seed) * Matrix4x4.CreateTranslation(p.Foot), new(.27f, .275f, .29f, 1)));
                    else if (p.Kind == Pillar.Post) posts.Add(new(Matrix4x4.CreateScale(p.Radius, p.Height, p.Radius) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height / 2, 0)), Canvas.Wood));
                    else
                    {
                        var leaf = new Vector4(Of(Leaves, p.Foot) * (.75f + .5f * SeededNoise.At(p.Seed, 2)), 1);
                        trunks.Add(new(Matrix4x4.CreateScale(p.Radius, p.Height + .6f, p.Radius) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height / 2 - .5f, 0)), new(.16f, .13f, .11f, 1)));
                        for (int c = 0; c < 3; c++) crowns.Add(new(Matrix4x4.CreateScale((2.7f - c * .65f) * wide, 3.6f, (2.7f - c * .65f) * wide) * Matrix4x4.CreateRotationY(p.Seed + c) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height * (.55f + .2f * c), 0)), leaf));
                        cones.Add(new(Matrix4x4.CreateScale(2.3f * wide, p.Height * .75f, 2.3f * wide) * Matrix4x4.CreateRotationY(p.Seed) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height * .68f, 0)), leaf));
                    }
                }
        Batch[] All(params (Mesh Mesh, List<Instance> All)[] parts) => [.. parts.Where(q => q.All.Count > 0).Select(q => new Batch(q.Mesh, [.. q.All]) { StaticTransforms = true })];
        return (All((_trunk, trunks), (_crown, crowns), (_stone, stones), (_post, posts)), All((_crown, cones), (_trunk, trunks)));
    }
}
