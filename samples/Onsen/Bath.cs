using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The spring at dusk: one lamp that walks around the bather, a dim sky, dark water and the troop behind.</summary>
internal sealed class Bath
{
    /// <summary>The surface of the water below the head's joint.</summary>
    public const float Water = -.262f;
    /// <summary>Metres from the eye at which the hair changes to its second and third level of detail.</summary>
    private static readonly float[] Distances = [1.15f, 2.6f];

    // Studies for people who build the sample. ONSEN_LIGHT holds the light at 0 to 1, ONSEN_EYE gives the camera's
    // place as x,y,z, ONSEN_DETAIL holds a level of detail and ONSEN_HARD=1 draws the same meshes as solid surfaces.
    private static readonly float? HeldLight = Number("ONSEN_LIGHT"), HeldDetail = Number("ONSEN_DETAIL");
    private static readonly bool Hard = Environment.GetEnvironmentVariable("ONSEN_HARD") == "1";
    private static readonly Vector3? HeldEye = Environment.GetEnvironmentVariable("ONSEN_EYE")?.Split(',') is { Length: 3 } p
        ? new(Parse(p[0]), Parse(p[1]), Parse(p[2])) : null;

    private static float Parse(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
    private static float? Number(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } text ? Parse(text) : null;

    // The rest of the troop: place in the water, turn and size.
    private static readonly (Vector3 At, float Turn, float Size)[] Troop =
    [
        (new(-.95f, -.03f, -1.35f), .7f, .95f), (new(.80f, .02f, -1.75f), -.5f, 1.05f), (new(1.12f, -.05f, -1.60f), -1.2f, .8f), (new(-.25f, -.02f, -2.9f), .2f, 1)
    ];

    private readonly Scene _scene = new() { ClearColor = new(.004f, .006f, .010f, 1) };
    private readonly Monkey _monkey;
    private readonly MaterialGlobals _globals;
    private readonly Mesh _water, _snow;

    public Bath()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _monkey = new(assets);
        _water = Sheet(9, 90, new PbrMaterial(new(.012f, .020f, .022f, 1), 0, .07f), assets.Surface("water"));
        _snow = Banks();
        _scene.Globals = _globals;
        _scene.Environment = new(Dusk(), 0, .85f);
        _scene.HdrExposure = 0;
        _scene.Temporal = new(.92f);
        _scene.AmbientOcclusion = new() { Radius = .03f };
        _scene.Bloom = new(1.2f, .35f);
    }

    public static CameraPose Camera(float seconds)
    {
        float away = ProjectGame.Away(seconds), drift = .16f * Sin(seconds * .21f);
        var near = new Vector3(.47f * Sin(drift + .10f), .035f, .47f * Cos(drift + .10f));
        var far = new Vector3(.55f, .42f, 3.6f);
        return new(HeldEye ?? Vector3.Lerp(near, far, away), Vector3.Lerp(new(0, -.018f, .01f), new(0, -.05f, -.5f), away), float.Lerp(.48f, .42f, away));
    }

    public static int DetailAt(float distance)
    {
        int level = 0;
        while (level < Distances.Length && distance > Distances[level]) level++;
        return level;
    }

