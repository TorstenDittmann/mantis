using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the corridor from boxes and turned shapes, lit by torches, lasers and a little moonlight.</summary>
internal sealed class View
{
    private static readonly Vector3 Moon = Vector3.Normalize(new(-.35f, 1, .55f));
    private static readonly float[] Torches = [2.6f, 7.4f, 14, 18, 21.6f, 24.8f, 28];

    private readonly Mesh _stone = Cube(0, .92f), _iron = Cube(.75f, .45f), _wood = Cube(0, .75f);
    private readonly Mesh _red = Glow(new(9, .5f, .35f)), _flame = Glow(new(7, 3, .7f)), _green = Glow(new(.5f, 5, 1.6f)), _dim = Glow(new(.5f, .04f, .03f));
    // Radius and height along Y.
    private readonly Mesh _disc = Turned(new(.6f, .62f, .66f, 1), .35f, .3f, (0, .05f), (.5f, .05f), (.6f, 0), (.5f, -.05f), (0, -.05f));
    private readonly Mesh _rod = Turned(new(.2f, .19f, .19f, 1), .7f, .5f, (0, Room.Reach / 2 - .4f), (.07f, Room.Reach / 2 - .4f), (.07f, .4f - Room.Reach / 2), (0, .4f - Room.Reach / 2));
    private readonly Mesh _coat = Turned(new(.16f, .3f, .42f, 1), 0, .8f, (0, .3f), (.13f, .29f), (.2f, .16f), (.22f, -.15f), (.29f, -.5f), (.27f, -.52f), (0, -.5f));
    private readonly Mesh _head = Turned(new(.8f, .58f, .43f, 1), 0, .7f, (0, .16f), (.1f, .13f), (.16f, 0), (.1f, -.13f), (0, -.16f));
    private readonly Mesh _hat = Turned(new(.36f, .22f, .11f, 1), 0, .85f, (0, .16f), (.12f, .15f), (.15f, .02f), (.3f, 0), (.3f, -.02f), (0, -.02f));

