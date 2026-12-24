using System.Numerics;

namespace Mantis.Core;

/// <summary>One attempt at a town.</summary>
internal sealed class TownBuilder(TownDesign design, SeededRandom random, LevelLog log)
{
    /// <summary>Land between streets, with the street on each side, or -1 at the edge of the town.</summary>
    private readonly record struct Block(TownRect Area, int North, int East, int South, int West)
    {
        public int this[LevelSide side] => side switch { LevelSide.North => North, LevelSide.East => East, LevelSide.South => South, _ => West };
    }

    private readonly List<TownStreet> _streets = [];
    private readonly List<TownLot> _lots = [];

    public Town? Build()
    {
        if (Streets() is not { } blocks) return null;
        var squares = new List<TownRect>();
        for (int i = 0; i < design.Squares; i++)
        {
            // The square that everyone meets on is in the middle. Others can be anywhere.
            int pick = i > 0 ? random.Next(blocks.Count) : Enumerable.Range(0, blocks.Count).MinBy(b =>
            {
                var c = blocks[b].Area.Center - new Vector2(design.Width, design.Depth) / 2;
                return c.X * c.X + c.Y * c.Y;
            });
            squares.Add(blocks[pick].Area);
            blocks.RemoveAt(pick);
            if (blocks.Count > 0) continue;
            log.Fail("squares", $"{design.Squares} squares leave no block for lots.");
            return null;
        }
        foreach (var block in blocks) Divide(block);
        if (!Settle()) return null;

        var junctions = new List<TownJunction>();
        foreach (var street in _streets)
        {
            var c = street.Area.Center;
            var a = street.Area;
            (street.From, street.To) = street.AlongX ? (new(a.X, c.Y), new(a.X + a.Width, c.Y)) : (new Vector2(c.X, a.Z), new Vector2(c.X, a.Z + a.Depth));
        }
        for (int i = 0; i < _streets.Count; i++)
            for (int j = i + 1; j < _streets.Count; j++)
            {
                var (a, b) = (_streets[i], _streets[j]);
                if (a.AlongX == b.AlongX || !Town.Touch(a.Area, b.Area)) continue;
                var (x, z) = a.AlongX ? (b, a) : (a, b);
                var meet = new Vector2(x.Area.Center.X, z.Area.Center.Y);
                junctions.Add(new(meet, i, j));
                // Whichever ends here ends in the middle of the other.
                foreach (var (street, other) in ((TownStreet, TownStreet)[])[(a, b), (b, a)])
                {
                    var (s, o) = (street.Area, other.Area);
                    if (street.AlongX ? s.X == o.X + o.Width : s.Z == o.Z + o.Depth) street.From = meet;
                    if (street.AlongX ? s.X + s.Width == o.X : s.Z + s.Depth == o.Z) street.To = meet;
                }
            }
        var town = new Town(design, [.. _streets], [.. junctions], [.. squares], [.. _lots], [.. Gates()]);
        if (town.Reach() is { Complete: false } broken)
            throw new InvalidOperationException($"A generated town has places that cannot be reached: {string.Join("; ", broken.Missing)}.");
        return town;
    }

    // Main streets lead out of the town, through the ring street if there is one.
    private IEnumerable<Vector2> Gates()
    {
        int ring = design.Ring ? design.StreetWidth : 0;
        foreach (var street in _streets)
        {
            if (!street.Main) continue;
            var (a, c) = (street.Area, street.Area.Center);
            if (street.AlongX)
            {
                if (a.X == ring) yield return new(0, c.Y);
                if (a.X + a.Width == design.Width - ring) yield return new(design.Width, c.Y);
            }
            else
            {
                if (a.Z == ring) yield return new(c.X, 0);
                if (a.Z + a.Depth == design.Depth - ring) yield return new(c.X, design.Depth);
            }
        }
    }

    // ---- Streets

