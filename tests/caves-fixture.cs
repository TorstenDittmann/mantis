using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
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

// Inside a closed cave, so rock covers the whole frame and a crack shows the red background. The coarse pixel error puts
// different detail levels next to each other. Bodies and a character move in it meanwhile. Frames run in order. See
// caves-smoke.cs.
internal static partial class Program
{
    private const int Width = 480, Height = 270;
    private static readonly Vector3[] Eyes = [new(0, 1, 0), new(-14, 3, 2), new(15, -3, -6), new(2, 9, 1)];
    private static readonly Sculpture Cave = Sculpture.Everything.Carve(Sculpture.Union(3,
        Sculpture.Sphere(9), Sculpture.Capsule(new(-30, 6, 8), new(28, -7, -14), 4), Sculpture.Capsule(new(3, 30, 3), new(0, 0, 0), 3, 5),
        Sculpture.Torus(17, 3).Turn(new(.1f, 0, .15f, .98f)))).Rough(1.6f, 7, 4, 554).Join(Sculpture.Sphere(1.5f).Move(new(4, 3, 3)).As(1), .5f);
    private static readonly SculptedGround Ground = new(Cave, .5f, 4096);
    private static readonly SculptedGeometry Geometry = new(Ground, m => m == 1 ? new(.02f, .2f, .6f, 1) : new(.02f, .45f, .16f, 1));
    private static readonly RigidWorld World = new();
    private static readonly CharacterCapsule Walker = Fill();
    private static int Triangles;

    private static CharacterCapsule Fill()
    {
        World.AddGround(Ground);
        for (int i = 0; i < 24; i++)
            World.Add(RigidMotion.Dynamic, [i % 3 == 0 ? RigidShape.Sphere(.35f) : RigidShape.Box(new(.3f, .2f, .4f))], new(i % 6 * 1.1f - 3, i / 12 * 1.5f, i / 6 % 2 * 1.3f - 2), new(.1f * (i % 5), .2f, .1f, .9f));
        return new(World, new(-2, -2, 3));
    }

    /// <summary>0 to 3 are views, 4 has mismatched borders on purpose, 5 is view 0 after digging, 6 after leaving and returning.</summary>
    private static Scene Frame(int mode)
    {
        if (mode == 5)
        {
            Ground.Dig(Sculpture.Sphere(4).Rough(.8f, 2, 3, 5).Move(new(9, -2.5f, -5.5f)), .8f);
            Ground.Fill(Sculpture.Capsule(new(6, -9, -5), new(7, 9, -7), 1).As(1), 1);
            Ground.Smooth(Sculpture.Sphere(3).Move(new(6, -5, -5)));
        }
        if (mode == 6) Ground.Stream(new(4000, 0, 0), 20);
        Ground.Stream(default, 48);
        for (int i = 0; i < 60; i++)
        {
            Walker.Move(new(new(2 - mode % 3 * 1.5f, mode % 2), i == 30, false));
            World.Step();
        }
        int view = mode < 4 ? mode : 0;
        var eye = Eyes[view];
        var look = view switch { 0 => new Vector3(1, -.2f, -.6f), 1 => new(-1, .1f, .3f), 2 => new(.6f, .1f, 1), _ => new(.05f, -1, .1f) };
        var scene = new Scene
        {
            ClearColor = new(1, 0, 0, 1), LodPixelError = 6,
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + look, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1.2f, (float)Width / Height, .05f, 200)
        };
        var sun = Vector3.Normalize(new(.4f, 1, .3f));
        scene.Lighting = new(Lighting.DirectionalShadow(eye, sun, 60, 1024), new(eye, 0), new(sun, 1), new(.3f), default);
        if (mode == 4)
        {
            foreach (var chunk in Ground.Chunks)
                if (Geometry.Get(chunk, ((chunk.X + chunk.Y + chunk.Z) & 1) == 0 ? default : LodProjection.Create(scene.ViewProjection, Width, Height, 60)) is { } batch) scene.Batches.Add(batch);
        }
        else Triangles = Geometry.AppendVisible(scene, Width, Height);
        return scene;
    }

    // FNV-1a over all drawn and all solid triangles and the physics, to compare the runtimes bit for bit.
    private static string Digest()
    {
        ulong hash = World.Digest();
        void Add(ReadOnlySpan<uint> words)
        {
            foreach (uint word in words) hash = (hash ^ word) * 1099511628211;
        }
        Add([BitConverter.SingleToUInt32Bits(Walker.Feet.X), BitConverter.SingleToUInt32Bits(Walker.Feet.Y), BitConverter.SingleToUInt32Bits(Walker.Feet.Z)]);
        foreach (var chunk in Ground.Chunks.OrderBy(c => (c.Z, c.Y, c.X)))
        {
            Add(MemoryMarshal.Cast<(Vector3, Vector3, Vector3), uint>(Ground.Triangles(chunk).AsSpan()));
            if (Geometry.Get(chunk, default) is { } batch) Add(MemoryMarshal.Cast<Vertex, uint>(batch.Mesh.Vertices.AsSpan()));
        }
        return hash.ToString("x16");
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
    [JSExport]
    public static int Count() => Triangles;
    [JSExport]
    public static string Hash() => Digest();
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Caves", "review");
        for (int i = 0; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i])), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { triangles = Triangles, digest = Digest() }));
        }
    }
#endif
}
