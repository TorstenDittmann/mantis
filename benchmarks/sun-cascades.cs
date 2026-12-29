// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/sun-cascades.cs
// Turn a fixed lens. Count changes in the ground area covered by a shadow texel.
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int Frames = 240, Loops = 100;
var sun = Vector3.Normalize(new Vector3(-.8f, .2f, .3f));
var settings = new SunShadows { CacheMargin = 0 };
var maps = new ShadowCascade[settings.Cascades];
var cameras = new Matrix4x4[Frames];
Console.WriteLine("near,far,eye_x,scale_changes_0,scale_changes_1,scale_changes_2,scale_changes_3,max_center_error_m,fit_ns,bytes");
foreach (var (near, far) in new[] { (.5f, 120), (.05f, 500), (.035f, 1000), (.01f, 2000) })
foreach (var eye in new[] { new Vector3(0, 4, 0), new Vector3(431, 12, -687) })
{
    var changes = new int[maps.Length];
    var previous = new ShadowCascade[maps.Length];
    float error = 0;
    for (int i = 0; i < Frames; i++)
    {
        float yaw = i * .005f;
        var pose = new CameraPose(eye, eye + new Vector3(MathF.Sin(yaw), -.1f, -MathF.Cos(yaw)), 1.2f);
        cameras[i] = pose.ViewProjection(16f / 9, near, far);
        SunCascades.Fit(cameras[i], eye, sun, settings, maps);
        var forward = Vector3.Normalize(pose.Target - eye);
        for (int j = 0; j < maps.Length; j++)
        {
            var map = maps[j];
            if (i > 0 && map.Texel != previous[j].Texel) changes[j]++;
            var expected = eye + forward * ((map.Near + map.Far) / 2);
            error = Math.Max(error, Vector3.Distance(map.Center, expected));
        }
        (maps, previous) = (previous, maps);
    }

    // Time fitting alone, excluding camera setup, diagnostics and any GPU work.
    var samples = new double[11];
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int n = 0; n < samples.Length; n++)
    {
        long start = Stopwatch.GetTimestamp();
        for (int loop = 0; loop < Loops; loop++)
            foreach (var camera in cameras)
                SunCascades.Fit(camera, eye, sun, settings, maps);
        samples[n] = Stopwatch.GetElapsedTime(start).TotalNanoseconds / (Frames * Loops);
    }
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
    Array.Sort(samples);
    Console.WriteLine($"{near},{far},{eye.X},{string.Join(',', changes)},{error:F6},{samples[samples.Length / 2]:F1},{bytes}");
}