    public Scene Draw(float seconds, float aspect, Vector3 sway)
    {
        var camera = Camera(seconds);
        if (aspect < 1)
            camera = camera with { FieldOfView = 2 * Atan(Tan(camera.FieldOfView / 2) / Max(.5f, aspect)) };
        float behind = HeldLight ?? ProjectGame.Behind(seconds);
        // Around the left side, and a little lower at the end, so that it shines through the ears and the ruff.
        float around = float.Lerp(.75f, PI + .42f, behind);
        var key = Vector3.Normalize(new Vector3(Sin(around), float.Lerp(.62f, .38f, behind), Cos(around)));
        _globals["sway"] = new(sway, 1);

        _scene.Batches.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 40);
        // Up close, one shadow map over the bather holds hairs a third of a millimetre apart. It widens to the whole troop.
        float away = ProjectGame.Away(seconds);
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Lerp(new(0, -.09f, -.02f), new(.05f, -.1f, -1.3f), away), key, float.Lerp(.62f, 4.4f, away)),
            new(camera.Eye, seconds), new(key, 1), default, new(.16f, .17f, .21f, .22f));
        _scene.HazeAway = new(.13f, .16f, .23f);
        _scene.HazeGlow = new(.30f, .17f, .08f);
        _scene.SunLight = Vector3.Lerp(new(1.25f, 1.08f, .88f), new(1.55f, 1.2f, .86f), behind);
        _scene.LocalLights =
        [
            // Give the eyes a little more sky bounce as the warm key moves behind the ears.
            LocalLight.Point(new(-.75f, .25f, .25f), new Vector3(.40f, .52f, .74f) * .62f, 3),
            LocalLight.Point(new(.35f, .15f, .9f), Vector3.Lerp(new Vector3(.9f, .75f, .6f) * .17f,
                new(.31f, .36f, .44f), behind), 3)
        ];
        // Follow the plane of the eyes as the bather turns and breathes.
        float breath = .0022f * Sin(seconds * 1.6f);
        var angles = ProjectGame.Head(seconds);
        var eyes = Vector3.Transform(Monkey.LeftEye with { X = 0 }, CreateFromYawPitchRoll(angles.X, angles.Y, angles.Z));
        _scene.DepthOfField = new(Vector3.Distance(camera.Eye, eyes + Vector3.UnitY * breath), .09f, .010f * (1 - away) + .0005f);

        Bather(CreateTranslation(0, breath, 0), seconds, camera.Eye, shadow: true);
        for (int i = 0; i < Troop.Length; i++)
            Bather(CreateScale(Troop[i].Size) * CreateRotationY(Troop[i].Turn) * CreateTranslation(Troop[i].At),
                seconds + 3.7f * i + 1.3f, camera.Eye, shadow: away > 0, repeat: true);
        _scene.Batches.Add(new(_water, [new(Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _scene.Batches.Add(new(_snow, [new(Identity, Vector4.One)]) { Passes = RenderPass.Color });
        return _scene;
    }

    private void Bather(Matrix4x4 place, float seconds, Vector3 eye, bool shadow, bool repeat = false)
    {
        int level = HeldDetail is { } held ? (int)held : DetailAt(Vector3.Distance(eye, place.Translation));
        var look = _monkey.Levels[level];
        // The staggered background performances cross the 25-second boundary
        // during the pullback. Ease each animal back into its starting pose.
        float phase = repeat ? seconds % 25 : seconds;
        var turn = ProjectGame.Head(phase);
        float glance = Math.Clamp(ProjectGame.Head(phase + .14f).X - turn.X, -.09f, .09f);
        if (repeat)
            turn = Vector3.Lerp(turn, ProjectGame.Head(0), ProjectGame.Ease(23.6f, 25, phase));
        var head = CreateRotationZ(turn.Z) * CreateRotationX(turn.Y) * CreateRotationY(turn.X) * place;
        var body = CreateRotationY(turn.X * .12f) * place;

        Add(look.Face, head);
        Add(look.Ears, head);
        Fur(look.HeadFur, look.FurShadow, head);
        Fur(look.BodyFur, look.BodyShadow, body);
        Add(look.HeadHair, head);
        Add(look.BodyHair, body);
        float shut = ProjectGame.Lids(phase);
        foreach (int side in (int[])[1, -1])
        {
            var socket = CreateTranslation(Monkey.LeftEye with { X = Monkey.LeftEye.X * side }) * head;
            // The eyes lead the head a little and rest on the viewer.
            var gaze = CreateRotationY(-.35f * turn.X - side * .05f + glance) * CreateRotationX(-.3f * turn.Y);
            Add(_monkey.Eye, gaze * socket);
            if (!repeat && shut < .75f)
            {
                // A sliver of cold sky reflects on the cornea. Follow the
                // half-angle, just inside the lid so a blink occludes it.
                var center = socket.Translation;
                var view = Vector3.Normalize(eye - center);
                var half = Vector3.Normalize(view + Vector3.Normalize(new Vector3(-.4f, .22f, 1)));
                var glint = CreateTranslation(center + half * (Monkey.EyeSize * 1.026f));
                _scene.Batches.Add(new(_monkey.Catchlight, [new(glint, Vector4.One)]) { Passes = RenderPass.Color });
            }
            // The upper lid closes most of the way. The lower lid is the same shell upside down.
            // Close on a common seam to keep the iris from showing through at the corners.
            var seam = CreateRotationZ(side * -.075f) * socket;
            Add(_monkey.Lid, CreateRotationX(float.Lerp(-.34f, .206f, shut)) * seam);
            Add(_monkey.Lid, CreateRotationZ(PI) * CreateRotationX(float.Lerp(.40f, .194f, shut)) * seam);
        }

        void Add(Mesh mesh, in Matrix4x4 at, float alpha = 1) =>
            _scene.Batches.Add(new(Plain(mesh), [new(at, new(1, 1, 1, alpha))]) { Passes = shadow ? RenderPass.Both : RenderPass.Color });
        void Fur(Mesh near, Mesh caster, in Matrix4x4 at)
        {
            // A few shells are enough to cast the shadow of all.
            _scene.Batches.Add(new(Plain(near), [new(at, new(1, 1, 1, 0))]) { Passes = RenderPass.Color });
            if (shadow) _scene.Batches.Add(new(caster, [new(at, new(1, 1, 1, 0))]) { Passes = RenderPass.Shadow });
        }
    }

    private readonly Dictionary<Mesh, Mesh> _plain = [];

    // The same mesh without scattering or hair light, to compare with.
    private Mesh Plain(Mesh mesh)
    {
        if (!Hard || mesh.Shading is not { } shading) return mesh;
        if (!_plain.TryGetValue(mesh, out var plain))
            _plain[mesh] = plain = new(mesh.Vertices, mesh.Indices)
            {
                Maps = mesh.Maps, Uv1 = mesh.Uv1,
                Shading = shading.Shader.CreateMaterial(shading.Factors with { Scatter = default, ScatterDepth = 0, Hair = null, Translucency = default })
            };
        return plain;
    }

    private static Mesh Sheet(float size, int n, PbrMaterial material, SurfaceShader shader)
    {
        var vertices = new Vertex[(n + 1) * (n + 1)];
        var indices = new List<uint>();
        for (int j = 0; j <= n; j++)
            for (int k = 0; k <= n; k++)
            {
                uint i = (uint)(j * (n + 1) + k), o = i + (uint)n + 1;
                vertices[i] = new(new(size * (k / (float)n - .5f), Water, size * (j / (float)n - .5f)), Vector3.UnitY, Vector4.One, default);
                if (j < n && k < n) indices.AddRange([i, o, o + 1, i, o + 1, i + 1]);
            }
        return new(vertices, [.. indices]) { Shading = shader.CreateMaterial(material) };
    }

    // Snow-covered rocks around the pool. They lie in the shade of the woods, so their colors are dark.
    private static Mesh Banks()
    {
        const int Around = 220, Up = 40;
        var vertices = new Vertex[(Around + 1) * (Up + 1)];
        var indices = new List<uint>();
        Vector3 At(float a, float t)
        {
            float lumps = .5f + .22f * Sin(a * 9 + 2 * Sin(a * 4 + t * 3)) + .16f * Sin(a * 17 - t * 8) + .12f * Sin(a * 31 + t * 13);
            float r = 3.1f + .5f * Sin(a * 3 + 1) + 2.8f * t - .35f * lumps * Sin(PI * t);
            return new(r * Sin(a), Water - .05f + (.25f + .45f * lumps) * Sin(Min(t * 3, 1) * PI * .5f) + 3.2f * t * t, r * Cos(a) - .4f);
        }
        for (int j = 0; j <= Up; j++)
            for (int k = 0; k <= Around; k++)
            {
                float a = Tau * k / Around, t = (float)j / Up;
                var p = At(a, t);
                var n = Vector3.Normalize(Vector3.Cross(At(a + .01f, t) - p, At(a, t + .01f) - p));
                if (n.Y < 0) n = -n;
                float white = ProjectGame.Ease(.12f, .42f, n.Y) * ProjectGame.Ease(Water + .04f, Water + .16f, p.Y);
                vertices[j * (Around + 1) + k] = new(p, n, new(Vector3.Lerp(new(.006f, .006f, .007f), new(.014f, .017f, .022f), white), 1), default);
                if (j == Up || k == Around) continue;
                uint i = (uint)(j * (Around + 1) + k), o = i + Around + 1;
                indices.AddRange([i, o, o + 1, i, o + 1, i + 1]);
            }
        return new(vertices, [.. indices]) { Material = new(Vector4.One, 0, .85f) };
    }

    // The last light of the day above dark woods.
    private static EnvironmentMap Dusk()
    {
        const int Width = 64, Height = 32;
        var pixels = new Vector3[Width * Height];
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float around = (x + .5f) / Width * Tau - PI, up = PI / 2 - (y + .5f) / Height * PI;
                var d = new Vector3(Cos(up) * Cos(around), Sin(up), Cos(up) * Sin(around));
                float glow = Exp(6 * (Vector3.Dot(d, Vector3.Normalize(new(-.5f, .15f, -1))) - 1));
                pixels[y * Width + x] = d.Y < -.02f ? new(.05f, .055f, .065f)
                    : Vector3.Lerp(new(.20f, .24f, .34f), new(.10f, .16f, .32f), d.Y) + glow * new Vector3(.9f, .5f, .3f);
            }
        return EnvironmentMap.Bake(Width, Height, pixels, size: 32, samples: 64);
    }
}
