using System.Diagnostics;
using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A synthetic three-part rig: a skinned, textured body over three joints, a skinned arm with its own palette in a
// different joint order, and a rigid hat that follows the head. The body and the hat share a "puff" shape, and
// the body has a "lean" shape whose normals follow from its triangles. "cpu" deforms each pose on the CPU, "gpu"
// in the compute pass and "bind" leaves every pose at rest. The "check" scenario walks nine characters
// through six frames under two cached sun cascades, ambient occlusion and temporal anti-aliasing, holds the
// third frame, and keeps a tenth character far outside every pass. Each character's instance array is reused
// across frames, so a GPU pose would be kept in the static cascade cache if it were not a moving caster.
// Each character of "check" also wears a plume of HairRibbons on its head, whose guides swing with the time.
// "crowd" draws hundreds of independently animated characters and reports their cost. "reveal" has characters that only
// one pass can see and others that nothing sees until the camera turns, one teleports or time jumps. "hidden",
// "mostly" and "visible" animate a crowd of which none, a tenth or all is in view, and then look at the rest.
internal static partial class Program
{
    private static SkinnedModel Rig = BuildRig();
    private static string Clip = "sway";
    // Hold one pose and then advance three times to exercise reuse of both deformed buffers.
    private static readonly float[] Times = [.3f, .45f, .45f, .6f, .75f, .9f];
    private static readonly Mesh Ground = new([
        new(new(-40, 0, 40), Vector3.UnitY, Vector4.One, new(0, 0)), new(new(40, 0, 40), Vector3.UnitY, Vector4.One, new(1, 0)),
        new(new(40, 0, -40), Vector3.UnitY, Vector4.One, new(1, 1)), new(new(-40, 0, -40), Vector3.UnitY, Vector4.One, new(0, 1))
    ], [0, 2, 1, 0, 3, 2]) { Material = new PbrMaterial(new(.45f, .42f, .38f, 1), 0, .85f) };
    private static readonly Instance[] GroundInstance = [new(Matrix4x4.Identity, Vector4.One)];
    private static readonly List<(SkinPose Pose, Instance[] Instances, float Offset)> Characters = [];
    private static readonly List<(HairRibbons Hair, Vector3[] Points)> Plumes = [];
    private static string _mode = "";

    private const int PlumeGuides = 5, PlumePoints = 10;

    private static HairRibbons BuildPlume() => new(PlumeGuides, PlumePoints, 7,
        new PbrMaterial(new(.5f, .12f, .08f, 1), 0, .5f), (guide, ribbon, point) =>
        {
            float v = point / (PlumePoints - 1f);
            var (sin, cos) = MathF.SinCos(guide * 2.1f + ribbon * .9f + v);
            var side = new Vector3(sin, 0, cos);
            return new(side * (.02f + .05f * v), side, .018f * (1 - .7f * v), new(ribbon / 6f, v))
            {
                First = new(side * .02f * v, ribbon * 2.2f + 5 * v), Second = new(new(.05f * v, 0, 0), guide + 3 * v)
            };
        });

    // Guides rise from the hat and fall over behind it, in the space of the head.
    private static void Plume(Scene scene, int i, SkinPose pose, Instance[] instances, float time)
    {
        while (Plumes.Count <= i) Plumes.Add((BuildPlume(), new Vector3[PlumeGuides * PlumePoints]));
        var (hair, points) = Plumes[i];
        for (int k = 0; k < points.Length; k++)
        {
            float v = k % PlumePoints / (PlumePoints - 1f), x = (k / PlumePoints - 2) * .05f;
            points[k] = new(x * (1 + v) + .12f * v * MathF.Sin(5 * time + 2 * v), .16f + .9f * v - 1.1f * v * v, .1f - .6f * v);
        }
        hair.Pose(points, pose.BoneWorld(3), -7 * time, 9 * time);
        scene.Batches.Add(new(Posed(_mode) ? hair.Mesh : hair.Expand(), instances));
    }

    private static Vertex Point(Vector3 position, Vector3 normal) => new(position, normal, Vector4.One, default);

