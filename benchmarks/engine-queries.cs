// Run with DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/engine-queries.cs
// Same script before and after the changes. Measure steady state with game-owned buffers.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:project ../samples/Picket/Picket.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;

// The sample's actual tick, from two held controls to a 35-action command, without opening a window.
var map = Picket.Controls.Default;
var controls = new ActionInput(map);
var sample = new ActionFrame(map.Actions.Count);
controls.Set("KeyW", 1);
controls.Set("Mouse0", 1);
controls.Sample(sample);
Measure("Picket sample + command", 8192, i =>
{
    controls.Sample(sample);
    var command = Picket.Controls.Command(sample, map);
    return command.MoveY ^ (int)command.Held;
});

foreach (int count in new[] { 8, 64 })
{
    var actions = Enumerable.Range(0, count)
        .Select(i => new ActionDefinition($"action{i}", i % 2 == 0 ? ActionKind.Axis : ActionKind.Button)).ToArray();
    var bindings = actions.SelectMany((a, i) => new ActionBinding[]
    {
        new($"Key{i}", a.Name), new($"Pad{i}", a.Name), new($"Other{i}", a.Name, Scale: -1)
    });
    var input = new ActionInput(new(actions, bindings));
    var frame = new ActionFrame(count);
    for (int i = 0; i < count; i += 2) input.Set($"Key{i}", .75f);
    Measure($"sample {count} actions", 8192, i =>
    {
        input.Sample(frame);
        return (int)(frame.Axis(i % count) * 4);
    });
    string key = $"Key{count - 1}";
    Measure($"change button of {count}", 16384, i => input.Set(key, i & 1) ? 1 : 0);
}

foreach (int count in new[] { 4, 128 })
{
    var rooms = new SoundRooms { PortalMuffling = 1 };
    for (int i = 0; i < count; i++)
    {
        int id = rooms.AddRoom(new(2 * i, 0, -1), new(2 * i + 2, 3, 1));
        if (i != 0) rooms.AddPortal(new(2 * i, 1, 0), id - 1, id);
    }
    var noise = new Noise(new(1, 1, 0), 4 * count, 0);
    Measure($"hear across {count} rooms", count == 4 ? 8192 : 128, i =>
    {
        var heard = Perception.Listen(new(2 * count - 1, 1, (i % 8) * .1f), noise, rooms);
        return BitConverter.SingleToInt32Bits(heard.Loudness) ^ heard.Portals;
    });
}

foreach (int count in new[] { 1, 16, 256 })
{
    var curve = Curve.Through([.. Enumerable.Range(0, count + 1).Select(i => new Vector3(i, 0, i % 5))]);
    Measure($"nearest of {count} pieces", count == 1 ? 4096 : count == 16 ? 1024 : 128, i =>
    {
        var result = curve.Nearest(new((i * 73 % 257) / 256f * count, 1, i % 3));
        return BitConverter.SingleToInt32Bits(result);
    });
}

static void Measure(string label, int count, Func<int, int> run)
{
    var times = new double[7];
    int check = 0;
    long bytes = 0;
    for (int round = -1; round < times.Length; round++)
    {
        long before = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
        int sum = 0;
        for (int i = 0; i < count; i++) sum = unchecked(sum * 31 + run(i));
        double ns = Stopwatch.GetElapsedTime(start).TotalNanoseconds / count;
        bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        if (round < 0) check = sum;
        else
        {
            if (sum != check) throw new InvalidOperationException($"Inconsistent result for {label}");
            times[round] = ns;
        }
    }
    Array.Sort(times);
    Console.WriteLine($"{label,-26} {times[3],10:F1} ns {bytes / (double)count,8:F1} B {check,12}");
}
