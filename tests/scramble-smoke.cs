// Run the Scramble course on the CPU. Check foot, hand and hip contacts on stairs, a ramp, rubble, a ladder,
// a mantle and a two-handed wheel that leaves reach, and check that no joint pops.
// Usage: dotnet run tests/scramble-smoke.cs
// CI headless: Check foot and hand contacts on stairs, rubble and a ladder
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Scramble/Game.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(() =>
{
    var session = new GameSession(new ProjectGame());
    session.ConfigureCheckpoints(maxCount: 0);
    var frames = new List<JsonObject> { session.Snapshot() };
    while (session.Step()) frames.Add(session.Snapshot());
    Check.Equal(ProjectGame.Length + 1, frames.Count);

    static JsonNode Climber(JsonObject f) => f["state"]!["climber"]!;
    static JsonNode Limb(JsonObject f, string name) => f["state"]!["limbs"]![name]!;
    static double N(JsonNode n, string key) => (double)n[key]!;
    static string Zone(JsonObject f)
    {
        var c = Climber(f);
        double z = N(c, "z");
        string mode = (string)c["mode"]!;
        return mode != "walking" ? mode : z < 1.7 ? "flat" : z < 4.6 ? "stairs" : z < 6.9 ? "ramp" : z < 10.1 ? "rubble" : z < 12 ? "approach" : "wheel";
    }

    string[] feet = ["left foot", "right foot"], hands = ["left hand", "right hand"];
    var zones = new Dictionary<string, (int Planted, double Slip, double Gap, double Sink, double Error, double Step)>();
    for (int t = 1; t < frames.Count; t++)
    {
        var (a, b) = (frames[t - 1], frames[t]);
        var z = zones.GetValueOrDefault(Zone(b));
        z.Step = Math.Max(z.Step, N(Climber(b), "largestStep"));
        foreach (var name in feet)
        {
            var (p, q) = (Limb(a, name), Limb(b, name));
            // The sole against the course itself, whatever the planter believes.
            var at = new System.Numerics.Vector3((float)N(q, "x"), (float)N(Climber(b), "y"), (float)N(q, "z"));
            if ((string)Climber(b)["mode"]! == "walking" && Course.Ground(at, .35f, .5f, out var ground))
                z.Sink = Math.Max(z.Sink, ground.Height - N(q, "y"));
            if (!(bool)q["planted"]! || !(bool)p["planted"]!) continue;
            z.Planted++;
            z.Slip = Math.Max(z.Slip, 60 * Math.Sqrt(Math.Pow(N(q, "x") - N(p, "x"), 2) + Math.Pow(N(q, "z") - N(p, "z"), 2)));
            z.Gap = Math.Max(z.Gap, Math.Abs(N(q, "gap")));
        }
        foreach (var name in feet.Concat(hands))
        {
            var limb = Limb(b, name);
            if (N(limb, "weight") == 1 && (bool)limb["reachable"]!) z.Error = Math.Max(z.Error, N(limb, "error"));
        }
        zones[Zone(b)] = z;
    }
    Console.WriteLine("zone       planted  slip m/s  planted gap m  sole below ground m  goal error m  joint step m/tick");
    foreach (var (name, z) in zones)
        Console.WriteLine($"{name,-10} {z.Planted,7} {z.Slip,9:0.0000} {z.Gap,14:0.0000} {z.Sink,20:0.0000} {z.Error,13:0.0000} {z.Step,18:0.000}");
    foreach (var name in new[] { "flat", "stairs", "ramp", "rubble", "approach", "climbing", "mantling", "wheel" })
        Check.That(zones.ContainsKey(name), name);
    foreach (var (name, z) in zones)
    {
        // Positions are rounded to a tenth of a millimetre, which is 0.017 m/s of apparent slip.
        Check.That(z.Slip <= .02, $"{name}: {z.Slip} m/s slip");
        Check.That(z.Gap <= .07, $"{name}: planted {z.Gap} m off the ground");
        Check.That(z.Sink <= .07, $"{name}: sole {z.Sink} m below the ground");
        Check.That(z.Error <= .002, $"{name}: {z.Error} m from a reachable goal");
        Check.That(z.Step <= .13, $"{name}: a joint moved {z.Step} m in one tick");
    }

    // On the ladder, both hands hold on, and in every rest a hand is on a rung.
    int rests = 0;
    for (int t = 0; t < frames.Count; t++)
        if (Zone(frames[t]) == "climbing")
            foreach (var name in hands)
            {
                var hand = Limb(frames[t], name);
                if (N(hand, "weight") < 1 || Math.Abs(N(hand, "z") - Course.Ladder.FirstRung.Z) > 1e-3) continue;
                double rung = (N(hand, "y") - Course.Ladder.FirstRung.Y) / Course.Ladder.Spacing;
                Check.That(Math.Abs(rung - Math.Round(rung)) < .002, $"tick {t}: {name} rests at rung {rung}");
                rests++;
            }
    Check.That(rests > 150, rests);

    // The wheel leaves reach and returns. The hands stretch after it, report the miss and take hold again.
    var wheel = frames.Where(f => Zone(f) == "wheel" && hands.All(h => N(Limb(f, h), "weight") == 1)).ToList();
    var missed = wheel.Where(f => !(bool)Limb(f, "left hand")["reachable"]!).ToList();
    Check.That(missed.Count > 60 && missed.Max(f => N(Limb(f, "left hand"), "error")) > .2, missed.Count);
    Check.That((bool)Limb(frames[^1], "left hand")["reachable"]! && N(Limb(frames[^1], "left hand"), "error") < .001, "the hands did not return");
    foreach (var f in missed) foreach (var name in feet) Check.That(N(Limb(f, name), "error") < .02, $"{name} left the ground: {Limb(f, name)}");
    Console.WriteLine($"{rests} hand rests on rungs. {missed.Count} ticks out of reach, largest miss {missed.Max(f => N(Limb(f, "left hand"), "error")):0.000} m.");
    return Task.CompletedTask;
});
