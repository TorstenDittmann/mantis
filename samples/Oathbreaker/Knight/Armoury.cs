using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>A dark room with soft boxes, as a portrait photographer would light polished steel.</summary>
internal sealed class Armoury
{
    public const int Shots = 46, ShotTicks = 20;
    private readonly Scene _scene = new() { HdrExposure = .1f };
    private readonly EnvironmentMap _room = Room();

    private readonly SkinPose _knight = (Environment.GetEnvironmentVariable("OATH_WHO") is "radu" ? Suit.Of("radu", Suit.Tarnish.Raven) : Suit.Of("knight")).Model.CreatePose(SkinningMode.Gpu);
    private readonly Bone[] _bones = new Bone[Rig.Count];
    private readonly Mesh _hall = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Assets.Load(typeof(ProjectGame).Assembly).Surface("wall").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)) };

    // Postures that ask the most of each joint, with where both soles stand.
    private static readonly (Pose Pose, Sole Left, Sole Right)[] Postures = Hard();
    private static (Pose, Sole, Sole)[] Hard()
    {
        static Quaternion Blade(float x, float y, float z, float ex, float ey, float ez) => Pose.Edge(new(x, y, z), new(ex, ey, ez));
        static Quaternion Board(float x, float y, float z) => Pose.Face(new(x, y, z), Vector3.UnitY);
        Sole Foot(float x, float z, float yaw, float heel = 0, float y = 0) => new(new(x, y, z), yaw, heel);
        return
        [
            // At ease.
            (new() { Hips = new(0, .975f, 0), Head = new(.12f, .02f, 0), Grip = new(-.30f, .84f, .10f), Blade = Blade(-.25f, -.85f, .45f, 0, -.4f, -1), Fist = new(.31f, .93f, .20f), Board = Board(.8f, 0, .6f) }, Foot(.13f, .04f, .22f), Foot(-.12f, -.06f, -.35f)),
            // Guard.
            (new() { Hips = new(.01f, .90f, 0), Pelvis = new(-.45f, .06f, 0), Chest = new(-.35f, .10f, .02f), Head = new(0, .06f, 0), Grip = new(-.36f, 1.14f, .16f), Blade = Blade(.25f, .85f, .55f, .1f, -.5f, 1), Fist = new(.13f, 1.22f, .42f), Board = Board(.25f, .05f, 1) }, Foot(.13f, .27f, .1f), Foot(-.17f, -.26f, -.75f)),
            // Lunge with the blade at full stretch.
            (new() { Hips = new(.02f, .70f, .20f), Pelvis = new(.55f, .20f, 0), Chest = new(.75f, .32f, .05f), Head = new(.1f, .1f, 0), Grip = new(-.02f, 1.18f, .93f), Blade = Blade(.05f, .02f, 1, .4f, -1, 0), Fist = new(.55f, 1.02f, .10f), Board = Board(1, .1f, .2f) }, Foot(.16f, -.52f, .75f), Foot(-.12f, .62f, -.05f)),
            // Both arms high, ready to split a helmet.
            (new() { Hips = new(0, .93f, .02f), Pelvis = new(-.25f, -.06f, 0), Chest = new(-.55f, -.16f, .05f), Head = new(0, .02f, 0), Grip = new(-.20f, 1.86f, .02f), Blade = Blade(.15f, .55f, -.85f, 0, .9f, .5f), Fist = new(.28f, 1.55f, .38f), Board = Board(.35f, .25f, 1) }, Foot(.13f, .22f, .1f), Foot(-.15f, -.22f, -.7f)),
            // On one knee.
            (new() { Hips = new(0, .52f, -.02f), Pelvis = new(0, .12f, 0), Chest = new(.10f, .38f, 0), Head = new(0, .45f, 0), Grip = new(-.24f, .62f, .42f), Blade = Blade(0, -1, .05f, 0, 0, 1), Fist = new(.36f, .74f, .30f), Board = Board(.7f, .3f, .6f) }, Foot(.14f, .30f, .08f), Foot(-.13f, -.34f, 0, 1.25f)),
            // Wound up over the left shoulder.
            (new() { Hips = new(.02f, .86f, .02f), Pelvis = new(.55f, .08f, 0), Chest = new(1.0f, .14f, -.06f), Head = new(.05f, .05f, 0), Grip = new(.24f, 1.46f, .26f), Blade = Blade(.75f, .55f, -.45f, -.6f, .3f, .8f), Fist = new(.42f, 1.05f, .05f), Board = Board(1, 0, .1f) }, Foot(.16f, -.20f, .8f), Foot(-.13f, .26f, .1f)),
        ];
    }

    public Scene Draw(float tick, float aspect)
    {
        int shot = Math.Clamp((int)(tick / ShotTicks), 0, Shots - 1); float t = tick / ShotTicks - shot;
        var (yaw, height, distance, focus, field) = shot switch
        {
            0 => (.62f, 1.76f, .98f, new Vector3(0, 1.715f, 0), 28f),
            1 => (0f, 1.74f, 1.05f, new Vector3(0, 1.71f, 0), 27f),
            2 => (1.57f, 1.76f, 1.05f, new Vector3(0, 1.71f, 0), 27f),
            3 => (.80f, 1.80f, .50f, new Vector3(.05f, 1.755f, .06f), 24f),
            4 => (2.5f, 1.86f, 1.05f, new Vector3(0, 1.71f, 0), 27f),
            5 => (.35f, 1.62f, .60f, new Vector3(.02f, 1.62f, .06f), 26f),
            // The whole man from every side, at ease and in guard.
            < 14 => ((shot - 6) * PI / 4 + .001f, 1.35f, 4.2f, new Vector3(0, .96f, 0), 29f),
            // Six postures from three sides.
            < 32 => (((shot - 14) % 3) switch { 0 => .55f, 1 => -1.1f, _ => 2.7f }, 1.45f, 4.6f, new Vector3(0, 1.0f, .05f), 26f),
            // Joints up close: shoulder, elbow, hand, hip, knee, foot, armpit, back of the knee.
            32 => (.75f, 1.62f, 1.25f, new Vector3(.20f, 1.42f, 0), 28f), 33 => (2.3f, 1.35f, 1.1f, new Vector3(.24f, 1.20f, 0), 28f),
            34 => (1.0f, 1.05f, .9f, new Vector3(.27f, .93f, .12f), 28f), 35 => (.5f, 1.05f, 1.3f, new Vector3(.05f, .95f, 0), 30f),
            36 => (.9f, .65f, 1.1f, new Vector3(.12f, .52f, .02f), 28f), 37 => (.9f, .45f, 1.0f, new Vector3(.12f, .10f, .08f), 28f),
            38 => (.0f, 1.45f, 1.3f, new Vector3(0, 1.32f, 0), 30f),
            // Sword and shield in guard: the shield from both sides, the hilt, the blade, and the whole man as the game shows him.
            40 => (.25f, 1.35f, 1.9f, new Vector3(.12f, 1.12f, .40f), 30f), 41 => (2.75f, 1.45f, 1.25f, new Vector3(.13f, 1.18f, .35f), 32f), 42 => (-1.0f, 1.30f, .75f, new Vector3(-.36f, 1.17f, .20f), 28f),
            43 => (-.8f, 1.5f, 2.0f, new Vector3(-.22f, 1.45f, .38f), 34f), 44 => (-.50f, 1.15f, 3.9f, new Vector3(-.02f, 1.04f, .1f), 34f), 45 => (3.6f, 1.75f, 3.2f, new Vector3(0, 1.10f, .1f), 38f), _ => (2.6f, .75f, 1.2f, new Vector3(.12f, .55f, 0), 28f),
        };
        if (shot < 6) yaw += .10f * (t - .5f);
        var (posture, left, right) = Postures[shot is >= 14 and < 32 ? (shot - 14) / 3 : shot >= 40 ? 1 : 0];
        Skeleton.Solve(posture, left, right, false, _bones); _knight.SetLocal(_bones);
        var eye = new Vector3(focus.X + distance * Sin(yaw), height, focus.Z + distance * Cos(yaw));
        _scene.Batches.Clear(); _knight.AddTo(_scene, Identity, Vector4.One); Light(_scene, default, eye, focus, field, aspect, tick, shot < 6 ? 1.2f : 3);
        return _scene;
    }

    /// <summary>Stand the hall around a point of the floor, with its lamps and a camera.</summary>
    public void Light(Scene scene, Vector3 floor, Vector3 eye, Vector3 focus, float field, float aspect, float tick = 0, float around = 3)
    {
        var sun = Vector3.Normalize(new(-.75f, .8f, .72f)); var at = CreateTranslation(floor);
        scene.Add(_hall, [new(CreateScale(16, 12, .2f) * CreateTranslation(0, 2, -6) * at, Vector4.One), new(CreateScale(.2f, 12, 16) * CreateTranslation(-6, 2, 0) * at, Vector4.One),
            new(CreateScale(.2f, 12, 16) * CreateTranslation(6, 2, 0) * at, Vector4.One), new(CreateScale(16, 12, .2f) * CreateTranslation(0, 2, 6) * at, Vector4.One), new(CreateScale(16, .2f, 16) * CreateTranslation(0, -.1f, 0) * at, Vector4.One)]);
        scene.ViewProjection = new CameraPose(eye, focus, field * PI / 180).ViewProjection(aspect, .05f, 30);
        scene.Lighting = new(Lighting.DirectionalShadow(focus, sun, around), new(eye, tick / 60), new(sun, 1), default, default);
        scene.SunLight = new(2.2f, 2.0f, 1.75f); scene.HdrExposure = .1f; scene.Environment = new EnvironmentLighting(_room, 0, 1);
    }

    /// <summary>The light of a studio, which also shows steel in the contact sheets of a fight.</summary>
    public static EnvironmentMap Room()
    {
        const int width = 512, height = 256;
        // Longitude 0 is +X and a quarter turn is +Z, where the camera stands.
        (float Longitude, float Latitude, float Width, float Height, float Soft, Vector3 Light)[] boxes =
        [
            (2.35f, .55f, .42f, .34f, .10f, new(6.6f, 6.2f, 5.6f)),    // Key, high on the left.
            (-.25f, .22f, .10f, .85f, .05f, new(5.2f, 6.6f, 8.6f)),    // Cold strip on the right.
            (-1.9f, .75f, .75f, .16f, .10f, new(5.0f, 5.6f, 6.6f)),    // Rim from behind.
            (.9f, 1.25f, 1.6f, .14f, .14f, new(1.6f, 1.7f, 1.9f)),     // Ceiling.
            (3.05f, -.15f, .06f, .55f, .05f, new(3.4f, 2.5f, 1.6f)),   // Warm edge.
            (1.4f, -.75f, .9f, .22f, .25f, new(.42f, .30f, .20f)),     // Floor bounce.
        ];
        var pixels = new Vector3[width * height];
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float longitude = ((x + .5f) / width - .5f) * Tau, latitude = (.5f - (y + .5f) / height) * PI;
                var light = Vector3.Lerp(new(.020f, .019f, .018f), new(.045f, .052f, .066f), .5f + .5f * Sin(latitude));
                foreach (var box in boxes)
                {
                    float turn = Abs(longitude - box.Longitude); turn = Min(turn, Tau - turn);
                    float d = Max(turn - box.Width, Abs(latitude - box.Latitude) - box.Height);
                    float k = Math.Clamp(.5f - d / box.Soft, 0, 1); light += box.Light * (k * k * (3 - 2 * k));
                }
                pixels[y * width + x] = light;
            }
        });
        return EnvironmentMap.Bake(width, height, pixels, size: 128, samples: 1024);
    }
}
