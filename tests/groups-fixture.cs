using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A street of breakable walls in the afternoon sun. Each wall is one group: its own mesh, bricks that all walls
// share, shadow casters in a scene of their own and a simplified level in a hierarchy.
public static partial class Program
{
    private const int Walls = 20;
    private static readonly PbrMaterial Stone = new(Vector4.One, 0, .8f);
    private static readonly Mesh Brick = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Stone };

    private sealed class Street
    {
        public readonly ResidentScene Color = new(), Shadow = new() { RefineVertexBounds = true };
        public readonly LodHierarchy Levels = new();
        public readonly ResidentGroups Groups = new();
        public readonly Scene Scene = new();
        private readonly int _cells, _bricks;

        public Street(int cells, int bricks, int town = 0)
        {
            (_cells, _bricks) = (cells, bricks);
            Color.Add(new Batch(Brick, [new(Matrix4x4.CreateScale(60, .2f, 40) * Matrix4x4.CreateTranslation(0, -.1f, 0),
                new(.5f, .5f, .45f, 1))]) { Passes = RenderPass.Color });
            // Bricks elsewhere in the town share the pages.
            if (town != 0)
                Color.Add(new Batch(Brick, [.. Enumerable.Range(0, town).Select(i => new Instance(Matrix4x4.CreateScale(.1f)
                    * Matrix4x4.CreateTranslation(i % 200 * .3f - 30, .05f, -19 - i / 200 * .3f), Vector4.One))]) { Passes = RenderPass.Color });
            for (int i = 0; i < Walls; i++) Groups.Add(Part(i, 0));
        }

        // Version zero is whole. Others miss a round hole at a height that depends on the version.
        public ResidentPart Part(int wall, int version)
        {
            var hole = new Vector2(0, 1 + version * .37f % 1);
            bool Open(float x, float y) => version != 0 && Vector2.Distance(new(x, y), hole) < .7f;
            var at = Matrix4x4.CreateTranslation((wall % 10 - 4.5f) * 2.6f, 0, wall / 10 * -4f);
            var vertices = new List<Vertex>();
            var indices = new List<uint>();
            float size = 2.4f / _cells;
            for (int row = 0; row < _cells; row++)
            for (int column = 0; column < _cells; column++)
            {
                float x = -1.2f + column * size, y = row * size;
                if (Open(x + size / 2, y + size / 2)) continue;
                foreach (var v in Geometry.Cube.Vertices)
                    vertices.Add(v with { Position = Vector3.Transform(new Vector3(x + size / 2, y + size / 2, 0)
                        + v.Position * new Vector3(size, size, .3f), at) });
                foreach (uint index in Geometry.Cube.Indices)
                    indices.Add((uint)(vertices.Count - Geometry.Cube.Vertices.Length) + index);
            }
            var mesh = new Mesh([.. vertices], [.. indices]) { Material = Stone };
            Instance[] place = [new(Matrix4x4.Identity, new(.75f, .6f, .45f, 1))];
            var part = new ResidentPart { Tag = version };
            var dressing = Enumerable.Range(0, _bricks).Select(i => (X: -1.1f + i % 12 * .2f, Y: .1f + i / 12 * 2.3f / (1 + _bricks / 12)))
                .Where(p => !Open(p.X, p.Y)).Select(p => new Instance(Matrix4x4.CreateScale(.12f, .05f, .1f)
                    * Matrix4x4.CreateTranslation(p.X, p.Y, .18f) * at, new(.55f, .2f, .14f, 1))).ToArray();
            part.In(Color).Add(new Batch(Brick, dressing) { Passes = RenderPass.Color }, until: 60);
            part.In(Shadow).Add(new Batch(mesh, place) { Passes = RenderPass.Shadow });
            var tree = part.In(Levels);
            tree.GroupByError([tree.Add(new Batch(mesh, place) { Passes = RenderPass.Color })], .1f, children =>
                LodProxy.SnapToGrid(children[0].Mesh, .1f) is { } far ? children[0] with { Mesh = far.Mesh } : children[0]);
            return part;
        }

        public Scene Frame(bool wait)
        {
            var eye = new Vector3(3, 4.2f, 13);
            Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .6f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.5f, .1f, 80);
            Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.35f, .6f, -.6f)), 1.3f), default, default);
            Scene.SunShadows = new() { Cascades = 2, Distance = 40, Resolution = 1024, CacheStatic = true, ReuseTiles = true };
            Scene.Batches.Clear();
            Groups.Update(Scene, wait);
            Color.AppendTo(Scene);
            Shadow.AppendTo(Scene);
            Levels.AppendTo(Scene);
            return Scene;
        }
    }

    private static Street _street = null!;

    // One wall breaks in the background, then another at once, then two while the update waits. "fresh" builds the
    // same towns from nothing, with no cache, for reference.
    private static bool Step(string mode, int frame)
    {
        if (mode == "fresh")
        {
            _street = new(12, 96);
            if (frame >= 1) _street.Groups.Replace(4, _street.Part(3, 1));
            if (frame >= 2) _street.Groups.Replace(5, _street.Part(4, 2));
            if (frame >= 3) foreach (int wall in new[] { 5, 6 }) _street.Groups.Replace(wall + 1, _street.Part(wall, 3));
            return true;
        }
        if (frame == 0) _street = new(12, 96);
        if (frame == 4) _street.Groups.Replace(4, () => _street.Part(3, 1));
        if (frame == 24) _street.Groups.Replace(5, _street.Part(4, 2));
        if (frame == 27)
            foreach (int wall in new[] { 5, 6 }) _street.Groups.Replace(wall + 1, () => _street.Part(wall, 3));
        // The swap must be over by frame 23. The last steps show it, however slow the machine is.
        return frame >= 20 && frame != 24;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        bool wait = Step(mode, frame);
        Renderer.Host.GpuDrivenShadows = true;
        Renderer.Render(_street.Frame(wait));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args[0] == "measure")
        {
            Measure(args[1], int.Parse(args[2]), int.Parse(args[3]));
            return;
        }
        if (args[0] == "churn")
        {
            Churn(int.Parse(args[1]));
            return;
        }
        for (int i = 0; i < (args[0] == "fresh" ? 4 : 30);)
        {
            using var host = Host(384, 256);
            do
            {
                bool wait = Step(args[0], i);
                host.Draw(_street.Frame(wait), $"{args[0]}-{i++}.png");
                Console.WriteLine(host.ProfileJson());
            }
            while (args[0] != "fresh" && i < 30);
        }
    }

    private static NativeHost Host(int width, int height) => new(width, height, true, "Groups", "review")
        { GpuDrivenShadows = true, ReuseDepthVertices = true, ProfileFrames = true };

    // Replace walls for a long time. The last town is whole again, so its buffers must match the first.
    private static void Churn(int replacements)
    {
        using var host = Host(96, 64);
        _street = new(6, 24);
        for (int i = 0; i < 4; i++) host.Draw(_street.Frame(true));
        var before = (host.GeometryBuffers, host.GeometryBytes, host.ResidentScratchBytes);
        long peak = 0;
        for (int i = 0; i < replacements; i++)
        {
            int wall = i % Walls, version = 1 + i % 5;
            _street.Groups.Replace(wall + 1, () => _street.Part(wall, version));
            if (i % 10 != 9) continue;
            host.Draw(_street.Frame(i % 50 == 49));
            peak = Math.Max(peak, host.GeometryBytes);
        }
        for (int i = 0; i < Walls; i++) _street.Groups.Replace(i + 1, _street.Part(i, 0));
        for (int i = 0; i < 4; i++) host.Draw(_street.Frame(true));
        var after = (host.GeometryBuffers, host.GeometryBytes, host.ResidentScratchBytes);
        Console.WriteLine($$"""{"same":{{(before == after ? "true" : "false")}},"bytes":{{before.GeometryBytes}},"peak":{{peak}},"pending":{{_street.Groups.Pending}}}""");
    }

    // Break walls in one tick and time the thread that draws: requesting, Update, appending and the upload.
    private static void Measure(string mode, int broken, int town)
    {
        using var host = Host(320, 192);
        // About 31,000 vertices and 1,660 dressing pieces for each wall, as in the report that asked for this.
        _street = new(36, 1660, town);
        for (int i = 0; i < 12; i++) host.Draw(_street.Frame(true));
        double worst = 0, quiet = 0, total = 0;
        int frames = 0, rounds = 8;
        for (int round = 0; round < rounds; round++)
        {
            for (int i = 0; i < 10; i++) quiet += Frame() / (10 * rounds);
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < broken; i++)
            {
                int wall = i, version = round + 1;
                if (mode == "now") _street.Groups.Replace(wall + 1, _street.Part(wall, version));
                else _street.Groups.Replace(wall + 1, () => _street.Part(wall, version));
            }
            double first = Stopwatch.GetElapsedTime(start).TotalMilliseconds, peak = 0;
            do
            {
                peak = Math.Max(peak, first + Frame());
                first = 0;
                if (round > 1) frames++;
                Thread.Sleep(mode == "now" ? 0 : 10);
            }
            while (_street.Groups.Pending != 0);
            // The first rounds compile code.
            if (round <= 1) continue;
            worst = Math.Max(worst, peak);
            total += peak / (rounds - 2);
        }
        Console.WriteLine($"{mode,-10} {broken,2} walls, {town} other bricks: quiet frame {quiet:0.00} ms, " +
            $"worst frame of a break {total:0.00} ms mean, {worst:0.00} ms max, shown after {frames / (rounds - 2.0):0.0} frames");

        double Frame()
        {
            long start = Stopwatch.GetTimestamp();
            var scene = _street.Frame(wait: false);
            double cpu = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            host.Draw(scene);
            return cpu + host.LastTimings.SubmissionMs;
        }
    }
#endif
}
