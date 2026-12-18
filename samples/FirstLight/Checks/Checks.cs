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
    static void Main(string[] args)
    {
        if (args.Contains("water")) { new Film().CheckWater(); return; }
        if (args.Contains("motion")) { new Film().MotionReport(); return; }
        if (args.Contains("contacts")) { Environment.ExitCode = new Film().CheckPlates(args.Contains("fast") ? 15 : 1); return; }
        if (args.Contains("verify")) { Verify(); return; }
        Console.Error.WriteLine("Usage: dotnet run --project Checks -c Release -- water|motion|contacts [fast]|verify");
        Environment.ExitCode = 2;
    }
}
