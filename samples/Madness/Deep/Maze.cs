using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Eight small rooms between the second history and the third. The makers numbered their doors with dots, as they numbered the pictures: whoever has looked at two
/// of them can count, and follows the three. Two ways lead there. The short one has a floor that has waited half a million years to break, and on the long one
/// something has just gone by. Whoever leaves paper behind finds it again before him, laid out as a number: somebody counts too.
/// </summary>
internal sealed class Maze : Place
{
    /// <summary>The middles of the rooms: the first one, the crossing, the two of the long way, the one behind the broken floor, the last one, and the two of a round that leads nowhere.</summary>
    public static readonly Vector3 First = new(10, 0, -20.5f), Crossing = new(18.5f, 0, -20.5f), Far = new(27, 0, -20.5f), Turn = new(27, 0, -29), Behind = new(18.5f, 0, -29), Out = new(10, 0, -29), Side = new(10, 0, -12), Round = new(18.5f, 0, -12);
    /// <summary>The floor that breaks, and the room below, in which some of them stand.</summary>
    public static readonly Vector3 Rotten = new(18.5f, 0, -24.75f), Den = new(14.25f, Low, -48);
    public const float Low = -5.6f; private static readonly Vector3[] Rooms = [First, Crossing, Far, Turn, Behind, Out, Side, Round];
    /// <summary>The long way, for somebody who wants to be shown it.</summary>
    public static Vector3[] Long => [Crossing, Far, Turn, Behind];
    public static Vector3[] Short => [Crossing, Rotten, Behind];

    private readonly Loose _slabs = new(); private readonly Room[] _low; private readonly List<(Vector3 At, Vector3 Out, int Number)> _signs = []; private readonly List<Vector3> _left = []; private int _stood; private bool _taken; private Vector3? _laid; private int _count;

