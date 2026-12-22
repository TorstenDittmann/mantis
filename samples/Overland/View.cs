using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the ground, the plants, the truck with its moving suspension, its load and the instruments.</summary>
internal sealed class View : IDisposable
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.55f, .62f, -.35f));
    private static readonly Vector3 Sky = new(.55f, .68f, .82f);
    private static readonly Vector4 Paint = new(.62f, .13f, .06f, 1), Iron = new(.07f, .075f, .085f, 1), Chrome = new(.62f, .63f, .64f, 1);
    public static readonly Vector3 ShedSize = new(7, 4.5f, 9);

    /// <summary>The corners of a stone about a third of a unit in radius.</summary>
    private static readonly Vector3[] Corners = [new(-.3f, -.1f, -.2f), new(.28f, -.14f, -.22f), new(.32f, -.02f, .16f), new(-.22f, -.12f, .27f),
        new(-.24f, .16f, -.14f), new(.16f, .2f, -.12f), new(.14f, .14f, .2f), new(-.12f, .2f, .14f)];

    public static ConvexHull Stone(float radius) => ConvexHull.FromPoints([.. Corners.Select(c => c * (3 * radius))]);

    private readonly TerrainGeometry _ground;
    private readonly TerrainFoliage _plants;
    private readonly Mesh _matte = Cube(0, .85f), _gloss = Cube(.25f, .35f), _metal = Cube(.8f, .4f);
    private readonly Mesh _glass, _stone = Geometry.Hull(Stone(1 / 3f), new PbrMaterial(new(.42f, .4f, .37f, 1), 0, .9f));
    private readonly Mesh _wheel = Wheel(), _crate = Crate(), _spring = Spring();
    private readonly float[] _sizes = [.. Course.Stones().Select(s => s.Size)];
    private readonly Hud _hud = new(640, 360);

    private static Mesh Cube(float metallic, float roughness) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, metallic, roughness) };

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _ground = new(game.Terrain)
        {
            Materials = Course.Materials,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("turf", GroundTextures.Turf).With("stone", GroundTextures.Stone).With("earth", GroundTextures.Earth),
        };
        _plants = Plants.Create(game.Terrain, assets);
        _glass = Geometry.Hull(Pickup.Cab(), new PbrMaterial(new(.03f, .045f, .055f, 1), .1f, .12f));
    }

    public void Dispose()
    {
        _ground.Dispose();
        _plants.Dispose();
    }

    public Scene Draw(ProjectGame game, float blend, float aspect, float seconds)
    {
        var camera = game.Camera(blend);
        var truck = game.Pose(0, blend);
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .2f, 220),
            ClearColor = new(Sky, 1),
            Lighting = new(Lighting.DirectionalShadow(truck.Position, Sun, 40), new(camera.Eye, seconds), new(Sun, 1), new(Sky, .012f), default),
            SunShadows = new SunShadows { Distance = 80 },
            Wind = ProjectGame.Weather.Wind(seconds * 60),
            PlantContacts = game.Pressed.At(truck.Position, blend),
        };
        _ground.AppendVisible(scene, (int)(1080 * aspect), 1080);
        _plants.Append(scene);
        Truck(scene, game, blend, Frame(truck));
        for (int i = 0; i < game.Crates; i++) Add(scene, _crate, CreateScale(2 * Pickup.CrateSize) * Frame(game.Pose(1 + game.Truck.WheelCount + i, blend)), Vector4.One);
        for (int i = 0; i < game.Stones; i++)
            Add(scene, _stone, CreateScale(3 * _sizes[i]) * Frame(game.Pose(1 + game.Truck.WheelCount + game.Crates + i, blend)), new(new Vector3(.8f + i * 7 % 5 * .08f), 1));
        for (int i = 0; i < Course.Gates.Length; i++) Gate(scene, game, i);
        Yard(scene, game);
        Instruments(scene, game, aspect);
        return scene;
    }

    private static Matrix4x4 Frame(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    private static void Add(Scene scene, Mesh mesh, Matrix4x4 model, Vector4 color) => scene.Batches.Add(new(mesh, [new Instance(model, color)]));

    private static void Box(Scene scene, Mesh mesh, Matrix4x4 frame, Vector3 center, Vector3 size, Vector4 color) =>
        Add(scene, mesh, CreateScale(size) * CreateTranslation(center) * frame, color);

    // The painted shell follows the collision shapes of Pickup.
    private void Truck(Scene scene, ProjectGame game, float blend, Matrix4x4 frame)
    {
        const float Floor = Pickup.BedFloor;
        Box(scene, _matte, frame, new(-.42f, 0, 0), new(.14f, .2f, 3.8f), Iron);
        Box(scene, _matte, frame, new(.42f, 0, 0), new(.14f, .2f, 3.8f), Iron);
        for (int i = 0; i < 4; i++) Box(scene, _matte, frame, new(0, 0, -1.7f + i * 1.1f), new(.8f, .12f, .12f), Iron);
        Box(scene, _matte, frame, new(0, .16f, 1.35f), new(.7f, .4f, .8f), Iron);

        // Nose, fenders and grille.
        Box(scene, _gloss, frame, new(0, .3f, 1.42f), new(1.16f, .5f, .98f), Paint);
        Box(scene, _gloss, frame, new(0, .53f, 1.42f), new(1.72f, .12f, 1), Paint);
        Box(scene, _matte, frame, new(0, .3f, 1.925f), new(.96f, .3f, .03f), Iron);
        for (int i = 0; i < 4; i++) Box(scene, _metal, frame, new(0, .2f + i * .07f, 1.945f), new(.9f, .02f, .02f), Chrome);
        Box(scene, _metal, frame, new(0, .02f, 1.98f), new(1.76f, .14f, .1f), Chrome);

        // The cab: dark glass with painted doors, pillars and roof.
        Add(scene, _glass, frame, Vector4.One);
        Box(scene, _gloss, frame, new(0, .27f, .45f), new(1.74f, .5f, 1.08f), Paint);
        Box(scene, _gloss, frame, new(0, 1.07f, .23f), new(1.5f, .07f, .62f), Paint);
        Box(scene, _matte, frame, new(0, -.02f, .45f), new(1.86f, .06f, 1), Iron);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Pillar(new(side * .85f, .5f, -.05f), new(side * .72f, 1.06f, -.02f));
            Pillar(new(side * .85f, .5f, .96f), new(side * .72f, 1.06f, .5f));
            Pillar(new(side * .86f, .5f, .4f), new(side * .73f, 1.06f, .28f));
            Box(scene, _metal, frame, new(side * .885f, .42f, .2f), new(.03f, .03f, .16f), Chrome);
            Box(scene, _matte, frame, new(side * .97f, .6f, .84f), new(.2f, .16f, .08f), Iron);
            Box(scene, _gloss, frame, new(side * .66f, .34f, 1.93f), new(.22f, .2f, .05f), new(1, .96f, .8f, 1));
            Box(scene, _gloss, frame, new(side * .74f, .5f, -1.98f), new(.14f, .22f, .03f), new(.75f, .03f, .02f, 1));

            // The bed: planks on the inside, paint on the outside and an arch over the wheel.
            Box(scene, _matte, frame, new(side * .8f, Floor + .29f, -1.05f), new(.05f, .56f, 1.84f), new(.3f, .2f, .12f, 1));
            Box(scene, _gloss, frame, new(side * .85f, Floor + .29f, -1.05f), new(.06f, .5f, 1.86f), Paint);
            Box(scene, _metal, frame, new(side * .84f, Floor + .57f, -1.05f), new(.09f, .04f, 1.9f), Chrome);
            foreach (float z in (ReadOnlySpan<float>)[1.28f, -1.12f])
            {
                Box(scene, _matte, frame, new(side * .97f, .47f, z), new(.22f, .05f, .8f), Iron);
                Box(scene, _matte, CreateRotationX(.75f) * CreateTranslation(side * .97f, .35f, z + .5f) * frame, Vector3.Zero, new(.22f, .05f, .34f), Iron);
                Box(scene, _matte, CreateRotationX(-.75f) * CreateTranslation(side * .97f, .35f, z - .5f) * frame, Vector3.Zero, new(.22f, .05f, .34f), Iron);
            }
        }
        for (int i = 0; i < 6; i++) Box(scene, _matte, frame, new(-.65f + i * .26f, Floor - .05f, -1.05f), new(.245f, .1f, 1.84f), new Vector4(.3f, .2f, .12f, 1) * (.85f + i % 3 * .1f));
        Box(scene, _gloss, frame, new(0, Floor + .29f, -1.94f), new(1.7f, .56f, .07f), Paint);
        Box(scene, _matte, frame, new(0, .05f, -1.98f), new(1.7f, .12f, .1f), Iron);

        // The wheels where physics has them, and what holds them.
        for (int i = 0; i < game.Truck.WheelCount; i++)
        {
            var wheel = Frame(game.Pose(1 + i, blend));
            float side = Sign(Pickup.Design.Wheels[i].Position.X);
            if (game.Truck.Attached(i))
            {
                var hub = Vector3.Transform(wheel.Translation, Invert(frame, out var inverse) ? inverse : Identity);
                Bar(scene, frame, new(side * .3f, .02f, hub.Z), hub - new Vector3(side * .1f, 0, 0), .09f, Iron);
                Vector3 seat = new(side * .5f, .42f, hub.Z), foot = Vector3.Lerp(new(side * .3f, .02f, hub.Z), hub, .55f);
                Add(scene, _spring, Along(foot, seat, new(.11f, 1, .11f)) * frame, new(.85f, .62f, .1f, 1));
            }
            Add(scene, _wheel, (side < 0 ? CreateRotationY(PI) : Identity) * wheel, Vector4.One);
        }

        void Pillar(Vector3 from, Vector3 to) => Bar(scene, frame, from, to, .07f, Paint);
    }

    private void Bar(Scene scene, Matrix4x4 frame, Vector3 from, Vector3 to, float width, Vector4 color) =>
        Add(scene, _gloss, CreateTranslation(0, .5f, 0) * Along(from, to, new(width, 1, width)) * frame, color);

    // From a unit along Y to the span between two points.
    private static Matrix4x4 Along(Vector3 from, Vector3 to, Vector3 size)
    {
        var y = to - from;
        var x = Vector3.Normalize(Vector3.Cross(y, Abs(y.Z) < .9f * y.Length() ? Vector3.UnitZ : Vector3.UnitX));
        var z = Vector3.Normalize(Vector3.Cross(x, y));
        x *= size.X;
        z *= size.Z;
        return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, from.X, from.Y, from.Z, 1);
    }

    private Matrix4x4 Beside(ProjectGame game, float along, float left)
    {
        var at = Course.At(along, left);
        return CreateFromQuaternion(ProjectGame.Heading(along)) * CreateTranslation(at.X, game.Terrain.Height(at.X, at.Y), at.Y);
    }

    // Two flags. They turn green behind the truck.
    private void Gate(Scene scene, ProjectGame game, int gate)
    {
        var color = gate < game.Gate ? new Vector4(.2f, .55f, .18f, 1) : new(.95f, .5f, .05f, 1);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            var frame = Beside(game, Course.Gates[gate], side * 3.4f);
            Box(scene, _matte, frame, new(0, 1.1f, 0), new(.07f, 2.6f, .07f), new(.8f, .8f, .78f, 1));
            Box(scene, _matte, frame, new(side * .4f, 2, 0), new(.75f, .7f, .03f), color);
        }
    }

    private void Yard(Scene scene, ProjectGame game)
    {
        var shed = CreateFromQuaternion(ProjectGame.Heading(Course.Length - 7)) * CreateTranslation(Course.Shed.X, game.Terrain.Height(Course.Shed.X, Course.Shed.Y) - .5f, Course.Shed.Y);
        var (w, h, d) = (ShedSize.X, ShedSize.Y, ShedSize.Z);
        Box(scene, _matte, shed, new(0, h / 2, 0), ShedSize, new(.5f, .42f, .33f, 1));
        for (int i = 0; i < 10; i++) Box(scene, _matte, shed, new(-w / 2, h / 2, -d / 2 + .45f + i * .9f), new(.08f, h, .1f), new(.38f, .31f, .24f, 1));
        Box(scene, _matte, shed, new(-w / 2 - .04f, 1.9f, 0), new(.1f, 2.9f, 3.6f), new(.16f, .28f, .34f, 1));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            Box(scene, _metal, CreateRotationZ(side * -.32f) * CreateTranslation(side * w * .26f, h + .55f, 0) * shed, Vector3.Zero, new(w * .6f, .14f, d + .9f), new(.42f, .44f, .46f, 1));
        for (int i = 0; i < 5; i++)
            Add(scene, _crate, CreateScale(.9f) * CreateRotationY(i * .5f) * CreateTranslation(-w / 2 - 1.1f - i % 2, .95f + i / 4 * .9f, 1.6f + i % 4 * .8f) * shed, Vector4.One);
        // The bay where the truck has to stop.
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            for (int i = 0; i < 7; i++) Box(scene, _matte, Beside(game, Course.Length - 11.5f + i * 1.4f, side * 1.9f), new(0, .05f, 0), new(.16f, .12f, .8f), new(.95f, .85f, .3f, 1));
    }

    // A tire with lugs and a rim with spokes, around X and with its outside at +X.
    private static Mesh Wheel()
    {
        const int Sides = 40;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        Vector4 rubber = new(.022f, .022f, .024f, 1), rim = new(.62f, .6f, .55f, 1), dark = new(.05f, .05f, .055f, 1);
        const float R = Pickup.Radius, W = Pickup.TireWidth / 2;
        for (int s = 0; s < Sides; s++)
        {
            float a = Tau * s / Sides, b = Tau * (s + 1) / Sides, r = s % 2 == 0 ? R : R - .025f;
            Quad(a, b, (-W, r), (W, r), rubber);
            Quad(a, b, (W, r), (W * .85f, R * .62f), rubber);
            Quad(a, b, (W * .85f, R * .62f), (W * .35f, R * .56f), rim);
            Quad(a, b, (W * .35f, R * .56f), (W * .3f, 0), s % 8 < 4 ? rim : dark);
            Quad(a, b, (-W * .85f, 0), (-W * .85f, R * .62f), dark);
            Quad(a, b, (-W * .85f, R * .62f), (-W, r), rubber);
            // The sides of a lug.
            if (s % 2 == 0)
                foreach (float at in (ReadOnlySpan<float>)[a, b])
                    Face(Ring(at, -W, R - .025f), Ring(at, W, R - .025f), Ring(at, W, R), Ring(at, -W, R), rubber, flip: at == b);
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .75f) };

        static Vector3 Ring(float angle, float x, float radius) => new(x, Cos(angle) * radius, Sin(angle) * radius);
        void Quad(float a, float b, (float X, float R) from, (float X, float R) to, Vector4 color) =>
            Face(Ring(a, from.X, from.R), Ring(a, to.X, to.R), Ring(b, to.X, to.R), Ring(b, from.X, from.R), color, flip: true);
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color, bool flip)
        {
            if (flip) (b, d) = (d, b);
            var normal = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            normal = Vector3.Normalize(normal);
            uint first = (uint)vertices.Count;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c, d]) vertices.Add(new(p, normal, color, default));
            if (Vector3.Cross(b - a, c - a) != Vector3.Zero) indices.AddRange([first, first + 1, first + 2]);
            if (Vector3.Cross(c - a, d - a) != Vector3.Zero) indices.AddRange([first, first + 2, first + 3]);
        }
    }

    // A unit crate: boards inside a frame.
    private static Mesh Crate()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        Vector4 board = new(.45f, .3f, .16f, 1), edge = new(.62f, .44f, .25f, 1);
        Part(Vector3.Zero, new(.94f), board);
        foreach (float a in (ReadOnlySpan<float>)[-.44f, .44f])
            foreach (float b in (ReadOnlySpan<float>)[-.44f, .44f])
            {
                Part(new(0, a, b), new(1, .12f, .12f), edge);
                Part(new(a, 0, b), new(.12f, 1, .12f), edge);
                Part(new(a, b, 0), new(.12f, .12f, 1), edge);
            }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .8f) };

        void Part(Vector3 center, Vector3 size, Vector4 color)
        {
            uint first = (uint)vertices.Count;
            foreach (var v in Geometry.Cube.Vertices) vertices.Add(v with { Position = v.Position * size + center, Color = color });
            foreach (uint i in Geometry.Cube.Indices) indices.Add(first + i);
        }
    }

    // A coil of one unit in height and radius. The suspension stretches it.
    private static Mesh Spring()
    {
        const int Turns = 5, Steps = 10, Sides = 4;
        const float Wire = .16f;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i <= Turns * Steps; i++)
        {
            var (sin, cos) = SinCos(Tau * i / Steps);
            for (int s = 0; s < Sides; s++)
            {
                var (up, away) = SinCos(Tau * s / Sides);
                var normal = new Vector3(cos * away, up, sin * away);
                vertices.Add(new(new(cos * (1 + Wire * away), (float)i / (Turns * Steps) + up * Wire * .25f, sin * (1 + Wire * away)), normal, Vector4.One, default));
                if (i == Turns * Steps) continue;
                uint a = (uint)(i * Sides + s), b = (uint)(i * Sides + (s + 1) % Sides);
                indices.AddRange([a, b, b + Sides, a, b + Sides, a + Sides]);
            }
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, .3f, .45f) };
    }

    private void Instruments(Scene scene, ProjectGame game, float aspect)
    {
        _hud.Begin(aspect);
        Vector4 ink = new(.96f, .95f, .9f, 1), dim = new(.96f, .95f, .9f, .6f), back = new(0, 0, 0, .35f), good = new(.5f, .8f, .35f, 1), warm = new(1, .62f, .15f, 1);
        float left = 14, top = _hud.Height - 62;
        _hud.Fill(new(left, top, 186, 48), new(.03f, .04f, .05f, .55f));
        _hud.Text(left + 50, top + 9, $"{Abs(game.Truck.Speed) * 3.6f:0}", ink, 3, TextAlign.Right);
        _hud.Text(left + 54, top + 23, "KM/H", dim);
        _hud.Text(left + 10, top + 36, $"LOAD {game.Aboard}/{game.Crates}", game.Aboard == game.Crates ? good : warm);
        // One gauge per wheel, seen from above: the bar rises as the spring gives way.
        _hud.Text(left + 88, top + 36, "SUSPENSION", dim);
        for (int i = 0; i < game.Truck.WheelCount; i++)
        {
            var wheel = game.Truck.Wheel(i);
            float x = left + 88 + i * 23, share = Math.Clamp((wheel.Travel + Pickup.Design.Droop) / (Pickup.Design.Droop + Pickup.Design.Bump), 0, 1);
            _hud.Fill(new(x, top + 8, 14, 23), back);
            _hud.Fill(new(x, top + 8 + 23 * (1 - share), 14, 23 * share), wheel.Grounded ? good : warm);
        }
        _hud.Text(_hud.Width - 14, _hud.Height - 24, $"GATE {game.Gate}/{Course.Gates.Length}", ink, 1, TextAlign.Right);
        if (game.IsComplete) _hud.Text(_hud.Width / 2, 40, game.Succeeded ? "DELIVERED" : "TOO MUCH OF THE LOAD IS LOST", ink, 3, TextAlign.Center);
        _hud.AppendTo(scene);
    }
}
