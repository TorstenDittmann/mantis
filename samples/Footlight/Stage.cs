using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The storyteller in the light of a lamp, a dark curtain far behind him and the subtitles.</summary>
internal sealed class Stage
{
    private static readonly Vector3 Lamp = Vector3.Normalize(new Vector3(.66f, .46f, .72f));
    // A light of their own for the eyes.
    private const int Wet = 2;
    private readonly Scene _scene = new() { ClearColor = new(.004f, .004f, .005f, 1) };
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _words;
    private readonly SkinnedModel _rig;
    private readonly Dictionary<string, int> _shapes = [];
    private readonly Mesh[] _looks;
    private readonly int _fixed;

    /// <summary>The compute pass blends the shapes. The CPU computes only joints and weights.</summary>
    public SkinPose Pose { get; }

    public Stage(SkinnedModel rig)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var groom = new Groom(rig);
        ShaderMaterial Look(string surface, PbrMaterial factors) => assets.Surface(surface).CreateMaterial(factors);
        var skin = Look("skin", new(Vector4.One, 0, .5f) { Scatter = new(.32f, .21f, .16f), ScatterDepth = .0034f }).With("portrait", Storyteller.Picture("face-color.jpg"))
            .With("relief", Storyteller.Picture("face-relief.jpg")).With("creases", Storyteller.Picture("face-creases.jpg"));
        // A strand covers less than a pixel in the wide shot. Broaden its highlights and
        // keep the light passing through from the cold window below the key on the face.
        ShaderMaterial Fiber(Vector3 dark, Vector3 light, float roughness, float backlight) =>
            Look("strand", new(Vector4.One, 0, roughness) { Hair = new(.005f, backlight) })
                .With("deep", new Vector4(dark, roughness)).With("pale", new Vector4(light, .5f));
        var gray = Fiber(new(.048f, .034f, .026f), new(.128f, .099f, .077f), .78f, .11f);
        var brows = Fiber(new(.042f, .028f, .019f), new(.107f, .078f, .055f), .78f, .06f);
        var lashes = Fiber(new(.005f, .004f, .003f), new(.020f, .017f, .014f), .66f, .08f);
        var down = Fiber(new(.105f, .051f, .031f), new(.19f, .111f, .073f), .84f, .08f);
        var lint = Fiber(new(.075f, .007f, .005f), new(.12f, .012f, .009f), .86f, .04f);
        var eye = Look("eye", new(Vector4.One, 0, .05f));
        var red = Look("wool", new(Vector4.One, 0, .95f)).With("yarn", new Vector4(.17f, .023f, .019f, 1)).With("knit", new Vector4(148, 40, .53f, 0));
        var navy = Look("wool", new(Vector4.One, 0, .88f)).With("yarn", new Vector4(.065f, .099f, .158f, 1)).With("knit", new Vector4(164, 50, .58f, 0));
        SkinPart Worn(string name, Mesh mesh, int bone) => Storyteller.Part(rig, name, mesh, [bone], _ => Vector4.UnitX);
        SkinPart Ball(string name, int bone) => Worn(name, Storyteller.Eye(Storyteller.Rest(rig, bone) + Storyteller.EyeShift), bone);
        Mesh jumper = Storyteller.Jumper(), cap = Storyteller.Cap(rig.Parts[0].Mesh);
        _rig = new([
            .. rig.Parts.Select(part => part.Name == "skin" ? RootShadow(part) : part),
            Ball("eye.L", Storyteller.EyeL), Ball("eye.R", Storyteller.EyeR), groom.Beard(), groom.Brows(), groom.Lashes(), groom.Temples(), groom.Down(), groom.Core(),
            Worn("cap", cap, Storyteller.Head), Worn("fuzz", Groom.Fuzz(cap, 16000, .0045f), Storyteller.Head),
            Storyteller.Part(rig, "jumper", jumper, [Storyteller.Chest, Storyteller.Neck], i =>
            {
                float neck = .55f * Storyteller.Ease(.40f, .12f, jumper.Vertices[i].UV.Y);
                return new(1 - neck, neck, 0, 0);
            })
        ], [.. rig.Bones], []);
        for (int i = 0; i < _rig.Morphs.Count; i++) _shapes[_rig.Morphs[i]] = i;
        Pose = _rig.CreatePose(SkinningMode.Gpu);
        _looks = [.. Pose.Meshes.Select((bare, i) => _rig.Parts[i].Name switch
        {
            "skin" => Shaded(bare, skin),
            "teeth" => new Mesh(bare.Vertices, bare.Indices)
            {
                Skin = bare.Skin, Material = new(new(.86f, .77f, .63f, 1), 0, .22f), Maps = new(Storyteller.Picture("teeth.jpg")), Uv1 = [.. bare.Vertices.Select(v => v.UV)]
            },
            "eye.L" or "eye.R" => Shaded(bare, eye),
            "brows" => Shaded(bare, brows),
            "lashes" => Shaded(bare, lashes),
            "down" => Shaded(bare, down),
            "core" => bare,
            "fuzz" => Shaded(bare, lint),
            "cap" => Shaded(bare, red),
            "jumper" => Shaded(bare, navy),
            _ => Shaded(bare, gray)
        })];

