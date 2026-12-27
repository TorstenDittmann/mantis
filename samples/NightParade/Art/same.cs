#!/usr/bin/env dotnet
// Whether the enemies differ. Somebody who knows only one way of fighting meets each kind twenty times: only cuts, only the heavy cut, only turning away and cutting into the opening, only stepping aside and cutting after.
// Where the same way wins against everybody, they are one enemy in different clothes.
// Usage: dotnet run -c Release --file samples/NightParade/Art/same.cs -- [fights] [kind ...]     TELL=1 prints each fight
// "paper" is whoever only cuts, but also throws the right name every 20 seconds. The hands are good, not perfect: one answer in seven comes at the wrong moment.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics;
using Mantis.Game;
using MantisProject;
using MantisProject.Blade;
using static Mantis.Game.PlayerButtons;

int fights = args.Length > 0 ? int.Parse(args[0]) : 20; bool tell = Environment.GetEnvironmentVariable("TELL") != null;
(string Name, string Stage)[] kinds = [("kappa", "hunt:mill:fight@20.6"), ("lantern", "hunt:lantern:fight@21"), ("soldiers", "marsh:fight:south@22"), ("armour", "longroads:fight@22"), ("wheel", "longroads:wheel@21"), ("askers", "longroads:ask@21"), ("woman", "wetwoman:road@15"), ("nozuchi", "nozuchi:near@11"), ("sow", "wary:boars:runs@10"), ("shades", "hunt:parade:dark@4.1"), ("abbot", "hunt:tengu:fight@20"), ("lord", "hunt:lord:fight@21"), ("sarugami", "hunt:sarugami:fight@21"), ("satori", "hunt:satori:fight@20"), ("salamander", "hunt:temple:fight@12"), ("guest", "hunt:water:fight@22"), ("nurse", "hunt:roots:fight@12")];
if (args.Length > 1) kinds = [.. kinds.Where(k => args.Skip(1).Contains(k.Name))];
string[] ways = ["cuts", "heavy", "turns", "aside", "paper"]; var all = new Result[kinds.Length, ways.Length, fights];
Parallel.For(0, kinds.Length * ways.Length * fights, new() { MaxDegreeOfParallelism = 4 }, i => { int f = i % fights, w = i / fights % ways.Length, k = i / fights / ways.Length; all[k, w, f] = Fight(kinds[k].Stage, ways[w], f); if (tell) Console.WriteLine($"{kinds[k].Name} {ways[w]} {f}: {all[k, w, f]}"); });
Console.WriteLine($"{"",-11}" + string.Concat(ways.Select(w => $"{w,-24}")) );
var lines = new double[kinds.Length][];
for (int k = 0; k < kinds.Length; k++)
{
    string line = $"{kinds[k].Name,-11}"; lines[k] = new double[ways.Length];
    for (int w = 0; w < ways.Length; w++) { var r = Enumerable.Range(0, fights).Select(f => all[k, w, f]).ToArray(); var won = r.Where(x => x.Won).Select(x => x.Seconds).Order().ToArray(); lines[k][w] = won.Length / (double)fights; line += $"{(won.Length > 0 ? $"{100 * won.Length / fights,3} % {won[won.Length / 2],3} s" : "  0 %      ")} hurt {r.Average(x => x.Hurt),3:0}  "; }
    Console.WriteLine(line);
}
Console.WriteLine("\nblows that land, and what one deals in a minute:");
var each = new SortedDictionary<string, double[]>();
for (int k = 0; k < kinds.Length; k++) for (int w = 0; w < ways.Length; w++) for (int f = 0; f < fights; f++) foreach (var (who, b) in all[k, w, f].By) { if (!each.TryGetValue(who, out var sums)) each[who] = sums = new double[ways.Length * 2]; sums[w * 2] += b.Blows; sums[w * 2 + 1] += b.Hurt; }
foreach (var (who, sums) in each) Console.WriteLine($"  {who,-11}" + string.Concat(Enumerable.Range(0, ways.Length).Select(w => sums[w * 2] == 0 ? $"{"-",-16}" : $"{100 * Math.Min(1, sums[w * 2 + 1] / sums[w * 2]),3:0} % of {sums[w * 2],-6}")));
for (int k = 0; k < kinds.Length; k++) Console.WriteLine($"  {kinds[k].Name,-11}" + string.Concat(Enumerable.Range(0, ways.Length).Select(w => $"{Enumerable.Range(0, fights).Average(f => all[k, w, f].Dealt * 60 / Math.Max(1, all[k, w, f].Seconds)),6:0}          ")));
Console.WriteLine("\nwins against at least half:"); for (int w = 0; w < ways.Length; w++) Console.WriteLine($"  {ways[w]}: {lines.Count(l => l[w] >= .5)} of {kinds.Length}");
Console.WriteLine("\nnearest neighbour:"); for (int k = 0; k < kinds.Length && kinds.Length > 1; k++) { var near = Enumerable.Range(0, kinds.Length).Where(j => j != k).MinBy(j => Apart(k, j)); Console.WriteLine($"  {kinds[k].Name,-11} {kinds[near].Name,-11} {Apart(k, near):0.00}"); }
double Apart(int a, int b) => Math.Sqrt(Enumerable.Range(0, ways.Length).Sum(w => Math.Pow(lines[a][w] - lines[b][w], 2)));

