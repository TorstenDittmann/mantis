namespace Mantis.Core;

/// <summary>One attempt at a dungeon.</summary>
internal sealed class DungeonBuilder(DungeonDesign design, SeededRandom random, LevelLog log)
{
    private const int Rock = -1, Closed = -2, Path = -3;
    private static readonly (int X, int Z)[] Steps = [(0, -1), (1, 0), (0, 1), (-1, 0)];   // In the order of LevelSide.

    private sealed record Room(RoomKind? Kind, RoomSpot Spot, LevelSide Rise);

    private readonly int _width = design.Width, _depth = design.Depth, _layer = design.Width * design.Depth;
    private readonly int[] _cells = new int[design.Width * design.Depth * design.Floors];
    private readonly List<Room> _rooms = [];
    private readonly HashSet<(int Cell, LevelSide Side)> _doors = [];
    private readonly long[] _sums = new long[(design.Width + 1) * (design.Depth + 1)];
    private int[] _cost = [], _from = [];

    public Dungeon? Build()
    {
        for (int i = 0; i < _cells.Length; i++)
            _cells[i] = design.Area?.Invoke(i % _width, i % _layer / _width, i / _layer) == false ? Closed : Rock;
        return PlaceRooms() && JoinRooms() ? Finish() : null;
    }

    // ---- Rooms

    private bool PlaceRooms()
    {
        // Rooms that must be there come first, the largest before the others. Stairs need little space but must fit on two floors.
        var kinds = new List<RoomKind>();
        foreach (var kind in design.Kinds)
            for (int i = 0; i < kind.Least; i++) kinds.Add(kind);
        kinds = [.. kinds.OrderByDescending(k => k.MinWidth * k.MinDepth)];
        foreach (var kind in kinds)
            if (!PlaceRoom(kind)) return NoSpace(kind.Name);
        var stairs = new List<Room>();
        for (int floor = 0; floor + 1 < design.Floors; floor++)
            for (int i = 0; i < design.Stairs; i++)
            {
                if (PlaceStairs(floor) is not { } placed) return NoSpace("stairs");
                stairs.Add(placed);
            }
        var weights = new float[design.Kinds.Count];
        while (_rooms.Count < design.Rooms)
        {
            for (int i = 0; i < weights.Length; i++)
            {
                var kind = design.Kinds[i];
                weights[i] = _rooms.Count(r => r.Kind == kind) < kind.Most ? kind.Weight : 0;
            }
            bool placed = false;
            while (!placed)
            {
                if (!weights.Any(w => w > 0)) return NoSpace("another room");
                int pick = random.PickWeighted(weights);
                placed = PlaceRoom(design.Kinds[pick]);
                weights[pick] = 0;
            }
        }
        // Stairs come after the rooms in the list of places.
        for (int i = 0; i < stairs.Count; i++)
        {
            var s = stairs[i].Spot;
            for (int floor = s.Floor; floor <= s.Floor + 1; floor++) Fill(s with { Floor = floor }, _rooms.Count);
            _rooms.Add(stairs[i]);
        }
        return true;

        bool NoSpace(string what)
        {
            log.Fail("rooms", $"No space for {what} after {_rooms.Count} of {design.Rooms} rooms.");
            return false;
        }
    }

    private bool PlaceRoom(RoomKind kind)
    {
        // A random size first, then the smallest one.
        int width = random.Next(kind.MinWidth, kind.MaxWidth + 1), depth = random.Next(kind.MinDepth, kind.MaxDepth + 1);
        bool turn = kind.Turns && random.Chance(.5f);
        return Try(width, depth, turn) || kind.Turns && Try(width, depth, !turn) ||
            (width, depth) != (kind.MinWidth, kind.MinDepth) && (Try(kind.MinWidth, kind.MinDepth, turn) || kind.Turns && Try(kind.MinWidth, kind.MinDepth, !turn));

        bool Try(int w, int d, bool turned)
        {
            if (turned) (w, d) = (d, w);
            if (FindSpot(w, d, design.Floors, twoFloors: false, kind.Where) is not { } spot) return false;
            Fill(spot, _rooms.Count);
            _rooms.Add(new(kind, spot, default));
            return true;
        }
    }

