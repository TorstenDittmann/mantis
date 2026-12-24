using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// How a shoggoth looks: one skin of bubbles over a hull of pieces. A front that heaves, a body along a path that fills its tunnel, and arms that grow where it
/// needs them. The graphics card does all of it, see Art/shoggoth. This class only says where the pieces lie, so it never touches the rules.
/// </summary>
internal sealed class ShoggothFlesh
{
    /// <summary>A piece of a line: where it begins, which way it goes, how it bends, and how wide it is at both ends.</summary>
    internal readonly record struct Piece(Vector3 At, Vector3 Way, Vector3 Bend, float Length, float From, float To);

    /// <summary>What it looks at, and how sure it is of that, from 0 to 1.</summary>
    public Vector4 Gaze { get; set; } = new(0, 1.6f, -8, 1);
    /// <summary>Half as wide and as high as its tunnel, how square that is (2 is round), and how far tongues run ahead of it.</summary>
    public Vector4 Shape { get; set; } = new(2.3f, 2.3f, 5, 1.1f);
    /// <summary>Which share of its bubbles are eyes, and how bright it glows.</summary>
    public Vector2 Look { get; set; } = new(.35f, 1);
    /// <summary>How much it shrinks from light or fire, and how far its eyes are from bursting, both from 0 to 1.</summary>
    public Vector2 Pain { get; set; }
    /// <summary>Added to where the skin sticks. Zero sticks to the walls. Out in the open it moves with the body.</summary>
    public Vector3 Slip { get; set; }
    /// <summary>How far the front has rolled on, in doublings of its bubbles.</summary>
    public float Flow { get; set; }

    private ShaderMaterial? _skin;
    private readonly List<Instance> _body = [], _arms = []; private readonly List<Vector4> _bodyData = [], _armData = [];
    private Instance _front; private Vector4 _frontData; private bool _any;

    private static Mesh Grid(float[] along, int round, bool narrow)
    {
        var points = new Vertex[along.Length * (round + 1)]; var order = new List<uint>();
        for (int i = 0; i < along.Length; i++)
            for (int j = 0; j <= round; j++)
            {
                var (s, c) = MathF.SinCos(j * MathF.Tau / round); points[i * (round + 1) + j] = new(new(c, s, along[i]), Vector3.UnitZ, Vector4.One, new(narrow ? along[i] : 2 + along[i], j / (float)round));
                if (i + 1 < along.Length && j < round) { uint a = (uint)(i * (round + 1) + j), b = a + (uint)round + 1; order.AddRange(narrow ? [a, a + 1, b, a + 1, b + 1, b] : [a, b, a + 1, a + 1, b, b + 1]); }
            }
        return new(points, [.. order]);
    }
    // Rings lie closer together where the front bends into the wall.
    private static readonly Mesh Front = Grid([.. Enumerable.Range(0, 150).Select(i => i < 110 ? MathF.Pow(i / 110f, .8f) : 1 + (i - 110) / 39f)], 300, true), Body = Grid([.. Enumerable.Range(0, 37).Select(i => i / 36f)], 176, false), Arm = Grid([.. Enumerable.Range(0, 41).Select(i => i / 40f)], 40, false);

    private static Matrix4x4 Frame(Vector3 at, Vector3 way)
    {
        way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way);
        return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X, way.Y, way.Z, 0, at.X, at.Y, at.Z, 1);
    }
    private static Vector4 Bent(in Matrix4x4 frame, Vector3 bend, float from, float to) => new(bend.X * frame.M11 + bend.Y * frame.M12 + bend.Z * frame.M13, bend.X * frame.M21 + bend.Y * frame.M22 + bend.Z * frame.M23, from, to);

    public void Begin() { _body.Clear(); _bodyData.Clear(); _arms.Clear(); _armData.Clear(); _any = false; }
    /// <summary>The front, with its rim at a point in the middle of the tunnel.</summary>
    public void Head(Vector3 at, Vector3 way, float deep = 1.5f, float scale = 1) { var frame = Frame(at, way); _front = new(frame, Bent(frame, default, .96f, 1)); _frontData = new(0, deep, Flow, scale); _any = true; }
    public void Add(in Piece p, float scale = 1) { var frame = Frame(p.At, p.Way); _body.Add(new(frame, Bent(frame, p.Bend, p.From, p.To))); _bodyData.Add(new(1, p.Length, Flow, scale)); }
    public void Limb(in Piece p, bool tip, float scale) { var frame = Frame(p.At, p.Way); _arms.Add(new(frame, Bent(frame, p.Bend, p.From, p.To))); _armData.Add(new(tip ? 3 : 2, p.Length, Flow, scale)); }

    /// <summary>An arc that begins at a point in a direction and ends at another point. Pieces that follow each other this way have no kinks.</summary>
    public static Piece Arc(Vector3 from, Vector3 way, Vector3 to, float wide, float end, out Vector3 leaves)
    {
        way = Vector3.Normalize(way); var chord = to - from; float far = chord.Length(); if (far < 1e-3f) { leaves = way; return new(from, way, default, 1e-3f, wide, end); }
        float ahead = Vector3.Dot(chord, way); var side = chord - way * ahead; float off = side.Length(); if (off < 1e-3f * far) { leaves = way; return new(from, way, default, far, wide, end); }
        float curve = 2 * off / (far * far), turn = 2 * MathF.Atan2(off, ahead); side /= off; leaves = way * MathF.Cos(turn) + side * MathF.Sin(turn); return new(from, way, side * curve, turn / curve, wide, end);
    }

    /// <summary>The green light that its eyes throw on the walls.</summary>
    public IEnumerable<LocalLight> Glows(Vector3 at, Vector3 way)
    {
        var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY));
        // The whole front shines, not a point in it. A small one inside the rim lights the walls that it touches.
        float beat = Look.Y * (.85f + .15f * MathF.Sin(Flow * 5)) * (1 + Pain.X * .6f + Pain.Y * 6); yield return LocalLight.Area(at + way * 1.6f, new Vector3(.27f, .62f, .26f) * 2 * beat, 11, way, Shape.X * 1.5f, Shape.Y * 1.5f) with { Specular = .6f };
        yield return LocalLight.Point(at + way * .3f, new Vector3(.27f, .62f, .26f) * .85f * beat, 7) with { Specular = 0 };
        float a = Flow * .7f; yield return LocalLight.Point(at + way * 5 + (side * MathF.Cos(a) * Shape.X + Vector3.UnitY * MathF.Sin(a) * Shape.Y) * .2f, new Vector3(.3f, .6f, .3f) * .33f * beat, 7) with { Specular = .3f };
    }

    public void Draw(Scene scene, string id = "shoggoth")
    {
        _skin ??= Stock.Of("shoggoth").Surface("shoggoth_flesh").CreateMaterial(new PbrMaterial(Vector4.One, .7f, .2f));
        var skin = _skin.With("gaze", Gaze).With("bulk", Shape).With("look", new Vector4(Look, Pain.X, Pain.Y)).With("slip", new Vector4(Slip, 0));
        void Put(Mesh mesh, Instance[] pieces, Vector4[] data, string part) { if (pieces.Length > 0) scene.Batches.Add(new(new Mesh(mesh.Vertices, mesh.Indices) { Shading = skin }, pieces) { Data = data, Passes = RenderPass.Color, Id = id + part }); }
        if (_any) Put(Front, [_front], [_frontData], "-front"); Put(Body, [.. _body], [.. _bodyData], "-body"); Put(Arm, [.. _arms], [.. _armData], "-arms");
    }
}

