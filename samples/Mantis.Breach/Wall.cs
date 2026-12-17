namespace Mantis.Breach;

/// <summary>One occupancy rule drives both collision and the stone instances.</summary>
internal static class Wall
{
    internal const int Rows = 8;
    internal const int Columns = 9;
    internal const float Height = .45f;

    // A narrow foot, a wider fracture at shoulder level and an intact lintel.
    private static ReadOnlySpan<int> Radius => [1, 1, 2, 1, 1, 0, 0, -1];

    internal static bool Solid(int column, int row, bool breached) =>
        !breached || Math.Abs(column) > Radius[row];

    internal static bool IsBlocked(float x, float y, bool breached)
    {
        if (!(x >= -Columns / 2f && x < Columns / 2f && y >= 0 && y < Rows * Height))
            return false;
        return Solid((int)MathF.Floor(x + .5f), (int)(y / Height), breached);
    }

    internal static bool CanCross(bool breached)
    {
        // The player's width fits inside column zero. Test all rows intersecting the body.
        for (int row = 0; row * Height < 1.8f; row++)
            if (Solid(0, row, breached))
                return false;
        return true;
    }
}
