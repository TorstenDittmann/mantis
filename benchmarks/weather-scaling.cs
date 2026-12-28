// dotnet run -c Release benchmarks/weather-scaling.cs -- [check]
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool check = args.Contains("check");
Console.WriteLine(check ? "case,size,sha256" : "case,size,median_ms,p90_ms,allocated_bytes,checksum");
foreach (int count in new[] { 1, 16, 256 })
{
    var keys = Enumerable.Range(0, count).Select(i => new WeatherKey(17 + i * (6000 / count))
    {
        Wind = new((i * 7 % 31 - 14) * .711f, (i * 11 % 15 - 8) * .361f),
        Storm = 1 - i % 5 * .09f, Gusts = i % 4 * .21f + .25f, Temperature = i % 9 - 3.1f,
        Rain = (i % 6 + 1) * .14f, Snow = .93f - .13f * (i % 7), Sun = (i % 8) / 8f
    }).ToArray();
    WeatherTimeline Make() => new(-723, keys) { GustSize = 8.5f };
    var weather = Make();
    var contacts = new SnowTracks(weather, 256);
    for (int i = 0; i < 40; i++) contacts.Press(new(105 + 101 * i, new(-.08f,0,0), new(.08f,0,0), .17f, .75f));
    if (check)
    {
        foreach (string order in new[] { "play", "seek", "edges" })
        {
            var t = Make();
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            void Pair(Vector2 v) { w.Write(v.X); w.Write(v.Y); }
            void Triple(Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
            int[] ticks = order switch
            {
                "play" => Enumerable.Range(0, 1201).ToArray(),
                "seek" => Enumerable.Range(0, 512).Select(j => (j * 3079) % 7265).ToArray(),
                _ => [0, 16, 17, 18, 600, 599, 1200, 600, 0, 5999, 6000, 6001,
                    .. keys.SelectMany(k => new[]{k.Tick-1,k.Tick,k.Tick+1})]
            };
            foreach (int tick in ticks)
            {
                var c = t.Conditions(tick, new(-.125f * tick, 7, 29));
                w.Write(c.Temperature); w.Write(c.Sun); w.Write(c.Storm); Pair(c.Wind);
                var r = t.Render(tick);
                Pair(r.Wind); Pair(r.SteadyWind!.Value); w.Write(r.Rain); w.Write(r.Snow); w.Write(r.Lightning);
                w.Write(r.Wetness); w.Write(r.ShelteredWetness); w.Write(r.SnowCover); w.Write(r.ShelteredSnow); w.Write(r.Puddles);
                var wind = t.Wind(tick + .125);
                Pair(wind.Travel); Pair(wind.Velocity); Triple(wind.At(new(-51,20,8)));
                var layer = t.Clouds(tick + .625, new CloudLayer());
                Pair(layer.Wind); Pair(layer.Travel!.Value);
                if (tick % 19 == 0) w.Write(contacts.Depth(Vector3.Zero, tick));
            }
            var events = new List<WeatherEvent>();
            t.Events(-1, 65536, events);
            foreach (var e in events)
            {
                w.Write(e.Tick); w.Write((int)e.Kind); w.Write(e.Strike); w.Write(e.Distance); w.Write(e.Strength); Triple(e.Direction);
            }
            Console.WriteLine($"{order},{count},{Convert.ToHexString(SHA256.HashData(stream.ToArray()))}");
        }
        continue;
    }
    _ = weather.Surfaces(8000);
    _ = contacts.Depth(default, 8000);
    List<WeatherEvent> eventsAt = [];
    Time("construct", 128, i => Make().Keys.Length);
    Time("conditions", 1024, i => weather.Conditions(4500 + i).Wind.X);
    Time("events", 128, i => { eventsAt.Clear(); weather.Events(i + 4800, i + 4801, eventsAt); return eventsAt.Count; });
    Time("play", 180, i => weather.Render(4770 + i).Wetness);
    Time("repeat", 64, i => weather.Surfaces(5399).Wetness);
    Time("seek", 64, i => weather.Surfaces((3079 * i) % 7999).Snow);
    Time("tracks", 16, i => contacts.Depth(Vector3.Zero, 5000 + i));

    void Time(string name, int repeat, Func<int,float> run)
    {
        double[] ms = new double[11];
        long[] bytes = new long[ms.Length];
        double sum = 0;
        for (int batch = -3; batch < ms.Length; batch++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < repeat; i++) sum += run(i);
            double duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (batch < 0) continue;
            ms[batch] = duration / repeat;
            bytes[batch] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / repeat;
        }
        Array.Sort(ms);
        Array.Sort(bytes);
        Console.WriteLine($"{name},{count},{ms[5]:F7},{ms[9]:F7},{bytes[5]},{sum:R}");
    }
}
