using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// PHYS-09. Jelly is squeezed through a gap, carries crates, hangs from a hook, rolls over terrain and is hit by a ram. Halfway
// through, everything continues in worlds restored from a save. Then a pile of jelly balls falls, to measure the cost per body.
public sealed class ProjectGame : Game
{
    public const int Show = 420, Pile = 120, Balls = 24;
    private const int Total = Show + Pile;

    private static readonly SoftDesign Block = SoftDesign.Box(new(.7f, .4f, .7f), .3f);
    private static readonly PbrMaterial Ground = new(new(.32f, .35f, .4f, 1), 0, .9f), Wood = new(new(.55f, .36f, .18f, 1), 0, .7f), Metal = new(new(.2f, .26f, .4f, 1), 0, .4f);
    private static readonly SoftMesh Ball = new(Round(.5f, 0, new(.95f, .12f, .25f, 1)), SoftDesign.Ball(.5f, .22f)), Ring = new(Round(.2f, .5f, new(.98f, .6f, .08f, 1)), .2f);
    private static readonly Terrain Land = new((x, z) => MathF.Max(0, .25f * (x - 4)) + .15f * MathF.Max(0, -z - 1), .5f);

    private readonly SoftMesh[] _looks = [Ball.Copy(), Ring.Copy(), Ball.Copy(), new(Slab(), Block)];
    private readonly SoftMesh[] _pile = [.. Enumerable.Range(0, Balls).Select(_ => Ball.Copy())];
    private RigidWorld _world = null!;
    private SoftWorld _soft = null!;
    private int _squeezed, _ring, _rolling, _slab, _hold, _ram;
    private int[] _crates = [];
    private float _least, _most;
    private bool _same, _through;

    public override string Title => "Soft bodies";
    public override Replay<GameInput> Replay { get; } = new([new(Total, GameInput.None)]);
    public override bool IsComplete => Tick == Total;

