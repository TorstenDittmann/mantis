#!/usr/bin/env dotnet
// The light tower of Amagaura, climbed and lit by hand. See Homes/LightTower.cs. Usage: dotnet run -c Release --file samples/NightParade/Art/tower.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics; using MantisProject; using MantisProject.Homes; using Mantis.Game;
int bad = 0; void Is(string what, bool good) { if (!good) bad++; Console.WriteLine($"   {(good ? "ok  " : "BAD ")}{what}"); }
ProjectGame New(string stage) { Console.WriteLine("-- " + stage); var g = new ProjectGame { Staged = stage, Output = new(160, 90) }; g.Reset(); for (int i = 0; i < 600 && g.Stage == Stage.Title; i++) g.StepCommand(i == 40 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default); foreach (string f in (string[])["hunt.ape=killed", "ape.terms=1", "hunt.wake=none", "hunt.home=none", "hunt.night=none", "hunt.seat=still"]) { var p = f.Split('='); g.Facts[p[0]] = p[1]; } g.Chapter = Chapter.Free; g.Noticed = []; for (int i = 0; i < 20; i++) g.StepCommand(default); return g; }
string said = ""; void Step(ProjectGame g, PlayerCommand c = default) { g.StepCommand(c); if (g.Line is { } l && l.ToString() != said) { said = l.ToString()!; Console.WriteLine($"      {g.Tick / 60}s {said}"); } }
void Face(ProjectGame g, Vector3 at, double most = 9) { var to = at - g.Hunter.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - g.Hunter.Yaw, 2 * Math.PI), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - g.Hunter.Pitch; g.Hunter.Yaw += Math.Clamp(yaw, -most, most); g.Hunter.Pitch += Math.Clamp(pitch, -most, most); }
bool Press(ProjectGame g, string id)
{
    for (int i = 0; i < 500; i++) { if (g.Noticed!.FirstOrDefault(h => h.Id == id) is not { } it) { Step(g); continue; } Face(g, it.At); Step(g); if (g.Offer?.Id == id) { Step(g, new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact)); Step(g); return true; } var d = it.At - g.Hunter.Feet; var o = g.Hunter.Feet - Harbour.LampAt; var a = it.At - Harbour.LampAt; double turn = Math.IEEERemainder(Math.Atan2(a.X, a.Z) - Math.Atan2(o.X, o.Z), 2 * Math.PI); if (LightTower.Above(g) && Math.Abs(turn) > .6) { var side = Vector3.Normalize(new Vector3(o.Z, 0, -o.X)) * Math.Sign(turn) - .02f * new Vector3(o.X, 0, o.Z); g.Hunter.Pitch = 0; Face(g, g.Hunter.Eyes + side); g.Hunter.Pitch = 0; Step(g, new(MoveY: 1)); continue; } if (d.X * d.X + d.Z * d.Z > .8f) Step(g, new(MoveY: 1)); }
    if (bad++ > 25) Environment.Exit(1); Is($"{id} is offered (sees {string.Join(" ", g.Noticed!.Select(h => h.Id))}, stands {g.Hunter.Feet}, offer {g.Offer?.Id})", false); return false;
}
string Asks(ProjectGame g) => LightTower.Next(g, "tower") is { } n ? $"{n.Do} {Vector3.Distance(n.At, g.Hunter.Feet):0.0} m" : "nothing";
void Up(ProjectGame g) { Press(g, "tower.climb"); int t = 0; float high = g.Hunter.Feet.Y; for (; t < 60 * 40 && g.Hunter.Seated; t++) Step(g, new(MoveY: 1)); for (int i = 0; i < 90; i++) Step(g); Is($"up in {t / 60f:0.0} s and {g.Hunter.Feet.Y - high:0.0} m, stands", LightTower.Above(g) && !g.Hunter.Seated); }
void Down(ProjectGame g) { Press(g, "tower.down"); int t = 0; for (; t < 60 * 40 && g.Hunter.Seated; t++) Step(g, new(MoveY: -1)); for (int i = 0; i < 60; i++) Step(g); Is($"down in {t / 60f:0.0} s", !LightTower.Above(g) && !g.Hunter.Seated); }
{
    var g = New("tower:foot@14"); Up(g);
    // One walks once round the gallery and never falls.
    float deck = g.Hunter.Feet.Y; var from = g.Hunter.Feet; float far = 0; for (int i = 0; i < 60 * 50; i++) { var lamp = Harbour.LampAt; var o = g.Hunter.Feet - lamp; Face(g, g.Hunter.Eyes + new Vector3(o.Z, 0, -o.X)); Step(g, new(MoveY: .6f, MoveX: MathF.Sin(i * .02f) * .9f)); far = MathF.Max(far, Vector3.Distance(from, g.Hunter.Feet)); if (g.Hunter.Feet.Y < deck - .5f) break; } Is($"round the gallery, {far:0.0} m to the other side, never below the boards ({g.Hunter.Feet.Y - deck:0.00})", far > 3.5f && g.Hunter.Feet.Y > deck - .5f);
    foreach (string id in (string[])["fireflies", "umbrellas"]) { for (int i = 0; i < 100; i++) { Face(g, MantisProject.Island.Isle.Of(id).At); Step(g); } Is($"{id} is on the map", g.Fact("told." + id) != "" || g.Fact("seen." + id) != ""); }
    for (int i = 0; i < 100; i++) { Face(g, MantisProject.Coast.DryStep.Middle); Step(g); } Is("the rock in the bay", g.Fact("tower.rock") != ""); Press(g, "tower.list"); Is("no light to hold by day", !g.Noticed!.Any(h => h.Id is "tower.shutter" or "tower.strike")); Down(g);
}
{
    var g = New("tower:dark@19.5"); Is($"the lamp is dark, asks {Asks(g)}, runs {g.Running} {g.Rival} {g.Chapter} done {MantisProject.Coast.Lend.Done(g)} night {MantisProject.Coast.Lend.Night(g)} jar {g.Fact("tower.jar")} n {g.Fact("tower.nights")} h {g.Hour}", Harbour.Lit(g) == 0); Press(g, "tower.jar"); Console.WriteLine($"      asks {Asks(g)}"); Up(g); Console.WriteLine($"      asks {Asks(g)}"); Press(g, "tower.pour"); for (int i = 0; i < 150; i++) Step(g);
    int blown = 0; for (int i = 0; i < 40 && Harbour.Lit(g) == 0; i++) { if (i > 1) for (int k = 0; k < 400 && !LightTower.Still(g); k++) Step(g); else blown++; Press(g, "tower.strike"); for (int k = 0; k < 20; k++) Step(g); } Is($"it burns, asks {Asks(g)}", Harbour.Lit(g) > .9f);
    Press(g, "tower.shutter"); Is("holds", LightTower.Holds(g)); int t = 0, heads = 0, hidden = 0; for (; t < 60 * 400 && !LightTower.Led(g); t++) { if (LightTower.Out(g)) { var at = LightTower.HeadAt(g) ?? LightTower.Lead(g); if (LightTower.HeadAt(g) is { } head) { heads++; if (LightTower.Hidden(head)) hidden++; } Face(g, at, .02); } Step(g); if (t % 900 == 0) Console.WriteLine($"      {t / 60} s boat {LightTower.BoatAt(g):0} light {LightTower.SpotAt(g):0} head {LightTower.HeadAt(g):0} asks {Asks(g)}"); }
    Is($"the boat is home after {t / 60} s, {heads / 60} s of them with a head", LightTower.Led(g)); Is($"no head stands behind the rocks of the birds ({hidden / 60f:0.0} s)", hidden == 0); for (int i = 0; i < 200; i++) Step(g); Step(g, new(MoveY: -1)); Step(g, new(MoveY: -1)); Is("lets go", !LightTower.Holds(g) && !g.Hunter.Seated); Down(g);
    g.Hour = 7; for (int i = 0; i < 30; i++) Step(g); Press(g, "tower.gift"); Is("oil for the lamp", g.Hunter.Lamp.Rich); int dark = 0; for (int n = 0; n < 12; n++) { g.Hour = 16.9f; Step(g); g.Hour = 17.2f; Step(g); g.Hour = 20; Step(g); if (Harbour.Lit(g) == 0) dark++; g.Hour = 3; Step(g); g.Hour = 8; Step(g); } Is($"two dark nights in twelve: {dark}", dark == 2);
}
{ var g = New("tower:dark@19.5"); g.Facts.Remove("hunt.ladle"); for (int i = 0; i < 20; i++) Step(g); Is("before the ladle nobody can light it, and nothing asks", Harbour.Lit(g) == 0 && !g.Noticed!.Any(h => h.Id == "tower.jar") && LightTower.Next(g, "tower") == null); }
// Nobody at the shutter: the boat waits, and nothing breaks.
{ var g = New("tower:lit@20"); for (int i = 0; i < 60 * 120; i++) Step(g); Is($"left alone it waits out there ({LightTower.BoatAt(g):0})", LightTower.Out(g) && !LightTower.Led(g)); }
Console.WriteLine($"{bad} bad"); return bad;