    public Maze(Halls halls, Room from, Room to)
    {
        var mood = new RoomMood(.12f, .35f, .7f, 0, .4f) { Courses = ["plain", "ornament", "plain", "dots", "plain"] }; var rooms = new Dictionary<Vector3, Room>(); int seed = 700;
        foreach (var m in Rooms) rooms[m] = halls.Box($"maze-{rooms.Count}", m - new Vector3(2.5f, 0, 2.5f), m + new Vector3(2.5f, 4.6f, 2.5f), mood, seed++, .6f);
        void Join(Vector3 a, Vector3 b, int there, int back)
        {
            var way = Vector3.Normalize(b - a); var link = halls.Passage($"maze-way-{seed}", a + way * 3, b - way * 3, 2.5f, 3.5f, mood, seed++); halls.Door(rooms[a], link, a + way * 2.75f, 2.0f, 3.0f); halls.Door(link, rooms[b], b - way * 2.75f, 2.0f, 3.0f); Sign(a + way * 2.5f, -way, there); Sign(b - way * 2.5f, way, back);
        }
        Join(First, Crossing, 3, 2); Join(First, Side, 1, 2); Join(Side, Round, 3, 1); Join(Round, Crossing, 3, 1); Join(Crossing, Far, 3, 2); Join(Far, Turn, 3, 2); Join(Turn, Behind, 3, 2); Join(Behind, Out, 3, 2);
        var start = halls.Passage("maze-in", new(5.1f, 0, First.Z), new(7.0f, 0, First.Z), 2.6f, 3.7f, mood, seed++); halls.Door(from, start, new(4.85f, 0, First.Z)); halls.Door(start, rooms[First], new(7.25f, 0, First.Z), 2.0f, 3.0f); Sign(new(4.6f, 0, First.Z), -Vector3.UnitX, 3); Sign(new(7.5f, 0, First.Z), Vector3.UnitX, 2);
        var end = halls.Box("maze-rows", new(-23, 0, Out.Z - 2.2f), new(7.0f, 4.5f, Out.Z + 2.2f), mood, seed++, .5f); halls.Door(rooms[Out], end, new(7.25f, 0, Out.Z), 2.0f, 3.0f); halls.Door(end, to, new(0, 0, -31.4f)); Sign(new(7.5f, 0, Out.Z), Vector3.UnitX, 3);
        // The short way: a room whose floor is a lid, and a shaft below it.
        var lid = halls.Box("maze-lid", new(16.7f, 0, -26.0f), new(20.3f, 3.7f, -23.5f), mood, seed++, .3f, floorless: true); halls.Door(rooms[Crossing], lid, new(18.5f, 0, -23.25f), 2.0f, 3.0f); halls.Door(lid, rooms[Behind], new(18.5f, 0, -26.25f), 2.0f, 3.0f); Sign(new(18.5f, 0, -23.0f), Vector3.UnitZ, 3); Sign(new(18.5f, 0, -26.5f), -Vector3.UnitZ, 2);
        var deep = mood with { Damp = .9f, Dust = .1f, Frost = .5f, Ice = .35f, Grit = .9f, Tone = new(.40f, .42f, .43f), Courses = ["plain"] }; var shaft = halls.Box("maze-shaft", new(16.7f, Low, -26.0f), new(20.3f, 0, -23.5f), deep, seed++, 0, roofed: false); var low = halls.Passage("maze-low", new(18.5f, Low, -26.5f), new(18.5f, Low, -43), 2.2f, 2.9f, deep, seed++); halls.Door(shaft, low, new(18.5f, Low, -26.25f), 2.0f, 3.0f);
        var den = halls.Box("maze-den", new(7.5f, Low, -52.5f), new(21, Low + 4.9f, -43.5f), deep with { Courses = ["plain", "story", "story", "plain"], History = "rebellion" }, seed++, .7f); halls.Door(low, den, new(18.5f, Low, -43.25f), 2.0f, 3.0f); var up = halls.Passage("maze-up", new(10, Low, -43), new(10, 0, -32), 2.2f, 2.9f, deep, seed++); halls.Door(den, up, new(10, Low, -43.25f), 2.0f, 3.0f); halls.Door(up, rooms[Out], new(10, 0, -31.75f), 2.0f, 3.0f);
        // One slab of four has gone already, and half of the next, so whoever looks down sees what is below. The others have broken in the middle and lean on each other.
        _low = [shaft, low, den, up];
        for (int i = 1; i < 4; i++) for (int k = 0; k < 2; k++) if ((i, k) != (1, 0)) _slabs.Add($"slab-{i}-{k}", new(16.73f + i * .9f, -.42f, -26.02f + k * 1.28f), new(17.57f + i * .9f, 0, -24.76f + k * 1.28f)); halls.Rubble.Heap(new(17.3f, Low, -25.2f), .8f, .5f, 14, .5f, seed++);
        halls.Rubble.Scatter(new(17.5f, Low, -27), new(17.5f, Low, -42.5f), -.7f, 60, .24f, seed++).Heap(new(19.3f, Low, -33.4f), .8f, .8f, 18, .6f, seed++).Heap(new(17.7f, Low, -38.6f), .7f, .5f, 14, .5f, seed++).Heap(new(20, Low, -51.4f), 1.5f, 1.3f, 26, .7f, seed++).Heap(new(8.3f, Low, -51.6f), 1.2f, .8f, 20, .6f, seed++);
        foreach (var m in Rooms) halls.Rubble.Scatter(m + new Vector3(-2.4f, 0, 2.4f), m + new Vector3(-2.4f, 0, -2.4f), -1.2f, 16, .2f, seed++); halls.Rubble.Heap(Side + new Vector3(-1.5f, 0, 1.6f), 1.3f, 1.0f, 22, .6f, seed++);
    }
    private void Sign(Vector3 foot, Vector3 out_, int number) => _signs.Add((foot + new Vector3(0, 3.74f, 0) + out_ * .02f, out_, number));
    /// <summary>A number over something else, such as a picture.</summary>
    public Maze Number(Vector3 at, Vector3 out_, int number) { _signs.Add((at, out_, number)); return this; }

    // ---- What happens in it