static Result Fight(string stage, string way, int seed)
{
    var g = new ProjectGame { Staged = stage }; g.Reset(); g.StepCommand(new(Held: Jump, Pressed: Jump)); var pilot = new Pilot(g, seed + 5, .8f); string kind = stage.Split('@')[0]; var marsh = new MarshGuide("south", .8f, seed); var asks = new AskGuide("kill", .8f, seed); var wet = new MantisProject.Yokai.WetWomanGuide("beside"); bool near = kind.StartsWith("nozuchi"); var dice = new Mantis.Core.SeededRandom(seed, 91); var met = new HashSet<Foe>(); int began = -1, quiet = 0, soonWas = -1, off = 0, after = 0, pressed = 0, stuck = 0; Vector3 was = default; string why = "time"; int blows = 0; float dealt = 0; var left = new Dictionary<Foe, float>(); var by = new SortedDictionary<string, (int Blows, float Hurt)>(); float taken = 0; string last = "";
    for (int t = 0; t < 60 * 520; t++)
    {
        var h = g.Hunter; var foe = g.Rival is { Hostile: true } r ? r : g.Foes.Where(f => f.Hostile || near && f.Here).MinBy(f => Exact.Far(f.Feet, h.Feet)); PlayerCommand c;
        if (foe == null || Exact.Far(foe.Feet, h.Feet) > 45) { if (began >= 0 && ++quiet > 300) { why = "quiet"; break; } c = began >= 0 ? default : kind.StartsWith("marsh") ? marsh.Press(g) : kind.StartsWith("longroads:ask") ? asks.Press(g) : kind.StartsWith("wetwoman") ? wet.Press(g) : pilot.Think(); if (began < 0 && t > 60 * 90) { why = "nobody came"; break; } }
        else
        {
            quiet = 0; if (began < 0) began = t; met.Add(foe); if (t - began > 60 * 400) break;
            if (way == "paper" && (t - began) % 1200 == 600) foe.Named(true);
            int soon = foe.Seems; if (soon >= 0 && soonWas < 0) { blows++; last = foe is MantisProject.Tale.Round.Shade q ? q.Who.Kind.ToString() : foe.GetType().Name; var b = by.GetValueOrDefault(last); by[last] = (b.Blows + 1, b.Hurt); off = dice.Value() < .14f ? (int)(24 * (dice.Value() - .5f)) : 0; } soonWas = soon; if (g.Taken > taken) { if (last != "" && by.TryGetValue(last, out var b)) by[last] = (b.Blows, b.Hurt + 1); taken = g.Taken; } if (after > 0) after--; if (h.SinceParry < 2) after = 55; pressed++;
            var at = Exact.Mix(foe.Heart, foe.Head, .35f); var d = at - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; c = new(LookX: -Math.Clamp(yaw * .2, -.13, .13), LookY: Math.Clamp(pitch * .2, -.13, .13));
            // How far it is to its skin, not to its middle.
            float far = foe.Body.Min(b => Exact.Far(b.A, h.Feet) - b.Radius); far = MathF.Min(far, foe.Body.Min(b => Exact.Far(b.B, h.Feet) - b.Radius)); bool faces = Math.Abs(yaw) < .5; stuck = Exact.Far(was, h.Feet) < .01f && far > 2 ? stuck + 1 : 0; was = h.Feet;
            PlayerCommand Near(float to) => faces && far > to ? c with { MoveY = 1, MoveX = stuck > 40 ? stuck / 60 % 2 == 0 ? 1 : -1 : 0, Held = far > 4 ? Sprint : None } : c;
            PlayerCommand Cut() { if (far > 1.7f) return Near(1.4f); double side = pressed / 40 % 3 - 1; return h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4 ? c with { MoveX = side, MoveY = side == 0 ? 1 : 0, Held = Fire, Pressed = Fire } : c; }
            if (h.Act == Act.Held) c = t % 14 == 0 ? c with { Held = Fire, Pressed = Fire } : c;
            else if (h.Act == Act.Thrown) c = h.Lying && t % 40 == 0 ? c with { Held = Jump, Pressed = Jump } : c;
            else c = way switch
            {
                "heavy" => far > 1.8f && h.Act == Act.Ready ? Near(1.5f) : h.Act == Act.Draw && h.Heavy ? c : h.Act == Act.Ready ? c with { Held = Fire, Pressed = Fire } : c with { Held = Fire },
                "turns" => soon >= 0 && soon + off <= 8 && soon + off > -8 ? c with { Held = Aim } : after > 0 || foe.Open ? Cut() : Near(2.1f),
                "aside" => soon >= 0 && soon + off == 6 ? Aside() : after > 0 && soon < 0 || foe.Open ? Cut() : Near(2.1f),
                _ => Cut()
            };
            PlayerCommand Aside() { after = 60; return c with { MoveX = seed % 2 == 0 ? 1 : -1, Held = Jump, Pressed = Jump }; }
        }
        g.StepCommand(c); foreach (var f in met) { if (left.TryGetValue(f, out float had) && had > f.Health) dealt += had - MathF.Max(0, f.Health); left[f] = MathF.Max(0, f.Health); } if (g.Falls > 0) { why = "fell"; break; }
    }
    bool beaten = met.Count > 0 && g.Falls == 0 && (kind.StartsWith("longroads:wheel") ? g.Fact("road.wheel") is "up" or "out" : why == "quiet" && met.Any(f => f.Health <= 0)); return new(beaten, began < 0 ? 0 : ((int)g.Tick - began - quiet) / 60, g.Taken, dealt, by, why, string.Join(" ", met.Take(4).Select(f => $"{f.GetType().Name} {f.Health:0}")));
}
record Result(bool Won, int Seconds, float Hurt, float Dealt, SortedDictionary<string, (int Blows, float Hurt)> By, string Why, string Met);
