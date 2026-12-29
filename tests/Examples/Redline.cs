using System.Text.Json;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Redline : Example
{
    protected override void Verify()
    {
        var (end, frames) = Replay(6322);
        var events = Timeline(frames).Split(' ');
        Check.That(events.Any(e => e.EndsWith(":shift")) && events.Any(e => e.EndsWith(":vent")), "Gearbox and turbo events");
        Check.Equal("1:ready 61:ready 121:ready 180:go 6322:finished",
            string.Join(" ", events.Where(e => !e.EndsWith(":shift") && !e.EndsWith(":vent"))));
        var finish = end["state"]!["vehicle"]!;
        Check.That((int)finish["recoveries"]! == 0 && (int)finish["impacts"]! == 0 &&
            (int)finish["timeTicks"]! == 6142, Name);
        double early = (double)State(frames, 342)["vehicle"]!["soiling"]!;
        double late = (double)finish["soiling"]!;
        Check.That(early > 0 && late > early && late <= 1, "Road spray accumulates during the stage");
        var corners = State(frames, 342)["vehicle"]!["compression"]!.AsArray().Select(v => (double)v!).ToArray();
        Check.That(corners.Length == 4 && corners.Max() - corners.Min() > .002, "Independent spring travel");
        VerifyPedals(frames);
        VerifyGarage();
        // Depart under power, coast into the shoulder, settle on the roof, recover.
        var inputs = new System.Text.Json.Nodes.JsonArray();
        for (int i = 1; i <= 611; i++)
        {
            var command = i <= 320 ? frames[i]!["input"]!.DeepClone() :
                System.Text.Json.Nodes.JsonNode.Parse(i < 400 ? """{"moveX":-1,"moveY":1}""" :
                    i == 611 ? """{"pressed":["reload"]}""" : "{}");
            inputs.Add((System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
                { ["tick"] = i, ["input"] = command });
        }
        string roll = Path.Combine(Scratch, "roll.json");
        File.WriteAllText(roll, inputs.ToJsonString());
        var roof = Run(0, "--no-build", "--replay", roll, "--until", 610, "--verify")["state"]!["vehicle"]!;
        Check.That((int)roof["rollovers"]! > 0 && (bool)roof["tumbling"]! && (int)roof["grounded"]! == 0 &&
            Math.Cos((double)roof["roll"]!) < -.7 && (int)roof["yieldedBeams"]! > 0, "Roof contact");
        var upright = Run(0, "--no-build", "--replay", roll, "--until", 611)["state"]!["vehicle"]!;
        Check.That(!(bool)upright["tumbling"]! && (int)upright["recoveries"]! == 1 &&
            Same(roof["damage"], upright["damage"]), "Recover without repairing");
        Check.That(roof["toe"]!.AsArray().Any(t => Math.Abs((double)t!) > .005) && Same(roof["toe"], upright["toe"]),
            "Plastic suspension damage survives recovery");

        // Strike each guardrail, then request a recovery. A hit itself must not teleport the car.
        foreach (int side in new[] { -1, 1 })
        {
            string file = Path.Combine(Scratch, $"rail{side}.json");
            var commands = Enumerable.Range(1, 420).Select(tick => new
            {
                tick,
                input = new { moveX = tick > 267 ? side : 0, moveY = 1,
                    pressed = tick == 1 ? new[] { "sprint" } : tick == 420 ? new[] { "reload" } : Array.Empty<string>() }
            });
            File.WriteAllText(file, JsonSerializer.Serialize(commands));
            var hit = Run(0, "--no-build", "--replay", file, "--until", 419, "--verify")["state"]!["vehicle"]!;
            Check.That((int)hit["impacts"]! > 0 && (int)hit["damage"]! > 0 &&
                (int)hit["recoveries"]! == 0 && (int)hit["timeTicks"]! == 239, "Rail contact");
            var crush = hit["crush"]!.AsArray().Select(x => (double)x!).ToArray();
            int corner = side < 0 ? 0 : 1;
            Check.That(crush[corner] > .01 && crush[corner] > crush[1 - corner], "Impact side");
            var recovered = Run(0, "--no-build", "--replay", file, "--until", 420)["state"]!["vehicle"]!;
            Check.That((int)recovered["recoveries"]! == 1 && (double)recovered["offset"]! == 0 &&
                (int)recovered["timeTicks"]! == 420, "Manual recovery");
            Check.That(JsonSerializer.Serialize(recovered["crush"]) == JsonSerializer.Serialize(hit["crush"]), "Dents survive recovery");
        }
    }

    void VerifyGarage()
    {
        // Hold S across two ticks on Corsa Alta, browse all cars, launch directly
        // from the garage and retry without changing the chosen setup.
        string file = Path.Combine(Scratch, "garage.json"), trace = Path.Combine(Scratch, "garage-run.json");
        File.WriteAllText(file, """
            [
              {"tick":1, "input":{"moveX":1}},
              {"tick":2, "input":{"moveY":-1}},
              {"tick":3, "input":{"moveY":-1}},
              {"tick":4, "input":{"pressed":["vault"]}},
              {"tick":5, "input":{"pressed":["vault"]}},
              {"tick":6, "input":{"pressed":["vault"]}},
              {"tick":7, "input":{"pressed":["vault"]}},
              {"tick":8, "input":{"moveY":1}},
              {"tick":90,"input":{"pressed":["pause"]}},
              {"tick":91,"input":{"pressed":["reload"]}},
              {"tick":92,"input":{"pressed":["use"]}},
              {"tick":93,"input":{"moveX":-1}},
              {"tick":94,"input":{"moveY":1}},
              {"tick":95,"input":{"pressed":["use"]}},
              {"tick":96,"input":{"lean":-1}},
              {"tick":97,"input":{"moveY":1}},
              {"tick":98,"input":{"pressed":["use"]}},
              {"tick":99,"input":{"pressed":["jump"]}},
              {"tick":100,"input":{"moveY":1}}
            ]
            """);
        var end = Run(0, "--no-build", "--replay", file, "--until", 100, "--verify", "--save", trace);
        Check.That((bool)end["verified"]!);
        var frames = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
        string[] cars = ["Lynx RS", "Kestrel GT", "Strada 400", "Vortex RX", "Atlas Raid"];
        for (int i = 0; i < cars.Length; i++)
        {
            var selected = State(frames, 3 + i)["vehicle"]!;
            Check.Equal("garage", (string)selected["menu"]!);
            Check.Equal(cars[i], (string)selected["car"]!);
        }
        var initial = State(frames, 8)["vehicle"]!;
        Check.That((int)initial["camera"]! == 5 && (int)initial["stage"]! == 1 &&
            (int)initial["countdown"]! == 71 && (string)initial["car"]! == cars[^1], "Launch from garage");
        Check.That((bool)State(frames, 90)["vehicle"]!["paused"]! && Same(initial, State(frames, 91)["vehicle"]),
            "A retry should restore the selected car and stage at the countdown");
        foreach (var (tick, stage) in new[] { (94, 5), (97, 4), (100, 3) })
        {
            var menu = State(frames, tick - 1)["vehicle"]!;
            var hood = State(frames, tick)["vehicle"]!;
            Check.That((int)menu["stage"]! == stage && (int)menu["countdown"]! == -1, $"Select route {stage}");
            Check.That((int)hood["stage"]! == stage && (int)hood["countdown"]! == 71 &&
                (int)hood["camera"]! == 5, $"Launch route {stage} in cockpit");
        }

        // These replay commands predate the fourth stage. Combined left
        // and throttle on the first tick must still select Copper Ridge.
        var wet = Run(0, "--no-build", "--replay", "samples/Redline/Replays/rain-inputs.json", "--until", 181, "--verify");
        var rain = wet["state"]!["vehicle"]!;
        Check.That((int)rain["stage"]! == 2 && (int)rain["camera"]! == 5 && (int)rain["timeTicks"]! == 1,
            "Legacy wet cockpit launch");
    }

    void VerifyPedals(System.Text.Json.Nodes.JsonArray frames)
    {
        // Use the same approach and steering. Hold a quarter throttle while
        // varying only the other pedal, then compare a rear-wheel lockup.
        double Speed(double pressure, bool handbrake = false)
        {
            var tape = new System.Text.Json.Nodes.JsonArray();
            for (int tick = 1; tick <= 400; tick++)
            {
                var input = tick <= 340 ? frames[tick]!["input"]!.DeepClone() :
                    JsonSerializer.SerializeToNode(new
                    {
                        moveX = tick <= 365 ? .3 : 0, moveY = .25, lean = -pressure,
                        held = handbrake ? new[] { "jump" } : [],
                        pressed = handbrake && tick is 390 or 400 ? new[] { "prone" } : []
                    });
                tape.Add(new System.Text.Json.Nodes.JsonObject { ["tick"] = tick, ["input"] = input });
            }
            string file = Path.Combine(Scratch, "pedals.json"), trace = Path.Combine(Scratch, $"lock-{pressure}.json");
            File.WriteAllText(file, tape.ToJsonString());
            var end = Run(0, "--no-build", "--replay", file, "--until", 400, "--verify", "--save", trace)["state"]!["vehicle"]!;
            Check.That(Math.Abs((double)end["brakePressure"]! - pressure) < .0001 && (int)end["impacts"]! == 0,
                "Independent brake pressure");
            if (handbrake)
            {
                var before = State(System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray(), 380)["vehicle"]!;
                for (int i = 0; i < 4; i++)
                {
                    double spin = (double)end["wheelSpin"]![i]! - (double)before["wheelSpin"]![i]!;
                    Check.That(i < 2 ? spin > 1 : Math.Abs(spin) < .01, "Rear lock with rolling fronts");
                }
                Check.That((int)end["assist"]! == 2 && (double)end["slip"]! > .1, "Adjustable assist during slide");
            }
            return (double)end["speed"]!;
        }
        double light = Speed(.3), full = Speed(1), slide = Speed(0, true);
        Check.That(full + 2 < slide && slide < light, "Progressive left-foot braking");
    }
}
