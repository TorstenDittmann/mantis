using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The picture of the great hall: standing stones, falling stones and rubble, glass, furniture and flames.</summary>
internal sealed class GreatHall(Ruin ruin)
{
    private readonly Dictionary<string, Carving> _kit = Carvings();
    private readonly Stonework _stones = new(), _rubble = new();
    private readonly List<Batch> _glass = Panes();
    private int _age = -1, _taken; private readonly int[] _state = new int[10]; private readonly Dictionary<Ruin.Loose, Block> _resting = []; private Fire[] _fires = []; private readonly HashSet<Stone> _out = [];

    private static Dictionary<string, Carving> Carvings()
    {
        var all = Fittings.Load("hall").Concat(Fittings.Load("rubble")).ToDictionary(k => k.Key, k => k.Value.With(Finish.Limestone)); foreach (string kit in (string[])["fittings", "feast"]) foreach (var (name, piece) in Fittings.Load(kit)) all[name] = piece.With(Finish.Fitting);
        foreach (var (name, piece) in Fittings.Load("cloth")) all[name] = piece.With(name == "pole" ? Finish.Fitting : name.StartsWith("runner") ? Finish.Carpet : Finish.Banner); return all;
    }
    private static List<Batch> Panes()
    {
        static Batch Sheet(Mesh mesh, IEnumerable<Matrix4x4> places) => new(mesh, [.. places.Select(p => new Instance(p, Vector4.One))]) { Passes = RenderPass.Color };
        return [.. Enumerable.Range(0, 2).Select(k => Sheet(Finish.Glass($"lancet{k}", new(-1.5f, 4.9f), new(1.5f, 15.119f)), HallStones.Windows.Where((_, i) => (i / 2 + i) % 2 == k))), Sheet(Finish.Glass("rose", new(-4.6f), new(4.6f)), [CreateTranslation(RoseWindow - new Vector3(0, 0, .63f))])];
    }

    /// <summary>What one bumps into: the benches along the walls and the furniture.</summary>
    public static void Lay(Level level)
    {
        foreach (int side in (int[])[-1, 1])
        {
            level.Box(side < 0 ? -HallHalf : HallHalf - .42f, side < 0 ? .42f - HallHalf : HallHalf, HallFloor, HallFloor + .5f, HallNorth, HallSouth); float x = side * 11.5f; level.Box(x - 3.5f, x + 3.5f, HallFloor, HallFloor + .5f, HallNorth, HallNorth + .42f); level.Box(x - 3.5f, x + 3.5f, HallFloor, HallFloor + .5f, HallSouth - .42f, HallSouth);
            level.Box(side * 3.1f - .36f, side * 3.1f + .36f, DaisHeight, DaisHeight + 1.1f, -96.56f, -95.84f); foreach (float z in HallStones.Trees) level.Box(side * 6.35f - .10f, side * 6.35f + .10f, HallFloor, HallFloor + 1.6f, z - .10f, z + .10f);
        }
        level.Box(-.72f, .72f, DaisHeight, DaisHeight + .55f, Throne.Z - .80f, Throne.Z + .15f); level.Box(-.72f, .72f, DaisHeight + .55f, DaisHeight + 3, Throne.Z - .80f, Throne.Z - .52f);
    }

    private Block Of(Stone stone) => new(_kit[stone.Name], stone.Place, stone.Tint);
    private static bool Cracks(Stone stone, int pillar) => stone.Hangs == 1 << pillar && stone.Name.StartsWith("course") && stone.Place.M42 < HallFloor + 5;

    /// <summary>Take over what has happened since the last picture.</summary>
    private void Follow()
    {
        if (_age != ruin.Age)
        {
            _age = ruin.Age; _taken = 0; Array.Clear(_state); _stones.Clear(); _rubble.Clear(); _resting.Clear(); _out.Clear(); foreach (var stone in HallStones.All) _stones.Set(stone.Cell, Of(stone)); _fires = [.. HallStones.Flames.Select(f => f.Fire)];
        }
        for (int p = 0; p < 10; p++) if (_state[p] == 0 && ruin.State(p) > 0) { _state[p] = 1; foreach (var stone in HallStones.All) if (Cracks(stone, p)) { _stones.Take(stone.Cell, Of(stone)); _stones.Set(stone.Cell, Cracked(stone)); } }
        if (_taken < ruin.Gone.Count)
        {
            for (; _taken < ruin.Gone.Count; _taken++) { var stone = ruin.Gone[_taken]; _out.Add(stone); int pillar = BitOperations.TrailingZeroCount(stone.Hangs); _stones.Take(stone.Cell, pillar < 10 && Cracks(stone, pillar) && _state[pillar] > 0 ? Cracked(stone) : Of(stone)); }
            _fires = [.. HallStones.Flames.Where(f => !_out.Contains(f.Of)).Select(f => f.Fire)];
        }
        // What lies still moves over to the resident rubble, and comes back when something falls on it.
        foreach (var loose in ruin.Pieces) if (loose.Rests != _resting.ContainsKey(loose)) { if (loose.Rests) { var block = new Block(_kit[loose.Name], loose.Place(1), loose.Tint); _rubble.Set(0, block); _resting[loose] = block; } else { _rubble.Take(0, _resting[loose]); _resting.Remove(loose); } }
        if (_resting.Count > ruin.Pieces.Count(l => l.Rests)) foreach (var gone in _resting.Keys.Except(ruin.Pieces).ToArray()) { _rubble.Take(0, _resting[gone]); _resting.Remove(gone); }
    }
    private Block Cracked(Stone stone) => Of(stone) with { Tint = stone.Tint with { W = 2 } };

