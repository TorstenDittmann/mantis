using System.Numerics;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    // Two cards share one mesh. Each card has adjacent red and green material
    // slots sharing a single transform. The bottom card is a child of the top.
    private static ModelScene Cards()
    {
        const string json = """
            {"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],
             "nodes":[{"mesh":0,"translation":[-4,1.5,0],"children":[1]},{"mesh":0,"translation":[0,-3,0]}],
             "meshes":[{"primitives":[{"attributes":{"POSITION":0},"material":0},{"attributes":{"POSITION":1},"material":1}]}],
             "materials":[{"emissiveFactor":[1,0,0],"pbrMetallicRoughness":{"baseColorFactor":[0,0,0,1]}},
                          {"emissiveFactor":[0,1,0],"pbrMetallicRoughness":{"baseColorFactor":[0,0,0,1]}}],
             "accessors":[{"bufferView":0,"componentType":5126,"count":6,"type":"VEC3","min":[-1,-0.5,0],"max":[0,0.5,0]},
                          {"bufferView":0,"byteOffset":72,"componentType":5126,"count":6,"type":"VEC3","min":[0,-0.5,0],"max":[1,0.5,0]}],
             "bufferViews":[{"buffer":0,"byteLength":144}],"buffers":[{"byteLength":144}]}
            """;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        int length = (json.Length + 3) & ~3;
        writer.Write(0x46546c67);
        writer.Write(2);
        writer.Write(28 + length + 144);
        writer.Write(length);
        writer.Write(0x4e4f534a);
        writer.Write(Encoding.ASCII.GetBytes(json.PadRight(length)));
        writer.Write(144);
        writer.Write(0x004e4942);
        foreach (float x in new float[] { -1, 0 })
        {
            void Corner(float u, float v) { writer.Write(x + u); writer.Write(v); writer.Write(0f); }
            Corner(0, -.5f); Corner(1, -.5f); Corner(1, .5f);
            Corner(0, -.5f); Corner(1, .5f); Corner(0, .5f);
        }
        stream.Position = 0;
        return Assets.ReadScene(stream);
    }

    private static Matrix4x4 At(float x, float y) => Matrix4x4.CreateTranslation(x, y, 0);
    private static readonly ModelScene Model = Cards();
    private static readonly ModelPose Pose = Model.CreatePose();
    private static readonly Batch[] Snapshot = Model.Instantiate(At(8, 0));
    private static readonly Scene Scene = new()
    {
        ClearColor = new(0, 0, 1, 1),
        ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 8), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreateOrthographic(12, 6, .1f, 20),
        Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitX, 8, 1024),
            new(0, 0, 8, 0), new(1, 0, 0, 1), default, default)
    };

    private static Scene Frame(int mode)
    {
        Scene.Batches.Clear();
        if (mode == 7) return Scene;
        if (mode == 8) Model.AppendTo(Scene); // Immutable authored draws temporarily replace the live pose.
        else if (mode != 6)
        {
            if (mode == 0) Pose.Reset();
            else
            {
                if (mode == 3) // Undo overlapping edits before submission. No instance should change.
                {
                    Pose.SetLocal(1, At(3, -3));
                    Pose.SetLocal(0, At(2, 1.5f));
                }
                Pose.SetLocal(1, At(mode == 1 ? 0 : mode is 5 or 9 ? 2 : -2, -3));
                Pose.SetLocal(0, mode < 4 ? At(0, 1.5f) : Matrix4x4.CreateScale(-1, 1, 1) * At(-1, 1.5f));
                Pose.SetPlacement(mode == 9 ? At(1, 0) : Matrix4x4.Identity);
            }
            Pose.AppendTo(Scene);
        }
        // Submit the retained immutable copy last, even when earlier slots change owners.
        Scene.Batches.AddRange(Snapshot);
        return Scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(192, 96, true, "Pose", "review");
        for (int i = 0; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i])), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                buffers = host.GeometryBuffers, bytes = host.GeometryBytes, upload = host.UploadedBytes,
                draws = host.DrawCalls, triangles = host.Triangles
            }));
        }
    }
#endif
}
