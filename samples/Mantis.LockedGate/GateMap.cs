namespace Mantis.LockedGate;

/// <summary>The room at tick zero. Coordinates start at the top left and increase east and south.</summary>
public static class GateMap
{
    private const string Tiles =
        "#######" +
        "#..#..#" +
        "#.PG.E#" +
        "#.K#..#" +
        "#######";

    public const int Width = 7;
    public static int Height => Tiles.Length / Width;
    public static (int X, int Y) Start { get; } = Find('P');
    public static (int X, int Y) Gate { get; } = Find('G');

    /// <summary>Returns a static map marker. Use GateState for the player, key and gate during play.</summary>
    public static char TileAt(int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < Height ? Tiles[y * Width + x] : '#';

    private static (int X, int Y) Find(char marker)
    {
        int index = Tiles.IndexOf(marker);
        return (index % Width, index / Width);
    }
}