    public void Draw(Scene scene, World world, in Sight sight)
    {
        // The light through the rose window turns with the sun, and with it the picture on the floor.
        float up = float.Lerp(world.Dawn.Before, world.Dawn.Up, sight.Blend); (scene.Globals ??= Finish.Shared())["beam"] = new(up < .06f ? Night.ToRose : Daybreak.ToSun(up), up);
        Follow(); _stones.AppendTo(scene); _rubble.AppendTo(scene); scene.Batches.AddRange(_glass); sight.Fires.AddRange(_fires); float blend = sight.Blend;
        foreach (var group in ruin.Pieces.Where(l => !l.Rests).GroupBy(l => l.Name)) { var levels = _kit[group.Key].Levels; scene.Batches.Add(new(levels[Math.Min(1, levels.Length - 1)], [.. group.Select(l => new Instance(l.Place(blend), l.Tint))])); }
        scene.Batches.Add(new(Boards, Behind));
        // Boards over the vault keep the sky out until a bay falls. After that the rafters and the gables show over it.
        if (world.Level.Holes.Count == 0) scene.Batches.Add(new(Boards, [.. Rim, .. Lids]));
    }
    private static Instance Board(float west, float east, float bottom, float top, float north, float south) => new(CreateScale(east - west, top - bottom, south - north) * CreateTranslation((west + east) / 2, (bottom + top) / 2, (north + south) / 2), Vector4.One);
    private static readonly Instance[] Rim = [Board(-15.9f, -15.7f, 19.4f, 22.3f, HallNorth, HallSouth), Board(15.7f, 15.9f, 19.4f, 22.3f, HallNorth, HallSouth), Board(-15.9f, 15.9f, 19.4f, 22.3f, HallNorth - .9f, HallNorth - .7f), Board(-15.9f, 15.9f, 19.4f, 22.3f, HallSouth + .7f, HallSouth + .9f)];
    private static readonly Instance[] Lids = [Board(-15.8f, 15.8f, 22.24f, 22.36f, HallNorth - .8f, HallSouth + .8f)];
    // Behind the stones of the walls is nothing but the night, and it would shine through their joints. These boards leave out the windows and the door.
    private static readonly Instance[] Behind = [.. Closed()];
    private static IEnumerable<Instance> Closed()
    {
        const float cell = .25f; static bool Light(float from, float half, float y) => Math.Abs(from) < half + .20f && y is > 6.7f and < 17.2f;
        bool North(float x, float y) => new Vector2(x, y - RoseWindow.Y).Length() < RoseRadius + .30f || Light(Math.Abs(x) - 11.5f, 1.45f, y); bool South(float x, float y) => Light(Math.Abs(x) - 11.5f, 1.45f, y) || Math.Abs(x) < 3.2f && y < 9.5f;
        bool Side(float z, float y) => HallStones.Bays.Any(b => Light(z - (b.South + b.North) / 2, 1.45f * (b.South - b.North) / 8, y));
        IEnumerable<(float From, float To, float Low)> Runs(float first, float last, Func<float, float, bool> open)
        {
            for (float y = HallFloor - .5f; y < 22; y += cell)
            {
                float from = float.NaN; for (float x = first; x <= last; x += cell) { bool shut = x < last && !open(x + cell / 2, y + cell / 2); if (shut && float.IsNaN(from)) from = x; if (shut || float.IsNaN(from)) continue; yield return (from, x, y); from = float.NaN; }
            }
        }
        foreach (var (a, b, y) in Runs(-15.75f, 15.75f, North)) yield return Board(a, b, y, y + cell, HallNorth - .92f, HallNorth - .86f); foreach (var (a, b, y) in Runs(-15.75f, 15.75f, South)) yield return Board(a, b, y, y + cell, HallSouth + .86f, HallSouth + .92f);
        foreach (var (a, b, y) in Runs(HallNorth - .75f, HallSouth + .75f, Side)) foreach (int s in (int[])[-1, 1]) yield return Board(s < 0 ? -HallHalf - .92f : HallHalf + .86f, s < 0 ? -HallHalf - .86f : HallHalf + .92f, y, y + cell, a, b);
    }
    private static readonly Mesh Boards = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.02f, .017f, .015f, 1), 0, .95f) };
}
