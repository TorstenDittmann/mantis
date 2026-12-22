using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static MantisProject.Level;

namespace MantisProject;

/// <summary>The scanned plants, furniture and crockery, and where they stand. See ASSETS.md for their sources.</summary>
internal static class Props
{
    private static readonly ModelScene Scans = Scenes.Load("scenery");

    /// <summary>The geranium's leaves also make the ivy.</summary>
    public static SurfaceMaps Leaves => Scans.Primitives.Single(p => p.MaterialName == "potted_plant_01_leaves").Mesh.Maps!;

    private const float Quarter = PI / 2;
    private static readonly Vector3 Table = new(1.7f, .8f, -16.2f);

    /// <summary>Every prop stands on its own origin. A turn of zero faces +Z.</summary>
    private static readonly (string Name, Vector3 At, float Turn, float Scale)[] Places =
    [
        ("olive", Level.Tree + new Vector3(0, .3f, 0), 2.1f, .84f),
        // Around the square.
        ("geranium", new(-2.8f, 0, North + .52f), .6f, 1), ("geranium", new(2.85f, 0, North + .5f), 2.7f, .92f),
        ("arum", new(3.62f, 0, North + .5f), 1.1f, .8f), ("arum", new(7.35f, 0, 6.35f), -2, .95f), ("arum", new(-7.45f, 0, 3.4f), 2.2f, .9f),
        ("geranium", new(7.5f, 0, -5.6f), 1.4f, .85f), ("fern", new(7.35f, 0, -4.7f), 0, .7f), ("fern", new(-6.1f, 0, North + .4f), 1.9f, .75f),
        ("can", new(-6.95f, 0, 3.95f), .7f, 1.1f),
        ("cafe", new(6.75f, 0, 3.5f), .06f, 1), ("jug", new(6.78f, .745f, 3.35f), 2.2f, .7f),
        ("barrel", new(-7.12f, 0, 8.2f), .4f, 1), ("barrel", new(-6.38f, 0, 8.42f), 2.4f, .94f), ("chest", new(-7.35f, 0, 6.85f), 0, .85f),
        // On the terrace.
        ("geranium", new(-11.1f, TerraceTop, -2), 1, 1), ("arum", new(-11.1f, TerraceTop, 1.4f), 2.6f, 1), ("geranium", new(-11.1f, TerraceTop, 7.7f), 4, .95f),
        ("bench", new(-11.2f, TerraceTop, 6.1f), Quarter, 1),
        // The shop window.
        ("vase", new(8.62f, .5f, 2.3f), 0, 1), ("ewer", new(8.55f, .5f, 2.85f), .8f, .9f), ("crock", new(8.6f, .5f, 3.4f), 0, 1), ("basket", new(8.55f, .5f, 3.98f), Quarter, 1),
        ("urn", new(8.62f, .5f, 4.45f), 0, 1), ("vase", new(8.6f, .5f, 4.9f), 1.4f, .9f),
        ("books", new(8.72f, 1.34f, 2.5f), -Quarter, 1), ("crock", new(8.72f, 1.34f, 3.2f), 1, .8f), ("candles", new(8.72f, 1.34f, 3.7f), Quarter, 1),
        ("jug", new(8.72f, 1.34f, 4.2f), 2, 1), ("urn", new(8.72f, 1.34f, 4.65f), 0, .9f), ("urn", new(8.72f, 1.34f, 4.95f), 0, .8f),
        // The hall.
        ("cabinet", new(-3.15f, 0, HallBack + .36f), 0, 1), ("clock", new(3.35f, 0, HallBack + .24f), 0, 1),
        ("armchair", new(-1.75f, 0, -17.2f), .9f, 1), ("chair", new(3.12f, 0, -16.2f), -Quarter, .9f),
        ("candles", Table + new Vector3(.62f, 0, -.3f), .3f, 1), ("jug", Table + new Vector3(-.62f, 0, -.36f), 2.6f, 1), ("plate", Table + new Vector3(.15f, 0, .3f), 0, 1),
        ("chandelier", new(1.7f, HallTop - .32f - .88f * 1.25f, -16.2f), .4f, 1.25f),
        ("basket", new(1.72f, 0, HallBack + .42f), .2f, 1.5f), ("vase", new(4.1f, 0, -13.9f), 0, 1.4f),
        ("portrait", new(-HallHalf + .05f, 1.62f, -15.65f), Quarter, 1.15f), ("landscape", new(HallHalf - .02f, 1.6f, -15.2f), -Quarter, 1.7f),
    ];

    /// <summary>Window boxes: the middle of the sill and the way it faces.</summary>
    private static readonly (Vector3 At, float Turn)[] Sills =
        [(new(-4.65f, 4.76f, North + .16f), 0), (new(4.65f, 4.76f, North + .16f), 0), (new(East - .16f, 4.61f, 2.45f), -Quarter), (new(East - .16f, 4.61f, -4.75f), -Quarter)];

    public static void Place(List<Batch> batches)
    {
        var places = new Dictionary<string, List<Instance>>();
        void Put(string name, Matrix4x4 at)
        {
            if (!places.TryGetValue(name, out var list)) places[name] = list = [];
            list.Add(new(at, Vector4.One));
        }
        foreach (var (name, at, turn, scale) in Places) Put(name, CreateScale(scale) * CreateRotationY(turn) * CreateTranslation(at));
        // A pot of gazanias on either side of the bench and one at the foot of the stair.
        foreach (var at in (ReadOnlySpan<Vector3>)[new(-6.15f, 0, -1.9f), new(3.35f, 0, North + 1), new(-10.9f, TerraceTop, 5.05f), new(-10.95f, TerraceTop, 7.1f), new(7.3f, 0, 1.2f)])
        {
            Put("pot", CreateScale(1.25f) * CreateRotationY(at.Z) * CreateTranslation(at));
            Put("gazania", CreateScale(.95f, 1.2f, .95f) * CreateRotationY(at.X) * CreateTranslation(at + new Vector3(0, .235f, 0)));
        }
        foreach (var (at, turn) in Sills)
        {
            var sill = CreateRotationY(turn) * CreateTranslation(at);
            Put("planter", CreateScale(.86f, .5f, .5f) * sill);
            for (int i = 0; i < 4; i++) Put("periwinkle", CreateScale(1.15f) * CreateRotationY(i * 1.9f + at.X) * CreateTranslation(-.36f + i * .24f, .17f, .02f) * sill);
        }
        foreach (var part in Scans.Primitives)
            if (places.TryGetValue(part.MeshName, out var list)) batches.Add(new(part.Mesh, [.. list]) { Id = part.MeshName });
    }
}