    private int AddStreet(TownRect area, bool alongX, bool main)
    {
        _streets.Add(new(_streets.Count, area, alongX, main));
        return _streets.Count - 1;
    }

    private List<Block>? Streets()
    {
        var whole = new TownRect(0, 0, design.Width, design.Depth);
        int main = design.MainStreetWidth, side = design.StreetWidth, ring = design.Ring ? side : 0;
        var inside = whole.Inset(ring, ring, ring, ring);
        // The first street runs the long way, so that it is on a long side of both halves and every later one can end at it.
        bool alongX = inside.Width >= inside.Depth;
        if (Cut(inside, alongX, main) is null) alongX = !alongX;
        if (Cut(inside, alongX, main) is not { } first)
        {
            log.Impossible = true;
            log.Fail("streets", $"A street of {main} between two blocks of at least {design.MinBlock} does not fit into {inside.Width} × {inside.Depth}.");
            return null;
        }
        int street = AddStreet(first.Street, alongX, true);
        int north = -1, east = -1, south = -1, west = -1;
        if (design.Ring)
        {
            north = AddStreet(new(0, 0, whole.Width, side), true, false);
            south = AddStreet(new(0, whole.Depth - side, whole.Width, side), true, false);
            west = AddStreet(new(0, side, side, inside.Depth), false, false);
            east = AddStreet(new(whole.Width - side, side, side, inside.Depth), false, false);
        }
        var open = new Queue<Block>();
        open.Enqueue(alongX ? new(first.A, north, east, street, west) : new(first.A, north, street, south, west));
        open.Enqueue(alongX ? new(first.B, street, east, south, west) : new(first.B, north, east, south, street));
        int mains = design.MainStreets - 1;
        var blocks = new List<Block>();
        while (open.TryDequeue(out var block))
        {
            var a = block.Area;
            bool wide = a.Width > design.MaxBlock, deep = a.Depth > design.MaxBlock;
            // A street must end at another one. Prefer to divide the longer side.
            bool canX = block.West >= 0 || block.East >= 0, canZ = block.North >= 0 || block.South >= 0;
            int wanted = mains > 0 ? main : side;
            (TownRect Street, TownRect A, TownRect B)? cut = null;
            bool along = false;
            if (wide || deep)
            {
                along = a.Depth > a.Width;
                for (int i = 0; i < 2 && cut is null; i++)
                {
                    if (i > 0) along = !along;
                    if (along ? canX : canZ) cut = Cut(a, along, wanted) ?? (wanted > side ? Cut(a, along, side) : null);
                }
            }
            if (cut is not { } parts)
            {
                blocks.Add(block);
                continue;
            }
            bool isMain = mains > 0 && (along ? parts.Street.Depth : parts.Street.Width) == main;
            if (isMain) mains--;
            int id = AddStreet(parts.Street, along, isMain);
            open.Enqueue(along ? block with { Area = parts.A, South = id } : block with { Area = parts.A, East = id });
            open.Enqueue(along ? block with { Area = parts.B, North = id } : block with { Area = parts.B, West = id });
        }
        return blocks;
    }

    /// <summary>Lay a street through an area, somewhere near the middle.</summary>
    private (TownRect Street, TownRect A, TownRect B)? Cut(TownRect a, bool alongX, int width)
    {
        int free = (alongX ? a.Depth : a.Width) - width - 2 * design.MinBlock;
        if (free < 0) return null;
        int at = design.MinBlock + (random.Next(free + 1) + random.Next(free + 1)) / 2;
        return alongX
            ? (new(a.X, a.Z + at, a.Width, width), a with { Depth = at }, new(a.X, a.Z + at + width, a.Width, a.Depth - at - width))
            : (new(a.X + at, a.Z, width, a.Depth), a with { Width = at }, new(a.X + at + width, a.Z, a.Width - at - width, a.Depth));
    }

    // ---- Lots

