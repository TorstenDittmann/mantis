#!/usr/bin/env dotnet
// The second rabbit of snow in the house of the fishers, played with nothing but the mark and the line, at every hour at which one can come in. See Homes/TwoHares.cs.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hares.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics; using MantisProject; using Mantis.Game;
int bad = 0; void Is(string what, bool good) { if (!good) bad++; Console.WriteLine($"   {(good ? "ok  " : "BAD ")}{what}"); }
ProjectGame New(string stage) { var g = new ProjectGame { Staged = stage, Output = new(160, 90) }; g.Reset(); for (int i = 0; i < 600 && g.Stage == Stage.Title; i++) g.StepCommand(i == 40 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); foreach (string f in (string[])["hunt.ape=killed", "ape.terms=1", "hunt.wake=none", "hunt.home=none", "hunt.mill=killed", "mill.terms=1", "mill.paid=1", "hunt.night=none"]) { var p = f.Split('='); g.Facts[p[0]] = p[1]; } g.Chapter = Chapter.Free; g.Noticed = []; return g; }
void Use(ProjectGame g, string id) { Handle? h = null; for (int i = 0; i < 300 && h == null; i++) { g.StepCommand(default); h = g.Noticed!.FirstOrDefault(x => x.Id == id); } Is($"{id} \"{h?.Text}\"" + (h == null ? " near: " + string.Join(" ", g.Noticed!.Select(x => x.Id).Distinct()) : ""), h != null); h?.Use(g); }
string voice = "", last = ""; void Run(ProjectGame g, int ticks, Func<bool>? until = null, Follower? by = null) { string line = ""; for (int i = 0; i < ticks && until?.Invoke() != true; i++) { g.StepCommand(by?.Think() ?? default); if (g.Voice != voice && (voice = g.Voice) != "") Console.WriteLine($"      {g.Tick / 60.0,6:0.0} s says {voice}"); if (g.Line != line && (line = g.Line) != "") Console.WriteLine($"      {g.Tick / 60.0,6:0.0} s tells {line}"); if (by != null && by.Now != last) Console.WriteLine($"      {g.Tick / 60.0,6:0.0} s goal {last = by.Now}"); } }
foreach (string at in (string[])["hares@10", "hares@13.5", "hares@22"])
{
    Console.WriteLine($"-- {at}: from the first word to the end"); var g = New(at); g.Facts.Remove("hares.look"); Run(g, 200); Is("she says that it is alone", g.Fact("hares.look") == "1"); Use(g, "hares.child"); Is("asked", g.Fact("hares") == "asked"); int charms = g.Charms; var p = new Follower(g, 1); long from = g.Tick;
    Run(g, 60 * 150, () => g.Fact("hares") == "kept", p); Is($"both are there after {(g.Tick - from) / 60} s, {p.Faults.Count} faults {string.Join("; ", p.Faults)}", g.Fact("hares") == "kept"); Run(g, 1200); Is(at.EndsWith("22") || at.EndsWith("13.5") ? "a charm" : "no charm while he is on the ice", g.Charms == charms + (at.EndsWith("@10") ? 0 : 1)); Use(g, "hares.child"); Run(g, 300);
    if (at.EndsWith("@10")) { g.Hour = 12.6f; Run(g, 900); Is("he sees it when he comes home", g.Charms == charms + 1); }
}
{
    Console.WriteLine("-- in the evening, when nobody is at home"); var g = New("hares@17"); Use(g, "hares.touch"); Is("asked", g.Fact("hares") == "asked"); var p = new Follower(g, 2); Run(g, 60 * 150, () => g.Fact("hares") == "wet", p); Is($"it is water, {p.Faults.Count} faults", g.Fact("hares") == "wet"); Is("nobody is there", !g.Noticed!.Any(h => h.Id == "hares.child"));
    var b = New("hares:wet@13"); Run(b, 1500); Is("she makes it again while one looks", b.Fact("hares") == "kept"); var a = New("hares:wet:door@13"); Run(a, 60); Is("and also while nobody looks", a.Fact("hares") == "kept" && a.Fact("hares.new") == "1"); a.Hunter.Feet = a.Hunter.FeetBefore = MantisProject.Pass.Yunomori.Fishers.At.On(.6f, .6f, .9f); Run(a, 1300); Is("then she says it", a.Fact("hares.new") == "" && a.Fact("hares.thanks") == "1");
}
{ Console.WriteLine("-- snow in the hand"); var g = New("hares:snow@10"); Run(g, 60 * 95); Is("it runs through the fingers", g.Fact("hares") == "asked"); Console.WriteLine("-- the winter has gone"); g = New("hares:kept:killed@13"); Use(g, "hares.water"); Run(g, 200); Use(g, "hares.child"); Run(g, 200); }
Console.WriteLine($"{bad} bad"); return bad;
