#!/usr/bin/env dotnet
// How a blow looks in a real fight: eight pictures from just before it lands until its paint is dry, three ticks between two.
// Usage: dotnet run -c Release --file samples/NightParade/Art/strikes.cs -- STAGE                          lists every blow of that fight: tick, what, by or at whom
//        dotnet run -c Release --file samples/NightParade/Art/strikes.cs -- STAGE OUT.png TICK [every] [width]   draws eight pictures from four ticks before that tick
// NIGHT_STAGE=STAGE as well lets those play who know how to answer one enemy, WET=refuses plays with the woman on the rainy road, and SEED=3 is another player.
// SIGNS=1 lets somebody fight who only reads the screen, as in rounds.cs -- view.
// AT=0,9,30,90 draws at these ticks after TICK, as for a last cut.
// BEFORE=60 begins so many ticks before it instead, to see whether one can read a blow that comes.
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using Mantis.Native;
using Mantis.Game;
using MantisProject;

int at = args.Length > 2 ? int.Parse(args[2]) : 0, step = args.Length > 3 ? int.Parse(args[3]) : 3, width = args.Length > 4 ? int.Parse(args[4]) : 800, height = width * 9 / 16, lead = int.Parse(Environment.GetEnvironmentVariable("BEFORE") ?? "4"), until = at > 0 ? at + 30 * step : int.Parse(Environment.GetEnvironmentVariable("UNTIL") ?? "18000");
var g = new ProjectGame { Staged = args[0], Output = new(width, height) }; g.Reset(); var pilot = new Pilot(g, int.Parse(Environment.GetEnvironmentVariable("SEED") ?? "11"), .8f);
var reads = Environment.GetEnvironmentVariable("SIGNS") != null ? new MantisProject.Blade.Reader("signs", int.Parse(Environment.GetEnvironmentVariable("SEED") ?? "11")) : null; Foe? last_ = null; bool ends = Environment.GetEnvironmentVariable("ENDS") != null, stay = Environment.GetEnvironmentVariable("STAY") != null, near = Environment.GetEnvironmentVariable("NEAR") != null; var wet = Environment.GetEnvironmentVariable("WET") is { } how ? new MantisProject.Yokai.WetWomanGuide(how) : null; // HEAVY=1 makes every cut a heavy one.
var rush = Environment.GetEnvironmentVariable("RUSH") != null ? new MantisProject.Blade.Reader("strikes", 11) : null; int loads = 0; bool heavy = Environment.GetEnvironmentVariable("HEAVY") != null; PlayerCommand Loads(PlayerCommand c)
{
    if (!heavy) return c; if ((c.Pressed & PlayerButtons.Fire) != 0 && loads <= 0) { loads = 26; return c; }
    return loads-- > 0 ? c with { Held = c.Held | PlayerButtons.Fire, Pressed = c.Pressed & ~PlayerButtons.Fire } : c with { Held = c.Held & ~PlayerButtons.Fire, Pressed = c.Pressed & ~PlayerButtons.Fire };
}
var tool = Environment.GetEnvironmentVariable("TOOL") is { } with_ ? new MantisProject.Blade.ToolGuide(with_, true) : null;
PlayerCommand? Uses() => tool != null && g.Stage == Stage.Play && g.Hunter.Act != MantisProject.Blade.Act.Down && !g.Reading && g.Foes.Where(f => f.Here && f.Hostile && Exact.Far(f.Feet, g.Hunter.Feet) < 26).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) is { } foe ? tool.Press(g, foe) : null;
PlayerCommand Think()
{
    if (g.Tick % 60 == 30) foreach (var fact in Environment.GetEnvironmentVariable("FACTS")?.Split(',') ?? []) g.Facts[fact.Split('=')[0]] = fact.Split('=')[^1];
    if (Uses() is { } uses) return uses;
    var press = Plays(); if (reads == null || g.Stage != Stage.Play || g.Hunter.Act == MantisProject.Blade.Act.Down || g.Reading) return press;
    return g.Foes.Where(f => f.Hostile && f.Here && Exact.Far(f.Feet, g.Hunter.Feet) < 26).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) is { } foe ? reads.Press(g, foe) : press;
}
PlayerCommand Plays() => stay && at > 0 && g.Tick >= at && (last_ ??= g.Hunter.Blows is [.., { Who: { Health: <= 0 } cut }] ? cut : g.Foes.MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet))) is { } done ? Goes(done, false) : near && g.Foes.Where(f => f.Here).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) is { } to ? Goes(to) : wet == null ? rush != null && g.Foes.FirstOrDefault(f => f.Here) is { } one ? rush.Press(g, one) : pilot.Think() : wet.Press(g);
// RUSH=1 always strikes, as against the blind serpent.
// STAY=1 stands still after TICK and looks at what has been cut.
// ENDS=1 is for whoever is hard to kill: at TICK the nearest foe takes a wound that ends it, if TICK is given.
// TOOL=bow, lamp, set, hold, dog, charm or call uses only that against the nearest foe: shoots from seven metres, throws the burning lantern, holds it up, sends the dog, throws a paper with a name. Without TICK it says when each of them met somebody.
// FACTS=roots.half=1 begins with these facts of the story.
// NEAR=1 only walks up to the nearest foe, stops two steps before it and looks at it.
PlayerCommand Goes(Foe foe, bool walks = true) { var h = g.Hunter; var d = (walks ? foe.Heart : foe.Feet + new System.Numerics.Vector3(0, .75f, 0)) - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; return new(MoveY: walks && Exact.Far(foe.Feet, h.Feet) > 1.6f ? 1 : 0, LookX: -Math.Clamp(yaw * .22, -.09, .09), LookY: Math.Clamp(pitch * .14, -.05, .05)); } if (wet != null) g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
if (at == 0)
{
    object? last = null, other = null; int parry = 999, block = 999; float hurt = 999; HashSet<Foe> begun = [], alive = []; var signs = new Dictionary<Foe, string>(); var facts = new Dictionary<string, string>(g.Facts);
    while (g.Tick < until)
    {
        g.StepCommand(Loads(Think())); var h = g.Hunter; string who = g.Rival?.GetType().Name ?? g.Ape.Mood.ToString();
        if (h.Blows.Count > 0 && !Equals(last, h.Blows[^1])) { var b = h.Blows[^1]; last = b; Console.WriteLine($"{g.Tick} {(b.Heavy ? "heavy" : "light")} {h.Way} on {b.Who?.GetType().Name}, {b.Who?.Health:F0} left"); }
        if (h.Others.Count > 0 && !Equals(other, h.Others[^1])) { var b = h.Others[^1]; other = b; Console.WriteLine($"{g.Tick} {b.By} on {b.Who?.GetType().Name}, part {b.Part}, {b.Who?.Health:F0} left, {Exact.Far(b.At, h.Eyes):F1} m"); }
        if (MantisProject.Blade.Called.Of(g) is { Ticks: 0 or MantisProject.Blade.Called.Lands_ } out_) Console.WriteLine($"{g.Tick} {out_.Who} {(out_.Ticks == 0 ? "comes out" : out_.Met ? "strikes" : "misses")}, {out_.Foe?.ToString()}");
        if (h.SinceParry < parry && h.SinceParry < 5) Console.WriteLine($"{g.Tick} parry {who}"); if (h.SinceBlock < block && h.SinceBlock < 5) Console.WriteLine($"{g.Tick} block {who}"); if (h.SinceHurt < hurt && h.SinceHurt < 5) Console.WriteLine($"{g.Tick} hurt {who}"); (parry, block) = (h.SinceParry, h.SinceBlock); hurt = h.SinceHurt;
        foreach (var (key, now) in g.Facts) if (facts.GetValueOrDefault(key) != now) { facts[key] = now; if (now.Length < 12) Console.WriteLine($"{g.Tick} {key} is {now}"); }
        foreach (var foe in g.Foes) { string sign = MantisProject.Blade.Raised.On(g, foe) > .9f ? $"minds the light: {foe.Minds}, {foe}"[..Math.Min(60, $"minds the light: {foe.Minds}, {foe}".Length)].Split(' ', 5)[..4].Aggregate((a, b) => a + " " + b) : foe switch { MantisProject.Pass.Guest { Has: not "" } warm => $"holds a {warm.Has}", MantisProject.Great.Nurse { Open: true } => "tears at herself", MantisProject.Great.Nurse nurse when nurse.Roots_.Any(r => r.Burnt && r.Mood == MantisProject.Great.Creeps.Withers) => "a root burns", MantisProject.Yokai.Spirit { Mood: MantisProject.Yokai.SpiritMood.Swallow } => "swallows", MantisProject.Blade.Straggler { Longs: true } => "draws the long one", MantisProject.Blade.Asker { Feints: true } => "only shows a blow", MantisProject.Yokai.WetWoman { Mood: MantisProject.Yokai.Wets.Sweeps } => "gathers her hair", MantisProject.Tale.Round.Shade { Who.Act: "wide" } => "opens wide", _ => foe.Marks is { } marks ? $"paints the ground, {marks.Tone}, {(marks.Leave(g.Hunter.Feet).Out < .3f ? "under you" : "elsewhere")}" : "" }; if (sign != signs.GetValueOrDefault(foe, "")) { signs[foe] = sign; if (sign != "") Console.WriteLine($"{g.Tick} {foe.GetType().Name} {sign}"); } }
        foreach (var foe in g.Foes) { bool comes = foe.Here && foe.Soon >= 0; if (comes && begun.Add(foe)) Console.WriteLine($"{g.Tick} winds up {foe.GetType().Name}, lands in {foe.Soon}"); else if (!comes) begun.Remove(foe); if (foe.Health > 0) alive.Add(foe); else if (alive.Remove(foe)) Console.WriteLine($"{g.Tick} the last cut on {(foe is MantisProject.Tale.Round.Shade shade ? $"Shade, {shade.Who.Kind}" : foe.GetType().Name)}, {Exact.Far(foe.Feet, h.Feet):F1} m"); }
    }
    Console.WriteLine($"until {g.Tick}, {g.Running?.Id} {g.Chapter}"); return;
}
g.Rehearse(); using var host = new NativeHost(width, height, true, "Night Parade", "review"); string folder = Directory.CreateTempSubdirectory().FullName; int shot = 0;
int[] when = Environment.GetEnvironmentVariable("AT") is { } list ? [.. list.Split(',').Select(v => at + int.Parse(v))] : [.. Enumerable.Range(0, 8).Select(i => at - lead + i * step)];
while (shot < when.Length)
{
    if (g.Tick == at && ends && g.Foes.Where(f => f.Here).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) is { } falls) { last_ = falls; falls.Wound(1, 9999, falls.Heart, "light"); }
    g.StepCommand(Loads(Think())); if (g.Tick < when[shot] - 20) continue;
    if (g.Tick == when[0] - 20) { for (int i = 0; i < 25; i++) { g.DrawFrame(true, 16 / 9f, 0, 1); Thread.Sleep(80); } host.ResetHistory(); }
    host.Draw(g.DrawFrame(true, 16 / 9f, 0, 1), g.Tick == when[shot] ? Path.Combine(folder, $"{shot++}.png") : null);
}
Console.WriteLine(folder);
