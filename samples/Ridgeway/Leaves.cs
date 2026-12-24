using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// Leaves and petals in the air. seasonLeaf takes a leaf away in the moment it falls, so this lets one go from the same
/// tree on the same day. Where each is follows from the tick alone.
/// </summary>
internal sealed class Leaves(ProjectGame game, Terrain terrain)
{
    private const float Reach = 62, Cell = 8, Sink = 1.7f, Rest = .8f;
    private const int PerTree = 34;

    private readonly record struct Crown(Vector3 Root, float Scale, int Kind, Vector3 Tint);

    // One leaf of each kind and a petal, cut out of the scanned pictures.
    private readonly Mesh[] _shapes = [.. Enumerable.Range(0, 4).Select(row => new Mesh(
        [Corner(-1, -1, row), Corner(1, -1, row), Corner(-1, 1, row), Corner(1, 1, row)], [0, 1, 2, 1, 3, 2])
        { Material = new PbrMaterial(Vector4.One, 0, .8f) { Translucency = new(.55f), TranslucencyDepth = .6f }, Maps = Scans.Foliage, Uv1 = new Vector2[4] })];
    private static Vertex Corner(int x, int z, int row) => new(new(x, .22f * x * x * z * z * (x * z), z), Vector3.UnitY, Vector4.One, new((3.5f + .48f * x) / 4, (row + .5f - .48f * z) / 4));

    private readonly TerrainScatter[] _woods = [.. Enumerable.Range(0, Plants.Kinds.Length).Select(game.Trees)];
    private readonly List<ScatterPoint> _points = [];
    private readonly List<Crown> _crowns = [];
    private readonly List<Instance>[] _air = [[], [], [], []];
    private Vector2 _center = new(float.NaN);

    public void Append(Scene scene, Vector3 around, double tick)
    {
        float year = Almanac.Season(tick).Year;
        bool autumn = year is > .57f and < .8f, blossom = year is > .08f and < .21f;
        if (!autumn && !blossom) return;
        var center = new Vector2(Floor(around.X / Cell) + .5f, Floor(around.Z / Cell) + .5f) * Cell;
        if (center != _center) Gather(_center = center);
        var season = Almanac.Season(tick);
        foreach (var kind in _air) kind.Clear();
        foreach (var crown in _crowns)
        {
            var kind = Plants.Kinds[crown.Kind];
            if (blossom && !kind.Blooms) continue;
            float own = season.At(crown.Root).Year;
            for (int i = 0; i < PerTree; i++)
            {
                float order = (i + .5f) / PerTree;
                // Solve the smooth step of the season, and that of the blossom in Plants.cs, for the day of this leaf.
                float day = autumn ? .6f + .13f * Unsmooth(1 - order) : .105f + .06f * Unsmooth(order);
                float age = (own - day) * Almanac.TicksPerYear / 60;
                if (age < 0 || age > 9) continue;
                Fall(crown, kind, i, order, age, tick, autumn);
            }
        }
        for (int k = 0; k < _air.Length; k++)
            if (_air[k].Count > 0) scene.Batches.Add(new(_shapes[k], [.. _air[k]]) { Passes = RenderPass.Color, Id = "falling" });
    }

    private void Fall(in Crown crown, Broadleaf kind, int i, float order, float age, double tick, bool leaf)
    {
        float a = i * 2.399f + crown.Root.X, b = Part(i * .7549f + crown.Root.Z), c = Part(i * .5698f + crown.Root.X);
        var from = new Vector3(Cos(a) * Sqrt(b) * kind.Reach * .85f, float.Lerp(kind.First + .4f, kind.Height * .9f, c), Sin(a) * Sqrt(b) * kind.Reach * .85f) * crown.Scale + crown.Root;
        float sink = Sink * (leaf ? 1 : .7f) * (.8f + .4f * b);
        // The wind that has blown since it let go carries it along.
        var drift = Almanac.Weather.Wind(tick).Velocity * .3f * (.7f + .6f * c);
        Vector3 At(float t) => from + new Vector3(drift.X * t + .35f * Sin(t * 2.6f + a), -sink * t - .18f * Sin(t * 5.2f + 2 * a), drift.Y * t + .35f * Cos(t * 2.1f + b * 9));
        var at = At(age);
        if (!terrain.FindSurface(at.X, at.Z, out float ground, out _)) return;
        float above = at.Y - ground - .05f, size = leaf ? kind.LeafSize * .19f : .055f;
        var turn = CreateFromYawPitchRoll(a + age * 1.3f, .9f * Sin(age * 2.6f + a), 1.1f * Sin(age * 3.4f + b * 7));
        if (above < 0)
        {
            // It landed. It stays where it met the ground until those that lie there have taken its place.
            float landed = age + above / sink;
            if (age - landed > Rest) return;
            at = At(landed);
            if (!terrain.FindSurface(at.X, at.Z, out ground, out _)) return;
            at.Y = ground + .05f;
            turn = CreateRotationY(a + landed * 1.3f);
        }
        var color = leaf ? kind.Leaf * kind.Autumn * crown.Tint * (.8f + .4f * b) / .42f : Vector3.One;
        _air[leaf ? crown.Kind : 3].Add(new(CreateScale(size) * turn * CreateTranslation(at), new(color, 1)));
    }

    private void Gather(Vector2 center)
    {
        _crowns.Clear();
        for (int k = 0; k < _woods.Length; k++)
        {
            _points.Clear();
            _woods[k].Collect(terrain, center - new Vector2(Reach), center + new Vector2(Reach), _points);
            foreach (var p in _points) _crowns.Add(new(p.Position, p.Scale, k, Plants.Tint(p)));
        }
    }

    private static float Part(float x) => x - Floor(x);
    // The inverse of t * t * (3 - 2 * t).
    private static float Unsmooth(float s) => .5f - Sin(Asin(1 - 2 * s) / 3);
}
