// Run against either Mantis.Core build. Include tile rebuilding in the edit timing.
// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/navigation-edits.cs
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using Mantis.Core;

const int agents = 20, frames = 40;
var samples = new double[7];
int plans = 0;
for (int round = -1; round < samples.Length; round++)
{
    var mesh = new NavMesh(new(new(.2f, .8f, .2f)), [PhysicsBox.FromBounds(new(-60, -1, -6), new(60, 0, 6))], tileSize: 2);
    var crowd = new NavCrowd(mesh) { PlansPerTick = agents };
    var starts = new Vector3[agents];
    var goals = new Vector3[agents];
    for (int i = 0; i < agents; i++)
    {
        float z = (i - 9.5f) * .5f;
        crowd.Add(starts[i] = new(-4, 0, z), 0);
        crowd.SetGoal(i, goals[i] = new(4, 0, z));
    }
    crowd.Step();
    static PhysicsBox Crates(int x) => PhysicsBox.FromBounds(new(x - 6, 0, -4), new(x + 6, 2, 4));
    int left = 0, right = 0;
    long elapsed = 0;
    plans = 0;
    for (int frame = 0; frame < frames; frame++)
    {
        var before = Enumerable.Range(0, agents).Select(i => crowd[i].Path).ToArray();
        long start = Stopwatch.GetTimestamp();
        if (frame % 2 == 0)
        {
            left = mesh.AddObstacle(Crates(-40));
            right = mesh.AddObstacle(Crates(40));
        }
        else
        {
            mesh.RemoveObstacle(left);
            mesh.RemoveObstacle(right);
        }
        crowd.Step();
        elapsed += Stopwatch.GetTimestamp() - start;
        for (int i = 0; i < agents; i++)
        {
            var route = crowd[i].Path ?? throw new Exception("Lost route");
            if (!ReferenceEquals(route, before[i])) plans++;
            var fresh = mesh.FindPath(starts[i], goals[i]) ?? throw new Exception("Lost reference route");
            if (Math.Abs(route.Length - fresh.Length) > .0001f) throw new Exception("Path length changed");
        }
    }
    if (round >= 0) samples[round] = elapsed * 1e6 / Stopwatch.Frequency / frames;
}
Array.Sort(samples);
Console.WriteLine($"Two distant edits and {agents} paths, {plans} replans in {frames} ticks, {samples[3]:F2} us/tick median");
