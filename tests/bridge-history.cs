// dotnet run tests/bridge-history.cs
// Real GPU regression for frame-to-frame flicker with the simulation paused.
// Run separately from the headless checks. Each crop is in 1280x720 pixels.
#:project ../samples/BridgeWakes/Game.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using Mantis.Native;
using MantisProject;

var game = new ProjectGame();
game.Reset();
const int w = 1280, h = 720;
game.Output = new(w,h);
using var host = new NativeHost(w,h,true,game.Title,"standard");
Console.WriteLine(host.Driver);
foreach (var (name,tick,x,y,width,height) in new[]
{
    ("exhaust",7,486,123,178,135), ("visor",310,451,70,236,195),
    ("sleeve",310,259,316,112,137), ("fairing",775,694,308,138,132),
    ("rider",1153,575,384,111,109)
})
{
    while (game.Tick < tick)
        if (!game.Step()) throw new Exception("Short film");
    host.ResetHistory();
    byte[]? previous = null;
    long n = 0;
    double total = 0, peak = 0;
    // Discard a full temporal cycle before measuring the next one.
    for (int j = 0; j < 32; j++)
    {
        var pixels = host.Read(game.Draw(true,16f/9,0));
        if (j >= 16)
        {
            for (int row = y; row < y + height; row++)
            for (int col = x; col < x + width; col++)
            {
                int k = 4*(row*w+col);
                double delta = Math.Abs((pixels[k]-previous![k])*.213 +
                    (pixels[k+1]-previous[k+1])*.715 + (pixels[k+2]-previous[k+2])*.072);
                total += delta;
                peak = Math.Max(peak,delta);
                n++;
            }
        }
        previous = pixels.ToArray();
    }
    Console.WriteLine($"{tick} {name}, mean luma change {total/n:F3}/255, peak {peak:F1}");
    if (peak > 12 || total/n > .1) throw new Exception($"Unstable {name} at tick {tick}");
}
