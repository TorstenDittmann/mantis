using System.Numerics;
using System.Text;

namespace Mantis.Core;

/// <summary>Streets, squares and lots. Made by <see cref="TownDesign.Generate"/>. X of a Vector2 is X in the world and Y is Z.</summary>
public sealed class Town
{
    internal Town(TownDesign design, TownStreet[] streets, TownJunction[] junctions, TownRect[] squares, TownLot[] lots, Vector2[] gates) =>
        (Design, Streets, Junctions, Squares, Lots, Gates) = (design, streets, junctions, squares, lots, gates);

    public TownDesign Design { get; }
    public IReadOnlyList<TownStreet> Streets { get; }
    public IReadOnlyList<TownJunction> Junctions { get; }
    /// <summary>Open blocks with a street on at least two sides.</summary>
    public IReadOnlyList<TownRect> Squares { get; }
    public IReadOnlyList<TownLot> Lots { get; }
    /// <summary>Where main streets leave the town.</summary>
    public IReadOnlyList<Vector2> Gates { get; }

    /// <summary>The places of the town as a graph: first all streets, then the squares, then the lots.</summary>
    public LevelGraph Graph()
    {
        var graph = new LevelGraph();
        foreach (var street in Streets) graph.AddPlace($"street {street.Id}");
        foreach (var square in Squares) graph.AddPlace($"square at {square.X}, {square.Z}");
        foreach (var lot in Lots) graph.AddPlace(Name(lot));
        foreach (var junction in Junctions) graph.Link(junction.StreetA, junction.StreetB);
        for (int i = 0; i < Squares.Count; i++)
            foreach (var street in Streets)
                if (Touch(Squares[i], street.Area)) graph.Link(Streets.Count + i, street.Id);
        foreach (var lot in Lots) graph.Link(Streets.Count + Squares.Count + lot.Id, lot.Street.Id);
        return graph;
    }

    /// <summary>Walk from the first main street. Complete for every generated town.</summary>
    public LevelReach Reach() => Graph().Explore(0);

    private static string Name(TownLot lot) => $"{lot.Kind?.Name ?? "empty lot"} at {lot.Area.X}, {lot.Area.Z}";

    // They share more than a corner.
    internal static bool Touch(TownRect a, TownRect b)
    {
        int x = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X), z = Math.Min(a.Z + a.Depth, b.Z + b.Depth) - Math.Max(a.Z, b.Z);
        return x == 0 && z > 0 || z == 0 && x > 0;
    }

    /// <summary>
    /// The ground, a box for each building, and goals at the gates, on the squares and in front of every lot. It holds
    /// what a game needs to walk through the town, so replace the boxes where buildings can be entered.
    /// </summary>
    public LevelShell Shell(Vector3 origin = default)
    {
        if (!Physics3D.Finite(origin)) throw new ArgumentOutOfRangeException(nameof(origin));
        var ground = PhysicsBox.FromBounds(origin - Vector3.UnitY, origin + new Vector3(Design.Width, 0, Design.Depth));
        var buildings = Lots.Where(l => l.Building is not null).Select(l =>
        {
            var b = l.Building!.Value;
            return PhysicsBox.FromBounds(origin + new Vector3(b.X, 0, b.Z), origin + new Vector3(b.X + b.Width, l.Kind!.Height, b.Z + b.Depth));
        });
        var goals = new List<LevelGoal>();
        foreach (var gate in Gates) goals.Add(new("gate", At(gate)));
        foreach (var square in Squares) goals.Add(new($"square at {square.X}, {square.Z}", At(square.Center)));
        foreach (var lot in Lots) goals.Add(new(Name(lot), At(lot.Step)));
        return new([ground], [.. buildings], [], [], [.. goals]);

        Vector3 At(Vector2 p) => origin + new Vector3(p.X, 0, p.Y);
    }

    /// <summary>
    /// A map for logs and tests with a character per unit: = is a main street, - another one, o a square, a dot the ground
    /// of a lot, and a building shows the first letter of its kind.
    /// </summary>
    public override string ToString()
    {
        var map = new char[Design.Depth, Design.Width];
        foreach (var street in Streets) Fill(street.Area, street.Main ? '=' : '-');
        foreach (var square in Squares) Fill(square, 'o');
        foreach (var lot in Lots)
        {
            Fill(lot.Area, '.');
            if (lot.Building is { } building) Fill(building, lot.Kind!.Name is { Length: > 0 } name ? name[0] : '?');
            // Its border, so that neighbors can be told apart.
            var a = lot.Area;
            for (int x = a.X; x < a.X + a.Width; x++) Edge(a.Z, x);
            for (int z = a.Z; z < a.Z + a.Depth; z++) Edge(z, a.X);
        }
        var text = new StringBuilder();
        for (int z = 0; z < Design.Depth; z++)
        {
            for (int x = 0; x < Design.Width; x++) text.Append(map[z, x] == 0 ? ' ' : map[z, x]);
            text.Append('\n');
        }
        return text.ToString();

        void Edge(int z, int x) => map[z, x] = map[z, x] == '.' ? ',' : map[z, x];
        void Fill(TownRect r, char c)
        {
            for (int z = r.Z; z < r.Z + r.Depth; z++)
                for (int x = r.X; x < r.X + r.Width; x++) map[z, x] = c;
        }
    }
}
