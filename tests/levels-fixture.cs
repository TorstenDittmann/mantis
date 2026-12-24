using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Generate levels of every kind on each tick and record a digest of all their bytes.
public sealed class ProjectGame : Game
{
    private const int Seeds = 4;
    private static readonly NavBody Body = new(new(.33f, .9f, .33f), .3f);
    private static readonly DungeonDesign Keep = new(20, 16, floors: 2)
    {
        Rooms = 9, Keys = 2, Kinds = [new("room", 2, 2, 6, 5), new("hall", 5, 4, 7, 5) { Role = RoomRole.Exit }],
        Rules = [new("a long way", d => d.Reach().Steps(d.Exit.Id) >= 4)]
    };
    private static readonly TownDesign Town = new(90, 70)
    {
        MinBlock = 16, MaxBlock = 34, Ring = true,
        Kinds = [new("house") { Weight = 2.7f, MaxDepth = 11 }, new("inn", 7, 7) { Min = 1, Max = 2 }, new("garden") { Built = false, Weight = .3f }]
    };
    private static readonly PieceDesign Castle = new(11, 10,
    [
        new("Field", "out", "out", "out", "out") { Weight = 1.3f }, new("Yard", "in", "in", "in", "in") { Min = 8 },
        new("Wall", "out", "out|in", "in", "in|out") { Turns = 4, Weight = 2.1f },
        new("Corner", "out", "out", "out|in", "in|out") { Turns = 4 }, new("Notch", "in|out", "out|in", "in", "in") { Turns = 4, Weight = .7f },
        new("Gate", "out", "out|in", "in", "in|out") { Turns = 4, Min = 1, Max = 1 }
    ]) { Edge = "out", Paths = ["in", "in|out", "out|in"] };

    private string _digest = "";
    private int _count;

    public override string Title => "Levels";
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.None)]);
    public override bool IsComplete => Tick == 60;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    public override JsonObject State => new() { ["levels"] = new JsonObject { ["count"] = _count, ["digest"] = _digest } };

    protected override void OnReset() => (_digest, _count) = ("", 0);

    protected override void OnTick(GameInput input)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int i = 0; i < Seeds; i++)
        {
            int seed = Tick * Seeds + i - 100;
            var keep = Keep.Generate(seed);
            Add(keep, keep.Shell(new() { Cell = 1.9f, WallHeight = 2.7f }));
            var town = Town.Generate(seed);
            Add(town, town.Shell(new(.1f, 0, -.7f)));
            Add(Castle.Generate(seed), null);
        }
        _digest = Convert.ToHexStringLower(hash.GetHashAndReset());

        void Add(object level, LevelShell? shell)
        {
            _count++;
            hash.AppendData(Encoding.UTF8.GetBytes(level.ToString()!));
            if (shell is null) return;
            hash.AppendData(MemoryMarshal.AsBytes<PhysicsBox>(shell.Solids));
            hash.AppendData(MemoryMarshal.AsBytes<PhysicsBox>(shell.Doors));
            hash.AppendData(MemoryMarshal.AsBytes<WalkRamp>(shell.Ramps));
            using var mesh = shell.BuildNavMesh(Body);
            if (shell.Unreachable(mesh).Count > 0) throw new InvalidOperationException($"Seed {Tick} has places out of reach.");
            foreach (var s in mesh.Surfaces) hash.AppendData(MemoryMarshal.AsBytes<float>([s.Min.X, s.Min.Y, s.Max.X, s.Max.Y, s.Height, s.Gradient.X, s.Gradient.Y]));
        }
    }
}