    private Room? PlaceStairs(int floor)
    {
        int length = design.StairLength + 2;
        bool alongX = random.Chance(.5f);
        for (int i = 0; i < 2; i++, alongX = !alongX)
        {
            if (FindSpot(alongX ? length : 1, alongX ? 1 : length, floor, twoFloors: true, null) is not { } spot) continue;
            Fill(spot, int.MaxValue);
            Fill(spot with { Floor = floor + 1 }, int.MaxValue);
            bool back = random.Chance(.5f);
            return new(null, spot, alongX ? back ? LevelSide.West : LevelSide.East : back ? LevelSide.North : LevelSide.South);
        }
        return null;
    }

    private void Fill(RoomSpot spot, int id)
    {
        for (int z = spot.Z; z < spot.Z + spot.Depth; z++)
            Array.Fill(_cells, id, spot.Floor * _layer + z * _width + spot.X, spot.Width);
    }

    /// <summary>One of all free spots, each equally likely. For a room, <paramref name="floors"/> is the number of floors to look at, for stairs the lower floor.</summary>
    private RoomSpot? FindSpot(int width, int depth, int floors, bool twoFloors, Func<RoomSpot, bool>? where)
    {
        RoomSpot? found = null;
        int count = 0;
        for (int floor = twoFloors ? floors : 0; floor < (twoFloors ? floors + 1 : floors); floor++)
        {
            // Two sums over all cells before each corner: rooms in the low bits and closed cells in the high bits.
            for (int z = 0; z < _depth; z++)
            {
                long row = 0;
                for (int x = 0; x < _width; x++)
                {
                    int at = floor * _layer + z * _width + x;
                    row += Weigh(_cells[at]) + (twoFloors ? Weigh(_cells[at + _layer]) : 0);
                    _sums[(z + 1) * (_width + 1) + x + 1] = _sums[z * (_width + 1) + x + 1] + row;
                }
            }
            for (int z = 0; z + depth <= _depth; z++)
                for (int x = 0; x + width <= _width; x++)
                {
                    if (Sum(x, z, x + width, z + depth) != 0) continue;
                    int gap = design.Gap;
                    if (gap > 0 && (Sum(Math.Max(0, x - gap), Math.Max(0, z - gap), Math.Min(_width, x + width + gap), Math.Min(_depth, z + depth + gap)) & RoomBits) != 0) continue;
                    var spot = new RoomSpot(x, z, width, depth, floor);
                    if (where?.Invoke(spot) == false) continue;
                    if (random.Next(++count) == 0) found = spot;
                }
        }
        return found;

        long Sum(int x0, int z0, int x1, int z1) =>
            _sums[z1 * (_width + 1) + x1] - _sums[z0 * (_width + 1) + x1] - _sums[z1 * (_width + 1) + x0] + _sums[z0 * (_width + 1) + x0];
    }

    private const long RoomBits = 0xFFFFFFFF;
    private static long Weigh(int cell) => cell == Closed ? 1L << 32 : cell == Rock ? 0 : 1;

    // ---- Corridors

