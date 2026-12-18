using System.Runtime.InteropServices;
unsafe class Render
{
    [DllImport("frame")] static extern void setup(int w, int h, int show);
    [DllImport("frame")] static extern int pollInput(Vector3* camera, double fps, int tick, double shownRate);
    [DllImport("frame")] static extern void loadSpray(byte* data, int x, int y, int z, float* heights, int size);
    [DllImport("frame")] static extern void drain();
    [DllImport("frame")] static extern int visibleWindow();
    [DllImport("frame")] static extern uint presented();
    [DllImport("frame")] static extern double gpuTime();
    [DllImport("frame")] static extern void begin(Matrix4x4* camera, Lighting* light, Matrix4x4* inv, Vector4* soles);
    [DllImport("frame")] static extern void draw(int id, int kind, int count, int size, int copies, Vertex* vertices, uint* indices, Instance* instances);
    [DllImport("frame")] static extern void finish(byte* pixels);
    static void Verify()
    {
        // Exercise the game clock and both dynamic meshes without a Metal device.
        var film = new Film();
        film.CheckWater();
        float minGap = 1;
        string run(bool interpolate)
        {
            film.Reset();
            using var sum = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
            for (int i = 0; i <= Film.End; i++)
            {
                minGap = Min(minGap, film.CheckGap());
                if (film.Tick != i || film.IsComplete) throw new Exception("Timeline");
                if (i % 60 == 0)
                {
                    var frame = film.Draw(true, 1920f / 806, 0);
                    var vp = frame.ViewProjection;
                    sum.AppendData(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref vp, 1)));
                    foreach (var b in frame.Batches)
                    {
                        int kind = film.kinds[b.Mesh];
                        if (kind < 9 || kind > 14) continue;
                        sum.AppendData(MemoryMarshal.AsBytes(b.Instances.AsSpan()));
                        if (kind < 13) continue;
                        foreach (var v in b.Mesh.Vertices)
                            if (!float.IsFinite(v.Position.LengthSquared() + v.Normal.LengthSquared())) throw new Exception("Invalid simulated vertex");
                        sum.AppendData(MemoryMarshal.AsBytes(b.Mesh.Vertices.AsSpan()));
                    }
                }
                if (interpolate && i > 0 && i < Film.End && i % 30 == 0)
                {
                    var a = film.Sample(.25f, 1920f / 806).ViewProjection;
                    var b = film.Sample(.75f, 1920f / 806).ViewProjection;
                    if (i > 640 && i < 1000 && a == b) throw new Exception("Frozen camera between steps");
                }
                if (i < Film.End) film.Step();
            }
            Vector3[] Pose(int material) => film.Draw(true, 1920f / 806, 0).Batches
                .Where(b => film.kinds[b.Mesh] == material)
                .SelectMany(b => b.Mesh.Vertices.Select(v => v.Position)).ToArray();
            var sunset = film.Draw(true, 1920f / 806, 0).ViewProjection;
            var cloak = Pose(13);
            var hair = Pose(14);
            for (int i = 0; i < 300; i++)
            {
                if (!film.Step() || film.fade != 1 || film.dawn != 1) throw new Exception("Sunrise stopped");
                minGap = Min(minGap, film.CheckGap());
            }
            if (film.time < 40 || film.Draw(true, 1920f / 806, 0).ViewProjection != sunset) throw new Exception("Final camera moved");
            if (cloak.SequenceEqual(Pose(13)) || hair.SequenceEqual(Pose(14))) throw new Exception("Frozen cloth or hair");
            return Convert.ToHexString(sum.GetHashAndReset());
        }
        string a = run(true), b = run(false);
        if (a != b) throw new Exception("Replay diverged");
        Console.WriteLine($"Minimum conservative cape clearance {minGap * 1000:F2}mm");
        Console.WriteLine($"Verified two {Film.End}-tick runs. Sampled camera, armour, hair and cloth SHA256 {a}");
    }
    static void Main(string[] args)
    {
        if (args.Contains("water")) { new Film().CheckWater(); return; }
        if (args.Contains("motion")) { new Film().MotionReport(); return; }
        if (args.Contains("contacts")) { Environment.ExitCode = new Film().CheckPlates(args.Contains("fast") ? 15 : 1); return; }
        if (args.Length == 1 && args[0] == "verify") { Verify(); return; }
        System.IO.Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        if (!File.Exists("film.metal")) Directory.SetCurrentDirectory("../../..");
        bool capture = args.Contains("still") || args.Contains("preview"), bench = args.Contains("bench"), live = !capture && !bench;
        bool uhd = capture && args.Length > 1 && args[1] == "--uhd";
        int w = uhd ? 3840 : args.Contains("lite") ? 1280 : args.Contains("ultra") ? 2560 : 1920, h = (int)Math.Round(w * .42 / 2) * 2;
        var film = new Film(); film.Reset(); var ids = new Dictionary<Mesh, int>();
        setup(w, h, live ? 1 : 0);
        fixed (byte* data = film.BakeSpray()) fixed (float* heights = film.Basin()) loadSpray(data, Film.VX, Film.VY, Film.VZ, heights, Film.MapWidth);
        void Frame(byte* pixels, float alpha = 1)
        {
            var scene = film.Sample(alpha, (float)w / h);
            var camera = scene.ViewProjection; var light = scene.Lighting ?? throw new InvalidOperationException("Missing scene lighting");
            Matrix4x4.Invert(camera, out var inv);
            Vector4* soles = stackalloc Vector4[] { film.leftSole, film.rightSole };
            begin(&camera, &light, &inv, soles);
            foreach (var b in scene.Batches)
            {
                var m = b.Mesh; if (!ids.ContainsKey(m)) ids[m] = ids.Count;
                fixed (Vertex* v = m.Vertices) fixed (uint* i = m.Indices) fixed (Instance* inst = b.Instances)
                    draw(ids[m], film.kinds[m], m.Indices.Length, m.Vertices.Length, b.Instances.Length, v, i, inst);
            }
            finish(pixels);
        }
        if (capture)
        {
            var data = new byte[w * h * 4]; using var output = Console.OpenStandardOutput();
            foreach (var sample in args.Skip(uhd ? 2 : 1))
            {
                var fields = sample.Split(',');
                int t = int.Parse(fields[0]);
                film.boots = fields.Length == 5;
                film.waterfall = fields.Length == 6;
                if (t < film.Tick || args[0] == "preview") film.Jump(t);
                while (film.Tick < t && film.Step()) { }
                film.orbit = fields.Length > 1 ? V3(fields) : Vector3.Zero;
                static Vector3 V3(string[] f) => new Vector3(int.Parse(f[1]), int.Parse(f[2]), int.Parse(f[3])) * .01f;
                fixed (byte* p = data) Frame(p);
                output.Write(data);
            }
            return;
        }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (bench)
        {
            foreach (int start in new[] { 30, 410, 635, 760, 1250, 1390, 1520, 1830, 2220 })
            {
                film.boots = start == 635;
                while (film.Tick < start) film.Step();
                for (int i = 0; i < 10; i++) Frame(null);
                drain(); clock.Restart();
                for (int i = 0; i < 120; i++) { film.Step(); Frame(null, .5f); }
                drain(); Console.WriteLine($"{w}x{h} tick {start}: {clock.Elapsed.TotalMilliseconds / 120:F2}ms {120 / clock.Elapsed.TotalSeconds:F1}fps");
            }
            return;
        }
        for (int i = 0; i < 5; i++) Frame(null);
        drain();
        double rendered = 0;
        uint prior = presented();
        clock.Restart();
        double last = 0, acc = 0, fps = 0, report = 0; int frames = 0; bool paused = false;
        var timings = new List<double>();
        bool sleeping = false;
        while (true)
        {
            Vector3 previousOrbit = film.orbit, orbit = previousOrbit;
            int key = pollInput(&orbit, rendered, film.Tick, fps);
            if (key < 0) break;
            if (visibleWindow() == 0)
            {
                if (!sleeping && args.Contains("profile")) Console.WriteLine($"tick={film.Tick} window occluded, suspending render");
                sleeping = true; Thread.Sleep(80); continue;
            }
            if (sleeping)
            {
                if (args.Contains("profile")) Console.WriteLine($"tick={film.Tick} window visible, resuming");
                sleeping = false; last = report = clock.Elapsed.TotalSeconds; frames = 0; timings.Clear(); prior = presented();
            }
            film.orbit = orbit;
            if (key == ' ') paused = !paused;
            if (key == 'r' || key >= '1' && key <= '6')
            {
                film.boots = key == '5';
                film.waterfall = key == '6';
                int seek = key switch { '5' => 651, '2' => 806, '3' => 1380, '6' => 1521, '4' => 1860, _ => 0 };
                film.Jump(seek); acc = 0; last = clock.Elapsed.TotalSeconds;
            }
            double now = clock.Elapsed.TotalSeconds;
            double step = paused ? 0 : Math.Min(.2, now - last) * 60;
            if (paused && key == 0 && orbit == previousOrbit)
            {
                Thread.Sleep(8); last = clock.Elapsed.TotalSeconds;
                continue;
            }
            acc += step;
            if (frames > 1) timings.Add((now - last) * 1000);
            last = now;
            while (acc >= 1)
            {
                if (film.Tick >= Film.End && args.Contains("once")) { drain(); return; }
                film.Step();
                acc--;
            }
            Frame(null, (float)acc); frames++;
            if (now - report >= 1)
            {
                rendered = frames / (now - report);
                uint count = presented();
                fps = (count - prior) / (now - report);
                prior = count;
                timings.Sort();
                if (args.Contains("profile") && timings.Count > 0) Console.WriteLine($"tick={film.Tick} fps={fps:F1} submitted={frames / (now - report):F1} p95={timings[(int)(timings.Count * .95)]:F1}ms");
                frames = 0; report = now; timings.Clear();
            }
        }
        drain();
    }
}