        var face = new Typeface(new FontFamily(assets.Font("ui")));
        _words = new(face, 15) { Color = new(1, .96f, .88f, 1), Weight = 500, Align = TextAlign.Center };
        _scene.Add(Curtain(), Matrix4x4.Identity, Vector4.One);
        _scene.Add(Bulb(), [.. Bulbs.Select(b => new Instance(Matrix4x4.CreateScale(b.W) * Matrix4x4.CreateTranslation(b.X, b.Y, b.Z), Vector4.One))]);
        _fixed = _scene.Batches.Count;
        // The lamp, high on his left. Its light is the sun of the scene, whose shadows are the softest.
        _scene.SunLight = new Vector3(1, .88f, .76f) * 1.15f;
        _scene.SunShadows = new() { Cascades = 1, Distance = 1.3f, Softness = .0045f, ContactLength = .012f, Resolution = 2048, CasterReach = 1.5f };
        _scene.Environment = new(Room(), 0, .24f);
        Vector3 at = new(0, 1.66f, .08f);
        LocalLight Soft(Vector3 from, Vector3 color, float wide, float tall) => LocalLight.Area(from, color, 4, at - from, wide, tall);
        LocalLight Window(float y, float z) { Vector3 from = new(-.78f, y, z); return LocalLight.Spot(from, new Vector3(.55f, .78f, 1.1f) * .42f, 3, at - from, .16f, .30f, shadows: true) with { Specular = .7f }; }
        _scene.LocalLights =
        [
            // The shine of the lamp in his eyes, what the floor throws back, and a cold window behind his right shoulder.
            Soft(at + Lamp * .95f, new Vector3(1, .83f, .66f) * .25f, .30f, .30f), Soft(new(.36f, 1.86f, .95f), new Vector3(1, .88f, .74f) * .05f, .22f, .26f) with { Specular = 9, Layers = Wet }, Soft(new(-.75f, 1.50f, .75f), new Vector3(.75f, .72f, .80f) * .15f, .8f, .8f) with { Specular = .2f },
            Window(1.98f, -.50f), Window(1.84f, -.36f), Window(1.70f, -.52f), Window(1.88f, -.60f)
        ];
        _scene.LocalShadowSize = 512;
        _scene.AmbientOcclusion = new() { Radius = .02f };
        _scene.Temporal = new();
        _scene.HdrExposure = 0;
        _scene.Bloom = new(1.2f, .12f);
        _scene.Grading = new(0, 0, 1.08f, .88f);
    }

    private static Mesh Shaded(Mesh bare, ShaderMaterial look) => new(bare.Vertices, bare.Indices) { Skin = bare.Skin, Shading = look };

    private static SkinPart RootShadow(SkinPart skin)
    {
        // Carry the soft shadow under the brows and sideburns in the skin's openness
        // channel. The green channel holds their density and follows the facial rig.
        var vertices = skin.Mesh.Vertices.Select(v => v with
        {
            Color = v.Color with { X = v.Color.X * (1 - .68f * Sqrt(Math.Clamp(v.Color.Y, 0, 1))) }
        }).ToArray();
        return skin.With(new Mesh(vertices, skin.Mesh.Indices));
    }

    private float Shape(string name) => (Pose.Morphs[_shapes[name + "Left"]] + Pose.Morphs[_shapes[name + "Right"]]) / 2;

    public Scene Draw(CameraPose camera, float aspect, float seconds, int shot, string? words, float opacity)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        _scene.CameraShot = shot;
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 12);
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 1.6f, 0), Lamp, .5f), new(camera.Eye, seconds), new(Lamp, 1), default, default);
        float lift = Max(Pose.Morphs[_shapes["browInnerUp"]], Shape("browOuterUp")), blink = Math.Clamp(Shape("eyeBlink") + .3f * Shape("eyeSquint"), 0, 1);
        var face = new Vector4(lift, Shape("browDown"), Math.Clamp(Max(Shape("mouthSmile"), .8f * Shape("cheekSquint")) + .4f * Shape("eyeSquint"), 0, 1.2f), .25f);
        for (int i = 0; i < _rig.Parts.Count; i++)
        {
            string name = _rig.Parts[i].Name;
            var color = name switch
            {
                "skin" => face,
                "eye.L" => new(Ahead(Storyteller.EyeL), blink),
                "eye.R" => new(Ahead(Storyteller.EyeR), blink),
                _ => Vector4.One
            };
            // The core casts the shadow of the skin. Keep subpixel beard and brow
            // silhouettes out of the shadow maps so that their edges do not shimmer.
            var passes = name switch
            {
                "core" => RenderPass.Shadow,
                "skin" or "down" or "fuzz" or "beard" or "brows" or "temples" => RenderPass.Color,
                _ => RenderPass.Both
            };
            _scene.Batches.Add(new(_looks[i], [new(Matrix4x4.Identity, color)]) { Passes = passes, Layers = name is "eye.L" or "eye.R" ? 1 | Wet : 1 });
        }
        var eyes = (Pose.BoneWorld(Storyteller.EyeL).Translation + Pose.BoneWorld(Storyteller.EyeR).Translation) / 2;
        _scene.DepthOfField = new(Vector3.Dot(eyes + new Vector3(0, 0, .012f) - camera.Eye, Vector3.Normalize(camera.Target - camera.Eye)), .032f, .026f);
        _hud.Begin(aspect);
        if (words != null)
        {
            _hud.Text(0, _hud.Height - 37, words, _words with { Color = new(0, 0, 0, opacity * .85f) }, _hud.Width);
            _hud.Text(0, _hud.Height - 38, words, _words with { Color = _words.Color with { W = opacity } }, _hud.Width);
        }
        _hud.AppendTo(_scene);
        return _scene;

        Vector3 Ahead(int bone) => Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, Pose.BoneWorld(bone)));
    }

    // Lamps of the theatre far behind him. The lens turns them into soft discs.
    private static readonly Vector4[] Bulbs = [new(-.92f, 1.80f, -.98f, .024f), new(-.66f, 1.74f, -1.0f, .020f), new(-.42f, 1.715f, -1.0f, .022f), new(.40f, 1.72f, -1.0f, .022f), new(.65f, 1.75f, -1.0f, .020f), new(.93f, 1.81f, -.98f, .024f)];

    private static Mesh Bulb()
    {
        const int Around = 16, Rings = 8;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int r = 0; r <= Rings; r++)
        for (int k = 0; k <= Around; k++)
        {
            float up = PI * r / Rings, turn = Tau * k / Around;
            var p = new Vector3(Sin(up) * Cos(turn), Cos(up), Sin(up) * Sin(turn));
            vertices.Add(new(p, p, Vector4.One, default));
            if (r == Rings || k == Around) continue;
            uint a = (uint)(r * (Around + 1) + k), b = a + Around + 1;
            indices.AddRange([a, a + 1, b, a + 1, b + 1, b]);
        }
        return new([.. vertices], [.. indices]) { Material = new(new(0, 0, 0, 1), 0, 1, new Vector3(1.5f, .72f, .26f)) };
    }

    private static Mesh Curtain()
    {
        const int Columns = 480, Rows = 16;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        float Fold(float x) => -1.1f + .045f * Sin(x * 19 + Sin(x * 5)) + .016f * Sin(x * 37 + 1);
        for (int r = 0; r <= Rows; r++)
        for (int k = 0; k <= Columns; k++)
        {
            float x = (k / (float)Columns - .5f) * 5, y = r * (3f / Rows);
            float drape = x + .026f * (3 - y) * Sin(3 * x + y);
            float slope = (Fold(drape + .001f) - Fold(drape - .001f)) / .002f;
            float light = .48f + .52f * Exp(-3 * (y - 1.75f) * (y - 1.75f));
            vertices.Add(new(new(x, y, Fold(drape)), Vector3.Normalize(new(-slope, 0, 1)), new(.005f * light, .014f * light, .017f * light, 1), default));
            if (r == Rows || k == Columns) continue;
            uint a = (uint)(r * (Columns + 1) + k), b = a + Columns + 1;
            indices.AddRange([a, a + 1, b, a + 1, b + 1, b]);
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .9f) };
    }

    // A dim room with a warm lamp in front and a pale window behind, for the shine of the eyes.
    private static EnvironmentMap Room()
    {
        const int Width = 64, Height = 32;
        var pixels = new Vector3[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            float around = (x + .5f) / Width * Tau - PI, up = PI / 2 - (y + .5f) / Height * PI;
            var d = new Vector3(Cos(up) * Cos(around), Sin(up), Cos(up) * Sin(around));
            float Glow(Vector3 at, float tight) => Exp(tight * (Vector3.Dot(d, Vector3.Normalize(at)) - 1));
            pixels[y * Width + x] = Vector3.Lerp(new(.16f, .12f, .1f), new(.3f, .3f, .34f), .5f + .5f * d.Y)
                + new Vector3(5, 3.9f, 2.8f) * Glow(new(.6f, .5f, .8f), 30) + new Vector3(1.1f, 1.7f, 2.4f) * Glow(new(-.9f, .5f, .1f), 14);
        }
        return EnvironmentMap.Bake(Width, Height, pixels, size: 32, samples: 64);
    }
}