    // A tube from a to b. Rings run along the axis, so a weight can follow the distance along it.
    private static (List<Vertex> Vertices, List<uint> Indices) Tube(Vector3 a, Vector3 b, float radius, int rings, int sides)
    {
        var axis = Vector3.Normalize(b - a);
        var side = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
        var up = Vector3.Cross(side, axis);
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int r = 0; r <= rings; r++)
        {
            var center = Vector3.Lerp(a, b, r / (float)rings);
            for (int s = 0; s < sides; s++)
            {
                float angle = s * 2 * MathF.PI / sides;
                var normal = MathF.Cos(angle) * side + MathF.Sin(angle) * up;
                vertices.Add(Point(center + radius * normal, normal));
            }
        }
        for (int r = 0; r < rings; r++)
        for (int s = 0; s < sides; s++)
        {
            uint i0 = (uint)(r * sides + s), i1 = (uint)(r * sides + (s + 1) % sides);
            uint j0 = i0 + (uint)sides, j1 = i1 + (uint)sides;
            indices.AddRange([i0, j0, i1, i1, j0, j1]);
        }
        return (vertices, indices);
    }

    private static Mesh Box(Vector3 min, Vector3 max, PbrMaterial material)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var u = MathF.Abs(n.Y) > .5f ? Vector3.UnitX : Vector3.UnitY;
            var v = Vector3.Cross(n, u);
            uint start = (uint)vertices.Count;
            var center = (min + max) / 2;
            var half = (max - min) / 2;
            foreach (var (x, y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                vertices.Add(Point(center + half * (n + x * u + y * v), n));
            indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
        }
        return new Mesh([.. vertices], [.. indices]) { Material = material };
    }

    private static float Tent(float x, float center, float width) => MathF.Max(0, 1 - MathF.Abs(x - center) / width);

    private static SkinnedModel BuildRig()
    {
        Bone B(string name, int parent, Vector3 t) => new(name, parent, t, Quaternion.Identity, Vector3.One);
        Bone[] bones =
        [
            B("root", -1, default), B("spine", 0, new(0, .5f, 0)), B("chest", 1, new(0, .5f, 0)),
            B("head", 2, new(0, .3f, 0)), B("elbow", 2, new(.4f, -.1f, 0))
        ];
        // Joint palettes in rig space: each inverse bind undoes the joint's rest position.
        Matrix4x4 Inverse(Vector3 world) => Matrix4x4.CreateTranslation(-world);

        var (body, bodyIndices) = Tube(Vector3.Zero, new(0, 1.2f, 0), .17f, 12, 10);
        var bodyWeights = body.Select(v =>
        {
            float y = v.Position.Y;
            var w = new Vector4(Tent(y, 0, .5f), Tent(y, .5f, .5f), Tent(y, 1, .5f), 0);
            if (y > 1) w.Z = 1;
            return new SkinWeights(0, 1, 2, 0, w / Vector4.Sum(w));
        }).ToArray();
        // The body has a base color texture, as a textured rig file has.
        var checks = new Atlas(2, 2, [255, 255, 255, 255, 90, 60, 160, 255, 90, 60, 160, 255, 255, 255, 255, 255]);
        var bodyVertices = body.Select(v => v with { UV = new(v.Position.X * 3, v.Position.Y * 3) }).ToArray();
        var bodyPart = new SkinPart("body", new Mesh(bodyVertices, [.. bodyIndices])
            {
                Material = new PbrMaterial(new(.75f, .55f, .4f, 1), 0, .6f),
                Maps = new SurfaceMaps(new TextureMap(checks)), Uv1 = new Vector2[bodyVertices.Length]
            },
            [0, 1, 2], [Inverse(default), Inverse(new(0, .5f, 0)), Inverse(new(0, 1, 0))], bodyWeights,
            new("puff", [.. bodyVertices.Select(v => v.Normal * .12f * Tent(v.Position.Y, .6f, .4f))]),
            new("lean", [.. bodyVertices.Select(v => new Vector3(.25f * MathF.Max(0, v.Position.Y - .7f), 0, 0))]));

        // The arm palette lists the elbow first, then the chest.
        var (arm, armIndices) = Tube(new(.12f, .9f, 0), new(.8f, .9f, 0), .07f, 8, 8);
        var armWeights = arm.Select(v =>
        {
            float t = Math.Clamp((v.Position.X - .3f) / .25f, 0, 1);
            return new SkinWeights(1, 0, 0, 0, new(1 - t, t, 0, 0));
        }).ToArray();
        var armPart = new SkinPart("arm", new Mesh([.. arm], [.. armIndices])
                { Material = new PbrMaterial(new(.3f, .45f, .7f, 1), 0, .5f) },
            [4, 2], [Inverse(new(.4f, .9f, 0)), Inverse(new(0, 1, 0))], armWeights);

        // The hat is modeled in the head's space and follows it rigidly.
        var box = Box(new(-.22f, 0, -.22f), new(.22f, .16f, .22f), new PbrMaterial(new(.85f, .8f, .25f, 1), 0, .4f));
        var hat = SkinPart.Rigid("hat", box, 3, new MorphTarget("puff", [.. box.Vertices.Select(v => new Vector3(0, v.Position.Y, 0))]));

        Vector4 Turn(Vector3 axis, float angle) => Quaternion.CreateFromAxisAngle(axis, angle).AsVector4();
        float[] times = [0, .5f, 1, 1.5f, 2];
        BoneTrack Rotate(int bone, Vector3 axis, params float[] angles) =>
            new(bone, TrackPath.Rotation, Interpolation.Linear, times, [.. angles.Select(a => Turn(axis, a))]);
        var clip = new MotionClip("sway", [
            new(0, TrackPath.Translation, Interpolation.Linear, times,
                [default, new(0, .06f, 0, 0), default, new(0, .06f, 0, 0), default]),
            Rotate(1, Vector3.UnitZ, 0, .45f, 0, -.45f, 0),
            Rotate(2, Vector3.UnitX, 0, .35f, .5f, -.25f, 0),
            Rotate(4, Vector3.UnitZ, 0, -.9f, -1.4f, -.6f, 0),
            Rotate(3, Vector3.UnitY, 0, .7f, 1.4f, .7f, 0)
        ], new MorphTrack(0, Interpolation.Linear, times, [0, 1, .2f, .8f, 0]), new MorphTrack(1, Interpolation.Linear, times, [0, -.6f, 1.2f, .5f, 0]));
        return new SkinnedModel([bodyPart, armPart, hat], bones, [clip]);
    }

    // Both deform on the GPU. "streamed" sends the rig ahead as a game does while a character is far off, in compact form
    // and without a CPU copy, so what arrives must do for the compute pass.
    private static bool Posed(string mode) => mode is "gpu" or "streamed";

    private static Vector4 Tint(int i) => new(.8f + .2f * (i % 3) / 2, .85f + .15f * (i % 2), .8f + .2f * (i % 4) / 3, 1);

    private static void Populate(string mode, int count, int columns, float spacing)
    {
        if (Characters.Count != 0) return;
        var skinning = Posed(mode) ? SkinningMode.Gpu : SkinningMode.Cpu;
        for (int i = 0; i < count; i++)
        {
            float x = (i % columns - (columns - 1) / 2f) * spacing, z = -(i / columns) * spacing;
            var placement = Matrix4x4.CreateRotationY(.6f * i) * Matrix4x4.CreateTranslation(x, 0, z);
            Characters.Add((Rig.CreatePose(skinning), [new(placement, Tint(i))], .37f * i));
        }
    }

    private static (Scene Scene, Vector3 Eye) Lit(Vector3 eye, Vector3 target, float time, float shadows, float far)
    {
        var view = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY);
        return (new Scene
        {
            ViewProjection = view * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.5f, .1f, far),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, time),
                new(Vector3.Normalize(new Vector3(-.7f, .55f, .3f)), 1.7f), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = shadows, Resolution = 1024 }
        }, eye);
    }

    // Seconds of the clip in each frame of "reveal". The camera turns to the second stage in frame 4, a character
    // teleports there in frame 6, time jumps back in frame 8 and the camera pans in frame 10.
    private static readonly float[] RevealTimes = [.3f, .4f, .5f, .6f, .7f, .8f, .9f, 1, .2f, .3f, .4f, .5f];
    private const int Turn = 4, Teleport = 6, Pan = 10;
    private static readonly Vector3 Second = new(60, 0, 0), Filmed = new(30, 0, 0);
    private static readonly RenderTexture Feed = new(96, 96);
    private static readonly EnvironmentMap Sky = EnvironmentMap.Bake(2, 1, [new(.4f, .5f, .6f), new(.2f, .2f, .2f)], 8, 4);
    private static readonly LiveReflection Puddle = LiveReflection.Floor(default, new(6, .05f, 6), size: 256);
    private static readonly Mesh Polished = new(Ground.Vertices, Ground.Indices) { Material = new PbrMaterial(new(.3f, .3f, .32f, 1), 0, .05f) };
    private static readonly Mesh Screen = new([
        new(new(-.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(0, 1)), new(new(.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(1, 1)),
        new(new(.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(1, 0)), new(new(-.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(0, 0))
    ], [0, 1, 2, 0, 2, 3])
    {
        Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One), Maps = new SurfaceMaps(Emissive: new TextureMap(Feed.Image)),
        Uv1 = new Vector2[4]
    };
    private static readonly Instance[] Places = [new(Matrix4x4.CreateScale(1.4f) * Matrix4x4.CreateTranslation(-1.7f, 1.3f, -1), Vector4.One)];
    private static readonly Instance[] Floors = [new(Matrix4x4.Identity, Vector4.One), new(Matrix4x4.CreateTranslation(Second with { X = 90 }), Vector4.One)];

    private static Scene Reveal(string mode, int frame)
    {
        // Only the sun, the second camera and the mirror see the first three. Three more, one that moves only in the first
        // frame and one that arrives later are on the second stage. The last stands beside it until the camera pans.
        (Vector3 Place, RenderPass Passes)[] cast =
        [
            (new(.2f, 0, .4f), RenderPass.Shadow), (Filmed, RenderPass.Color), (new(1, 4, -6), RenderPass.Color),
            (Second + new Vector3(-1.2f, 0, 0), RenderPass.Both), (Second, RenderPass.Both), (Second + new Vector3(1.2f, 0, 0), RenderPass.Both),
            (Second + new Vector3(-.6f, 0, -1.2f), RenderPass.Both), (Second + new Vector3(.6f, 0, -1.2f), RenderPass.Both),
            (Second + new Vector3(4.3f, 0, 0), RenderPass.Color)
        ];
        if (Characters.Count == 0)
            for (int i = 0; i < cast.Length; i++)
                Characters.Add((Rig.CreatePose(Posed(mode) ? SkinningMode.Gpu : SkinningMode.Cpu), [], .37f * i));
        float time = RevealTimes[frame];
        var stage = frame < Turn ? default : frame < Pan ? Second : Second + new Vector3(1.5f, 0, 0);
        var (scene, eye) = Lit(stage + new Vector3(.4f, 1.6f, 4.2f), stage + new Vector3(0, .6f, -.6f), time, 12, 30);
        scene.Temporal = new TemporalAntialiasing(.85f);
        scene.Environment = new EnvironmentLighting(Sky);
        scene.LiveReflections.Add(Puddle);
        scene.Batches.Add(new(Polished, Floors));
        scene.Batches.Add(new(Screen, Places) { Passes = RenderPass.Color });
        var filming = Filmed + new Vector3(0, 1, 3);
        scene.Views.Add(new(Feed, Matrix4x4.CreateLookAt(filming, Filmed + new Vector3(0, .7f, 0), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1, .1f, 12), filming));
        for (int i = 0; i < cast.Length; i++)
        {
            var (place, passes) = cast[i];
            if (i == 7 && frame < Teleport) place = new(400, 0, 400);
            var (pose, _, offset) = Characters[i];
            if (i != 6 || frame == 0) pose.Sample(Clip, time + offset);
            pose.AddTo(scene, Matrix4x4.CreateRotationY(.6f * i) * Matrix4x4.CreateTranslation(place), Tint(i), passes);
        }
        return scene;
    }

    // The crowd in view stands at the origin and the rest far behind the camera, which looks at the rest in the last two frames.
    private static Scene Cohort(string mode, string scenario, int frame, int frames, int crowd)
    {
        int shown = scenario switch { "hidden" => 0, "mostly" => crowd / 10, _ => crowd };
        if (Characters.Count == 0)
            for (int i = 0; i < crowd; i++)
            {
                int place = i < shown ? i : i - shown;
                var position = new Vector3((place % 20 - 9.5f) * 1.5f, 0, -(place / 20) * 1.5f + (i < shown ? 0 : 300));
                Characters.Add((Rig.CreatePose(Posed(mode) ? SkinningMode.Gpu : SkinningMode.Cpu),
                    [new(Matrix4x4.CreateTranslation(position), Tint(i))], .37f * i));
            }
        var stage = new Vector3(0, 0, frame >= frames - 2 && shown < crowd ? 300 : 0);
        float time = frame / 60f;
        var (scene, _) = Lit(stage + new Vector3(0, 9, 22), stage + new Vector3(0, 0, -3), time, 60, 80);
        scene.Batches.Add(new(Ground, GroundInstance));
        long start = Stopwatch.GetTimestamp();
        foreach (var (pose, instances, offset) in Characters)
        {
            pose.Sample(Clip, time + offset);
            foreach (var mesh in pose.Meshes) scene.Batches.Add(new(mesh, instances));
        }
        PoseMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return scene;
    }

    private static Scene Frame(string mode, string scenario, int frame, int frames, int crowd)
    {
        if (scenario == "reveal") return Reveal(mode, frame);
        if (scenario is "hidden" or "mostly" or "visible") return Cohort(mode, scenario, frame, frames, crowd);
        bool check = scenario == "check";
        if (check) Populate(mode, 9, 3, 1.3f);
        else Populate(mode, crowd, 20, 2.5f);
        if (check && Characters.Count == 9)
        {
            // Far outside the camera and every cascade. It must never be deformed on the GPU.
            var far = Rig.CreatePose(Posed(mode) ? SkinningMode.Gpu : SkinningMode.Cpu);
            Characters.Add((far, [new(Matrix4x4.CreateTranslation(400, 0, 400), Vector4.One)], 0));
        }
        var eye = check ? new Vector3(.4f, 2.2f, 4.2f) : new Vector3(0, 9, 12);
        var target = check ? new Vector3(0, .7f, -1.2f) : new Vector3(0, 0, -8);
        var view = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(check ? .8f : .7f, 1.5f, .1f, check ? 30 : 80);
        float time = check ? Times[frame] : frame / 30f;
        var scene = new Scene
        {
            ViewProjection = view * projection,
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, time),
                new(Vector3.Normalize(new Vector3(-.7f, .55f, .3f)), 1.7f), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = check ? 12 : 30, Resolution = 1024 },
            AmbientOcclusion = check ? new AmbientOcclusion(.4f, 1.2f) : null,
            Temporal = check ? new TemporalAntialiasing(.85f) : null
        };
        scene.Batches.Add(new(Ground, GroundInstance));
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < Characters.Count; i++)
        {
            var (pose, instances, offset) = Characters[i];
            if (mode != "bind") pose.Sample(Clip, time + offset);
            foreach (var mesh in pose.Meshes) scene.Batches.Add(new(mesh, instances));
            if (check) Plume(scene, i, pose, instances, mode == "bind" ? 0 : time + offset);
        }
        PoseMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return scene;
    }

    private static double PoseMs;

    // CPU memory a pose holds beyond the shared rig: per-vertex arrays on the CPU, palettes on the GPU.
    private static long PoseBytes(string mode) => Posed(mode)
        ? Rig.Parts.Sum(p => p.Palette.Count * 64L)
        : Rig.VertexCount * 48L + Rig.Parts.Sum(p => p.Palette.Count * 64L);

    private static string Report(GpuHost host, string mode, int count) =>
        System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["characters"] = count,
            ["skinnedParts"] = host.SkinnedParts,
            ["skinnedVertices"] = host.SkinnedVertices,
            ["skinsCulled"] = host.SkinsCulled,
            ["skinBytes"] = host.SkinBytes,
            ["uploadedBytes"] = host.UploadedBytes,
            ["paletteBytes"] = host.PaletteUploadBytes,
            ["liveFaces"] = host.LiveReflectionFaces.Drawn,
            ["geometryBytes"] = host.GeometryBytes,
            ["drawCalls"] = host.DrawCalls,
            ["triangles"] = host.Triangles,
            ["culledInstances"] = host.CulledInstances,
            ["staticRedraws"] = host.StaticCascadeRedraws,
            ["cascades"] = host.ShadowCascades,
            ["cascadeTriangles"] = Enumerable.Range(0, host.ShadowCascades).Select(c => host.CascadeStats(c).Triangles).ToArray(),
            ["poseMs"] = PoseMs,
            ["submissionMs"] = host.LastTimings.SubmissionMs,
            ["waitMs"] = host.LastTimings.WaitMs,
            ["uploadMs"] = host.LastTimings.UploadMs,
            ["poseBytes"] = PoseBytes(mode) * count,
            ["rigVertices"] = Rig.VertexCount,
            ["parts"] = Rig.Parts.Count
        });

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, string scenario, int frame, int frames, int crowd)
    {
        _mode = mode;
        Renderer.Render(Frame(mode, scenario, frame, frames, crowd));
        return Report(Renderer.Host, mode, Characters.Count);
    }

    /// <summary>The last frame's motion vectors for the page to read back, as the browser cannot wait for them.</summary>
    [JSExport]
    public static nint MotionTexture() => Renderer.Host.MotionTarget is var target and not 0
        ? Mantis.Gpu.Api.GetGPUTextureNative(target) : 0;
