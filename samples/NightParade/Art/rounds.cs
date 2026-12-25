#!/usr/bin/env dotnet
// Let the pilot hunt and tell what happens.
// dotnet run -c Release samples/NightParade/Art/rounds.cs -- [seed] [skill] [hunts] [verdict] [fool]   one run, told event by event
// dotnet run -c Release samples/NightParade/Art/rounds.cs -- all [runs]               many runs of different skill, one line each
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using MantisProject;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Great;
using MantisProject.Island;

if (args is ["otama", ..])
{
    // Her night and the morning after, many times: every way through must be found, and every one must end.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 24, open = 0; var ends = new System.Collections.Concurrent.ConcurrentBag<string>(); var spent = Stopwatch.StartNew();
    Parallel.For(0, runs, i =>
    {
        var last = default(ProjectGame)!; int ticks = 0; Pilot.Record(60 * 60 * 8, i, .8f, contract: "otama", watch: (g, _) => { last = g; if (g.Running != null) ticks++; });
        bool done = last.Fact("hunt.otama") == "none"; if (!done) Interlocked.Increment(ref open);
        ends.Add($"{(done ? "" : "OPEN at " + last.Fact("hunt.otama") + " ")}{last.Fact("otama"),-6} night {last.Fact("otama.night"),-7} face {last.Fact("otama.face"),1} in {last.Fact("otama.in"),1} met {last.Fact("otama.met"),1} heard {last.Fact("otama.heard"),1} {ticks / 60,4} s  run {i}{(done ? "" : $" at {last.Hunter.Feet:F1} hour {last.Hour:F1}")}");
    });
    foreach (string end in ends.Order()) Console.WriteLine(end); Console.WriteLine($"{open} of {runs} do not end, {spent.Elapsed.TotalSeconds:F0} s"); return open > 0 ? 1 : 0;
}
if (args is ["roads"])
{
    // Walk every road in both directions and stand on every place. A road that a body cannot walk is a mistake.
    int bad = 0;
    foreach (var bed in Isle.Beds)
        foreach (var way in new[] { bed, bed.Reverse().ToArray() })
        {
            var p = Ground.On(way[0]); int stuck = 0;
            foreach (var to in way.Skip(1))
            {
                int n = 0;
                while (Exact.Far(p, to) > 1.2f && n++ < 600) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .08f), .35f);
                if (n >= 600) { stuck++; Console.WriteLine($"stuck at {p:F1} on the way to {to:F1}, slope {Ground.Slope(p.X, p.Z):F2}"); p = Ground.On(to); }
            }
            bad += stuck;
        }
    float lowest = Isle.Places.Min(q => Ground.Height(q.At.X, q.At.Z));
    foreach (var q in Isle.Places) if (Ground.Height(q.At.X, q.At.Z) < Isle.Sea + 1) { bad++; Console.WriteLine($"{q.Id} is under water"); }
    Console.WriteLine($"{Isle.Beds.Count()} roads, {Isle.Places.Length} places, lowest {lowest:F1}, {bad} mistakes");
    return bad > 0 ? 1 : 0;
}
if (args is ["lamp"])
{
    // Your lantern: out, on, raised, thrown, taken up, set down, and carried back by the dog.
    int bad = 0; var w = new ProjectGame { Staged = "at:-300,-250,90@22" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) w.StepCommand(default); var lamp = w.Hunter.Lamp;
    void Go(int ticks, PlayerButtons held = 0, PlayerButtons pressed = 0, double y = 0) { for (int i = 0; i < ticks; i++) w.StepCommand(new(MoveX: 0, MoveY: y, Held: held | (i == 0 ? pressed : 0), Pressed: i == 0 ? pressed : 0)); }
    void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what} | {lamp.Where} lit {lamp.Lit} at {lamp.At:F2}, you {w.Hunter.Feet:F2}, seen {lamp.Seen:F2}"); }
    Go(30); Is("it burns at your hip", lamp.Where == LampAt.Hip && lamp.Lit && lamp.Seen == 1);
    Go(5, HandLamp.Key, HandLamp.Key); Go(5); Is("a tap puts it out, and you are seen later", !lamp.Lit && lamp.Seen < 1);
    Go(5, HandLamp.Key, HandLamp.Key); Go(5); Is("a tap lights it", lamp.Lit);
    Go(40, HandLamp.Key, HandLamp.Key); Is("held down it is raised above the hip", lamp.Where == LampAt.Hand && lamp.At.Y > w.Hunter.Feet.Y + 1.3f);
    Go(HandLamp.Leaves + 2, HandLamp.Key, PlayerButtons.Fire); Is("fire throws it and cuts nothing", lamp.Where == LampAt.Thrown && w.Hunter.Act is Act.Ready);
    Go(200); Is("it lies on the ground some metres on", lamp.Where == LampAt.Ground && Exact.Far(lamp.At, w.Hunter.Feet) is > 3 and < 16);
    for (int i = 0; i < 900 && !lamp.Near; i++) Go(1, 0, 0, 1);
    Go(1, PlayerButtons.Interact, PlayerButtons.Interact); Go(30); Is("you take it up on the way", lamp.Where == LampAt.Hip);
    Go(40, HandLamp.Key, HandLamp.Key); Go(2, HandLamp.Key | PlayerButtons.Interact, PlayerButtons.Interact); Go(60); Is("set down it stays where it is, and burns", lamp.Where == LampAt.Ground && lamp.Lit && Exact.Far(lamp.At, w.Hunter.Feet) < 1.2f);
    for (int i = 0; i < 1500 && !lamp.Yours; i++) Go(1, 0, 0, -1);
    Is("left behind, the dog brings it", lamp.Where == LampAt.Hip);
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["walker"])
{
    // Somebody behind you on the mill road: let it pass, bow to it, strike at it, or take no notice.
    int bad = 0;
    foreach (string how in new[] { "let", "bow", "chased", "" })
    {
        var w = new ProjectGame { Staged = "walker:" + how + "@22" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Yokai.WalkerGuide(how);
        for (int i = 0; i < 60 * 80; i++) w.StepCommand(guide.Press(w));
        string fact = w.Fact("walker"); bool right = guide.Came > 300 && guide.Late is 1 or 2 && guide.Nearest > 1.5f && fact == (how == "bow" ? "let" : how) && guide.Passed == (how is "let" or "bow"); if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {(how == "" ? "take no notice" : how),-15} behind you for {guide.Came / 60} s, never nearer than {guide.Nearest:F1} m, {guide.Late} steps after you stopped, passed {guide.Passed}, fact '{fact}' at {MantisProject.Yokai.Walker.Left(w)?.At:F2}, health {w.Hunter.Health:F0}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["further"])
{
    // rounds.cs -- further: the recorded game, from the litter to the town, and where it is every ten seconds.
    Pilot.Record(60 * 600, further: true, watch: (g, _) => { if (g.Tick % 600 == 0) Console.WriteLine($"{g.Tick,6} {g.Chapter} {g.Hour:F1} {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))} at {g.Hunter.Feet:F1} reading {g.Reading} | {(g.LineTicks > 0 ? g.Line : g.VoiceTicks > 0 ? g.Voice : "")}"); }); return 0;
}
if (args is ["contract", var id, ..])
{
    // rounds.cs -- contract ID [runs]: every ending of one contract of the island, by players of different skill.
    int runs = args.Length > 2 ? int.Parse(args[2]) : 12; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float skill = ((runs == 1 && args.Length > 3 ? int.Parse(args[3]) : k) % 4) switch { 0 => .35f, 1 => .55f, 2 => .75f, _ => .92f }; ProjectGame game = null!; var told = new List<string>(); string step = "";
        Pilot.Record(60 * 60 * 20, k * 7 + 1 + (runs == 1 && args.Length > 3 ? 7 * int.Parse(args[3]) : 0), skill, contract: id, watch: (g, _) => { game = g; if (runs == 1 && g.Tick % 120 == 0) Console.WriteLine($"{g.Tick,6} you {g.Hunter.Feet:F1} {g.Hunter.Act} {g.Hunter.Health:F0} | {string.Join(", ", g.Foes)} | {g.Line} | {g.Voice} | {g.Offer?.Id}"); if (g.Fact("hunt." + id) is var now && now != step && now != "") { step = now; told.Add($"{now} {g.Clock / 60}s"); } if (runs == 1 && g.Tick % 30 == 0 && !(g.Rival == null && g.Tick % 240 != 0)) Console.WriteLine($"{g.Tick,6} {step} at {g.Hunter.Feet:F1} offer {g.Offer?.Id} health {g.Hunter.Health:F0} {g.Hunter.Act} | {g.Rival} | {(g.LineTicks > 0 ? g.Line : "")} | {(g.VoiceTicks > 0 ? g.Voice : "")}"); });
        lines[k] = $"{k,3} skill {skill:F2} {(step is "killed" or "bound" or "settled" or "none" ? step : "None " + step),-8} falls {game.Falls}, damage {game.Taken,4:F0}, cuts {game.Hits,3} | {string.Join(", ", told)}";
    });
    foreach (string line in lines) Console.WriteLine(line); return lines.Any(l => l.Contains("None ")) ? 1 : 0;
}
if (args is ["all", ..])
{
    int runs = args.Length > 1 ? int.Parse(args[1]) : 12;
    var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float skill = (k % 4) switch { 0 => .35f, 1 => .55f, 2 => .75f, _ => .92f };
        int hunts = k / 4 % 3 + 1;
        ProjectGame game = null!;
        var spent = new int[7]; int last = 0, before = 0, blows = 0; string kind = "", named = ""; Ape ape = null!;
        Pilot.Record(60 * 60 * 40, k * 7 + 1, skill, (Verdict)(k % 3 + 1), k % 5 != 4, hunts, (g, _) => { game = g; if (g.Stage != Stage.Play) return; if (g.Ape != ape) { ape = g.Ape; before = 0; } if (g.Hunt == hunts - 1) { if (g.Ape.Blows > before) blows++; spent[(int)g.Chapter]++; last = g.Falls; kind = g.Nature.Name; named = g.RightName ? "right" : "wrong"; } before = g.Ape.Blows; });
        lines[k] = $"{k,3} skill {skill:F2} {kind,-9} named {named} {game.Verdict,-8} falls {last}, damage {game.Taken,4:F0}, cuts {game.Hits,3}, blows {blows,3} | litter {spent[0] / 60,3}s clearing {spent[1] / 60,3}s trail {spent[2] / 60,3}s ambush {spent[3] / 60,3}s den {spent[4] / 60,3}s";
    });
    foreach (string line in lines) Console.WriteLine(line);
    return 0;
}
string seen = "";
var clock = Stopwatch.StartNew();
int ticks = 0;
Pilot.Record(60 * 60 * 40, args.Length > 0 ? int.Parse(args[0]) : 3, args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : .8f, (Verdict)(args.Length > 3 ? int.Parse(args[3]) : 3), args.Length < 5, args.Length > 2 ? int.Parse(args[2]) : 1, watch: (g, c) =>
{
    ticks = (int)g.Tick;
    string now = $"{g.Chapter} {g.Ape.Mood} {g.Ape.Blow?.Name} dog {g.Dog.Mood} health {g.Hunter.Health / 10:F0} | {(g.LineTicks > 0 ? g.Line : "")} | {(g.VoiceTicks > 0 ? g.Voice : "")}";
    if (now == seen) return;
    seen = now;
    Console.WriteLine($"{g.Tick,6} {now} | ape {g.Ape.Health:F0} at {g.Ape.Feet:F1}, you {g.Hunter.Feet:F1} {g.Hunter.Act}");
});
Console.WriteLine($"{ticks} ticks in {clock.ElapsedMilliseconds} ms");
return 0;
