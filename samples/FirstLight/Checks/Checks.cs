// CPU checks of the First Light simulation. They need no graphics device.
using System.Runtime.InteropServices;
class Checks
{
    static void Verify()
    {
        // Exercise the game clock and both dynamic meshes without a graphics device.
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
                        int kind = film.kinds.GetValueOrDefault(b.Mesh);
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
                .Where(b => film.kinds.GetValueOrDefault(b.Mesh) == material)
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
    // Triangles each kind submits per frame, to keep the scene inside a GPU budget.
    static void Budget()
    {
        var film = new Film();
        film.Output = new(1920, 1080);
        film.Reset();
        film.Draw(true, 16f / 9, 0);
        var plantMeshes = film.PlantMeshes();
        foreach (int tick in new[] { 300, 600, 1000, 1500, 1800, 2100 })
        {
            while (film.Tick < tick) film.Step();
            var frame = film.Draw(true, 16f / 9, 0);
            long color = 0, shadow = 0, uploads = 0;
            var rows = new SortedDictionary<int, (int draws, long instances, long color, long shadow)>();
            foreach (var (levels, counts, kind) in film.PlantLevels(frame))
            {
                long tris = counts.Zip(levels, (n, level) => n * level.Color.Indices.Length / 3).Sum();
                var r = rows.GetValueOrDefault(kind);
                rows[kind] = (r.draws + levels.Length, r.instances + counts.Sum(), r.color + tris, r.shadow);
                color += tris;
            }
            foreach (var b in frame.Batches.Where(b => !plantMeshes.Contains(b.Mesh)))
            {
                int kind = film.kinds.GetValueOrDefault(b.Mesh);
                long count = b.Instances.Length;
                long tris = b.Mesh.Indices.Length / 3 * count;
                long c = (b.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0 ? tris : 0;
                long s = (b.Passes & RenderPass.Shadow) != 0 ? tris : 0;
                var r = rows.GetValueOrDefault(kind);
                rows[kind] = (r.draws + 1, r.instances + count, r.color + c, r.shadow + s);
                color += c; shadow += s;
                if (b.InstanceRevision != 0) uploads += count * 80;
            }
            // Depth and colour draw the visible set, each of three cascades draws the casters.
            Console.WriteLine($"tick {tick}: {frame.Batches.Count} draws, {color:N0} visible and {shadow:N0} casting triangles, about {(2 * color + 3 * shadow) / 1e6:F1}M per frame, {uploads / 1e6:F1} MB of moving instances");
            foreach (var (k, r) in rows) Console.WriteLine($"  kind {k,2}: {r.draws,4} draws {r.instances,8:N0} instances {r.color,12:N0} visible {r.shadow,12:N0} casting");
        }
    }
    static void Main(string[] args)
    {
        if (args.Contains("detail")) { var film = new Film(); film.CheckDetail(); film.CheckCuts(); return; }
        if (args.Contains("tally"))
        {
            var ticks = args.Where(a => int.TryParse(a, out _)).Select(int.Parse).ToArray();
            if (ticks.Length != 2) ticks = [1500, 1740];
            new Film().Tally(args.Contains("meshes"), ticks[0], ticks[1]);
            return;
        }
        if (args.Contains("water")) { new Film().CheckWater(); return; }
        if (args.Contains("motion")) { new Film().MotionReport(); return; }
        if (args.Contains("contacts")) { Environment.ExitCode = new Film().CheckPlates(args.Contains("fast") ? 15 : 1); return; }
        if (args.Contains("verify")) { Verify(); return; }
        if (args.Contains("budget")) { Budget(); return; }
        Console.Error.WriteLine("Usage: dotnet run --project Checks -c Release -- water|motion|contacts [fast]|verify|budget|detail|tally [meshes] [from to]");
        Environment.ExitCode = 2;
    }
}