    private bool JoinRooms()
    {
        _cost = new int[_layer * 4];
        _from = new int[_layer * 4];
        for (int floor = 0; floor < design.Floors; floor++)
        {
            var here = Enumerable.Range(0, _rooms.Count).Where(i => On(_rooms[i], floor)).ToArray();
            if (here.Length == 0)
            {
                log.Fail("rooms", $"Floor {floor} has no room.");
                return false;
            }
            // Grow a tree from one room. The nearest room joins next, through corridors that are already there where that is shorter.
            var joined = new bool[_rooms.Count];
            joined[here[random.Next(here.Length)]] = true;
            for (int i = 1; i < here.Length; i++)
            {
                int next = Route(floor, r => joined[r], r => !joined[r], reuse: true, int.MaxValue);
                if (next < 0)
                {
                    int lost = here.First(r => !joined[r]);
                    var s = _rooms[lost].Spot;
                    log.Fail("corridors", $"No way to {_rooms[lost].Kind?.Name ?? "stairs"} at {s.X}, {s.Z} on floor {floor}.");
                    return false;
                }
                joined[next] = true;
            }
            // Then dig some more between rooms that are close.
            var pairs = new List<(int A, int B, int Distance)>();
            for (int a = 0; a < here.Length; a++)
                for (int b = a + 1; b < here.Length; b++) pairs.Add((here[a], here[b], Distance(_rooms[here[a]].Spot, _rooms[here[b]].Spot)));
            pairs = [.. pairs.OrderBy(p => p.Distance).Take(here.Length * 2)];
            random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pairs));
            int loops = (int)(design.Loops * here.Length + random.Value());
            foreach (var (a, b, distance) in pairs)
            {
                if (loops == 0) break;
                if (Route(floor, r => r == a, r => r == b, reuse: false, 4 * (3 * distance + 12)) >= 0) loops--;
            }
        }
        return true;

        static bool On(Room room, int floor) => room.Spot.Floor == floor || room.Kind is null && room.Spot.Floor + 1 == floor;
        static int Distance(RoomSpot a, RoomSpot b) =>
            Math.Max(0, Math.Max(a.X - b.X - b.Width, b.X - a.X - a.Width)) + Math.Max(0, Math.Max(a.Z - b.Z - b.Depth, b.Z - a.Z - a.Depth));
    }

    /// <summary>Whether a door can lead out of a cell of a room. Stairs have one at the foot and one at the top.</summary>
    private bool Exits(int cell, LevelSide side)
    {
        int id = _cells[cell];
        var room = _rooms[id];
        if (room.Kind is not null) return true;
        bool top = cell / _layer != room.Spot.Floor;
        int x = cell % _width, z = cell % _layer / _width;
        int step = room.Rise switch
        {
            LevelSide.East => x - room.Spot.X,
            LevelSide.West => room.Spot.X + room.Spot.Width - 1 - x,
            LevelSide.South => z - room.Spot.Z,
            _ => room.Spot.Z + room.Spot.Depth - 1 - z
        };
        return step == (top ? design.StairLength + 1 : 0);
    }

    private int Next(int cell, int side)
    {
        int x = cell % _width + Steps[side].X, z = cell % _layer / _width + Steps[side].Z;
        return (uint)x < (uint)_width && (uint)z < (uint)_depth ? cell + Steps[side].X + Steps[side].Z * _width : -1;
    }

    /// <summary>
    /// Dig the cheapest corridor from some rooms, and the corridors between them, to one of the others. A new cell costs 4,
    /// one of an old corridor 2 and a bend 3. Returns the room at the end, or -1.
    /// </summary>
    private int Route(int floor, Func<int, bool> from, Func<int, bool> to, bool reuse, int limit)
    {
        const int Start = -1;
        Array.Fill(_cost, int.MaxValue);
        // Equal costs come out in the order they went in.
        var queue = new PriorityQueue<(int Cell, int Side, int Target), long>();
        long order = 0;
        int first = floor * _layer;
        for (int cell = first; cell < first + _layer; cell++)
        {
            int id = _cells[cell];
            if (id == Path && reuse)
                for (int side = 0; side < 4; side++) Enter(cell, side, 0, Start);
            if (id < 0 || !from(id)) continue;
            for (int side = 0; side < 4; side++)
            {
                int next = Next(cell, side);
                if (next < 0 || _cells[next] == id || !Exits(cell, (LevelSide)side)) continue;
                if (_cells[next] >= 0)
                {
                    // Two rooms that touch need only a door.
                    if (to(_cells[next]) && Exits(next, (LevelSide)(side ^ 2)) && !HasDoor(cell, side))
                        queue.Enqueue((cell, side + 4, _cells[next]), 1L << 32 | order++);
                }
                else if (CanDig(next)) Enter(next, side, Price(next), Start);
            }
        }
        while (queue.TryDequeue(out var at, out long priority))
        {
            int cost = (int)(priority >> 32);
            if (cost > limit) return -1;
            if (at.Target >= 0)
            {
                if (at.Side >= 4) AddDoor(at.Cell, at.Side - 4);
                else Dig(at.Cell, at.Side, at.Target);
                return at.Target;
            }
            int state = (at.Cell - first) * 4 + at.Side;
            if (cost > _cost[state]) continue;
            for (int side = 0; side < 4; side++)
            {
                if (side == (at.Side ^ 2)) continue;
                int next = Next(at.Cell, side), total = cost + (side == at.Side ? 0 : 3);
                if (next < 0) continue;
                if (_cells[next] >= 0)
                {
                    if (!to(_cells[next]) || !Exits(next, (LevelSide)(side ^ 2))) continue;
                    // Remember the way to this cell under the side of the door, unless a cheaper way to it exists.
                    queue.Enqueue((at.Cell, at.Side, _cells[next]), (long)(total + 1) << 32 | order++);
                }
                else if (CanDig(next)) Enter(next, side, total + Price(next), state);
            }
        }
        return -1;

        void Enter(int cell, int side, int cost, int previous)
        {
            int state = (cell - first) * 4 + side;
            if (cost >= _cost[state]) return;
            (_cost[state], _from[state]) = (cost, previous);
            queue.Enqueue((cell, side, -1), (long)cost << 32 | order++);
        }

        int Price(int cell) => _cells[cell] == Path ? 2 : 4;

        bool CanDig(int cell)
        {
            if (_cells[cell] == Path) return reuse;
            if (_cells[cell] != Rock) return false;
            if (reuse) return true;
            // A second way must not melt into an old corridor.
            for (int side = 0; side < 4; side++)
                if (Next(cell, side) is >= 0 and var next && _cells[next] == Path) return false;
            return true;
        }
    }

    private void Dig(int cell, int side, int target)
    {
        int first = cell / _layer * _layer, state = (cell - first) * 4 + side;
        // The door at the end. Go straight on if possible.
        for (int i = 0; i < 4; i++)
        {
            int way = (side + (i == 3 ? 2 : i == 2 ? 3 : i)) % 4, next = Next(cell, way);
            if (next < 0 || _cells[next] != target || !Exits(next, (LevelSide)(way ^ 2))) continue;
            AddDoor(cell, way);
            break;
        }
        while (true)
        {
            int at = first + state / 4, came = state % 4;
            bool old = _cells[at] == Path;
            _cells[at] = Path;
            if (_from[state] >= 0)
            {
                state = _from[state];
                continue;
            }
            // The door at the beginning, unless the way starts in a corridor.
            if (!old || _cost[state] > 0) AddDoor(at, came ^ 2);
            return;
        }
    }

    private (int Cell, LevelSide Side) DoorAt(int cell, int side) =>
        side is 0 or 3 ? (Next(cell, side), (LevelSide)(side ^ 2)) : (cell, (LevelSide)side);
    private bool HasDoor(int cell, int side) => _doors.Contains(DoorAt(cell, side));
    private void AddDoor(int cell, int side) => _doors.Add(DoorAt(cell, side));

    // ---- Places, doors and keys

    private Dungeon? Finish()
    {
        var dungeon = new Dungeon(design, _cells);
        var places = new List<DungeonPlace>();
        foreach (var room in _rooms)
            places.Add(new(dungeon, places.Count, room.Kind is null ? DungeonPlaceType.Stairs : DungeonPlaceType.Room, room.Kind, room.Spot,
                room.Spot.Width * room.Spot.Depth * (room.Kind is null ? 2 : 1), room.Rise));
        // Corridors that touch are one place.
        var flood = new List<int>();
        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i] == Closed) _cells[i] = Rock;
            if (_cells[i] != Path) continue;
            flood.Clear();
            flood.Add(i);
            _cells[i] = places.Count;
            int x0 = i % _width, x1 = x0, z0 = i % _layer / _width, z1 = z0;
            for (int j = 0; j < flood.Count; j++)
            {
                int x = flood[j] % _width, z = flood[j] % _layer / _width;
                (x0, x1, z0, z1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(z0, z), Math.Max(z1, z));
                for (int side = 0; side < 4; side++)
                {
                    int next = Next(flood[j], side);
                    if (next < 0 || _cells[next] != Path) continue;
                    _cells[next] = places.Count;
                    flood.Add(next);
                }
            }
            places.Add(new(dungeon, places.Count, DungeonPlaceType.Corridor, null, new(x0, z0, x1 - x0 + 1, z1 - z0 + 1, i / _layer), flood.Count, default));
        }
        dungeon.Places = places;
        var doors = _doors.Select(d => new DungeonDoor(d.Cell % _width, d.Cell % _layer / _width, d.Cell / _layer, d.Side,
            _cells[d.Cell], _cells[Next(d.Cell, (int)d.Side)], -1)).OrderBy(d => (d.Floor, d.Z, d.X, d.Side)).ToArray();
        dungeon.SetDoors(doors);

        var rooms = places.Where(p => p.Type == DungeonPlaceType.Room).ToArray();
        var exit = rooms.FirstOrDefault(r => r.Kind!.Role == RoomRole.Exit);
        var entrance = rooms.FirstOrDefault(r => r.Kind!.Role == RoomRole.Entrance);
        if (entrance is null)
        {
            var ground = rooms.Where(r => r != exit).ToArray();
            if (ground.Length == 0) ground = rooms;
            int lowest = ground.Min(r => r.Floor);
            entrance = random.Pick<DungeonPlace>(ground.Where(r => r.Floor == lowest).ToArray());
        }
        var graph = dungeon.Graph();
        if (exit is null)
        {
            var reach = graph.Explore(entrance.Id);
            exit = rooms.MaxBy(r => reach.Steps(r.Id))!;
        }
        (dungeon.Entrance, dungeon.Exit) = (entrance, exit);
        if (design.Keys > 0 && !HideKeys(dungeon, rooms, doors)) return null;
        if (dungeon.Reach() is { Complete: false } broken)
            throw new InvalidOperationException($"A generated dungeon has places that cannot be reached: {string.Join("; ", broken.Missing)}.");
        return dungeon;
    }

    /// <summary>
    /// Lock the exit, hide its key in a room that can be reached without passing the exit, lock that room, hide its key
    /// before it, and so on. The first key then lies in the open.
    /// </summary>
    private bool HideKeys(Dungeon dungeon, DungeonPlace[] rooms, DungeonDoor[] doors)
    {
        if (dungeon.Exit == dungeon.Entrance)
        {
            log.Fail("keys", "The entrance is also the exit.");
            return false;
        }
        var ways = new List<int>[dungeon.Places.Count];
        for (int i = 0; i < ways.Length; i++) ways[i] = [];
        foreach (var door in doors)
        {
            ways[door.A].Add(door.B);
            ways[door.B].Add(door.A);
        }
        var locked = new int[ways.Length];   // The key that a room needs, or -1.
        var holds = new int[ways.Length];
        Array.Fill(locked, -1);
        Array.Fill(holds, -1);
        int most = 0;
        if (!Lock(dungeon.Exit.Id, design.Keys - 1))
        {
            log.Fail("keys", $"Only {most} of {design.Keys} keys found a room outside the locked ones.");
            return false;
        }
        for (int i = 0; i < doors.Length; i++) doors[i] = doors[i] with { Lock = Math.Max(locked[doors[i].A], locked[doors[i].B]) };
        dungeon.SetDoors(doors);
        foreach (var place in dungeon.Places) place.Key = holds[place.Id];
        return true;

        bool Lock(int room, int key)
        {
            locked[room] = key;
            var reached = new HashSet<int> { dungeon.Entrance.Id };
            var queue = new Queue<int>(reached);
            while (queue.TryDequeue(out int at))
                foreach (int to in ways[at])
                    if (locked[to] < 0 && reached.Add(to)) queue.Enqueue(to);
            var hiding = rooms.Where(r => r != dungeon.Entrance && reached.Contains(r.Id)).Select(r => r.Id).ToArray();
            random.Shuffle<int>(hiding);
            // The first key may lie at the entrance if there is no other room.
            if (key == 0 && hiding.Length == 0) hiding = [dungeon.Entrance.Id];
            if (hiding.Length > 0) most = Math.Max(most, design.Keys - key);
            foreach (int place in hiding)
            {
                holds[place] = key;
                if (key == 0 || Lock(place, key - 1)) return true;
                holds[place] = -1;
            }
            locked[room] = -1;
            return false;
        }
    }
}
