// dotnet run -c Release benchmarks/skin-scaling.cs -- [check | gpu [output-folder]]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Native;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool gpu = args.FirstOrDefault() == "gpu", check = args.FirstOrDefault() == "check";
using var host = gpu ? new NativeHost(384, 256, true, "Skinning", "review") { ProfileFrames = true } : null;
if (gpu) Console.WriteLine(host!.Driver);
Console.WriteLine(gpu ? "case,vertices,stage,gpu_ms,draw_ms,p95_ms" : check ?
    "case,size,sha256" : "case,size,median_ms,p90_ms,allocated_bytes,checksum");
foreach (int side in gpu ? new[] { 32, 128, 512 } : new[] { 32, 128, 256 })
foreach (string mode in new[] { "rigid", "single", "four", "morph" })
{
    int count = side * side;
    var vertices = new Vertex[count];
    var indices = new uint[(side-1) * (side-1) * 6];
    var weights = new SkinWeights[count];
    var offset = new Vector3[count];
    int joints = mode == "rigid" ? 1 : 64;
    for (int i = 0, next = 0; i < count; i++)
    {
        int x = i % side, y = i / side;
        var uv = new Vector2(x,y) / (side-1);
        var n = i % 17 == 0 ? Vector3.Zero : Vector3.Normalize(new Vector3(uv.X,uv.Y,1));
        vertices[i] = new(new Vector3((uv - new Vector2(.5f)) * 1.45f, .45f), n, new(.15f+uv.X*.7f,uv.Y,.83f,1), uv);
        int j = y * joints / side;
        weights[i] = mode switch
        {
            "rigid" or "single" => new(j,0,0,0,Vector4.UnitX),
            _ => new(j,(j+1)%joints,(j+2)%joints,(j+3)%joints,
                i%11 == 0 ? new(0,.3f,.7f,0) : new(.41f,.29f,.19f,.11f))
        };
        if (i%4 == 0) offset[i] = new(.01f, .025f, .05f * uv.X);
        if (x+1 == side || y+1 == side) continue;
        uint a = (uint)i, b = (uint)(i+side);
        indices[next++] = a; indices[next++] = a+1; indices[next++] = b;
        indices[next++] = b; indices[next++] = a+1; indices[next++] = b+1;
    }
    var bones = Enumerable.Range(0,joints).Select(i => new Bone($"joint{i}",-1,default,Quaternion.Identity,Vector3.One)).ToArray();
    var part = new SkinPart(mode,new Mesh(vertices,indices),Enumerable.Range(0,joints).ToArray(),
        Enumerable.Repeat(Matrix4x4.Identity,joints).ToArray(),weights,mode == "morph" ?
        [new MorphTarget("up", offset, new Vector3[count]), new MorphTarget("turn", new Vector3[count], offset)] : []);
    var model = new SkinnedModel([part],bones,[]);
    var pose = model.CreatePose(gpu ? SkinningMode.Gpu : SkinningMode.Cpu);
    var prepared = model.CreatePose(SkinningMode.Gpu);
    float[] amounts = new float[model.Morphs.Count];
    void Update(SkinPose target, int frame)
    {
        bones[0] = bones[0] with { Translation = new((frame % 27 - 13) * .006f, .017f, 0) };
        if (amounts.Length > 0) { amounts[0] = (frame%11 - 3) * .125f; amounts[1] = .5f; }
        target.SetLocal(bones,amounts);
    }
    if (check)
    {
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int k = 0; k < 8; k++)
        {
            for (int j = 0; j < bones.Length; j++)
                bones[j] = bones[j] with
                {
                    Rotation = Quaternion.CreateFromYawPitchRoll(.13f*k,.005f*j,.01f*j),
                    Scale = k == 5 ? new(0,1,0) : new((k%2 == 0 ? -1 : 1)*.65f,1.1f,.81f)
                };
            Update(pose,k);
            Update(prepared,k);
            var v = pose.Mesh.Vertices.AsSpan();
            if (!v.SequenceEqual(prepared.Mesh.Skin!.Deformed())) throw new Exception("Deformation mismatch");
            digest.AppendData(MemoryMarshal.AsBytes(v));
            ReadOnlySpan<Vector3> bounds = [pose.Min,pose.Max,prepared.Min,prepared.Max];
            digest.AppendData(MemoryMarshal.AsBytes(bounds));
        }
        Console.WriteLine($"{mode},{count},{Convert.ToHexString(digest.GetHashAndReset())}");
        continue;
    }
    if (host == null)
    {
        Time(mode, pose, Math.Max(2,65536/count));
        Time(mode+"-palette", prepared, 128);
        continue;
    }
    var scene = new Scene { ViewProjection = Matrix4x4.Identity, ClearColor = new(0,0,0,1) };
    pose.AddTo(scene,Matrix4x4.Identity,Vector4.One,RenderPass.Color);
    Update(pose,0);
    host.Draw(scene);
    if (host.SkinnedVertices != count) throw new Exception("Missing initial dispatch");
    if (args.Length > 1)
    {
        Directory.CreateDirectory(args[1]);
        for (int f = 1; f <= 4; f++)
        {
            Update(pose,f);
            host.Draw(scene, Path.Combine(args[1], $"{mode}-{count}-{f}.png"));
        }
        continue;
    }
    var watch = Stopwatch.StartNew();
    for (int f = 1; host.GpuTimingStatus == "calibrating" && watch.Elapsed.TotalSeconds < 8; f++)
    {
        Update(pose,f);
        host.Draw(scene);
    }
    if (host.GpuTimingStatus != "timestamps") throw new Exception(host.GpuTimingStatus);
    double[] stage = new double[101], draw = new double[101];
    for (int f = -35; f < draw.Length; f++)
    {
        Update(pose,f+36);
        long start = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (f < 0) continue;
        draw[f] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (host.SkinnedVertices != count || host.SkinnedParts != 1) throw new Exception("Missing dispatch");
        stage[f] = host.GpuStageMs(FrameStage.Compute) ?? throw new Exception("Missing timestamp");
    }
    Array.Sort(stage);
    Array.Sort(draw);
    Console.WriteLine($"{mode},{count},Compute,{stage[50]:F6},{draw[50]:F6},{draw[95]:F6}");

    void Time(string name, SkinPose target, int repeat)
    {
        double[] ms = new double[11];
        long[] bytes = new long[ms.Length];
        double sum = 0;
        for (int b = -3; b < ms.Length; b++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
            for (int i = 0; i < repeat; i++)
            {
                Update(target,i);
                sum += target.Min.X + target.Max.Z;
            }
            if (b < 0) continue;
            ms[b] = Stopwatch.GetElapsedTime(start).TotalMilliseconds / repeat;
            bytes[b] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / repeat;
        }
        Array.Sort(ms);
        Array.Sort(bytes);
        Console.WriteLine($"{name},{count},{ms[5]:F7},{ms[9]:F7},{bytes[5]},{sum:R}");
    }
}
