using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace Mantis.LockedGate.View;

/// <summary>Build the garden from the same tiles used by the headless simulation.</summary>
internal static class Diorama
{
    private static readonly Assets Models = Assets.Load(typeof(Diorama).Assembly);
    private static readonly (Mesh Mesh, Instance[] Instances)[] Island = BuildIsland();

    public static Mesh Player => Models.Mesh("keeper");
    public static Mesh Gate => Models.Mesh("lock");
    public static Mesh Key => Models.Mesh("key");

    public static void DrawIsland(Scene scene)
    {
        foreach (var (mesh, instances) in Island)
            scene.Add(mesh, instances);
    }

    private static (Mesh, Instance[])[] BuildIsland()
    {
        Dictionary<Mesh, List<Instance>> groups = [];
        for (int row = 0; row < GateMap.Height; row++)
        for (int col = 0; col < GateMap.Width; col++)
        {
            int x = col - 3, z = row - 2;
            int seed = row * GateMap.Width + col;
            if (GateMap.TileAt(col, row) != '#')
            {
                Place("path", x, 0, z);
                continue;
            }

            // The near parapet steps down to keep the key visible.
            float floor = z == 2 ? -.19f : 0;
            float turn = z == 2 ? 0 : z == -2 ? MathF.PI : MathF.Sign(x) * MathF.PI / 2;
            Place("terrace", x, floor, z, turn);
            float top = floor + .348f;
            if (Math.Abs(x) == 3 && z == -2)
                Place("cherry", x, top, z, x < 0 ? .3f : 2.8f, .92f);
            else if ((Math.Abs(x) == 3 && z == 2) || (Math.Abs(x) == 2 && z == -2))
                Place("lantern", x, top, z);
            else
                Place("garden", x, top, z, MathF.PI / 2 * (seed % 4), .77f + .09f * (seed % 3));

            if ((Math.Abs(x) == 3 || Math.Abs(z) == 2) && seed % 3 != 0)
            {
                var edge = Vector3.Transform(new Vector3(.29f, top, .54f), CreateRotationY(turn));
                Place("vine", x + edge.X, top, z + edge.Z, turn, .68f + .14f * (seed % 5));
            }
        }

        Place("moonwell", 2, 0, 0, .28f);
        Place("post", 0, 0, -.58f);
        Place("post", 0, 0, .58f);
        return groups.Select(pair => (pair.Key, pair.Value.ToArray())).ToArray();

        void Place(string id, float x, float y, float z, float turn = 0, float scale = 1)
        {
            var mesh = Models.Mesh(id);
            if (!groups.TryGetValue(mesh, out var instances))
                groups.Add(mesh, instances = []);
            var transform = CreateScale(scale) * CreateRotationY(turn) * CreateTranslation(x, y, z);
            instances.Add(new(transform, Vector4.One));
        }
    }
}