/// <summary>Things for the turntable: MAD_STAGE=show:shoggoth.</summary>
internal static class ShoggothShow
{
    [ModuleInitializer]
    internal static void Add()
    {
        var flesh = new ShoggothFlesh();
        Show.Add("shoggoth", (scene, tick) =>
        {
            flesh.Begin(); flesh.Flow = tick / 60 * .5f; flesh.Gaze = new(MathF.Sin(tick * .01f) * 4, 1.6f, -7, 1); var at = new Vector3(0, 2.3f, 0); flesh.Head(at, -Vector3.UnitZ);
            var way = Vector3.UnitZ; var last = at + way * 1.4f; foreach (var next in new Vector3[] { new(0, 2.3f, 4), new(1, 2.3f, 7), new(4, 2.3f, 9.4f) }) { flesh.Add(ShoggothFlesh.Arc(last, way, next, 1, 1, out way)); last = next; }
            var from = new Vector3(-1.2f, 1, -.8f); way = new(-.2f, .5f, -1); foreach (var next in new Vector3[] { new(-1.7f, 1.7f, -2.2f), new(-1, 2.2f, -3.3f), new(-.2f, 1.6f, -4) }) { bool tip = next.X > -.5f; flesh.Limb(ShoggothFlesh.Arc(from, way, next, tip ? .2f : next.X < -1.5f ? .42f : .3f, next.X < -1.5f ? .3f : .2f, out way), tip, .45f); from = next; }
            flesh.Draw(scene);
        }, 6);
        // As the player meets it: down a burrow, by the light of a torch and its own.
        Show.Add("burrow", (scene, tick) =>
        {
            float far = MathF.Max(2.2f, 13 - tick / 60 * 5); var eye = new Vector3(.3f, 1.66f, 0); var to = new Vector3(0, 1.9f, 10); var ahead = Vector3.Normalize(to - eye); scene.ViewProjection = new CameraPose(eye, to, 1.15f).ViewProjection(16 / 9f, .05f, 300);
            scene.Lighting = new(Lighting.DirectionalShadow(eye, Vector3.UnitY, 60), new(eye, tick / 60), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.Environment = new EnvironmentLighting(Dark); scene.ClearColor = new(0, 0, 0, 1); scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.Batches.Clear();
            scene.Atmosphere = new Atmosphere { Density = .02f, Distance = 60, Ambient = new(.0004f), SunIntensity = 0 };
            scene.Add(Rock, [Wall(new(-2.8f, 2.3f, 20), new(1, 6, 60)), Wall(new(2.8f, 2.3f, 20), new(1, 6, 60)), Wall(new(0, -.5f, 20), new(6, 1, 60)), Wall(new(0, 5.1f, 20), new(6, 1, 60))]);
            flesh.Begin(); flesh.Flow = tick / 60 * .9f; flesh.Gaze = new(eye, 1); var at = new Vector3(0, 2.3f, far + 1.5f); flesh.Head(at, -Vector3.UnitZ); flesh.Add(ShoggothFlesh.Arc(at + Vector3.UnitZ * 1.4f, Vector3.UnitZ, at + Vector3.UnitZ * 7, 1, 1, out _)); flesh.Draw(scene);
            scene.LocalLights = [LocalLight.Spot(eye + new Vector3(-.2f, -.2f, 0), new Vector3(1, .86f, .66f) * 560, 45, Vector3.Normalize(new Vector3(0, 2.2f, far) - eye), .16f, .5f) with { Scatter = .15f }, .. flesh.Glows(at, -Vector3.UnitZ)];
        }, 6);
    }
    private static Instance Wall(Vector3 at, Vector3 size) => new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), Vector4.One);
    private static readonly EnvironmentMap Dark = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.004f, .0045f, .005f), 128)]);
    private static Mesh Rock => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Burrows.Rock };
}