    /// <summary>Whether the floor has gone, and with it the player.</summary>
    public bool Broken { get; private set; }
    /// <summary>Whether it went only behind the player, who ran.</summary>
    public bool Crossed { get; private set; }
    public int Left => _left.Count;
    public override void Lay(World world, Level level) { (_stood, Broken, Crossed, _laid, _count, _taken) = (0, false, false, null, 0, false); _left.Clear(); foreach (var p in _slabs.Pieces) (p.Falls, p.Hit) = (false, false); _slabs.Lay(world, level); }
    /// <summary>Handles for the paper, one in each room.</summary>
    public void Offer(World world) { for (int i = 0; i < Rooms.Length; i++) { var at = Rooms[i] + new Vector3(.35f, .03f, .30f); world.Level.Add(new($"scrap-{i}", at, "Leave a scrap of paper", w => { _left.Add(at); w.Say("page", at, Vector3.UnitY, .6f, "hero"); }) { Hold = .35f, Reach = 2.7f, Grip = "take", When = _ => _laid == null }); }
        // In the round that leads nowhere somebody has set out what he found in the camp, and counted that too.
        world.Level.Add(new("rounds", Round + new Vector3(0, .05f, 0), "Take the cartridges", w => { _taken = true; w.Arms.Give(Weapon.Revolver, 10); w.Say("take", Round, Vector3.UnitY, .7f, "hero"); w.Know("walls.rounds"); }) { Hold = .4f, Reach = 2.7f, Grip = "take" });
    }
    /// <summary>Somebody has picked them up and laid them here, as many as there were. Two if there were none, one for each of the men.</summary>
    public void Count(Vector3 at) { if (_laid != null) return; _count = Left == 0 ? 2 : Math.Min(5, Left); _laid = at; _left.Clear(); }

    /// <summary>He has picked up what was laid down.</summary>
    public void Gather() => _count = 0;

    public override void Tick(World world)
    {
        _slabs.Tick(world); var feet = world.Hero.Feet; if (!Broken && feet.Y is < -1 and > Low - 1 && Abs(feet.X - Rotten.X) < 1.8f && Abs(feet.Z - Rotten.Z) < 1.3f) { Broken = true; return; }
        // Once he is over, it goes behind him, and nobody can follow.
        if (!Broken && !Crossed && _stood > 6 && Abs(feet.X - Rotten.X) < 1.8f && feet.Z < Rotten.Z - 1.7f && Abs(feet.Y) < .5f) { Crossed = true; _slabs.Drop(world, "slab"); foreach (var p in _slabs.Pieces) p.Hit = true; world.Say("impact", Rotten + new Vector3(0, Low, 0), Vector3.UnitY, 3, "slab", "stone"); }
        if (Broken || Crossed || world.Role is not Walk || Abs(feet.X - Rotten.X) > 1.8f || Abs(feet.Z - Rotten.Z) > 1.25f || Abs(feet.Y) > .5f) return;
        // It lets one hear three times that it will not hold, and sinks. Whoever runs is over it before it goes.
        _stood++; if (_stood is 4 or 20 or 34) world.Say("crack", feet, Vector3.UnitY, .4f + _stood / 40f, "slab", "stone"); if (_stood < 44) return;
        Broken = true; _slabs.Drop(world, "slab"); foreach (var p in _slabs.Pieces) p.Hit = true; world.Say("impact", Rotten + new Vector3(0, Low, 0), Vector3.UnitY, 3, "slab", "stone");
    }

    // ---- How it looks