    private void Divide(Block block)
    {
        var a = block.Area;
        bool rowsX = block.North >= 0 || block.South >= 0, rowsZ = block.West >= 0 || block.East >= 0;
        // Lots stand in rows along the longer side that has a street, back to back if there is one on both sides.
        bool alongX = rowsX && (!rowsZ || a.Width >= a.Depth);
        if (alongX && block.North >= 0 && block.South >= 0 && a.Depth >= 2 * design.MinLot)
        {
            int half = Half(a.Depth);
            Row(block with { Area = a with { Depth = half }, South = -1 }, true);
            Row(block with { Area = new(a.X, a.Z + half, a.Width, a.Depth - half), North = -1 }, true);
        }
        else if (!alongX && block.West >= 0 && block.East >= 0 && a.Width >= 2 * design.MinLot)
        {
            int half = Half(a.Width);
            Row(block with { Area = a with { Width = half }, East = -1 }, false);
            Row(block with { Area = new(a.X + half, a.Z, a.Width - half, a.Depth), West = -1 }, false);
        }
        else Row(block, alongX);

        int Half(int size)
        {
            int spare = Math.Min(size / 2 - design.MinLot, size / 8);
            return size / 2 - spare + random.Next(2 * spare + 1);
        }
    }

    private void Row(Block row, bool alongX)
    {
        var a = row.Area;
        int size = alongX ? a.Width : a.Depth;
        if (size > design.MaxLot)
        {
            int at = random.Next(design.MinLot, size - design.MinLot + 1);
            Row(alongX ? row with { Area = a with { Width = at }, East = -1 } : row with { Area = a with { Depth = at }, South = -1 }, alongX);
            Row(alongX ? row with { Area = new(a.X + at, a.Z, size - at, a.Depth), West = -1 }
                : row with { Area = new(a.X, a.Z + at, a.Width, size - at), North = -1 }, alongX);
            return;
        }
        LevelSide front = alongX ? LevelSide.North : LevelSide.West, other = alongX ? LevelSide.South : LevelSide.East;
        if (row[front] < 0 || row[other] >= 0 && random.Chance(.5f)) front = other;
        bool corner = alongX ? row.West >= 0 || row.East >= 0 : row.North >= 0 || row.South >= 0;
        _lots.Add(new(_lots.Count, a, front, _streets[row[front]], corner));
    }

    private bool Settle()
    {
        var free = _lots.ToList();
        // Kinds that must be there choose first, the largest before the others.
        foreach (var kind in design.Kinds.OrderByDescending(k => (long)(k.MinWidth + 2 * k.Sides) * (k.MinDepth + k.Front + k.Back)))
            for (int i = 0; i < kind.Min; i++)
            {
                var fits = free.Where(l => Fits(kind, l)).ToArray();
                if (fits.Length == 0)
                {
                    log.Fail("lots", $"No lot for {kind.Name} number {i + 1} of {kind.Min}.");
                    return false;
                }
                var lot = random.Pick<TownLot>(fits);
                Take(kind, lot);
                free.Remove(lot);
            }
        var weights = new float[design.Kinds.Count];
        var counts = design.Kinds.Select(k => k.Min).ToArray();
        foreach (var lot in free)
        {
            for (int i = 0; i < weights.Length; i++)
                weights[i] = counts[i] < design.Kinds[i].Max && design.Kinds[i].Weight > 0 && Fits(design.Kinds[i], lot) ? design.Kinds[i].Weight : 0;
            if (!weights.Any(w => w > 0)) continue;
            int pick = random.PickWeighted(weights);
            counts[pick]++;
            Take(design.Kinds[pick], lot);
        }
        return true;

        static bool Fits(LotKind kind, TownLot lot) => (!kind.Built || kind.Place(lot.Area, lot.Front) is not null) && kind.Where?.Invoke(lot) != false;
        static void Take(LotKind kind, TownLot lot) => (lot.Kind, lot.Building) = (kind, kind.Built ? kind.Place(lot.Area, lot.Front) : null);
    }
}