#else
    // Arguments: width, height, mode, scenario, frames and crowd size. Writes scenario-mode-frame.png and, with temporal
    // anti-aliasing, the motion vectors as raw little-endian floats. Prints one JSON line per frame.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        _mode = args[2];
        string scenario = args[3];
        int frames = int.Parse(args[4]), crowd = args.Length > 5 ? int.Parse(args[5]) : 0;
        // An optional rig file replaces the synthetic rig in the crowd, for realistic vertex counts.
        if (args.Length > 6)
        {
            using var manifest = new MemoryStream("{\"rigs\":{\"crowd\":\"crowd.glb\"}}"u8.ToArray());
            Rig = Mantis.Game.Assets.Load(manifest, _ => File.OpenRead(args[6])).Rig("crowd");
            Clip = Rig.Clips[0].Name;
        }
        using var host = new NativeHost(width, height, true, "Skinning", "review") { CaptureMotion = scenario is "check" or "reveal", ProfileFrames = true };
        if (_mode == "streamed")
        {
            host.CompactGeometry = true;
            Rig.DropCpuCopy();
            using var area = host.Stream(Rig.Parts.Select(p => new Batch(p.Mesh, GroundInstance)));
            for (int i = 0; i < 100 && !area.Ready; i++)
            {
                var empty = new Scene { ViewProjection = Matrix4x4.Identity, Lighting = new Lighting(Matrix4x4.Identity, default, default, default, default) };
                empty.Batches.Add(new(Ground, GroundInstance));
                host.Draw(empty, null);
                Thread.Sleep(5);
            }
            if (!area.Ready) throw new InvalidOperationException("The rig did not arrive.");
        }
        for (int i = 0; i < frames; i++)
        {
            // A cohort saves only its last frames, which show what was hidden.
            bool save = scenario is not ("hidden" or "mostly" or "visible") || i >= frames - 2;
            host.Draw(Frame(_mode, scenario, i, frames, crowd), save ? $"{scenario}-{_mode}-{i}.png" : null);
            if (host.MotionVectors is { } motion)
                File.WriteAllBytes($"{scenario}-{_mode}-{i}.motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(motion.AsSpan()).ToArray());
            Console.WriteLine(Report(host, _mode, Characters.Count));
        }
    }
#endif
}