    private Batch? _hoar; private Mesh? _round, _slab, _sign, _dot, _scrap;
    public override IEnumerable<float> Load(World world)
    {
        _hoar = Hoar.Of(_low); yield return .1f;
                var stone = DeepFinish.Stone(new(.1f, .2f, .5f, 0), .3f); _slab = Matter.Dress(Solid.RoundedBox(new(.84f, .42f, 1.26f), .05f, 2).Mesh, stone, 3); yield return .3f; _sign = Matter.Dress(Keepsakes.Turned(null, [new(.44f, 0), new(.44f, .045f), new(.41f, .062f), new(.0001f, .062f)], 5), stone, 5); yield return .6f; _dot = Matter.Dress(Solid.Sphere(.068f, 18, 12).Mesh, stone, 7); yield return .8f;
        var brass = Keepsakes.Turned(null, [new(.0066f, 0), new(.0069f, .0012f), new(.0060f, .0022f), new(.0060f, .0205f), new(.0056f, .0212f), new(.0055f, .0290f), new(.0036f, .0345f), new(.0001f, .0362f)], 16); _round = new(brass.Vertices, brass.Indices) { Material = new PbrMaterial(new(.80f, .52f, .19f, 1), .3f, .38f) }; yield return .9f;
        // A piece torn out of the notebook: no edge of it is straight, and it does not lie flat.
        var v = new List<Vertex>(); var ids = new List<uint>(); const int n = 10; for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) { float a = i / (float)n - .5f, b = j / (float)n - .5f, rag = 1 + .16f * Sin(a * 17 + b * 5) * (Abs(b) * 2) + .12f * Sin(b * 23 + 1) * (Abs(a) * 2); v.Add(new(new(a * .15f * rag, .004f + .016f * a * a * 4 + .010f * Sin(b * 7 + a * 3), b * .11f * rag), Vector3.Normalize(new(-a * .5f, 1, -.4f * Cos(b * 7 + a * 3))), Vector4.One, new(a, b))); if (i < n && j < n) { uint o = (uint)(j * (n + 1) + i); ids.AddRange([o, o + n + 1, o + 1, o + 1, o + n + 1, o + n + 2]); } }
        _scrap = new([.. v], [.. ids]) { Material = new PbrMaterial(new(.50f, .46f, .36f, 1), 0, .9f) }; yield return 1;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_slab == null || Vector3.Distance(sight.Eye, new(16, 0, -30)) > 60) return; var tone = new Vector4(.56f, .59f, .60f, 1); float blend = sight.Blend; var rigid = world.Level.Rigid;
        scene.Batches.Add(new(_slab, [.. _slabs.Pieces.Select(p => { var body = rigid[p.Body]; if (!p.Falls) return new Instance(Matrix4x4.CreateRotationX((p.At.Z > Rotten.Z ? -1 : 1) * .034f) * Matrix4x4.CreateRotationZ(.012f * Sin(p.At.X * 9 + p.At.Z)) * Matrix4x4.CreateTranslation(p.At - new Vector3(0, .012f + _stood / 44f * .05f, 0)), tone); return new Instance(Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(p.Last.Turn, body.Orientation, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(p.Last.At, body.Position, blend)), tone); })]) { Id = "maze-slabs" });
        if (sight.Eye.Y < -1 && _hoar is { } hoar) scene.Batches.Add(hoar); var plates = new List<Instance>(); var dots = new List<Instance>(); foreach (var (at, out_, number) in _signs)
        {
            // Turned stands on +Y, so it is laid against the wall with a corner upward.
            var side = Vector3.Cross(Vector3.UnitY, out_); Matrix4x4 On(Vector3 p) => new(side.X, side.Y, side.Z, 0, out_.X, out_.Y, out_.Z, 0, 0, -1, 0, 0, p.X, p.Y, p.Z, 1); plates.Add(new(Matrix4x4.CreateRotationY(PI) * On(at), tone * 1.25f));
            for (int k = 0; k < number; k++) { var (x, y) = Spot(k, number); dots.Add(new(Matrix4x4.CreateTranslation(at + side * x + new Vector3(0, y, 0) + out_ * .066f), new Vector4(.035f, .037f, .04f, 1))); }
        }
        scene.Batches.Add(new(_sign!, [.. plates]) { Id = "maze-signs" }); scene.Batches.Add(new(_dot!, [.. dots]) { Id = "maze-dots" });
        if (!_taken) { var rounds = new List<Instance>(); for (int g = 0; g < 2; g++) for (int k = 0; k < 5; k++) { var (x, y) = Spot(k, 5); rounds.Add(new(Matrix4x4.CreateTranslation(Round + new Vector3((g - .5f) * .34f + x * .55f, .004f, -y * .55f)), Vector4.One)); } scene.Batches.Add(new(_round!, [.. rounds]) { Id = "maze-rounds" }); }
        var paper = _left.Select((p, i) => new Instance(Matrix4x4.CreateRotationY(i * 2.1f) * Matrix4x4.CreateTranslation(p), Vector4.One)).ToList(); if (_laid is { } here) for (int k = 0; k < _count; k++) { var (x, y) = Spot(k, _count); paper.Add(new(Matrix4x4.CreateRotationY(_count == 1 ? 0 : -k * Tau / _count) * Matrix4x4.CreateTranslation(here + new Vector3(x * 2f, .006f, -y * 2f)), Vector4.One)); }
        if (paper.Count > 0) scene.Batches.Add(new(_scrap!, [.. paper]) { Id = "maze-paper" });
    }
    // How they write a number: dark stones let into a pale one, from two on the corners of a figure.
    private static (float X, float Y) Spot(int k, int of) { if (of == 1) return (0, 0); var (s, c) = SinCos(k * Tau / of); return (s * .21f, c * .21f); }
}
