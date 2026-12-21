// dotnet run tests/temporal-upscale.cs
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

using var host = new NativeHost(320, 180, true, "Temporal reconstruction", "standard");
host.TemporalUpscaling = true;
var scene = new Scene
{
    ClearColor = new(0, 0, 0, 1), HdrExposure = 0, Temporal = new TemporalAntialiasing(),
    Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 4, 0), new(0, 0, -1, 1), default, default)
};
Instance[] once = [new(Matrix4x4.Identity, Vector4.One)];
Mesh Rectangle(float center, float radius, Vector4 color, PbrMaterial? material = null)
{
    Vertex Corner(float x, float y) => new(new(center + x * radius, y * .6f, .5f), Vector3.UnitZ, color, default);
    return new Mesh([Corner(-1,-1), Corner(1,-1), Corner(1,1), Corner(-1,1)], [0,1,2,0,2,3]) { Material = material };
}
var panel = Rectangle(0, .35f, Vector4.One, new PbrMaterial(new(0,0,0,1), 0, 1, Vector3.UnitX));
scene.Batches.Add(new(panel, once) { Passes = RenderPass.Color });
scene.Batches.Add(new(Rectangle(2 * 241.5f / 320 - 1, 1f / 320, new(0,1,1,1)), once) { Passes = RenderPass.Overlay });
void Require(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}
int nativeHud = 0;
foreach (float scale in new[] { 1f, .5f, .75f, .666667f })
{
    host.Resolution = new(null, scale, scale);
    var start = host.Read(scene);
    Require(host.TemporalUpscalingActive == (scale < 1) && host.TemporalFrame == 0, "scale switch");
    for (int i = 0; i < 9; i++) host.Draw(scene);
    var image = host.Read(scene);
    if (scale < 1)
    {
        // Repeat the same jitter phase with history disabled. A spatial resize
        // would return the same image regardless of feedback.
        host.ResetHistory();
        scene.Temporal = new TemporalAntialiasing(0);
        for (int i = 0; i < 10; i++) host.Draw(scene);
        Require(!host.Read(scene).SequenceEqual(image), "history had no effect");
        scene.Temporal = new TemporalAntialiasing();
    }
    int Pixel(int x) => 4 * (320 * 90 + x);
    Require(image.Length == 320 * 180 * 4 && image[Pixel(160)] > 180 && image[Pixel(50)] < 5, "world coverage");
    if (scale == 1) nativeHud = image[Pixel(241) + 1];
    Require(nativeHud > 128, "native HUD missing");
    for (int x = 240; x <= 242; x++)
        Require(image[Pixel(x) + 1] == (x == 241 ? nativeHud : 0), $"HUD at {scale}, x={x} was {image[Pixel(x) + 1]}");
    scene.CameraShot++;
    Require(host.Read(scene).SequenceEqual(start) && host.TemporalFrame == 0, "cut did not discard history");
}
scene.Batches.RemoveAt(0);
var uncovered = host.Read(scene);
Require(uncovered[4 * (320 * 90 + 160)] == 0, "disoccluded surface kept history");
host.Resize(333, 191);
Require(host.Read(scene).Length == 333 * 191 * 4 && host.TemporalFrame == 0, "odd resize");
host.TemporalUpscaling = false;
host.Draw(scene);
Require(!host.TemporalUpscalingActive, "spatial fallback");
host.TemporalUpscaling = true;
scene.Temporal = null;
host.Draw(scene);
Require(!host.TemporalUpscalingActive, "disabled TAA");
Console.WriteLine($"Temporal upscaling passed on {host.Driver}");
