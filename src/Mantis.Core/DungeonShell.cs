using System.Numerics;

namespace Mantis.Core;

/// <summary>Turns the cells of a dungeon into as few boxes as possible.</summary>
internal static class DungeonShell
{
    public static LevelShell Build(Dungeon dungeon, DungeonShape shape)
    {
        float cell = shape.Cell, half = shape.WallThickness / 2;
        if (!(shape.WallHeight > 0 && shape.FloorThickness > 0 && shape.WallThickness > 0 && shape.DoorWidth > 0 && shape.DoorHeight > 0) ||
            !float.IsFinite(cell + shape.FloorHeight) || !Physics3D.Finite(shape.Origin))
            throw new ArgumentException("Expected finite sizes above zero.", nameof(shape));
        if (!(shape.DoorWidth + shape.WallThickness <= cell)) throw new ArgumentException("A door and the wall beside it must fit in a cell.", nameof(shape));
        if (dungeon.Floors > 1 && !(shape.FloorHeight <= dungeon.Design.StairLength * cell))
            throw new ArgumentException("The stairs rise by more than 45 degrees. Raise StairLength in the design or Cell, or lower WallHeight.", nameof(shape));
        int width = dungeon.Width, depth = dungeon.Depth;
        List<PhysicsBox> floors = [], walls = [];
        var ramps = new List<WalkRamp>();
        for (int floor = 0; floor < dungeon.Floors; floor++)
        {
            float y = floor * shape.FloorHeight, top = y + shape.WallHeight;
            int level = floor;
            LevelBoxes.Merge(width, depth, (x, z) => HasFloor(dungeon, x, z, level),
                (x0, z0, x1, z1) => floors.Add(Box(x0 * cell, y - shape.FloorThickness, z0 * cell, x1 * cell, y, z1 * cell)));
            if (shape.Roof)
                LevelBoxes.Merge(width, depth, (x, z) => dungeon[x, z, level] >= 0 && dungeon[x, z, level + 1] < 0,
                    (x0, z0, x1, z1) => floors.Add(Box(x0 * cell, top, z0 * cell, x1 * cell, top + shape.FloorThickness, z1 * cell)));

            // Walls stand on the lines between cells. Those along X run through the corners, and those along Z end at them.
            bool WallX(int x, int z) => (dungeon[x, z - 1, level] >= 0 || dungeon[x, z, level] >= 0) &&
                (!dungeon.Joined(x, z - 1, level, LevelSide.South) || dungeon[x, z - 1, level] != dungeon[x, z, level]);
            bool WallZ(int x, int z) => (dungeon[x - 1, z, level] >= 0 || dungeon[x, z, level] >= 0) &&
                (!dungeon.Joined(x - 1, z, level, LevelSide.East) || dungeon[x - 1, z, level] != dungeon[x, z, level]);
            for (int z = 0; z <= depth; z++)
                for (int x = 0; x < width; x++)
                {
                    if (!WallX(x, z)) continue;
                    int start = x;
                    while (x + 1 < width && WallX(x + 1, z)) x++;
                    float from = start * cell - half;
                    for (int i = start; i <= x; i++)
                    {
                        if (!dungeon.Joined(i, z - 1, level, LevelSide.South)) continue;
                        float middle = (i + .5f) * cell;
                        walls.Add(Box(from, y, z * cell - half, middle - shape.DoorWidth / 2, top, z * cell + half));
                        from = middle + shape.DoorWidth / 2;
                        if (shape.DoorHeight < shape.WallHeight)
                            walls.Add(Box(middle - shape.DoorWidth / 2, y + shape.DoorHeight, z * cell - half, from, top, z * cell + half));
                    }
                    walls.Add(Box(from, y, z * cell - half, (x + 1) * cell + half, top, z * cell + half));
                }
            for (int x = 0; x <= width; x++)
                for (int z = 0; z < depth; z++)
                {
                    if (!WallZ(x, z)) continue;
                    // A wall along X that crosses here cuts this one.
                    bool Crossed(int row) => WallX(x - 1, row) || WallX(x, row);
                    int start = z;
                    while (z + 1 < depth && WallZ(x, z + 1) && !Crossed(z + 1)) z++;
                    float from = start * cell + (Crossed(start) ? half : 0), to = (z + 1) * cell - (Crossed(z + 1) ? half : 0);
                    for (int i = start; i <= z; i++)
                    {
                        if (!dungeon.Joined(x - 1, i, level, LevelSide.East)) continue;
                        float middle = (i + .5f) * cell;
                        walls.Add(Box(x * cell - half, y, from, x * cell + half, top, middle - shape.DoorWidth / 2));
                        from = middle + shape.DoorWidth / 2;
                        if (shape.DoorHeight < shape.WallHeight)
                            walls.Add(Box(x * cell - half, y + shape.DoorHeight, middle - shape.DoorWidth / 2, x * cell + half, top, from));
                    }
                    walls.Add(Box(x * cell - half, y, from, x * cell + half, top, to));
                }
        }
        foreach (var stairs in dungeon.Places)
        {
            if (stairs.Type != DungeonPlaceType.Stairs) continue;
            var (ax, az) = Dungeon.StairCell(stairs, 1);
            var (bx, bz) = Dungeon.StairCell(stairs, dungeon.Design.StairLength);
            var min = new Vector2(Math.Min(ax, bx), Math.Min(az, bz)) * cell + new Vector2(shape.Origin.X, shape.Origin.Z);
            var max = new Vector2(Math.Max(ax, bx) + 1, Math.Max(az, bz) + 1) * cell + new Vector2(shape.Origin.X, shape.Origin.Z);
            float slope = shape.FloorHeight / (dungeon.Design.StairLength * cell), foot = shape.Origin.Y + stairs.Floor * shape.FloorHeight;
            bool falls = stairs.Rise is LevelSide.West or LevelSide.North;
            var gradient = (stairs.Rise is LevelSide.East or LevelSide.West ? new Vector2(1, 0) : new Vector2(0, 1)) * (falls ? -slope : slope);
            ramps.Add(new(min, max, falls ? foot + shape.FloorHeight : foot, gradient));
        }
        var doors = dungeon.Doors.Select(door =>
        {
            float y = door.Floor * shape.FloorHeight, high = y + Math.Min(shape.DoorHeight, shape.WallHeight), wide = shape.DoorWidth / 2;
            float x = (door.X + (door.Side == LevelSide.East ? 1 : .5f)) * cell, z = (door.Z + (door.Side == LevelSide.South ? 1 : .5f)) * cell;
            return door.Side == LevelSide.East ? Box(x - half, y, z - wide, x + half, high, z + wide) : Box(x - wide, y, z - half, x + wide, high, z + half);
        });
        var goals = dungeon.Places.OrderBy(p => p != dungeon.Entrance).Select(place =>
        {
            var (x, z) = dungeon.Middle(place);
            return new LevelGoal(place.ToString(), shape.Center(x, z, place.Floor));
        });
        return new([.. floors], [.. walls], [.. ramps], [.. doors], [.. goals]);

        PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) =>
            PhysicsBox.FromBounds(shape.Origin + new Vector3(x0, y0, z0), shape.Origin + new Vector3(x1, y1, z1));
    }

    // The upper floor is open above the stairs.
    private static bool HasFloor(Dungeon dungeon, int x, int z, int floor)
    {
        int id = dungeon[x, z, floor];
        return id >= 0 && (dungeon.Places[id] is not { Type: DungeonPlaceType.Stairs } stairs || stairs.Floor == floor ||
            Dungeon.StairStep(stairs, x, z) == dungeon.Design.StairLength + 1);
    }
}

internal static class LevelBoxes
{
    /// <summary>Cover all chosen cells with rectangles, each cell once. Corners are the first cell and the one after the last.</summary>
    public static void Merge(int width, int depth, Func<int, int, bool> chosen, Action<int, int, int, int> add)
    {
        var left = new bool[width * depth];
        for (int i = 0; i < left.Length; i++) left[i] = chosen(i % width, i / width);
        for (int z = 0; z < depth; z++)
            for (int x = 0; x < width; x++)
            {
                if (!left[z * width + x]) continue;
                int x1 = x + 1, z1 = z + 1;
                while (x1 < width && left[z * width + x1]) x1++;
                while (z1 < depth && left.AsSpan(z1 * width + x, x1 - x).IndexOf(false) < 0) z1++;
                for (int row = z; row < z1; row++) left.AsSpan(row * width + x, x1 - x).Clear();
                add(x, z, x1, z1);
            }
    }
}
