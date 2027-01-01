#!/usr/bin/env dotnet
// Let the pilot hunt and tell what happens.
// dotnet run -c Release samples/NightParade/Art/rounds.cs -- [seed] [skill] [hunts] [verdict] [fool]   one run, told event by event
// dotnet run -c Release samples/NightParade/Art/rounds.cs -- all [runs]               many runs of different skill, one line each
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using System.Numerics;
using MantisProject;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Great;
using MantisProject.Folk;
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
// Up the dark mountain, into the hut of the teacher, everything one can do there, away from it and back again.
if (args is ["hermit"])
{
    int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    var home = MantisProject.Mountain.Hermit.Home; var road = Isle.Beds.First(b => Exact.Far(b[^1], Isle.Of("hall").At) < 3); var g = new ProjectGame { Staged = "at:-790,560,0@12" }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
    float steep = 0; for (int i = 1; i < road.Count; i++) steep = MathF.Max(steep, MathF.Abs(road[i].Y - road[i - 1].Y) / Exact.Far(road[i], road[i - 1])); Console.WriteLine($"steepest {steep:F2}, {road.Count} points");
    bool Goes(params Vector3[] way)
    {
        foreach (var to in way) { int n = 0; while (Exact.Far(g.Hunter.Feet, to) > .3f && n++ < 1500) { g.Hunter.FeetBefore = g.Hunter.Feet; g.Hunter.Feet = Ground.Walk(g.Hunter.Feet, Exact.Scale(Exact.Unit(Exact.Flat(to - g.Hunter.Feet)), .06f), .34f); g.StepCommand(default); } if (n >= 1500) { Console.WriteLine($"stuck at {g.Hunter.Feet:F2} on the way to {to:F2}"); return false; } }
        return true;
    }
    bool Does(string id, float x, float y, float z)
    {
        var to = home.On(x, y, z) - g.Hunter.Eyes; g.Hunter.Yaw = g.Hunter.YawBefore = Math.Atan2(-to.X, -to.Z); g.Hunter.Pitch = Math.Atan2(to.Y, Exact.Length(Exact.Flat(to))); g.StepCommand(default); g.StepCommand(default); if (g.Offer?.Id != "hermit." + id) { Console.WriteLine($"offered is {g.Offer?.Id}"); return false; }
        g.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); for (int i = 0; i < 90; i++) g.StepCommand(default); return g.Fact("hermit." + id) != "";
    }
    int gate = 0; while (Exact.Far(road[gate], home.At) > 50) gate++; Is("up to the bend before the hut", Goes([.. road.Skip(9).Take(gate - 9)]));
    Is("the dog has gone ahead", g.Fact("hermit.dog") != ""); Is("and to the hut", Goes([.. road.Skip(gate).TakeWhile(p => Exact.Far(p, Isle.Of("hermit").At) > 5), home.On(.2f, 0, 6.5f)])); for (int i = 0; i < 900; i++) g.StepCommand(default);
    Is($"it lies before the door, {Exact.Far(g.Dog.Feet, MantisProject.Mountain.Hermit.Lair):F2} m from its place", g.Dog.Lies && g.Dog.Visits); Is("into the room", Goes(home.On(0, 0, 3.4f), home.On(0, 0, 1.2f), home.On(-.75f, 0, .75f))); Is($"on its floor, {g.Hunter.Feet.Y - home.On(0, .46f, 0).Y:F2}", MathF.Abs(g.Hunter.Feet.Y - home.On(0, .46f, 0).Y) < .02f);
    var last = Isle.Of("hermit").Plan.Handles.ToDictionary(h => h.Id[7..], h => { var o = h.At - home.On(0, 0, 0); var (sin, cos) = MathF.SinCos(home.Turn); return new Vector3(o.X * cos - o.Z * sin, o.Y, o.X * sin + o.Z * cos); });
    bool Uses(string id) => Does(id, last[id].X, last[id].Y, last[id].Z); Is("the stroke", Uses("stroke")); Is("to the fire", Goes(home.On(0, 0, 1.0f))); Is("the tea", Uses("tea")); Is("the ash", Uses("ash")); Is("the rope", Uses("rope")); Is("no second bowl yet", g.Fact("hermit.tidy") == "");
    Is("out", Goes(home.On(0, 0, 1.2f), home.On(0, 0, 3.4f), home.On(.2f, 0, 6.5f))); Is("up the road", Goes([.. road.SkipWhile(p => Exact.Far(p, Isle.Of("hermit").At) > 2).Skip(1).TakeWhile(p => Exact.Far(p, home.At) < 95)]));
    for (int i = 0; i < 200; i++) g.StepCommand(default); Is($"the dog has come along, {Exact.Far(g.Dog.Feet, g.Hunter.Feet):F1} m", Exact.Far(g.Dog.Feet, g.Hunter.Feet) < 12 && !g.Dog.Lies); Is("somebody has tidied", g.Fact("hermit.tidy") != "" && g.Fact("hermit.ash") == "" && g.Fact("hermit.tea") == "" && g.Fact("hermit.drank") != "");
    Is("back", Goes([.. road.SkipWhile(p => Exact.Far(p, Isle.Of("hermit").At) > 2).Skip(1).TakeWhile(p => Exact.Far(p, home.At) < 95).Reverse(), home.On(.2f, 0, 6.5f), home.On(0, 0, 3.4f), home.On(0, 0, .6f)])); Is("the second bowl", Uses("second")); Is("on to the hall", Goes([home.On(0, 0, 3.4f), home.On(.2f, 0, 6.5f), .. road.SkipWhile(p => Exact.Far(p, Isle.Of("hermit").At) > 2).Skip(1)]));
    Console.WriteLine(bad == 0 ? "all of it works" : $"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["lights"])
{
    Console.WriteLine($"stair {MantisProject.Homes.Loft.Foot:0.0} up {MantisProject.Homes.Loft.Landing:0.0} street {MantisProject.Tale.Wake.On(14, 0):0.0} {MantisProject.Tale.Wake.On(26, 0):0.0}"); var eye = MantisProject.Homes.Loft.Pillow + new Vector3(0, .25f, 0); var f = Exact.Unit(Exact.Flat(MantisProject.Homes.Loft.Window - eye)); var r = Exact.Right(f); foreach (var p in MantisProject.Tale.Lights.Points()) { var to = p - eye; float d = Vector3.Dot(to, f); float free = 9; for (int i = 5; i < 98; i++) { var q = Vector3.Lerp(eye, p, i / 100f); free = MathF.Min(free, q.Y - Ground.Height(q.X, q.Z)); } Console.WriteLine($"{p:F0} side {Vector3.Dot(to, r) / d:F3} up {to.Y / d:F3} far {to.Length():F0} free {free:F1}"); } return 0;
}
// The otter and the eel, by the tick of the picture.
if (args is ["eel", var after]) { Console.WriteLine($"trap {MantisProject.Tale.Trap.Place.Value.At:0.00} dike {MantisProject.Tale.Bed.Way.Value[MantisProject.Tale.Trap.Point]:0.00}"); var g = new ProjectGame { Staged = $"back:{after}@20.9" }; g.Reset(); string last = ""; for (int i = 0; i < 3600; i++) { g.StepCommand(g.Stage == Stage.Title ? i == 480 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default : MantisProject.Tale.WayBack.Guide(g)); var o = MantisProject.Tale.WayBack.Leader(g); string now = $"eel {g.Fact("trap.eel")} shown {MantisProject.Tale.Trap.Of(g).Shown} chews {o?.Chews} offer {g.Offer?.Id}"; if (now != last) Console.WriteLine($"{i - 450} {last = now} otter {o?.Feet:0.00} you {g.Hunter.Feet:0.00}"); } return 0; }
if (args is ["back", var ended]) { var g = new ProjectGame { Staged = $"back:{ended}@20.9" }; g.Reset(); for (int i = 0; i < 9000; i++) { g.StepCommand(g.Stage == Stage.Title ? i == 480 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default : MantisProject.Tale.WayBack.Guide(g)); if (i % 120 == 0) Console.WriteLine($"{i} s {MantisProject.Yokai.Walker.On(g.Hunter.Feet).S:0} crow {(MantisProject.Tale.WayBack.Crow(g) is { } c ? $"{MantisProject.Yokai.Walker.On(c.At).S:0} far {System.Numerics.Vector3.Distance(c.At, g.Hunter.Feet):0}" : "home")} light {(MantisProject.Tale.WayBack.LightAt(g) is { } l ? $"{MantisProject.Yokai.Walker.On(l).S:0.0}" : "none")} {g.Running?.Id} bed {g.Fact("otter.bed")} led {g.Fact("otter.led")} at {g.Hunter.Feet:0} eel {g.Fact("trap.eel")}"); } return 0; }
// NIGHT_STAGE=hunt:otama:morning@7.4 rounds.cs -- meal: what players of different seeds do at the bench, by the tick of the picture.
if (args is ["meal"]) { for (int seed = 0; seed < 8; seed++) { string last = ""; Console.Write($"seed {seed}:"); Pilot.Record(60 * 130, seed, .8f, watch: (g, i) => { var n = MantisProject.Yokai.Otama.Of(g); string now = n.Meal is { } m ? $"{m.Now}{(m.Sat ? "" : "/up")} bites {m.Bites} salt {m.Salt} slip {n.She?.Slip:0.0} choice {n.Choice}" : "none"; if (now != last) Console.Write($" | {g.Tick} {last = now}"); }); Console.WriteLine(); } return 0; }
if (args is ["tea"]) { var o = MantisProject.Homes.Momiji.On(0, .3f); var x = MantisProject.Homes.Momiji.On(1, .3f) - o; var z = MantisProject.Homes.Momiji.On(0, 1.3f) - o; void P(string n, System.Numerics.Vector3 p) => Console.WriteLine($"{n} {p:0.00} s {System.Numerics.Vector3.Dot(p - o, x with { Y = 0 }):0.00} l {System.Numerics.Vector3.Dot(p - o, z with { Y = 0 }):0.00}"); P("tea", MantisProject.Tale.Town.Tea); P("gap", MantisProject.Yokai.Otama.Gap); P("bench", MantisProject.Homes.Momiji.On(13.4f, -2.35f)); foreach (var d in MantisProject.Homes.Momiji.Doors) P("door " + d.House + " way " + d.Out.ToString("0.0"), d.At); return 0; }
if (args is ["dike"]) { var bw = MantisProject.Tale.Bed.Way.Value; float bl = 0; for (int i = 1; i < bw.Length; i++) bl += System.Numerics.Vector3.Distance(bw[i], bw[i - 1]); Console.WriteLine($"way {bl:0} m, bed {MantisProject.Tale.Bed.At.Value:0.0}: " + string.Join(" ", bw.Select(p => $"{p.X:0},{p.Z:0},{p.Y:0.0}{(MantisProject.Island.Fields.In(p.X, p.Z) > .3f ? "#" : MantisProject.Island.Fields.Edge(p.X, p.Z) > .5f ? "=" : "")}"))); for (float z = -450; z < -290; z += 5) { var row = new System.Text.StringBuilder($"{z:0} {MantisProject.Ground.Height(-360, z):00} {MantisProject.Ground.Height(-320, z):00} "); for (float x = -420; x < -200; x += 3) { bool rice = false, bank = false; for (int k = 0; k < 9; k++) { float px = x + (k % 3 - 1) * 1.8f, pz = z + (k / 3 - 1) * 1.8f; rice |= MantisProject.Island.Fields.In(px, pz) > .1f; bank |= MantisProject.Island.Fields.Edge(px, pz) > .1f; } row.Append(MantisProject.Yokai.Walker.On(new(x, 0, z)).Off < 2.5f ? '+' : rice ? '#' : bank ? '=' : MantisProject.Ground.Slope(x, z) is < .14f ? '.' : MantisProject.Ground.Slope(x, z) < .3f ? ',' : '^'); } Console.WriteLine(row); } foreach (var f in MantisProject.Island.Fields.Rice.Select(f => (F: f, On: MantisProject.Yokai.Walker.On(f.Middle))).Where(f => f.On.Off < 60).OrderBy(f => f.On.S)) Console.WriteLine($"{f.F.Middle.X:0},{f.F.Middle.Z:0} high {f.F.High:0.0} s {f.On.S:0} off {f.On.Off:0.0} side {(System.Numerics.Vector3.Dot(f.F.Middle - MantisProject.Yokai.Walker.At(f.On.S), Exact.Right(System.Numerics.Vector3.Normalize(MantisProject.Yokai.Walker.At(f.On.S + 1) - MantisProject.Yokai.Walker.At(f.On.S - 1)))) > 0 ? "R" : "L")}"); return 0; }
if (args is ["byway"]) { float end = MantisProject.Yokai.Walker.On(Isle.Of("mill").At).S; Console.WriteLine($"end {end} stone {MantisProject.Tale.Byway.Post:0.00} crow {MantisProject.Tale.Byway.Straw:0.00}"); for (float q = 0; q < end; q += 12) Console.WriteLine($"{q} {MantisProject.Yokai.Walker.At(q):0.0}"); foreach (var f in MantisProject.Island.Fields.Rice.OrderBy(f => MantisProject.Yokai.Walker.On(f.Middle).Off).Take(9)) { var on = MantisProject.Yokai.Walker.On(f.Middle); Console.WriteLine($"field {f.Middle:0.0} s {on.S:0} off {on.Off:0.0} dice {f.Dice:0.00}"); } return 0; }
if (args is ["gate"])
{
    // Walk up to the first gate, turn the tablets, take the sealed one, hang it back, and look behind the tree.
    var g = new ProjectGame { Staged = "firstgate:road@15" }; g.Reset(); int wrong = 0; void Is(string what, bool so) { Console.WriteLine($"{(so ? "yes" : "NO ")} {what}"); if (!so) wrong++; }
    for (int i = 0; i < 700; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 0 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default);
    bool Walk(params (float X, float Z)[] way) { foreach (var (x, z) in way) { var to = MantisProject.Mountain.Gate.On(x, 0, z); int n = 0; while (Exact.Far(g.Hunter.Feet, to) > .3f && n++ < 1500) { g.Hunter.FeetBefore = g.Hunter.Feet; g.Hunter.Feet = Ground.Walk(g.Hunter.Feet, Exact.Scale(Exact.Unit(Exact.Flat(to - g.Hunter.Feet)), .06f), .34f); g.StepCommand(default); } if (n >= 1500) { Console.WriteLine($"stuck at {g.Hunter.Feet:F2} on the way to {to:F2}"); return false; } } return true; }
    Handle? At(string id) => Isle.Of("firstgate").Plan.Handles.FirstOrDefault(h => h.Id == "gate." + id); bool Use(string id) { var h = At(id); if (h == null || h.When?.Invoke(g) == false || Vector3Far(h.At) > h.Reach + 1.2f) { Console.WriteLine($"{id}: {(h == null ? "none" : Vector3Far(h.At).ToString("F1"))}"); return false; } h.Use(g); return true; }
    float Vector3Far(System.Numerics.Vector3 p) => System.Numerics.Vector3.Distance(p, g.Hunter.Feet + new System.Numerics.Vector3(0, 1.5f, 0)); void Wait(int n) { for (int i = 0; i < n; i++) g.StepCommand(default); }
    Is("the way to the tablets", Walk((.6f, 8), (2.9f, 6.4f))); Is("nothing to take yet", !Use("take")); for (int i = 0; i < 3; i++) Is($"turn {i}", Use("turn." + i)); Is("not at once", !Use("take")); Wait(80); Is("take it", Use("take") && g.Fact("gate.seal") == "taken"); Is("hang it back", Use("hang") && g.Fact("gate.seal") == "back"); Is("and take it again", Use("take")); g.Facts["seal.given"] = "him"; Is("he has it", !Use("hang")); g.Facts.Remove("seal.given");
    Is("no word about the hunter yet", !Use("hunter")); g.Facts["hunt.ape"] = "settled"; Is("a new tablet", Use("hunter")); Is("through the gate and behind the tree", Walk((.6f, 5), (0, 1.5f), (0, -2.5f), (-1.6f, -5.2f), (-3.3f, -5.0f))); Is("somebody has read them", Use("sorted")); Is("the shelf", Walk((-1.6f, -5.2f), (0, -2.5f), (0, 3), (-1.6f, 6), (-2.7f, 6.0f)));
    Is("nobody walks through the trees", !(Exact.Far(Ground.Walk(MantisProject.Mountain.Gate.On(3.5f, 0, 2.2f), MantisProject.Mountain.Gate.On(3.5f, 0, 0) - MantisProject.Mountain.Gate.On(3.5f, 0, 2.2f), .34f), MantisProject.Mountain.Gate.On(3.5f, 0, 0)) < .8f)); Console.WriteLine(wrong == 0 ? "all of it works" : $"{wrong} mistakes"); return wrong;
}
if (args is ["hall"])
{
    // Walk in, sit down, carry water with and without a kept bargain, slowly and in a hurry, and go to every seat.
    var g = new ProjectGame { Staged = "hall:road@11" }; g.Reset(); int wrong = 0; void Is(string what, bool so) { Console.WriteLine($"{(so ? "yes" : "NO ")} {what}"); if (!so) wrong++; }
    for (int i = 0; i < 700; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 0 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default);
    // Hunters move before the hall counts what was spilled, so the speed is told by the distance to the tick before.
    float pace = .055f; bool Walk(params (float Angle, float R)[] way) { foreach (var (angle, r) in way) { var (s, c) = Exact.SinCos(angle * Math.PI / 180); var to = MantisProject.Mountain.Hall.On(s * r, 0, c * r); int n = 0; while (Exact.Far(g.Hunter.Feet, to) > .3f && n++ < 1500) { var was = g.Hunter.Feet; g.Hunter.Feet = Ground.Walk(was, Exact.Scale(Exact.Unit(Exact.Flat(to - was)), pace), .34f); g.Hunter.FeetBefore = was; MantisProject.Mountain.Hall.Step(g); if (n % 4 == 0) { var now = g.Hunter.Feet; g.StepCommand(default); g.Hunter.Feet = now; } } if (n >= 1500) { Console.WriteLine($"stuck at {g.Hunter.Feet:F2} on the way to {to:F2}"); return false; } } return true; }
    bool Can(string id) { var h = Isle.Of("hall").Plan.Handles.FirstOrDefault(h => h.Id == "hall." + id); return h != null && h.When?.Invoke(g) != false && Vector3.Distance(h.At, g.Hunter.Feet + new Vector3(0, 1.5f, 0)) <= h.Reach + 1.0f; } bool Use(string id) { if (!Can(id)) return false; Isle.Of("hall").Plan.Handles.First(h => h.Id == "hall." + id).Use(g); return true; } void Wait(int n) { for (int i = 0; i < n; i++) g.StepCommand(default); }
    Is("up the steps", Walk((0, 17), (0, 13), (0, 8), (30, 3.7f))); Is("take the dipper", Use("take")); Is("nothing to fill yet", !Can("again")); Is("to the dry bowl", Walk((38, 7.7f))); Is("pour", Use("pour")); float had = MantisProject.Mountain.Hall.Water(g).Bowl; Is($"something was spilled on the way, {had:F2} left", had is > .75f and < 1); Wait(1500); Is($"it goes away again, {MantisProject.Mountain.Hall.Water(g).Bowl:F2}", MantisProject.Mountain.Hall.Water(g).Bowl == 0 && g.Fact("hall.bowl") == "");
    g.Facts["hunt.mill"] = "settled"; Is("back", Walk((30, 3.7f))); Is("fill", Use("again")); pace = .10f; Is("in a hurry", Walk((38, 7.7f)) && Use("pour")); float less = MantisProject.Mountain.Hall.Water(g).Bowl; Is($"less has arrived, {less:F2}", less < had - .15f && g.Fact("hall.bowl") == ""); pace = .055f; Is("once more", Walk((30, 3.7f)) && Use("again") && Walk((38, 7.7f)) && Use("pour")); Wait(1500); Is("now it stays", g.Fact("hall.bowl") == "full" && MantisProject.Mountain.Hall.Water(g).Bowl == 1); Is("and nobody needs more", Walk((30, 3.7f)) && Use("again") && Walk((38, 7.7f)) && !Can("pour")); Is("lay it back", Walk((30, 3.7f)) && Use("back"));
    Is("the dog lies beside the seat", g.Dog.Lies); Is("sit down", Walk((32, 7.6f), (34, 9.2f)) && Use("sit") && g.Hunter.Seated && g.Fact("hall.sat") == "1"); Wait(200); Is("it stays so", g.Hunter.Seated); for (int i = 0; i < 5; i++) g.StepCommand(new(MoveY: 1)); Is("stand up", !g.Hunter.Seated); Wait(20);
    foreach (int seat in (int[])[80, 120, 160, 200, 240, 280, 320]) Is($"the seat at {seat}", Walk((seat - 20, 5.5f), (seat - 9, 7.2f), (seat - 20, 5.5f))); Is("nobody walks through a pillar", Exact.Far(Ground.Walk(MantisProject.Mountain.Hall.On(4, 0, 10), MantisProject.Mountain.Hall.On(3.97f, 0, 10.9f) - MantisProject.Mountain.Hall.On(4, 0, 10), .34f), MantisProject.Mountain.Hall.On(3.97f, 0, 10.9f)) > .3f);
    Is("the crater is deep", Ground.Height(-787, 90) < Ground.Height(-774, 150) - 35); Console.WriteLine(wrong == 0 ? "all of it works" : $"{wrong} mistakes"); return wrong;
}
if (args is ["wedding"])
{
    // rounds.cs -- wedding: when a shower ends by day on the roads of the wet coast, do the foxes find a way, do they go when nobody comes close, and are they gone when somebody does?
    int wrong = 0; void Is(string what, bool so) { Console.WriteLine($"{(so ? "yes" : "NO ")} {what}"); if (!so) wrong++; }
    ProjectGame At(Vector3 p, double yaw) { var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{p.X:0.0},{p.Z:0.0},{yaw:0}@15.6@moon.night=6") }; g.Reset(); for (int i = 0; i < 900 && g.Stage != Stage.Play; i++) g.StepCommand(i % 60 == 0 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); return g; }
    var spots = Isle.Beds.SelectMany(b => b.Where((p, i) => i % 9 == 4)).Where(p => Isle.At(p) == Region.Rain && Isle.At(p) != Region.Dark).ToArray(); int went = 0; Vector3 good = default; var from = new List<int>();
    Console.WriteLine($"{spots.Length} places on the roads"); for (int k = 0; k < spots.Length; k++)
    {
        var g = At(spots[k], k * 137 % 360); int t = 0; for (; t < 9000 && !MantisProject.Skies.Wedding.Of(g).Goes; t++) g.StepCommand(default); if (t >= 9000) continue; went++; from.Add(t); if (good == default) good = spots[k];
        float near = 99; for (int i = 0; i < 60 * 40; i++) { g.StepCommand(default); if (MantisProject.Skies.Wedding.Of(g) is { Goes: true } n && n.Middle != default) near = MathF.Min(near, Exact.Far(n.Middle, g.Hunter.Feet)); } Console.WriteLine($"{spots[k]:0} after {t / 60} s, the bride comes as near as {near:0} m");
    }
    Is($"in most places they find a way: {went} of {spots.Length}", went * 2 > spots.Length); if (went == 0) return 1; Is($"while the sun is out, {from.Min() / 60} to {from.Max() / 60} s after 15:36", from.Min() > 60);
    var w = At(good, 0); while (!MantisProject.Skies.Wedding.Of(w).Goes) w.StepCommand(default); int last = 0; while (MantisProject.Skies.Wedding.Of(w).Goes && last++ < 9000) { var to = MantisProject.Skies.Wedding.Of(w).Middle - w.Hunter.Eyes; if (MantisProject.Skies.Wedding.Of(w).Middle != default) w.Hunter.Yaw = w.Hunter.YawBefore = Math.Atan2(-to.X, -to.Z); w.StepCommand(default); }
    Is($"whoever stands and looks sees them pass, {last / 60} s: {w.Fact("wedding")}", w.Fact("wedding") == "seen"); string day = w.Fact("wedding.day"); for (int i = 0; i < 6000; i++) w.StepCommand(default); Is("and not again on this day", !MantisProject.Skies.Wedding.Of(w).Goes && w.Fact("wedding.day") == day);
    w = At(good, 0); while (MantisProject.Skies.Wedding.Of(w).Middle == default) w.StepCommand(default); int ran = 0; while (MantisProject.Skies.Wedding.Of(w).Goes && ran++ < 6000) { var to = MantisProject.Skies.Wedding.Of(w).Middle - w.Hunter.Feet; if (MantisProject.Skies.Wedding.Of(w).Middle != default) { w.Hunter.FeetBefore = w.Hunter.Feet; w.Hunter.Feet = Ground.Walk(w.Hunter.Feet, Exact.Scale(Exact.Unit(Exact.Flat(to)), .08f), .34f); } w.StepCommand(default); }
    Is($"whoever goes to them finds nobody, after {ran / 60} s: {w.Fact("wedding")}", w.Fact("wedding") == "startled" && ran < 2400); Console.WriteLine(wrong == 0 ? "all of it works" : $"{wrong} mistakes"); return wrong;
}
if (args is ["year"])
{
    // rounds.cs -- year: does every great hunt move the season on? It plays each ending of each contract with the buttons of a person, sings with the choir, and waits for the hour in which the season changes.
    int wrong = 0; var gate = new object(); void Is(string what, bool so) { lock (gate) { Console.WriteLine($"{(so ? "yes" : "NO ")} {what}"); if (!so) wrong++; } }
    string[] verdicts = ["killed", "bound", "settled"]; var ends = MantisProject.Skies.Year.Ends;
    foreach (var place in Isle.Places.Where(p => p.Kind == "great" && p.Id != MantisProject.Skies.Year.Outside)) Is($"{place.Id} has an end that counts", ends.Any(e => e.Place == place.Id));
    foreach (var hunt in MantisProject.Hunt.All.Where(h => h.Where.Kind == "great" && h.Where.Id != MantisProject.Skies.Year.Outside)) Is($"the contract {hunt.Id} in {hunt.Where.Id} counts", ends.Any(e => e.Place == hunt.Where.Id && e.Fact == "hunt." + hunt.Id));
    // Nobody has made the fight in the hall of roots yet. When its contract comes, this line goes and the contract is played like the others.
    foreach (var e in ends.Where(e => e.Fact.StartsWith("hunt."))) Is($"there is a contract for {e.Fact}", MantisProject.Hunt.Of(e.Fact[5..])?.Where.Id == e.Place);
    // An hour later the new season is there, and the sun has its new height after the next night.
    void Turns(string what, ProjectGame g, int before)
    {
        Is($"{what}: counts {MantisProject.Skies.Year.Moved(g)} after {before}", MantisProject.Skies.Year.Moved(g) == before + 1); int most = 0, changed = 0; float jump = 0; var last = MantisProject.Skies.Air.Over(g, Isle.Of("momiji").At);
        for (int i = 0; i < MantisProject.Skies.Year.Takes + 60; i++) { g.StepCommand(default); if (g.Season != before && changed == 0) changed = i; most = Math.Max(most, g.Season); var now = MantisProject.Skies.Air.Over(g, Isle.Of("momiji").At); jump = MathF.Max(jump, MathF.Max(MathF.Abs(now.White - last.White), MathF.Max(MathF.Abs(now.Snow - last.Snow), MathF.Abs(now.Clouds - last.Clouds)))); last = now; }
        Is($"{what}: season {g.Season} since tick {changed}, snow lies in Momiji {last.White:F2}, largest step {jump:F4}", g.Season == before + 1 && most == g.Season && last.White > .5f && jump < .01f);
        g.Hour = 23; g.StepCommand(default); g.StepCommand(default); Is($"{what}: the sun follows at night", MantisProject.Skies.Year.Sun(g) == g.Season);
    }
    var work = new List<(string Id, string End)>(); foreach (var h in MantisProject.Hunt.All.Where(h => ends.Any(e => e.Fact == "hunt." + h.Id))) foreach (string end in verdicts) work.Add((h.Id, end));
    Parallel.ForEach(work.GroupBy(x => x.Id), new() { MaxDegreeOfParallelism = 4 }, contract =>
    {
        var left = contract.Select(x => x.End).ToHashSet();
        for (int seed = 1; seed < 60 && left.Count > 0; seed++)
        {
            ProjectGame game = null!; int before = -1; Pilot.Record(60 * 60 * 20, seed, .92f, contract: contract.Key, watch: (g, _) => { game = g; if (before < 0 && g.Fact("hunt." + contract.Key) != "") before = g.Season; });
            string how = game.Fact("hunt." + contract.Key); if (left.Remove(how)) Turns($"{contract.Key} {how}", game, before);
        }
        foreach (string end in left) Is($"{contract.Key} {end}: nobody came to this end", false);
    });
    {
        var g = new ProjectGame { Staged = "temple:see@16" }; g.Reset(); void Wait(Func<bool> until, int most) { for (int i = 0; i < most && !until(); i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 0 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); }
        bool Use(string id, bool go = true) { if (MantisProject.Coast.Choir.Handles(g).FirstOrDefault(h => h.Id == "temple." + id) is not { } h) return false; if (go) g.Hunter.Feet = g.Hunter.FeetBefore = Ground.On(h.At); h.Use(g); return true; }
        var choir = MantisProject.Coast.Choir.Of(g); Wait(() => g.Stage != Stage.Title && g.Tick > 400, 900); int before = g.Season; Is("temple: lift the board", Use("pull", false)); Wait(() => choir.Now == MantisProject.Coast.Choir.Tide.Out, 60 * 60); Is("temple: listen", Use("listen", false)); Is("temple: sit down", Use("sit", false));
        for (int i = 0; i < 60 * 120 && g.Fact("temple") == ""; i++) { if (choir.Lifts) Use("strike", false); g.StepCommand(default); } Is($"temple: sung with {choir.Missed} misses", g.Fact("temple") == "sung"); Turns("temple sung", g, before);
        g.Facts["temple"] = "awake"; Wait(() => false, 120); Is("whoever wakes it up afterwards does not turn the year back", MantisProject.Skies.Year.Moved(g) == before + 1);
        foreach (var (at, month) in new[] { ("castle", 2), ("monastery", 3), ("roots", 4) }) { var e = ends.First(e => e.Place == at); g.Facts[e.Fact] = e.Words[0]; g.StepCommand(default); Is($"{at} is the end number {month}", MantisProject.Skies.Year.Moved(g) == month); g.Hour = (g.Hour + 8) % 24; g.StepCommand(default); Is($"whoever sleeps wakes up in season {g.Season}", g.Season == month); }
        Is("after four of them it is autumn again in Momiji", MantisProject.Skies.Year.At(g, Region.Red) == Region.Red);
        // The stories that live on the snow and on the rain keep them until they are over.
        g.Facts.Remove("season.roots"); g.Facts.Remove("hunt.roots"); g.Hour = 9; g.StepCommand(default); g.Hour = 16; g.StepCommand(default); Is($"the pass keeps its snow for the fox and the woman, and the coast its rain, while Momiji has {MantisProject.Skies.Year.At(g, Region.Red)}", MantisProject.Skies.Year.At(g, Region.Shut) == Region.Shut && MantisProject.Skies.Year.At(g, Region.Rain) == Region.Rain && MantisProject.Skies.Year.At(g, Region.Red) == Region.Rain);
        g.Facts["fox.end"] = "settled"; g.Facts["hunt.water"] = "settled"; g.Facts["nozuchi"] = "heard"; Wait(() => false, MantisProject.Skies.Year.Takes + 20); Is("then they follow the others", MantisProject.Skies.Year.At(g, Region.Shut) == Region.Red && MantisProject.Skies.Year.At(g, Region.Rain) == Region.White);
    }
    Console.WriteLine(wrong == 0 ? "the year turns" : $"{wrong} mistakes"); return wrong;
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
// Into the two rooms of Yunomori and out again, and how fast the cold comes and goes.
if (args is ["yunomori"])
{
    int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    var (bath, hut) = (MantisProject.Pass.Rooms.All[0], MantisProject.Pass.Rooms.All[1]);
    bool Goes(params Vector3[] way)
    {
        var p = Ground.On(way[0]);
        foreach (var to in way.Skip(1)) { int n = 0; while (Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .25f && n++ < 900) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); if (n >= 900 || MathF.Abs(p.Y - to.Y) > .25f) { Console.WriteLine($"stuck at {p:F2} on the way to {to:F2}"); return false; } }
        return true;
    }
    float d = -.91f * 1.5f, e = -.91f * 1.5f; Vector3[] into = [bath.On(d, .0f, 8), bath.On(d, .30f, 3.0f), bath.On(d, .60f, 1.4f), bath.On(-2.5f, .60f, 1.0f)];
    Is("into the bath", Goes(into)); Is("and out", Goes([.. into.Reverse()]));
    foreach (float x in (float[])[-3.2f, -2.7f, -2.3f, -1.9f, -1.4f, -.9f, -.5f, .5f]) if (Goes(hut.On(x, 0, 5), hut.On(x, .30f, hut.Room.Z - .4f))) { e = x; break; }
    Vector3[] home = [hut.On(e, 0, 5), hut.On(e, .30f, hut.Room.Z - .4f), hut.On(e, .60f, .6f)]; Is($"into the hut of the fishers at {e}", Goes(home)); Is("and out", Goes([.. home.Reverse()]));
    ProjectGame Stands(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); return g; }
    float After(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); return MantisProject.Pass.Cold.Hands(g); }
    var snow = Stands("at:-1380,-330,0@13"); float half = After(snow, 60 * 300), all = After(snow, 60 * 500); Is($"five minutes in the snow {half:F2}, thirteen {all:F2}, health {snow.Hunter.Health:F0}", half is > .3f and < .8f && all > .95f && snow.Hunter.Health >= 100);
    snow.Hunter.Feet = snow.Hunter.FeetBefore = hut.On(e, .60f, .6f); float warm = After(snow, 60 * 12); Is($"twelve seconds at the fire {warm:F2}", warm < .05f);
    Is("no cold in the autumn", After(Stands("place:momiji@13"), 60 * 60) == 0); return bad;
}
// Two houses somebody has left open: the room of Kume and the house of the capes. Does one get in, and does what the hands do there have its end?
if (args is ["two-houses"])
{
    var g = new ProjectGame(); g.Reset(); int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; }
    void Step(int n) { for (int i = 0; i < n; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); }
    void Put(Vector3 at, Vector3 to) { g.Hunter.Feet = g.Hunter.FeetBefore = at; var d = to - at; g.Hunter.Yaw = Math.Atan2(-d.X, -d.Z); }
    Handle? Hand(string named) => MantisProject.Sites.All.Handles(g).Concat(Isle.Of("tokowa").Plan.Handles.Where(h => h.When?.Invoke(g) != false)).FirstOrDefault(h => h.Id == named);
    // walking as feet do
    Vector3 Walks(Vector3 p, Vector3 to, int most = 900) { for (int i = 0; i < most && Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .12f; i++) { p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); } return p; }
    foreach (var (home, door, far, inn) in ((MantisProject.Homes.Homestead, Vector3, Vector3, Vector3)[])[(MantisProject.Homes.Capes.Home, new(.62f, 0, 3.9f), new(.62f, 0, 9.5f), new(.62f, 0, 1.2f)), (MantisProject.White.Kume.Room.Home, new(-2.2f, 0, 2.7f), new(-2.2f, 0, 5), new(-2.2f, 0, .2f))])
    {
        var a = Walks(Ground.On(home.On(far.X, 0, far.Z)), home.On(door.X, 0, door.Z)); Is($"to the door {Exact.Far(Exact.Flat(a), Exact.Flat(home.On(door.X, 0, door.Z))):0.00}", Exact.Far(Exact.Flat(a), Exact.Flat(home.On(door.X, 0, door.Z))) < .3f);
        var b = Walks(a, home.On(inn.X, 0, inn.Z)); Is($"into the room {Exact.Far(Exact.Flat(b), Exact.Flat(home.On(inn.X, 0, inn.Z))):0.00} y {b.Y - home.On(0, 0, 0).Y:0.00}", Exact.Far(Exact.Flat(b), Exact.Flat(home.On(inn.X, 0, inn.Z))) < .3f);
        if (home != MantisProject.Homes.Capes.Home) { var c = Walks(b, home.On(-.45f, 0, .3f)); Is($"onto the boards y {c.Y - home.On(0, 0, 0).Y:0.00}", c.Y - home.On(0, 0, 0).Y > .6f); foreach (var (x, z) in new[] { (1.9f, 1.3f), (2.1f, .6f), (-.5f, -1.3f) }) { var d = Walks(c, home.On(x, 0, z)); Is($"  reaches {x} {z}", Exact.Far(Exact.Flat(d), Exact.Flat(home.On(x, 0, z))) < .3f); } }
        else { foreach (var (x, z) in new[] { (-.9f, .9f), (.9f, .2f), (.9f, -.6f), (-.95f, -1.2f) }) { var d = Walks(b, home.On(x, 0, z)); Is($"  reaches {x} {z}", Exact.Far(Exact.Flat(d), Exact.Flat(home.On(x, 0, z))) < .4f); } }
    }
    g.Hour = 11; var K = MantisProject.White.Kume.Room; g.Staged = "kume:in@11"; g.Reset(); Step(150); Is("the door stands open by day " + MantisProject.White.Tokowa.Opened(g), MantisProject.White.Tokowa.Hers(g) > .9f);
    foreach (string one in new[] { "kume.bowl", "kume.jars", "kume.quilt" }) Is(one + " " + Hand(one)?.Text, Hand(one) != null); Hand("kume.bowl")!.Use(g); Is("carries", MantisProject.White.Kume.Carries(g)); var cord = Hand("kume.set")!.At; Put(Ground.On(cord + new Vector3(.4f, 0, 1.2f)), cord); Step(3); Hand("kume.set")!.Use(g); Is("set", g.Fact("kume.bowl") == "set"); Is("nothing yet", Hand("kume.look") == null);
    Put(Ground.On(cord + new Vector3(10, 0, 50)), cord); g.Hour = 23.2f; Step(70); Is("eaten in the night", g.Fact("kume.bowl") == "eaten"); g.Hour = 20; Put(Ground.On(cord + new Vector3(.4f, 0, 1.2f)), cord); Step(5); Is("her door stays open in the evening " + MantisProject.White.Tokowa.Opened(g), MantisProject.White.Tokowa.Opened(g) > .9f); Hand("kume.look")!.Use(g); Is("seen", g.Fact("kume.bowl") == "seen");
    g.Staged = "capes:door@13"; g.Reset(); Step(150); Is("one sees a hand at the door " + Hand("capes.open")?.Text, Hand("capes.open") != null); Hand("capes.open")!.Use(g); g.Staged = "capes:in@13"; g.Reset(); Step(150); foreach (string one in new[] { "capes.take", "capes.tags", "capes.hollow" }) Is(one, Hand(one) != null);
    Hand("capes.take")!.Use(g); Is("worn", MantisProject.Homes.Capes.Worn(g)); Is("gives", Hand("capes.give") != null); Hand("capes.give")!.Use(g); Put(Ground.On(MantisProject.Homes.Capes.Home.On(0, 0, 60)), MantisProject.Homes.Capes.Home.At); Step(70); Is("gone", g.Fact("capes.cape") == "gone"); Put(MantisProject.Homes.Capes.Home.On(.6f, .14f, .2f), MantisProject.Homes.Capes.Home.At); g.Hunter.Health = 50; Step(20); Hand("capes.nuts")!.Use(g); Is("whole again", g.Hunter.Health == 100 && Hand("capes.nuts") == null && Hand("capes.hollow") != null);
    Is("warm by the fire", MantisProject.Pass.Cold.Warm(g)); Console.WriteLine($"{bad} wrong");
    return bad;
}
// Tokowa on foot: into the open room, the mirror round and back, over the cord, past everything one can look at, and where everybody is at each hour.
if (args is ["tokowa"])
{
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var o = Isle.Of("tokowa").At; Vector3 At(float x, float z) => Ground.On(o + new Vector3(x, 0, z));
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); }
    bool Goes(params Vector3[] way) { var p = Ground.On(way[0]); foreach (var to in way.Skip(1)) { int n = 0; while (Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .25f && n++ < 1500) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); if (n >= 1500) { Console.WriteLine($"stuck at {p - o:F2} on the way to {to - o:F2}"); return false; } } return true; }
    var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{o.X - 15.4f},{o.Z + 2.2f},270@10") }; g.Reset(); Step(g, 200); Handle? Hand(string id) => MantisProject.White.Neighbours.Handles(g).FirstOrDefault(h => h.Id == id);
    Is($"the mirror is in reach, {Hand("tokowa.mirror")?.Text}", Hand("tokowa.mirror") is { } h && Vector3.Distance(h.At, g.Hunter.Eyes) < h.Reach + .6f); Hand("tokowa.mirror")!.Use(g); Step(g, 100); Is("she looks out of it", MantisProject.White.Glass.Shows(g) && g.Fact("tokowa.saw") == "1"); Hand("talk.sen")!.Use(g); Is(g.Voice, g.Voice != "");
    g.Hunter.Feet = g.Hunter.FeetBefore = At(0, 20); Step(g, 400); Is("Sen has turned it back", !MantisProject.White.Glass.Shows(g)); g.Hunter.Feet = g.Hunter.FeetBefore = At(-14, -41); Step(g, 5); g.Hunter.Feet = g.Hunter.FeetBefore = At(-14.6f, -44.5f); Step(g, 5); Is("the bells ring when one steps over the cord", MantisProject.White.Cords.Rang(g).Since < 12);
    Is("in by the north road and out by the others", Goes(At(-18, -56), At(-14, -42), At(-2, -5), At(1, 0), At(48, 6.2f)) && Goes(At(1, 0), At(38, 32))); foreach (string who in MantisProject.White.Tokowa.Folk_) Is($"one gets to {who}", Goes(At(1, -1), At(-4, -5), At(-12, -4), MantisProject.White.Neighbours.Handles(g).First(x => x.Id == "talk." + who).At is var m ? who is "sen" ? At(-15.6f, 3) : who is "umeno" ? At(7.6f, -15) : who is "kyubei" ? At(-18.5f, -13) : Ground.On(m) + new Vector3(1.2f, 0, 0) : default));
    return bad;
}
// The doll bridge on foot: over it and back, down to the water and up again, the coat on the doll or beside it, and the head that turns behind one's back.
if (args is ["travellers"])
{
    // Everybody on the roads by day: no way leads through a wall, everybody arrives before dark, and each of them gets round somebody who stands in the way.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); }
    foreach (var a in Travellers.All)
    {
        Vector3? was = null; var stuck = new List<string>(); foreach (float side in (float[])[.75f, -.75f]) { was = null; for (float s = 0; s <= a.Length; s += .4f) { var at = a.On(s) + Exact.Scale(Exact.Right(a.Way(s)), side); was = was is { } last ? Ground.Walk(last, Exact.Flat(at - last), .28f) : Ground.On(at); if (Exact.Far(was.Value, at) > 1.4f) { stuck.Add($"{s:F0} m, {at.X:F0} {at.Z:F0}, off {side}"); was = Ground.On(at); } } }
        Is($"{a.Id}: {a.Length:F0} m, leaves at {a.Leaves:F1}, is there at {a.Arrives:F1}{(stuck.Count > 0 ? ", stuck at " + string.Join("; ", stuck.Take(6)) : "")}", stuck.Count == 0 && a.Arrives < (a.Id == "matahachi" ? 16.3f : a.Plain ? 21 : a.Id == "sakubei" ? 20 : 18.6f));
    }
    foreach (var (who, hour) in new[] { ("tazu", 9.5f), ("kinu", 9f), ("doan", 8.5f), ("matahachi", 10f), ("sakubei", 15.5f), ("oyuki", 13.4f), ("jiro", 9.5f), ("woodman", 11f), ("palmer", 13f), ("goatgirl", 10f), ("oilman", 10f), ("midwife", 17.5f), ("burner", 11f) }) foreach (string day in (string[])["even", "odd"])
    {
        if (day == "odd" && who is "matahachi" or "sakubei" or "oyuki" or "woodman" or "goatgirl" or "oilman" or "midwife" && day == "odd") continue; var g = new ProjectGame { Staged = FormattableString.Invariant($"travellers:{who}:{day}{(who == "jiro" ? ":home" : "")}@{hour}") }; g.Reset(); Step(g, 40); var one = Travellers.Of(g, who); if (!one.There) { Is($"{who} {day} is there", false); continue; }
        // Stand in the middle of the way, and stay there.
        var way = Exact.Unit(Exact.Flat(one.Feet - one.Was)); g.Hunter.Feet = g.Hunter.FeetBefore = Ground.On(one.Way.On(one.S + (one.Back ? -6 : 6))); var from = one.Feet; float close = 99; int n = 0; while (n++ < 60 * 25 && Exact.Dot(Exact.Flat(one.Feet - g.Hunter.Feet), one.Way.Way(one.S)) * (one.Back ? -1 : 1) < 3) { Step(g, 1); close = MathF.Min(close, Exact.Far(one.Feet, g.Hunter.Feet)); }
        Is($"{who} {day} walks past in {n / 60f:F1} s, {close:F2} m away", n < 60 * 25 && close > .55f); float walked = Exact.Far(from, one.Feet) / (n / 60f); Is($"at {walked:F2} m in a second", walked > one.Way.Pace * .6f && walked < one.Way.Pace * 1.3f);
        if (who != "matahachi") { g.Hunter.Feet = g.Hunter.FeetBefore = one.Feet + Exact.Scale(one.Ahead, 1.5f); Step(g, 2); var hand = Travellers.Handles(g).FirstOrDefault(h => h.Id == "road." + who); Is($"{hand?.Text}", hand is { } h && Vector3.Distance(h.At, g.Hunter.Eyes) < h.Reach); hand?.Use(g); Console.WriteLine("    " + g.Voice); Step(g, 40); var stands = one.Feet; Step(g, 60); Is("and stands still for it", Exact.Far(stands, one.Feet) < .1f); }
        if (who == "doan") { float s = one.S; var said = new List<string>(); for (int i = 0; i < 60 * 60 && said.Count < 3; i++) { Step(g, 1); if (g.VoiceTicks > 0 && !said.Contains(g.Voice)) said.Add(g.Voice); } Is($"three lines: {string.Join(" / ", said)}", said.Count == 3); for (int i = 0; i < 60 * 60 && one.Goal >= 0; i++) Step(g, 1); Is($"back to the stone, {MathF.Abs(one.S - s):F0} m", one.Goal < 0 && MathF.Abs(one.S - s) is > .5f and < 41); }
        if (who == "kinu") { g.Hunter.Feet = g.Hunter.FeetBefore = one.Feet + Exact.Scale(one.Ahead, 1.2f); for (int i = 0; i < 900 && g.VoiceTicks > 0; i++) Step(g, 1); var hold = Travellers.Handles(g).FirstOrDefault(h => h.Id == "road.sleeve"); Is("“Hold still”", hold != null); hold?.Use(g); Step(g, 520); Is($"the sleeve is {g.Fact("sleeve")}: {g.Voice}", g.Fact("sleeve") == "red"); }
    }
    {
        // Quietly behind the two who count, for as long as it takes, and beside the runner for as long as one has breath.
        var g = new ProjectGame { Staged = "travellers:ine@8.5" }; g.Reset(); Step(g, 60); var ine = Travellers.Of(g, "ine"); for (int i = 0; i < 60 * 50 && g.Fact("ine.told") == ""; i++) { g.Hunter.FeetBefore = g.Hunter.Feet; g.Hunter.Feet = Ground.On(ine.Feet - Exact.Scale(ine.Ahead, 3)); Step(g, 1); } Is($"Ine says it: {g.Voice}", g.Fact("ine.told") == "1");
        g = new ProjectGame { Staged = "travellers:matahachi@10" }; g.Reset(); Step(g, 60); var post = Travellers.Of(g, "matahachi"); g.Hunter.Yaw = Math.Atan2(-post.Ahead.X, -post.Ahead.Z); for (int i = 0; i < 60 * 12 && !post.Said; i++) { g.Hunter.Yaw = Math.Atan2(-post.Ahead.X, -post.Ahead.Z); g.StepCommand(new(MoveY: 1, Held: Exact.Dot(Exact.Flat(post.Feet - g.Hunter.Feet), post.Ahead) > -.5f ? PlayerButtons.Sprint : 0)); } Is($"the runner says it: {g.Voice}", post.Said);
        // What is only true today.
        foreach (var (stage, says) in new[] { ("sakubei@18.4", "sakubei.last"), ("oyuki@14.7", "oyuki.hurries"), ("tazu@9.62", "tazu.sits"), ("kinu@13.5", "kinu.") })
        {
            g = new ProjectGame { Staged = "travellers:" + stage }; g.Reset(); Step(g, 60); g.Facts["said.kinu"] = "1"; string who = stage[..stage.IndexOf('@')]; var one = Travellers.Of(g, who); g.Hunter.Feet = g.Hunter.FeetBefore = one.Feet + Exact.Scale(one.Way.Way(one.S), 1.5f); g.Hunter.Yaw = who == "sakubei" ? Math.Atan2(one.Ahead.X, one.Ahead.Z) : 0; Step(g, 2);
            Travellers.Handles(g).FirstOrDefault(x => x.Id == "road." + who)?.Use(g); Is($"{stage}, who met {Travellers.Met(g, who) ?? "nobody"}: {g.Voice}", says == "kinu." ? g.Voice == Travellers.Words.Of("kinu.met") || g.Voice == Travellers.Words.Of("kinu.nobody") : g.Voice == Travellers.Words.Of(says));
        }
        foreach (float at in (float[])[9.6f, 10.4f, 11.5f, 12.5f, 14f]) { g = new ProjectGame { Staged = FormattableString.Invariant($"travellers:matahachi@{at}") }; g.Reset(); Step(g, 40); Console.WriteLine($"    at {at:F1} the runner has last met {Travellers.Met(g, "matahachi") ?? "nobody"}"); }
        // A night goes by, and everybody goes the other way.
        g = new ProjectGame { Staged = "travellers:tazu@9.5" }; g.Reset(); Step(g, 60); g.Hour = 23.9f; Step(g, 30); g.Hour = 5; Step(g, 30); Is($"the next day is {g.Fact("roads.day")}", g.Fact("roads.day") == "odd");
        var watch = System.Diagnostics.Stopwatch.StartNew(); g = new ProjectGame { Staged = "travellers:tazu@9.5" }; g.Reset(); Step(g, 60); watch.Restart(); for (int i = 0; i < 3000; i++) Travellers.Tick(g); Console.WriteLine($"a tick costs {watch.Elapsed.TotalMicroseconds / 3000:F1} microseconds");
    }
    Console.WriteLine(bad == 0 ? "all yes" : $"{bad} mistakes"); return bad;
}
if (args is ["dolls"])
{
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var o = Isle.Of("dolls").At; Vector3 At(float x, float z) => Ground.On(o + new Vector3(x, 0, z));
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); }
    (bool There, float High) Goes(params Vector3[] way) { var p = Ground.On(way[0]); float high = -99; foreach (var to in way.Skip(1)) { int n = 0; while (Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .25f && n++ < 1500) { p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); if (MathF.Abs(p.Z - o.Z) < 1) high = MathF.Max(high, p.Y); } if (n >= 1500) { Console.WriteLine($"stuck at {p - o:F2} on the way to {to - o:F2}"); return (false, high); } } return (true, high); }
    var over = Goes(At(0, 22), At(0, 0), At(0, -22)); Is($"over the bridge to the north, {over.High:F2} m high in the middle, the water at {MantisProject.White.Brook.Level(o.X, o.Z):F2}", over.There && over.High > MantisProject.White.Brook.Level(o.X, o.Z) + 2); var back = Goes(At(0, -22), At(0, 0), At(0, 22)); Is("and back", back.There && back.High > over.High - .1f);
    Is("nobody walks through the rail", !Goes(At(0, 22), At(0, 0) , At(6, 0)).There); Is("beside the bridge down to the water and up on the other side", Goes(At(9, 14), At(9, 0), At(9, -14)).There);
    foreach (bool worn in (bool[])[true, false])
    {
        var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{o.X},{o.Z + 24},0@10") }; g.Reset(); Step(g, 200); void Go(float x, float z) { g.Hunter.Feet = g.Hunter.FeetBefore = At(x, z); Step(g, 12); } Handle? Hand(string id) => MantisProject.White.Dolls.Handles(g).FirstOrDefault(h => h.Id == id);
        Go(1.6f, 9.6f); Is("the coat is in reach", Hand("dolls.take") is { } h && Vector3.Distance(h.At, g.Hunter.Eyes) < h.Reach); Hand("dolls.take")!.Use(g); g.Hunter.Feet = g.Hunter.FeetBefore = At(-.6f, -4.3f) with { Y = over.High }; Step(g, 40); Console.WriteLine($"stands at {g.Hunter.Feet - o:F2}"); foreach (string own in (string[])["dolls.wear", "dolls.lay"]) Is($"{Hand(own)?.Text}", Hand(own) is { } b && Vector3.Distance(b.At, g.Hunter.Eyes) < b.Reach);
        Hand(worn ? "dolls.wear" : "dolls.lay")!.Use(g); Step(g, 5); Is($"the coat is {g.Fact("dolls.coat")}: {g.Line}", g.Fact("dolls.coat") == (worn ? "worn" : "laid") && !MantisProject.White.Dolls.Handles(g).Any() && g.Line != "" == worn); Is("on the bridge it still looks at the water", g.Fact("dolls.turned") == ""); Go(0, -30); Is("from the other side it looks back", g.Fact("dolls.turned") == "1" && g.Fact("dolls.from") == "s");
    }
    return bad;
}
// The night of the guest who asks for cold water, by three kinds of players: nobody holds his breath (.2), somebody only holds it (.5), it is bait (.9). From the search on (signs) or only the fight.
// The lord's hall behind it, before the hunt: every way between the posts, each basin, and what can be read and heard.
if (args is ["hall"])
{
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var o = MantisProject.Pass.Castle.Hall; Vector3 At(float x, float z) => o + new Vector3(x, 0, z);
    void Goes(string what, params Vector3[] way) { var p = way[0]; foreach (var to in way.Skip(1)) { int n = 0; while (Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .25f && n++ < 2500) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); if (n >= 2500) { Is($"{what}: stuck at {p - o:F2} on the way to {to - o:F2}", false); return; } } Is($"{what}, at height {p.Y - o.Y:F2}", MathF.Abs(p.Y - o.Y) < .05f); }
    Goes("up the middle", At(0, 15), At(0, -9)); Goes("behind the posts and round all of it", At(0, 11), At(-10, 11), At(-10, -14.5f), At(-6, -15.5f), At(-5.4f, -8), At(5.4f, -8), At(6, -15), At(10.5f, -14), At(10, 11), At(0, 11)); foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 4; i++) Goes($"between two posts, {s} {i}", At(s * 4, -10.2f + 6.8f * i + 1.4f), At(s * 10, -10.2f + 6.8f * i + 1.4f));
    var g = new ProjectGame { Staged = "place:castle@12" }; g.Reset(); for (int i = 0; i < 100; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default);
    void Use(string id, Vector3 from) { g.Hunter.Feet = g.Hunter.FeetBefore = from; for (int i = 0; i < 3; i++) g.StepCommand(default); var h = MantisProject.Pass.Castle.Handles(g).FirstOrDefault(h => h.Id == id); float far = h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes); Is($"{id} from {far:0.0} m: {h?.Text}", h != null && far < h.Reach); if (h == null) return; h.Use(g); for (int i = 0; i < 90; i++) g.StepCommand(default); if (g.LineTicks > 0) Console.WriteLine("    " + g.Line); }
    var basins = MantisProject.Pass.Castle.Basins; for (int i = 0; i < basins.Length; i++) Use("castle.basin" + i, o + basins[i] + new Vector3(basins[i].X < 0 ? 1.1f : -1.1f, 0, 0)); Is("all of them burn", g.Fact("castle.fires").Length == 6); Use("castle.letter", At(2.9f, -11.2f)); Use("castle.small", At(11.7f, -11)); Use("castle.small", At(11.7f, -11));
    Console.WriteLine($"{bad} mistakes"); return bad;
}
// The castle in the ice on foot: over the dam, through the gate, to each of the four and up to the door. What one takes out of the air, and who sits at the fire afterwards.
if (args is ["castle"])
{
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } string said = ""; var o = Isle.Of("castle").At; Vector3 At(float x, float z) => Ground.On(o + new Vector3(x, 0, z));
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); string now = (g.VoiceTicks > 0 ? g.Voice : "") + (g.LineTicks > 0 ? " / " + g.Line : ""); if (now != said && now != "") Console.WriteLine($"    {g.Tick / 60f,6:0.0} s {now}"); said = now; } }
    Vector3 Goes(string what, params Vector3[] way) { var p = Ground.On(way[0]); foreach (var to in way.Skip(1)) { int n = 0; while (Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .25f && n++ < 2500) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); if (n >= 2500) { Is($"{what}: stuck at {p - o:F2} on the way to {to - o:F2}", false); return p; } } Is($"{what}, at height {p.Y:F1}", true); return p; }
    void Use(ProjectGame g, string id, Vector3 from) { g.Hunter.Feet = g.Hunter.FeetBefore = from; Step(g, 3); var h = MantisProject.Pass.Castle.Handles(g).FirstOrDefault(h => h.Id == id); float far = h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes); Is($"{id} from {far:0.0} m: {h?.Text}", h != null && far < h.Reach); if (h == null) return; h.Use(g); Step(g, 90); }
    Vector3 gate = At(-29, 16.9f); Goes("over the dam and through the gate", At(-64, -5), At(-52, 15), At(-44, 16), At(-37, 16.9f), gate); var captain = Goes("to the captain", gate, At(-24, 16.2f), At(-18.6f, 12.4f)); var man = Goes("to the two", captain, At(-12.5f, 17.0f), At(-9.0f, 17.0f)); var carrier = Goes("to the one who carries", captain, At(-14.5f, 11), At(-11.8f, 5.6f)); var door = Goes("up to the door", carrier, At(-6, 6.6f), At(-1.5f, 4.2f), At(1.5f, 7.2f), At(4, 5.4f), At(4, .65f)); Is("the door is four metres over the road", door.Y > 36); Goes("round the keep", carrier, At(-18, 0), At(-24, -20), At(-20, -41), At(4, -41.6f), At(26, -40), At(28, -10), At(26, 12), At(24, 30), At(-20, 31), gate); Goes("over the ice of the moat and up again", At(-53, 0), At(-44, -10), At(-53, -4));
    foreach (string way in (string[])["nothing", "spear", "all"])
    {
        Console.WriteLine($"-- {way}"); var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{gate.X:0.0},{gate.Z:0.0},90@12") }; g.Reset(); Step(g, 150); Is("one hears that nobody has fallen", g.Fact("castle.met") != ""); if (way == "nothing") { Step(g, 900); Is("they breathe", g.Fact("castle.breath") != ""); Use(g, "castle.door", door); }
        if (way != "nothing") { Use(g, "castle.spear", man); Is("one can see the knife now", MantisProject.Pass.Castle.Handles(g).Any(h => h.Id == "castle.look")); } if (way == "all") { Use(g, "castle.look", man); Use(g, "castle.knife", man); Use(g, "castle.arrow", captain); Use(g, "castle.stone", carrier); }
        Console.WriteLine("    " + MantisProject.Pass.Castle.Thought(g)); g.Facts["castle.end"] = "thaw"; g.Hunter.Feet = g.Hunter.FeetBefore = At(-10.5f, 17.6f); Step(g, 5); var left = MantisProject.Pass.Castle.Handles(g).ToArray(); int fire = left.Count(h => h.Id.StartsWith("talk.")); Is($"{fire} at the fire, {left.Length - fire} under mats", fire == way switch { "all" => 4, _ => 1 } && left.Length == 4); foreach (var h in left) for (int i = 0; i < 2; i++) { h.Use(g); Step(g, 330); } Console.WriteLine("    " + MantisProject.Pass.Castle.Thought(g));
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
// The hall of roots on foot: down into the hill, round the pillars, through both side ways, into the grave and out of it. Then one asks for something, or cuts it; the gaps grow shut; and at the end the grave is full.
if (args is ["roots"])
{
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } string said = ""; var o = MantisProject.Pass.Roots.Middle; Vector3 At(float x, float z) => Ground.On(o + new Vector3(x, 0, z));
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); string now = (g.VoiceTicks > 0 ? g.Voice : "") + (g.LineTicks > 0 ? " / " + g.Line : ""); if (now != said && now != "") Console.WriteLine($"    {g.Tick / 60f,6:0.0} s {now}"); said = now; } }
    Vector3 Goes(string what, params Vector3[] way) { var p = way[0]; foreach (var to in way.Skip(1)) { int n = 0; while (Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .25f && n++ < 2500) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); if (n >= 2500) { Is($"{what}: stuck at {p - o:F2} on the way to {to - o:F2}", false); return p; } } Is($"{what}, at height {p.Y - o.Y:F1}", true); return p; }
    ProjectGame New(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); Step(g, 150); return g; }
    void Use(ProjectGame g, string id, Vector3 from) { g.Hunter.Feet = g.Hunter.FeetBefore = from; Step(g, 3); var h = MantisProject.Pass.Roots.Handles(g).FirstOrDefault(h => h.Id == id); float far = h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes); Is($"{id} from {far:0.0} m: {h?.Text}", h != null && far < h.Reach); if (h == null) return; h.Use(g); Step(g, 90); }
    var hall = Goes("down into the hall", At(-30, 1), At(-19, 3.6f), At(-16.2f, 6.2f), At(-12.6f, 9.6f), At(-8, 12.3f), At(-3.4f, 13.4f), At(-.5f, 11.8f), At(0, 9.2f), At(0, 6.4f)); Is("it is under the ground", hall.Y - o.Y < .6f);
    var east = Goes("through the east way", hall, At(8.2f, 5), At(9.2f, 4.6f), At(12.9f, 3.7f), At(14.4f, 0), At(12.9f, -3.5f), At(9.2f, -4.4f), At(3.4f, -6.4f)); var hollow = Goes("into the hollow", east, At(0, -7), At(0, -9.5f)); Goes("through the west way", hollow, At(0, -7), At(-3.4f, -6.4f), At(-9.0f, -4.6f)); Goes("round the grave and out again", hollow, At(0, -6.6f), At(-4, -2), At(-4, 3), hall, At(0, 9.2f), At(-3.4f, 13.4f), At(-12.6f, 9.6f), At(-19, 3.6f), At(-30, 1));
    { var g = New("roots:hall@12"); g.Hunter.Feet = g.Hunter.FeetBefore = o + new Vector3(0, -1.28f, -.5f); Step(g, 10); g.Hunter.Yaw = Math.PI; Step(g, 260, new(MoveY: 1)); var p = g.Hunter.Feet - o; Is($"one walks out of the grave: {p:F2}", p.Z > 2 && p.Y > -.2f); }
    foreach (string way in (string[])["asks", "cuts"])
    {
        Console.WriteLine($"-- {way}"); var g = New("roots:hall@12"); Use(g, "roots.names", At(.3f, -1.75f + -2.2f)); Use(g, "roots.spade", At(-3.2f, 1.6f)); Use(g, "roots.bowls", At(-1.0f, -3.9f)); foreach (var mark in (string[])["roots.marks", "roots.small"]) { var tooth = MantisProject.Pass.Roots.Handles(g).First(h => h.Id == mark).At; var from = At((tooth - o).X * .80f, (tooth - o).Z * .80f); Use(g, mark, from); }
        var was = MantisProject.Pass.Roots.Of(g).Shoots.Select(s => s.Long).ToArray();
        if (way == "asks") { Use(g, "roots.ask", At(.35f, -3.9f)); g.Hunter.Yaw = 0; Step(g, 400); Is("nothing comes while one looks", g.Fact("roots.gave") == ""); g.Hunter.Yaw = Math.PI; Step(g, 400); Is("it comes when one looks away", g.Fact("roots.gave") == "1"); Use(g, "roots.take", At(.35f, -3.9f)); } else { Use(g, "roots.cut", At(1.4f, -4.0f)); Is("one cannot ask any more", !MantisProject.Pass.Roots.Handles(g).Any(h => h.Id == "roots.ask")); Step(g, 500); }
        var grown = MantisProject.Pass.Roots.Of(g).Shoots; Is($"{was.Select((l, i) => grown[i].Long > l + .1f).Count(b => b)} of {was.Length} have grown", was.Select((l, i) => grown[i].Long > l + .1f).Any(b => b)); Console.WriteLine("    " + MantisProject.Pass.Roots.Thought(g));
        for (int k = 0; k < MantisProject.Pass.Roots.Gaps.Length; k++) { var (a, b) = MantisProject.Pass.Roots.Gaps[k]; Vector3 A = MantisProject.Pass.Roots.Pillars[a] with { Y = 0 }, B = MantisProject.Pass.Roots.Pillars[b] with { Y = 0 }, mid = (A + B) / 2, out_ = Exact.Unit(new Vector3(-(B - A).Z, 0, (B - A).X)); if (Vector3.Dot(out_, mid) < 0) out_ = -out_; float Through(float by) { MantisProject.Pass.Roots.Of(g).Shut[k] = by; var from = At((mid - out_ * 1.2f).X, (mid - out_ * 1.2f).Z); g.Hunter.Feet = g.Hunter.FeetBefore = from; Step(g, 2); g.Hunter.Yaw = Math.Atan2(-out_.X, -out_.Z); Step(g, 100, new(MoveY: 1)); return Vector3.Dot(Exact.Flat(g.Hunter.Feet - from), out_); } float open = Through(0), shut = Through(1); Is($"gap {k}: open {open:0.0} m, shut {shut:0.0} m", open > 1.7f && shut < 1.2f); MantisProject.Pass.Roots.Of(g).Shut[k] = 0; }
        g.Facts["hunt.roots"] = "killed"; g.Facts["roots.grave"] = "closed"; g.Hunter.Feet = g.Hunter.FeetBefore = At(0, 5); g.Hunter.Yaw = 0; Step(g, 200, new(MoveY: 1)); var e = g.Hunter.Feet - o; Is($"nobody walks over the grave: {e:F1}", !(Math.Abs(e.X) < 1 && Math.Abs(e.Z) < 1.6f)); Use(g, "roots.spade", At(-3.2f, 1.6f)); Console.WriteLine("    " + MantisProject.Pass.Roots.Thought(g));
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["wayside"])
{
    // The three small things on the winter roads: the snow people turn only where nobody looks, the shoes walk behind one, and somebody lays a stone on yours.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var (row, rack, heap) = MantisProject.Pass.Wayside.Places;
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); }
    void Use(ProjectGame g, string id) { var h = MantisProject.Pass.Wayside.Handles(g).FirstOrDefault(h => h.Id == id); float far = h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes); Is($"{id} from {far:0.0} m: {h?.Text}", h != null && far < h.Reach); h?.Use(g); Step(g, 40); if (g.LineTicks > 0) Console.WriteLine("    " + g.Line); }
    void Put(ProjectGame g, Vector3 at, Vector3 to) { g.Hunter.Place(Ground.On(at), Exact.Unit(Exact.Flat(to - at))); Step(g, 5); }
    var g = new ProjectGame { Staged = "wayside:snow@10" }; g.Reset(); Step(g, 150); for (int k = 0; k < 9; k++) Console.WriteLine($"    {k}: {row[k]:F1}"); var road = MantisProject.Hounds.Roadside.On(4, MantisProject.Hounds.Roadside.Along(4, row[4]).S);
    var before = MantisProject.Pass.Wayside.Turns(g).ToArray(); Put(g, g.Hunter.Feet, row[4]); Step(g, 60); Is("none moves while one looks", Enumerable.Range(1, 6).All(k => MantisProject.Pass.Wayside.Turns(g)[k] == before[k]));
    Put(g, road, road + (road - row[4])); Step(g, 60); var now = MantisProject.Pass.Wayside.Turns(g).ToArray(); Is("they have turned behind one's back", now[2] != before[2]); Is("the blind one has not", now[4] == before[4]); Put(g, Vector3.Lerp(road, row[4], .45f), row[4]); Use(g, "wayside.eyes"); Put(g, road, road + (road - row[4])); Step(g, 30); Is("now it looks too", MantisProject.Pass.Wayside.Turns(g)[4] != now[4]);
    Put(g, MantisProject.Hounds.Roadside.On(4, 1050), row[4]); Step(g, 30); Is("a hunter and a dog have joined them", g.Fact("wayside.snow") == "nine");
    float along = MantisProject.Hounds.Roadside.Along(8, rack).S; Put(g, MantisProject.Hounds.Roadside.On(8, along, -1.0f), rack); Use(g, "wayside.shoes"); var next = MantisProject.Hounds.Roadside.On(8, along + 5); Put(g, next, MantisProject.Hounds.Roadside.On(8, along + 9)); int heard = 0; for (int i = 0; i < 420; i++) { Step(g, 1, i < 300 ? new(MoveY: 1) : default); if (g.Told.Any(t => { var words = t.Split(' '); return words[0] == "step-behind"; })) heard++; } Is($"{heard} steps behind one in five seconds", heard is > 4 and < 24);
    Put(g, MantisProject.Hounds.Roadside.On(8, along, -1.0f), rack); Use(g, "wayside.back"); Is("nothing left to take", !MantisProject.Pass.Wayside.Handles(g).Any());
    float up = MantisProject.Hounds.Roadside.Along(8, heap).S; var by = MantisProject.Hounds.Roadside.On(8, up, 1.2f); Put(g, by, heap); Use(g, "wayside.stone"); Is("nothing happens while one stays", !MantisProject.Pass.Wayside.Handles(g).Any()); Put(g, MantisProject.Hounds.Roadside.On(8, up + 60), heap); Put(g, by, heap); Use(g, "wayside.touch");
    foreach (var (r, s0, s1) in ((int, float, float)[])[(4, 840, 965), (8, 550, 612), (8, 720, 782)]) { var p = MantisProject.Hounds.Roadside.On(r, s0, -1.4f); bool stuck = false; for (float s = s0; s < s1; s += .5f) { var to = MantisProject.Hounds.Roadside.On(r, s, -1.2f); for (int i = 0; i < 40 && Exact.Far(Exact.Flat(p), Exact.Flat(to)) > .1f; i++) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .05f), .34f); stuck |= Exact.Far(Exact.Flat(p), Exact.Flat(to)) > 1.5f; } Is($"one walks past on road {r}", !stuck); }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["thirdstep"])
{
    // The hall when its god is gone: they stop after the third step, go on when somebody claps, and are up the posts again when steel is drawn.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var hall = MantisProject.Great.Shrine.Middle;
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); }
    ProjectGame New(string s) { var g = new ProjectGame { Staged = "thirdstep:" + s }; g.Reset(); Step(g, 90); return g; } Handle? Hand(ProjectGame g) => MantisProject.Great.ThirdStep.Handles(g).FirstOrDefault();
    foreach (string way in (string[])["looks", "claps", "cuts", "early"])
    {
        Console.WriteLine($"-- {way}"); var g = New("killed@22"); if (way == "early") { MantisProject.Great.ThirdStep.Forget(g); g.Facts.Remove("orchard.left"); }
        Step(g, 400); var now = MantisProject.Great.ThirdStep.Is(g); if (way == "early") { Is("nobody comes in the night of the hunt itself", now.T < 0); continue; }
        Is($"they stand after the third step ({now.T})", now.Waits); if (way == "looks") { Step(g, 330); Is("and begin once more", MantisProject.Great.ThirdStep.Is(g).T > now.T); continue; }
        g.Hunter.Feet = g.Hunter.FeetBefore = Ground.On(hall + new Vector3(0, 0, -4.6f)); g.Hunter.Yaw = Math.PI; Step(g, 2); var h = Hand(g); Is($"one can clap from {(h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes)):0.0} m", h != null);
        if (way == "cuts") { Step(g, 1, new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire)); Step(g, 30); Is("they go", MantisProject.Great.ThirdStep.Is(g).Goes); Step(g, 400); Is("and stay away", MantisProject.Great.ThirdStep.Is(g).T < 0); continue; }
        h?.Use(g); Step(g, 400); now = MantisProject.Great.ThirdStep.Is(g); Is($"they dance on ({now.T})", now.T > 700); Step(g, 900); Is("and go when it is over", MantisProject.Great.ThirdStep.Is(g).T < 0);
    }
    var b = New("bound@12"); b.Hunter.Feet = b.Hunter.FeetBefore = Ground.On(hall + new Vector3(-1.55f, 0, .6f)); Step(b, 2); var full = Hand(b); Is($"the baskets, {(full == null ? 99 : Vector3.Distance(full.At, b.Hunter.Eyes)):0.0} m", full != null && Vector3.Distance(full.At, b.Hunter.Eyes) < full.Reach); full?.Use(b); Console.WriteLine("    " + b.Line);
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["woodsedge"])
{
    // The ape at the edge of the wood, in the evening after one has settled with it.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var it = MantisProject.Tale.WoodsEdge.Sits;
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); }
    ProjectGame New(string s) { var g = new ProjectGame { Staged = "woodsedge:" + s }; g.Reset(); Step(g, 90); return g; }
    Console.WriteLine($"    it sits at {it:0.0}, {Exact.Far(it, MantisProject.Island.Isle.Of("momiji").At):0} m from the middle of the town, Chiyo at {MantisProject.Tale.WoodsEdge.Beside:0.0}"); Is("by day nobody sits there", !MantisProject.Tale.WoodsEdge.Is(New("near@12")).Here);
    var g = New("near@19.3"); Is("in the evening it is there", MantisProject.Tale.WoodsEdge.Is(g).Here); var h = MantisProject.Tale.WoodsEdge.Handles(g).FirstOrDefault(); Is($"one can tell it from {(h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes)):0.0} m", h != null && Vector3.Distance(h.At, g.Hunter.Eyes) < h.Reach); h?.Use(g); Step(g, 200); Is("it laughs", g.Fact("edge.told") == "1"); Step(g, 200); Is("once in an evening", !MantisProject.Tale.WoodsEdge.Handles(g).Any());
    Step(g, 900); var she = g.Souls.FirstOrDefault(p => p.Id == "chiyo"); Is($"Chiyo stands {(she == null ? 999 : Exact.Far(she.Feet, MantisProject.Tale.WoodsEdge.Beside)):0.0} m from her place", she != null && Exact.Far(she.Feet, MantisProject.Tale.WoodsEdge.Beside) < 1);
    Step(g, 1, new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire)); Step(g, 30); Is("it notices steel", g.Fact("edge.cut") == "now"); g.Hour = 8.5f; Step(g, 5); g.Hour = 19.3f; Step(g, 5); g.Hunter.Yaw += Math.PI; g.Hunter.Feet = g.Hunter.FeetBefore = Ground.On(it + new Vector3(0, 0, 60)); Step(g, 5); Is("and stays away for an evening", !MantisProject.Tale.WoodsEdge.Is(g).Here); g.Hour = 22.5f; Step(g, 5); g.Hour = 19.3f; Step(g, 5); Is("then it is back", MantisProject.Tale.WoodsEdge.Is(g).Here);
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["denafter"])
{
    // The den when one comes back, after each ending: one thing to do, and the answer behind one's back.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; }
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); }
    foreach (string end in (string[])["killed", "bound", "settled"])
    {
        Console.WriteLine($"-- {end}"); var g = new ProjectGame { Staged = "denafter:" + end }; g.Reset(); Step(g, 150); var fire = MantisProject.Tale.DenAfter.Fire; var start = g.Hunter.Feet; double yaw = g.Hunter.Yaw; Is(end == "killed" ? "it is cold" : "a fire burns", g.Fire == (end != "killed"));
        void Put(Vector3 at, Vector3 to) { g.Hunter.Feet = g.Hunter.FeetBefore = Ground.On(at); var d = to - at; g.Hunter.Yaw = Math.Atan2(-d.X, -d.Z); Step(g, 3); } IEnumerable<Handle> Hands() => MantisProject.Tale.DenAfter.Handles(g);
        bool Use() { var h = Hands().FirstOrDefault(); if (h == null) return false; var d = Exact.Unit(Exact.Flat(h.At - fire)); Put(Exact.Far(h.At, fire) < .5f ? fire + Exact.Scale(Exact.Unit(Exact.Flat(start - fire)), 1.9f) : h.At + Exact.Scale(d, .9f), fire); h = Hands().First(); float far = Vector3.Distance(h.At, g.Hunter.Eyes); Console.WriteLine($"    {h.Id}, {h.Text}, {far:0.0} m"); if (far > h.Reach) return false; h.Use(g); Step(g, 5); return true; }
        Put(fire + Exact.Scale(Exact.Unit(Exact.Flat(start - fire)), 3), fire); Is("there is something to do", Use()); Step(g, 400); Is("nothing happens while one looks", g.Fact("den.answer") == ""); Put(MantisProject.Hounds.Sling.Mouth + new Vector3(0, 0, 1), MantisProject.Hounds.Sling.Mouth); Step(g, 200); Is("it is answered at the sling", g.Fact("den.answer") == "1");
        Put(fire + Exact.Scale(Exact.Unit(Exact.Flat(start - fire)), 3), fire); Is(end == "settled" ? "nothing is left for who took" : "something stands there", Use() == (end != "settled")); Is("and that was all", !Hands().Any());
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["lamprow"])
{
    // Seven lanterns on an empty road: one lights them alone, shares them, or runs at the one who comes from the other end.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; }
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); }
    ProjectGame New(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); Step(g, 150); return g; }
    foreach (string way in (string[])["shared", "mine", "runs", "leaves"])
    {
        Console.WriteLine($"-- {way}"); var g = New("lamprow:road@20"); void Put(Vector3 at, Vector3 to) { g.Hunter.Feet = g.Hunter.FeetBefore = at; var d = to - g.Hunter.Eyes; g.Hunter.Yaw = Math.Atan2(-d.X, -d.Z); g.Hunter.Pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)); Step(g, 2); }
        int Whose(int k) => MantisProject.Tale.LampRow.Whose(g, k); Vector3 Lamp(int k) => MantisProject.Tale.LampRow.At(k); Vector3 By(int k) => MantisProject.Hounds.Roadside.On(8, 372 + k * 11, k % 2 == 0 ? 1.5f : -1.5f);
        void Light(int k) { Put(By(k), Lamp(k) + new Vector3(0, 1, 0)); var h = MantisProject.Tale.LampRow.Handles(g).FirstOrDefault(h => h.Id == "lamprow.light"); float far = h == null ? 99 : Vector3.Distance(h.At, g.Hunter.Eyes); Is($"lantern {k} can be lit from {far:0.0} m", h != null && far < h.Reach); h?.Use(g); Step(g, 200); }
        Step(g, 60); Light(0); Is("the far end answers", Whose(6) == 2); if (way == "leaves") { Put(MantisProject.Hounds.Roadside.On(8, 180), Lamp(0)); Step(g, 10); Is("all dark again", Enumerable.Range(0, 7).All(k => Whose(k) == 0)); continue; }
        if (way == "runs") { Put(By(6), Lamp(6)); Step(g, 5); Is("it goes out before one who runs there", Whose(6) == 0); continue; }
        Light(1); Light(2); Is("three and three", Enumerable.Range(0, 7).Select(Whose).SequenceEqual([1, 1, 1, 0, 2, 2, 2]));
        if (way == "mine") { Light(3); Is("all burn by one's own hand", g.Fact("lamprow") == "mine"); Console.WriteLine("    " + g.Line); continue; }
        Put(By(3), Lamp(3) + new Vector3(0, 1, 0)); Step(g, 300); Is("not at once", g.Fact("lamprow") == ""); Step(g, 150); Is("who waits is met", g.Fact("lamprow") == "shared"); var oil = MantisProject.Tale.LampRow.Handles(g).FirstOrDefault(h => h.Id == "lamprow.oil"); Is("a bowl is left", oil != null && Vector3.Distance(oil.At, g.Hunter.Eyes) < oil.Reach); oil?.Use(g); Is("good oil", g.Hunter.Lamp.Rich && !MantisProject.Tale.LampRow.Handles(g).Any());
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["watch"])
{
    // The last watchman, a night with him: one lies to him, says no, tells the truth, or goes down and answers from the tower. And what is left the evening after.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } string said = "";
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); string now = (g.VoiceTicks > 0 ? g.Voice : "") + (g.LineTicks > 0 ? " / " + g.Line : ""); if (now != said && now != "") Console.WriteLine($"    {g.Tick / 60f,6:0.0} s {now}"); said = now; } }
    void Use(ProjectGame g, string id) { var h = MantisProject.Pass.Watch.Handles(g).FirstOrDefault(h => h.Id == id); Is($"{id}: {h?.Text}", h != null); if (h == null) return; h.Use(g); Step(g, 70); }
    void Until(ProjectGame g, Func<bool> what, int most) { int t = 0; while (!what() && t++ < most) Step(g, 1); Is($"after {t / 60f:0} s", t < most); }
    foreach (string end in (string[])["yes", "no", "quiet", "told", "answered"])
    {
        Console.WriteLine($"-- {end}"); var at = MantisProject.Pass.Watch.On(-11.4f, 3.0f); var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{at.X:0.0},{at.Z:0.0},-60@21") }; g.Reset(); Step(g, 150); Use(g, "talk.watch"); Use(g, "talk.watch"); if (end == "told") Use(g, "watch.wood");
        if (end != "answered")
        {
            Until(g, () => MantisProject.Pass.Watch.Asks(g), 2400); Is(MantisProject.Pass.Watch.Choices(g)![1].Do, (MantisProject.Pass.Watch.Choices(g)![1].Do == "“There is no town.”") == (end == "told")); Step(g, 60); if (end != "quiet") { var press = end == "yes" ? PlayerButtons.Interact : PlayerButtons.Reload; Step(g, 1, new(Held: press, Pressed: press)); } Step(g, end == "told" ? 3600 : 1500);
            if (end != "told") { Is("he goes on", g.Fact("watch.end") == "" && !MantisProject.Pass.Watch.Asks(g)); continue; } Is("told", g.Fact("watch.end") == "told"); Use(g, "watch.sleeps");
        }
        else
        {
            g.Hunter.Place(MantisProject.Pass.Watch.On(-63.4f, 6.4f), new(1, 0, 0)); Step(g, 60); Is("one knows now", g.Fact("watch.knows") != ""); Use(g, "watch.last"); Use(g, "watch.sticks"); Use(g, "watch.hole"); Use(g, "watch.tower"); Step(g, 500); Use(g, "watch.tower"); Until(g, () => g.Fact("watch.end") != "", 1200); Step(g, 300);
            g.Hunter.Place(MantisProject.Pass.Watch.On(-12.6f, 3.2f), new(0, 0, -1)); Until(g, () => g.Fact("watch.gone") != "", 12000);
        }
        g.Hour = 11.5f; Step(g, 60); Is("he is gone", g.Fact("watch.gone") != ""); g.Hour = 20.9f; Step(g, 60); g.Hunter.Place(at, new(0, 0, -1)); Step(g, 10); Use(g, "watch.clap"); Step(g, 420); Use(g, "watch.wood"); Use(g, "watch.bed"); Is("warm at the fire", MantisProject.Pass.Watch.Warm(g, MantisProject.Pass.Watch.On(-11.6f, .6f)));
        g.Hunter.Place(MantisProject.Pass.Watch.On(-63.4f, 6.4f), new(1, 0, 0)); Step(g, 60); Use(g, "watch.last"); Use(g, "watch.tower");
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["harp"])
{
    // The harp of ice, played through: she is disturbed, then one is quiet, strikes the wrong strings and the right ones, and the last one once and once not.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } string said = "";
    void Step(ProjectGame g, int ticks, PlayerCommand c = default) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : c); string now = (g.VoiceTicks > 0 ? g.Voice : "") + (g.LineTicks > 0 ? " / " + g.Line : ""); if (now != said && now != "") Console.WriteLine($"    {g.Tick / 60f,6:0.0} s {now}"); said = now; } }
    void Use(ProjectGame g, string id) { var h = MantisProject.Pass.Harp.Handles(g).FirstOrDefault(h => h.Id == id); Is($"{id}: {h?.Text}", h != null); if (h == null) return; h.Use(g); Step(g, 70); }
    void Until(ProjectGame g, Func<bool> what, int most) { int t = 0; while (!what() && t++ < most) Step(g, 1); Is($"after {t / 60f:0} s", t < most); }
    { var mid = MantisProject.Pass.Harp.On(0, 0); for (int i = -1; i <= 1; i++) for (int k = -2; k <= 1; k++) foreach (var p in MantisProject.Ground.Around(mid + new System.Numerics.Vector3(i * 8, 0, k * 8)).Distinct()) if (p.Kind == MantisProject.Pillar.Trunk && MantisProject.Pass.Harp.Stands(p.Foot.X, p.Foot.Z, 0)) Is($"nothing grows in it, but {p.Foot - mid} {p.Radius}", false); }
    foreach (string end in (string[])["heard", "hair"])
    {
        Console.WriteLine($"-- {end}"); var at = MantisProject.Pass.Harp.On(1.35f, 1.5f); var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{at.X:0.0},{at.Z:0.0},0@10") }; g.Reset(); Step(g, 150); Use(g, "talk.harp"); Use(g, "harp.string5");
        if (end == "heard") { for (int i = 0; i < 25 && g.Fact("said.harp.loud") == ""; i++) { Step(g, 30, new(0, 1)); Step(g, 30, new(0, -1)); } Is("whoever walks about is told", g.Fact("said.harp.loud") != ""); g.Hunter.Place(at, new(0, 0, -1)); }
        Until(g, () => g.Fact("harp.wind") != "", 3000); Step(g, 400); Use(g, "harp.string0"); Step(g, 200); Use(g, "harp.string8"); Use(g, "harp.string7"); Use(g, "harp.string1"); Step(g, 300); Use(g, "harp.string8"); Use(g, "harp.string7"); Use(g, "harp.string9"); Until(g, () => g.Fact("harp.three") != "", 900); Use(g, "talk.harp"); Use(g, "harp.look");
        if (end == "hair") { Use(g, "harp.tell"); Step(g, 2400); Use(g, "talk.harp"); Use(g, "talk.harp"); Is("she holds it", g.Fact("harp.end") == "hair"); }
        else { Use(g, "harp.last"); Step(g, 3600); Is("she has gone on", MantisProject.Pass.Harp.Handles(g).FirstOrDefault()?.Id is null or "harp.gone"); Until(g, () => MantisProject.Pass.Harp.Handles(g).Any(h => h.Id == "harp.gone"), 4000); Use(g, "harp.gone"); }
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["nobody"])
{
    Console.WriteLine($"middle {MantisProject.Pass.Nobody.On(0, 0)}, row {MantisProject.Pass.Nobody.On(0, 2.74f)}, before it {MantisProject.Pass.Nobody.On(.6f, 4.2f)}");
    // The bathhouse for nobody, played through: four evenings, each with another answer, and the night after.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var B = (float x, float z) => MantisProject.Pass.Nobody.On(x, z, .5f); string said = "";
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); Hear(g); } }
    void Hear(ProjectGame g) { string now = (g.VoiceTicks > 0 ? g.Voice : "") + (g.LineTicks > 0 ? " / " + g.Line : ""); if (now != said && now != "") Console.WriteLine($"    {g.Tick / 60f,6:0.0} s {now}"); said = now; }
    ProjectGame Stands(string at) { var o = MantisProject.Pass.Nobody.On(0, 1.4f); var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{o.X:0.0},{o.Z:0.0},-143@{at}") }; g.Reset(); Step(g, 150); return g; }
    void Use(ProjectGame g, string id) { var h = MantisProject.Pass.Nobody.Handles(g).FirstOrDefault(h => h.Id == id); Is($"{id}: {h?.Text}", h != null); if (h == null) return; h.Use(g); Step(g, 130); }
    void Until(ProjectGame g, Func<bool> what, int most = 6000) { int t = 0; while (!what() && t++ < most) Step(g, 1); Is($"after {t / 60f:0} s", t < most); }
    foreach (string answer in (string[])["nobody", "name", "silent", "looks", "stares", "leaves"])
    {
        Console.WriteLine($"-- {answer}"); var g = Stands("20.5"); Use(g, "nobody.board"); Use(g, "nobody.pegs"); Use(g, "nobody.in"); Is("one sits in the water", g.Hunter.Seated);
        if (answer == "stares") { Until(g, () => g.Fact("nobody.cold") != ""); Step(g, 600); Use(g, "nobody.out"); Is("one is out again", !g.Hunter.Seated); Is("no sandals", !MantisProject.Pass.Nobody.Handles(g).Any(h => h.Id == "nobody.row")); continue; }
        if (answer == "leaves") { Step(g, 1500 + 700); Use(g, "nobody.out"); Is("whoever runs away is somebody", g.Fact("nobody.cold") != "" && !g.Hunter.Seated); continue; }
        Use(g, "nobody.close"); Until(g, () => g.Choosing); if (answer == "looks") { Is("while one is asked one cannot look", !MantisProject.Pass.Nobody.Handles(g).Any()); g.StepCommand(default); Step(g, 60); g.StepCommand(new(Pressed: PlayerButtons.Interact, Held: PlayerButtons.Interact)); Step(g, 300); Use(g, "nobody.open"); Until(g, () => g.Fact("nobody.cold") != ""); Step(g, 500); continue; }
        Step(g, 60); var press = answer switch { "nobody" => PlayerButtons.Interact, "name" => PlayerButtons.Reload, _ => PlayerButtons.Use }; g.StepCommand(new(Pressed: press, Held: press)); Is($"one says {g.Fact("nobody.said")}", true); Step(g, 5); Is($"the answer is {g.Fact("nobody.said")}", g.Fact("nobody.said") == answer);
        if (answer == "name") { Until(g, () => g.Fact("nobody.cold") != ""); Step(g, 700); Use(g, "nobody.out"); g.Hour = 11.5f; Step(g, 40); Is($"the next night is odd ({g.Fact("nobody.nights")})", g.Fact("nobody.nights") == "1"); g.Hour = 20; Step(g, 40); Use(g, "nobody.in"); Use(g, "nobody.close"); Step(g, 200); Use(g, "nobody.out"); continue; }
        Until(g, () => g.Fact("nobody.end") == "peg"); Step(g, 600); Use(g, "nobody.open"); Step(g, 60); Use(g, "nobody.out"); Step(g, 20); Is("the hands stay warm", MantisProject.Pass.Nobody.Keeps(g)); Use(g, "nobody.mine");
        g.Hour = 11.5f; Step(g, 40); g.Hour = 14.5f; Step(g, 40); g.Hour = 11.5f; Step(g, 40); g.Hour = 20.5f; Is($"two nights later ({g.Fact("nobody.nights")})", g.Fact("nobody.nights") == "2"); Use(g, "nobody.in"); Use(g, "nobody.close"); Step(g, 2600); Use(g, "nobody.open"); Is("and it is still hot", g.Fact("nobody.cold") != "2");
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["count", ..])
{
    // The town counts the bell: as many as always, one more that nobody says, one more that you say, and one less. The bell itself is only two facts here, and the real one keeps still until the end.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; }
    var g = new ProjectGame { Staged = "place:momiji@20.9" }; g.Reset(); for (int i = 0; i < 100; i++) g.StepCommand(i == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); foreach (string f in (string[])["hunt.ape", "hunt.mill", "hunt.night"]) g.Facts[f] = "settled"; g.Facts["hunt.wake"] = g.Facts["hunt.home"] = "none"; g.Hunter.Place(MantisProject.Tale.Wake.On(8, 0), new(1, 0, 0));
    Console.WriteLine("doors " + string.Join(" ", MantisProject.Homes.Momiji.Doors.Select(d => d.House)));
    string Ring(int strokes, int say)
    {
        g.Hour = 21; g.Facts["bell.eve"] = g.Tick.ToString(); g.Facts["bell.next"] = "999999999"; string heard = "", was = ""; int offered = 0; for (int i = 0; i < strokes * 400 + 1400; i++)
        {
            if (i % 400 == 0 && i / 400 < strokes) { g.Facts["bell.rang"] = g.Tick.ToString(); g.Facts["bell.left"] = (strokes - 1 - i / 400).ToString(); heard += "o "; } bool may = g.Offer?.Id == "bell.count"; if (may) offered++;
            g.StepCommand(may && say > 0 && offered == 60 ? new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact) : default); string now = g.VoiceTicks > 0 ? g.Voice : ""; if (now != was && now != "") heard += now + " "; was = now;
        }
        string dark = string.Join(",", new[] { 14, 24, 22, 13, 11, 23, 31, 25 }.Where(h => MantisProject.Tale.Count.Dark(g, h))); Console.WriteLine($"    {heard}| dark {dark} | known {MantisProject.Tale.Count.Known(g)}, {g.Fact("bell.morning")}, offered for {offered} ticks"); return heard.Trim() + "|" + dark;
    }
    string Boy(float hour) { g.Hour = hour; for (int i = 0; i < 5; i++) g.StepCommand(default); var kichi = g.Souls.First(s => s.Id == "kichi"); string says = kichi.Says(g); Console.WriteLine($"    {says}"); return says; }
    Is("four as always", Ring(4, 0) == "o “One.” o “Two.” o “Three.” o “Four.”|14,24,22,13"); Is("he has nothing to say", !Boy(9).Contains("count")); Is("the lamps burn again", !MantisProject.Tale.Count.Dark(g, 14));
    Is("nobody says the fifth", Ring(5, 0) == "o “One.” o “Two.” o “Three.” o “Four.” o|14,24,22,13"); Is("the boy does", Boy(9).Contains("further")); Is("once", !Boy(9).Contains("further"));
    Is("you say it", Ring(5, 1) == "o “One.” o “Two.” o “Three.” o “Four.” o “... five.”|14,24,22,13,25"); Is("it is true", Boy(9).Contains("true")); Is("then they say it", Ring(5, 0).StartsWith("o “One.” o “Two.” o “Three.” o “Four.” o “Five.”|")); Boy(9);
    Is("one less", Ring(4, 0) == "o “One.” o “Two.” o “Three.” o “Four.” “Five.”|14,24,22,13,11"); Is("one is missing", Boy(9).Contains("missing")); Is("and then it is four", Ring(4, 0) == "o “One.” o “Two.” o “Three.” o “Four.”|14,24,22,13");
    Is("one stroke by itself is no evening", Ring(1, 0) == "o “One.”|" && MantisProject.Tale.Count.Known(g) == 4);
    // The bell on the mountain itself, heard in the street at nine: the ape has died without a name.
    g.Reset(); for (int i = 0; i < 100; i++) g.StepCommand(i == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); foreach (string f in (string[])["hunt.ape", "hunt.mill", "hunt.night"]) g.Facts[f] = "settled"; g.Facts["hunt.wake"] = g.Facts["hunt.home"] = "none"; g.Facts["hunt.ape"] = "killed"; g.Hunter.Place(MantisProject.Tale.Wake.On(8, 0), new(1, 0, 0)); g.Hour = 20.7f;
    string rung = "", before = ""; string? stroke = g.Fact("bell.rang"); for (int i = 0; i < 9000; i++) { g.StepCommand(default); if (g.Fact("bell.rang") != stroke) { stroke = g.Fact("bell.rang"); rung += $"o({g.Hour:0.00}) "; } string now = g.VoiceTicks > 0 ? g.Voice : ""; if (now != before && now != "") rung += now + " "; before = now; } Console.WriteLine($"    {rung}| {g.Fact("bell.morning")}"); Is("the real bell is counted, and one stroke more", rung.Contains("“Four.” o") && g.Fact("bell.morning") == "more");
    g.Hunter.Place(MantisProject.Ground.On(MantisProject.Tale.Wake.On(8, 0) + new System.Numerics.Vector3(300, 0, 0)), new(1, 0, 0)); Is("far away one hears nobody", !Ring(5, 1).Contains("One"));
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["tablet", ..])
{
    // The tablet with the headman's seal, given back to him, and hung on the board until the next morning.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; }
    ProjectGame Stands(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); for (int i = 0; i < 200; i++) g.StepCommand(i == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); return g; }
    void Use(ProjectGame g, string id) { if (MantisProject.Tale.Tablet.Handles(g).FirstOrDefault(h => h.Id == id) is not { } h) { Is($"{id} is there", false); return; } g.Hunter.Face(h.At); var to = h.At - g.Hunter.Eyes; g.Hunter.Pitch = Math.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)); g.StepCommand(default); Is($"{id}: {g.Offer?.Text}", g.Offer?.Id == id); g.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); Console.WriteLine($"      {(g.VoiceTicks > 0 ? g.Voice : g.LineTicks > 0 ? g.Line : "")}"); for (int i = 0; i < 340; i++) g.StepCommand(default); }
    string Asks(ProjectGame g, string id) { string says = g.Souls.First(s => s.Id == id).Says(g); Console.WriteLine($"      {says}"); return says; }
    var w = Stands("tablet:taken@11"); int mon = MantisProject.Tale.Town.Mon(w); Use(w, "seal.show"); Use(w, "seal.give"); Is("forty mon", MantisProject.Tale.Town.Mon(w) == mon + 40); Is("which tablet", Asks(w, "tadasuke").Contains("Which")); Is("once", !Asks(w, "tadasuke").Contains("Which")); Is("it is gone", !MantisProject.Tale.Tablet.Handles(w).Any());
    var b = Stands("tablet:hung@11"); Use(b, "seal.back"); Use(b, "seal.hang"); Is("Chiyo has read it", Asks(b, "chiyo").Contains("short")); Is("he says nothing yet", !Asks(b, "tadasuke").Contains("good morning")); b.Hour = 22; for (int i = 0; i < 9; i++) b.StepCommand(default); b.Hour = 9; for (int i = 0; i < 90; i++) b.StepCommand(default); Is("one night", MantisProject.Tale.Tablet.Nights(b) == 1); Use(b, "seal.second"); Is("nobody greets him", Asks(b, "tadasuke").Contains("good morning"));
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["left", ..])
{
    // What is left of the man who walked alone: both capes, torn and thawed, the peg in the bath, and what the villages do with it.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; }
    ProjectGame Stands(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); Step(g, 200); return g; } string said = "";
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); string now = g.VoiceTicks > 0 ? g.Voice : ""; if (now != said && now != "") Console.WriteLine($"      {now}"); said = now; } }
    MantisProject.Handle? Hand(ProjectGame g, string id) => MantisProject.Tale.Remains.Handles(g).Concat(MantisProject.Pass.Neighbours.Handles(g)).FirstOrDefault(h => h.Id == id);
    // Really looked at and really pressed, from where one stands.
    void Use(ProjectGame g, string id, System.Numerics.Vector3 from) { if (Hand(g, id) is not { } h) { g.Hunter.Place(from, new(0, 0, 1)); Step(g, 2); if (Hand(g, id) is not { } late) { Is($"{id} is there", false); return; } h = late; } g.Hunter.Place(from, MantisProject.Exact.Flat(h.At - from)); Step(g, 3); g.Hunter.Face(h.At); var to = h.At - g.Hunter.Eyes; g.Hunter.Pitch = Math.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)); g.StepCommand(default); Is($"{id}: {g.Offer?.Text}", g.Offer?.Id == id); g.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); if (g.LineTicks > 0) Console.WriteLine($"           {g.Line}"); }
    var peg = MantisProject.Pass.Bathers.Peg; var before = MantisProject.Pass.ShutGate.On(.9f, 6.9f); var out_ = MantisProject.Exact.Unit(MantisProject.Exact.Flat(peg - MantisProject.Pass.BathYard.On(MantisProject.Pass.BathYard.Pool.X, MantisProject.Pass.BathYard.Pool.Y))); var land = MantisProject.Ground.On(peg + out_ * 1.6f);
    Console.WriteLine($"cape {MantisProject.Tale.Remains.Stood:F2} before {before:F2} peg {peg:F2} land {land:F2} shed {MantisProject.Tale.Remains.Hung:F2}");
    foreach (string how in (string[])["torn", "whole"])
    {
        var g = Stands("left:gate@17"); void Guard() { MantisProject.Pass.ShutGate.Handles(g).First(h => h.Id == "talk.guard").Use(g); Step(g, 300); } Guard(); Use(g, "left.cup", MantisProject.Pass.ShutGate.On(-.3f, 3.9f)); Use(g, how == "torn" ? "left.pull" : "left.thaw", before); int t = 0; while (g.Fact("left.cape") == "" && t++ < 900) Step(g, 1); Is($"{how} after {t / 60f:0.0} s, hands {MantisProject.Pass.Cold.Hands(g):0.0}", g.Fact("left.cape") == how); Step(g, 5); Guard(); if (g.LineTicks > 0) Console.WriteLine($"           {g.Line}");
        g.Hour = 17.5f; g.Hunter.Place(land, -out_); Step(g, 30); Use(g, "left.hang", land); Step(g, 900); Is("Toyo has seen it", g.Fact("left.toyo") == "1");
        if (how == "torn") g.Facts["water.first"] = "sent"; foreach (int k in (int[])[0, 1]) if (MantisProject.Pass.Neighbours.Handles(g).FirstOrDefault(h => h.Id == "talk.shino") is { } shino) { shino.Use(g); Step(g, 400); } else Console.WriteLine("      Shino is not here");
    }
    foreach (string cape in (string[])["", "whole"]) { var g = Stands("left:gate@17"); g.Facts["left.cape"] = cape; Step(g, 30); Is($"nothing to pull twice ({cape})", (Hand(g, "left.pull") != null) == (cape == "")); }
    var s = Stands("left:shed@15"); Step(s, 200); Is("Genpachi is not there", !MantisProject.Coast.Neighbours.Of(s)["genpachi"].Here); Is("Nami is", MantisProject.Coast.Neighbours.Of(s)["nami"].Here); var stand = MantisProject.Ground.On(MantisProject.Coast.Amagaura.In(1.5f, 0, .5f)); Use(s, "left.wax", stand); Is("wax", s.Fact("coast.wax") == "1"); Step(s, 30); Use(s, "left.bowl", stand); Is("empty", s.Fact("left.bowl") == "1");
    Step(s, 60); Is("no longer offered", Hand(s, "left.bowl") == null); s.Hunter.Place(MantisProject.Ground.On(stand + new System.Numerics.Vector3(60, 0, 0)), new(1, 0, 0)); Step(s, 30); s.Hunter.Place(stand, new(1, 0, 0)); Step(s, 30); Is("full again", s.Fact("left.bowl") == "" && Hand(s, "left.bowl") != null);
    var home = Stands("place:amagaura@15"); Is("without the choice Genpachi mends", MantisProject.Coast.Neighbours.Of(home)["genpachi"].Here);
    // It is not there while somebody stands in front of the gate.
    var near = Stands("left:gate@17"); near.Facts.Remove("left.lies"); Step(near, 120); Is("nothing appears in sight", near.Fact("left.lies") == ""); near.Hunter.Place(land, -out_); Step(near, 60); Is("it lies there when one is away", near.Fact("left.lies") == "1");
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["gate"])
{
    Console.WriteLine($"front of the forty {MantisProject.Pass.Forty.Men[38].Feet}, last {MantisProject.Pass.Forty.New.Feet}");
    // The shut gate, played through: he halts you, his fire goes out, the thread, the word, the way round, and the leaves.
    int bad = 0; void Is(string what, bool ok) { Console.WriteLine($"{(ok ? "yes" : "NO ")} {what}"); if (!ok) bad++; } var mid = MantisProject.Ground.On(Isle.Of("gatehouse").At);
    ProjectGame Stands(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); return g; } string said = ""; int slow = 0;
    void Step(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) { g.StepCommand(g.Stage == Stage.Title && i % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); string now = g.VoiceTicks > 0 ? g.Voice : ""; if (now != said && now != "") Console.WriteLine($"    {g.Tick / 60f,6:0.0} s {now}"); said = now; } }
    MantisProject.Handle? Hand(ProjectGame g, string id) => MantisProject.Pass.ShutGate.Handles(g).FirstOrDefault(h => h.Id == id);
    void Use(ProjectGame g, string id) { var h = Hand(g, id); Is($"{id}: {h?.Text}", h != null); if (h == null) return; h.Use(g); Step(g, 1); if (g.LineTicks > 0) Console.WriteLine($"           {g.Line}"); }
    var w = Stands("at:-890,-483,-85@9.5"); Step(w, 200); Is("he has halted me", w.Fact("gate.met") != ""); var body = w.Hunter;
    for (int i = 0; i < 9; i++) { Use(w, "talk.guard"); Step(w, 260); } Use(w, "gate.spear"); Use(w, "gate.dents"); Step(w, 60); Use(w, "talk.guard"); Step(w, 300);
    // Straight on along the road: the leaves hold.
    body.Place(MantisProject.Pass.ShutGate.On(.5f, 5), MantisProject.Pass.ShutGate.On(0, -5) - MantisProject.Pass.ShutGate.On(0, 5)); for (int i = 0; i < 900; i++) w.StepCommand(new(0, 1)); Is($"the gate holds, {MantisProject.Exact.Far(body.Feet, mid):0.0} m", MantisProject.Exact.Far(body.Feet, mid) < 2.5f && body.Feet.X > mid.X);
    // Round it as everybody goes.
    void Round(ProjectGame g, bool out_) { var way = MantisProject.Pass.ShutGate.Past([mid]).ToArray(); if (!out_) Array.Reverse(way); g.Hunter.Place(way[0], way[1] - way[0]); int k = 1, t = 0; while (k < way.Length && t++ < 3000) { g.Hunter.Face(way[k] + new System.Numerics.Vector3(0, 1.5f, 0)); g.StepCommand(new(0, 1)); if (MantisProject.Exact.Far(g.Hunter.Feet, way[k]) < .6f) k++; string now = g.VoiceTicks > 0 ? g.Voice : ""; if (now != said && now != "") Console.WriteLine($"    {now}"); said = now; } Is($"the way round is free, {t / 60f:0} s", k == way.Length); slow = Math.Max(slow, t); }
    Round(w, true); Step(w, 600); Is($"the dog has come too, {MantisProject.Exact.Far(w.Dog.Feet, w.Hunter.Feet):0} m", MantisProject.Exact.Far(w.Dog.Feet, w.Hunter.Feet) < 5); Round(w, false); Step(w, 600);
    foreach (bool wind in (bool[])[true, false])
    {
        var g = Stands("at:-893,-481,-80@14"); Step(g, 200); Use(g, "gate.snow"); int left = 0; while (Hand(g, "gate.thread") == null && left++ < 3000) Step(g, 1); int from = g.Tick; Console.WriteLine($"    he has put it down after {left / 60f:0} s"); Use(g, "gate.thread"); Step(g, 115); Is("the word is read", g.Fact("gate.word") == "1"); if (wind) Use(g, "gate.wind");
        int back = 0; while (Hand(g, "talk.guard") == null && back++ < 6000) Step(g, 1); Is($"he is back after {(g.Tick - from) / 60f:0} s, and has {(wind ? "not " : "")}seen it", (g.Fact("gate.knows") == "") == wind); Use(g, "talk.guard"); Step(g, 200);
        Use(g, "gate.say"); int t = 0; while (g.Fact("gate.end") == "" && t++ < 6000) Step(g, 1); Console.WriteLine($"    it opens after {t / 60f:0} s"); Step(g, 1300); Use(g, "talk.guard"); Is("no fire, no bar, nothing else is asked", MantisProject.Pass.ShutGate.Handles(g).Count() == 1);
        g.Hunter.Place(MantisProject.Pass.ShutGate.On(.5f, 5), MantisProject.Pass.ShutGate.On(0, -5) - MantisProject.Pass.ShutGate.On(0, 5)); for (int i = 0; i < 900; i++) g.StepCommand(new(0, 1)); Is($"one walks through, {MantisProject.Exact.Far(g.Hunter.Feet, mid):0.0} m", g.Hunter.Feet.X < mid.X - 5);
        if (wind) { g.Hour = 20; var forty = MantisProject.Pass.Forty.New.Feet; g.Hunter.Place(MantisProject.Ground.On(new(-1000, 0, -458)), new(-1, 0, 0)); Step(g, 60); g.Hunter.Place(MantisProject.Ground.On(forty + new System.Numerics.Vector3(-6, 0, 0)), new(1, 0, 0)); Step(g, 60); for (int i = 0; i < 3; i++) { Use(g, "talk.guard"); Step(g, 200); } }
    }
    return bad;
}
if (args is ["site", _])
{
    // The land around a place: how high it is above its middle every four metres, seen from above with north up, and the road through it.
    var place = MantisProject.Island.Isle.Of(args[1]); float o = MantisProject.Ground.Height(place.At.X, place.At.Z); for (int z = -28; z <= 28; z += 4) Console.WriteLine($"{z,4} " + string.Join("", Enumerable.Range(-8, 17).Select(i => { float x = place.At.X + i * 4, y = place.At.Z + z; return $"{MantisProject.Ground.Height(x, y) - o,6:0.0}{(MantisProject.Island.Isle.RoadOff(x, y) < 2.2f ? "#" : " ")}"; }))); Console.WriteLine("     " + string.Join("", Enumerable.Range(-8, 17).Select(i => $"{i * 4,6} ")));
    foreach (var bed in MantisProject.Island.Isle.Beds) foreach (var q in bed) if (MantisProject.Exact.Far(new(q.X, 0, q.Z), new(place.At.X, 0, place.At.Z)) < 34) Console.Write($"({q.X - place.At.X:0.0} {q.Z - place.At.Z:0.0} {q.Y - o:0.0}) "); Console.WriteLine(); return 0;
}
if (args is ["water", "ticks"])
{
    // For pictures: at which tick of the recorded run (NIGHT_STAGE) she does what, and where the two stand in the yard.
    string was = ""; MantisProject.Pilot.Record(35900, 11, .8f, further: true, watch: (g, _) => { var n = MantisProject.Pass.ColdWater.Of(g); var o = MantisProject.Pass.BathYard.On(0, 0); string now = $"{g.Fact("hunt.water")} {n.Guest?.Mood} {n.Guest?.Has} cup {n.Cup}"; if (now != was || g.Tick % 600 == 0) Console.WriteLine($"{g.Tick,5} {was = now} she {(n.Guest?.Feet ?? o) - o:0.0} you {g.Hunter.Feet - o:0.0}"); }); return 0;
}
if (args is ["water", ..])
{
    int runs = args.Length > 1 ? int.Parse(args[1]) : 24; string from = args.Length > 2 ? args[2] : "fight"; bool aloud = runs == 1 && args.Length > 3; var spent = Stopwatch.StartNew(); int open = 0;
    foreach (float skill in args.Length > 3 ? [float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture)] : (float[])[.2f, .5f, .9f])
    {
        var all = new System.Collections.Concurrent.ConcurrentBag<(string End, int Falls, float First, float Learnt, float Won, int Held, int Hit)>();
        Parallel.For(0, runs, i =>
        {
            var g = new ProjectGame { Staged = $"hunt:water:{from}@16.5" }; g.Reset(); if (from == "fight") (g.Facts["water.name"], g.Facts["water.sign.comb"]) = ("tsurara", "1"); var dice = new Mantis.Core.SeededRandom(i, 5); int began = -1, fell = -1, learnt = -1, over = -1, falls = 0, held = 0, hit = 0; string last = "", mood = "";
            for (int t = 0; t < 60 * 60 * 12 && over < 0; t++)
            {
                var c = g.Stage == Stage.Title ? t % 60 == 30 ? new PlayerCommand(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default : g.Running is MantisProject.Pass.ColdWater water ? water.Guide(g, dice, skill) : default; if (g.Reading && g.Running?.Riddle(g) is { Bar: "" } riddle) riddle.Write(g.Running.Wants(g)); g.StepCommand(c); string step = g.Fact("hunt.water"); var n = MantisProject.Pass.ColdWater.Of(g);
                if (step == "fight" && began < 0 && n.Guest is { Hostile: true }) began = t; if (g.Falls > falls) { falls = g.Falls; if (fell < 0) fell = t; } if (learnt < 0 && g.Line.Contains("Hold your breath")) learnt = t; if (n.Guest is { } she) { held = Math.Max(held, n.Held); hit = Math.Max(hit, she.Struck_); }
                if (aloud) { string now = $"{step} {n.Guest?.Mood} {n.Guest?.Has} h {n.Guest?.Health:F0} you {g.Hunter.Health:F0}{(n.Carries > 0 ? " carries" : "")}{(n.Stone != null ? " stone lies" : "")}"; if (from == "signs" && t % 240 == 0 && step == "signs") Console.WriteLine($"{t / 60} s at {g.Hunter.Feet - MantisProject.Pass.BathYard.On(0, 0):0.0} offer {g.Offer?.Id} line {g.Line} reading {g.Reading}"); if (now != mood) Console.WriteLine($"{t / 60f,6:F1} {mood = now} far {(n.Guest is { } x ? Exact.Far(x.Feet, g.Hunter.Feet) : 0):F1} held {MantisProject.Pass.Breath.Held(g)}"); if (g.Voice != last && g.VoiceTicks > 0) Console.WriteLine($"        {last = g.Voice}"); if (g.LineTicks > 0 && g.Line != "" && g.Told.Count > 0) { } }
                if (step is "killed" or "bound" or "settled") over = t; if (from == "fight" && skill < .66f && began > 0 && (falls > 0 || t - began > 60 * 180)) over = t;
            }
            if (over < 0) Interlocked.Increment(ref open); all.Add((over < 0 ? $"OPEN at {g.Fact("hunt.water")} ({MantisProject.Pass.ColdWater.Of(g).Guest?.Mood}, {MantisProject.Pass.ColdWater.Of(g).Wish}, {g.Fact("water.name")}, {g.Hunter.Feet:0}, {g.Line})" : g.Fact("hunt.water"), falls, fell < 0 ? -1 : (fell - began) / 60f, learnt < 0 ? -1 : (learnt - began) / 60f, (over - began) / 60f, held, hit));
        });
        Console.WriteLine($"skill {skill}: " + string.Join(", ", all.GroupBy(a => a.End).Select(a => $"{a.Key} {a.Count()}")) + $" | falls {all.Average(a => a.Falls):F1}, first after {all.Where(a => a.First > 0).Select(a => a.First).DefaultIfEmpty(-1).Average():F0} s, told after {all.Where(a => a.Learnt > 0).Select(a => a.Learnt).DefaultIfEmpty(-1).Average():F0} s, ends after {all.Average(a => a.Won):F0} s ({all.Min(a => a.Won):F0} to {all.Max(a => a.Won):F0}), she held {all.Average(a => a.Held):F1}, hit you {all.Average(a => a.Hit):F1}");
    }
    Console.WriteLine($"{open} open, {spent.Elapsed.TotalSeconds:F0} s"); return open > 0 ? 1 : 0;
}
if (args is ["pad"])
{
    // Everything with a controller in the hands, from the first button on: through the menus with the cross and with the stick, and then each thing that the hands can do.
    var g = new ProjectGame { Staged = "at:-300,-250,90@22" }; g.Reset(); var session = new GameSession(g); var live = new Mantis.Native.LiveControls(g.Bindings, g.EscapePauses); int bad = 0; const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    object? In(string name) => typeof(MantisProject.MenuGame).GetField(name, Hidden)!.GetValue(g); void Go(int ticks) { for (int i = 0; i < ticks; i++) live.Step(session, false); }
    void Push(string name, double value) => live.Handle(new("pad." + name, value)); void Tap(string name, int ticks = 4) { Push(name, 1); Go(ticks); Push(name, 0); Go(4); }
    void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what} | {g.Stage} {In("_page")} line {In("_focus")}, {g.Hunter.Act}, lantern {g.Hunter.Lamp.Where} {g.Hunter.Lamp.Lit}, scroll {g.Reading}"); }
    Go(5); Is("a game that nobody has touched shows the keys", !g.OnController); Tap("DPadDown"); Is("the cross goes down, and does not choose", g.Stage == Stage.Title && (int)In("_focus")! == 1 && g.OnController); Tap("South"); Is("A opens the settings", $"{In("_page")}" == "Settings");
    int loud = (int)In("_sound")!; Tap("DPadLeft"); Is("the cross makes it softer", (int)In("_sound")! == loud - 1); Tap("DPadRight"); Is("and louder", (int)In("_sound")! == loud); Push("LeftY", .9); Go(4); Push("LeftY", 0); Go(4); Is("the stick goes down one line", (int)In("_focus")! == 1); Tap("East"); Is("B goes back", $"{In("_page")}" == "Main");
    Tap("South"); Go(60); Is("A begins", g.Stage == Stage.Play); var h = g.Hunter; g.Hunter.Bow.Give();
    float Metres(int ticks) { var from = g.Hunter.Feet; Go(ticks); return Exact.Far(from, g.Hunter.Feet); }
    Push("LeftY", -1); Go(20); float walks = Metres(60); Tap("LeftStick"); Go(20); float runs = Metres(60); Is($"a tap on the stick and one goes on running: {walks:F1} and {runs:F1} m in a second", runs > walks * 1.3f); Push("LeftY", 0); Go(20); Push("LeftY", -1); Go(20); float again = Metres(60); Push("LeftY", 0); Is($"who stood still walks again: {again:F1} m", again < walks * 1.1f);
    Tap("East"); Go(20); Is("a tap on B and one stays low", g.Hunter.Crouched); Tap("East"); Go(20); Is("until the next one", !g.Hunter.Crouched); Push("East", 1); Go(40); bool low = g.Hunter.Crouched; Push("East", 0); Go(4); Is("held down it holds as long as the finger", low && !g.Hunter.Crouched);
    bool lit = g.Hunter.Lamp.Lit; Tap("LeftShoulder"); Go(10); Is("LB puts the lantern out", g.Hunter.Lamp.Lit != lit); Tap("LeftShoulder"); Go(10); Push("LeftShoulder", 1); Go(40); Is("and holds it up", g.Hunter.Lamp.Where == LampAt.Hand); Push("RightTrigger", 1); Go(HandLamp.Leaves + 6); Is("RT throws it", g.Hunter.Lamp.Where == LampAt.Thrown); Push("RightTrigger", 0); Push("LeftShoulder", 0); Go(60);
    Tap("DPadRight"); Go(40); Is("the cross takes out the bow", g.Hunter.Bow.Out); Tap("DPadRight"); Go(40); Is("and puts it away", !g.Hunter.Bow.Out); Tap("RightTrigger", 2); Is("RT cuts", g.Hunter.Act != Act.Ready); Go(90); Push("LeftTrigger", 1); Go(20); Is("LT guards", g.Hunter.Guarding); Push("LeftTrigger", 0); Go(10);
    var stood = g.Hunter.Feet; Push("LeftX", 1); Tap("South"); Go(20); Push("LeftX", 0); Is("A and the stick step aside", Exact.Far(stood, g.Hunter.Feet) > 1.2f); Go(60); Tap("West"); Go(30); Is("X opens the scroll", g.Reading); int leaf = g.Leafed; Tap("DPadRight"); Is("the cross turns the leaf, and the bow stays where it is", g.Reading && g.Leafed == leaf + 1 && !g.Hunter.Bow.Out); Tap("DPadLeft"); Is("and turns it back", g.Leafed == leaf); Tap("West"); Go(30); Is("X rolls it up", !g.Reading);
    Tap("Start"); Is("Start pauses", g.Stage == Stage.Pause); Tap("Start"); Is("and goes on", g.Stage == Stage.Play); live.Handle(new("w")); Go(2); Is("a key, and the keys are shown again", !g.OnController); live.Handle(new("w", 0)); live.Handle(new("pad.LeftX", .1)); Go(2); Is("a stick that lies there does not change that", !g.OnController); return bad > 0 ? 1 : 0;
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
if (Environment.GetEnvironmentVariable("RAIN") == "1") Drill.Rains = true;
if (Environment.GetEnvironmentVariable("FAVOUR") == "0") Favour.None = true;
if (Environment.GetEnvironmentVariable("SNOW") == "1") Drill.Snows = true;
if (args is ["boat"])
{
    // Hands and arrows in the boat of the coast.
    int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    foreach (string does in new[] { "pull", "bail" })
    {
        var w = new ProjectGame { Staged = $"skiff:{does}@13" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var boat = MantisProject.Coast.Skiff.Of(w); float most = 0, jump = 0; for (int i = 0; i < 260; i++) { w.StepCommand(default); most = MathF.Max(most, w.Hunter.Hauls); jump = MathF.Max(jump, MathF.Abs(w.Hunter.Hauls - w.Hunter.HaulsBefore)); }
        Is($"{does}: both hands are at it ({most:F2}), and they come and go softly ({jump:F2} in a tick)", most == 1 && jump < .2f && w.Hunter.Scoops == (does == "bail")); w.StepCommand(new(Pressed: PlayerButtons.Fire, Held: PlayerButtons.Fire)); for (int i = 0; i < 12; i++) w.StepCommand(default); Is($"{does}: the sword comes when it is needed", w.Hunter.Hauls < .1f);
        if (does == "pull") continue; for (int i = 0; i < 60; i++) w.StepCommand(default); w.Hunter.Bow.Give(); void Go(int ticks, PlayerButtons press = 0, double look = 0) { for (int i = 0; i < ticks; i++) w.StepCommand(new(LookY: look, Held: press, Pressed: i == 0 ? press : 0)); }
        Go(2, Bow.Key); Go(40); for (int i = 0; i < 40; i++) Go(1, 0, -.04); Go(50, PlayerButtons.Fire); for (int i = 0; i < 30 && !w.Hunter.Bow.Flown.Any(b => b.Sticks); i++) Go(1); Go(6); var a = w.Hunter.Bow.Flown.FirstOrDefault(); Is($"an arrow into the boards sticks in the boat ({a?.Aboard:F2})", a is { Aboard: not null, Sticks: true }); if (a?.Aboard is { } on) { Is("and goes with it", Exact.Far(a.At, boat.To(on)) < .05f); Go(60); Is("one takes it back", w.Hunter.Bow.Arrows == Bow.Quiver); }
        for (int i = 0; i < 26; i++) Go(1, 0, .04); Go(50, PlayerButtons.Fire); Go(400); Is($"the sea keeps the others ({w.Hunter.Bow.Flown.Count(b => b.Aboard == null && b.Sticks)} left)", w.Hunter.Bow.Flown.All(b => b.Aboard != null || b.Broken));
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["hook"])
{
    // The boat hook: both hands, a lantern at the bow, a long thrust, and a pull that brings the boat to the pier.
    int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    var w = new ProjectGame { Staged = "skiff:out@13" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var boat = MantisProject.Coast.Skiff.Of(w); var h = w.Hunter;
    void Go(int ticks, PlayerButtons press = 0) { for (int i = 0; i < ticks; i++) w.StepCommand(new(Held: press, Pressed: i == 0 ? press : 0)); } void Use(string id) => MantisProject.Coast.Skiff.Handles(w).First(x => x.Id == id).Use(w);
    void At(System.Numerics.Vector3 to) { var d = to - h.Eyes; h.Yaw = Math.Atan2(-d.X, -d.Z); h.Pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)); }
    Go(60); Use("skiff.hook"); Go(40); Is("the hook is in both hands, and the lantern hangs at the bow", h.Hook.Out && h.Lamp.Hung && Exact.Far(h.Lamp.At, h.Feet) > 2); Go(1, PlayerButtons.Fire); Is("the sword stays away", h.Act == Act.Ready && h.Hook.Does == Hooks.Thrusts); float reach = 0; for (int i = 0; i < 34; i++) { Go(1); if (h.Hook.Does != Hooks.Rests) reach = MathF.Max(reach, System.Numerics.Vector3.Distance(h.Eyes, h.Hook.Pole(h.Hook.Ticks).Tip)); }
    Is($"it reaches {reach:F2} m", reach is > 2.3f and < 2.7f); Use("skiff.pull"); Go(16); Is("whoever pulls on the rope has laid it down first", !h.Hook.Out && boat.Pulling > 0 && !h.Lamp.Hung && h.Lamp.Yours); Go(60);
    int pulls = 0; while (boat.Out > 4.0f && !boat.Tied && pulls++ < 60) { Use("skiff.pull"); Go(46); } Is($"{pulls} pulls on the rope bring it near, {boat.Out:F1} m", !boat.Tied); for (int i = 0; i < 90; i++) w.StepCommand(new(MoveY: 1)); 
    Use("skiff.hook"); Go(40); int caught = 0, tries = 0; while (!boat.Tied && tries++ < 12) { At(MantisProject.Coast.Skiff.Post); for (int i = 0; i < 60; i++) { w.StepCommand(new(MoveY: i < 14 ? 1 : 0, Held: i == 0 ? PlayerButtons.Aim : 0, Pressed: i == 0 ? PlayerButtons.Aim : 0)); if (i == 20 && h.Hook.Has == "pier") caught++; } Console.WriteLine($"try {tries}: {h.Hook.Has} boat {boat.Out:F2} m, point {System.Numerics.Vector3.Distance(h.Hook.Pole(0).Tip, MantisProject.Coast.Skiff.Post):F2} m"); }
    Is($"the hook brings it to the post in {tries} strokes, {caught} of them held", boat.Tied && caught > 0); Go(200); Use("skiff.out"); Go(60); Is("on the pier one has the sword and the lantern again, and the hook lies in the boat", !h.Hook.Out && h.Lamp.Yours && !boat.Aboard); Go(12, PlayerButtons.Fire); Is("and the sword cuts", h.Act != Act.Ready);
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["knocks"])
{
    // Those who ask for a ladle have got a whole one, or no answer. What becomes of the boat, by what the hands do.
    foreach (string gives in new[] { "whole", "silent" }) foreach (string does in new[] { "nothing", "bail", "hook .3", "hook .6", "hook .9", "bail and hook .6" })
    {
        var ends = new List<string>(); for (int seed = 0; seed < 4; seed++)
        {
            var w = new ProjectGame { Staged = gives == "whole" ? "skiff:out:whole@20.2" : "skiff:out@20.2" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var boat = MantisProject.Coast.Skiff.Of(w); var knocks = MantisProject.Coast.Knocks.Of(w); var h = w.Hunter; var dice = new Random(seed + 5); int began = -1; float full = 0; string end = "goes on"; float skill = does.Contains("hook") ? float.Parse(does[^2..], System.Globalization.CultureInfo.InvariantCulture) : 0; int waits = 0, strokes = 0;
            for (int i = 0; i < 60 * 200; i++)
            {
                if (knocks.Now == MantisProject.Coast.Knocks.Part.Asks && gives == "whole") MantisProject.Coast.Knocks.Handles(w).FirstOrDefault(x => x.Id == "ladle.give")?.Use(w);
                bool pours = knocks.Now == MantisProject.Coast.Knocks.Part.Pours; if (pours && began < 0) began = i; var press = PlayerButtons.None; double on = 0;
                void Use(string id) => MantisProject.Coast.Skiff.Handles(w).FirstOrDefault(x => x.Id == id)?.Use(w);
                if (began >= 0 && !boat.Aboard) { end = $"sinks after {(i - began) / 60} s"; break; } if (began >= 0 && !pours) { end = $"they go after {(i - began) / 60} s"; break; }
                if (pours && !boat.Busy) { full = MathF.Max(full, boat.Full);
                    if (does.StartsWith("bail") && (skill == 0 || boat.Full > .45f || h.Hook.Change == 0 && !h.Hook.Out && boat.Full > .25f)) { if (h.Hook.Change == 0) Use("skiff.bail"); }
                    else if (skill > 0 && h.Hook.Change == 0) { if (!h.Hook.Out) Use("skiff.hook"); else if (--waits <= 0 && h.Hook.Does == Hooks.Rests) { var all = knocks.Up().Select(p => boat.To(p)).OrderBy(p => Exact.Far(p, h.Feet)).ToList(); if (all.Count > 0) { var d = all[0] - h.Eyes; float off = (1 - skill) * .45f; h.Yaw = Math.Atan2(-d.X, -d.Z) + off * (dice.NextDouble() * 2 - 1); h.Pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) + off * (dice.NextDouble() * 2 - 1); press = gives == "whole" ? PlayerButtons.Aim : PlayerButtons.Fire; waits = (int)(12 + 60 * (1 - skill)); strokes++; } } } }
                w.StepCommand(new(MoveY: on, Held: press, Pressed: press));
            }
            ends.Add($"{end}, {full:P0} full, {strokes} strokes for {knocks.Taken}");
        }
        Console.WriteLine($"{gives,-7}{does,-18}{string.Join(" | ", ends)}");
    }
    return 0;
}
if (args is ["slide"])
{
    // Wet ground: a cut out of a run slides on and reaches further, a short stand before it takes that away, and a sidestep goes a little further.
    Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest@16"); int bad = 0;
    (float Went, float Reach, float Stepped, int Ticks, float Longest) Try(bool rain, int stands, double x)
    {
        Drill.Rains = rain; var w = new ProjectGame(); w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); w.Foes[^1].Feet += new Vector3(0, 50, 0); for (int i = 0; i < 20; i++) w.StepCommand(default); var h = w.Hunter; float longest = 0;
        for (int i = 0; i < 40; i++) w.StepCommand(new(MoveY: 1, Held: PlayerButtons.Sprint)); for (int i = 0; i < stands; i++) w.StepCommand(default);
        var from = h.Feet; var way = h.Ahead; float reach = 0; int ticks = 0; for (int i = 0; i < 50; i++) { var was = h.Feet; w.StepCommand(new(MoveX: i == 0 ? x : 0, Pressed: i == 0 ? PlayerButtons.Fire : 0)); longest = MathF.Max(longest, Exact.Far(was, h.Feet)); if (h.Act == Act.Cut) { if (ticks == 0) ticks = i; var (_, tip) = h.Blade(h.Hilt, h.Point); reach = MathF.Max(reach, Exact.Dot(tip - from, way)); } }
        float went = Exact.Far(from, h.Feet); from = h.Feet; for (int i = 0; i < 60; i++) w.StepCommand(new(MoveX: i == 0 ? 1 : 0, Pressed: i == 0 ? PlayerButtons.Jump : 0)); return (went, reach, Exact.Far(from, h.Feet), ticks, longest);
    }
    void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    var dry = Try(false, 0, 1); var wet = Try(true, 0, 1); var dryStands = Try(false, 22, 1); var stood = Try(true, 22, 1); Console.WriteLine($"dry {dry}\nwet {wet}\ndry, stands first {dryStands}\nwet, stands first {stood}");
    Is("out of a run it slides .3 to .7 m further", wet.Went - dry.Went is > .3f and < .7f); Is("and the steel reaches further", wet.Reach - dry.Reach > .15f); Is("the sword does not answer later", wet.Ticks == dry.Ticks); Is("who stands first cuts as on dry ground", MathF.Abs(stood.Went - dryStands.Went) < .02f && MathF.Abs(stood.Reach - dryStands.Reach) < .02f);
    Is("a sidestep goes 15 to 40 % further", wet.Stepped / dry.Stepped is > 1.15f and < 1.4f); Is("no tick is faster than a run", wet.Longest < Hunter.Run / 60 * 1.7f); Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["skids"])
{
    // A beast that leaps and misses on wet ground slides on past you and turns round later. One that hits does not slide, and on dry ground nothing changes.
    Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest,ape@16"); int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    (float Slid, int Ticks, float Longest) Leaps(bool rain, bool stays, Blow blow)
    {
        Drill.Rains = rain; var w = new ProjectGame(); w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 20; i++) w.StepCommand(default); var ape = w.Foes.OfType<Ape>().First(); var h = w.Hunter; var side = Exact.Right(h.Ahead); float slid = 0, longest = 0; int ticks = 0;
        ape.Begin(blow); int wind = ape.Wind(blow); for (int i = 0; i < 260; i++)
        {
            var was = ape.Feet; w.StepCommand(default); if (!stays && ape.Ticks == wind + 3 && ape.Mood == Mood.Attack && ape.Blow == blow) { h.Feet += side * 4; h.FeetBefore = h.Feet; }
            if (ape.Mood != Mood.Attack || ape.Blow != blow) { if (ticks > 0) break; continue; } if (ape.Ticks <= wind + blow.Strike) continue; ticks++; float went = Exact.Far(was, ape.Feet); slid += went; longest = MathF.Max(longest, went);
        }
        return (slid, ticks, longest);
    }
    var dry = Leaps(false, false, Blow.Leap); var wet = Leaps(true, false, Blow.Leap); var hit = Leaps(true, true, Blow.Leap); Console.WriteLine($"dry {dry}\nwet {wet}\nwet, hits {hit}");
    Is("dry it stands where it lands", dry.Slid < .3f); Is("wet it slides .8 to 2 m on, and stays in reach", wet.Slid is > .8f and < 2); Is("and needs 30 to 70 ticks more", wet.Ticks - dry.Ticks is >= 30 and <= 70); Is("one that hits does not slide", hit.Slid < .3f); Is("no tick is further than 20 cm", wet.Longest < .2f);
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["drift"])
{
    // Fresh snow is slow, trodden snow is quick, new snow fills it again, and the sword never notices.
    Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest@16"); int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); }
    ProjectGame New(bool snow) { Drill.Snows = snow; var w = new ProjectGame(); w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); w.Foes[^1].Feet += new Vector3(0, 50, 0); for (int i = 0; i < 40; i++) w.StepCommand(default); return w; }
    ProjectGame dry = null!; float Go(ProjectGame w, double y, int ticks = 90) { Drill.Snows = w != dry; var from = w.Hunter.Feet; for (int i = 0; i < ticks; i++) w.StepCommand(new(MoveY: y, Held: PlayerButtons.Sprint)); float went = Exact.Far(from, w.Hunter.Feet); for (int i = 0; i < 40; i++) w.StepCommand(default); return went; }
    int Cut(ProjectGame w) { for (int i = 0; i < 60; i++) { w.StepCommand(new(Pressed: i == 0 ? PlayerButtons.Fire : 0)); if (w.Hunter.Act == Act.Cut) return i; } return -1; }
    dry = New(false); var snow = New(true); float dryOn = Go(dry, 1), dryBack = Go(dry, -1), on = Go(snow, 1), back = Go(snow, -1); Console.WriteLine($"dry {dryOn:F2} on {dryBack:F2} back, snow {on:F2} on {back:F2} back");
    Is("fresh snow takes 15 to 30 % of a run", on / dryOn is > .70f and < .85f); Is("the own trail is quicker", back / dryBack > on / dryOn + .08f); var start = dry.Hunter.Feet; for (int k = 0; k < 4; k++) { snow.Hunter.Feet = start; Go(snow, 1); }
    dry.Hunter.Feet = snow.Hunter.Feet = start; float often = Go(snow, 1) / Go(dry, 1); snow.Hunter.Feet = start; for (int i = 0; i < 20; i++) snow.StepCommand(default); Console.WriteLine($"after some times {often:P0}"); Is("after some times it is almost dry ground", often > .93f); int cut = Cut(New(false)); Is("the cut comes at the same tick", cut >= 0 && cut == Cut(New(true)));
    var at = snow.Hunter.Feet; float then = snow.Hunter.Snow.Deep(snow, at); for (int i = 0; i < 60 * 310; i++) snow.StepCommand(default); float now = snow.Hunter.Snow.Deep(snow, at); Console.WriteLine($"deep {then:F2}, five minutes later {now:F2}"); Is("new snow fills it", now > .9f && then < .5f);
    var foes = New(true); var place = foes.Hunter.Feet + new Vector3(6, 0, 0); float before = foes.Hunter.Snow.Deep(foes, place); for (int i = 0; i < 6; i++) { foes.Foes[^1].Feet = place + new Vector3((i % 2) * .8f, 0, 0); foes.StepCommand(default); } Is("a beast treads it down too", before > .9f && foes.Hunter.Snow.Deep(foes, place) < .5f);
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["bow"])
{
    // The bow: out, drawn, shot at a straw mat, let down, an arrow taken back, and the sword again.
    Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest@16"); int bad = 0; var w = new ProjectGame(); w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) w.StepCommand(default); var bow = w.Hunter.Bow; var mat = w.Foes[^1];
    void Go(int ticks, PlayerButtons held = 0, PlayerButtons pressed = 0, double y = 0, double look = 0) { for (int i = 0; i < ticks; i++) w.StepCommand(new(MoveX: 0, MoveY: y, LookY: look, Held: held | (i == 0 ? pressed : 0), Pressed: i == 0 ? pressed : 0)); }
    void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what} | out {bow.Out}, drawn {bow.Drawn}, arrows {bow.Arrows}, mat {mat.Hurt[0]:F1}, {string.Join(" ", bow.Flown.Select(a => $"{a.At:F1}{(a.Sticks ? "!" : "")}"))} you {w.Hunter.Feet:F1} {w.Hunter.Act}"); }
    Go(2, Bow.Key, Bow.Key); Go(40); Is("without one the key opens the scroll", !bow.Out && w.Reading); Go(2, Bow.Key, Bow.Key); Go(40); bow.Give();
    Go(2, Bow.Key, Bow.Key); Go(40); Is("it is in your hands", bow.Out);
    Go(50, PlayerButtons.Fire, PlayerButtons.Fire); Is("drawn, and nothing is cut", bow.Drawn > Bow.Full && w.Hunter.Act == Act.Ready); Go(12); Is("the arrow sticks in the mat", bow.Arrows == 6 && mat.Hurt[0] > 10 && bow.Flown is [{ Sticks: true, In: not null }]);
    Go(40); Go(50, PlayerButtons.Fire, PlayerButtons.Fire); Go(2, PlayerButtons.Fire | PlayerButtons.Aim, PlayerButtons.Aim); Go(40, PlayerButtons.Fire); Go(20); Is("let down, no arrow is lost", bow.Arrows == 6 && bow.Out);
    for (int i = 0; i < 30; i++) w.StepCommand(new(LookX: .05)); Go(20, 0, 0, 0, -.03); Go(50, PlayerButtons.Fire, PlayerButtons.Fire); Go(40); Is("one shot at the ground sticks there", bow.Arrows == 5 && bow.Flown.Count(a => a.Sticks && a.In == null) == 1);
    if (bow.Flown.Find(a => a.In == null) is { } lost) { for (int i = 0; i < 900 && bow.Flown.Contains(lost); i++) w.StepCommand(new(MoveY: Exact.Dot(lost.At - w.Hunter.Feet, w.Hunter.Ahead) > 0 ? 1 : -1)); }
    Is("you take it up again", bow.Arrows == 6);
    Go(20, 0, 0, 0, .040); Go(50, PlayerButtons.Fire, PlayerButtons.Fire); Go(300); var far = bow.Flown.MaxBy(a => Exact.Far(a.At, w.Hunter.Feet))!; Is($"high up it flies far ({Exact.Far(far.At, w.Hunter.Feet):F0} m)", Exact.Far(far.At, w.Hunter.Feet) > 25 && far.Sticks);
    Go(2, PlayerButtons.Aim, PlayerButtons.Aim); Go(30); Is("the sword is back", !bow.Out); Go(4, PlayerButtons.Fire, PlayerButtons.Fire); Is("and it cuts", w.Hunter.Act != Act.Ready);
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["breath"])
{
    // Breath, being thrown, getting up, and a blow that one has learned.
    Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest,ape@16"); int bad = 0; ProjectGame w = null!; Hunter h = null!; int tick = 0;
    void New() { w = new(); w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 4; i++) w.StepCommand(default); h = w.Hunter; w.Ape.Go(Mood.Rest); }
    void Go(int ticks, PlayerButtons held = 0, PlayerButtons pressed = 0, double x = 0) { for (int i = 0; i < ticks; i++) { w.StepCommand(new(MoveX: x, Held: held | (i == 0 ? pressed : 0), Pressed: i == 0 ? pressed : 0)); tick++; } }
    void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what} | {h.Act} {h.Ticks}, breath {h.Guard:F0}, health {h.Health:F0}, eye {h.Eye:F2}, at {h.Feet:F1}, rival {w.Rival?.Here}"); }
    New(); h.Throw(Exact.Scale(h.Ahead, -3.5f), .35f, 5); var from = h.Feet; Go(Hunter.Flies); Is("you fly three metres and more", Exact.Far(from, h.Feet) > 3 && h.Struck(20, w.Ape.Feet, false, "hook") == Answer.Miss); Go(10); Is("you lie", h.Lying && h.Eye < .5f);
    float had = h.Health; h.Struck(20, w.Ape.Feet, false, "leap"); Is("a blow on a lying hunter costs more and does not throw again", had - h.Health > 20 * (w.Rival?.Force ?? 1) && h.Act == Act.Thrown); Go(Hunter.Lies + Hunter.Rises); Is("you stand", h.Act == Act.Ready && h.Eye > 1.5f);
    New(); h.Throw(Exact.Scale(h.Ahead, -3), .35f, 5); Go(Hunter.Flies + 10); Go(2, PlayerButtons.Jump, PlayerButtons.Jump, 1); Is("a roll is quicker", h.Act == Act.Ready && h.Dodging);
    New(); for (int i = 0; i < 4; i++) { w.Ape.Go(Mood.Rest); Go(3, PlayerButtons.Jump, PlayerButtons.Jump, 1); h.Struck(20, w.Ape.Feet, true, "hook"); Go(60); } Is("a blow that passed you twice is known", h.Knows("hook") && !h.Knows("slam"));
    New(); w.Ape.Go(Mood.Stalk); for (int i = 0; i < 12; i++) { w.Ape.Go(Mood.Fall); Go(16, PlayerButtons.Fire, PlayerButtons.Fire); Go(16); } Is("hacking without a pause takes your breath", h.Guard < 40);
    w.Ape.Go(Mood.Rest); Go(200); Is("it comes back", h.Guard > 90);
    // Knee-deep water. The ape rests, so that nothing else moves you. The world is new for each depth.
    (float Far, float Stepped, float Breath, int Heavy, int Thrust) Wades(float depth)
    {
        void Wet(int ticks, PlayerButtons held = 0, PlayerButtons pressed = 0, double y = 0, double x = 0) { for (int i = 0; i < ticks; i++) { w.Ape.Go(Mood.Rest); h.Wade(depth); w.StepCommand(new(MoveX: x, MoveY: y, Held: held | (i == 0 ? pressed : 0), Pressed: i == 0 ? pressed : 0)); } }
        int Until(PlayerButtons held, double y) { int n = 0; Wet(1, held, PlayerButtons.Fire, y); while (h.Act != Act.Recover && n++ < 200) Wet(1, h.Heavy ? 0 : held, 0, y); return n; }
        New(); Wet(40); var a = h.Feet; Wet(60, PlayerButtons.Sprint, 0, 1); float far = Exact.Far(a, h.Feet);
        New(); Wet(40); a = h.Feet; Wet(24, 0, PlayerButtons.Jump, 0, 1); float stepped = Exact.Far(a, h.Feet); Wet(40); h.Guard = 40; Wet(120); float breath = h.Guard;
        New(); Wet(40); int heavy = Until(PlayerButtons.Fire, 0); New(); Wet(40); int thrust = Until(0, 1); return (far, stepped, breath, heavy, thrust);
    }
    var dry = Wades(0); var wet = Wades(.4f); Console.WriteLine($"dry {dry}, wet {wet}");
    Is("water takes the run", wet.Far < dry.Far * .5f); Is("a step aside carries half as far", wet.Stepped < dry.Stepped * .7f && wet.Stepped > dry.Stepped * .4f); Is("breath comes back only on dry ground", dry.Breath > 90 && wet.Breath <= 40);
    Is("a heavy cut takes longer", wet.Heavy >= dry.Heavy + 10); Is("a thrust stays quick", wet.Thrust == dry.Thrust); Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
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
if (args is ["mikoshi"])
{
    // The monk below the ridge: look him up and up, look him down to the feet, strike at him, or look only at the road.
    int bad = 0; Console.WriteLine($"he stands at {MantisProject.Yokai.Mikoshi.At:F2}, his stone at {MantisProject.Yokai.Mikoshi.Stone:F2}");
    foreach (string how in new[] { "up", "over", "cut", "by" })
    {
        var w = new ProjectGame { Staged = "mikoshi:" + how + "@7" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Yokai.MikoshiGuide(how); int near = 0, out_ = 0;
        for (int i = 1; i < 60 * 90 && out_ == 0; i++) { w.StepCommand(guide.Press(w)); float s = Exact.Dot(w.Hunter.Feet - MantisProject.Yokai.Mikoshi.At, MantisProject.Yokai.Mikoshi.On); if (s > -10 && near == 0) near = i; if (s > 20) out_ = i; }
        string fact = w.Fact("mikoshi"); bool right = out_ > 0 && out_ - near < 60 * 60 && w.Hunter.Health >= 100 && guide.Fell == (how == "up") && fact == (how is "over" or "cut" ? how : "") && (how == "by" ? guide.Peak < 5 : how == "cut" || guide.Peak > 6); if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-5} past him after {(out_ - near) / 60f:F0} s, he was {guide.Peak:F1} m high, fell {guide.Fell}, fact '{fact}', health {w.Hunter.Health:F0}, mon {MantisProject.Tale.Town.Mon(w)}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["prints"])
{
    // Wet earth: walk, let somebody read it, go back in the same prints, step onto stone, carry a load, and wait for the rain.
    var w = new ProjectGame { Staged = "prints:rain@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); int wrong = 0; void Is(string what, bool so) { Console.WriteLine($"{(so ? "yes" : "NO ")} {what}"); if (!so) wrong++; }
    for (int i = 0; i < 60 && w.Stage != Stage.Play; i++) w.StepCommand(default); var p = Prints.Of(w); var h = w.Hunter; var start = h.Feet + new System.Numerics.Vector3(-14, 0, 3); h.Place(Ground.On(start), new(-1, 0, 0)); w.StepCommand(default); float load = 0; bool stone = false;
    void Go(float x, float z) { var to = Ground.On(new(start.X + x, 0, start.Z + z)); for (int n = 0; n < 900 && Exact.Far(h.Feet, to) > .06f; n++) { var on = h.Feet + Exact.Scale(Exact.Unit(Exact.Flat(to - h.Feet)), .05f); h.Feet = Ground.On(on, stone ? .3f : 0); h.Load = load; p.Treads(w, h, MantisProject.Hounds.Mark.Sandal, h.Feet, .35f + .55f * load); } }
    Print[] Mine() => [.. p.All.Where(q => q.Who == h)]; Go(-12, 0); Go(-12, 9); int went = Mine().Length; Is($"a print for each step: {went} on 21 m", went is > 24 and < 34); Is("left and right take turns", Mine().Zip(Mine().Skip(1)).All(q => q.First.Left != q.Second.Left));
    long at = 0; var nose = start; int read = 0; float off = 0; while (p.Next(h, at, nose, 1.6f) is { } next) { (at, nose) = (next.Number, next.At); read++; off = MathF.Max(off, MathF.Min(Exact.Far(nose, new(nose.X, 0, start.Z)), Exact.Far(nose, new(start.X - 12, 0, nose.Z)))); } Is($"somebody reads {read} of them in order, round the corner", read == went && Exact.Far(nose, h.Feet) < 1 && off < .3f);
    Go(-12, 0); Go(-6, 0); Is($"back in the same prints leaves {Mine().Length - went} new ones, {Mine().Count(q => q.Again > 0)} deeper", Mine().Length - went <= 4 && Mine().Count(q => q.Again > 0) > 12);
    stone = true; int before = Mine().Length; Go(-6, -5); stone = false; Is("none on stone", Mine().Length == before); load = 1; Go(-6, -12); var deep = Mine()[^3]; Is($"heavy ones are deep: {deep.Deep:0.00}", deep.Deep > .65f); Is("the youngest near the hunter is theirs, and the dog is told only of others", p.Freshest(h.Feet, 2, h) != null && p.Freshest(h.Feet, 2, not: h) is null);
    h.Place(h.Feet, new(-1, 0, 0)); int Left() => Mine().Count(q => q.Clear); int light = 0, heavy = 0; for (int i = 1; i < 60 * 330; i++) { w.StepCommand(default); if (light == 0 && Mine().Count(q => q.Clear && q.Again == 0 && q.Deep < .5f) == 0) light = i / 60; if (heavy == 0 && Left() == 0) heavy = i / 60; } Is($"rain takes light prints after {light} s and the last heavy one after {heavy} s", light is > 60 and < 110 && heavy is > 140 and < 300);
    Console.WriteLine($"{wrong} mistakes"); return wrong;
}
if (args is ["light", ..])
{
    // The light that keeps its distance, on any road by night: does it come, where does it go, and how does it end? Before the mill, before anybody has spoken of it and by day it must not come.
    int bad = 0; var beds = Isle.Beds.ToArray(); var dice = new Mantis.Core.SeededRandom(5); int met = 0, far = 0, tried = 0; var ends = new Dictionary<string, int>();
    foreach (string without in (string[])["mill", "word", "night", ""]) for (int r = 0; r < (without == "" ? beds.Length : 3); r++)
    {
        var bed = beds[r]; if (bed.Count < 24) continue; var at = bed[bed.Count / 2]; if (Isle.Places.Any(q => q.Kind != "view" && Exact.Far(q.At, at) < q.Radius + 20)) at = bed[bed.Count / 3]; var on = bed[Math.Min(bed.Count - 1, bed.Count / 2 + 3)] - at; var w = new ProjectGame { Staged = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"at:{at.X:F1},{at.Z:F1},0@{(without == "night" ? 12 : 22)}") }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
        if (without != "mill") w.Facts["hunt.mill"] = "settled"; if (without != "word") w.Facts["lantern.word"] = "otama"; (w.Facts["mill.night"], w.Facts["walker"]) = ("over", "let"); w.Hunter.Yaw = Math.Atan2(-on.X, -on.Z); var hunt = MantisProject.Hunt.Of("lantern")!; int came = 0, ran = 0; string how = "never"; bool own = false; float went = 0; var start = at;
        for (int i = 0; i < 60 * 240; i++)
        {
            if (w.Running?.Id == "lantern") { if (came == 0) { came = i; start = w.Hunter.Feet; } own |= MantisProject.Yokai.Teahouse.Goal(w) != MantisProject.Yokai.Teahouse.Door; ran++; went = MathF.Max(went, Exact.Far(start, w.Hunter.Feet)); w.StepCommand(hunt.Guide(w, dice, .7f)); } else if (came > 0) { how = w.Fact("rest.lantern") != "" ? "went out" : w.Fact("hunt.lantern"); break; } else { if (i > 60 * 12 && without != "" || i > 60 * 50) break; w.StepCommand(new(MoveY: i % 120 < 90 ? 1 : 0)); }
        }
        if (w.Running?.Id == "lantern") how = "still " + w.Foes.FirstOrDefault(); bool right = without != "" ? came == 0 : came == 0 || !how.StartsWith("still"); if (without == "") { tried++; if (came > 0) { met++; ends[how] = ends.GetValueOrDefault(how) + 1; if (went > 25) far++; } } if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} road {r,2} {(without == "" ? "" : "without " + without),-14} came after {came / 60,3} s, {(own ? "its own way" : "mill road"),-11} led {went,4:F0} m in {ran / 60,3} s: {how}, falls {w.Falls}");
    }
    // Whoever has been led and goes to the mill road in the same night meets it again, and nobody else does. By day somebody in Momiji says where it lives.
    foreach (var (led, comes) in new[] { ("1", true), ("", false) })
    {
        var at = MantisProject.Yokai.Teahouse.Door; var bed = beds.MinBy(b => b.Min(p => Exact.Far(p, at)))!; int near = Enumerable.Range(0, bed.Count).MinBy(i => Exact.Far(bed[i], at)); bool came = false; foreach (int step in (int[])[-3, 3])
        {
            var from = bed[Math.Clamp(near + step, 0, bed.Count - 1)]; var on = at - from; var w = new ProjectGame { Staged = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"at:{from.X:F1},{from.Z:F1},0@22") }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); foreach (var (k, v) in new[] { ("hunt.mill", "settled"), ("lantern.word", "otama"), ("mill.night", "over"), ("walker", "let"), ("lantern.tonight", "1") }) w.Facts[k] = v; if (led != "") w.Facts["lantern.led"] = led;
            w.Hunter.Yaw = Math.Atan2(-on.X, -on.Z); for (int i = 0; i < 60 * 30 && !came; i++) { w.StepCommand(new(MoveY: i % 120 < 90 && Exact.Far(w.Hunter.Feet, from) < 6 ? 1 : 0)); came = w.Running?.Id == "lantern"; }
        }
        if (came != comes) bad++; Console.WriteLine($"{(came == comes ? "yes" : "NO ")} on the mill road, {(led != "" ? "after it has gone home" : "without having been led")}: {(came ? "it comes" : "nobody")}");
    }
    { var w = new ProjectGame { Staged = "place:momiji@11" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); foreach (var (k, v) in new[] { ("hunt.mill", "settled"), ("lantern.word", "otama"), ("lantern.led", "1"), ("mill.night", "over") }) w.Facts[k] = v; for (int i = 0; i < 60 * 60 && w.Fact("lantern.home") == ""; i++) { var one = w.Souls.FirstOrDefault(s => s.Here && s.Id is "otama" or "jinbei" or "kichi"); if (one != null) w.Hunter.Feet = w.Hunter.FeetBefore = one.Feet + new System.Numerics.Vector3(2, 0, 0); w.StepCommand(default); } bool said = w.Fact("lantern.home") != "" && w.Fact("told.teahouse") != ""; if (!said) bad++; Console.WriteLine($"{(said ? "yes" : "NO ")} somebody in Momiji says where it lives: {w.Voice}"); }
    Console.WriteLine($"met on {met} of {tried} roads, led more than 25 m on {far}; {string.Join(", ", ends.Select(e => e.Key + " " + e.Value))}; {bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["under", ..])
{
    // The house under the dam: can one swim there without being stuck, does the room hold whoever walks about in it, and what becomes of the sandals after each ending of the contract?
    int bad = 0; void Is(bool right, string what) { if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {what}"); } var dice = new Mantis.Core.SeededRandom(11); string stage = "";
    ProjectGame New(string s) { stage = s; var w = new ProjectGame { Staged = "underdam:" + s }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); return w; }
    bool Until(ProjectGame w, Func<bool> done, int seconds) { for (int i = 0; i < 60 * seconds; i++) { if (done()) return true; w.StepCommand(default); } return done(); }
    bool Do(ProjectGame w, string id) { var one = MantisProject.Yokai.UnderDam.Handles(w).FirstOrDefault(h => h.Id == id); if (one == null) return false; one.Use(w); return true; }
    {
        var w = New("settled@12"); for (int way = 0; way < 2; way++) for (int r = 0; r < 20; r++)
        {
            // Somebody swims toward the end of the way and looks about while doing it. There and back.
            var from = way == 0 ? MantisProject.Yokai.UnderDam.At(4.9f, .1f, -1.0f) : MantisProject.Yokai.UnderDam.At(MantisProject.Yokai.UnderDam.PoolU, 0, -.2f); var p = from; int t = 0, leg = way == 0 ? 0 : MantisProject.Yokai.UnderDam.Way.Length - 1; bool there = false; float most = 0;
            for (; t < 60 * 30 && !there; t++)
            {
                var goal = leg < 0 ? new(4.4f, -.9f, 0) : MantisProject.Yokai.UnderDam.Way[Math.Clamp(leg, 0, MantisProject.Yokai.UnderDam.Way.Length - 1)]; var at = MantisProject.Yokai.UnderDam.At(goal.X, goal.Z, leg >= MantisProject.Yokai.UnderDam.Way.Length ? 0 : goal.Y); if (Vector3.Distance(p, at) < .35f) leg += way == 0 ? 1 : -1; var to = p + Vector3.Normalize(at - p + new Vector3(dice.Value() - .5f, dice.Value() - .5f, dice.Value() - .5f) * .8f) * 1.4f / 60;
                var next = MantisProject.Yokai.UnderDam.Dives(w, p, to) ?? to; most = MathF.Max(most, Vector3.Distance(p, next)); p = next; var q = MantisProject.Yokai.UnderDam.In(p); there = way == 0 ? q.Y > -.25f && MantisProject.Yokai.UnderDam.Within(p) : q.X < 5.2f;
            }
            if (!there || most > .12f || r == 0) Is(there && most <= .12f, $"swims {(way == 0 ? "in" : "out")} in {t / 60f:F1} s, the largest step {most * 100:F0} cm");
        }
        float far = 0; for (int i = 0; i < 60 * 120; i++) { w.StepCommand(new(MoveX: dice.Value() - .5, MoveY: dice.Value() < .8f ? 1 : -1, LookX: Math.Sin(i / 90.0) * .02)); if (w.Fact("under.in") == "" || MantisProject.Yokai.UnderDam.Of(w).Falls >= 0) break; var q = MantisProject.Yokai.UnderDam.In(w.Hunter.Feet); if (q.X > 24) far = MathF.Max(far, MantisProject.Yokai.UnderDam.Ring(q.X, q.Z)); if (MathF.Abs(q.Y - MantisProject.Yokai.UnderDam.Floor) > .05f) { Is(false, $"stands at {q}"); break; } } Is(far < .95f || w.Fact("under.in") == "", $"walks about in the room, up to {far:F2} of the way to the wall");
    }
    foreach (string end in (string[])["settled", "given", "killed", "bound", "free"])
    {
        // The whole way with the keys: into the pond, under it, out into the room, and back with the sandals.
        var w = New("goes:" + end + "@12"); var guide = new MantisProject.Yokai.UnderDamGuide(); float jump = 0; var eyes = w.Hunter.Eyes; string where = ""; int t = 0; for (; t < 60 * 240 && !guide.Back; t++) { w.StepCommand(guide.Press(w)); float far = Vector3.Distance(eyes, w.Hunter.Eyes); if (far > jump && t > 60) (jump, where) = (far, $"at {MantisProject.Yokai.UnderDam.In(w.Hunter.Eyes):F1}"); eyes = w.Hunter.Eyes; }
        Is(guide.Back && w.Fact("under.has") != "" && jump < .16f && guide.Least > 20, $"{end}: goes in ({guide.In / 60} s) and comes back with them after {t / 60} s, least breath {guide.Least:F0}, largest step {jump * 100:F0} cm {where}{(guide.Back ? "" : $", stands at {MantisProject.Yokai.UnderDam.In(w.Hunter.Eyes):F2} been {guide.Been}, swims {w.Hunter.Swims}")}");
    }
    {
        // Saved every five seconds on the way there and back, and loaded into a new game: one still gets the sandals. Whoever was in the passage stands on the dam then, above it.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var keep = typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!;
        var w = New("goes:settled@12"); var guide = new MantisProject.Yokai.UnderDamGuide(); for (int t = 0; t < 60 * 60 && !guide.Back; t++)
        {
            w.StepCommand(guide.Press(w)); if (t % 300 != 150) continue; string json = ((System.Text.Json.Nodes.JsonObject)keep.Invoke(w, null)!).ToJsonString(), swims = $"{w.Hunter.Swims}, in '{w.Fact("under.in")}'"; var g = New("goes:settled@12"); start.Invoke(g, [System.Text.Json.Nodes.JsonNode.Parse(json)]);
            g.StepCommand(default); var at = MantisProject.Yokai.UnderDam.In(g.Hunter.Feet); int falls = g.Falls, i = 0; var again = new MantisProject.Yokai.UnderDamGuide(); for (; i < 60 * 120 && !again.Back; i++) g.StepCommand(again.Press(g));
            Is(again.Back && g.Fact("under.has") != "" && g.Falls == falls, $"saved after {t / 60} s (swims {swims}), loaded at {at:F1}, back with them after {i / 60} s, falls {g.Falls - falls}{(again.Back ? "" : $", stands at {MantisProject.Yokai.UnderDam.In(g.Hunter.Eyes):F1}, swims {g.Hunter.Swims}, in '{g.Fact("under.in")}', health {g.Hunter.Health:F0}")}");
        }
    }
    foreach (var (end, hour, ends, suzu) in new[] { ("settled", "20.8", "fetched", ""), ("free", "18.6", "fetched", "free"), ("given", "20.8", "fetched", ""), ("killed", "20.8", "kept", ""), ("bound", "20.8", "kept", "") })
    {
        var w = New("bank:" + end + "@12"); Is(Do(w, "under.head") && Until(w, () => w.Fact("hands.breath") != "", 15), $"{end}: one learns to hold the breath: {w.Fact("hands.breath")}");
        w = New(end + "@12"); w.StepCommand(default); Is(w.Fact("under.in") != "" && Until(w, () => w.VoiceTicks == 0 && MantisProject.Yokai.UnderDam.Of(w).Stands > 420, 30), $"{end}: one stands in the room, {(MantisProject.Yokai.UnderDam.Home(w) ? "and it is at home" : "and nobody is there")}");
        Is(Do(w, "under.turn"), $"{end}: one turns the sandals over"); Is(Do(w, "under.take"), $"{end}: one takes them"); if (w.Fact("under.has") == "") { Is(Until(w, () => MantisProject.Yokai.UnderDam.Asks(w), 6), $"{end}: it asks"); w.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); } Is(w.Fact("under.has") != "", $"{end}: they are with one");
        w = New("door:" + end + "@" + hour); w.Facts.Remove("under.at"); w.Facts["under.has"] = "1"; Is(Do(w, "under.door"), $"{end}: one puts them at the door"); var said = new List<string>(); int took = 0; for (; took < 60 * 150 && w.Fact("under.end") == ""; took++) { w.StepCommand(default); if (w.VoiceTicks > 0 && (said.Count == 0 || said[^1] != w.Voice)) said.Add(w.Voice); } Is(w.Fact("under.end") == ends && w.Fact("mill.suzu") == suzu, $"{end}: after {took / 60} s {w.Fact("under.end")}. {string.Join(" / ", said)}");
        for (int i = 0; i < 60 * 60; i++) w.StepCommand(default); var house = MantisProject.Yokai.MillHouse.Of(w); Is(MantisProject.Yokai.UnderDam.Lie(w) == (ends == "fetched") && !MantisProject.Yokai.UnderDam.Of(w).Lifted, $"{end}: a minute later {house.Doing}, the shutter is {(house.Shut < .5f ? "open" : "closed")}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["wet", ..])
{
    // The wet woman: what becomes of whoever runs, circles, leaves the stone, goes back in their own prints, refuses, brings it back, or puts it down at once.
    int bad = 0; foreach (string how in args.Length > 1 ? args[1..] : ["runs", "circle", "stone", "back", "refuses", "gives", "down", "beside"])
    {
        var w = new ProjectGame { Staged = "wetwoman:road@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Yokai.WetWomanGuide(how); int until = 0; float jump = 0; System.Numerics.Vector3 was = default; string mood = "";
        for (int i = 1; i < 60 * 200 && until == 0; i++)
        {
            w.StepCommand(guide.Press(w)); var n = MantisProject.Yokai.WetWoman.Of(w); if (Environment.GetEnvironmentVariable("EACH") != null && i % 120 == 0) Console.WriteLine($"  {i / 60} s {n} at {n.Feet:F1} hunter {w.Hunter.Feet:F1} walked {n.Walked:F0} health {w.Hunter.Health:F0} offer {w.Offer?.Id}");
            if (n.Here && mood == n.Mood.ToString()) jump = MathF.Max(jump, Exact.Far(was, n.Feet)); (was, mood) = (n.Feet, n.Mood.ToString()); if (w.Fact("wet") != "" || guide.Woke || how is "refuses" && n.Mood == MantisProject.Yokai.Wets.Under || how is "stone" or "back" && n.Mood == MantisProject.Yokai.Wets.Gone) until = i;
        }
        string end = w.Fact("wet"); bool right = how switch { "runs" => guide.Woke && end == "", "circle" => end == "fed" && guide.Crossed, "stone" => end == "" && !guide.Woke && until > 0 && guide.Moods.Contains("Coils"), "back" => !guide.Woke && until > 0 && guide.Moods.Contains("Seeks"), "refuses" => end == "" && !guide.Woke && until > 0, "gives" => end == "fed" && !guide.Woke, "down" => end == "bound" && !guide.Woke, _ => end == "fed" && !guide.Woke } && jump < .4f; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-8} after {until / 60} s, wet '{end}', guards '{w.Fact("wet.guards")}', health {w.Hunter.Health:F0}, taken {w.Taken:F0}, nearest {guide.Nearest:F1} m, largest step {jump:F2} m; {string.Join(" ", guide.Moods)}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["silk", ..])
{
    // The silk house: take the threads off and lay them on one of three things, cut them, go on resting, go in at the back, cut in the loft, or stay on the road.
    int bad = 0; string[] all = ["post", "rack", "roller", "cuts", "stays", "sneaks", "slashes", "by"];
    foreach (string how in args.Length > 1 ? args[1..] : all)
    {
        var w = new ProjectGame { Staged = "silk:" + (how is "by" or "sneaks" ? "road" : "guide") + "@19.5" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Yokai.SilkGuide(how); int until = 0; float jump = 0; int limit = how is "cuts" or "stays" or "by" ? 60 * 75 : 60 * 360; var moods = new List<string>();
        for (int i = 1; i < limit && until == 0; i++) { w.StepCommand(guide.Press(w)); var n = MantisProject.Yokai.Silk.Of(w); if (Environment.GetEnvironmentVariable("EACH") != null && i % 240 == 0) Console.WriteLine($"  {i / 60} s {n.Mood} {MantisProject.Yokai.Silk.In(w.Hunter.Feet):F2} hears {n.Hears:F2} left {n.Left} works {n.Works} offer {w.Offer?.Id}"); if (moods.Count == 0 || moods[^1] != n.Mood.ToString()) moods.Add(n.Mood.ToString()); if (guide.Caught == 0) jump = MathF.Max(jump, Exact.Far(w.Hunter.Feet, w.Hunter.FeetBefore)); var p = MantisProject.Yokai.Silk.In(w.Hunter.Feet); if (w.Fact("silk") != "" && p.Z > 10 || how == "by" && p.X > 13 || how == "stays" && guide.Caught > 0 || how == "rack" && n.Mood == MantisProject.Yokai.Reeling.Dark && p.Z > 10) until = i; }
        string fact = w.Fact("silk"); bool right = how switch { "post" or "roller" or "sneaks" => fact == "opened" && guide.Caught == 0, "rack" => MantisProject.Yokai.Silk.State(w).Count(c => c == 'o') >= 1 && guide.Caught == 0, "slashes" => fact == "cut", "stays" => guide.Caught == 1 && guide.Most >= 6, "cuts" => fact == "" && w.Fact("silk.cut") == "1", _ => fact == "" && guide.Caught == 0 && guide.Most == 0 } && w.Hunter.Health >= 90 && jump < .5f; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-7} after {(until > 0 ? until : limit) / 60f:F0} s, {guide.Most} threads, fact '{fact}', bundles {MantisProject.Yokai.Silk.State(w)}, nights {guide.Caught}, she came {guide.Came}, largest step {jump:F2} m, at {MantisProject.Yokai.Silk.In(w.Hunter.Feet):F1}; {string.Join(" ", moods)}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["beans"])
{
    // Somebody washes beans beside the road to the mill: stand still and turn slowly, turn fast, run after the sound, or walk on.
    int bad = 0;
    foreach (string how in new[] { "still", "fast", "runs", "by" })
    {
        var w = new ProjectGame { Staged = "beans:" + how + "@10" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Yokai.BeansGuide(how); int near = 0, out_ = 0; bool rolled = false;
        for (int i = 1; i < 60 * 120 && out_ == 0; i++) { w.StepCommand(guide.Press(w)); rolled |= w.Beans.Mood == MantisProject.Yokai.BeanMood.Rolls; if (near == 0 && w.Beans.Here) near = i; if (how == "fast" && rolled && w.Beans.Ticks > 340 || w.Fact("beans") == "lifted" || MantisProject.Yokai.Walker.On(w.Hunter.Feet).S > MantisProject.Yokai.Beans.To + 8) out_ = i; }
        string fact = w.Fact("beans"); bool right = near > 0 && out_ > 0 && out_ - near < 60 * 60 && rolled == (how == "fast") && fact == (how == "still" ? "lifted" : "") && (how != "runs" || guide.Moves >= 3); if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-6} over after {(out_ - near) / 60f:F0} s, it moved {guide.Moves} times and was behind you for {guide.Behind / 60f:F0} s, rolled {rolled}, fact '{fact}' {MantisProject.Yokai.Beans.Left(w)?.At:F2}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["whiteout"])
{
    // The storm: who follows the prints comes over dry, who goes straight or after the bark falls, and all four ends can be reached.
    int bad = 0;
    foreach (string how in new[] { "settled", "bound", "killed", "gone", "nobody", "bark" })
    {
        var w = new ProjectGame { Staged = "whiteout:" + how + "@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Hounds.WhiteoutGuide(how); var n = MantisProject.Hounds.Whiteout.Of(w); int over = 0; string last = "";
        for (int i = 0; i < 60 * 170; i++) { w.StepCommand(guide.Press(w)); if (over == 0 && n.Ends != "") over = i; if (args.Length > 1 || Environment.GetEnvironmentVariable("SAY") != null) { string now = $"{n.Now} falls {n.Falls}"; if (now != last) Console.WriteLine($"   {i} {now} along {MantisProject.Hounds.Vixen.Along(w.Hunter.Feet):F0} dog {Exact.Far(w.Dog.Feet, w.Hunter.Feet):F0} m {w.Dog.Mood}"); last = now; } }
        string end = w.Fact("fox.end"); bool dry = how is not ("nobody" or "bark"), right = end == (dry ? how : "settled") && n.Falls == 0 == dry && !w.Hunter.Seated && !w.Dog.Lies && w.Dog.Mood != MantisProject.Hounds.Dogs.Away && w.Hunter.Health == 100; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-7} ends '{end}' after {over / 60} s, {n.Falls} falls, along {MantisProject.Hounds.Vixen.Along(w.Hunter.Feet):F0}, dog {w.Dog.Mood} {Exact.Far(w.Dog.Feet, w.Hunter.Feet):F0} m away, {n.Now}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["road", ..])
{
    // rounds.cs -- road [runs]: the armour without an army on the road to the coast. Teachers, one who posts it, fighters, one who walks past, and one who takes it as far as the marsh.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 24, wrong = 0; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        string how = (k % 6) switch { 0 => "walk", 1 => "home", 2 => "post", 3 or 4 => "fight", _ => "teach" }; float skill = how == "fight" ? k % 12 < 6 ? .4f : .85f : .8f + .02f * (k % 7);
        var w = new ProjectGame { Staged = (how == "home" ? "longroads:walk" : "longroads:drill") + "@20.5" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.RoadGuide(how, skill, k); int met = 0, over = 0; string moods = ""; var was = MantisProject.Blade.Alone.Away; var m = MantisProject.Blade.Nights.Of(w).Lost; long from = -1, taught = -1; float near = 999;
        while (w.Tick < 60 * (how == "home" ? 900 : 240) && over < 240)
        {
            w.StepCommand(guide.Press(w)); m = MantisProject.Blade.Nights.Of(w).Lost; if (m.Mood != was) { if (was == MantisProject.Blade.Alone.Away) { met++; from = w.Tick; } was = m.Mood; if (!moods.EndsWith(m.Mood.ToString())) moods += " " + m.Mood; } if (m.Mood == MantisProject.Blade.Alone.Listens && taught < 0) taught = w.Tick - from; if (m.Stands) near = MathF.Min(near, Vector3.Distance(m.Feet, w.Hunter.Feet));
            string lost = w.Fact("road.lost"); bool done = how switch { "walk" => near < 6 && Vector3.Distance(m.Feet, w.Hunter.Feet) > 30, "home" => lost == "home", "post" => lost.StartsWith("posted"), "fight" => lost == "fell", _ => m.Mood == MantisProject.Blade.Alone.Follows && m.Ticks > 1200 }; if (done || w.Falls > 2) over++;
        }
        bool fine = over >= 240 && (w.Falls == 0 || how == "fight") && met >= 1; if (!fine) Interlocked.Increment(ref wrong); lines[k] = $"{(fine ? "" : "WRONG ")}{k,3} {how,-5} skill {skill:F2} {w.Tick / 60,4}s met {met} taught after {taught / 60}s falls {w.Falls} damage {w.Taken:F0} cuts {w.Hits} nearest {near:F1} fact {w.Fact("road.lost")} |{(moods.Length > 200 ? moods[..200] : moods)}{(fine ? "" : $" {m} you {w.Hunter.Feet:F1}")}";
    });
    foreach (string line in lines) Console.WriteLine(line); Console.WriteLine(wrong == 0 ? "The road is as it should be." : $"{wrong} WRONG"); return wrong;
}
if (args is ["visit"])
{
    // rounds.cs -- visit: the kappa on a dry road, that only asks. Each question answered, not answered, blocked from too early, and a bowed neck cut.
    int bad = 0; foreach (string blow in MantisProject.Yokai.Kappa.Questions) foreach (string how in new[] { "right", "nothing", "far", "insult" })
    {
        var w = new ProjectGame { Staged = "at:2,-284,90@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 30; i++) w.StepCommand(default); var h = w.Hunter; var k = new MantisProject.Yokai.Kappa(w, 3); w.Foes.Add(k);
        var stands = Ground.On(h.Feet + Exact.Scale(h.Ahead, 3.1f)); k.Visits(Ground.On(h.Feet + Exact.Scale(h.Ahead, 9)), stands); int asked = 0, bows = 0; bool cut = false; float least = 1; bool? first = null; string moods = ""; var was = k.Mood; int t = 0;
        for (; t < 60 * 70 && !k.Left; t++)
        {
            if (h.Act == MantisProject.Blade.Act.Ready && k.Ask(blow)) asked++; if (k.Reply is { } r && first == null) first = r; if (k.Mood != was) { was = k.Mood; moods += " " + was; if (was == MantisProject.Yokai.KappaMood.Bow) bows++; } least = Math.Min(least, k.Motion.Full);
            var to = k.Head - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); var c = new PlayerCommand(LookX: -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .3, -.12, .12), LookY: Math.Clamp((pitch - h.Pitch) * .3, -.12, .12));
            // Whoever did nothing learns it the second time.
            bool answers = how != "nothing" || asked > 1; int n = k.Ticks; if (how == "far" && asked == 1 && n is > 4 and < 60) c = c with { MoveY = -1 };
            else if (answers) c = k.Mood switch { MantisProject.Yokai.KappaMood.Push when n is 24 => c with { MoveX = 1, Held = PlayerButtons.Jump, Pressed = PlayerButtons.Jump }, MantisProject.Yokai.KappaMood.Leap when n is 38 => c with { MoveX = 1, Held = PlayerButtons.Jump, Pressed = PlayerButtons.Jump }, MantisProject.Yokai.KappaMood.Swipe when n is >= 20 and < 33 => c with { Held = PlayerButtons.Aim }, MantisProject.Yokai.KappaMood.Reach when n is >= 33 and < 44 => c with { Held = PlayerButtons.Aim }, _ => c };
            if (how == "insult" && !cut && k.Mood == MantisProject.Yokai.KappaMood.Bow && n > 60) { cut = true; k.Wound(MantisProject.Yokai.Kappa.Skull, 20, k.Head, "blade"); } w.StepCommand(c);
        }
        bool fine = k.Left && k.Health >= 60 && least < .15f && w.Falls == 0 && how switch { "right" => asked == 1 && w.Taken == 0, "nothing" => asked >= 2 && first == false, "insult" => bows == 2 && asked >= 2, _ => asked >= 1 }; if (!fine) bad++; Console.WriteLine($"{(fine ? "" : "WRONG ")}{blow} {how}: asked {asked}, first {first}, bows {bows}, damage {w.Taken:F0}, gone after {t / 60} s |{moods}{(fine ? "" : " " + k)}");
    }
    Console.WriteLine(bad == 0 ? "It asks, is answered and goes." : $"{bad} WRONG"); return bad;
}
if (args is ["wheel", ..])
{
    // rounds.cs -- wheel [runs]: the burning wheel on the pass road.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 30, wrong = 0; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        string how = (k % 6) switch { 0 => "aside", 1 => "none", 2 => "out", 3 => "steps", _ => "up" }; float skill = .45f + .1f * (k / 6 % 6); var w = new ProjectGame { Staged = "longroads:wheel@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.WheelGuide(how, skill, k); var m = MantisProject.Blade.Nights.Of(w).Wheel; string moods = ""; var was = MantisProject.Blade.Rolls.Away; int over = 0; long from = -1, down = -1;
        while (w.Tick < 60 * 200 && over < 60)
        {
            w.StepCommand(guide.Press(w)); m = MantisProject.Blade.Nights.Of(w).Wheel; if (m.Mood != was) { was = m.Mood; if (from < 0) from = w.Tick; moods += " " + m.Mood; if (m.Mood == MantisProject.Blade.Rolls.Lies && down < 0) down = w.Tick - from; } if (w.Fact("road.wheel") != "" || w.Falls > 1) over++;
        }
        string end = w.Fact("road.wheel"); bool fine = how switch { "aside" => end == "passed" && w.Taken == 0, "none" => w.Taken > 0, "steps" => end is "up" or "passed", "out" => end == "out", _ => end == "up" }; if (!fine) Interlocked.Increment(ref wrong); lines[k] = $"{(fine ? "" : "WRONG ")}{k,3} {how,-5} skill {skill:F2} {(w.Tick - from) / 60,4}s down after {down / 60}s passes {m.Passes} falls {w.Falls} damage {w.Taken:F0} cuts {w.Hits} end '{end}' |{(moods.Length > 220 ? moods[..220] : moods)}{(fine ? "" : $" {m} you {w.Hunter.Feet:F1}")}";
    });
    foreach (string line in lines) Console.WriteLine(line); Console.WriteLine(wrong == 0 ? "The wheel is as it should be." : $"{wrong} WRONG"); return wrong;
}
if (args is ["next", ..])
{
    // rounds.cs -- next: somebody who knows only the line and the point of Blade.Steps ends the story of the marsh, by day and by night, opens the ice and holds the wind. Over the stones the hands of LeapGuide lead, and only the lines are looked at.
    int wrong = 0; foreach (var (tale, stage, end) in new[] { ("marsh", "marsh:road@12", "marsh.end"), ("marsh", "marsh:road@21", "marsh.end"), ("sister", "sister@12", "sister.seen"), ("saddle", "saddle:@12", "saddle.hat"), ("stones", "windstones:goes@12", "windstones.all") })
    {
        var g = new ProjectGame { Staged = stage }; g.Reset(); if (tale == "sister") g.Facts["hands.warm"] = "given"; g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); string was = ""; int same = 0, t = 0, none = 0; MantisProject.Blade.LeapGuide? leaps = null; Console.WriteLine($"{tale} {stage}");
        for (; t < 60 * 900 && g.Fact(end) == ""; t++)
        {
            var h = g.Hunter; if (MantisProject.Blade.Steps.Next(g, tale) is not { } next) { if (++none < 900) { g.StepCommand(default); continue; } Console.WriteLine($"   {t / 60} s: nothing to do"); break; } if (next.Do != was) { was = next.Do; same = 0; Console.WriteLine($"   {t / 60} s, {Exact.Far(next.At, h.Feet):0} m: {was}"); } if (++same > 60 * 150) { Console.WriteLine("   stands still"); break; }
            if (tale == "stones" && !was.StartsWith("[look]")) { g.StepCommand((leaps ??= new()).Press(g)); continue; }
            if (was.StartsWith("Wait")) { g.Hour = 21; continue; } var d = next.At - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; float far = Exact.Length(Exact.Flat(d)); bool near = far < 1.5f; var key = was.StartsWith("[lamp]") ? HandLamp.Key : PlayerButtons.Interact; bool press = t % 40 == 0 && (g.Offer != null || was.StartsWith("[lamp]"));
            if (was.StartsWith("[guard]") && tale == "saddle") { bool holds = MantisProject.Blade.Saddle.Comes(g) < 70 || near; if (near) { var into = MantisProject.Blade.Saddle.Ahead(MantisProject.Blade.Saddle.Stands + 2.6f); yaw = Math.IEEERemainder(Math.Atan2(-into.X, -into.Z) - h.Yaw, Math.Tau); pitch = -h.Pitch; } g.StepCommand(new(MoveY: near || holds ? 0 : .8, MoveX: !near && same % 300 > 200 ? .7 : 0, LookX: -Math.Clamp(yaw * .2, -.09, .09), LookY: Math.Clamp(pitch * .2, -.09, .09), Held: holds ? PlayerButtons.Aim : 0, Pressed: holds && t % 60 == 0 ? PlayerButtons.Aim : 0)); continue; }
            g.StepCommand(new(MoveY: near || Math.Abs(yaw) > .8 ? 0 : .8, MoveX: same % 600 > 480 ? .7 : 0, LookX: -Math.Clamp(yaw * .2, -.09, .09), LookY: Math.Clamp(pitch * .2, -.09, .09), Held: press ? key : 0, Pressed: press ? key : 0));
        }
        bool fine = g.Fact(end) != ""; if (!fine) wrong++; Console.WriteLine($"   {(fine ? "ok" : "WRONG")} after {t / 60} s, {end} is '{g.Fact(end)}', falls {g.Falls}");
    }
    Console.WriteLine($"{wrong} wrong"); return wrong == 0 ? 0 : 1;
}
if (args is ["keys", ..])
{
    // rounds.cs -- keys: who has never fought before is told the keys at the moment they are needed. One stands still, one only cuts, one does what the words say, and one also leaves the strokes on the ground before the blow is there (Blade/Lands.cs). Prints what each of them reads, and when.
    // Whoever takes three blows of the same kind has to have been told what answers it.
    int wrong = 0; (string Name, string Stage)[] meets = [("first hunt", "litter"), ("soldiers", "marsh:fight:south@22"), ("armour", "longroads:fight@22"), ("askers", "longroads:ask@21"), ("woman", "wetwoman:road@15"), ("lantern", "hunt:lantern:fight@21"), ("boars", "wary:boars:runs@10"), ("abbot", "hunt:tengu:fight@20"), ("guest", "hunt:water:fight@22"), ("lord", "hunt:lord:fight@21"), ("sarugami", "hunt:sarugami:fight@21"), ("satori", "hunt:satori:fight@20"), ("salamander", "hunt:temple:fight@12"), ("nurse", "hunt:roots:fight@12"), ("kappa", "hunt:mill:fight@20.6")];
    foreach (var (name, stage) in meets) foreach (string does in new[] { "nothing", "cuts", "reads", "signs" })
    {
        if (args.Length > 1 && !args[1..].Contains(name)) continue;
        var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var hits = new Dictionary<string, int>(); var said = new List<string>(); string was = "", now = ""; bool fire = false; int holds = 0; float taken = 0; int began = -1, until = 0; long lastLine = 0; var marsh = new MarshGuide("south", .8f, 1); var asks = new MantisProject.Blade.AskGuide("kill", .8f, 1); var wet = new MantisProject.Yokai.WetWomanGuide("beside"); var pilot = new Pilot(g, 5, .8f);
        for (int t = 0; t < 60 * 150 && g.Falls == 0; t++)
        {
            var h = g.Hunter; var foe = g.Foes.Where(f => f.Hostile).MinBy(f => Exact.Far(f.Feet, h.Feet)); PlayerCommand c = default; bool signs = does == "signs", reads = does == "reads" || signs;
            if (foe == null && began < 0) c = stage.StartsWith("marsh") ? marsh.Press(g) : stage.StartsWith("longroads:ask") ? asks.Press(g) : stage.StartsWith("wetwoman") ? wet.Press(g) : pilot.Think();
            else if (foe != null)
            {
                if (began < 0) began = t; if (t - began > 60 * 60) break; var d = foe.Heart - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau); c = new(LookX: -Math.Clamp(yaw * .2, -.13, .13)); int soon = foe.Soon; if (soon is >= 0 and < 7) holds = t + 14; if (h.SinceParry < 3) holds = 0; bool cut = does == "cuts" || fire && soon < 0 && (foe.Open || h.SinceParry < 50 || t % 150 < 25);
                if (reads && now.Contains("[guard]") && t < holds) c = c with { Held = PlayerButtons.Aim }; else if (reads && now.Contains("[step]") && soon == 6) c = c with { MoveX = 1, Held = PlayerButtons.Jump, Pressed = PlayerButtons.Jump }; else if (reads && t == until - 200) c = c with { Held = HandLamp.Key };
                if (signs && foe.Marks is { } lands && lands.In > -lands.Stays && !(foe.CanTurn && now.Contains("[guard]") && t < holds) && lands.Leave(h.Feet) is { Out: < .35f } leave)
                {
                    // Whoever sees the strokes needs a third of a second to understand them.
                    if (lands.Of - lands.In > 20) { var to = leave.Way; double fx = -Math.Sin(h.Yaw), fz = -Math.Cos(h.Yaw); c = new(LookX: c.LookX, MoveY: Math.Clamp(to.X * fx + to.Z * fz, -1, 1), MoveX: Math.Clamp(to.X * -fz + to.Z * fx, -1, 1)); if (lands.In is < 9 and > 3 && leave.Out < 0) c = c with { Held = PlayerButtons.Jump, Pressed = PlayerButtons.Jump }; }
                }
                else if (cut) c = c with { MoveY = Exact.Far(foe.Feet, h.Feet) > 1.5f ? 1 : 0, Held = t % 30 == 0 ? PlayerButtons.Fire : 0, Pressed = t % 30 == 0 ? PlayerButtons.Fire : 0 };
            }
            if (args.Contains("tell") && foe != null && does == (args.Contains("signs") ? "signs" : "reads")) Console.WriteLine($"{(foe.Marks is { } mk ? $"{mk.In} out {mk.Leave(h.Feet).Out:0.0} feet {h.Feet:0.0}" : "")} {t} soon {foe.Soon} act {h.Act} {h.Ticks} guards {h.Guarding} far {Exact.Far(foe.Feet, h.Feet):0.0} held {c.Held} parry {h.SinceParry} hurt {h.SinceHurt} {foe}");
            g.StepCommand(c); if (g.LineTicks > 0 && (g.Line != was || g.LineTicks > lastLine)) { was = g.Line; if (began >= 0) { said.Add($"{(t - began) / 60f:0.0} s {g.Line}"); fire |= g.Line.Contains("[fire]"); if (g.Line.Contains("[guard]") || g.Line.Contains("[step]")) now = g.Line; if (g.Line.Contains("[dog]")) until = t + 240; } } lastLine = g.LineTicks;
            if (g.Taken > taken) { taken = g.Taken; string how = g.Hunter.LastBlow; hits[how] = hits.GetValueOrDefault(how) + 1; } 
        }
        int most = hits.Count == 0 ? 0 : hits.Values.Max(); bool told = most < 3 || said.Any(x => x.Contains('[') || x.Contains("run in") || x.Contains("Keep still")); if (!told) wrong++;
        Console.WriteLine($"{(told ? "ok   " : "WRONG")} {name,-11} {does,-8} hurt {g.Taken,4:0} by {string.Join(" ", hits.Select(x => $"{x.Key} {x.Value}"))}"); foreach (string x in said) Console.WriteLine("        " + x);
    }
    Console.WriteLine($"{wrong} wrong"); return wrong == 0 ? 0 : 1;
}
if (args is ["ask", ..])
{
    // rounds.cs -- ask [runs]: the three on the long road who ask for the sword.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 35, wrong = 0; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        string how = (k % 7) switch { 0 => "past", 1 => "turn", 2 => "win", 3 => "kill", 4 => "dark", 5 => "rice", _ => "draw" }; float skill = .5f + .1f * (k / 7 % 5); var w = new ProjectGame { Staged = "longroads:ask@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.AskGuide(how, skill, k); string moods = "", said = "", voice = ""; var was = MantisProject.Blade.Asks.Away; int over = 0, from = -1; float early = 0; bool first = false;
        while (w.Tick < 60 * 200 && over < 60)
        {
            w.StepCommand(guide.Press(w)); var t = MantisProject.Blade.Nights.Of(w).Three; if (t.Mood != was) { was = t.Mood; if (from < 0) from = w.Tick; moods += " " + t.Mood; } if (w.Voice != voice && w.VoiceTicks > 0) { voice = w.Voice; said += voice.Contains("sword") ? "1" : voice.Contains("root") ? "2" : voice.Contains("Excuse") ? "3" : voice.Contains("Oh,") ? "4" : voice.Contains("Hyogo?") ? "5" : voice.Contains("Thank") ? "6" : voice.Contains("only asked") ? "7" : voice.Contains("three of us") ? "8" : ""; }
            if (t.Mood is MantisProject.Blade.Asks.Asks or MantisProject.Blade.Asks.Ready) early = w.Taken; if (t.Men[0].Strikes && !first && moods.Contains("Ready") == false && how == "turn") { first = true; if (t.Men[1].Age < 1) early = 99; } if (from >= 0 && t.Mood == MantisProject.Blade.Asks.Away || w.Falls > 2) over++;
        }
        string end = w.Fact("road.three"); bool fine = early == 0 && said.StartsWith('1') && how switch { "past" => end == "passed" && w.Taken == 0 && said == "12", "rice" => end == "rice" && said == "18", "dark" => end is "dark" or "beaten" or "passed" && said.Contains('5'), "kill" => end == "dead" && said.Contains('7') || end == "beaten" && said.Contains('4'), "draw" => end is "dead" or "beaten" && said.Contains('4'), _ => end is "beaten" or "passed" }; if (!fine) Interlocked.Increment(ref wrong); lines[k] = $"{(fine ? "" : "WRONG ")}{k,3} {how,-5} skill {skill:F2} {(w.Tick - from) / 60,4}s falls {w.Falls} damage {w.Taken:F0} cuts {w.Hits} said {said} end '{end}' |{moods} {(fine ? "" : string.Join(", ", (object[])MantisProject.Blade.Nights.Of(w).Three.Men) + $" you {w.Hunter.Feet:F1}")}";
    });
    foreach (string line in lines) Console.WriteLine(line); Console.WriteLine(wrong == 0 ? "The three are as they should be." : $"{wrong} WRONG"); return wrong;
}
if (args is ["sold"])
{
    // rounds.cs -- sold: one of the three by day at the salt pans. He speaks once, or he gets up and goes to the other pan.
    int bad = 0; foreach (string how in new[] { "sold@15", "sold-dead@15", "sold@21" })
    {
        var w = new ProjectGame { Staged = "longroads:" + how }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var moku = MantisProject.Blade.Nights.Of(w).Moku; int offers = 0, walked = 0; string said = "", at = ""; for (int i = 0; i < 1500; i++) { w.StepCommand(new()); var h = moku.Handles().FirstOrDefault(); if (i == 60) { at = $"{moku.Here} {moku.Feet} hour {w.Hour:F1} you {w.Hunter.Feet} tick {w.Tick} three {w.Fact("road.three")}"; } if (i is 60 or 900 && h != null) { offers++; h.Use(w); if (w.VoiceTicks > 0) said = w.Voice; } if (moku.Goes) walked++; }
        bool fine = how switch { "sold@15" => offers == 1 && walked == 0 && said.Contains("sold"), "sold-dead@15" => offers >= 1 && walked > 200 && !said.Contains("sold"), _ => offers == 0 && !moku.Here }; if (!fine) bad++; Console.WriteLine($"{(fine ? "" : "WRONG ")}{how} offers {offers} walked {walked} said {said} | {at}");
    }
    return bad;
}
if (args is ["tri"]) { Console.WriteLine(string.Join(" ", MantisProject.Blade.RankShape.Triangles) + " | " + MantisProject.Blade.RankShape.Pieces); return 0; }
if (args is ["marsh", ..])
{
    // rounds.cs -- marsh [runs]: the firefly marsh. Somebody who only walks, somebody who looks for the gongs, and fights by players of different skill.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 24, wrong = 0, beaten = 0; var lines = new string[runs + 3];
    Parallel.For(0, runs + 3, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        string how = k switch { 0 => "walk", 1 or 2 => "gong", _ => (k % 3) switch { 0 => "north", 1 => "south", _ => "both" } }; float skill = (k % 4) switch { 0 => .35f, 1 => .55f, 2 => .75f, _ => .92f };
        var w = new ProjectGame { Staged = "marsh:day@" + (k == 2 ? "13" : "21") }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.MarshGuide(how, skill, k); var truce = MantisProject.Blade.Truce.Of(w); int woke = 0, falls = 0, over = 0, fights = 0; bool was = false; string lost = ""; var orders = new HashSet<string>(); int back = 0, volleys = 0, closed = 0; string moved = "";
        while (w.Tick < 60 * 400 && over < 200)
        {
            w.StepCommand(guide.Press(w)); var host = truce.Hosts.FirstOrDefault(o => o.Fights); if (host != null) { fights++; orders.Add(host.Order.ToString()); (back, volleys, closed) = (host.Fallbacks, host.Volleys, host.Closed); if (!was) woke++; } was = host != null; if (w.Falls > falls) { falls = w.Falls; lost += $" fell at {w.Tick / 60}s by {w.Hunter.LastBlow}"; } if (falls > 3) break;
            foreach (var m in truce.Hosts.SelectMany(o => o.Up)) if (!float.IsFinite(m.Feet.X) || MantisProject.Blade.Marsh.Edge(m.Feet.X, m.Feet.Z) > 2) moved = $" {m} stands at {m.Feet}";
            string n = truce.End(-1), s = truce.End(1); bool done = how switch { "walk" => Vector3.Distance(w.Hunter.Feet, MantisProject.Blade.Marsh.Mound) < 1.5f, "north" => n != "", "south" => s != "", "gong" when k == 2 => truce.Rung[0] > 0, _ => n != "" && s != "" }; if (done) over++;
        }
        bool fine = over >= 200 && moved == "" && (how != "walk" || woke == 0) && (how != "gong" || woke == 0 && (k == 2 ? truce.End(-1) == "" : w.Fact("marsh.end") == "called")) || falls > 3; if (falls > 3) Interlocked.Increment(ref beaten); if (!fine) Interlocked.Increment(ref wrong);
        lines[k] = $"{(fine ? "" : "WRONG ")}{k,3} {how,-5} skill {skill:F2} {w.Tick / 60,4}s north '{truce.End(-1)}' south '{truce.End(1)}' woke {woke} fights {fights / 60}s falls {falls} damage {w.Taken:F0} cuts {w.Hits} volleys {volleys} back {back} closed {closed}{lost}{moved} {string.Join(",", orders)}{(fine ? "" : $" you {w.Hunter.Feet:F1} {w.Hunter.Act} offer {w.Offer?.Id} {truce[-1]} | {truce[1]} | {string.Join(", ", truce.Hosts.SelectMany(o => o.Up))}")}";
    });
    foreach (string line in lines) Console.WriteLine(line); Console.WriteLine($"{beaten} of {runs} gave up after four falls"); if (runs > 9 && beaten * 3 > runs) wrong++; Console.WriteLine(wrong == 0 ? "The marsh is as it should be." : $"{wrong} WRONG"); return wrong;
}
if (args is ["coldfire"])
{
    // The fire without smoke: what each of six players says, and what is kept of it.
    int bad = 0;
    foreach (string how in new[] { "truth", "unseen", "bowls", "lie", "silent", "blade" })
    {
        var w = new ProjectGame { Staged = "coldfire:" + how + "@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Hounds.ColdfireGuide(how); int over = 0; bool sat = false; string face = MantisProject.Hounds.Coldfire.Face(w);
        for (int i = 0; i < 60 * 60; i++) { w.StepCommand(guide.Press(w)); sat |= w.Hunter.Seated; if (over == 0 && MantisProject.Hounds.Coldfire.Of(w).Now == MantisProject.Hounds.Coldfire.Does.Gone) over = i; }
        string told = w.Fact("fox.told"); bool right = over > 0 && told == (how == "unseen" ? "" : how) && w.Fact("fox.day") == (how == "unseen" ? "" : "1") && sat == (how != "blade") && !w.Hunter.Seated && !w.Dog.Lies && w.Hunter.Health == 100; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-7} meets {face}, over after {over / 60} s, kept '{told}', sat {sat}, dog {w.Dog.Mood}, {MantisProject.Hounds.Coldfire.Of(w).Now}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["men"])
{
    // The morning on which both old men go home: with one or the other, with or without the dog for the one who is alone, and with neither.
    int bad = 0;
    for (int pick = 0; pick < 6; pick++)
    {
        // Five is somebody who stays for a while and then goes after him.
        var w = new ProjectGame { Staged = "hunt:roads@6.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(pick, 4); int go = 0, end = 0, lent = 0; string said = "", voices = ""; float away = 0;
        for (int i = 0; i < 60 * 240; i++)
        {
            var n = MantisProject.Tale.Parting.Of(w); n.Pick = pick == 5 ? go > 0 && i > go + 60 * 25 ? 0 : 4 : pick; w.StepCommand(MantisProject.Hunt.Of("roads")!.Guide(w, random, .5f));
            if (go == 0 && n.Tokuji.Goes) go = i; if (lent == 0 && w.Fact("dog.with") != "") lent = i; if (end == 0 && (w.Fact("roads.first") != "" || go > 0 && w.Running == null)) end = i; if (w.Voice != said && w.VoiceTicks > 0) { said = w.Voice; voices += $"\n      {i / 60,3} s {said}"; } if (end > 0 && i > end + 60 * 20) break; away = Exact.Far(w.Dog.Feet, w.Hunter.Feet);
        }
        string first = w.Fact("roads.first"), lost = w.Fact("roads.lost"), with = w.Fact("dog.with"); bool right = pick switch { 0 => first == "tokuji" && lost == "genpachi" && with == "", 1 => first == "genpachi" && lost == "tokuji" && with == "", 2 => first == "tokuji" && lost == "" && with == "genpachi" && w.Dog.Mood.ToString() == "Away", 3 => first == "genpachi" && lost == "" && with == "tokuji" && w.Dog.Mood.ToString() == "Away", 4 => first == "" && lost == "" && w.Fact("hunt.roads") == "", _ => first == "tokuji" }; if (!right || go > 60 * 40) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {pick}: they go after {go / 60} s, over after {end / 60} s, with '{first}', lost '{lost}', dog with '{with}' since {lent / 60} s, {w.Dog.Mood}, {away:F0} m away{voices}");
    }
    // The whole road to Yunomori: three answers, somebody who turns back halfway, and the dog that comes home.
    foreach (string how in new[] { "forty", "more", "silent", "leaves", "said", "called", "kept" })
    { bool wet = false, dry = false;
        var w = new ProjectGame { Staged = "hunt:roads@6.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(5, 4); string said = "", step = "", tells = ""; int end = 0, dog = 0, quiet = 0, last = 0, still = 0; float most = 0; System.Numerics.Vector3 was = default;
        for (int i = 0; i < 60 * 3600; i++)
        {
            var n = MantisProject.Tale.Parting.Of(w); n.Pick = w.Fact("roads.first") == "" ? how == "more" ? 2 : how is "said" or "called" or "kept" ? 1 : 0 : how switch { "more" or "called" => 1, "silent" or "kept" => 2, _ => 0 };
            bool stays = end > 0 || how == "leaves" && w.Fact("hunt.roads") == "snow"; w.StepCommand(stays ? default : MantisProject.Hunt.Of("roads")!.Guide(w, random, .5f)); most = MathF.Max(most, Exact.Far(w.Dog.Feet, w.Hunter.Feet) * (w.Dog.Mood.ToString() == "Away" ? 0 : 1));
            if (Exact.Far(was, w.Hunter.Feet) < .004f && end == 0) still++; was = w.Hunter.Feet; if (w.Fact("hunt.roads") != step) { step = w.Fact("hunt.roads"); tells += $"\n      {i / 60,4} s {w.Hour,4:F1}h step {step} at {MathF.Max(n.Tokuji.S, n.Genpachi.S):F0} m, rain {MantisProject.Skies.Air.Over(w, w.Hunter.Feet).Rain:F2}"; }
            if (w.VoiceTicks > 0 && w.Voice != said) { said = w.Voice; quiet = Math.Max(quiet, i - last); last = i; tells += $"\n      {i / 60,4} s {w.Hour,4:F1}h {said} rain {MantisProject.Skies.Air.Over(w, w.Hunter.Feet).Rain:F2}"; }
            if (step == "marsh" && MantisProject.Skies.Air.Over(w, w.Hunter.Feet).Rain is var falls) { if (falls > .5f) wet = true; if (wet && falls < .01f) dry = true; }
            if (end == 0 && w.Running == null && i > 600) end = i; if (end > 0 && dog == 0 && w.Fact("dog.with") == "" && how == "more") dog = i; if (dog > 0 && i > dog + 60 * 30) break; if (end > 0 && i > end + 60 * (how == "more" ? 3000 : 20)) break;
        }
        bool right = end > 0 && (how == "leaves" ? w.Fact("roads.left") == "tokuji" && w.Fact("roads.end") == "" : how is "said" or "called" or "kept" ? w.Fact("roads.hears") == how && w.Fact("roads.end") == "amagaura" && wet && dry : w.Fact("roads.count") == how && w.Fact("roads.end") == "yunomori") && (how != "more" || dog > 0 && w.Dog.Mood.ToString() != "Away" && Exact.Far(w.Dog.Feet, w.Hunter.Feet) < 6); if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} road, {how}: over after {end / 60} s at {w.Hour:F1}h, stood {still / 60} s, longest without a word {quiet / 60} s, dog back after {(dog - end) / 60} s ({w.Dog.Mood}, {Exact.Far(w.Dog.Feet, w.Hunter.Feet):F0} m), hat {w.Fact("forty.off")}{tells}");
    }
    // Saved in the middle of it, and loaded on another day: the morning begins again on the street, or it is over and stays over.
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var keep = typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!;
    foreach (int when in new[] { 3, 14, 25, 40, 52, 66 })
    {
        ProjectGame Fresh() { var g = new ProjectGame { Staged = "hunt:roads@6.4" }; g.Reset(); return g; }
        var w = Fresh(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(2, 4); void Play(ProjectGame g, int pick, int ticks) { for (int i = 0; i < ticks; i++) { MantisProject.Tale.Parting.Of(g).Pick = pick; g.StepCommand(MantisProject.Hunt.Of("roads")!.Guide(g, random, .5f)); } }
        Play(w, 2, when * 60); string json = ((System.Text.Json.Nodes.JsonObject)keep.Invoke(w, null)!).ToJsonString(), before = w.Fact("roads.first"), with = w.Fact("dog.with"); var later = Fresh(); start.Invoke(later, [System.Text.Json.Nodes.JsonNode.Parse(json)]); later.StepCommand(default); string mood = later.Dog.Mood.ToString(); Play(later, 3, 60 * 120);
        string first = later.Fact("roads.first"), then = later.Fact("dog.with"); bool right = before == "" ? first == "genpachi" && then == "tokuji" && mood != "Away" : first == before && then == with && mood == "Away"; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} saved after {when} s with '{before}', dog with '{with}'; loaded: dog {mood}, at the end with '{first}', dog with '{then}'");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["evening"])
{
    // The evening in Yunomori in four ways: bring her the cup, send her away, be quiet, or get out in time. Then each step once more from a saved game.
    int bad = 0; if (Environment.GetEnvironmentVariable("EACH") == "way") Console.WriteLine(MantisProject.Tale.Evening.Map);
    foreach (int pick in Environment.GetEnvironmentVariable("PICK") is { } only ? new[] { int.Parse(only) } : new[] { 0, 1, 2, 3, 10, 11, 12, 13 })
    {
        var w = new ProjectGame { Staged = "hunt:bath@17.6" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(2, 4); string step = "", said = "", tells = ""; int end = 0, i = 0; const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        for (; i < 60 * 400 && end == 0; i++)
        {
            MantisProject.Tale.Evening.Of(w).Pick = pick % 10; w.StepCommand(MantisProject.Hunt.Of("bath")!.Guide(w, random, .5f)); string now = w.Fact("hunt.bath");
            if (now != step) { step = now; tells += $"\n      {i / 60,4} s {w.Hour,4:F1}h step {step} at {w.Hunter.Feet:F1}, {w.Facts.GetValueOrDefault("bath.count")} {w.Facts.GetValueOrDefault("water.first")}"; }
            if (w.VoiceTicks > 0 && w.Voice != said) { said = w.Voice; tells += $"\n      {i / 60,4} s {w.Hour,4:F1}h {said}"; }
            if (Environment.GetEnvironmentVariable("EACH") == "way" && i % 120 == 0 && step is "fire" or "ice") tells += $" {w.Hunter.Feet:F1}";
            if (step == "none") end = i;
            // Whoever stops and goes on later begins the step again.
            if (pick >= 10 && now == new[] { "knock", "ice", "fire", "pool" }[pick % 10] && w.Facts.TryAdd("test.saved", "1"))
            {
                string json = ((System.Text.Json.Nodes.JsonObject)typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!.Invoke(w, null)!).ToJsonString(); var later = new ProjectGame { Staged = "hunt:bath@17.6" }; later.Reset(); later.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
                typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!.Invoke(later, [System.Text.Json.Nodes.JsonNode.Parse(json)]); w = later; tells += $"\n      {i / 60,4} s loaded in step {w.Fact("hunt.bath")}, facts {w.Facts.Count}"; step = "";
            }
        }
        string first = new[] { "cup", "sent", "silent", "slept" }[pick % 10]; bool right = end > 0 && w.Fact("water.first") == first && w.Fact("bath.seen") == "1" && w.Fact("water.cup") == (first == "cup" ? "ice" : "") && !w.Hunter.Seated; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {first}{(pick >= 10 ? ", saved and loaded" : "")}: over after {end / 60} s at {w.Hour:F1}h, at {w.Hunter.Feet:F1}, step {step}, says {w.Fact("bath.count")}{tells}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "breath"] or ["parade", "all"])
{
    // The quiet row, with the towel and without, and then all rows one after the other.
    int bad = 0; bool every = args[1] == "all"; foreach (string has in every ? new[] { "" } : [":towel", ""]) foreach (float skill in new[] { 1, .55f, .35f, 0 })
    {
        string row = ""; int passed = 0, lost = 0; float all = 0; for (int seed = 0; seed < 4; seed++)
        {
            var w = new ProjectGame { Staged = "hunt:parade:row" + (every ? "" : ":breath") + has + "@23.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(seed + 3, 4); int behind = 0, i = 0, looked = 0, from = -1;
            for (; i < 60 * 400 && w.Running != null; i++) { var n = MantisProject.Tale.Parade.Of(w); if (n.In && from < 0) from = i; behind = Math.Max(behind, n.Lost); looked = Math.Max(looked, n.Seen); if (Environment.GetEnvironmentVariable("TELL") != null && seed == 0 && skill == 1 && n.Row == 2 && i % 60 == 0) Console.WriteLine($"{i / 60} s: S {n.S:0.0}, {n.S - MantisProject.Tale.Parade.Find(w.Hunter.Feet).S:0.0} behind, beside {MantisProject.Tale.Parade.Find(w.Hunter.Feet).Side:0.0}, V {n.V:0.0}, doubt {n.Doubt:0.00}, in {n.In}, off {n.Off}, held {MantisProject.Pass.Breath.Held(w)}, breaths {n.Breaths}"); w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, skill)); }
            string end = every ? $"{w.Fact("parade.row")}, {w.Fact("parade.wet")}, {w.Fact("parade.breath")}, {w.Fact("parade.dolls")}" : w.Fact("parade.breath"); row += $" {end} {(i - from) / 60}s seen {looked} left behind {behind};"; lost += behind; all += (i - from) / 60f; if (w.Fact("parade.breath") == "passed") passed++; if (w.Running != null) bad++;
        }
        bool right = skill > .5f ? passed == 4 && lost == 0 : skill > 0 || has == "" && lost > 0 && passed == 0 || has != ""; if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {(has == "" ? ":nothing" : has)}, skill {skill}: passed {passed} of 4, {all / 4:0} s:{row}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "front"])
{
    // Ahead of the parade until it is light: walking and going round whoever comes, walking straight on, running all the time.
    int bad = 0; foreach (float skill in new[] { 1, .8f, .35f, 0 })
    {
        var w = new ProjectGame { Staged = "hunt:parade:lead@3.7" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(3, 4); int i = 0, stares = 0; bool tell = Environment.GetEnvironmentVariable("TELL") is { } t && skill == float.Parse(t);
        for (; i < 60 * 900 && w.Running != null; i++) { var n = MantisProject.Tale.Parade.Of(w); if (n.All.Any(a => a.Stares)) stares++; if (tell && i % 120 == 0) Console.WriteLine($"{i / 60} s: hour {w.Hour:0.00}, at {w.Hunter.Feet:0}, {n.All.Length} walk, nearest {n.All[..^1].Select(a => MantisProject.Exact.Far(a.Feet, w.Hunter.Feet)).DefaultIfEmpty(99).Min():0.0}, V {n.V:0.0}, doubt {n.Doubt:0.00}, lamp {w.Hunter.Lamp.Lit} {w.Hunter.Lamp.Where}, offer {w.Offer?.Id}, late {w.Fact("sakubei.led")}, says {(w.VoiceTicks > 0 ? w.Voice : "")}"); w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, skill)); }
        string end = w.Fact("parade.end"); bool right = (skill > 0 ? w.Running == null && end == "led" : end == "dark" || w.Fact("hunt.parade") == "dark") && /* whoever never defends themselves stands in the dark for as long as they like */ (skill < .5f || w.Fact("sakubei.led") == "") && (skill != .35f || w.Fact("sakubei.led") == "1"); if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} skill {skill}: {end} after {i / 60} s at {w.Hour:0.0}, Sakubei {(w.Fact("sakubei.led") == "" ? "went home" : "came along")}, dog {w.Fact("parade.dog")}, stared {stares / 60} s, dog {MantisProject.Exact.Far(w.Dog.Feet, w.Hunter.Feet):0} m away");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "street"])
{
    Console.WriteLine($"maple at {MantisProject.Exact.Dot(MantisProject.Island.Isle.Of("momiji").At - MantisProject.Tale.Wake.On(0, 0), MantisProject.Tale.Wake.Along):0.0}, {MantisProject.Exact.Dot(MantisProject.Island.Isle.Of("momiji").At - MantisProject.Tale.Wake.On(0, 0), MantisProject.Exact.Right(MantisProject.Tale.Wake.Along)):0.0} beside");
    // In the street: carrying bowls, holding doors, and only looking. With friends in every house nothing can go wrong.
    int bad = 0; foreach (string has in new[] { "", ":friends" }) foreach (float skill in new[] { 1, .5f, .3f, 0 })
    {
        var w = new ProjectGame { Staged = "hunt:parade:street" + has + "@4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(3, 4); int i = 0; bool tell = Environment.GetEnvironmentVariable("TELL") == $"{has}{skill}";
        for (; i < 60 * 400 && w.Running != null; i++) { if (tell && i % 60 == 0) Console.WriteLine($"{i / 60} s: at {w.Hunter.Feet:0.0}, offer {w.Offer?.Id}, {MantisProject.Tale.Doors.Tell(w)}"); w.StepCommand(w.Running.Guide(w, random, skill)); }
        int lost = w.Fact("street.lost").Split(',', StringSplitOptions.RemoveEmptyEntries).Length; bool right = w.Running == null && w.Fact("parade.end") == "town" && (has != "" ? lost == 0 : skill == 1 ? lost == 0 : skill > .4f ? lost < 2 : skill > 0 ? lost > 0 : lost == 4); if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {(has == "" ? "" : "friends, ")}skill {skill}: {i / 60} s, lost {w.Fact("street.lost")}, fed {w.Fact("street.fed")}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
// The long breath: down, a round over the ground, up for air, and what happens when nobody comes up.
if (args is ["breath-long"])
{
    int bad = 0; foreach (string how in new[] { "given", "taken", "bound", "none" })
    {
        var w = new ProjectGame { Staged = $"under:pond:{how}@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.SwimGuide(); int under = 0, most = 0, now = 0; float low = 100, fast = 0, sunk = -9;
        for (int i = 0; i < 60 * 150; i++) { w.StepCommand(guide.Press(w)); var h = w.Hunter; now = h.Under ? now + 1 : 0; most = Math.Max(most, now); if (h.Under) { under++; fast = MathF.Max(fast, h.Pace); } low = MathF.Min(low, h.Guard); sunk = MathF.Max(sunk, Ground.Height(h.Eyes.X, h.Eyes.Z) - h.Eyes.Y); }
        bool right = how == "none" ? guide.Went == 0 : guide.Went > 1 && w.Hunter.Health > 99 && sunk < 0 && low > 0; if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {how}: {guide.Went} times under, {most / 60f:0.0} s at most, {guide.Deepest:0.00} m deep, {fast:0.0} m/s at most, breath never below {low:0}, health {w.Hunter.Health:0}, never nearer to the ground than {-sunk:0.00} m");
    }
    // Under the open sky the body comes up by itself, however long one wants to stay.
    {
        var w = new ProjectGame { Staged = "under:pond:taken@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.SwimGuide(true); float low = 100; bool shut = false; for (int i = 0; i < 60 * 120; i++) { w.StepCommand(guide.Press(w)); low = MathF.Min(low, w.Hunter.Guard); shut |= w.Hunter.Shut(0) > 0; }
        bool right = low <= 0 && !shut && w.Hunter.Health > 99; if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} wants to stay under the open sky: went {guide.Went} times, breath {low:0} at least, {(shut ? "it got dark" : "it never got dark")}");
    }
    // Whoever finds no way up wakes at the edge. The second time it hurts, and it goes on hurting.
    {
        var w = new ProjectGame { Staged = "under:pond:taken:roof@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.SwimGuide(true); var said = new List<string>(); bool lies = false;
        for (int i = 0; i < 60 * 100 && w.Hunter.Act != MantisProject.Blade.Act.Down; i++) { w.StepCommand(guide.Press(w)); bool now = w.Hunter.Lying; if (now && !lies) said.Add($"{i / 60} s: wakes with {w.Hunter.Health:0}, {MantisProject.Blade.Deep.Depth(w, w.Hunter.Feet):0.0} m deep"); lies = now; }
        bool right = said.Count > 2 && said[0].Contains("with 100") && !said[1].Contains("with 100"); if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} below a roof: {string.Join("; ", said)}, ends {w.Hunter.Act}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}

// The rope: over the dead cedar, through the water and on to the shelf, given, taken and bound, and up and down on it.
if (args is ["rope"])
{
    int bad = 0; foreach (string how in new[] { "given", "taken", "bound", "none", "given:leap" })
    {
        var w = new ProjectGame { Staged = $"behind:rim:{how}@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.RopeGuide(); int i = 0; var last = ""; for (; i < 60 * 90 && !guide.There; i++) { w.StepCommand(guide.Press(w)); if (args.Length > 0 && i % 60 == 0) last += $" {w.Hunter.Feet.X:0.0}/{w.Hunter.Feet.Y:0.0}/{w.Hunter.Feet.Z:0.0}{(w.Hunter.Hanging ? "h" : w.Hunter.Roped ? "r" : w.Hunter.Leaping ? "a" : "")}"; }
        bool right = how == "none" ? guide.Throws == 0 : guide.There && w.Hunter.Health > 90; if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {how}: on the shelf {guide.There} after {i / 60} s, {guide.Throws} throws, {guide.Swings} times on the rope, {guide.Fastest:0.0} m/s at most, rope {guide.Highest:0.0} to {guide.Lowest:0.0} m, health {w.Hunter.Health:0}"); if (!right && how != "none") Console.WriteLine(last[..Math.Min(400, last.Length)]);
    }
    foreach (string how in new[] { "given", "taken" })
    {
        var w = new ProjectGame { Staged = $"behind:rim:{how}@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.RopeGuide(true); float low = 100; for (int i = 0; i < 60 * 60; i++) { w.StepCommand(guide.Press(w)); low = MathF.Min(low, w.Hunter.Guard); }
        bool right = guide.Swings > 0 && guide.Highest < 2 && guide.Lowest > 7; if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {how} up and down for a minute: rope {guide.Highest:0.0} to {guide.Lowest:0.0} m, breath {low:0} at least, {guide.Swings} times on it");
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}

// The half second before a blow: the one who stands still in the bamboo, and with "half ape" how far before the landing the ape says it.
if (args is ["half", ..])
{
    if (args.Length > 1) Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest,ape@16"); int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {what}"); }
    if (args.Length == 1) foreach (string how in new[] { "given", "taken", "bound", "none" })
    {
        var w = new ProjectGame { Staged = $"still:{how}:goes@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.StillGuide(); int i = 0, hits = 0; float health = w.Hunter.Health;
        for (; i < 60 * 90 && w.Fact("still.end") == ""; i++) { w.StepCommand(guide.Press(w)); if (w.Hunter.Health < health - 5) hits++; health = w.Hunter.Health; } for (int k = 0; k < 400; k++) w.StepCommand(default);
        Is($"{how}: end {w.Fact("still.end")} after {i / 60} s, {w.Fact("still.met")} turned, {hits} hits, {MantisProject.Blade.HalfSecond.Many(w)} known, health {w.Hunter.Health:0}, {w.Foes.Count} left there", how == "none" ? w.Fact("still.end") == "" && hits > 1 && w.Hunter.Health > 0 : w.Fact("still.end") == "told" && hits == 0 && w.Foes.All(f => f is not MantisProject.Blade.Stander));
    }
    // The ape strikes at somebody who only stands there. Between the sign and the blow there is always the same time.
    if (args.Length > 1) { var w = new ProjectGame(); w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 4; i++) w.StepCommand(default); w.Facts["hands.half"] = "given"; var gaps = new List<int>(); int told = -1, many = 0; float health = w.Hunter.Health; var kinds = new[] { Blow.HookRight, Blow.Slam, Blow.HookLeft, Blow.BackRight };
      foreach (var kind in kinds) { for (int i = 0; i < 40; i++) { w.Ape.Go(Mood.Rest); w.Ape.Feet = Ground.On(w.Hunter.Feet + Exact.Scale(w.Hunter.Ahead, 1.9f)); w.Ape.Ahead = Exact.Scale(w.Hunter.Ahead, -1); w.StepCommand(default); } w.Hunter.Health = health = 100; told = -1; many = MantisProject.Blade.HalfSecond.Many(w); w.Ape.Begin(kind); for (int i = 0; i < 130; i++) { w.StepCommand(default); if (told < 0 && MantisProject.Blade.HalfSecond.Many(w) > many) told = i; if (w.Hunter.Act is Act.Reel or Act.Thrown) { gaps.Add(told < 0 ? -1 : i - told); break; } } for (int i = 0; i < 260; i++) { w.Ape.Go(Mood.Rest); w.StepCommand(default); } }
      Is($"the ape: {string.Join(", ", gaps)} ticks between the sign and the blow", gaps.Count > 2 && gaps.All(g => g is >= 18 and <= 36)); }
    Console.WriteLine($"{bad} mistakes"); return bad;
}

// The warm breath: the ice in the door behind the harp, the comb, the hands of the player, and the own hands in the cold.
if (args is ["warm"])
{
    int bad = 0; void Is(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {what}"); }
    ProjectGame New(string stage) { var w = new ProjectGame { Staged = stage }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 4; i++) w.StepCommand(default); return w; }
    void Wait(ProjectGame w, int ticks) { for (int i = 0; i < ticks; i++) w.StepCommand(default); }
    Handle? Find(ProjectGame w, string id) => MantisProject.Blade.Sister.Handles(w).Concat(MantisProject.Pass.Harp.Handles(w)).FirstOrDefault(h => h.Id == id);
    foreach (string how in new[] { "given", "taken", "bound", "none" })
    {
        var w = New($"sister:{how}:goes@12"); var guide = new MantisProject.Blade.SisterGuide(); int i = 0; float deepest = 99; for (; i < 60 * 60 && w.Fact("sister.comb") == ""; i++) { w.StepCommand(guide.Press(w)); deepest = MathF.Min(deepest, w.Hunter.Feet.Z); }
        Is($"{how}: comb {w.Fact("sister.comb")} after {i / 60} s and {w.Fact("sister.ice")} breaths, breath left {w.Hunter.Guard:0}", how == "none" ? w.Fact("sister.comb") == "" && deepest > MantisProject.Blade.Sister.Door.Z : w.Fact("sister.comb") == "taken" && w.Fact("sister.ice") == (how == "taken" ? "3" : "5"));
        if (how == "none") { for (int k = 0; k < 400; k++) { w.Hunter.Yaw = 0; w.StepCommand(new(MoveY: 1, Held: PlayerButtons.Sprint)); deepest = MathF.Min(deepest, w.Hunter.Feet.Z); } Is("nobody walks through the ice", deepest > MantisProject.Blade.Sister.Door.Z); }
    }
    { var w = New("sister:half@12"); Wait(w, 1600); Is($"what is left open freezes again, {w.Fact("sister.ice")} of 3", w.Fact("sister.ice") == "2"); }
    { var w = New("sister:hair:in:comb@12"); w.Hunter.Place(MantisProject.Pass.Harp.On(1.35f, 1.5f), new(0, 0, -1)); Wait(w, 60); Find(w, "harp.warm")?.Use(w); Wait(w, 80); Is("her hands are warm", w.Fact("harp.warm") == "1"); for (int k = 0; k < 40 && Find(w, "harp.comb") == null; k++) Wait(w, 60); Find(w, "harp.comb")?.Use(w); Wait(w, 1400); Is("she has the comb", w.Fact("sister.comb") == "given"); }
    { var w = New("sister:heard:in:comb@12"); Wait(w, 30); Is("whoever is gone is not asked", Find(w, "sister.look") == null); Find(w, "sister.lay")?.Use(w); Is("the comb lies where she sat", w.Fact("sister.comb") == "laid"); }
    foreach (string how in new[] { "none", "given" })
    {
        var w = New($"sister:{how}@12"); w.Hunter.Place(MantisProject.Pass.Harp.On(4, 9), new(0, 0, -1)); MantisProject.Pass.Cold.Freeze(w); float least = 1; for (int k = 0; k < 60 * 100; k++) { w.StepCommand(default); least = MathF.Min(least, MantisProject.Pass.Cold.Hands(w)); } Is($"{how}: frozen hands after 100 s in the snow {MantisProject.Pass.Cold.Hands(w):0.00}, {MantisProject.Pass.Cold.Slows(w)} ticks late", how == "none" ? least > .9f : MantisProject.Pass.Cold.Slows(w) == 0);
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}

// The guard that holds, given, taken, bound and without it: "guard" is the slam of the ape and three gusts, "guard sow" is a sow.
if (args is ["guard", ..])
{
    if (args.Length == 1) Environment.SetEnvironmentVariable("NIGHT_STAGE", "drill:rest,ape@16"); int bad = 0; void Is(string what, bool right, Hunter h) { if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {what} | held {h.Held_}, back {h.Back_}, {h.Act}, breath {h.Guard:0}, health {h.Health:0}"); }
    ProjectGame New(string stage, string how) { var w = stage.StartsWith("drill") ? new ProjectGame() : new ProjectGame { Staged = stage }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 4; i++) w.StepCommand(default); w.Facts["hands.guard"] = how == "none" ? "" : how; return w; }
    void Before(ProjectGame w) { var h = w.Hunter; for (int i = 0; i < 40; i++) { w.Ape.Go(Mood.Rest); w.Ape.Feet = Ground.On(h.Feet + Exact.Scale(h.Ahead, 2.1f)); w.Ape.Ahead = Exact.Scale(h.Ahead, -1); w.StepCommand(default); } w.Ape.Begin(Blow.Slam); }
    void Faces(ProjectGame w, Vector3 at) { var d = at - w.Hunter.Feet; w.Hunter.Yaw = MathF.Atan2(-d.X, -d.Z); }
    if (args is ["guard", "saddle"])
    {
        foreach (string how in new[] { "given", "taken", "bound", "none", "given:careless" })
        {
            var w = new ProjectGame { Staged = $"saddle:{how.Split(':')[0]}:goes@12" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.SaddleGuide(how.Contains("careless")); int i = 0; float far = 0; for (; i < 60 * 150 && !guide.Through && w.Hunter.Act != Act.Down; i++) { w.StepCommand(guide.Press(w)); far = MathF.Max(far, MantisProject.Blade.Saddle.Along(w.Hunter.Feet.X, w.Hunter.Feet.Z).S); if (args.Length > 2 && i % 60 == 0) Console.WriteLine($"    {i / 60} s at {MantisProject.Blade.Saddle.Along(w.Hunter.Feet.X, w.Hunter.Feet.Z)} {w.Hunter.Feet} {w.Hunter.Act} comes {MantisProject.Blade.Saddle.Comes(w)}"); }
            bool holds = how is "given" or "taken" or "bound"; Is($"{how}: through {guide.Through} after {i / 60} s, thrown {guide.Thrown} times, {far:0} m at most, he has let go: {MantisProject.Blade.Saddle.Held(w)}", holds ? guide.Through && guide.Thrown == 0 && MantisProject.Blade.Saddle.Held(w) : !guide.Through && far < 44 && guide.Thrown > 9 && w.Hunter.Act != Act.Down, w.Hunter);
        }
        Console.WriteLine($"{bad} mistakes"); return bad;
    }
    if (args.Length == 1) foreach (string how in new[] { "given", "taken", "bound", "none" })
    {
        // One stands with the guard up from the start, and it comes down three times.
        var w = New("drill:rest,ape@16", how); var h = w.Hunter; float slid = 0; int downs = 0; for (int k = 0; k < 3; k++) { w.Ape.Go(Mood.Rest); Before(w); for (int i = 0; i < 100; i++) { Faces(w, w.Ape.Feet); var was = h.Feet; w.StepCommand(new(Held: PlayerButtons.Aim, Pressed: i == 0 ? PlayerButtons.Aim : 0)); if (h.SinceHeld < 30) slid += Exact.Far(was, h.Feet); if (h.Act == Act.Thrown && h.Ticks == 2) downs++; if (w.Ape.Mood != Mood.Attack) w.Ape.Go(Mood.Rest); } }
        Is($"{how}: three slams in a row, down {downs} times, slid {slid:0.0} m", how switch { "given" => h.Held_ == 3 && downs == 0, "none" => h.Held_ == 0 && downs > 0, _ => h.Held_ is 1 or 2 && downs > 0 }, h);
        int most = 0; for (int late = 51; late < 93; late += 3) { w = New("drill:rest,ape@16", how); h = w.Hunter; w.Ape.Go(Mood.Rest); Before(w); for (int i = 0; i < 150; i++) { Faces(w, w.Ape.Feet); w.StepCommand(i >= late ? new(Held: PlayerButtons.Aim, Pressed: i == late ? PlayerButtons.Aim : 0) : default); } most += h.Back_; }
        Is($"{how}: thrown back in the last moment, {most} of 14 moments", how == "taken" ? most is > 0 and < 7 : most == 0, h);
        w = New("drill:rest,ape@16", how); h = w.Hunter; w.Ape.Go(Mood.Rest); int stood = 0; for (int k = 0; k < 3; k++) { for (int i = 0; i < 60; i++) w.StepCommand(new(Held: PlayerButtons.Aim)); if (h.Gust(h.Ahead, 5)) stood++; for (int i = 0; i < 200; i++) { w.Ape.Go(Mood.Rest); w.StepCommand(default); } }
        Is($"{how}: {stood} of three gusts", stood == (how == "none" ? 0 : 3), h); w = New("drill:rest,ape@16", how); h = w.Hunter; w.Ape.Go(Mood.Rest); for (int i = 0; i < 60; i++) w.StepCommand(new(Held: PlayerButtons.Aim)); bool behind = h.Gust(Exact.Scale(h.Ahead, -1), 5); Is($"{how}: a gust from behind", !behind, h);
        // The dog has been shaken off. It hides behind the guard, and comes out as soon as the blow is held.
        w = New("drill:rest,ape@16", how); h = w.Hunter; w.Ape.Go(Mood.Rest); w.Dog.Place(h.Feet + Exact.Scale(Exact.Right(h.Ahead), 2), MantisProject.Hounds.Dogs.Fight); w.Dog.Rest = 660; Before(w); bool hid = false, sprang = false;
        for (int i = 0; i < 130; i++) { Faces(w, w.Ape.Feet); w.StepCommand(new(Held: i < 105 ? PlayerButtons.Aim : 0, Pressed: i == 0 ? PlayerButtons.Aim : 0)); hid |= w.Dog.Covered; sprang |= w.Dog.Mood is MantisProject.Hounds.Dogs.Spring or MantisProject.Hounds.Dogs.Hang; }
        Is($"{how}: the dog hides {hid}, springs {sprang}", hid == (how != "none") && sprang == (how != "none") && h.Saved == (how == "none" ? 0 : 1), h);
    }
    else foreach (string how in new[] { "bound", "none" })
    {
        var w = New("wary:boars:close@10", how); var h = w.Hunter; bool thrown = false; for (int i = 0; i < 60 * 40 && h.Held_ == 0 && !thrown; i++) { var sow = MantisProject.Hounds.Wary.Of(w).Bands.OfType<MantisProject.Hounds.Boars>().FirstOrDefault()?.Sow.Feet ?? h.Feet + h.Ahead; Faces(w, sow); w.StepCommand(Exact.Far(sow, h.Feet) > 7 && i % 400 < 200 ? new(MoveY: 1) : new(Held: PlayerButtons.Aim)); thrown |= h.Act == Act.Thrown; }
        Is($"{how}: the sow", how == "none" ? h.Held_ == 0 && thrown : h.Held_ == 1 && !thrown, h);
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}

// The leap: across all stones, given, taken and bound, and what happens without it.
if (args is ["leap"])
{
    int bad = 0; foreach (string how in new[] { "given", "taken", "bound", "none" })
    {
        var w = new ProjectGame { Staged = $"windstones:rim:{how}@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Blade.LeapGuide(); int i = 0;
        for (; i < 60 * 60 && guide.On < 5 && w.Hunter.Act != MantisProject.Blade.Act.Down; i++) w.StepCommand(guide.Press(w));
        bool right = how == "none" ? guide.On < 5 : guide.On == 5 && w.Hunter.Health > 60; if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} {how}: {guide.On} of 5 stones in {i / 60} s, {guide.Leaps} times in the air, {guide.Grips} times at an edge,{guide.Way}, ends with {w.Hunter.Health:0}");
    }
    // Every ending of the tengu gives it in its own way, and nobody is hurt by coming down from there.
    var came = new HashSet<string>(); for (int seed = 0; seed < 24 && came.Count < 3; seed++)
    {
        int since = 0; float low = 100; string how = "", got = ""; Pilot.Record(60 * 60 * 20, seed, .92f, contract: "tengu", watch: (g, _) => { if (g.Fact("hunt.tengu") is not ("killed" or "bound" or "settled") || since > 900) return; if (since++ == 0) (how, got, low) = (g.Fact("hunt.tengu"), g.Fact("hands.leap"), g.Hunter.Health); low = MathF.Min(low, g.Hunter.Health); });
        if (how == "" || !came.Add(how)) continue; bool right = got == how switch { "killed" => "taken", "bound" => "bound", _ => "given" } && low > 99; if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} the tengu {how}: the leap is {got}, health {low:0} fifteen seconds later");
    }
    if (came.Count < 3) { bad++; Console.WriteLine($"BAD only {string.Join(", ", came)} came up"); }
    Console.WriteLine($"{bad} mistakes"); return bad == 0 ? 0 : 1;
}
if (args is ["mornings", "where"]) { foreach (var m in MantisProject.Hunt.All.OfType<MantisProject.Tale.Morning>()) Console.WriteLine(m.Spots()); return 0; }
if (args is ["mornings", ..])
{
    // The straw roof, the night on its mat, and the way with a helmet, a broom and a pail: a patient player, one who looks round, and one who takes it into both arms.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); } PlayerCommand ok = new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump), hand = new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact);
    foreach (string thing in (string[])["helm", "broom", "pail"]) if (args.Length < 2 || args[1] == thing)
    {
        var g = new ProjectGame { Staged = $"morning:{thing}:mat@21.5" }; g.Reset(); g.StepCommand(ok); for (int i = 0; i < 120 && g.Offer?.Id != thing + ".sleep"; i++) g.StepCommand(new(MoveY: 1, LookY: g.Hunter.Pitch > -.45 ? -.02 : 0)); Ask($"{thing}: a mat below a roof of straw ({g.Offer?.Text}) at {g.Hunter.Feet:0}", g.Offer?.Id == thing + ".sleep"); g.StepCommand(hand); for (int i = 0; i < 60 * 5; i++) g.StepCommand(default); Ask($"it is light, {g.Hour:0.0} h, and {g.Running?.Id} begins: “{g.Line}”", g.Hour is > 6 and < 6.5f && g.Running?.Id == thing);
        foreach (float skill in (float[])[1, .5f, 0])
        {
            var w = new ProjectGame { Staged = $"morning:{thing}:road@6.2" }; w.Reset(); w.StepCommand(ok); var random = new Mantis.Core.SeededRandom(3, 4); int i = 0; for (; i < 60 * 900 && w.Fact(thing + ".came") == ""; i++) { if (args.Length > 2 && i % 600 == 0) Console.WriteLine($"{i / 60} s at {w.Hunter.Feet:0} {(w.Running as MantisProject.Tale.Morning)?.Tells(w)} offer {w.Offer?.Id}"); w.StepCommand(w.Running is { } run ? run.Guide(w, random, skill) : default); }
            string came = w.Fact(thing + ".came"); Ask($"{thing}, skill {skill}: {came} after {i / 60} s at {w.Hour:0.0} h, {w.Charms} charms, {MantisProject.Tale.Town.Mon(w)} mon, “{w.Line}”", came == (skill > .7f ? "both" : skill > .2f ? "both" : "carried") || skill == .5f && came == "one"); for (int k = 0; k < 600; k++) w.StepCommand(default); Ask($"nothing begins again ({w.Running?.Id})", w.Running?.Id != thing);
        }
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["parade", "night", ..])
{
    // From the last stroke in the hut to the morning, in one go: who may cut it and when, the second saved game, and the whole night with good and bad players.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); } PlayerCommand ok = new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump), hand = new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact);
    ProjectGame Hut(string hour, string facts) { var g = new ProjectGame { Staged = $"hermit:cut@{hour}@hermit.stroke=1,hermit.tidy=1,{facts}" }; g.Reset(); g.StepCommand(ok); for (int i = 0; i < 5; i++) g.StepCommand(default); return g; }
    const string three = "hunt.ape=killed,hunt.satori=settled,hunt.tengu=bound,hunt.lord=killed,hunt.wake=none,hunt.home=none,hunt.mill=settled,hunt.night=none,hunt.bath=none,hunt.roads=none,hunt.seat=none,ape.name=Hihi";
    string Hands(ProjectGame g) { string all = ""; for (int k = 0; k < 60 && all == ""; k++) { g.StepCommand(new(LookY: k % 2 == 0 ? .08 * k : -.08 * k)); if (g.Offer?.Id is "hermit.last" or "hermit.thumb") all = g.Offer.Id; } return all; }
    var two = Hut("21", three.Replace("hunt.tengu=bound,", "")); Ask($"after two of them there is only a place for a thumb ({two.Offer?.Id}, {two.Offer?.Text})", Hands(two) == "hermit.thumb"); var day = Hut("14", three); Ask("by day as well", Hands(day) == "hermit.thumb"); day.StepCommand(hand); Ask($"“{day.Line}”", day.Line == "Not by daylight.");
    var said = day.Souls.Select(s => (s.Id, Text: MantisProject.Tale.Eve.Says(day, s.Id))).Where(s => s.Text != null).ToList(); Ask($"{said.Count} people have noticed something, and only once", said.Count == 3 && day.Souls.All(s => MantisProject.Tale.Eve.Says(day, s.Id) == null));
    foreach (float skill in args.Length > 2 ? new[] { float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) } : new[] { 1, .5f, 0 })
    {
        var w = Hut("21", three); var eyes = w.Hunter.Eyes; double yaw = w.Hunter.Yaw; Ask("a sign stands over the roof, and the lamp is lit", MantisProject.Mountain.Sign.Share(w) == 1 && w.Fact("hermit.out") == ""); Ask("the last stroke", Hands(w) == "hermit.last"); w.StepCommand(hand); Ask($"“{w.Line}”", w.Fact("hermit.last") == "1" && w.Line == "Sixty."); int i = 0; for (; i < 1200 && w.Running == null; i++) w.StepCommand(default); Ask($"they come after {i / 60} s", w.Running?.Id == "parade"); Ask("sign and lamp are out by then", MantisProject.Mountain.Sign.Share(w) == 0 && w.Fact("hermit.out") != "");
        var random = new Mantis.Core.SeededRandom(3, 4); w.Hunter.Place(MantisProject.Tale.Parade.On(9, 2), new(0, 0, -1)); w.Hunter.Lamp.Lit = false; string way = "", step = ""; int from = 0; for (i = 0; i < 60 * 1800 && w.Running != null; i++) { string now = w.Fact("hunt.parade"); if (now != step) { if (step != "") way += $" {step} {(i - from) / 60}s"; (step, from) = (now, i); } if (args.Length > 3 && i % 300 == 0) Console.WriteLine($"{i / 60} s: {step} at {w.Hunter.Feet:0} along {MantisProject.Tale.Parade.Find(w.Hunter.Feet).S:0}, hour {w.Hour:0.0}, behind {w.Fact("parade.behind")}, health {w.Hunter.Health:0}"); w.StepCommand(w.Running.Guide(w, random, skill)); }
        Ask($"skill {skill}: {w.Fact("parade.end")} after {i / 60} s at {w.Hour:0.0}, behind {w.Fact("parade.behind")},{way} {step} {(i - from) / 60}s", w.Running == null && w.Fact("parade.end") is "led" or "town" or "dark");
        // Back to the evening before, over the title.
        void Do(params PlayerCommand[] all) { foreach (var c in all) { w.StepCommand(c); w.StepCommand(default); } } PlayerCommand down = new(MoveY: -1); Do(new PlayerCommand(Held: PlayerButtons.Pause, Pressed: PlayerButtons.Pause)); string pages = $"{w.Stage}"; Do(down, down, down, ok); pages += $" {w.Stage}"; Do(down, ok); pages += $" {w.Stage}"; Do(down, ok); pages += $" {w.Stage}"; for (i = 0; i < 5; i++) w.StepCommand(default);
        Ask($"the evening before: {pages}, at {MantisProject.Exact.Far(w.Hunter.Feet, MantisProject.Mountain.Hermit.Home.At):0} m from the hut, hour {w.Hour:0.0}, end “{w.Fact("parade.end")}”", w.Stage == Stage.Play && w.Fact("parade.end") == "" && w.Fact("hermit.last") == "" && MantisProject.Exact.Far(w.Hunter.Feet, MantisProject.Mountain.Hermit.Home.At) < 6);
        // Whoever cuts it, goes away and comes back on the next night still has it.
        if (skill == 1) { string found = Hands(w); w.StepCommand(hand); Ask($"cut again ({found} from {w.Hunter.Eyes:0.0}, yaw {w.Hunter.Yaw:0.0}, was {eyes:0.0} {yaw:0.0}), called {MantisProject.Tale.Eve.Called(w)}, runs {w.Running?.Id}", found == "hermit.last"); for (i = 0; i < 1200 && w.Running == null; i++) w.StepCommand(default); w.Hunter.Place(new(-330, 0, -290), new(0, 0, -1)); for (i = 0; i < 3000 && w.Running != null; i++) w.StepCommand(default); Ask($"whoever goes away has gone after {i / 60} s, end “{w.Fact("parade.end")}”", w.Running == null && w.Fact("parade.end") == ""); w.Hour = 21; w.Hunter.Place(new(-805, 0, 318), new(0, 0, -1)); for (i = 0; i < 60 && w.Running == null; i++) w.StepCommand(default); Ask("and hears them again", w.Running?.Id == "parade"); }
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "dark"])
{
    // The lantern is out, and they come. Good and bad hands, and somebody who lights it again when nobody comes any more.
    int bad = 0; foreach (string has in new[] { ":bound", "", ":friends", ":light", ":killed", "idle" }) foreach (float skill in has == ":bound" ? new[] { 1, .75f, .5f, .35f, .2f, 0 } : new[] { .8f })
    {
        int falls = 0, ends = 0, long_ = 0, most = 0, friends = 0; float least = 100; string how = "", each = ""; int apart = 999; for (int seed = 0; seed < 4; seed++)
        {
            var w = new ProjectGame { Staged = "hunt:parade:dark" + (has == "idle" ? "" : has) + "@4.1" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); bool saved = false; var random = new Mantis.Core.SeededRandom(3 + seed, 4); int i = 0, last = -999, fell = 0; bool tell = seed == int.Parse(Environment.GetEnvironmentVariable("SEED") ?? "0") && Environment.GetEnvironmentVariable("TELL") == $"{has}{skill}"; float health = 100; bool down = false;
            for (; i < 60 * 900 && w.Running != null; i++)
            {
                if (tell && i % 60 == 0) Console.WriteLine($"{i / 60} s: health {w.Hunter.Health:0}, at {w.Hunter.Feet:0}, lamp {w.Hunter.Lamp.Lit}, {MantisProject.Tale.Parade.Of(w).All.Length} there, row {MantisProject.Tale.Parade.Of(w).Row}, {MantisProject.Tale.Round.Tell(w)}"); w.StepCommand(has == "idle" ? default : w.Running.Guide(w, random, skill)); if (!saved && w.Fact("round.owed") != "") { saved = true; friends++; } if (w.Hunter.Act == MantisProject.Blade.Act.Down && !down) { falls++; fell++; } down = w.Hunter.Act == MantisProject.Blade.Act.Down;
                least = Math.Min(least, w.Hunter.Health); if (w.Hunter.Health < health - 1) { apart = Math.Min(apart, i - last); last = i; } health = w.Hunter.Health; if (fell > (skill == 0 && has != "idle" ? 12 : 5)) break;
            }
            most = Math.Max(most, fell); each += $" {i / 60}s/{fell}"; if (w.Running != null) Console.WriteLine($"  seed {seed} stands: {MantisProject.Tale.Round.Tell(w)}"); how += $" {w.Fact("parade.end")}"; if (w.Running == null) ends++; long_ = Math.Max(long_, i / 60);
        }
        bool right = has == "idle" ? ends == 0 && falls >= 20 && friends == 4 : ends == 4 && (skill == 0 ? most <= 12 : skill < .4f ? most <= 5 : falls <= (skill > .75f ? 0 : skill == .75f ? 1 : 4)) && how.Contains(has == ":light" ? "led" : "dark"); if (!right) bad++; Console.WriteLine($"{(right ? "ok " : "BAD")} skill {skill} {has}: {ends} of 4 ended{how}, {falls} falls,{each}, {friends} times somebody stepped in front, least {least:0}, blows {apart} ticks apart");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "after"])
{
    // The day after the first ending: one sits down on the ridge, somebody falls asleep, one gets up and goes, and the place is empty. In the town everybody says something of their own, once. And one comes home at noon with the face ahead.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    var w = new ProjectGame { Staged = "at:-81.9,-293,251:parade.end=led+sakubei.led=1+hunt.mill=settled@7.2" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 30; i++) w.StepCommand(default);
    Ask("one may sit down", w.Offer?.Id == "after.sit"); w.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); for (int i = 0; i < 800; i++) w.StepCommand(default); Console.WriteLine($"eyes {w.Hunter.Eyes:0.00}"); Ask("one sits", MantisProject.Tale.After.Now_(w) == (true, false) && w.Hunter.Seated); for (int i = 0; i < 300; i++) w.StepCommand(default); Ask("somebody sleeps", MantisProject.Tale.After.Now_(w).Sleeps && w.Fact("after.sat") == "1");
    for (int i = 0; i < 20; i++) w.StepCommand(new(MoveY: 1)); Ask("one gets up", !w.Hunter.Seated); var h = w.Hunter; for (int i = 0; i < 60 * 40 && w.Fact("after.gone") == ""; i++) w.StepCommand(new(MoveY: 1)); Ask($"the place is empty, from {MantisProject.Exact.Far(h.Feet, new(-84, 0, -292)):0} m", w.Fact("after.gone") == "1");
    var said = w.Souls.Select(s => MantisProject.Tale.After.Says(w, s.Id)).OfType<string>().ToList(); Ask($"{said.Count} say something of their own", said.Count > 9 && said.Distinct().Count() == said.Count); Ask("he is not on his way yet", MantisProject.Folk.Travellers.Where(w, "sakubei") == null);
    w = new ProjectGame { Staged = "at:-800,470,0:parade.end=led+sakubei.led=1+hunt.wake=none+hunt.home=none+hunt.ape=settled+hunt.mill=settled@15" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); w.StepCommand(default); var road = MantisProject.Folk.Travellers.Where(w, "sakubei"); Ask($"he is on his way at {road:0}", road != null);
    if (road is { } there) { w = new ProjectGame { Staged = FormattableString.Invariant($"at:{there.X + 3},{there.Z},0:parade.end=led+sakubei.led=1+hunt.wake=none+hunt.home=none+hunt.ape=settled+hunt.mill=settled@15") }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var heard = new HashSet<string>(); float ahead = 0; for (int i = 0; i < 900; i++) { w.StepCommand(default); if (w.Voice != "") heard.Add(w.Voice); foreach (var a in MantisProject.Folk.Travellers.Out(w)) if (a.Way.Id == "sakubei" && a.Pace > .3f) ahead = MantisProject.Exact.Dot(MantisProject.Exact.Flat(a.Feet - a.Was), a.Ahead); } Ask("he walks with the face ahead", ahead > 0); Ask("and says so", heard.Contains(MantisProject.Tale.After.Behind)); }
    for (int i = 0; i < 60; i++) w.StepCommand(default); w.Hour = 23.99f; for (int i = 0; i < 60 * 4; i++) w.StepCommand(default); Ask("the next day it is over", w.Fact("after.days") == "1" && w.Souls.All(s => MantisProject.Tale.After.Says(w, s.Id) == null));
    w = new ProjectGame { Staged = "at:-330,-290,0:parade.end=town+street.lost=24,14+street.fed=23+hunt.wake=none+hunt.home=none+hunt.ape=settled+hunt.mill=settled@8" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 30; i++) w.StepCommand(default);
    Ask("after the street two houses are empty", w.Souls.Where(s => s.Id is "kichi" or "jinbei").All(s => !s.Here) && w.Souls.First(s => s.Id == "genzo").Here && !MantisProject.Homes.Momiji.Mourns(w)); said = w.Souls.Select(s => MantisProject.Tale.After.Says(w, s.Id)).OfType<string>().ToList(); Ask($"{said.Count} have heard them eat", said.Count > 6 && said.Distinct().Count() == said.Count);
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "quiet"])
{
    // The island after the second ending: children stay out by night, nobody waits beside a road, the dog barks once, and a litter stands in the street although nobody is left who could come for it.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    const string Before = "parade.end=dark+hunt.wake=none+hunt.home=none+hunt.ape=settled+hunt.mill=settled+mill.night=1+hunt.roads=none+oyuki.home=suma";
    ProjectGame At(System.Numerics.Vector3 at, string more, float hour) { var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{at.X},{at.Z},0:{Before}{more}@{hour}") }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) g.StepCommand(default); return g; }
    var w = At(MantisProject.Tale.Wake.On(14, 2), "", 8); var said = w.Souls.Select(s => MantisProject.Tale.After.Says(w, s.Id)).OfType<string>().ToList(); Ask($"{said.Count} say something of their own", said.Count > 9 && said.Distinct().Count() == said.Count);
    w = At(MantisProject.Tale.Wake.On(8, 1), "+after.days=1+again.end=open", 22.5f); Ask("three children are out by night" + string.Join(" ", w.Souls.Select(s => $" {s.Id}:{s.Here}")), w.Souls.Where(s => s.Id is "kichi" or "chiyo" or "suzu").All(s => s.Here)); var from = w.Souls.First(s => s.Id == "kichi").Feet; for (int i = 0; i < 900; i++) w.StepCommand(default); Ask("one of them runs about", MantisProject.Exact.Far(from, w.Souls.First(s => s.Id == "kichi").Feet) > .5f); Ask("nothing begins", w.Running == null && w.Rival == null);
    // Along the road to the mill by night, where somebody always walked behind.
    w = At(MantisProject.Yokai.Walker.At(20), "+after.days=2+again.end=open", 21); int barks = 0; float to = 20;
    for (int i = 0; i < 60 * 200 && to < 180; i++) { long tick = w.Tick; string was = w.Fact("quiet.bark"); var h = w.Hunter; to = MantisProject.Yokai.Walker.On(h.Feet).S + 4; h.Yaw = Math.Atan2(-(MantisProject.Yokai.Walker.At(to) - h.Feet).X, -(MantisProject.Yokai.Walker.At(to) - h.Feet).Z); w.StepCommand(new(MoveY: 1)); if (w.Fact("quiet.bark") != was) { barks++; Console.WriteLine($"it goes to an empty place at {to:0} m"); } if (w.Running != null || w.Rival != null || w.Walker.Here || w.Beans.Here) { Ask($"somebody is there at {to:0} m: {w.Running?.Id}", false); break; } }
    Ask($"it barked {barks} time, and the road was walked to {to:0} m", barks == 1 && to >= 180);
    foreach (int seed in Enumerable.Range(1, 12))
    {
        w = At(MantisProject.Tale.Wake.On(12, 1.5f), "+after.days=2", 19.5f); if (seed == 1) Ask("the litter stands there again", w.Running?.Id == "again"); var random = new Mantis.Core.SeededRandom(seed, 5); int i = 0; string lines = "", line = "";
        for (; i < 60 * 900 && w.Running != null; i++) { w.StepCommand(w.Running.Guide(w, random, .8f)); if (w.Voice != line) { line = w.Voice; if (line != "") lines += $"\n    {i / 60} s {line}"; } if (w.Fact("again.how") is "open" or "given" && w.Hour is > 21 and < 22) w.Hour = 5.5f; }
        Ask($"seed {seed}: ends as {w.Fact("again.end")} after {i / 60} s at {w.Hour:0.0}{(seed < 9 ? lines : "")}", w.Running == null && w.Fact("again.end") != "" && !w.Hunter.Seated);
        for (int k = 0; k < 120; k++) w.StepCommand(default); if (w.Running != null) Ask($"{w.Running.Id} begins", false);
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "echo"])
{
    // Everybody in Momiji tells once what has reached their door, after every end, and then talks about something else. And the two evenings begin for somebody who has walked with nobody.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    ProjectGame At(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) g.StepCommand(default); return g; }
    const string Before = "hunt.ape=settled+ape.name=Hihi+hunt.wake=none+hunt.home=none+hunt.mill=settled+mill.paid=1+otama=told+hunt.otama=none+hunt.night=none";
    foreach (var (who, fact, end, text) in MantisProject.Tale.Echo.Everything)
    {
        var w = At($"at:-420,-235,90:{Before}+{fact}={end}@11"); var soul = w.Souls.First(s => s.Id == who); string first = soul.Says(w), then = soul.Says(w);
        Ask($"{who} after {fact}={end}: {first}", first == text && then != text);
    }
    // Whoever gave a contract has the first word afterwards, once, and not before it is over.
    foreach (var (who, hunt, end, text) in MantisProject.Tale.Givers.Lines)
    {
        var w = At($"at:-420,-235,90:{Before}@11"); string? early = MantisProject.Tale.Givers.First(w, who); w.Facts["hunt." + hunt] = end; string? first = MantisProject.Tale.Givers.First(w, who), then = MantisProject.Tale.Givers.First(w, who);
        Ask($"{who} after {hunt}={end}: {first}", early == null && first == text && then == null && !MantisProject.Tale.Givers.Waits(w, who));
    }
    {
        // Isa speaks by herself as soon as one stands in her house, and Denzo when one talks to him.
        var p = MantisProject.Tale.Seat.Hearth; var w = At(FormattableString.Invariant($"at:{p.X + .8f:0.0},{p.Z:0.0},0:{Before}+hunt.seat=none+coast.seat=sat+ladle.asked=1+hunt.ladle=settled@11")); for (int i = 0; i < 900 && w.Fact("ladle.told") == ""; i++) w.StepCommand(default);
        Ask($"Isa says by herself: {w.Voice}", w.Fact("ladle.told") != "" && w.Voice.Contains("says Isa"));
    }
    Ask("nobody tells it before", MantisProject.Tale.Echo.Everything.All(e => { var w = At($"at:-420,-235,90:{Before}@11"); return w.Souls.First(s => s.Id == e.Who).Says(w) != e.Text; }));
    foreach (var (hunt, p) in new[] { ("bath", MantisProject.Tale.Evening.Middle), ("seat", MantisProject.Tale.Seat.Hearth) })
    {
        var w = At(FormattableString.Invariant($"at:{p.X:0.0},{p.Z:0.0},0:{Before}@19")); Ask($"{hunt} begins without the old travellers", w.Running?.Id == hunt);
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "stones"])
{
    // The game of stones along the roads: it begins after the mill, the answer always lies where the thing under the cup said, it ends at the teacher's hut, and whoever walks ahead knows you.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    ProjectGame At(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); Wait(g, 130); return g; }
    void Wait(ProjectGame g, int ticks) { for (int i = 0; i < ticks; i++) g.StepCommand(default); } void Goes(ProjectGame g, Vector3 to) { g.Hunter.Feet = g.Hunter.FeetBefore = Ground.On(to); Wait(g, 130); }
    Vector3 Spot(string id) => MantisProject.Tale.Stones.Everywhere.First(s => s.Id == id).At; Vector3 Seat(string id) => MantisProject.Tale.Stones.Everywhere.First(s => s.Id == id).Eye; Vector3 Away(string id) => MantisProject.Tale.Stones.Everywhere.Where(s => s.Id != id).MaxBy(s => MantisProject.Exact.Far(s.At, Spot(id))).Eye; const string Before = "hunt.ape=settled+ape.name=Hihi+hunt.wake=none+hunt.home=none+otama=told+hunt.otama=none+hunt.night=none";
    foreach (var (site, at, _) in MantisProject.Tale.Stones.Everywhere) Ask($"{site}: {MantisProject.Exact.Far(at, Isle.Of(site).At):0} m from the place, {Isle.RoadOff(at.X, at.Z):0.0} m beside the road", MantisProject.Exact.Far(at, Isle.Of(site).At) is > 8 and < 90 && Isle.RoadOff(at.X, at.Z) is > 3 and < 6);
    Ask("nothing stands there before the mill", At($"at:-420,-235,90:{Before}+roads.first=tokuji@11").Fact("stones.at") == ""); Ask("afterwards something does", At($"at:-420,-235,90:{Before}+hunt.mill=settled+mill.paid=1+roads.first=tokuji@11").Fact("stones.at") != "");
    foreach (string how in new[] { "strong", "careless" })
    {
        var w = At("stones:charcoal@11"); string road = "charcoal", end = ""; int put = 0; bool true_ = true;
        for (; put < 40 && end == ""; )
        {
            string at = w.Fact("stones.at"), board = w.Fact("stones.board"); var hand = MantisProject.Tale.Stones.Handles(w).ToArray(); if (hand.FirstOrDefault(x => x.Id == "stones.bow") is { } bow) { bow.Use(w); end = w.Fact("stones.end"); break; }
            if (!hand.Any(x => x.Id == "stones.board")) { Ask($"{how}: no stone can be put down at {at}, {MantisProject.Exact.Far(w.Hunter.Feet, Spot(at)):0.0} m away", false); break; }
            int cross = how == "strong" ? MantisProject.Tale.Stones.Answer(board, 'w') : board.IndexOf('.', 9 * (put % 9)); MantisProject.Tale.Stones.Plays(w, at, cross); put++; end = w.Fact("stones.end"); string next = w.Fact("stones.next"); if (w.Fact("told." + next) == "") Ask($"{how}: the map says nothing about {next}", false);
            if (MantisProject.Tale.Stones.Handles(w).Any()) Ask($"{how}: a second stone at {at}", false); Goes(w, Away(at)); Goes(w, Seat(next)); true_ &= w.Fact("stones.at") == next; road += " " + next; if (end == "") { if (w.Fact("stones.board").Count(c => c == 'b') != board.Count(c => c == 'b') + 1) Ask($"{how}: no answer at {next}", false); if (put < 7 && MantisProject.Tale.Stones.Five(w.Fact("stones.board"), 'b') != null) Ask($"{how}: over after {put}", false); }
        }
        if (end == "lost") { Goes(w, Away(w.Fact("stones.at"))); Goes(w, Seat("hermit")); }
        Ask($"{how}: {end} after {put} stones, {road}", end != "" && true_ && put >= 5 && w.Fact("stones.at") == "hermit" && w.Tick > 0); var tea = MantisProject.Tale.Stones.Handles(w).FirstOrDefault(x => x.Id == "stones.tea"); Ask($"{how}: a cup stands there", tea != null); tea?.Use(w); Ask($"{how}: once", !MantisProject.Tale.Stones.Handles(w).Any() && MantisProject.Tale.Stones.Calls(w) == null);
    }
    foreach (var (put, ends) in new[] { ("", ""), ("4", ""), ("9", "won") })
    {
        var w = At("hunt:parade:lead@3.7"); if (put != "") w.Facts["stones.n"] = put; if (ends != "") w.Facts["stones.end"] = ends; var random = new Mantis.Core.SeededRandom(3, 5); float low = 0; for (int i = 0; i < 60 * 45 && w.Running != null; i++) { w.StepCommand(w.Running.Guide(w, random, .8f)); low = MathF.Max(low, MantisProject.Tale.Front.Bowed(w)); }
        Ask($"with {(put == "" ? "no" : put)} stones whoever walked ahead bows by {low:0.00}, light in hand: {w.Hunter.Lamp.Lit}", put == "" ? low == 0 : low > .9f);
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "omens"])
{
    // The two signs in words for what helps against each great one: said once, to somebody known, and gone when the great one is gone.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    ProjectGame At(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) g.StepCommand(default); return g; }
    const string Before = "hunt.ape=settled+ape.name=Hihi+hunt.wake=none+hunt.home=none+hunt.mill=settled+mill.paid=1+otama=told+hunt.otama=none+hunt.night=none+echo.castle.jiro=1";
    foreach (var s in MantisProject.Tale.Omens.Everything)
    {
        string Known = (s.Who is "genzo" or "suma" ? "news." + s.Who : "said." + (s.Who == "ine" ? "quiet" : s.Who)) + "=1"; string? Hear(ProjectGame w) => w.Souls.FirstOrDefault(x => x.Id == s.Who) is { } soul ? soul.Says(w) : MantisProject.Folk.Travellers.Words.For(w, s.Who);
        List<string?> All(string more) { var w = At($"at:-420,-235,90:{Before}{more}@11"); return [.. Enumerable.Range(0, 8).Select(_ => Hear(w))]; }
        int known = All("+" + Known).Count(x => x == s.Says), over = All($"+{Known}+{s.End}=settled").Count(x => x == s.Says); string note = MantisProject.Tale.Leaves.Thought(At($"at:-420,-235,90:{Before}@11"), s.Place), later = MantisProject.Tale.Leaves.Thought(At($"at:-420,-235,90:{Before}+{s.End}=settled@11"), s.Place);
        Ask($"{s.Hunt}: said {known} times by {s.Who}, {over} times afterwards; the map says {note.Replace('\n', '/')}", known == 1 && over == 0 && note.Contains(s.Note) && !later.Contains(s.Note) && (s.Right == "" || !MantisProject.Tale.Leaves.Thought(At($"at:-420,-235,90:{Before}+{s.Right}=1@11"), s.Place).Contains(s.Note)));
    }
    foreach (var (who, says) in MantisProject.Tale.Eve.Rumours)
    {
        string known = (who == "genzo" ? "news.genzo" : "said." + (who == "ine" ? "quiet" : who)) + "=1"; int Count(string more) { var w = At($"at:-420,-235,90:{Before}+{known}{more}@11"); return Enumerable.Range(0, 9).Count(_ => (w.Souls.FirstOrDefault(x => x.Id == who) is { } soul ? soul.Says(w) : MantisProject.Folk.Travellers.Words.For(w, who)) == says); }
        int early = Count(""), near = Count("+hunt.lord=settled"), abbot = Count("+hunt.tengu=settled"), cut = Count("+hunt.lord=settled+hermit.last=1"); Ask($"{who} speaks of the old hut: {early} times before the lord, {near} after him, {abbot} after the abbot, {cut} once it is cut", (early, near, abbot, cut) == (0, 1, 1, 0));
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "morning"])
{
    // The first morning: the dog comes up the road, sits down, and carries a paper. Who sees it in Momiji knows it, and on an evening after the second contract somebody whistles for it.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); } PlayerCommand hand = new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact);
    foreach (string how in new[] { "waits", "takes", "walks" })
    {
        var w = new ProjectGame { Staged = "sixtieth@5.9" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); int sits = -1, offers = -1; string read = "";
        for (int i = 0; i < 60 * 40; i++)
        {
            if (sits < 0 && w.Dog.Visits) sits = i; bool there = MantisProject.Tale.Sixtieth.Handles(w).Any(); if (there && offers < 0) offers = i; if (w.LineTicks > 0 && !read.Contains(w.Line)) read += $"{i / 60}s “{w.Line}” ";
            var to = w.Dog.Feet + new System.Numerics.Vector3(0, .5f, 0) - w.Hunter.Eyes; if (how == "takes" && sits >= 0 && w.Fact("sixty.paper") == "") { w.Hunter.Yaw = Math.Atan2(-to.X, -to.Z); w.Hunter.Pitch = Math.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)); w.StepCommand(there ? hand : new(MoveY: .5f)); } else w.StepCommand(new(MoveY: how == "walks" ? 1 : 0));
        }
        Ask($"{how}: sits after {sits / 60.0:0.0} s, can be untied after {offers / 60.0:0.0} s, dog {w.Dog.Mood} at {w.Dog.Feet:0.00}; {read}", sits is > 60 and < 60 * 8 && (how == "takes") == (w.Fact("sixty.paper") != "") && (how == "waits") == (w.Fact("sixty.open") == ""));
    }
    foreach (string who in new[] { "genzo", "otama", "suma" }) { var w = new ProjectGame { Staged = "place:momiji@8" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); w.Facts["sixty.known"] = "not yet"; w.Hour = 9; for (int i = 0; i < 200; i++) w.StepCommand(default); var soul = w.Souls.First(s => s.Id == who); w.Hunter.Place(MantisProject.Ground.On(soul.Feet + new System.Numerics.Vector3(1.2f, 0, 1.2f)), new(1, 0, 0)); w.Dog.Place(w.Hunter.Feet + new System.Numerics.Vector3(1, 0, 0), MantisProject.Hounds.Dogs.Heel); w.Facts.Remove("sixty.known"); for (int i = 0; i < 400 && w.Fact("sixty.known") == ""; i++) w.StepCommand(default); Ask($"{who}: {w.Voice} {soul.Here} {w.Running?.Id} waits {MantisProject.Tale.Bride.Waits(w)} line {w.LineTicks} voice {w.VoiceTicks} {Exact.Far(soul.Feet, w.Hunter.Feet):0.0} dog {Exact.Far(w.Dog.Feet, w.Hunter.Feet):0.0}", soul.Here && w.Fact("sixty.known") != ""); }
{ var w = new ProjectGame { Staged = "at:-420,-235,90:hunt.ape=killed+hunt.wake=none+hunt.home=none+hunt.mill=settled@18.9" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); float when = 0; for (int i = 0; i < 60 * 130; i++) { w.StepCommand(default); if (when == 0 && w.Fact("hermit.whistle") != "") when = w.Hour; } Ask($"the whistle comes at {when:0.0}, on the map: {w.Fact("told.hermit").Replace("\n", " / ")}, {w.Running?.Id}", when > 19); }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "letter"])
{
    // Whoever could go up to the hut and does not is found by the runner in the second evening: standing, walking, running away from him, on different roads.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    const string three = "hunt.ape=killed+hunt.satori=settled+hunt.tengu=bound+hunt.wake=none+hunt.home=none+hunt.mill=settled+hunt.night=none+hunt.bath=none+hunt.roads=none+hunt.seat=none+hunt.lantern=bound+wet=gone+nozuchi=gone+ape.name=Hihi"; int count = MantisProject.Island.Isle.Beds.Count();
    var early = new ProjectGame { Staged = $"at:-420,-235,90:{three}@17.5" }; early.Reset(); early.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) early.StepCommand(default); Ask($"at first it only waits: '{early.Fact("letter")}'", early.Fact("letter") == "waits" && MantisProject.Tale.Letter.Runner(early) == null); early.Hour = 1; for (int i = 0; i < 60 * 185; i++) early.StepCommand(default); Ask($"three minutes later he has it: '{early.Fact("letter")}'", early.Fact("letter") == "runs");
    for (int b = 0; b < count; b++) foreach (string how in new[] { "stands", "walks", "runs" })
    {
        var bed = MantisProject.Island.Isle.Beds.ElementAt(b).ToArray(); int k = bed.Length / 2; var p = bed[k]; var on = Exact.Unit(Exact.Flat(bed[k + 1] - p)); var w = new ProjectGame { Staged = FormattableString.Invariant($"at:{p.X:0.0},{p.Z:0.0},0:{three}+letter=runs@18") }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
        if (Exact.Far(p, MantisProject.Island.Isle.Of("hermit").At) < 60) continue; w.Hunter.Place(MantisProject.Ground.On(p), on); int came = -1, took = -1, i = 0; string heard = ""; bool gone = false;
        for (; i < 60 * 260 && !gone && w.Fact("letter") != "none"; i++)
        {
            var he = MantisProject.Tale.Letter.Runner(w); if (he != null && came < 0) came = i; if (w.Voice is { Length: > 0 } v && !heard.Contains(v) && w.VoiceTicks > 0) heard += v + " "; float s = took < 0 && !(he is { Pace: 0 }) && how != "stands" ? 1 : 0;
            if (s > 0) { int at = Enumerable.Range(0, bed.Length).MinBy(j => Exact.Far(bed[j], w.Hunter.Feet)); var next = bed[Math.Min(bed.Length - 1, at + 1)]; w.Hunter.Yaw = Math.Atan2(-(next.X - w.Hunter.Feet.X), -(next.Z - w.Hunter.Feet.Z)); }
            w.StepCommand(new(MoveY: s, Held: how == "runs" && s > 0 ? PlayerButtons.Sprint : 0)); if (took < 0 && MantisProject.Tale.Letter.Handles(w).FirstOrDefault() is { } h && h.Id == "letter.take" && Exact.Far(h.At, w.Hunter.Eyes) < h.Reach) { h.Use(w); took = i; } if (took > 0 && MantisProject.Tale.Letter.Runner(w) == null) gone = true;
        }
        if (w.Fact("letter") == "none") { Console.WriteLine($"   road {b + 1}, hunter {how}: comes to the hut without it"); continue; }
        Ask($"road {b + 1}, hunter {how}: begins at {came / 60} s, letter at {took / 60} s, gone at {i / 60} s, from {p:0}; {(b == 0 ? heard : "")}", took > 0 && gone && w.Fact("letter") == "has" && w.Fact("told.last") == "hermit"); for (i = 0; i < 300; i++) w.StepCommand(default); if (MantisProject.Tale.Letter.Runner(w) != null) Ask("he comes twice", false);
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "wall"])
{
    // The last day: four pale places on the wall of the hut, each names a place for what one does not have, and by the hearth one waits for the evening. And the towel of ice is there for whoever gave her water.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    PlayerCommand ok = new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump), hand = new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact); const string three = "hunt.sarugami=settled+hunt.ape=killed+hunt.satori=settled+hunt.tengu=bound+hunt.wake=none+hunt.home=none+hunt.mill=settled+hunt.night=none+hunt.bath=none+hunt.roads=none+hunt.seat=none+ape.name=Hihi";
    ProjectGame At(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(ok); for (int i = 0; i < 20; i++) g.StepCommand(default); return g; }
    bool Use(ProjectGame g, string id, out string line) { g.Noticed = []; for (int i = 0; i < 3; i++) g.StepCommand(default); var h = g.Noticed!.FirstOrDefault(x => x.Id == id); g.Noticed = null; line = ""; if (h == null) return false; h.Use(g); line = g.Line; g.StepCommand(default); return true; }
    foreach (string has in new[] { "", "coast.ladle=open,water.towel=mine,dolls.coat=hand," })
    {
        var w = At("hermit:tidy@11@" + has + three.Replace("+", ",")); string told = "";
        for (int i = 0; i < 4; i++) { bool there = Use(w, "hermit.peg" + i, out string line); if (w.Fact("told.last") is { Length: > 0 } last && !told.Contains(last)) told += last + " "; Ask($"peg {i}: {line}", there && line != ""); }
        Ask($"places it names with '{has}': {told}", told == (has == "" ? "amagaura yunomori dolls " : "")); Ask($"and waits until {w.Hour:0.0}", Use(w, "hermit.wait", out string dark) && w.Hour >= 19 && MantisProject.Tale.Eve.May(w)); Console.WriteLine($"   {dark}");
    }
    foreach (string end in new[] { "settled", "bound", "killed" }) { var b = MantisProject.Tale.Evening.Towel(At($"at:-1478,-282,0:{three}+hunt.water={end}@11")) ?? MantisProject.Pass.BathYard.Steams(MantisProject.Pass.BathYard.Frozen); var w = At(FormattableString.Invariant($"at:{b.X:0.0},{b.Z + 1.2f:0.0},0:{three}+hunt.water={end}@11")); bool took = Use(w, "water.towel", out string line); Ask($"towel at {b:0.0} after {end}: {took} {line}", took == (end != "killed")); }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "shoes"])
{
    // Two kinds of feet by night: heard to the end by whoever walks, lost by whoever runs, and what one does with the sandals.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    ProjectGame At(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 20; i++) g.StepCommand(default); return g; }
    bool Use(ProjectGame g, string id) { g.Noticed = []; for (int i = 0; i < 3; i++) g.StepCommand(default); var h = g.Noticed!.FirstOrDefault(x => x.Id == id); g.Noticed = null; if (h == null) return false; h.Use(g); g.StepCommand(default); return true; }
    (int Ticks, int Heard) Follow(ProjectGame g, float pace, bool runs = false) { int t = 0, heard = 0; bool went = false; for (; t < 60 * 240; t++) { var (goes, at, _, _) = MantisProject.Tale.Shoes.Walks(g); went |= goes; if (went && !goes) break; var h = g.Hunter; var to = at - h.Feet; to.Y = 0; float far = to.Length(); g.StepCommand(default); if (goes && (runs ? heard > 300 && heard % 400 < 100 : far > 7)) { var step = MantisProject.Ground.On(h.Feet + to / far * (pace / 60)); h.FeetBefore = h.Feet; h.Feet = step; h.Face(at + new Vector3(0, 1.4f, 0)); } if (goes) heard++; } return (t, heard); }
    var (stand, toes) = MantisProject.Tale.Shoes.Step; Console.WriteLine($"on the step at {stand:0.00}, toes {toes:0.00}, door {MantisProject.Tale.Doors.Step(31).At:0.00}");
    var w = At("shoes"); var (_, on) = Follow(w, 1.3f); Ask($"whoever walks hears them for {on / 60} s, sandals {w.Fact("shoes")}", w.Fact("shoes") == "left" && on is > 60 * 50 and < 60 * 150);
    foreach (string how in new[] { "turn", "take" }) { var g = At("shoes:left"); bool did = Use(g, "shoes." + how); Ask($"{how}: {g.Fact("shoes")}", did && g.Fact("shoes") == (how == "turn" ? "turned" : "back")); Ask("and only once", !Use(g, "shoes.turn")); }
    var late = At("shoes:turned"); late.Hour = 21; late.Facts["after.days"] = "2"; late.Hunter.Feet = late.Hunter.FeetBefore = MantisProject.Ground.On(MantisProject.Tale.Doors.On(0)); for (int i = 0; i < 30; i++) late.StepCommand(default); Ask($"the evening after: {late.Fact("shoes")}", late.Fact("shoes") == "gone");
    foreach (string who_ in new[] { "chiyo", "tadasuke" }) Ask($"{who_}: {MantisProject.Tale.After.Says(late, who_)}", who_ != "chiyo" || MantisProject.Tale.After.Says(late, who_) != null);
    var fast = At("shoes"); Follow(fast, 4.5f, true); Ask($"whoever runs: scares {MantisProject.Tale.Shoes.Walks(fast).Scares}, sandals '{fast.Fact("shoes")}'", fast.Fact("shoes") == "" && fast.Fact("shoes.night") == "1");
    foreach (string end in new[] { "led", "dark" }) { var o = At("shoes"); o.Facts["parade.end"] = end; for (int i = 0; i < 600; i++) o.StepCommand(default); Ask($"nothing of it after {end}", !MantisProject.Tale.Shoes.Walks(o).Goes); }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "house"])
{
    // Before a hut that somebody has mended they stop for the length of a breath, and it costs nothing whoever stands there.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    foreach (string own in new[] { "", "+own.done=1" })
    {
        var w = new ProjectGame { Staged = $"at:-820,307,0:hermit.stroke=1+hermit.tidy=1+hermit.last=1+hunt.ape=settled+hunt.wake=none+hunt.home=none+hunt.mill=settled+hunt.lantern=settled+hunt.night=none+hunt.roads=none+otama=told+hunt.otama=none+ape.name=Hihi{own}@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
        for (int i = 0; i < 900 && w.Running == null; i++) w.StepCommand(default); var n = MantisProject.Tale.Parade.Of(w); int stands = 0; float bows = 0, doubt = 0;
        for (int i = 0; i < 320; i++) { w.StepCommand(default); n = MantisProject.Tale.Parade.Of(w); if (n.Honours > 0) stands++; bows = MathF.Max(bows, n.All.Max(a => a.Bows)); doubt = MathF.Max(doubt, n.Doubt); }
        Ask($"mended '{own}': they stand {stands} ticks, the lowest bow {bows:0.00}, doubt {doubt:0.00}, held {n.Held}, first at {n.All[0].Feet:0}, last at {n.All[^1].Feet:0}, house {MantisProject.Island.Isle.Of("hermit").At:0}, hunter {w.Hunter.Feet:0}", w.Running?.Id == "parade" && !n.Held && (own == "" ? stands == 0 : stands > 180 && bows > .8f) && doubt < .3f);
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "met"])
{
    // Who is dead is missing in every row, who froze goes along as a cape, and at the end those come out of the wood with whom one has settled, and lie down when nobody stands there any more.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    ProjectGame At(string stage) { var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) g.StepCommand(default); return g; }
    foreach (string row in new[] { "row", "wet", "place", "lead", "street", "dark" }) { string hour = row is "lead" or "street" or "dark" ? "4" : "23.4"; int all = MantisProject.Tale.Parade.Of(At($"hunt:parade:{row}@{hour}@hunt.mill=settled")).All.Length, less = MantisProject.Tale.Parade.Of(At($"hunt:parade:{row}@{hour}@hunt.mill=killed,hunt.lantern=killed")).All.Length; Ask($"{row}: {all} walk, and {less} without two who are dead", less == all - 2); }
    var w = At("hunt:parade:dark@4.1@hunt.sarugami=settled,hunt.ape=settled,ape.name=Hihi,studio.quiet=1"); var n = MantisProject.Tale.Parade.Of(w); var random = new Mantis.Core.SeededRandom(1, 2); var (at, _) = MantisProject.Tale.Beheld.Of(n); Ask($"two are there: {string.Join(" ", at.Select(p => p.ToString("0.0")))}, one stands at {w.Hunter.Feet:0.0} and looks to {w.Hunter.Ahead:0.0}", at.Length == 2);
    int t = 0, lies = 0; for (; t < 60 * 200 && w.Running != null; t++) { w.StepCommand(w.Running.Guide(w, random, 1)); lies = Math.Max(lies, MantisProject.Tale.Beheld.Of(n).Lies); } Ask($"they lay down in {lies} ticks, end {w.Fact("parade.end")} after {t / 60} s", lies > 600 && w.Fact("parade.end") == "dark");
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "week"])
{
    // Seven days after the first ending the last stroke is gone from the post again. One cuts it, they come, and one goes ahead of them until it is light.
    int bad = 0; void Ask(string what, bool right) { if (!right) bad++; Console.WriteLine($"{(right ? "ok" : "BAD")} {what}"); }
    ProjectGame At(string days, float hour) { var g = new ProjectGame { Staged = FormattableString.Invariant($"at:-820,307,0:parade.end=led+hunt.parade=none+hunt.wake=none+hunt.home=none+hunt.ape=settled+hunt.mill=settled+hunt.roads=none+hermit.stroke=1+hermit.tidy=1+hermit.last=1+after.gone=1+after.days={days}@{hour}") }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 60; i++) g.StepCommand(default); return g; }
    var w = At("6", 20.9f); Ask("on the sixth evening the sign is whole", MantisProject.Tale.Eve.Whole(w) && !MantisProject.Tale.Eve.May(w) && w.Running == null);
    w = At("7", 20.9f); Ask("on the seventh it is not", !MantisProject.Tale.Eve.Whole(w) && MantisProject.Tale.Eve.May(w)); var said = w.Souls.Select(s => MantisProject.Tale.After.Says(w, s.Id)).OfType<string>().ToList(); Ask($"{said.Count} have noticed", said.Count == 4);
    for (int i = 0; i < 600; i++) w.StepCommand(default); Ask("nobody comes by itself", w.Running == null); MantisProject.Tale.Eve.Cuts(w); Ask("the sign is whole again, and no second evening is kept", MantisProject.Tale.Eve.Whole(w) && w.Fact("eve.kept") == ""); for (int i = 0; i < 480; i++) w.StepCommand(default);
    Ask($"they come: {w.Fact("hunt.parade")}, {MantisProject.Tale.Parade.Of(w).All.Length} there, light {w.Hunter.Lamp.Lit}", w.Running?.Id == "parade" && w.Fact("hunt.parade") == "front" && w.Hunter.Lamp.Lit);
    var random = new Mantis.Core.SeededRandom(3, 9); int t = 0; for (; t < 60 * 700 && w.Running != null; t++) w.StepCommand(w.Running.Guide(w, random, .8f)); for (int i = 0; i < 120; i++) w.StepCommand(default);
    Ask($"it is light after {t / 60} s at {w.Hour:0.0}, end {w.Fact("parade.end")}, days '{w.Fact("after.days")}', cut '{w.Fact("after.cut")}'", w.Running == null && w.Fact("parade.end") == "led" && w.Fact("after.cut") == "" && w.Fact("after.days") == "" && MantisProject.Tale.Eve.Whole(w));
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "town"])
{
    // Whoever walks along and never takes the lantern comes into the street, and to a morning.
    var w = new ProjectGame { Staged = "hunt:parade:lead@3.7" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(3, 4); int i = 0, at = -1;
    for (; i < 60 * 500 && w.Running != null; i++) { bool street = MantisProject.Tale.Parade.Of(w).Row == 6; if (street && at < 0) at = i; w.StepCommand(w.Running.Guide(w, random, street ? 1 : -1)); }
    bool right = at > 0 && w.Fact("parade.end") == "town" && w.Fact("street.lost") == "" && w.Hour is > 6 and < 8; Console.WriteLine($"{(right ? "ok" : "BAD")} in the street after {at / 60} s, morning after {i / 60} s, end {w.Fact("parade.end")}, lost {w.Fact("street.lost")}"); Console.WriteLine($"{(right ? 0 : 1)} mistakes"); return right ? 0 : 1;
}
if (args is ["parade", "gate"])
{
    // At the first gate: with what is written about the hunter in the sleeve, with everything given on, and with everything kept.
    int bad = 0; foreach (string has in new[] { "", ":taken" }) foreach (float skill in new[] { 1, .35f, 0 })
    {
        var w = new ProjectGame { Staged = "hunt:parade:gate" + has + "@23.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(3, 4); int i = 0; float most = 0; bool tell = Environment.GetEnvironmentVariable("TELL") != null && has == "" && skill == .35f;
        for (; i < 60 * 300 && w.Running != null; i++) { var n = MantisProject.Tale.Parade.Of(w); most = Math.Max(most, n.Doubt); if (tell && i % 60 == 0) Console.WriteLine($"{i / 60} s: {MantisProject.Exact.Far(w.Hunter.Feet, MantisProject.Mountain.Gate.On(0, 0, MantisProject.Tale.Reading.Yours)):0.0} from the place, asks {n.Asks}, doubt {n.Doubt:0.00}, voice {w.VoiceTicks} {w.Voice}"); w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, skill)); }
        string end = w.Fact("parade.gate"); bool right = end == (skill > 0 ? "passed" : "late") && w.Running == null && w.Fact("parade.heard") == (skill == 1 ? has == "" ? "012" : "01" : skill > 0 ? has == "" ? "0123" : "013" : ""); if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {(has == "" ? ":all" : has)}, skill {skill}: {end} after {i / 60} s, heard {w.Fact("parade.heard")}, kept {w.Fact("parade.kept")}, doubt at most {most:0.00}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "road"])
{
    for (float s = 0; s < 420; s += 15) { var (at, ahead) = MantisProject.Tale.Parade.Along(s); Console.WriteLine($"{s}: {at:F0} {ahead:F2} gate {MantisProject.Exact.Far(at, new(-800, 0, 480)):0} ground {MantisProject.Ground.Height(at.X, at.Z):0.0}"); }
    var w = new ProjectGame { Staged = "hunt:parade:row@23.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(3, 4); int row = -1;
    for (int i = 0; i < 60 * 400 && w.Running != null; i++) { var n = MantisProject.Tale.Parade.Of(w); if (n.Row != row) { row = n.Row; Console.WriteLine($"row {row} at {i / 60} s, hunter {MantisProject.Tale.Parade.Find(w.Hunter.Feet).S:0}, from {n.From:0}"); } w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, 1)); } Console.WriteLine($"end at {MantisProject.Tale.Parade.Find(w.Hunter.Feet).S:0} {w.Hunter.Feet:F0}"); return 0;
}
if (args is ["parade", "dolls"])
{
    // The small ones, with the coat and without: how often the dog came to the wrong whistle.
    int bad = 0; foreach (string has in new[] { ":coat", "" }) foreach (float skill in new[] { 1, .55f, .35f, 0 })
    {
        string row = ""; int passed = 0, lost = 0; float all = 0; for (int seed = 0; seed < 4; seed++)
        {
            var w = new ProjectGame { Staged = "hunt:parade:row:dolls" + has + "@23.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(seed + 3, 4); int behind = 0, i = 0, from = -1, whistles = 0; bool dressed = false;
            for (; i < 60 * 300 && w.Running != null; i++) { var n = MantisProject.Tale.Parade.Of(w); if (n.In && from < 0) from = i; behind = Math.Max(behind, n.Lost); whistles = Math.Max(whistles, n.Whistles); dressed |= n.Dressed; if (Environment.GetEnvironmentVariable("TELL") != null && seed == 0 && skill == .35f && i % 60 == 0) Console.WriteLine($"{i / 60} s: {n.S - MantisProject.Tale.Parade.Find(w.Hunter.Feet).S:0.0} behind, V {n.V:0.0}, doubt {n.Doubt:0.00}, calls {n.Calls}, pull {n.Pull:0.00}, lured {n.Lured}, dog {MantisProject.Exact.Far(w.Dog.Feet, w.Hunter.Feet):0.0} m away, wants {MantisProject.Exact.Far(w.Dog.Feet, n.Dog):0.0}, offer {w.Offer?.Id}"); w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, skill)); }
            row += $" {w.Fact("parade.dolls")} {(i - from) / 60}s whistles {whistles} lured {w.Fact("parade.lured")}{(dressed ? " dressed" : "")} left behind {behind};"; lost += behind; all += (i - from) / 60f; if (w.Fact("parade.dolls") == "passed") passed++; if (w.Running != null) bad++;
        }
        bool right = skill > .5f ? passed == 4 && lost == 0 : skill > 0 || passed == 0 && lost > 0; if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {(has == "" ? ":nothing" : has)}, skill {skill}: passed {passed} of 4, {all / 4:0} s:{row}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade", "wet", ..])
{
    // The wet row, with a ladle without a bottom, with a whole one, and with nothing.
    int bad = 0; foreach (string has in new[] { ":ladle", ":whole", "" }) foreach (float skill in new[] { 1, .55f, .35f, 0 })
    {
        string row = ""; int passed = 0, held = 0; float all = 0; for (int seed = 0; seed < 6; seed++)
        {
            var w = new ProjectGame { Staged = "hunt:parade:row:wet" + has + "@23.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(seed + 3, 4); int lost = 0, i = 0, from = -1, caught = 0;
            for (; i < 60 * 240 && w.Fact("parade.wet") == ""; i++) { var n = MantisProject.Tale.Parade.Of(w); if (args.Length > 2 && seed == 0 && skill == 1 && has == "" && i % 60 == 0) Console.WriteLine($"{i / 60} s: {n.S - MantisProject.Tale.Parade.Find(w.Hunter.Feet).S:0.0} behind the first, hand {n.Hand} out {n.Out:0.0} fist {n.Fist:0.0} breath {n.Breath}, V {n.V:0.0}, doubt {n.Doubt:0.00}, in {n.In}"); if (n.Row != 1 && i > 60) { row += " wrong row"; break; } if (n.In && from < 0) from = i; lost = Math.Max(lost, n.Lost); caught = Math.Max(caught, n.Caught); w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, skill)); }
            row += $" {w.Fact("parade.wet")} {(i - from) / 60}s held {caught} left behind {lost} gave {w.Fact("parade.gave")};"; held += caught; all += (i - from) / 60f; if (w.Fact("parade.wet") == "passed") passed++; else if (w.Fact("parade.wet") == "") bad++;
        }
        bool right = skill > .5f ? passed == 6 && held <= (skill > .9f || has == ":ladle" ? 0 : 6) : skill > 0 || held >= 6 && passed == 0; if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} {(has == "" ? ":nothing" : has)}, skill {skill}: passed {passed} of 6, {all / 6:0} s, held {held} times:{row}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["parade"])
{
    // The last row of the parade by five people, eight times each: how long, how often they were asked, and how much of the time somebody stared.
    int bad = 0; foreach (float skill in new[] { 1, .8f, .55f, .35f, 0 })
    {
        string row = ""; int passed = 0, asked = 0; for (int seed = 0; seed < 8; seed++)
        {
            var w = new ProjectGame { Staged = "hunt:parade:row@23.4" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(seed + 3, 4); int asks = 0, lost = 0, stares = 0, i = 0, in_ = 0, from = -1; bool was = false;
            for (; i < 60 * 240 && w.Fact("parade.row") == ""; i++) { var n = MantisProject.Tale.Parade.Of(w); if (n.In && from < 0) from = i; if (n.Asks && !was) asks++; lost = Math.Max(lost, n.Lost); was = n.Asks; if (n.In) in_++; if (n.Doubt > .26f) stares++; w.StepCommand(MantisProject.Hunt.Of("parade")!.Guide(w, random, skill)); }
            row += $" {w.Fact("parade.row")} {(i - from) / 60}s asked {asks} left behind {lost} stared {stares / 60}s;"; asked += asks; if (w.Fact("parade.row") == "passed") passed++; else if (w.Fact("parade.row") == "") bad++;
        }
        bool right = skill > .7f ? asked == 0 && passed == 8 : skill > .5f ? asked <= 8 && passed >= 6 : skill > 0 || asked >= 8; if (!right) bad++; Console.WriteLine($"{(right ? "yes" : "NO ")} skill {skill}: passed {passed} of 8, asked {asked} times:{row}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["seat"])
{
    // The evening in Amagaura in four ways, see Tale.Seat.Guide. Then each step once more from a saved game.
    int bad = 0;
    foreach (int pick in Environment.GetEnvironmentVariable("PICK") is { } only ? new[] { int.Parse(only) } : new[] { 0, 1, 2, 3, 10, 11, 12, 13 })
    {
        var w = new ProjectGame { Staged = "hunt:seat@17.8" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var random = new Mantis.Core.SeededRandom(2, 4); string step = "", said = "", tells = ""; int end = 0, i = 0; const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        for (; i < 60 * 500 && end == 0; i++)
        {
            MantisProject.Tale.Seat.Of(w).Pick = pick % 10; w.StepCommand(MantisProject.Hunt.Of("seat")!.Guide(w, random, .5f)); string now = w.Fact("hunt.seat");
            if (now != step) { step = now; tells += $"\n      {i / 60,4} s {w.Hour,4:F1}h step {step} at {w.Hunter.Feet:F1}, {w.Facts.GetValueOrDefault("coast.seat")} {w.Facts.GetValueOrDefault("coast.clap")} {w.Facts.GetValueOrDefault("coast.nami")}"; }
            if (w.VoiceTicks > 0 && w.Voice != said) { said = w.Voice; tells += $"\n      {i / 60,4} s {w.Hour,4:F1}h {said}"; }
            if (Environment.GetEnvironmentVariable("EACH") == "way" && i % 120 == 0 && step != "") tells += $" {w.Hunter.Feet:F1}";
            if (step == "none") end = i;
            // Whoever stops and goes on later begins the step again.
            if (pick >= 10 && now == new[] { "calm", "light", "night", "night" }[pick % 10] && w.Facts.TryAdd("test.saved", "1"))
            {
                string json = ((System.Text.Json.Nodes.JsonObject)typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!.Invoke(w, null)!).ToJsonString(); var later = new ProjectGame { Staged = "hunt:seat@17.8" }; later.Reset(); later.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
                typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!.Invoke(later, [System.Text.Json.Nodes.JsonNode.Parse(json)]); w = later; tells += $"\n      {i / 60,4} s loaded in step {w.Fact("hunt.seat")}, facts {w.Facts.Count}"; step = "";
            }
        }
        string first = new[] { "sat clapped held", "door still took", "sat still in", "door clapped" }[pick % 10], came = $"{w.Fact("coast.seat")} {w.Fact("coast.clap")} {w.Fact("coast.nami")}".Trim(); bool right = end > 0 && came == first && w.Fact("seat.seen") == "1" && !w.Hunter.Seated; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {first}{(pick >= 10 ? ", saved and loaded" : "")}: over after {end / 60} s at {w.Hour:F1}h, at {w.Hunter.Feet:F1}, step {step}, came {came}{tells}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["vixen"])
{
    // A woman with a lantern on the pass road: believe her, believe nobody, read the snow, ask her, or go home.
    int bad = 0;
    foreach (string how in new[] { "believes", "blade", "reads", "asks", "leaves" })
    {
        var w = new ProjectGame { Staged = "vixen:" + how + "@21" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var guide = new MantisProject.Hounds.KuzuhaGuide(how); int over = 0;
        for (int i = 0; i < 60 * 150; i++) { w.StepCommand(guide.Press(w)); if (over == 0 && w.Fact("fox.first") != "") over = i; }
        string fact = w.Fact("fox.first"); bool wet = how == "believes", right = fact == how switch { "believes" => "ice", "blade" => "drawn", "reads" => "read", "asks" => "asked", _ => "left" } && guide.Wet > 0 == wet && w.Hunter.Health == 100 && (!wet || MantisProject.Hounds.Tarn.Shore(w.Hunter.Feet) > 0) && !w.Hunter.Seated && !w.Dog.Lies; if (!right) bad++;
        Console.WriteLine($"{(right ? "yes" : "NO ")} {how,-9} ends '{fact}' after {over / 60} s, {guide.Wet / 60f:F1} s in the water, furthest out {guide.Out:F1} m, now {MantisProject.Hounds.Tarn.Shore(w.Hunter.Feet):F1} m from the shore, dog {w.Dog.Mood}, health {w.Hunter.Health:F0}");
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["further"])
{
    // rounds.cs -- further: the recorded game, from the litter to the town, and where it is every ten seconds.
    Pilot.Record(60 * 600, further: true, watch: (g, _) => { if (g.Tick % 600 == 0) Console.WriteLine($"{g.Tick,6} {g.Chapter} {g.Hour:F1} {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))} at {g.Hunter.Feet:F1} reading {g.Reading} | {(g.LineTicks > 0 ? g.Line : g.VoiceTicks > 0 ? g.Voice : "")}"); }); return 0;
}
if (args is ["stems"])
{
    // rounds.cs -- stems: how many young bamboos stand in each group, how far each is from a way, and that a blade cuts them and a saved game keeps it.
    foreach (var g in MantisProject.Blade.Stems.All.GroupBy(o => o.Seed / 40 % 100)) Console.WriteLine($"group {g.Key}: {g.Count()} at {g.First().Foot:0.0}, nearest to a way {g.Min(o => MantisProject.Island.Woods.Free(o.Foot.X, o.Foot.Z)):0.0}, high {g.Min(o => o.High):0.0} to {g.Max(o => o.High):0.0}");
    var w = new ProjectGame { Staged = "stems@17" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); foreach (int side in new[] { 1, -1, 1, -1 }) for (int i = 0; i < 50; i++) w.StepCommand(new(MoveX: side, MoveY: .4, Pressed: i == 0 ? PlayerButtons.Fire : 0));
    int gone = MantisProject.Blade.Stems.Gone(w); Console.WriteLine($"cut {gone}: {w.Fact("stems")}"); int through = 0;
    foreach (double way in new[] { -1.0, 0 }) foreach (double down in new[] { -.4, -.6, -.8 }) foreach (bool low in new[] { false, true })
    {
        var d = new ProjectGame { Staged = "ape:rope" }; d.Reset(); d.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < 30; i++) d.StepCommand(new(LookY: Math.Clamp((down - d.Hunter.Pitch) * .3, -.1, .1), Held: low ? PlayerButtons.Crouch : 0, Pressed: i == 25 ? PlayerButtons.Prone : 0)); int laid = d.Ropes.Count;
        for (int i = 0; i < 40; i++) d.StepCommand(new(MoveY: i < 2 ? way : 0, Held: low ? PlayerButtons.Crouch : 0, Pressed: i == 0 ? PlayerButtons.Fire : 0)); if (d.Loose.Count > 0) through++; Console.WriteLine($"rope: {(way < 0 ? "from above" : "from the side")}, looking down {-down:0.0}, {(low ? "low" : "standing")}: laid {laid}, cut {d.Loose.Count}, the ape {d.Ape.Mood}");
    }
    return gone > 0 && through > 0 ? 0 : 1;
}
if (args is ["players", ..])
{
    // rounds.cs -- players [runs] [skill]: the recorded game (Core/Pilot.cs) played by many. If a change of the rules lets the recorded player fall, one of the others here takes the place.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 24; float can = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : .8f; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k => { string said = "never came to the page"; ProjectGame game = null!; Pilot.Record(35900, k + 1, can, further: true, watch: (g, _) => { game = g; if (g.Chapter == Chapter.Page && g.Since == 1) said = $"{g.Verdict} named {(g.RightName ? "right" : "wrong")} falls {g.Falls} cuts {g.Hits}"; }); lines[k] = $"{k + 1,3} {said}, end {game.Tick} in {game.Chapter} {game.Arrived?.Id}"; });
    foreach (string line in lines) Console.WriteLine(line); return 0;
}
if (args is ["asks", ..])
{
    // NIGHT_STAGE=ape:asks rounds.cs -- asks [seed] [skill]: tick by tick what happens in one part of the fight with the ape, for pictures.
    int who = args.Length > 1 ? int.Parse(args[1]) : 11; float can = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : .8f; string was = "";
    Pilot.Record(60 * 90, who, can, further: true, watch: (g, c) =>
    {
        string now = $"{g.Chapter} {g.Ape.Mood} {(g.Ape.Mood == MantisProject.Great.Mood.Attack ? g.Ape.Blow?.Name : "")} asked {g.Ape.Asked} | {g.Hunter.Act} {(g.Hunter.Round > 0 ? "ROUND" : "")} {(g.Hunter.SinceParry == 0 ? "PARRY" : "")} blows {g.Hunter.Blows.Count}";
        if (now != was) Console.WriteLine($"{g.Tick,5} {now} health {g.Ape.Health:0} you {g.Hunter.Health:0} far {Exact.Far(g.Ape.Feet, g.Hunter.Feet):0.00} at {g.Hunter.Feet:0.0} ape {g.Ape.Feet:0.0}"); was = now;
    }); return 0;
}
if (args is ["third", ..])
{
    // rounds.cs -- third: whoever falls for the third time in the den begins at the trick that threw him, with what he has already done to the ape.
    int wrong = 0;
    foreach (string trick in new[] { "slam", "grab", "hook" }) foreach (int before_ in new[] { 1, 2 }) foreach (float health in new[] { 240f, 120f })
    {
        var d = new ProjectGame { Staged = "ape:den" }; d.Reset(); d.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); d.Falls = before_; d.Ape.Health = health; d.Hunter.Health = 1; d.Hunter.Bitten(50, d.Ape.Feet, trick);
        for (int i = 0; i < 172; i++) d.StepCommand(default); float kept = d.Ape.Health; string first = "none", came = d.Ape.Dark ? "in the dark" : "awake or asleep"; d.Hunter.Health = 100;
        for (int i = 0; i < 1500 && first == "none"; i++) { d.StepCommand(new(MoveY: i < 90 ? 1 : 0, Held: PlayerButtons.Sprint, Pressed: i == 100 ? PlayerButtons.Fire : 0)); d.Hunter.Health = 100; if (d.Ape.Mood == MantisProject.Great.Mood.Attack && !d.Ape.Dark) first = d.Ape.Blow?.Name ?? "?"; }
        bool good = before_ < 2 ? kept > health : kept == health && (health < 190 || first == trick); if (!good) wrong++; Console.WriteLine($"fall {d.Falls} by {trick} at {health}: goes on at {kept}, {came}, first blow {first}{(good ? "" : "   WRONG")}");
    }
    return wrong == 0 ? 0 : 1;
}
if (args is ["hour", ..])
{
    // rounds.cs -- hour [seed] [skill] [verdict]: the whole first hour, played by somebody who has never seen it, event by event, and every stretch in which nothing happens.
    int who = args.Length > 1 ? int.Parse(args[1]) : 3; float can = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : .55f; var end = (Verdict)(args.Length > 3 ? int.Parse(args[3]) : 3);
    var before = new Dictionary<string, string>(); long event_ = 0; string last = "the title"; var empty = new List<string>(); ProjectGame g0 = null!; int walked = 0, still = 0; Vector3 feet = default;
    string At(long t) => $"{t / 3600,2}:{t / 60 % 60:00}";
    Newcomer.Record(60 * 60 * 40, who, can, end, (g, n) =>
    {
        g0 = g; if (Exact.Far(feet, g.Hunter.Feet) > .01f) walked++; else still++; feet = g.Hunter.Feet;
        void See(string what, string value)
        {
            if (before.GetValueOrDefault(what, "") == value) return; before[what] = value; if (value == "") return;
            if (g.Tick - event_ > 60 * 20) empty.Add($"{At(event_)} to {At(g.Tick)}, {(g.Tick - event_) / 60} s, after '{last}'");
            (event_, last) = (g.Tick, what + " " + value); Console.WriteLine($"{At(g.Tick)} {g.Tick,6} {g.Hour,4:F1}h {what,-7} {value}   [{g.Hunter.Feet.X:F0},{g.Hunter.Feet.Z:F0}]");
        }
        See("ape", g.Ape.Calmed ? g.Ape.Finished ? "ends in the round cut" : "asks " + g.Ape.Asked : g.Ape.Dark ? "in the dark" : ""); See("fell", g.Falls > 0 ? g.Falls + " by " + g.Hunter.LastBlow : ""); See("round", g.Hunter.RoundsDone > 0 ? $"{g.Hunter.RoundsDone} on {g.Rival?.GetType().Name}" : "");
        if (g.Ape.Mood == MantisProject.Great.Mood.Attack && g.Ape.Ticks == 1 && Environment.GetEnvironmentVariable("BLOWS") == "1") Console.WriteLine($"      {g.Tick} {g.Chapter} {g.Ape.Blow?.Name} asked {g.Ape.Asked} health {g.Ape.Health:0} you {g.Hunter.Health:0}");
        See("chapter", g.Chapter.ToString()); See("place", g.Arrived?.Id ?? ""); See("line", g.LineTicks > 0 ? g.Line : ""); See("voice", g.VoiceTicks > 0 ? g.Voice : ""); See("foe", g.Rival == null ? "" : g.Rival.GetType().Name + " is there");
        See("hand", g.Near?.Text is { } s ? "sign: " + s : g.Offer?.Text ?? ""); See("scroll", g.Reading ? "open at leaf " + g.Leafed : ""); See("contract", g.Running == null ? "" : g.Running.Id + " " + g.Fact("hunt." + g.Running.Id)); See("ending", g.Fresh); See("lights", g.Fact("lights")); See("bowl", g.Fact("night.bowl")); See("fox", MantisProject.Hounds.Vixen.Of(g).Now is MantisProject.Hounds.Vixen.Does.Hunts ? "" : MantisProject.Hounds.Vixen.Of(g).Now.ToString()); See("road", MantisProject.Hounds.Roadside.Of(g).News); See("eel", MantisProject.Tale.Trap.Of(g).State); See("bed", MantisProject.Tale.WayBack.Shown(g) ? "the cucumbers" : ""); See("meal", MantisProject.Yokai.Otama.Of(g).Meal is { } meal ? $"{meal.Now} {meal.Bites}" : ""); See("knock", g.Fact("night.knock")); See("dog", g.Chapter != Chapter.Litter || g.Dog.Mood != MantisProject.Hounds.Dogs.Bars ? "" : g.Smell != ProjectGame.Nose.Leaves ? "runs from what fell on the roof" : g.Dog.Holds ? "holds its breath" : g.SmellTicks >= 620 ? "hears something above" : "comes to the bars"); See("falls", g.Falls == 0 ? "" : g.Falls.ToString()); See("beast", g.Chapter is Chapter.Free ? "" : g.Ape.Mood is Mood.Attack or Mood.Stalk ? "fights" : g.Ape.Mood.ToString());
        See("brook", g.Asides.Now is MantisProject.Great.Asides.Does.Waits or MantisProject.Great.Asides.Does.Gone ? "" : g.Asides.Now == MantisProject.Great.Asides.Does.Washes && MantisProject.Exact.Far(g.Hunter.Feet, MantisProject.Great.Asides.Bank) > 34 ? "" : g.Asides.Now.ToString());
    });
    Console.WriteLine($"end at {At(g0.Tick)}, walked {walked / 60} s, stood {still / 60} s, falls {g0.Falls}, facts: {string.Join(", ", g0.Facts.Select(f => f.Key + "=" + f.Value))}"); Console.WriteLine("Nothing new for more than 20 s:"); foreach (string e in empty) Console.WriteLine("  " + e); if (g0.Tick > 60 * 60 * 35) { Console.WriteLine($"FAILED: the first hour has not ended after 35 minutes, last '{last}' at {At(event_)}, stands at {g0.Hunter.Feet:0.0}"); return 1; } return 0;
}
if (args is ["between", ..])
{
    // rounds.cs -- between [seed] [skill] [from] [to]: a screen draws frames between two ticks. The picture just after a tick must be the one just before it, or the view shakes and things tremble.
    // One line for each kind of jump: what, how far at most, how often, and the first tick.
    int who = args.Length > 1 ? int.Parse(args[1]) : 3; float can = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : .55f; int from = args.Length > 3 ? int.Parse(args[3]) : 0, to = args.Length > 4 ? int.Parse(args[4]) : 60 * 60 * 40;
    var jumps = new SortedDictionary<string, (float Most, int Times, long First)>(); int all = 0; var spent = Stopwatch.StartNew(); Matrix4x4 view = default; var were = new List<(Mantis.Rendering.Mesh Mesh, Matrix4x4[] At, Matrix4x4[]? Bones)>(); var lamps = new List<Mantis.Rendering.LocalLight>(); int cut = 0; bool have = false; string told = "";
    void Jump(string what, float far, long tick) { if (Environment.GetEnvironmentVariable("EACH") is { } each && what.Contains(each)) Console.WriteLine($"{tick} {far:0.000} {what} | {told}"); var (most, times, first) = jumps.GetValueOrDefault(what, (0, 0, tick)); jumps[what] = (MathF.Max(most, far), times + 1, first); }
    static string Beside(ProjectGame g, Vector3 at) => new (string Name, Vector3 At)[] { ("the hands", g.Hunter.Eyes), ("the lantern", g.Hunter.Lamp.At), ("the dog", g.Dog.Feet), ("the beast", (g.Rival ?? g.Ape).Heart), ("nothing", at + new Vector3(3, 0, 0)) }.Concat(g.Souls.Select(s => (s.Id, s.Feet))).MinBy(p => Vector3.Distance(p.Item2, at)).Item1;
    static float Off(Matrix4x4 a, Matrix4x4 b) => MathF.Max(Vector3.Distance(Vector3.Transform(new(.5f, .5f, .5f), a), Vector3.Transform(new(.5f, .5f, .5f), b)), Vector3.Distance(Vector3.Transform(new(-.5f, .5f, 0), a), Vector3.Transform(new(-.5f, .5f, 0), b)));
    Newcomer.Record(to, who, can, (Verdict)3, (g, n) =>
    {
        if (g.Tick < from) return; all++;
        { var h = g.Hunter; told = $"at {string.Join(" ", g.Ape.Stones.Select(s => $"{s.At:0.0}"))} {h.Act} {h.Ticks} way {h.Way} inside {h.Inside} hurt {h.SinceHurt} parry {h.SinceParry} frozen {g.Frozen} lamp {h.Lamp.Where} beast {(g.Rival ?? g.Ape).Heart:0.00}"; }
        var now = g.Draw(true, 1.6f, 0, 0);
        if (have && now.CameraShot == cut)
        {
            // Where a point ten metres ahead lands on the screen, in pixels of a screen 1080 high.
            Matrix4x4.Invert(view, out var back); float most = 0; foreach (var corner in new[] { new Vector4(0, 0, .99f, 1), new(.7f, .7f, .99f, 1), new(-.7f, -.7f, .99f, 1) }) { var p = Vector4.Transform(corner, back); p /= p.W; var q = Vector4.Transform(p, now.ViewProjection); /* Far from the middle of the world the way there and back is not exact, so the old view is asked the same. */ var o = Vector4.Transform(p, view); most = MathF.Max(most, 540 * new Vector2(q.X / q.W - o.X / o.W, q.Y / q.W - o.Y / o.W).Length()); }
            if (most > 1.5f) Jump($"THE VIEW in {g.Chapter} {g.Hunter.Act}, pixels", most, g.Tick);
            var byMesh = new Dictionary<Mantis.Rendering.Mesh, int>(ReferenceEqualityComparer.Instance); var before = were.GroupBy(w => w.Mesh, ReferenceEqualityComparer.Instance).ToDictionary(w => w.Key!, w => w.ToList(), ReferenceEqualityComparer.Instance);
            foreach (var b in now.Batches)
            {
                if (b.Instances.Length is 0 or > 400) continue; int k = byMesh.GetValueOrDefault(b.Mesh); byMesh[b.Mesh] = k + 1; if (!before.TryGetValue(b.Mesh, out var list) || k >= list.Count || list[k].At.Length != b.Instances.Length) continue;
                // Of many things some may begin anew, such as drops that reached the ground, so the middle one counts.
                var offs = new float[b.Instances.Length]; for (int i = 0; i < offs.Length; i++) offs[i] = Off(list[k].At[i], b.Instances[i].Model); Array.Sort(offs); float far = offs.Length < 8 ? offs[^1] : offs[offs.Length / 2]; if (far > .02f) Jump($"{b.Id ?? b.Mesh.Source?.Asset ?? $"unnamed, {b.Mesh.VertexCount} corners, near {Beside(g, b.Instances[0].Model.Translation)}"} x{b.Instances.Length} in {g.Chapter}, metres", far, g.Tick);
                // Bones: what a point near them does in the space of the body.
                if (b.Mesh.Skin?.Palette is { } bones && list[k].Bones is { } old && old.Length == bones.Length) { float bent = 0; for (int i = 0; i < bones.Length; i++) bent = MathF.Max(bent, Off(old[i], bones[i])); if (bent > .02f) Jump($"bones of {b.Id ?? b.Mesh.Source?.Asset ?? $"something near {Beside(g, b.Instances[0].Model.Translation + b.Mesh.Skin!.Palette[0].Translation)}, {b.Mesh.VertexCount} corners,"} in {g.Chapter}, metres", bent, g.Tick); }
            }
            if (lamps.Count == now.LocalLights.Length) for (int i = 0; i < lamps.Count; i++) { var (a, b) = (lamps[i], now.LocalLights[i]); string near = Beside(g, b.Position); if (Vector3.Distance(a.Position, b.Position) is > .02f and var gone) Jump($"a light near {near} in {g.Chapter}, metres", gone, g.Tick); float strong = MathF.Max(a.Intensity.Length(), b.Intensity.Length()); if (strong > .02f && (a.Intensity - b.Intensity).Length() / strong is > .12f and var shines) Jump($"brightness of a light near {near} in {g.Chapter}, share", shines, g.Tick); }
        }
        var late = g.Draw(true, 1.6f, 0, 1); view = late.ViewProjection; cut = late.CameraShot; were.Clear(); foreach (var b in late.Batches) if (b.Instances.Length is > 0 and <= 400) were.Add((b.Mesh, Array.ConvertAll(b.Instances, i => i.Model), b.Mesh.Skin?.Palette.ToArray())); lamps = [.. late.LocalLights]; have = true;
    });
    foreach (var (what, j) in jumps.OrderByDescending(j => j.Value.Times * MathF.Min(j.Value.Most, 50))) Console.WriteLine($"{j.Most,9:0.00} {j.Times,6} times from {j.First,6}  {what}"); Console.WriteLine($"{all} ticks, {jumps.Count} kinds of jumps, {spent.Elapsed.TotalSeconds:F0} s"); return 0;
}
if (args is ["saves", ..])
{
    // rounds.cs -- saves [seed] [skill] [verdict] [seconds]: the first hour is saved again and again, and each time somebody starts the game anew and goes on from there.
    // The menu is tried first: whoever has an old hunt is asked before it is painted over. What was there before and is not there after, and whoever does not get as far as the one who never stopped, is a line.
    int who = args.Length > 1 ? int.Parse(args[1]) : 3; float can = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : .55f; var end = (Verdict)(args.Length > 3 ? int.Parse(args[3]) : 3); int gap = args.Length > 4 ? int.Parse(args[4]) * 60 : 1500;
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var keep = typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!;
    // How far somebody is: the chapter, and the steps of all contracts in the order in which they came.
    string Far(ProjectGame g) => g.Chapter == Chapter.Free ? string.Join(" ", g.Facts.Where(f => f.Key.StartsWith("hunt.")).Select(f => f.Key[5..] + ":" + f.Value).Order()) : g.Chapter.ToString();
    string Has(ProjectGame g) => $"charms {g.Charms} | health {g.Hunter.Health:0} | ropes {g.Carried} | bow {g.Fact("bow")} arrows {g.Hunter.Bow.Arrows} | lamp {g.Hunter.Lamp.Where} {g.Hunter.Lamp.Lit} | friends {g.Friends} | at {g.Hunter.Feet.X:0},{g.Hunter.Feet.Y:0},{g.Hunter.Feet.Z:0} | hour {g.Hour:0.0} | sits {g.Hunter.Seated}";
    var saves = new List<(int Tick, string Json, string Far, string Has, Chapter Chapter)>(); var steps = new List<(int Tick, string Far)>();
    var told = new Dictionary<string, int>(); var tolds = new HashSet<string>(); Newcomer.Record(60 * 60 * 40, who, can, end, (g, n) => { if (g.Stage != Stage.Play) return; if (g.Voice != "" && g.VoiceTicks > 0 && !told.TryAdd(g.Voice, (int)g.Tick) && g.Tick > told[g.Voice] + 1200) tolds.Add(g.Voice); string far = Far(g); if (steps.Count == 0 || steps[^1].Far != far) steps.Add(((int)g.Tick, far)); if (g.Tick % gap == 0) saves.Add(((int)g.Tick, ((System.Text.Json.Nodes.JsonObject)keep.Invoke(g, null)!).ToJsonString(), far, Has(g), g.Chapter)); });
    Console.WriteLine($"{saves.Count} saves, {steps.Count} steps"); var m = new ProjectGame(); m.Reset(); PlayerCommand ok = new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump), down = new(MoveY: -1);
    // Play, pause, down to the title, and there down to the new game: two presses begin it, and one alone does not.
    string Now() => $"{m.Stage} page {typeof(MantisProject.MenuGame).GetField("_page", Hidden)!.GetValue(m)}"; void Do(params PlayerCommand[] all) { foreach (var c in all) { m.StepCommand(c); m.StepCommand(default); } }
    m.StepCommand(default); Do(ok); string way = Now(); for (int i = 0; i < 300; i++) m.StepCommand(default); Do(new PlayerCommand(Held: PlayerButtons.Pause, Pressed: PlayerButtons.Pause)); way += ", " + Now(); Do(down, down, down, ok); way += ", " + Now(); Do(down, ok); way += ", " + Now(); Do(ok); way += ", " + Now(); Do(down, ok, down, ok); way += ", " + Now(); Console.WriteLine("menu: " + way); var lines = new string[saves.Count];
    Parallel.For(0, saves.Count, k =>
    {
        var s = saves[k]; string at = $"{s.Tick / 3600,2}:{s.Tick / 60 % 60:00}"; if (Environment.GetEnvironmentVariable("ONLY") is { } only && only != at.Trim()) { lines[k] = ""; return; } bool tell = Environment.GetEnvironmentVariable("ONLY") != null; var g = new ProjectGame(); g.Reset(); string text = "";
        try
        {
            start.Invoke(g, [System.Text.Json.Nodes.JsonNode.Parse(s.Json)]); string far = Far(g), has = Has(g); if (far != s.Far) text += $"\n      was {s.Far}\n      now {far}";
            var (was, now) = (s.Has.Split(" | "), has.Split(" | ")); for (int i = 0; i < was.Length; i++) if (was[i] != now[i]) text += $"\n      {was[i]} -> {now[i]}";
            // The next step that the first one reached, and three minutes more than it needed.
            var next = steps.FirstOrDefault(x => x.Tick > s.Tick && x.Far != s.Far); if (next.Far != null) { int most = next.Tick - s.Tick + 60 * 300, took = 0, fell = g.Falls; var again = new HashSet<string>(); var seen = new HashSet<string> { far }; Newcomer.Go(g, most, who, can, end, q => { took++; if (q.VoiceTicks > 0 && told.TryGetValue(q.Voice, out int first) && first < s.Tick - 300 && !tolds.Contains(q.Voice)) { if (again.Add(q.Voice)) text += $"\n      AGAIN after {(s.Tick - first) / 60} s: {q.Voice}"; } if (tell && took % 3000 == 60) Console.WriteLine($"{took / 60} {q.Hunter.Feet:0.0} yaw {q.Hunter.Yaw:0.00} {q.Hunter.Act} hour {q.Hour:0.0} | {q.Line} | {q.Voice} | facts {string.Join(",", g.Facts.Where(f => g.Running != null && f.Key.StartsWith(g.Running.Id + ".")).Select(f => f.Key + "=" + f.Value))} read {g.Reading} ape {g.Ape.Here} {g.Ape.Mood} {g.Ape.Feet:0} pictures {g.Pictures} | near {q.Near?.Look} offer {q.Offer?.Text} | dog {q.Dog.Mood} {q.Dog.Feet:0} | {q.Hunter.Lamp.Where} fresh {q.Fresh} {q.FreshTicks} reading {q.Reading} run {q.Running?.Id} arrived {q.Arrived?.Id} | {string.Join(",", q.Facts.Select(f => f.Key + "=" + f.Value))}"); return seen.Add(Far(q)) && seen.Count > 1; }); text += seen.Count > 1 ? $"\n      goes on after {took / 60} s, before {(next.Tick - s.Tick) / 60} s" : $"\n      STUCK for {most / 60} s, the next step was {next.Far}, at {g.Hunter.Feet:0.0}, {g.Falls - fell} falls, foe {g.Rival?.GetType().Name} {g.Rival?.Health:0}, {g.Line}"; }
        }
        catch (Exception x) { text += "\n      BROKEN " + (x.InnerException ?? x).ToString().Split('\n')[0]; }
        lines[k] = $"{at} {s.Chapter}{text}";
    });
    foreach (string l in lines) Console.WriteLine(l); return 0;
}
if (args is ["old", ..])
{
    // rounds.cs -- old FOLDER: saves that an older version of the game wrote, one file each. Every one has to open, and somebody plays on from it for ten minutes and has to get somewhere.
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!; var files = Directory.GetFiles(args[1], "*.json").Order().ToArray(); var said = new string[files.Length]; int bad = 0;
    Parallel.For(0, files.Length, i =>
    {
        var g = new ProjectGame(); g.Reset(); string text = "";
        try
        {
            start.Invoke(g, [System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(files[i]))]); string Far() => g.Chapter + " " + string.Join(" ", g.Facts.Select(f => f.Key + ":" + f.Value).Order()); string from = Far(); var steps = new HashSet<string> { from }; int took = 0, first = 0; float way = 0; var at = g.Hunter.Feet;
            Newcomer.Go(g, 36000, 3, .55f, Verdict.Settled, q => { took++; way += Exact.Far(at, q.Hunter.Feet); at = q.Hunter.Feet; if (steps.Add(Far()) && first == 0) first = took; return false; });
            text = $"{(steps.Count > 1 ? "goes on after " + first / 60 + " s" : "STUCK")}, {steps.Count - 1} steps and {way:F0} m in {took / 60} s, hunts {string.Join(" ", g.Facts.Where(f => f.Key.StartsWith("hunt.")).Select(f => f.Key[5..] + ":" + f.Value))}, falls {g.Falls}"; if (steps.Count < 2) { bad++; text += $" at {g.Hunter.Feet:0} | {from}"; }
        }
        catch (Exception x) { Interlocked.Increment(ref bad); text = "BROKEN " + (x.InnerException ?? x).ToString().Split('\n')[0]; }
        said[i] = $"{Path.GetFileNameWithoutExtension(files[i])} {text}";
    });
    foreach (string line in said) Console.WriteLine(line); return bad > 0 ? 1 : 0;
}
if (args is ["twice", ..])
{
    // rounds.cs -- twice [seed] [skill] [verdict]: the first hour, and then a new game in the same window. Nothing may be left of the first one.
    int who = args.Length > 1 ? int.Parse(args[1]) : 3; float can = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : .55f; var end = (Verdict)(args.Length > 3 ? int.Parse(args[3]) : 3);
    var start = typeof(MantisProject.MenuGame).GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!; var both = new List<string>[2];
    List<string> Play(ProjectGame g) { start.Invoke(g, [null]); var steps = new List<string>(); string last = ""; Newcomer.Go(g, 60 * 60 * 40, who, can, end, q => { string now = q.Chapter + " " + string.Join(" ", q.Facts.Select(f => f.Key + "=" + f.Value).Order()); if (now != last) { last = now; steps.Add($"{q.PlayTicks,6} {now}"); } return false; }); return steps; }
    string Shape(ProjectGame g) => g.State.ToJsonString() + $" {g.Ape.Feet} {g.Ape.Mood} {g.Hunter.Feet} {g.Hunter.Act} {g.Line} {g.Voice} {g.LineTicks} {g.VoiceTicks} {g.Dog.Feet} {g.Dog.Mood} {g.Hunter.Yaw} {g.Hunter.Pitch}";
    // The other one has waited at the title for just as long, for the wind and the frogs go by the clock.
    var used = new ProjectGame(); used.Reset(); Play(used); long began = used.Tick; if (args.Length > 4) { var other = new ProjectGame(); other.Reset(); while (other.Tick < began) other.StepCommand(default); foreach (var g in new[] { used, other }) start.Invoke(g, [null]); var one = new List<string>(); Newcomer.Go(used, 60 * int.Parse(args[4]), who, can, end, q => { one.Add(Shape(q)); return false; }); int t = 0; Newcomer.Go(other, 60 * int.Parse(args[4]), who, can, end, q => { if (t < one.Count && one[t] != Shape(q)) { Console.WriteLine($"tick {t}\n{one[t]}\n{Shape(q)}"); return true; } t++; return false; }); return 0; } both[0] = Play(used); var fresh = new ProjectGame(); fresh.Reset(); while (fresh.Tick < began) fresh.StepCommand(default); both[1] = Play(fresh);
    int same = 0; while (same < both[0].Count && same < both[1].Count && both[0][same] == both[1][same]) same++;
    Console.WriteLine(same == both[0].Count && same == both[1].Count ? $"the same, {same} steps" : $"DIFFERENT after {same} of {both[0].Count} and {both[1].Count} steps"); foreach (var steps in both) if (same < steps.Count) Console.WriteLine(steps[same]); return 0;
}
if (args is ["sleeve", ..])
{
    // rounds.cs -- sleeve: two thousand cuts, turns and jumps of an arm. No thread may tear, and the arm has to stay in its sleeve.
    var sleeve = new MantisProject.Blade.Sleeve(); var dice = new Mantis.Core.SeededRandom(3, 7); System.Numerics.Vector3 a = new(.2f, -.24f, .1f), to = new(.1f, -.2f, -.5f), at = to; float sec = 1, most = 0; int lost = 0, torn = 0, frames = 0; var watch = new System.Diagnostics.Stopwatch();
    for (int k = 0; k < 2000; k++)
    {
        to = new(-.35f + .75f * dice.Value(), -.45f + .75f * dice.Value(), -.15f - .5f * dice.Value()); var d = to - a; if (d.Length() > .52f) to = a + d * (.52f / d.Length()); else if (d.Length() < .2f) to = a + d * (.2f / d.Length()); int quick = 4 + (int)(dice.Value() * 26);
        for (int i = 0; i < quick + 10; i++)
        {
            at += (to - at) * MathF.Min(1, 3f / quick); sec += 1 / 60f; var way = at - a; float far = way.Length(); way /= far; float x = (.28f * .28f - .26f * .26f + far * far) / (2 * far), h = MathF.Sqrt(MathF.Max(0, .28f * .28f - x * x)); var pole = new System.Numerics.Vector3(.55f, -1, .25f); pole = System.Numerics.Vector3.Normalize(pole - way * System.Numerics.Vector3.Dot(pole, way));
            var elbow = a + way * x + pole * h; var bones = MantisProject.Blade.Sleeve.Arm(a, elbow, at); watch.Start(); sleeve.Follow(bones, -System.Numerics.Vector3.UnitY, sec); watch.Stop(); var (stretch, gone) = sleeve.Health(); most = MathF.Max(most, stretch); if (stretch > 1.5f) torn++; if (gone > 2) lost++; frames++;
        }
    }
    Console.WriteLine($"{frames} pictures, longest thread {most:F2}, more than half too long in {torn}, arm out of the sleeve in {lost}, {watch.Elapsed.TotalMilliseconds / frames:F2} ms each"); return lost + torn > frames / 100 ? 1 : 0;
}
if (args is ["read", ..])
{
    // rounds.cs -- read [runs]: every text of the first hour, and how long it really stands there.
    // Somebody who reads slowly needs half a second to notice a text and one second for eleven letters. In a fight that is hopeless, so those are listed on their own.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 4; var texts = new System.Collections.Concurrent.ConcurrentBag<(string Text, float Stood, bool Fight, string By, long At, string Where)>();
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        var shelf = new MantisProject.Tale.Shelf(); var on = new Dictionary<MantisProject.Tale.Shelf.Row, (long Seen, bool Fight, string Where)>();
        Newcomer.Record(60 * 60 * 40, 3 + k, .35f + .2f * (k % 3), (Verdict)(1 + k % 3), (g, _) =>
        {
            shelf.Follow(g); string by = shelf.Rows.Count > 0 ? shelf.Rows[0].Text : g.Reading ? "the scroll" : "";
            foreach (var gone in on.Keys.Where(r => !shelf.Rows.Contains(r)).ToArray()) { on.Remove(gone, out var was); texts.Add((gone.Text, was.Seen / 60f, was.Fight, by, gone.At, was.Where)); }
            foreach (var row in shelf.Rows)
            {
                if (!on.TryGetValue(row, out var one)) one = (0, g.Chapter is not Chapter.Free && g.Ape.Mood is Mood.Attack or Mood.Stalk or Mood.Approach or Mood.Hold || g.Rival is { Health: > 0 } && g.Running != null && g.Hunter.SinceHurt < 600, g.Running?.Id ?? g.Chapter.ToString());
                on[row] = one with { Seen = one.Seen + (g.Reading ? 0 : 1) };
            }
        });
    });
    float Need(string t) => MantisProject.Tale.Shelf.Need(t) / 60f;
    foreach (bool f in new[] { false, true })
    {
        Console.WriteLine(f ? "In a fight:" : "In peace:");
        foreach (var g in texts.GroupBy(t => t.Text).Where(g => g.Count(t => t.Fight) * 2 > g.Count() == f).Select(g => (g.Key, Best: g.Max(t => t.Stood), Least: g.MinBy(t => t.Stood), Times: g.Count(), Short: g.Count(t => t.Stood < Need(t.Text) * .9f))).Where(g => g.Short * 3 > g.Times).OrderBy(g => g.Least.At))
            Console.WriteLine($"  {g.Least.At / 3600}:{g.Least.At / 60 % 60:00} {g.Least.Where,-8} stood {g.Least.Stood:F1} to {g.Best:F1} s, needs {Need(g.Key):F1} | {g.Short} of {g.Times} | {g.Key}{(g.Least.By == "" ? "" : $"   <- covered by: {g.Least.By}")}");
    }
    Console.WriteLine($"{texts.Select(t => t.Text).Distinct().Count()} texts"); return 0;
}
if (args is ["menu"])
{
    // rounds.cs -- menu: the menu with nothing but a mouse, as somebody plays it in a browser.
    var g = new ProjectGame(); g.Reset(); int mistakes = 0;
    void Move(double x, double y) { for (int i = 0; i < 6; i++) g.StepCommand(new(LookX: x * .002 / 6, LookY: -y * .002 / 6)); }
    void Click(PlayerButtons b = PlayerButtons.Fire) { g.StepCommand(new(Held: b, Pressed: b)); g.StepCommand(new(Released: b)); }
    void Is(string what, string stage, int focus) { var s = g.State["game"]!; string at = $"{s["stage"]} {s["focus"]}"; bool good = at == $"{stage} {focus}"; if (!good) mistakes++; Console.WriteLine($"{(good ? "yes" : "NO ")} {what}: {at}"); }
    Is("title", "title", 0); Move(0, 60); Is("60 down is Settings", "title", 1); Move(700, 0); Click(); Is("a click beside the lines does nothing", "title", 1); Move(-700, 0); Click(); Is("a click opens it, and the brush lies on the fourth line there", "title", 3);
    Move(0, -190); for (int i = 0; i < 4; i++) Click(); Is("clicks on Sound stay there", "title", 0); Click(PlayerButtons.Aim); Is("the right button goes back", "title", 0);
    g.StepCommand(new(MoveY: -1)); g.StepCommand(default); Is("a key still moves", "title", 1); g.StepCommand(new(MoveY: 1)); g.StepCommand(default); Click(); Is("and a click still chooses the line of the keys", "play", 0);
    for (int i = 0; i < 60; i++) g.StepCommand(default); g.StepCommand(new(Pressed: PlayerButtons.Pause)); Is("pause", "pause", 0); g.StepCommand(default); Move(0, 6); Click(); Is("a click goes on", "play", 0);
    Console.WriteLine(mistakes + " mistakes"); return mistakes == 0 ? 0 : 1;
}
if (args is ["reach", ..])
{
    // rounds.cs -- reach X Z X Y Z: whether feet that start at the first place get to the second one, and where they stop.
    float[] f = [.. args[1..].Select(a => float.Parse(a, System.Globalization.CultureInfo.InvariantCulture))]; var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{f[0]},{f[1]},0@12") }; g.Reset(); g.Hunter.Feet = g.Hunter.FeetBefore = g.Hunter.Feet with { Y = MantisProject.Ground.Floor(g.Hunter.Feet with { Y = MantisProject.Ground.Height(f[0], f[1]) + .6f }) }; for (int i = 0; i < 60; i++) g.StepCommand(default);
    var goal = new System.Numerics.Vector3(f[2], f[3], f[4]); var way = Wanderer.Out(g, goal); Console.WriteLine($"from {g.Hunter.Feet:0.0} to {goal:0.0}: {way.Count} steps, ends at {(way.Count > 0 ? way[^1] : g.Hunter.Feet):0.0}"); foreach (var p in way) Console.Write($"{p:0.0} "); Console.WriteLine(); return 0;
}
if (args is ["quiet-fell"])
{
    // rounds.cs -- quiet-fell: in the dark ending those whom one never met are gone from their places, and they have no page in the scroll. Whom one has met keeps the own end and the own page.
    var g = new ProjectGame { Staged = "at:-372,-262,0:hunt.wake=none+hunt.home=none+hunt.tengu=settled+hunt.lord=signs@12" }; g.Reset(); int wrong = 0; void Is(string what, bool good) { if (!good) wrong++; Console.WriteLine((good ? "yes " : "NO  ") + what); }
    MantisProject.Tale.Quiet.Falls(g); var pages = MantisProject.Tale.Leaves.Ended(g).Select(e => e.Hunt).ToArray();
    Is("the tengu keeps his own end", g.Fact("hunt.tengu") == "settled" && pages.Contains("tengu")); Is("the castle is thawed", MantisProject.Pass.Castle.Thawed(g)); Is("no page for whom one never met: " + string.Join(", ", pages), !pages.Intersect(["lord", "satori", "roots", "temple", "water"]).Any());
    Console.WriteLine(wrong + " mistakes"); return wrong == 0 ? 0 : 1;
}
if (args is ["overboard", ..])
{
    // rounds.cs -- overboard [X Z]: whoever leaps in any direction, with and without the leap of the tengu, stands on dry ground again and can walk. Without a place: from the pier of Amagaura and from both landings of the ferry.
    (float X, float Z)[] places = args.Length > 2 ? [(float.Parse(args[1]), float.Parse(args[2]))] : [(-260.8f, 610.6f), .. new[] { true, false }.Select(east => (MantisProject.Coast.Ferry.Landing(east).X, MantisProject.Coast.Ferry.Landing(east).Z))]; int stuck = 0, wet = 0;
    foreach (var (x, z) in places) foreach (string skill in new[] { "", "+hands.leap=1+hunt.tengu=settled" }) for (int k = 0; k < 8; k++)
    {
        var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{x},{z},{k * 45}:hunt.wake=none+hunt.home=none{skill}@12") }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); g.Hunter.Feet = g.Hunter.FeetBefore = g.Hunter.Feet with { Y = MantisProject.Ground.Floor(g.Hunter.Feet with { Y = MantisProject.Ground.Height(x, z) + 6 }) }; for (int i = 0; i < 60; i++) g.StepCommand(default); var from = g.Hunter.Feet; float dark = 0, low = from.Y;
        for (int i = 0; i < 420; i++) { g.StepCommand(new(MoveY: i < 100 ? 1 : 0, Held: i < 100 ? PlayerButtons.Sprint : 0, Pressed: i is 25 or 45 or 65 ? PlayerButtons.Jump : 0)); dark = MathF.Max(dark, g.Hunter.Lid); low = MathF.Min(low, g.Hunter.Feet.Y); }
        var at = g.Hunter.Feet; float best = 0; for (int side = 0; side < 4; side++) { var was = g.Hunter.Feet; for (int i = 0; i < 40; i++) g.StepCommand(new(MoveX: side == 0 ? 1 : side == 1 ? -1 : 0, MoveY: side == 2 ? 1 : side == 3 ? -1 : 0)); best = MathF.Max(best, Exact.Far(was, g.Hunter.Feet)); }
        if (dark > .9f) wet++; if (best < .3f) stuck++; Console.WriteLine($"{(skill == "" ? "plain" : "leap ")} {k * 45,3}: from {from:0.0} to {at:0.0}, lowest {low:0.0}, dark {dark:0.0}, walks {best:0.0} m, health {g.Hunter.Health:0}{(best < .3f ? "  STUCK" : "")}");
    }
    Console.WriteLine($"{wet} went into the water, {stuck} cannot walk afterwards"); return stuck == 0 ? 0 : 1;
}
if (args is ["whole", ..])
{
    // rounds.cs -- whole [hurried|curious|shy|foolish] [seed] [minutes]: the whole game in one go, by somebody who knows only what people, boards and posts have told, and what one sees from the road.
    // Every ten minutes: what they want, and how they learned of it. A game is saved every five minutes and opened again, and everything that is different then is a line.
    bool fool = args.Length > 1 && args[1] == "foolish"; var kind = fool ? Wanderer.Kind.Curious : Enum.Parse<Wanderer.Kind>(args.Length > 1 ? args[1] : "curious", true); int who = args.Length > 2 ? int.Parse(args[2]) : 3, most = 3600 * (args.Length > 3 ? int.Parse(args[3]) : 240);
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var keep = typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!;
    var words = Environment.GetEnvironmentVariable("WORDS") == null ? null : new HashSet<string>(); var shelf = new MantisProject.Tale.Shelf(); IEnumerable<string> Follow(ProjectGame g) { shelf.Follow(g); return shelf.Rows.Select(r => r.Text); }
    var g = new ProjectGame { Staged = Environment.GetEnvironmentVariable("FROM"), Leans = fool ? Verdict.None : Wanderer.Mild(kind) }; g.Reset(); if (g.Staged != null) g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); var player = new Wanderer(g, who, kind, fool); var dice = new Mantis.Core.SeededRandom(who, 4711); long opens = 60 * 60 * 4; int opened = 0; var facts = new Dictionary<string, string>(); string wish = "?", contract = "", place = ""; var worst = new Dictionary<string, int>(); var begun = new HashSet<string>(); int troubles = 0, falls = 0, empty = 0, longest = 0, none = 0; long freeAt = 0; var clock_ = Stopwatch.StartNew(); var visited = new List<string>(); var again = new ProjectGame(); again.Reset(); string At(long t) => $"{t / 216000}:{t / 3600 % 60:00}:{t / 60 % 60:00}"; void Say(string what) => Console.WriteLine($"{At(g.Tick)} {g.Hour,4:F1}h {what}");
    // AFTER=30 goes on for half an hour behind the last night.
    var eyes = new Onlooker(g); int found = 0, over = 0, beyond = 3600 * int.Parse(Environment.GetEnvironmentVariable("AFTER") ?? "0");
    var tools = Environment.GetEnvironmentVariable("TOOLS") == null ? null : new SortedDictionary<string, int>(); MantisProject.Blade.Landed? lastCut = null, lastOther = null; int papers = 0, lured = 0, lures = 0;
    while (g.Tick < most)
    {
        g.StepCommand(eyes.Tries(player.Think()));
        // TOOLS=1 says at the end how often each tool of the hunter met somebody: the blade, arrows, burning oil, teeth, papers with a name.
        if (tools != null && g.Stage == Stage.Play) { void Meets(string with) => tools[with] = tools.GetValueOrDefault(with) + 1; if (g.Hunter.Blows is [.., var cut] && cut.Who != null && !Equals(cut, lastCut)) { lastCut = cut; Meets("blade"); } if (g.Hunter.Others is [.., var other] && !Equals(other, lastOther)) { lastOther = other; if (other.By != MantisProject.Blade.Tool.Dog || other.Heavy) Meets(other.By.ToString().ToLowerInvariant()); } if (g.Charms < papers) Meets("charm"); papers = g.Charms; if (g.Dog.Turned > lures) lured++; lures = g.Dog.Turned; }
        // WORDS=1: everything that a player reads or hears, when it comes for the first time: "V" somebody speaks, "T" one reads, "H" what the hands could do, "?" an answer.
        if (words != null)
        {
            void Word(string sort, string? text) { if (text is { Length: > 0 } && words.Add(sort + text)) Say($"{sort} [{g.Hour:0.0}h {g.Here?.Id ?? "road"}{(g.Running == null ? "" : ", " + g.Running.Id + " " + g.Fact("hunt." + g.Running.Id))}] {text.Replace("\n", " / ")}"); }
            if (g.VoiceTicks > 0) Word("V", g.Voice); Word("T", g.Line); foreach (var row in Follow(g)) if (row != g.Line && row != g.Voice) Word("T", row); Word("H", g.Offer?.Text); if (g.Tick % 10 == 0 && g.Choosing) foreach (var c in MantisProject.Sites.All.Choices(g) ?? []) Word("?", c.Do); foreach (var (k, v) in g.Tick % 30 == 0 ? g.Facts.Where(f => f.Key.StartsWith("told.") && f.Value.Contains(' ')).ToArray() : []) Word("M", v);
        }
        eyes.Look(); for (; found < eyes.Found.Count; found++) Say("TROUBLE " + eyes.Found[found]);
        if (g.Stage != Stage.Play || g.Chapter != Chapter.Free) continue; if (player.Free && freeAt == 0) { freeAt = g.Tick; Say($"THE FIRST HOUR IS OVER. Knows: {string.Join(", ", player.Knows.Keys)}. Wants: {string.Join(", ", player.Wants)}"); }
        string run = g.Running == null ? "" : g.Running.Id + " " + g.Fact("hunt." + g.Running.Id); if (run != contract) { if (contract != "" && (run == "" || run.Split(' ')[0] != contract.Split(' ')[0])) Say($"  contract {contract.Split(' ')[0]} ends: {g.Fact("hunt." + contract.Split(' ')[0])}"); if (run != "") { Say("  contract " + run); begun.Add(run.Split(' ')[0]); } contract = run; }
        if (g.Here?.Id is { } here && here != place) { place = here; if (!visited.Contains(here)) { visited.Add(here); Say("  comes to " + here); } }
        if (player.Free && player.Wish != wish) { wish = player.Wish; Say(wish == "" ? "WANTS NOTHING" : $"wants {wish} ({(player.Knows.TryGetValue(wish, out var how) ? how : "contract")})"); } for (; troubles < player.Trouble.Count; troubles++) Say("TROUBLE " + player.Trouble[troubles]);
        if (g.Falls > falls) { falls = g.Falls; Say($"  falls, {(g.Rival?.GetType().Name ?? "nobody")} in {contract}"); if (g.Running is { } hard) worst[hard.Id] = Math.Max(worst.GetValueOrDefault(hard.Id), g.Lost); } if (player.Free) { if (player.Wish == "") { empty++; none++; longest = Math.Max(longest, none); } else none = 0; }
        if (g.Tick % 20 == 0) foreach (var (k, v) in g.Facts) if ((k.EndsWith(".end") || k is "letter" or "told.board" or "castle" or "silk" or "temple") && facts.GetValueOrDefault(k) != v) { facts[k] = v; Say($"  {k} = {v}"); }
        if (player.Free && g.Tick % 36000 == 0) Say($"MINUTE {g.Tick / 3600}: {MantisProject.Tale.Town.Mon(g)} mon, knows {player.Knows.Count}, has been at {visited.Count}, wants {player.Wants.Count()}: {string.Join(", ", player.Wants)}");
        // Somebody stops for tonight and goes on tomorrow, at any moment. What is lost then is lost for the player too.
        if (g.Tick >= opens && g.Hunter.Act != Act.Down)
        {
            opens = g.Tick + 60 * (int)(60 * (5 + 10 * dice.Value())); opened++; string was = $"{g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))}{(g.Hunter.Seated ? ", seated" : "")}{(g.Rival is { } r ? ", before " + r.GetType().Name : "")}{(g.Choosing ? ", asked" : "")}"; var stood = g.Hunter.Feet; start.Invoke(g, [System.Text.Json.Nodes.JsonNode.Parse(((System.Text.Json.Nodes.JsonObject)keep.Invoke(g, null)!).ToJsonString())]);
            falls = g.Falls; player.Woke(); Say($"  opens the game again: {was.Trim()} -> {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))}{(Exact.Far(stood, g.Hunter.Feet) is > 3 and var f ? $", {f:0} m away" : "")}");
        }
        // Every other time in a world that nobody has played in yet, as after a new start of the program.
        if (g.Tick % 36000 == 0) { again = new ProjectGame(); again.Reset(); }
        if (g.Tick % 18000 == 0 && g.Hunter.Act != Act.Down) try
        {
            var saved = ((System.Text.Json.Nodes.JsonObject)keep.Invoke(g, null)!).ToJsonString(); start.Invoke(again, [System.Text.Json.Nodes.JsonNode.Parse(saved)]); for (int i = 0; i < 300; i++) again.StepCommand(default);
            var other = g.Facts.Where(f => again.Fact(f.Key) != f.Value).Select(f => $"{f.Key} {f.Value}->{again.Fact(f.Key)}").Take(6).ToArray(); if (other.Length > 0) Say("SAVED GAME differs: " + string.Join(", ", other)); if (again.Running?.Id != g.Running?.Id) Say($"SAVED GAME has the contract {again.Running?.Id ?? "none"}, not {g.Running?.Id ?? "none"}"); if (Exact.Far(again.Hunter.Feet, g.Hunter.Feet) > 45) Say($"SAVED GAME stands {Exact.Far(again.Hunter.Feet, g.Hunter.Feet):0} m away");
        }
        catch (Exception x) { Say("SAVED GAME BROKEN " + (x.InnerException ?? x).ToString().Split((char)10).Take(6).Aggregate((a, b) => a + " |" + b)); }
        if (g.Fact("parade.end") != "" && g.Running == null) { if (over == 0) { over = g.Tick; Say("THE LAST NIGHT IS OVER"); } if (g.Tick - over >= beyond) break; }
    }
    if (tools != null) Console.WriteLine($"tools: {string.Join(", ", tools.Select(t => $"{t.Key} {t.Value}"))}, turned by the dog {lured}"); Console.WriteLine("falls in one contract: " + string.Join(", ", worst.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
    foreach (string part in (string[])["castle.", "gate.", "orchard.", "sarugami.", "hermit.", "eve.", "said.castle", "lantern.", "wind.", "own.", "letter", "roots.", "child.", "snare", "kihachi", "astray.", "dog.", "fan.", "charcoal."]) Console.WriteLine($"facts {part} " + string.Join(", ", g.Facts.Where(f => f.Key.StartsWith(part)).Select(f => f.Key[part.Length..] + "=" + f.Value)));
    if (fool) Console.WriteLine("follies: " + string.Join(", ", player.Follies.Select(f => $"{f.Key} {f.Value}"))); Say($"opened again {opened} times"); Say($"the end after {clock_.Elapsed.TotalSeconds:F0} s. {kind} {who}: first hour {At(freeAt)}, wanted nothing for {At(empty)}, at most {longest / 60} s on end, falls {g.Falls}"); Console.WriteLine("never heard of: " + string.Join(", ", Isle.Places.Where(p => !player.Knows.ContainsKey(p.Id)).Select(p => p.Id))); Console.WriteLine("known and never seen: " + string.Join(", ", player.Knows.Keys.Where(k => !visited.Contains(k))));
    Console.WriteLine("tally: " + string.Join(", ", MantisProject.Hunt.All.Select(q => $"{q.Id} {(visited.Contains(q.Where.Id) ? 1 : 0)} {(begun.Contains(q.Id) ? 1 : 0)} {(g.Fact("hunt." + q.Id) is { Length: > 0 } v ? v : "-")}")));
    Console.WriteLine("hunts: " + string.Join(", ", MantisProject.Hunt.All.Select(q => $"{q.Id} {(g.Fact("hunt." + q.Id) is { Length: > 0 } v ? v : "never")}"))); return 0;
}
if (args is ["stale", ..])
{
    // rounds.cs -- stale: a saved game is opened in a program that has just played another one, at every pair of six hours. It has to go on just as in a program that was started for it: no night more, no day more.
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var keep = typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!; int bad = 0; float[] hours = [2, 6.5f, 10, 14, 19, 23];
    ProjectGame Played(float hour, string more, int ticks) { var g = new ProjectGame { Staged = FormattableString.Invariant($"at:-300,-250,0:hunt.wake=none+hunt.home=none+hunt.ape=settled{more}@{hour}") }; g.Reset(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); for (int i = 0; i < ticks; i++) g.StepCommand(default); return g; }
    foreach (string more in (string[])["", "+hunt.roads=none+roads.first=tokuji+dog.with=genpachi+dog.gone=2", "+hunt.parade=none+parade.end=town+after.sat=1"]) foreach (float to in hours)
    {
        string saved = ((System.Text.Json.Nodes.JsonObject)keep.Invoke(Played(to, more, 200), null)!).ToJsonString(); Dictionary<string, string> Opened(ProjectGame g) { g.Staged = null; start.Invoke(g, [System.Text.Json.Nodes.JsonNode.Parse(saved)]); for (int i = 0; i < 300; i++) g.StepCommand(default); return new(g.Facts); }
        var fresh = new ProjectGame(); fresh.Reset(); var right = Opened(fresh);
        foreach (float from in hours)
        {
            var now = Opened(Played(from, more, 400)); var other = right.Keys.Union(now.Keys).Where(k => right.GetValueOrDefault(k, "") != now.GetValueOrDefault(k, "")).Select(k => $"{k} {right.GetValueOrDefault(k)}->{now.GetValueOrDefault(k)}").ToArray(); if (other.Length > 0) { bad++; Console.WriteLine($"{from} h, then {to} h{(more == "" ? "" : " " + more[1..])}: {string.Join(", ", other)}"); }
        }
    }
    Console.WriteLine($"{bad} mistakes"); return bad;
}
if (args is ["lost", ..])
{
    // rounds.cs -- lost [seconds]: at every step of the first hour somebody does not know what to do. It walks up and down within a few metres, looks round and presses nothing. What does the game do to help, and when?
    int waits = 60 * (args.Length > 1 ? int.Parse(args[1]) : 90); var steps = new List<(int At, string What)>(); string last = "";
    Newcomer.Record(60 * 60 * 40, 3, .55f, (Verdict)3, (g, n) => { string now = $"{g.Chapter} {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))} | {g.Near?.Text ?? g.Offer?.Text}"; if (now != last && (now.Split('|')[0] != last.Split('|')[0] || now.Split('|')[1].Trim() != "")) steps.Add(((int)g.Tick, now)); last = now; });
    Console.WriteLine($"{steps.Count} steps"); var told = new string[steps.Count];
    Parallel.For(0, steps.Count, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        // The same person up to here, and lost a second later.
        ProjectGame? w = null; long from = 0; var said = new List<string>(); int first = -1, falls = 0; var moods = new List<string>(); var heard = new List<string>(); string where = "", end = ""; int told2 = 0; string line = "", voice = "", hand = "", stage = "";
        Newcomer.Lost(steps[k].At + 60, waits, 3, .55f, (Verdict)3, (g, t) =>
        {
            if (w == null) { told2 = g.Told.Count; (w, from, line, voice, falls) = (g, g.Tick, g.LineTicks > 0 ? g.Line : "", g.VoiceTicks > 0 ? g.Voice : "", g.Falls); stage = $"{g.Chapter} {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))}"; hand = g.Offer?.Text ?? g.Near?.Text ?? ""; }
            if (t == waits * 60 - 1 || t == waits - 1) end = $"ends {g.Hunter.Feet.X:0},{g.Hunter.Feet.Z:0}"; moods.Add($"{g.Dog.Mood}@{(int)(System.Numerics.Vector3.Distance(g.Dog.Feet, g.Hunter.Feet) / 5) * 5}m"); for (; told2 < g.Told.Count; told2++) if (g.Told[told2] is var c && c.Contains(" at ") && c[0] != ' ' && !c.StartsWith("foot")) { double m = double.Parse(c.Split(" at ")[1].Split(" m")[0]); if (m > 2) heard.Add(c.Split(' ')[0] + "@" + (int)(m / 5) * 5); } if (where == "") where = $"at {g.Hunter.Feet.X:0},{g.Hunter.Feet.Z:0} hour {g.Hour:0.0}";
            void Say(string what) { if (first < 0) first = (int)(g.Tick - from) / 60; if (said.Count < 6) said.Add($"{(g.Tick - from) / 60}s {what}"); }
            string l = g.LineTicks > 0 ? g.Line : "", v = g.VoiceTicks > 0 ? g.Voice : "", h = g.Offer?.Text ?? g.Near?.Text ?? "", s = $"{g.Chapter} {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))}";
            if (l != line) { line = l; if (l != "") Say(l); } if (v != voice) { voice = v; if (v != "") Say(v); } if (h != hand) { hand = h; if (h != "") Say("hand: " + h); } if (s != stage) { stage = s; Say("goes on: " + s); } if (g.Falls > falls) { falls = g.Falls; Say("falls"); }
        }, args is [_, _, "dog"]);
        string dogs = string.Join(",", moods.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(3).Select(x => x.Key + " " + x.Count() / 60 + "s")), cues = string.Join(" ", heard.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(9).Select(x => x.Key + "x" + x.Count()));
        told[k] = $"{steps[k].At / 3600,2}:{steps[k].At / 60 % 60:00} {steps[k].What}\n        {(first < 0 ? "NOTHING" : $"first after {first} s")}  {string.Join(" / ", said)}\n        {where} DOG {dogs} {end} HEARD {cues}";
    });
    foreach (string t in told) Console.WriteLine(t); return 0;
}
if (args is ["novice", ..])
{
    // rounds.cs -- novice [runs] [den]: the first two fights, and with den also the last one, by somebody who has never held a sword in a game. It can walk, look and press the button that cuts. What else there is it knows only
    // from a line that stood there long enough to be read, and it answers what it sees too early or too late, less so each time. It forgets what it has read, and hacks on, or stands there. All of these shares are guesses: compare two versions of the game with it, do not believe a single number. Hands from .2 (a parent) to .8 (somebody who plays much).
    bool lair = args.Contains("den"); var den = new System.Collections.Concurrent.ConcurrentBag<(float Hands, int Falls, float Light, float Dark, float Last, bool Fire, bool Done)>(); var by = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
    int runs = args.Length > 1 ? int.Parse(args[1]) : 40; var lines = new string[runs]; var sums = new System.Collections.Concurrent.ConcurrentBag<(float Hands, int Falls, int Unread, int Parries, float First, float Seconds, bool Learned, bool Done)>();
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float hands = .2f + .2f * (k % 4); var dice = new Mantis.Core.SeededRandom(k * 13 + 5, 7); var w = new ProjectGame { Staged = "litter" }; w.Reset(); var pilot = new Pilot(w, k + 1, .5f, Verdict.Killed); var read = new HashSet<string>(); var tried = new Dictionary<string, int>();
        string line = ""; int shown = 0, unread = 0, parries = 0, falls = 0, wait = 0, fought = 0, wasParry = 999; float first = -1, off = 0; var told = new List<string>(); Blow? blow = null; int press = 0, last = 0; float panic = 0; bool done = false; string hurt = ""; int dens = 0, lit = 0, above = 0, below = 0, idle = 0; bool kindled = false, flying = false;
        while (w.Tick < 60 * 60 * 14 && !done)
        {
            var h = w.Hunter; var ape = w.Ape; bool inside = w.Chapter == Chapter.Den, fight = (w.Chapter is Chapter.Clearing or Chapter.Ambush || lair && inside) && ape.Mood is not (Mood.Flee or Mood.Rest);
            if (inside && fight) { if (dens == 0) dens = falls; if (!ape.Dark) lit++; else if (ape.Lift > 1) above++; else below++; kindled |= ape.Dark && w.Fire; if (falls - dens > 7) break; }
            if (!fight) { w.StepCommand(pilot.Think()); if (lair ? w.Chapter > Chapter.Den : inside) done = true; continue; }
            fought++;
            // In the heat of it some lines are never noticed. Reading: half a second to notice a line in the middle of a fight, then six ticks a syllable of thought, which is quick.
            if (w.Line != line) { (line, shown) = (w.Line, 0); if (dice.Value() > (h.Act == Act.Down ? .9f : .35f + .5f * hands)) shown = -9999; } if (w.LineTicks > 0 && w.VoiceTicks <= 0 && h.Act != Act.Thrown) shown++;
            if (shown == 30 + line.Split(' ').Length * 9 - (int)(hands * 20)) foreach (var (key, word) in new[] { ("guard", "[guard]"), ("step", "[step]"), ("thrust", "[thrust]"), ("dog", "[dog]"), ("blow", "blow on"), ("glow", "still glows"), ("stone", "stone goes back") }) if (line.Contains(word) && read.Add(key)) told.Add($"reads {key} {fought / 60f:F0}s");
            PlayerCommand c = default; var to = ape.Heart - h.Eyes; float far = Exact.Far(ape.Feet, h.Feet);
            double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)), dx = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .10, -.07, .07), dy = Math.Clamp((pitch - h.Pitch) * .10, -.05, .05);
            if (h.Act is not Act.Down)
            {
                if (wait > 0) wait--;
                if (ape.Mood == Mood.Attack && ape.Blow is { } b)
                {
                    int at = ape.Wind(b) - ape.Ticks; if (b != blow || at > last) { blow = b; string need = b.Name == "grab" ? "thrust" : b.Parry ? "guard" : "step"; int n = tried.GetValueOrDefault(need); press = read.Contains(need) && dice.Value() < .45f + .4f * hands + .06f * n ? 1 : 0; panic = dice.Value(); if (press > 0) tried[need] = n + 1; off = (dice.Value() + dice.Value() - 1) * (26 - 20 * hands) * MathF.Pow(.86f, n) + (10 - 10 * hands) * MathF.Pow(.8f, n); } last = at;
                    // It wants to answer just before it lands. off is how much too early that comes.
                    int lands = at + (b.Name switch { "leap" => b.Strike, "backhand" => 3, _ => 5 });
                    if (press > 0 && b.Name != "grab" && b.Parry) c = lands <= 6 + off && lands > -8 ? new(Held: PlayerButtons.Aim) : default;
                    else if (press > 0 && lands <= 7 + off && lands > -6) { c = b.Name == "grab" ? new(MoveY: 1, Held: PlayerButtons.Fire, Pressed: press == 1 ? PlayerButtons.Fire : 0) : new(MoveX: 1, Held: PlayerButtons.Jump, Pressed: press == 1 ? PlayerButtons.Jump : 0); press = 2; }
                    else if (press == 0) c = panic < .30f && at < 20 ? new(MoveY: -1) : default;
                }
                else { blow = null; last = 0; }
                // A stone out of the tree: each one is a try, answered with the blade once that has been read, with a step aside by whoever was hit twice, and else not at all.
                if (inside && ape.Lift > 1 && ape.Stones.Where(x => !x.Returned).Select(x => (x.At, Speed: (x.At - x.Before).Length())).OrderBy(x => (x.At - h.Eyes).Length()).FirstOrDefault() is { Speed: > .01f } stone)
                {
                    if (!flying) { flying = true; int n = tried["stone"] = tried.GetValueOrDefault("stone") + 1; press = (read.Contains("stone") || n > 2) && dice.Value() < .45f + .4f * hands + .04f * Math.Min(n, 10) ? 1 : 0; off = (dice.Value() + dice.Value() - 1) * (26 - 20 * hands) * MathF.Pow(.93f, n); }
                    float lands = (stone.At - h.Eyes).Length() / stone.Speed; if (press > 0 && lands <= 6 + off) { c = read.Contains("stone") ? new(Held: PlayerButtons.Aim) : new(MoveX: 1, Held: PlayerButtons.Jump, Pressed: press == 1 ? PlayerButtons.Jump : 0); press = 2; }
                }
                else flying = false;
                // It is in the trees and it is dark. One looks about, walks up and down, and in the end goes to what glows. Only who has read that one can blow on it, does.
                if (inside && ape.Lift > 1 && c.Held == 0 && c.MoveX == 0)
                {
                    idle++; if (ape.Dark && !w.Fire && idle > (read.Contains("glow") ? 60 : 420 + 900 * dice.Value()))
                    {
                        idle = Math.Max(idle, 2000); var e = ProjectGame.Embers - h.Feet; double turn = Math.IEEERemainder(Math.Atan2(-e.X, -e.Z) - h.Yaw, Math.Tau); dx = -Math.Clamp(turn * .10, -.07, .07); dy = 0; float near = Exact.Far(ProjectGame.Embers, h.Feet);
                        c = near > 1.6f ? new(MoveY: Math.Abs(turn) < .5 ? 1 : 0) : read.Contains("blow") ? new(Held: PlayerButtons.Interact) : default;
                    }
                }
                else if (!inside || ape.Lift <= 1) { if (idle >= 2000) idle = 0; if (c.Held == 0 && c.MoveY == 0) { bool swing = far < 2.5f && wait == 0 && (ape.Mood != Mood.Attack || press == 0 && panic > .55f); if (swing) { wait = 24 + (int)(dice.Value() * (50 - 30 * hands)); c = new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire); } else c = new(MoveY: far > 2.2f && ape.Mood != Mood.Attack ? 1 : 0); } }
                if (h.Act == Act.Held && w.Tick % 20 == 0) c = new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire);
            }
            float health = h.Health; w.StepCommand(c with { LookX = dx, LookY = dy }); h = w.Hunter;
            if (h.SinceParry == 0 && wasParry != 0) { parries++; if (first < 0) { first = fought / 60f; told.Add($"turns one away {first:F0}s"); } } wasParry = h.SinceParry;
            if (h.Health < health - 1) { hurt = ape.Blow?.Name ?? (h.Act == Act.Held ? "grab" : ape.Mood.ToString()); told.Add($"{hurt} {health - h.Health:F0}"); }
            if (w.Falls > falls) { falls = w.Falls; if (inside) { idle = 0; by.AddOrUpdate(hurt + (ape.Dark ? " in the dark" : ""), 1, (_, m) => m + 1); } string need = hurt == "grab" ? "thrust" : hurt is "slam" or "leap" ? "step" : "guard"; bool why = read.Contains(need); if (!why) unread++; told.Add($"FALLS by {hurt}{(why ? "" : ", never told")} {fought / 60f:F0}s"); if (falls > 7) done = true; }
        }
        if (lair) den.Add((hands, falls - dens, lit / 60f, above / 60f, below / 60f, kindled, done)); bool through = done; sums.Add((hands, falls, unread, parries, first, fought / 60f, first >= 0, through)); lines[k] = $"{k,3} hands {hands:F1} falls {falls} parries {parries,2} {(through ? "" : "GIVES UP ")}| {string.Join(", ", told)}";
    });
    if (runs <= 16) foreach (string l in lines) Console.WriteLine(l);
    foreach (var g in den.GroupBy(x => x.Hands).OrderBy(g => g.Key)) Console.WriteLine($"den, hands {g.Key:F1}: falls {g.Average(x => x.Falls):F2}, by firelight {g.Average(x => x.Light):F0} s, it sits in the trees {g.Average(x => x.Dark):F0} s, dark and below {g.Average(x => x.Last):F0} s, lit the fire {g.Count(x => x.Fire)}, through {g.Count(x => x.Done)} of {g.Count()}");
    if (lair) Console.WriteLine("den, falls by: " + string.Join(", ", by.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
    foreach (var g in sums.GroupBy(x => x.Hands).OrderBy(g => g.Key)) Console.WriteLine($"hands {g.Key:F1}: {g.Count()} players, falls {g.Average(x => x.Falls):F2}, of these without ever having read the answer {g.Average(x => x.Unread):F2}, turned away {g.Average(x => x.Parries):F1}, first after {(g.Any(x => x.Learned) ? g.Where(x => x.Learned).Average(x => x.First) : -1):F0} s of fight, never {g.Count(x => !x.Learned)}, both fights {g.Average(x => x.Seconds):F0} s, gives up {g.Count(x => !x.Done)}");
    return 0;
}
if (args is ["novice-pond", ..])
{
    // rounds.cs -- novice-pond [runs]: the same person at the pond. From the ape it knows that one turns blows away and steps aside, and answers as well as in the second fight.
    // Of the kappa it knows nothing but what it has read: not that water makes it strong, not that the bow empties it, not where the ground is dry. Guesses again: compare, do not believe.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 40; var lines = new string[runs]; var sums = new System.Collections.Concurrent.ConcurrentBag<(float Hands, int Falls, float Seconds, int Spilled, float Breathless, bool Done, float First)>(); var by = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float hands = .2f + .2f * (k % 4); var dice = new Mantis.Core.SeededRandom(k * 17 + 3, 7); var w = new ProjectGame { Staged = "hunt:mill:fight@20.6" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
        string line = "", hurt = ""; int shown = 0, falls = 0, wait = 0, fought = 0, n = 6, spilled = 0, breathless = 0, press = 0, half = -1; float off = 0, panic = 0; bool dry = false, rests = false, done = false; var knows = new HashSet<string>(); var felt = new Dictionary<string, int>(); var last = MantisProject.Yokai.KappaMood.Gone; var told = new List<string>(); MantisProject.Yokai.Kappa? was = null;
        while (w.Tick < 60 * 60 * 12 && !done && falls < 8)
        {
            var h = w.Hunter; var kappa = w.Foes.OfType<MantisProject.Yokai.Kappa>().FirstOrDefault(); if (kappa == null) { w.StepCommand(default); continue; }
            if (kappa != was) { was = kappa; last = MantisProject.Yokai.KappaMood.Gone; } if (kappa.Mood is MantisProject.Yokai.KappaMood.Kneel or MantisProject.Yokai.KappaMood.Dead or MantisProject.Yokai.KappaMood.Gone) { done = true; break; }
            fought++; if (kappa.Second && half < 0) { half = fought; told.Add($"flood {fought / 60}s"); }
            if (w.Line != line) { (line, shown) = (w.Line, 0); if (dice.Value() > (h.Act == Act.Down ? .9f : .35f + .5f * hands)) shown = -9999; } if (w.LineTicks > 0 && w.VoiceTicks <= 0 && h.Act != Act.Thrown) shown++;
            if (shown == 30 + line.Split(' ').Length * 9 - (int)(hands * 20)) { told.Add($"reads '{line}' {fought / 60}s"); if (line.Contains("dry ground")) dry = true; foreach (var (key, word) in new[] { ("Push", "stamp"), ("Swipe", "spills"), ("Reach", "shrinks"), ("Leap", "comes down"), ("Drag", "Stab") }) if (line.Contains(word)) knows.Add(key); }
            PlayerCommand c = default; float far = Exact.Far(kappa.Feet, h.Feet); var look = kappa.Heart; int t = kappa.Ticks;
            if (h.Winded) breathless++;
            if (h.Act != Act.Down)
            {
                if (wait > 0) wait--;
                var (lands, guard) = kappa.Mood switch { MantisProject.Yokai.KappaMood.Swipe => (22, true), MantisProject.Yokai.KappaMood.Reach => (33, true), MantisProject.Yokai.KappaMood.Push => (31, false), MantisProject.Yokai.KappaMood.Leap => (42, false), _ => (0, false) };
                if (kappa.Mood != last) { last = kappa.Mood; press = lands > 0 && dice.Value() < .45f + .4f * hands + .04f * Math.Min(n, 10) ? 1 : 0; if (lands > 0) n++; off = (dice.Value() + dice.Value() - 1) * (26 - 20 * hands) * MathF.Pow(.93f, n); panic = dice.Value(); }
                bool sure = knows.Contains(kappa.Mood.ToString()) || felt.GetValueOrDefault(kappa.Mood.ToString()) >= 2; if (dry && h.Wet > .3f && h.Guard < 30) rests = true; if (h.Guard > 70) rests = false;
                if (press > 0 && lands > 0 && !sure && !guard) c = lands - t <= 6 + off && lands - t > -10 ? new(Held: PlayerButtons.Aim) : default;
                else if (press > 0 && guard) c = lands - t <= 6 + off && lands - t > -10 ? new(Held: PlayerButtons.Aim) : default;
                else if (press > 0 && lands > 0 && lands - t <= 7 + off && lands - t > -6) { c = new(MoveX: 1, Held: PlayerButtons.Jump, Pressed: press == 1 ? PlayerButtons.Jump : 0); press = 2; }
                else if (h.Act == Act.Held) c = w.Tick % (sure ? 20 : 45) == 0 ? new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire) : default;
                else if (rests && lands == 0 && h.Wet <= .3f) { }
                else if (rests && h.Wet > .3f) { var knoll = MantisProject.Yokai.MillPond.Knoll; look = knoll with { Y = h.Eyes.Y - .3f }; c = new(MoveY: 1); }
                else if (far < 2.2f && wait == 0 && kappa.Mood != MantisProject.Yokai.KappaMood.Under && (lands == 0 || panic > .55f)) { wait = 24 + (int)(dice.Value() * (50 - 30 * hands)); c = new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire); }
                else c = new(MoveY: far > 1.8f && lands == 0 && kappa.Mood != MantisProject.Yokai.KappaMood.Under ? 1 : 0);
            }
            var to = look - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); float health = h.Health; bool open = kappa.Open; string mood = kappa.Mood.ToString();
            w.StepCommand(c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .10, -.07, .07), LookY = Math.Clamp((pitch - h.Pitch) * .10, -.05, .05) }); h = w.Hunter;
            if (!open && kappa.Mood == MantisProject.Yokai.KappaMood.Dry) spilled++;
            if (h.Health < health - 1) { hurt = mood; felt[mood] = felt.GetValueOrDefault(mood) + 1; told.Add($"{hurt} {health - h.Health:F0}"); }
            if (w.Falls > falls) { falls = w.Falls; by.AddOrUpdate(hurt + (kappa.Second ? " in the flood" : ""), 1, (_, m) => m + 1); told.Add($"FALLS by {hurt} {fought / 60}s"); half = -1; }
        }
        sums.Add((hands, falls, fought / 60f, spilled, breathless / 60f, done, half / 60f)); lines[k] = $"{k,3} hands {hands:F1} falls {falls} {fought / 60}s {(done ? "" : "GIVES UP ")}| {string.Join(", ", told)}";
    });
    if (runs <= 16) foreach (string l in lines) Console.WriteLine(l);
    foreach (var g in sums.GroupBy(x => x.Hands).OrderBy(g => g.Key)) Console.WriteLine($"hands {g.Key:F1}: {g.Count()} players, falls {g.Average(x => x.Falls):F2}, fight {g.Average(x => x.Seconds):F0} s, dried out {g.Average(x => x.Spilled):F1} times, out of breath {g.Average(x => x.Breathless):F0} s, gives up {g.Count(x => !x.Done)}");
    Console.WriteLine("falls by: " + string.Join(", ", by.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"))); return 0;
}
if (args is ["saved", ..])
{
    // rounds.cs -- saved ID [ID ...]: play a contract, save it at ten moments spread over it, load each into a new game, and see whether it still comes to an end.
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var keep = typeof(MantisProject.MenuGame).GetMethod("Keep", Hidden)!; var start = typeof(MantisProject.MenuGame).GetMethod("Start", Hidden)!; int bad = 0;
    foreach (string which in args[1..])
    {
        string Stage(int seed) => "hunt:" + which + (seed % 3 == 0 || which == "night" ? "@20.6" : "@16.5"); bool Over(ProjectGame g) => g.Fact("hunt." + which) is "killed" or "bound" or "settled" or "none"; ProjectGame Fresh() { var g = new ProjectGame { Staged = Stage(8) }; g.Reset(); return g; }
        // First the whole length, and then the same play again with a save at each tenth.
        int Play(ProjectGame g, int most, Action<int>? each = null) { var hands = new Pilot(g, 8, .75f); for (int i = 0; i < most; i++) { if (g.Tick > 60 && Over(g)) return i; g.StepCommand(hands.Think()); each?.Invoke(i); } return -1; }
        int length = Play(Fresh(), 60 * 60 * 20); if (length < 0) { Console.WriteLine($"NO  {which} does not end at all"); bad++; continue; }
        var saves = new List<(int At, string Step, string Json)>(); var first = Fresh(); Play(first, length + 1, i => { if (i > 60 && i % Math.Max(1, length / 10) == length / 20 && first.Fact("hunt." + which) is var now && !Over(first)) saves.Add((i, now, ((System.Text.Json.Nodes.JsonObject)keep.Invoke(first, null)!).ToJsonString())); });
        var lines = new string[saves.Count]; Parallel.For(0, saves.Count, new() { MaxDegreeOfParallelism = 4 }, k =>
        {
            var (at, step, json) = saves[k]; var g = Fresh(); g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); start.Invoke(g, [System.Text.Json.Nodes.JsonNode.Parse(json)]); var from = g.Hunter.Feet; int took = Play(g, 60 * 60 * 20); if (took < 0) Interlocked.Increment(ref bad);
            lines[k] = $"{(took >= 0 ? "yes" : "NO ")} {which,-7} saved after {at / 60,4} of {length / 60} s in step '{step}', {(took >= 0 ? $"over {took / 60} s after loading, {g.Fact("hunt." + which)}" : $"hangs in '{g.Fact("hunt." + which)}' at {g.Hunter.Feet:F0}, loaded at {from:F0}, {g.Hour:F1}h, running {g.Running?.Id}, last words {g.Line} {g.Voice}")}";
        });
        foreach (string line in lines) Console.WriteLine(line);
    }
    Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
}
if (args is ["steps", var whose, ..])
{
    // rounds.cs -- steps ID [runs] [run]: somebody plays a contract who knows nothing but the line and the marker of Yokai/Steps.cs. They walk to the point and press the key that stands in the line. Only in a fight they have the hands of the pilot.
    int runs = args.Length > 2 ? int.Parse(args[2]) : 8, only = args.Length > 3 ? int.Parse(args[3]) : -1, bad = 0; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        if (only >= 0 && k != only) return; var dice = new Mantis.Core.SeededRandom(k, 77); var g = new ProjectGame { Staged = whose switch { "silk" => "silk:guide:post", "wet" => "wetwoman:road@15", _ => $"hunt:{whose}@{(k % 4 == 3 ? "20.6" : "11")}" } }; g.Reset();
        // The way to the light begins with a talk in Momiji and a walk in the dark, and the stage of the contract stands behind both.
        if (whose == "lantern" && k % 2 == 1) { g = new ProjectGame { Staged = "place:momiji@16" }; g.Reset(); }
        var wet = new MantisProject.Yokai.WetWomanGuide("down"); var log = new System.Text.StringBuilder(); string said = "", wrong = ""; int since = 0, wait = 0, aside = 0, none = 0, stands = 0, most = 60 * 60 * 25; var was = g.Hunter.Feet; var hurt = 0;
        bool Over() => whose is "silk" or "wet" ? g.Fact(whose) != "" : g.Fact("hunt." + whose) is "killed" or "bound" or "settled" or "none"; int after = 0;
        for (int t = 0; t < most && wrong == "" && after < 60 * 60; t++)
        {
            var h = g.Hunter; if (wait > 0) wait--; since++; if (Over()) after++; if (g.Stage == Stage.Title) { g.StepCommand(t % 60 == 30 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); continue; }
            PlayerCommand Press(PlayerButtons b, double side = 0) { if (wait > 0) return default; wait = 26; return new(MoveX: side, Held: b, Pressed: b); }
            PlayerCommand Aim(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
            if (whose == "lantern" && k % 2 == 1 && g.Fact("hunt.mill") == "") { g.Facts["hunt.mill"] = "killed"; g.Facts["mill.night"] = g.Facts["mill.paid"] = "1"; }
            var next = MantisProject.Yokai.Steps.Next(g, whose); if ((next?.Do ?? "") != said) { said = next?.Do ?? ""; log.AppendLine($"    {g.Clock / 60,5} s {g.Hour,5:F1} h {g.Fact("hunt." + whose),-8} {said}{(next is { } p ? $" | {Exact.Far(p.At, h.Feet):F0} m" : "nothing")}"); since = 0; }
            if (next == null && Over() && after > 300) break; if (next == null && g.Running?.Id == whose && !Over()) { if (++none > 600) wrong = "no line for ten seconds"; } else none = 0; if (since > 60 * 150) wrong = "stands still for two and a half minutes";
            PlayerCommand c = default; bool fight = g.Rival is { Hostile: true } || h.Act == Act.Held;
            if (g.Reading) { if (wait == 0) { wait = 26; c = MantisProject.Tale.Leaves.Riddle(g) is not { Bar: "" } r ? new(Pressed: PlayerButtons.Reload) : g.Leafed != MantisProject.Tale.Leaves.Names ? new(MoveX: 1) : r.Written >= 0 && r.Written == g.Focus ? new(Pressed: PlayerButtons.Reload) : g.Focus != (k % 5 == 4 ? 1 : 0) ? new(MoveX: 1) : new(Pressed: PlayerButtons.Interact); } }
            else if (fight && g.Running is { } hunt) c = hunt.Guide(g, dice, .35f + .15f * (k % 4)); else if (fight && whose == "wet" && said.Contains("[fire]")) c = wet.Press(g);
            else if (next is { } n && h.Act != Act.Down)
            {
                var keys = System.Text.RegularExpressions.Regex.Matches(n.Do, @"\[(\w+)\]").Select(m => m.Groups[1].Value).ToArray(); string key = keys.Length == 0 ? "" : keys[k % keys.Length]; float far = Exact.Length(Exact.Flat(n.At - h.Feet)), near = key switch { "low" => 4, "fire" => 1.3f, "charm" => 6, "scroll" => 99, "" => .4f, "look" => whose == "silk" ? 1.1f : .45f, _ => 1.6f };
                if (Exact.Far(was, h.Feet) < .012f) stands++; else stands = 0; was = h.Feet;
                bool there = g.Offer is { } o && key == "look" && Exact.Length(o.At - n.At) < (whose == "let" && h.Seated ? .02f : .5f);
                if (h.Seated && key == "look" && since < 240) c = Aim(n.At, there ? Press(PlayerButtons.Interact) : default); else { bool still = System.Text.RegularExpressions.Regex.IsMatch(n.Do, "^(Wait|Stay|Watch|Listen|Stand|Do not|Keep|Rest|You have|It |Let |The game)"); if (key == "" && (h.Seated || still && far < (n.Do.StartsWith("Wait") ? 1.7f : 6) || far < .4f)) c = Aim(n.At, default);
                else if (there) c = Aim(n.At, Press(PlayerButtons.Interact));
                else if (far > near) { if (stands == 12 && key == "look") g.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); if (stands > 25) { stands = 0; aside = (dice.Chance(.5f) ? 1 : -1) * (40 + (int)(90 * dice.Value())); } double side = Math.Sign(aside); aside -= Math.Sign(aside); c = Math.Abs(aside) > 60 ? new(MoveX: side, MoveY: -.4) : Aim(n.At with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Exact.Dot(Exact.Unit(Exact.Flat(n.At - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: far > 6 ? PlayerButtons.Sprint : PlayerButtons.None)); }
                else c = key switch { "low" => Aim(h.Eyes + h.Ahead - new Vector3(0, 1.2f, 0), new(Held: PlayerButtons.Crouch)), "scroll" => n.Do.Contains("old to bind") ? Aim(n.At, new(Held: PlayerButtons.Reload)) : Press(PlayerButtons.Reload), "fire" => Aim(n.At, Press(PlayerButtons.Fire)), "charm" => Aim(n.At, Press(PlayerButtons.Use)), "lamp" => Press(MantisProject.HandLamp.Key), _ => Aim(n.At, Press(PlayerButtons.Interact)) }; }
            }
            if (only >= 0 && t % 120 == 0 && Environment.GetEnvironmentVariable("EACH") != null) log.AppendLine($"      at {h.Feet:F1}, in the silk house {MantisProject.Yokai.Silk.In(h.Feet):F1} goal {(next is { } u ? Exact.Length(Exact.Flat(u.At - h.Feet)) : 0):F1} m seated {h.Seated} {g.Hour:F1} {g.Running?.Id} prints {Prints.Of(g).All.Where(q => ReferenceEquals(q.Who, h) && Exact.Far(q.At, new(-1261.2f, 0, 596.5f)) < 2.4f).Sum(q => 1 + q.Again)} {h.Act} foe {g.Rival} offer {g.Offer?.Id}"); if (g.Falls > hurt) { hurt = g.Falls; log.AppendLine($"    {g.Clock / 60,5} s falls"); } g.StepCommand(c);
        }
        if (wrong == "" && !Over()) wrong = "does not end"; if (wrong != "") Interlocked.Increment(ref bad); lines[k] = $"{(wrong == "" ? "yes" : "NO ")} {k,2} {g.Fact("hunt." + whose),-8} {g.Clock / 3600,3} min, falls {g.Falls} {(wrong == "" ? "" : $"{wrong}: “{said}” at {g.Hunter.Feet:F1}, sees {g.Offer?.Id}, {string.Join(", ", g.Foes)}")}{(only >= 0 || wrong != "" ? "\n" + log : "")}";
    });
    foreach (string line in lines) if (line != null) Console.WriteLine(line); Console.WriteLine($"{bad} of {runs} get lost"); return bad > 0 ? 1 : 0;
}
if (args is ["curve", ..])
{
    // rounds.cs -- curve [runs] [id ...]: how hard the game is from its first contract to its last. Four players go through every contract: one only strikes, one does what stands on the screen and leaves the strokes on the ground, one knows the foe and has every trick of its guide, and "tools" is the second one again, but with the bow and the lantern in the other hand.
    // Outside the fight all three walk the same way. Prints what each fight costs, the mean of all runs: damage, how often one goes down, seconds, cuts that land. "never" counts the runs that were given up after eight falls or eight minutes of fighting.
    // rounds.cs -- curve check: only the fights, four runs each, with wide limits. Fails if whoever follows the signs no longer gets through or is hurt twice as much as today, if one of the first fights becomes harder than a late one, or if only striking wins a fight after the second contract without falling twice.
    bool checks = args is ["curve", "check"]; if (checks) args = ["curve", "4", "ape", "mill", "lantern", "satori", "sarugami", "tengu", "temple", "water", "lord", "roots"];
    string[] order = ["ape", "mill", "roads", "night", "otama", "lantern", "leaves", "let", "count", "satori", "sarugami", "tengu", "temple", "water", "lord", "roots", "ladle", "seat", "parade"];
    int runs = args.Length > 1 ? int.Parse(args[1]) : 4; var ids = args.Length > 2 ? args[2..] : order; var tells = args.Contains("tell"); ids = [.. ids.Where(x => x != "tell")]; string[] players = ["strikes", "signs", "knows", "tools"];
    var found = new (float Hurt, int Falls, int Ticks, int Cuts, bool Never, string End)[ids.Length, 4, runs];
    var work = from a in Enumerable.Range(0, ids.Length) from b in Enumerable.Range(0, 4) from c in Enumerable.Range(0, runs) select (a, b, c);
    Parallel.ForEach(work, new() { MaxDegreeOfParallelism = 4 }, x =>
    {
        string id = ids[x.a], does = players[x.b]; int seed = x.c * 7 + 1; bool ape = id == "ape"; string hour = seed % 3 == 0 || id == "night" ? "@20.6" : "@16.5";
        var g = new ProjectGame { Staged = ape ? "litter" : "hunt:" + id + hour }; g.Reset(); var pilot = new Pilot(g, seed, .8f); var hand = new MantisProject.Blade.Reader(does == "tools" ? "signs" : does, seed); var handy = does == "tools" ? new MantisProject.Blade.Handy(seed) : null; int fights = 0, over = 0; string end = "";
        while (g.Tick < 60 * 60 * 25 && over < 60 && g.Falls < 8 && fights < 60 * 60 * 8)
        {
            var c = pilot.Think(); var foe = g.Stage == Stage.Play && g.Hunter.Act != Act.Down && !g.Reading ? g.Foes.Where(f => f.Hostile && f.Here && Exact.Far(f.Feet, g.Hunter.Feet) < 26).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) : null;
            if (foe != null) { fights++; if (does != "knows") c = handy?.Press(g, foe) ?? hand.Press(g, foe); } else c = handy?.Press(g, null) ?? c; if (handy != null && g.Chapter != Chapter.Litter && !g.Hunter.Bow.Owned) g.Hunter.Bow.Give(); /* It lies in the camp of the first hunt. */
            if (tells && foe == null && g.Tick % 1800 == 0) Console.WriteLine($"{does} {seed} {g.Tick} nobody, {g.Hunter.Act} at {g.Hunter.Feet:0.0} bow {g.Hunter.Bow.Out} lantern {g.Hunter.Lamp.Where} lit {g.Hunter.Lamp.Lit} offer {g.Offer?.Id} goal {MantisProject.Tale.Goals.Current(g)?.Do} {MantisProject.Tale.Goals.Current(g)?.At:0.0} | {string.Join(", ", g.Foes)}");
            g.StepCommand(c); if (tells && foe != null && g.Tick % 30 == 0) Console.WriteLine($"{does} {g.Tick} {g.Hunter.Act} health {g.Hunter.Health:0} hurt {g.Taken:0} by {g.Hunter.LastBlow} at {g.Hunter.Feet:0.0} goal {MantisProject.Tale.Goals.Current(g)?.At:0.0} offer {g.Offer?.Id} far {Exact.Far(foe.Feet, g.Hunter.Feet):0.0} | {foe} | {MantisProject.Tale.Goals.Current(g)?.Do} | {(g.LineTicks > 0 ? g.Line : "")}");
            end = ape ? g.Chapter == Chapter.Page ? g.Verdict.ToString().ToLowerInvariant() : "" : g.Fact("hunt." + id); if (ape ? end != "" : g.Chapter == Chapter.Free && end is "killed" or "bound" or "settled" or "none") over++;
        }
        lock (found) found[x.a, x.b, x.c] = (g.Taken, g.Falls, fights, g.Hits, over == 0, over == 0 ? "never(" + end + ")" : end);
    });
    Console.WriteLine($"{"",-10}{string.Concat(players.Select(p => $"| {p,-34}"))}");
    Console.WriteLine($"{"contract",-10}{string.Concat(players.Select(p => $"| {"hurt",5} {"down",5} {"sec",5} {"cuts",5} {"never",6}     "))}");
    for (int a = 0; a < ids.Length; a++) Console.WriteLine($"{ids[a],-10}{string.Concat(Enumerable.Range(0, 4).Select(b => { var all = Enumerable.Range(0, runs).Select(c => found[a, b, c]).ToArray(); return $"| {all.Average(f => f.Hurt),5:0} {all.Average(f => f.Falls),5:0.0} {all.Average(f => f.Ticks / 60f),5:0} {all.Average(f => f.Cuts),5:0} {all.Count(f => f.Never),3}/{runs,-6} "; }))}| {string.Join(" ", Enumerable.Range(0, 4).Select(b => string.Join(",", Enumerable.Range(0, runs).Select(c => found[a, b, c].End))))}");
    if (!checks) return 0;
    int wrong_ = 0; void Wrong(string what) { wrong_++; Console.WriteLine("WRONG " + what); }
    float[] most = [160, 180, 200, 260, 340, 320, 340, 400, 400, 420]; // About twice what it was when they were set.
    for (int a = 0; a < ids.Length; a++)
    {
        var signs = Enumerable.Range(0, runs).Select(c => found[a, 1, c]).ToArray(); var strikes = Enumerable.Range(0, runs).Select(c => found[a, 0, c]).ToArray(); float hurt = signs.Average(f => f.Hurt);
        if (signs.Count(f => f.Never) > 1) Wrong($"{ids[a]}: whoever follows the signs does not get through ({signs.Count(f => f.Never)} of {runs})");
        if (hurt > most[a]) Wrong($"{ids[a]}: whoever follows the signs takes {hurt:0}, more than {most[a]:0}");
        if (a > 1 && strikes.Count(f => !f.Never && f.Falls < 2) > 1) Wrong($"{ids[a]}: only striking is enough");
        var tools = Enumerable.Range(0, runs).Select(c => found[a, 3, c]).ToArray(); if (tools.Count(f => f.Never) > 1) Wrong($"{ids[a]}: whoever shoots and throws does not get through ({tools.Count(f => f.Never)} of {runs})"); if (tools.Average(f => f.Hurt) > most[a] * 1.15f) Wrong($"{ids[a]}: whoever shoots and throws takes {tools.Average(f => f.Hurt):0}"); if (tools.Average(f => f.Ticks) < 60 * 20) Wrong($"{ids[a]}: bow and lantern end it in {tools.Average(f => f.Ticks) / 60:0} seconds");
        if (Enumerable.Range(0, runs).Count(c => found[a, 2, c].Never) > 1) Wrong($"{ids[a]}: not even whoever knows it gets through");
    }
    float Hurt(int a) => Enumerable.Range(0, runs).Average(c => found[a, 1, c].Hurt); if (Hurt(0) + Hurt(1) + Hurt(2) > Hurt(7) + Hurt(8) + Hurt(9)) Wrong("the first three fights are harder than the last three");
    wrong_ += View(["view", "3"]);
    Console.WriteLine($"{wrong_} wrong"); return wrong_ > 0 ? 1 : 0;
}
if (args is ["tools", ..])
{
    // HANDS=blade,call rounds.cs -- tools [runs] [id or id=stage ...]: is it ever worth it to leave the blade? Four players do what stands on the screen. One has only the blade, the others also shoot, throw the lantern, or send the dog, whenever that is possible. Prints the seconds of fighting, the damage, how often one went down, and how often the tool met somebody.
    int runs = args.Length > 1 ? int.Parse(args[1]) : 4; string[] ids = args.Length > 2 ? args[2..] : ["ape", "mill", "lantern", "satori", "sarugami", "tengu", "temple", "water", "lord", "roots", "soldiers=marsh:fight:south@22", "askers=longroads:ask:fight@21", "lost=longroads:fight@22", "wheel=longroads:wheel@21"], known = ["blade", "bow", "lamp", "hold", "dog", "set", "call"], hands = Environment.GetEnvironmentVariable("HANDS")?.Split(',') ?? known;
    var cost = new (float Hurt, int Falls, int Ticks, int Uses, int Ends)[ids.Length, hands.Length, runs]; var all = from a in Enumerable.Range(0, ids.Length) from b in Enumerable.Range(0, hands.Length) from c in Enumerable.Range(0, runs) select (a, b, c);
    Parallel.ForEach(all, new() { MaxDegreeOfParallelism = 4 }, x =>
    {
        string id = ids[x.a].Split('=')[0]; int seed = x.c * 7 + 1, fights = 0, over = 0, uses = 0, empty = 0; bool ape = id == "ape", small = ids[x.a].Contains('='); var g = new ProjectGame { Staged = small ? ids[x.a].Split('=')[1] : ape ? "litter" : "hunt:" + id + (seed % 3 == 0 ? "@20.6" : "@16.5") }; g.Reset(); if (small) g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
        var pilot = new Pilot(g, seed, .8f); var reads = new MantisProject.Blade.Reader("signs", seed); int tool = Array.IndexOf(known, hands[x.b]); var guide = tool == 0 ? null : new MantisProject.Blade.ToolGuide(hands[x.b], false); MantisProject.Blade.Landed? last = null; int bites = 0;
        while (g.Tick < 60 * 60 * (small ? 4 : 25) && over < 60 && g.Falls < 8 && fights < 60 * 60 * 8 && empty < 900)
        {
            if (tool == 6 && g.Tick % 60 == 30) foreach (string inside in Environment.GetEnvironmentVariable("WHO")?.Split(',') ?? ["ape", "mill", "lantern", "temple", "satori", "sarugami", "tengu"]) if (inside != id) g.Facts["hunt." + inside] = "bound";
            var c = pilot.Think(); var foe = g.Stage == Stage.Play && g.Hunter.Act != Act.Down && !g.Reading ? g.Foes.Where(f => f.Hostile && f.Here && Exact.Far(f.Feet, g.Hunter.Feet) < 26).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) : null; if (tool == 1 && g.Stage == Stage.Play && g.Chapter != Chapter.Litter) { if (!g.Hunter.Bow.Owned) g.Hunter.Bow.Give(); if (foe == null && g.Hunter.Bow.Arrows < 7 && g.Tick % 60 == 0) g.Hunter.Bow.Arrows++; }
            if (foe != null) { fights++; empty = 0; c = guide?.Press(g, foe) ?? reads.Press(g, foe); } else if (small && fights > 0) empty++;
            g.StepCommand(c); if (g.Hunter.Others is [.., var now] && !Equals(now, last)) { last = now; if (now.By != MantisProject.Blade.Tool.Dog || now.Heavy) uses++; } if (g.Ape.Here && g.Dog.Turned + g.Dog.Bites > bites) { bites = g.Dog.Turned + g.Dog.Bites; uses++; }
            string end = small ? "" : ape ? g.Chapter == Chapter.Page ? "page" : "" : g.Fact("hunt." + id); if (ape ? end != "" : g.Chapter == Chapter.Free && end is "killed" or "bound" or "settled" or "none") over++;
        }
        if (Environment.GetEnvironmentVariable("EACH") != null) Console.WriteLine($"{id} {hands[x.b]} {x.c}: {fights / 60} s, hurt {g.Taken:0}, down {g.Falls}, {(over > 0 ? "ends" : $"does not end: {g.Running?.Id} {g.Chapter} {g.Fact("hunt." + id)} tick {g.Tick} {g.Rival} {g.Hunter.Act} {g.Hunter.Feet:0.0} {MantisProject.Tale.Goals.Current(g)?.Do}")}");
        cost[x.a, x.b, x.c] = (g.Taken, g.Falls, fights, uses, small ? empty >= 900 ? 1 : 0 : over > 0 ? 1 : 0);
    });
    Console.WriteLine($"{"",-10}{string.Concat(hands.Select(p => $"| {p,-29}"))}"); Console.WriteLine($"{"",-10}{string.Concat(hands.Select(_ => $"| {"sec",4} {"hurt",4} {"down",4} {"uses",4} {"ends",6}    "))}");
    for (int a = 0; a < ids.Length; a++) Console.WriteLine($"{ids[a].Split('=')[0],-10}{string.Concat(Enumerable.Range(0, hands.Length).Select(b => { var r = Enumerable.Range(0, runs).Select(c => cost[a, b, c]).ToArray(); return $"| {r.Average(f => f.Ticks / 60f),4:0} {r.Average(f => f.Hurt),4:0} {r.Average(f => f.Falls),4:0.0} {r.Average(f => f.Uses),4:0} {r.Sum(f => f.Ends),3}/{runs,-2}    "; }))}"); return 0;
}
if (args is ["view", ..]) return View(args) > 0 && args is [_, "check", ..] ? 1 : 0;
int View(string[] args)
{
    // rounds.cs -- view [runs] [id or id=stage ...]: does whoever follows the signs see what a foe does? For the 24 ticks before each blow of the foe that they fight, if it could reach them: how often its head and what strikes are in the picture, how much of its body, how far the eyes are from it. And of all ticks: how often the eyes are inside a body. WRONG is whoever shows what strikes less than 75 times of a hundred. "curve check" asks this too.
    if (args is [_, "check", ..]) args = ["view", "3"]; int runs = args.Length > 1 ? int.Parse(args[1]) : 4, blind = 0; string[] ids = args.Length > 2 ? args[2..] : ["ape", "mill", "lantern", "satori", "sarugami", "tengu", "temple", "water", "lord", "roots", "soldiers=marsh:day@21", "askers=longroads:ask@21", "wheel=longroads:wheel@21", "spear=longroads:drill@20.5", "stander=still:none:goes@15", "nozuchi=nozuchi:near@11", "wetwoman=wetwoman:road@15", "round=hunt:parade:dark@4.1"]; var told = new string[ids.Length];
    Parallel.For(0, ids.Length, new() { MaxDegreeOfParallelism = 4 }, a =>
    {
        int before = 0, head = 0, hand = 0, both = 0, all = 0, inside = 0, blows = 0, seen = 0; float body = 0, far = 0, least = 99; string where = ""; var missed = new Dictionary<string, int>();
        for (int c = 0; c < runs; c++)
        {
            string id = ids[a].Split('=')[0]; int seed = c * 7 + 1, fights = 0; bool ape = id == "ape", small = ids[a].Contains('='); var g = new ProjectGame { Staged = small ? ids[a].Split('=')[1] : ape ? "litter" : "hunt:" + id + "@16.5" }; g.Reset(); var pilot = new Pilot(g, seed, .8f); if (small) g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
            var marsh = id == "soldiers" ? new MantisProject.Blade.MarshGuide("both", .8f, c) : null; var asks = id == "askers" ? new MantisProject.Blade.AskGuide("win", .8f, c) : null; var road = id == "spear" ? new MantisProject.Blade.RoadGuide("fight", .8f, c) : null; var stands = id == "stander" ? new MantisProject.Blade.StillGuide() : null; var rolls = id == "wheel" ? new MantisProject.Blade.WheelGuide("up", .8f, c) : null; var wet = id == "wetwoman" ? new MantisProject.Yokai.WetWomanGuide("beside") : null; var rushes = id == "nozuchi" ? new MantisProject.Blade.Reader("strikes", seed) : null;
            PlayerCommand Leads() => marsh?.Press(g) ?? asks?.Press(g) ?? road?.Press(g) ?? stands?.Press(g) ?? rolls?.Press(g) ?? wet?.Press(g) ?? (rushes != null && g.Foes.FirstOrDefault(f => f.Here) is { } one ? rushes.Press(g, one) : (PlayerCommand?)null) ?? pilot.Think();
            var hand_ = new MantisProject.Blade.Reader("signs", seed); int last = -1; bool whole = true;
            while (g.Tick < 60 * 60 * (small ? 3 : 25) && fights < 60 * 60 * 5 && g.Falls < 6 && !(!small && (ape ? g.Chapter == Chapter.Page : g.Chapter == Chapter.Free && g.Fact("hunt." + id) is "killed" or "bound" or "settled" or "none")))
            {
                var press = Leads(); var h = g.Hunter; var foe = g.Stage == Stage.Play && h.Act != Act.Down && !g.Reading ? g.Foes.Where(f => (f.Hostile || f.Soon >= 0) && f.Here && Exact.Far(f.Feet, h.Feet) < 26).MinBy(f => Exact.Far(f.Feet, h.Feet)) : null; if (foe != null) { fights++; press = hand_.Press(g, foe); }
                g.StepCommand(press); if (foe == null || h.Act is Act.Held or Act.Down or Act.Thrown) { last = -1; continue; }
                all++; float gap = foe.Body.Min(b => { var o = b.B - b.A; float t = o.LengthSquared() < .0001f ? 0 : Math.Clamp(System.Numerics.Vector3.Dot(h.Eyes - b.A, o) / o.LengthSquared(), 0, 1); return System.Numerics.Vector3.Distance(h.Eyes, b.A + o * t) - b.Radius; }); least = MathF.Min(least, gap); if (gap < .05f) { inside++; if (where == "") where = $"{foe}".Split(' ')[0] + " " + g.Tick; }
                int soon = foe.Soon; if (soon is < 0 or > 24 || foe.Marks is { } lands && lands.Leave(h.Feet) is { Out: > .3f }) { if (last >= 0) { blows++; if (whole) seen++; whole = true; } last = -1; continue; }
                last = soon; before++; bool u = In(foe.Head), v = In(foe.Striker); if (u) head++; if (v) hand++; if (u && v) both++; else { whole = false; string miss = $"{foe}".Split(' ')[0]; miss = miss.Contains('.') ? miss.Split('.')[^1] : miss; if (Environment.GetEnvironmentVariable("WHY") != null) miss += $" '{MantisProject.Tale.Goals.Current(g)?.Do}' {last} {Exact.Far(foe.Feet, h.Feet):0.0} {h.Act}"; missed[miss] = missed.GetValueOrDefault(miss) + 1; } body += foe.Body.Average(b => (In(b.A) ? .5f : 0) + (In(b.B) ? .5f : 0)); far += System.Numerics.Vector3.Distance(h.Eyes, foe.Head);
                // The picture is 70 degrees high and 16 to 9.
                bool In(Vector3 at) { var o = at - h.Eyes; var z = h.Sight; var x = Exact.Right(h.Ahead); var y = System.Numerics.Vector3.Cross(x, z); float d = System.Numerics.Vector3.Dot(o, z); if (d < .25f) return false; float t = MathF.Tan(.61f); return MathF.Abs(System.Numerics.Vector3.Dot(o, y)) < d * t && MathF.Abs(System.Numerics.Vector3.Dot(o, x)) < d * t * 16 / 9; }
            }
        }
        // Who stands still in the bamboo strikes from behind, and one is to hear it. The guest has no blow that one could read.
        float n = Math.Max(1, before); bool hides = before > 0 && 100 * hand / n < 75 && !ids[a].StartsWith("stander"); if (hides) Interlocked.Increment(ref blind); told[a] = (hides ? "WRONG " : "") + $"{ids[a].Split('=')[0],-10}| {blows,5} | {100 * head / n,5:0} {100 * hand / n,5:0} {100 * both / n,5:0} | {100 * body / n,5:0} | {far / n,5:0.0} | {100f * seen / Math.Max(1, blows),5:0} | {100f * inside / Math.Max(1, all),5:0.0} | {least,5:0.00} {where} | {string.Join(", ", missed.OrderByDescending(m => m.Value).Take(4).Select(m => $"{m.Key} {100 * m.Value / n:0}"))}";
    });
    Console.WriteLine($"{"",-10}| blows |  head  hand  both |  body |   far | whole | inside% | nearest | not seen during"); foreach (string line in told) Console.WriteLine(line); return blind;
}
if (args is ["contract", var id, ..])
{
    // rounds.cs -- contract ID [runs] [skill]: every ending of one contract of the island, by players of different skill.
    int runs = args.Length > 2 ? int.Parse(args[2]) : 12; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float skill = ((runs == 1 && args.Length > 3 ? int.Parse(args[3]) : k) % 4) switch { 0 => .35f, 1 => .55f, 2 => .75f, _ => .92f }; if (runs > 1 && args.Length > 3) skill = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture); ProjectGame game = null!; var told = new List<string>(); string step = "";
        Pilot.Record(60 * 60 * 20, k * 7 + 1 + (runs == 1 && args.Length > 3 ? 7 * int.Parse(args[3]) : 0), skill, contract: id, watch: (g, _) => { game = g; if (runs == 1 && g.Tick % 120 == 0) Console.WriteLine($"{g.Tick,6} you {g.Hunter.Feet:F1} {g.Hunter.Act} {g.Hunter.Health:F0} | {string.Join(", ", g.Foes)} | {g.Line} | {g.Voice} | {g.Offer?.Id}"); if (g.Fact("hunt." + id) is var now && now != step && now != "") { step = now; told.Add($"{now} {g.Clock / 60}s"); } if (runs == 1 && g.Tick % 30 == 0 && !(g.Rival == null && g.Tick % 240 != 0)) Console.WriteLine($"{g.Tick,6} {step} at {g.Hunter.Feet:F1} offer {g.Offer?.Id} health {g.Hunter.Health:F0} {g.Hunter.Act} | {g.Rival} | {(g.LineTicks > 0 ? g.Line : "")} | {(g.VoiceTicks > 0 ? g.Voice : "")}"); });
        lines[k] = $"{k,3} skill {skill:F2} {(step is "killed" or "bound" or "settled" or "none" ? step : "None " + step),-8} falls {game.Falls}, damage {game.Taken,4:F0}, cuts {game.Hits,3}, round cuts since the last fall {game.Hunter.RoundsDone} | {string.Join(", ", told)} {(args is ["contract", "suzu", ..] ? $"otter {game.Fact("otter")}, basket {game.Fact("suzu.basket")}, sleeve {game.Fact("crow.sleeve")} stone {game.Fact("stone.town")}{game.Fact("stone.wheel")} sandals {game.Fact("sandals")}" : args is ["contract", "mill", ..] ? $"| suzu {game.Fact("mill.suzu")}, name {game.Fact("mill.name")}, found {string.Join(" ", game.Facts.Keys.Where(k => k.StartsWith("mill.sign.")).Select(k => k[10..]))}" : "")}";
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
        lines[k] = $"{k,3} skill {skill:F2} {kind,-9} named {named} {game.Verdict,-8} falls {last}, damage {game.Taken,4:F0}, cuts {game.Hits,3}, blows {blows,3}, slides {game.Ape.Slid,2}, dog turned {game.Dog.Turned,2} late {game.Dog.Late,2} bit {game.Dog.Bites,2} | litter {spent[0] / 60,3}s clearing {spent[1] / 60,3}s trail {spent[2] / 60,3}s ambush {spent[3] / 60,3}s den {spent[4] / 60,3}s";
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
