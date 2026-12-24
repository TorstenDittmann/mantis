// Show the HDR output in a real window and print what the screen and the host report, on any desktop.
// The upper row is white, gray and colors of the interface, which must look the same in both modes and white like the
// desktop's own. The lower row is light of .05 to 64 times white: with HDR the right end keeps getting brighter.
// Usage: dotnet run tests/hdr-output-window.cs -- [--seconds 12] [--brightness 1] [--peak 4] [--hold]
// It turns HDR off and on every 3 seconds unless --hold keeps it on.
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Mantis.Graphics;
using Mantis.Native;
using Mantis.Rendering;

const int Width = 960, Height = 540;
float Option(string name, float standard) =>
    Array.IndexOf(args, name) is >= 0 and var i ? float.Parse(args[i + 1], CultureInfo.InvariantCulture) : standard;
float seconds = Option("--seconds", 12), brightness = Option("--brightness", 1), peak = Option("--peak", 0);
bool hold = args.Contains("--hold");
float[] chips = [.05f, .18f, .4f, .8f, 1.6f, 4, 12, 64];
Mesh[] lights = [.. chips.Select((c, i) => Quad(120 * i, 270, 120, 270, c))];

using var host = new NativeHost(Width, Height, false, "Mantis HDR check");
var wanted = new HdrOutput(brightness, peak > 0 ? peak : null);
Console.WriteLine($"{host.Driver} on {host.Window!.Driver}, {host.Window.Monitor?.Name}");
var clock = Stopwatch.StartNew();
int printed = -1, frames = 0;
while (clock.Elapsed.TotalSeconds < seconds)
{
    foreach (var _ in host.Poll()) { }
    int second = (int)clock.Elapsed.TotalSeconds;
    host.HdrOutput = hold || second / 3 % 2 == 1 ? wanted : null;
    host.Draw(Build());
    frames++;
    if (second == printed) continue;
    printed = second;
    var screen = host.HdrScreen;
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        second, asked = host.HdrOutput != null, status = host.HdrOutputStatus, reason = host.HdrOutputReason,
        headroom = host.HdrHeadroom, screen = new { screen.Active, screen.White, screen.Headroom }, host.Width, host.Height, frames
    }));
}
return 0;

Mesh Quad(float x, float y, float w, float h, float light) =>
    new([.. ((Vector2[])[new(x, y), new(x, y + h), new(x + w, y + h), new(x + w, y)]).Select(c =>
        new Vertex(new(c.X * 2 / Width - 1, 1 - c.Y * 2 / Height, .4f), Vector3.UnitZ, Vector4.One, default))], [0, 1, 2, 0, 2, 3])
    { Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(light)) };

Scene Build()
{
    var scene = new Scene
    {
        ViewProjection = Matrix4x4.Identity, HdrExposure = 0,
        Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, 0), new(0, 0, -1, 1), default, default)
    };
    foreach (var mesh in lights) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
    var hud = new Hud(Width, Height);
    hud.Begin((float)Width / Height);
    Vector4[] colors = [new(1, 1, 1, 1), new(.75f, .75f, .75f, 1), new(.5f, .5f, .5f, 1), new(.25f, .25f, .25f, 1),
        new(1, 0, 0, 1), new(0, 1, 0, 1), new(0, 0, 1, 1), new(1, .6f, .2f, 1)];
    for (int i = 0; i < colors.Length; i++) hud.Fill(new(120 * i, 0, 120, 250), colors[i]);
    hud.AppendTo(scene);
    return scene;
}
