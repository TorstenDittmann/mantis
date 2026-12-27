#!/usr/bin/env dotnet
// What makes it worth to go into a house, tried by hand: the oil, the stone, the drawing and the kettle. See Homes/Reasons.cs. Usage: dotnet run -c Release --file samples/NightParade/Art/reasons.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics; using MantisProject; using MantisProject.Homes; using Mantis.Game;
int bad = 0; void Is(string what, bool good) { if (!good) bad++; Console.WriteLine($"   {(good ? "ok  " : "BAD ")}{what}"); }
ProjectGame New(string stage) { Console.WriteLine("-- " + stage); var g = new ProjectGame { Staged = stage, Output = new(160, 90) }; g.Reset(); for (int i = 0; i < 600 && g.Stage == Stage.Title; i++) g.StepCommand(i == 40 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); foreach (string f in (string[])["hunt.ape=killed", "ape.terms=1", "hunt.wake=none", "hunt.home=none", "hunt.night=none"]) { var p = f.Split('='); g.Facts[p[0]] = p[1]; } g.Chapter = Chapter.Free; g.Noticed = []; for (int i = 0; i < 20; i++) g.StepCommand(default); return g; }
void Press(ProjectGame g, string id) { if (g.Noticed!.FirstOrDefault(h => h.Id == id) is { } it) { var to = it.At - g.Hunter.Eyes; g.Hunter.Pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); g.StepCommand(default); } Is($"{id} is offered from where one stands: \"{g.Offer?.Text}\"", g.Offer?.Id == id); g.StepCommand(new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); for (int i = 0; i < 30; i++) g.StepCommand(default); Console.WriteLine($"      tells {g.Line}"); Is("and then no longer", !g.Noticed!.Any(h => h.Id == id)); }
{ var g = New("reasons:kettle@14"); g.Hunter.Health = 40; g.StepCommand(default); Press(g, "mill.kettle"); Is("nothing hurts", g.Hunter.Health >= 100); }
{ var g = New("reasons:drawing@14"); Press(g, "mill.drawing"); }
{
    var g = New("reasons:oil@14"); Press(g, "lamps.oil"); Is("rich", g.Hunter.Lamp.Rich);
    (int Burns, bool Rich) Throw() { g.Hunter.Pitch = -.6; int most = 0; for (int i = 0; i < 240; i++) { g.StepCommand(i < 30 ? new(Held: HandLamp.Key, Pressed: i == 0 ? HandLamp.Key : 0) : i == 30 ? new(Held: HandLamp.Key | PlayerButtons.Fire, Pressed: PlayerButtons.Fire) : default); most = Math.Max(most, g.Hunter.Lamp.Burns); } return (most, g.Hunter.Lamp.Rich); }
    var one = Throw(); Is($"it burns {one.Burns} ticks, and the oil is used up", one is (>= 299, false)); g.Hunter.Lamp.Take(); for (int i = 0; i < 200; i++) g.StepCommand(default); var two = Throw(); Is($"the next one {two.Burns}", two.Burns is > 140 and <= 150);
}
{
    var g = New("reasons:stone@14"); Press(g, "bath.stone"); Is("warm", Reasons.Warms(g)); 
    float Freeze(ProjectGame w) { w.Hunter.Feet = w.Hunter.FeetBefore = Ground.On(MantisProject.Island.Isle.Of("snowmen").At); for (int i = 0; i < 60 * 300; i++) { w.Hunter.Health = 100; w.StepCommand(default); } return MantisProject.Pass.Cold.Hands(w); }
    float with = Freeze(g); var h = New("reasons:stone@14"); float without = Freeze(h); Is($"hands after five minutes in the snow: {with:0.00} with it, {without:0.00} without", with < .05f && without > .2f); Freeze(g); for (int i = 0; i < 60 * 60; i++) g.StepCommand(default); Is("after ten minutes it is cold", !Reasons.Warms(g));
}
Console.WriteLine($"{bad} bad"); return bad;