    private static Mesh Cube(float metallic, float roughness) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, metallic, roughness) };

    private static Mesh Glow(Vector3 light) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.02f, .02f, .02f, 1), 0, 1, light) };

    // Turn a profile, listed from top to bottom, around Y. Every segment gets its own edges.
    private static Mesh Turned(Vector4 color, float metallic, float roughness, params (float Radius, float Height)[] profile)
    {
        const int sides = 20;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int s = 0; s + 1 < profile.Length; s++)
        {
            var (a, b) = (profile[s], profile[s + 1]);
            var slope = Vector2.Normalize(new(a.Height - b.Height, b.Radius - a.Radius));
            uint first = (uint)vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                var (sin, cos) = SinCos(i * Tau / sides);
                var normal = new Vector3(cos * slope.X, slope.Y, sin * slope.X);
                vertices.Add(new(new(cos * a.Radius, a.Height, sin * a.Radius), normal, Vector4.One, new((float)i / sides, 0)));
                vertices.Add(new(new(cos * b.Radius, b.Height, sin * b.Radius), normal, Vector4.One, new((float)i / sides, 1)));
            }
            for (uint i = first; i < first + 2 * sides; i += 2)
            {
                if (a.Radius > 0) indices.AddRange([i, i + 2, i + 1]);
                if (b.Radius > 0) indices.AddRange([i + 2, i + 3, i + 1]);
            }
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(color, metallic, roughness) };
    }

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        var room = game.Room;
        float seconds = (float)(game.Moment(blend) / 60), focus = Math.Clamp(game.Focus(blend), 3.5f, Room.Length - 4);
        // A tall window needs more distance to show the way ahead.
        float back = aspect < 1.2f ? 1.35f : 1;
        var camera = new CameraPose(new(focus - .8f, 6.6f * back, 8.8f * back), new(focus + 1, .7f, -.7f), 44 * PI / 180);
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .1f, 70),
            ClearColor = new(.008f, .01f, .016f, 1),
            Lighting = new(Lighting.DirectionalShadow(new(focus, 0, 0), Moon, 24), new(camera.Eye, seconds), new(Moon, 1), default, default),
            SunLight = new(.12f, .17f, .3f),
            SunShadows = new SunShadows { Distance = 34, Softness = .05f },
            HdrExposure = .62f,
            Bloom = new Bloom(Threshold: 1.1f, Intensity: .4f),
        };
        var lights = new List<LocalLight>();
        Corridor(scene, focus);
        for (int i = 0; i < Torches.Length; i++) Torch(scene, lights, Torches[i], seconds, i);
        Traps(scene, lights, game, blend);
        Explorer(scene, room, game.Pose(0, blend), game.Moment(blend));
        scene.LocalLights = [.. lights];
        return scene;
    }

    private void Corridor(Scene scene, float focus)
    {
        // Flagstones, a coursed back wall and a low curb on the near side, where the real wall would hide the view.
        var stones = new List<Instance>();
        for (int x = -1; x < (int)Room.Length + 1; x++)
            for (int z = 0; z < 7; z++)
            {
                var at = new Vector3(x + .5f, -.05f, z - 3);
                Stone(at, new(.965f, .1f, .965f), .34f + .1f * Noise(x, z));
            }
        for (int row = 0; row < 6; row++)
            for (int x = -1; x < (int)Room.Length + 1; x++)
                Stone(new(x + .5f + row % 2 * .5f, row * .5f + .25f, -Room.Half - .2f), new(.975f, .475f, .4f), .4f + .16f * Noise(x + 50, row));
        for (int x = -1; x < (int)Room.Length + 1; x++) Stone(new(x + .5f, .12f, Room.Half + .25f), new(.97f, .34f, .4f), .36f + .1f * Noise(x, 90));
        for (int i = 3; i < Room.Stone.Length; i++)
        {
            var (center, half) = Room.Stone[i];
            // The ends of the corridor, then the pillars and lintels of the arches.
            Stone(center, 2 * half, .5f);
            if (half.Z > 1 && i > 4) Stone(new(center.X, 2.35f, center.Z), new(2 * half.X + .1f, .12f, 2 * half.Z + .02f), .62f);
        }
        stones.Add(new(CreateScale(Room.Length + 8, .1f, 14) * CreateTranslation(Room.Length / 2, -.16f, 0), new(.05f, .05f, .055f, 1)));
        scene.Batches.Add(new(_stone, [.. stones]));

        void Stone(Vector3 at, Vector3 size, float tone) =>
            stones.Add(new(CreateScale(size) * CreateTranslation(at), new(tone * .5f, tone * .44f, tone * .38f, 1)));
        static float Noise(int x, int y) => (uint)(x * 73856093 ^ y * 19349663 ^ 0x5bd1e995) % 97 / 97f;
    }

    private void Torch(Scene scene, List<LocalLight> lights, float x, float seconds, int index)
    {
        float flicker = 1 + .1f * Sin(seconds * 11 + index * 2.3f) + .07f * Sin(seconds * 23.7f + index);
        var at = new Vector3(x, 2.05f, -Room.Half + .28f);
        Box(scene, _iron, at - new Vector3(0, .22f, .1f), new(.08f, .3f, .3f), new(.2f, .17f, .14f, 1));
        Add(scene, _flame, CreateScale(.11f, .24f * flicker, .11f) * CreateRotationY(seconds * 3 + index) * CreateTranslation(at + new Vector3(0, .08f, 0)), Vector4.One);
        lights.Add(LocalLight.Point(at + new Vector3(0, .25f, .35f), new Vector3(10, 4.8f, 1.7f) * flicker, 8.5f, shadows: index % 2 == 0));
    }

    private void Traps(Scene scene, List<LocalLight> lights, ProjectGame game, float blend)
    {
        var room = game.Room;
        // The plate sinks under weight, and its lamp and the gate's turn green.
        var lamp = room.GateOpen ? _green : _red;
        Box(scene, _iron, Room.Plate + new Vector3(0, .02f, 0), new(1.3f, .05f, 1.3f), new(.2f, .2f, .22f, 1));
        Box(scene, _iron, Room.Plate + new Vector3(0, room.GateOpen ? .035f : .09f, 0), new(1.1f, .07f, 1.1f), new(.55f, .42f, .2f, 1));
        for (int i = 0; i < 9; i++) Box(scene, lamp, new(Room.Plate.X + .8f + i * .22f, .006f, -1.6f + Clamp(i - 3) * .27f), new(.1f, .012f, .04f), Vector4.One);
        Box(scene, lamp, new(Room.GateX - .32f, 2.55f, 0), new(.04f, .1f, .3f), Vector4.One);
        static float Clamp(float n) => Math.Clamp(n, 0, 5);

        var gate = Frame(game.Pose(3, blend));
        for (int i = 0; i < 6; i++) Add(scene, _iron, CreateScale(.09f, 2.28f, .09f) * CreateTranslation(0, 0, -.8f + i * .32f) * gate, new(.24f, .23f, .23f, 1));
        for (int i = 0; i < 3; i++) Add(scene, _iron, CreateScale(.12f, .1f, 1.84f) * CreateTranslation(0, -.8f + i * .8f, 0) * gate, new(.24f, .23f, .23f, 1));

        var crate = Frame(game.Pose(1, blend));
        Add(scene, _wood, CreateScale(.94f) * crate, new(.42f, .27f, .14f, 1));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            foreach (int other in (ReadOnlySpan<int>)[-1, 1])
            {
                Add(scene, _wood, CreateScale(1, .12f, .12f) * CreateTranslation(0, side * .44f, other * .44f) * crate, new(.3f, .18f, .09f, 1));
                Add(scene, _wood, CreateScale(.12f, 1, .12f) * CreateTranslation(side * .44f, 0, other * .44f) * crate, new(.3f, .18f, .09f, 1));
                Add(scene, _wood, CreateScale(.12f, .12f, 1) * CreateTranslation(side * .44f, other * .44f, 0) * crate, new(.3f, .18f, .09f, 1));
            }

        // The block and its rails.
        foreach (float z in (ReadOnlySpan<float>)[-.35f, .35f])
            Box(scene, _iron, new((Room.Block.X + Room.SteadyX) / 2, .02f, Room.Block.Z + z), new(Room.SteadyX - Room.Block.X + 1.4f, .05f, .08f), new(.5f, .48f, .45f, 1));
        var block = Frame(game.Pose(2, blend));
        Add(scene, _stone, CreateScale(1.16f, 1.12f, 1.16f) * block, new(.2f, .22f, .27f, 1));
        Add(scene, _iron, CreateScale(1.2f, .1f, 1.2f) * CreateTranslation(0, .5f, 0) * block, new(.35f, .33f, .3f, 1));

        Beam(Room.BlinkX, Room.Half, room.BeamLit);
        Beam(Room.SteadyX, game.SteadyEnd(blend), true);
        void Beam(float x, float end, bool lit)
        {
            const float start = -Room.Half;
            Box(scene, _iron, new(x, Room.BeamHeight, start + .06f), new(.3f, .3f, .16f), new(.16f, .16f, .18f, 1));
            Box(scene, lit ? _red : _dim, new(x, Room.BeamHeight, start + .15f), new(.12f, .12f, .03f), Vector4.One);
            if (!lit) return;
            Box(scene, _red, new(x, Room.BeamHeight, (start + end) / 2), new(.028f, .028f, end - start), Vector4.One);
            lights.Add(LocalLight.Point(new(x, Room.BeamHeight, (start + end) / 2), new(2.6f, .12f, .08f), 4));
            Box(scene, _red, new(x, Room.BeamHeight, end), new(.09f, .09f, .03f), Vector4.One);
        }

        for (int i = 0; i < Room.Blades.Length; i++)
        {
            float x = Room.Blades[i];
            Box(scene, _iron, new(x, Room.Pivot, 0), new(.5f, .22f, .3f), new(.22f, .2f, .19f, 1));
            Add(scene, _rod, Frame(game.Pose(4 + i, blend)), Vector4.One);
            Add(scene, _disc, CreateRotationZ(PI / 2) * Frame(game.Pose(4 + Room.Blades.Length + i, blend)), Vector4.One);
            // The groove that the blade has worn into the floor.
            Box(scene, _stone, new(x, .004f, 0), new(.16f, .012f, 2.2f), new(.12f, .11f, .1f, 1));
        }

        // The way out: a frame of light around a dark doorway.
        Box(scene, _iron, new(Room.Length - .02f, 1.1f, 0), new(.05f, 2.2f, 1.4f), new(.01f, .03f, .02f, 1));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) Box(scene, _green, new(Room.Length - .04f, 1.1f, side * .74f), new(.05f, 2.2f, .06f), Vector4.One);
        Box(scene, _green, new(Room.Length - .04f, 2.2f, 0), new(.05f, .06f, 1.54f), Vector4.One);
        lights.Add(LocalLight.Point(new(Room.Length - .8f, 1.3f, 0), new(1.5f, 9, 4), 6));
    }

    private void Explorer(Scene scene, Room room, JointPose pose, double moment)
    {
        var frame = Frame(pose);
        var speed = room.World[room.Explorer].Velocity;
        float pace = room.Carried ? Min(1, new Vector2(speed.X, speed.Z).Length() / Room.Walk) : 0, stride = Sin((float)(moment * .24)) * pace;
        Add(scene, _coat, CreateTranslation(0, .14f + Abs(stride) * .02f, 0) * frame, Vector4.One);
        Add(scene, _head, CreateTranslation(0, .52f, 0) * frame, Vector4.One);
        Add(scene, _hat, CreateRotationZ(-.08f) * CreateTranslation(0, .62f, 0) * frame, Vector4.One);
        Add(scene, _wood, CreateScale(.16f, .34f, .3f) * CreateTranslation(-.24f, .16f, 0) * frame, new(.34f, .21f, .1f, 1));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Add(scene, _wood, CreateTranslation(0, -.5f, 0) * CreateScale(.12f, .42f, .12f) * CreateRotationZ(side * stride * .7f) * CreateTranslation(0, -.32f, side * .11f) * frame, new(.13f, .1f, .08f, 1));
            Add(scene, _wood, CreateTranslation(0, -.5f, 0) * CreateScale(.1f, .44f, .1f) * CreateRotationZ(-side * stride * .6f) * CreateRotationX(-side * .16f) * CreateTranslation(0, .36f, side * .2f) * frame,
                new(.13f, .25f, .36f, 1));
        }
    }

    private static Matrix4x4 Frame(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    private static void Box(Scene scene, Mesh mesh, Vector3 center, Vector3 size, Vector4 color) =>
        Add(scene, mesh, CreateScale(size) * CreateTranslation(center), color);

    // What glows casts no shadow.
    private static void Add(Scene scene, Mesh mesh, Matrix4x4 model, Vector4 color) =>
        scene.Batches.Add(new(mesh, [new Instance(model, color)]) { Passes = mesh.Material!.Value.Emissive == Vector3.Zero ? RenderPass.Both : RenderPass.Color });
}
