#!/usr/bin/env dotnet
// Fly a beat of the game without a picture and write down what the plane does, one line every few seconds.
// Usage: dotnet run samples/Madness/Art/flight/flights.cs -- CHAPTER[:BEAT] [EVERY=5] [hands|none|middle|deck|clumsy20]     "none" lets go of the stick, "ridges" lands beside the smooth way, "lazy" never pushes Danforth away and "slack" does not steer against him, "middle" takes the pass where it blows down, "hands" (default) flies as the guide does, "novice" has a keyboard, has never flown, holds W at first, sees where to go, and knows of a key only what the screen has told him; "stick" is the same man with a gamepad.
#:property PublishAot=false
#:property AssemblyName=flights
#:project ../../Game.csproj
using MantisProject;

// "load" measures the steps in which the places of this folder are built, with MAD_ALONE=1 as in a browser.
if (args[0] == "load")
{
    foreach (var place in (Place[])[new Cliffs(), new Tempest(), new Mirage(), new Hut(), new Shelf(Flights.Middle)])
    {
        var watch = System.Diagnostics.Stopwatch.StartNew(); var steps = new List<double>(); using var load = place.Load(null!).GetEnumerator(); while (true) { double from = watch.Elapsed.TotalMilliseconds; bool more = load.MoveNext(); steps.Add(watch.Elapsed.TotalMilliseconds - from); if (!more) break; }
        Console.WriteLine($"{place.GetType().Name}: {steps.Count} steps, {steps.Sum():0} ms, longest {string.Join(", ", steps.Select((s, i) => (s, i)).OrderByDescending(s => s.s).Take(8).Select(s => $"{s.s:0} (#{s.i})"))}");
    }
    return;
}
double every = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 5; bool none = args.Length > 2 && args[2] == "none";
var world = new World(); var journey = new Journey(world); journey.Reset(args[0]); bool bent = args.Contains("bent"); bool deck = args.Length > 2 && args[2] == "deck"; bool middle = args.Length > 2 && args[2] == "middle"; int clumsy = args.Length > 2 && args[2].StartsWith("clumsy") ? int.Parse(args[2][6..]) : 0; var late = new Queue<Mantis.Game.PlayerCommand>(); int falls = 0; int number = world.Chapter.Number; float least = 9, most = -9, low = 9999, knock = 0; string beat = "";
bool novice = args.Length > 2 && args[2] is "novice" or "stick"; string said = ""; int since = 0, flown = 0; var known = new HashSet<string>(world.Chapter.Number > 5 ? ["more", "less", "back", "lean"] : []); (string Key, int Tick) shown = ("", -99); // Chapter 5 was his school.
for (int tick = 0; tick < 3600 * 20 && world.Chapter.Number == number && journey.Phase is Phase.Play or Phase.Fallen; tick++)
{
    if (middle && world.Beat.Name == "gap" && world.Role is Fly low1 && world.Tick % 60 == 0) { var gap = default(System.Numerics.Vector3); if (low1.At.Z > gap.Z + 1200) low1.Send(world, low1.At, gap + new System.Numerics.Vector3(80, 170, 1000), gap + new System.Numerics.Vector3(80, 170, -1500)); }
    // Under the storm of chapter 5, between the rocks.
    if (deck && world.Beat.Name == "gale" && world.Role is Fly low2 && world.Tick % 30 == 0) { float z = low2.At.Z; System.Numerics.Vector3 On(float to) => new(Tempest.Way(to), world.Level.Ground!.Height(Tempest.Way(to), to) + 95, to); if (z > Tempest.End) low2.Send(world, low2.At, On(z - 260), On(z - 520), On(z - 900)); }
    if (bent && world.Role is Fly { Plane: not null } hurt) { hurt.Bend(.7f); bent = false; }
    // Beside the smooth way, over the ridges.
    if (args.Length > 2 && args[2] == "ridges" && world.Beat.Name == "shelf" && world.Role is Fly low3 && world.Tick % 60 == 0 && low3.Strip > 0 && !low3.Rests && low3.Left < 1500 && low3.Left > 1300) { var shelf = (Shelf)world.Level.Places.First(p => p is Shelf); System.Numerics.Vector3 On(float along, float over) => shelf.At(along, Shelf.Way(along) - 48, over); low3.Send(world, low3.At, On(1200, 14), On(950, 2), On(500, 2), On(30, 2)); }
    world.Cues.Clear(); var fly = world.Role as Fly; var command = journey.Guide();
    // Whoever leaves the other man at the wheel, or lets go of it himself while they fight.
    if (args.Contains("lazy") && fly is { Grab: > 0 }) command = command with { Held = command.Held & ~Mantis.Game.PlayerButtons.Interact }; if (args.Contains("slack") && fly is { Grab: > 0 }) command = command with { MoveX = 0, MoveY = 0 };
    // A clumsy pilot answers late and too much, wanders, and forgets that he has engines.
    if (clumsy > 0 && fly != null) { late.Enqueue(command); command = late.Count > clumsy ? late.Dequeue() : default; command = command with { MoveX = Math.Clamp(command.MoveX * 1.3 + .18 * Math.Sin(tick / 97.0 + clumsy), -1, 1), MoveY = Math.Clamp(command.MoveY + .12 * Math.Sin(tick / 131.0 + clumsy), -1, 1), Held = fly.Plane.Soft > .3f ? command.Held & ~Mantis.Game.PlayerButtons.Sprint : command.Held }; }
    if (novice && fly is { Yours: true })
    {
        foreach (var (key, text) in fly.Prompts(world)) { if (text.Split("  ")[0] != said) { said = text.Split("  ")[0]; Console.WriteLine($"      {tick / 60.0,6:0.0} reads: {key}: {text}"); since = tick; } known.Add(key); shown = (key, tick); }
        late.Enqueue(command); command = late.Count > 24 ? late.Dequeue() : default; bool pad = args[2] == "stick", now = tick - shown.Tick < 4 && tick - since > 40, wheel = known.Contains("lean") || known.Contains("move"); double x = wheel ? command.MoveX : 0, y = wheel || known.Contains("back") ? command.MoveY : flown++ < 480 ? 1 : 0;
        if (!pad) (x, y) = (Taps(x, fly.Plane.Bank), Taps(y, -fly.Plane.Pull)); var held = command.Held; if (!known.Contains("more")) held &= ~Mantis.Game.PlayerButtons.Sprint; if (!known.Contains("less")) held &= ~Mantis.Game.PlayerButtons.Crouch; if (!known.Contains("interact")) held &= ~Mantis.Game.PlayerButtons.Interact;
        if (known.Contains("interact") && fly.Dead >= 0) held = said.Contains("et go") ? tick - since > 17 ? held & ~Mantis.Game.PlayerButtons.Interact : held | Mantis.Game.PlayerButtons.Interact : tick - since > 20 || said == "Pump" ? held | Mantis.Game.PlayerButtons.Interact : held;
        if (now) { if (shown.Key == "more") held = held & ~Mantis.Game.PlayerButtons.Crouch | Mantis.Game.PlayerButtons.Sprint; if (shown.Key == "less") held = held & ~Mantis.Game.PlayerButtons.Sprint | Mantis.Game.PlayerButtons.Crouch; if (shown.Key == "back") y = -1; if (shown.Key == "forward") y = 1; if (shown.Key == "move" && said.StartsWith("Throw")) x = tick / 30 % 2 == 0 ? 1 : -1; }
        command = command with { MoveX = x, MoveY = y, Held = held };
    }
    journey.Tick(none && fly != null ? default : command);
    foreach (var cue in world.Cues) if (cue.Who is "plane" or "danforth" or "ramp" && cue.Name is not ("shudder" or "prime" or "step" or "grip" or "breath") || cue.Name is "plate" or "rub" || cue.Who == "pass" && world.Tick % 30 == 0) Console.WriteLine($"      {tick / 60.0,6:0.0} {cue.Name} {cue.What} {cue.Strength:0.00}");
    if (journey.Falls != falls) { falls = journey.Falls; Console.WriteLine($"      {tick / 60.0,6:0.0} LOST {world.Lost} {(fly == null ? "" : $"over {fly.Plane.Over:0.0} nose {fly.Plane.Nose:0.00} roll {fly.Plane.Roll:0.00}")}"); if (falls > 3) break; }
    if (world.Beat.Name != beat) Console.WriteLine($"{beat = world.Beat.Name}: {world.Role.GetType().Name}"); if ((fly = world.Role as Fly) == null) continue;
    var p = fly.Plane; least = Math.Min(least, p.Load.Y); most = Math.Max(most, p.Load.Y); low = Math.Min(low, p.Over); knock = Math.Max(knock, p.Knock);
    if (tick % (int)(every * 60) == 0)
    {
        Console.WriteLine($"{tick / 60.0,6:0} {fly.Share,4:0.00} at {p.At.X,6:0} {p.At.Y,5:0} {p.At.Z,6:0} over {p.Over,5:0} v {p.Speed,4:0} up {p.Velocity.Y,5:0.0} nose {p.Nose * 57.3,4:0} roll {p.Roll * 57.3,4:0} a {p.Angle * 57.3,4:0.0} load {least,4:0.0}..{most,3:0.0} low {low,5:0} thr {p.Throttle:0.00} heat {p.Engines[0].Heat:0.00} ice {p.Ice:0.00} skis {p.Skis[0]:0.00} {p.Skis[1]:0.00} fuel {p.Fuel:0.00} wind {p.Wind.X,4:0} {p.Wind.Y,4:0.0} {p.Wind.Z,4:0} {(p.Stalled ? "STALL" : "")}{(p.Grounded ? "ground" : "")} bank {p.Bank:0.0} pull {p.Pull:0.0}{(world.Find<Shoggoth>("ramp") is { } it ? $" it {Exact.Length(it.Feet - p.At),4:0} m, {fly.Racer?.Holds}" : "")}");
        (least, most, low, knock) = (9, -9, 9999, 0);
    }
}

// Somebody with keys taps until the wheel is about where he wants it.
static double Taps(double wish, double now) => Math.Abs(wish) < .15 || wish * now > 0 && Math.Abs(now) > Math.Abs(wish) ? 0 : Math.Sign(wish);