    private void Build()
    {
        _world = new();
        _soft = new(_world);
        if (Tick >= Show)
        {
            _world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
            for (int i = 0; i < Balls; i++) _soft.Add(Ball.Design, new(i % 3 * 1.05f - 1 + i / 9 * .1f, .6f + i / 9 * 1.1f, i / 3 % 3 * 1.05f - 1), Quaternion.CreateFromYawPitchRoll(i, .5f * i, 0));
            return;
        }
        _world.AddTerrain(Land);
        // Two posts, with a gap of .55 between them.
        foreach (int side in new[] { -1, 1 }) _world.Add(RigidMotion.Static, [RigidShape.Cylinder(1, .4f)], new(-4, 1, side * .675f), friction: .1f);
        _squeezed = _soft.Add(Ball.Design, new(-5.5f, .5f, 0), null, new() { Firmness = 2, Friction = .2f });
        _ring = _soft.Add(Ring.Design, new(-1.6f, 2.6f, 0), null, new() { Firmness = 30 });
        _rolling = _soft.Add(Ball.Design, new(6.6f, 1.9f, -.2f), null, new() { Firmness = 8 });
        _slab = _soft.Add(Block, new(1.2f, .4f, 0), null, new() { Firmness = 25 });
        var design = Ring.Design;
        int top = 0;
        foreach (int i in design.Surface)
            if (design.Points[i].Y > design.Points[top].Y) top = i;
        _hold = _soft.Attach(_ring, top, _soft.Point(_ring, top));
        _crates = [.. Enumerable.Range(0, 3).Select(i => _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.35f - .06f * i, .2f, .35f - .06f * i))], new(1.2f, 1.1f + .45f * i, 0)))];
        _ram = _world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.15f, .5f, .5f))], new(-3, 2.2f, 0));
    }

    protected override void OnReset()
    {
        Build();
        (_least, _most) = (1, 1);
        _through = false;
        _same = true;
    }

    protected override void OnTick(GameInput input)
    {
        if (Tick == Show) Build();
        if (Tick < Show)
        {
            if (Tick == 210)
            {
                var (rigid, soft) = (_world.Save(), _soft.Save());
                Build();
                _world.Restore(rigid);
                _soft.Restore(soft);
                _same = _soft.Save().AsSpan().SequenceEqual(soft) && _world.Save().AsSpan().SequenceEqual(rigid);
            }
            if (Tick < 60) _soft.MoveHold(_hold, new(-1.6f, 3.4f + .004f * Tick, .3f * (MathF.Abs(Tick % 40 - 20) * .1f - 1)));
            if (Tick == 300) _soft.Detach(_hold);
            _world.SetVelocity(_ram, new(Tick is >= 120 and < 180 ? 1 : Tick is >= 180 and < 240 ? -1 : 0, 0, 0));
            _through |= _soft[_squeezed].Min.X > -3.6f;
            if (!_through) _soft.Accelerate(_squeezed, new(MathF.Min(25, 15 * (2 - _soft[_squeezed].Velocity.X)), 0, 0));
        }
        _soft.Step();
        _world.Step();
        for (int id = 0; id < _soft.Count; id++)
        {
            float share = _soft[id].Volume / _soft.Design(id).Volume;
            (_least, _most) = (MathF.Min(_least, share), MathF.Max(_most, share));
        }
    }

    public override JsonObject State => new()
    {
        ["soft"] = new JsonObject
        {
            ["scene"] = _soft.Count == Balls ? "pile" : "show", ["world"] = _world.Digest().ToString("x16"), ["bodies"] = _soft.Digest().ToString("x16"),
            ["contacts"] = _soft.Contacts.Length, ["awake"] = _soft.Stats.Awake, ["least"] = _least, ["most"] = _most, ["through"] = _through, ["restored"] = _same
        }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var eye = new Vector3(2.4f, 3.2f, 7.2f);
        var camera = new CameraPose(eye, new(-.8f, .7f, 0), .8f);
        var sun = Vector3.Normalize(new(-.5f, 1, .8f));
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .1f, 60), ClearColor = new(.55f, .65f, .78f, 1),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 14), new(eye, 0), new(sun, 1), default, default)
        };
        if (_soft.Count == Balls)
        {
            Box(Matrix4x4.CreateScale(40, 1, 40) * Matrix4x4.CreateTranslation(0, -.5f, 0), Ground);
            for (int i = 0; i < Balls; i++) scene.Batches.Add(_pile[i].Draw(_soft, i, blend));
            return scene;
        }
        scene.Batches.Add(new(Floor, [new(Matrix4x4.Identity, Vector4.One)]));
        foreach (int side in new[] { -1, 1 }) scene.Batches.Add(new(Post, [new(Matrix4x4.CreateTranslation(-4, 1, side * .675f), Vector4.One)]));
        for (int i = 0; i < 3; i++)
        {
            var crate = _world[_crates[i]];
            float half = .35f - .06f * i;
            Box(Matrix4x4.CreateScale(2 * half, .4f, 2 * half) * Matrix4x4.CreateFromQuaternion(crate.Orientation) * Matrix4x4.CreateTranslation(crate.Position), Wood);
        }
        Box(Matrix4x4.CreateScale(.3f, 1, 1) * Matrix4x4.CreateTranslation(_world[_ram].Position), Metal);
        int[] ids = [_squeezed, _ring, _rolling, _slab];
        for (int i = 0; i < ids.Length; i++) scene.Batches.Add(_looks[i].Draw(_soft, ids[i], blend));
        return scene;

        void Box(Matrix4x4 place, PbrMaterial material) => scene.Batches.Add(new(new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material }, [new(place, Vector4.One)]));
    }

    private static readonly Mesh Post = Geometry.Hull(ConvexHull.FromPoints([.. Enumerable.Range(0, 48).Select(i => new Vector3(.4f * MathF.Cos(MathF.Tau * (i / 2) / 24), i % 2 * 2 - 1, .4f * MathF.Sin(MathF.Tau * (i / 2) / 24)))]), Metal);
    private static readonly Mesh Floor = Grid(80, 40, new(-10, 0, -6), new(.25f, 0, 0), new(0, 0, .4f), Ground, p => p with { Y = Land.Height(p.X, p.Z) });

    // A ball, or a ring around Z when it has a distance from the middle.
    private static Mesh Round(float radius, float around, Vector4 color)
    {
        const int sides = 48, rings = 32;
        return around > 0
            ? Grid(sides, rings, default, default, default, new(color, 0, .25f), null, (u, v) =>
            {
                var (s, c) = MathF.SinCos(MathF.Tau * (u % 1));
                var (t, w) = MathF.SinCos(MathF.Tau * (v % 1));
                var n = new Vector3(c * w, s * w, -t);
                return (new Vector3(c, s, 0) * around + n * radius, n);
            })
            : Grid(sides, rings, default, default, default, new(color, 0, .25f), null, (u, v) =>
            {
                var (s, c) = MathF.SinCos(MathF.Tau * (u % 1));
                var (t, w) = v == 0 ? (0, 1) : v == 1 ? (0, -1) : MathF.SinCos(MathF.PI * v);
                var n = new Vector3(c * t, w, -s * t);
                return (n * radius, n);
            });
    }

    private static Mesh Slab()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var half = new Vector3(.7f, .4f, .7f);
        foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
        {
            Vector3 right = Vector3.Cross(MathF.Abs(n.Y) > .5f ? Vector3.UnitZ : Vector3.UnitY, n), up = Vector3.Cross(n, right);
            var side = Grid(12, 12, (n - right + up) * half, right * half / 6, -up * half / 6, new(new(.15f, .75f, .35f, 1), 0, .3f), null, null, n);
            uint start = (uint)vertices.Count;
            vertices.AddRange(side.Vertices);
            indices.AddRange(side.Indices.Select(i => i + start));
        }
        return new([.. vertices], [.. indices]) { Material = new(new(.15f, .75f, .35f, 1), 0, .3f) };
    }

    private static Mesh Grid(int columns, int rows, Vector3 from, Vector3 right, Vector3 down, PbrMaterial material, Func<Vector3, Vector3>? shift = null, Func<float, float, (Vector3, Vector3)>? place = null, Vector3? normal = null)
    {
        var vertices = new Vertex[(columns + 1) * (rows + 1)];
        var indices = new List<uint>();
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                var (at, n) = place?.Invoke((float)c / columns, (float)r / rows) ?? (from + right * c + down * r, normal ?? Vector3.UnitY);
                if (shift != null)
                {
                    at = shift(at);
                    n = Vector3.Normalize(Vector3.Cross(shift(at + new Vector3(0, 0, .1f)) - at, shift(at + new Vector3(.1f, 0, 0)) - at));
                }
                vertices[r * (columns + 1) + c] = new(at, n, Vector4.One, new((float)c / columns, (float)r / rows));
                if (r == rows || c == columns) continue;
                uint i = (uint)(r * (columns + 1) + c), below = i + (uint)columns + 1;
                foreach (var (x, y, z) in new[] { (i, below, i + 1), (i + 1, below, below + 1) }) indices.AddRange([x, y, z]);
            }
        var kept = new List<uint>();
        for (int i = 0; i < indices.Count; i += 3)
            if (vertices[indices[i]].Position != vertices[indices[i + 1]].Position && vertices[indices[i + 1]].Position != vertices[indices[i + 2]].Position && vertices[indices[i + 2]].Position != vertices[indices[i]].Position)
                kept.AddRange([indices[i], indices[i + 1], indices[i + 2]]);
        return new(vertices, [.. kept]) { Material = material };
    }
}
