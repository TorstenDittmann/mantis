using Mantis.Core;

namespace Mantis.Benchmarks;

public readonly record struct TileState(long Collisions, uint ActorHash);

// Each solid tile is one static object. Actors wrap at world edges and ignore one another.
public sealed class TileWorld : Simulation<bool, TileState, int>
{
    public const uint Seed = 0x4D41_4E54;
    public const int StaticObjects = 10_000;
    public const int Size = 256;
    public const int ChunkSize = 16;
    private const int Across = Size / ChunkSize;

    private readonly bool[][] _chunks = new bool[Across * Across][];
    private readonly (int X, int Y, int Heading)[] _actors;
    private long _collisions;

    public TileWorld(int actors) : base(eventCapacity: 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actors);
        _actors = new (int, int, int)[actors];
        for (int i = 0; i < _chunks.Length; i++)
            _chunks[i] = new bool[ChunkSize * ChunkSize];
        Reset();
    }

    private ref bool Solid(int x, int y) =>
        ref _chunks[y / ChunkSize * Across + x / ChunkSize][y % ChunkSize * ChunkSize + x % ChunkSize];

    public ReadOnlySpan<(int X, int Y, int Heading)> Actors => _actors;
    public bool IsSolid(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size && Solid(x, y);

    protected override void OnReset()
    {
        _collisions = 0;
        foreach (var chunk in _chunks)
            Array.Clear(chunk);

        // xorshift32 keeps the fixture independent of the runtime's Random implementation.
        uint seed = Seed;
        int Next()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (int)(seed % Size);
        }

        (int X, int Y) EmptyTile()
        {
            int x, y;
            do { x = Next(); y = Next(); } while (Solid(x, y));
            return (x, y);
        }

        for (int i = 0; i < StaticObjects; i++)
        {
            var (x, y) = EmptyTile();
            Solid(x, y) = true;
        }
        foreach (ref var actor in _actors.AsSpan())
        {
            var (x, y) = EmptyTile();
            actor = (x, y, 0);
        }
    }

    protected override void OnTick(bool turnLeft)
    {
        ReadOnlySpan<int> dx = [1, 0, -1, 0];
        ReadOnlySpan<int> dy = [0, 1, 0, -1];
        int hits = 0;
        foreach (ref var actor in _actors.AsSpan())
        {
            int x = (actor.X + dx[actor.Heading] + Size) % Size;
            int y = (actor.Y + dy[actor.Heading] + Size) % Size;
            if (Solid(x, y))
            {
                hits++;
                actor.Heading = (actor.Heading + (turnLeft ? 3 : 1)) % 4;
            }
            else
                (actor.X, actor.Y) = (x, y);
        }
        _collisions += hits;
        Emit(hits);
    }

    public override bool IsComplete => false;
    public override TileState State
    {
        get
        {
            uint hash = 2166136261;
            foreach (var actor in _actors)
                hash = unchecked((hash ^ (uint)(actor.X | actor.Y << 8 | actor.Heading << 16)) * 16777619);
            return new TileState(_collisions, hash);
        }
    }
}
