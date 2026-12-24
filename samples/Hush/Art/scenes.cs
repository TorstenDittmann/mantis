#!/usr/bin/env dotnet
// List the moments of the recorded run: phases, moods, hiding, doors that break, thunder. Usage: dotnet run -c Release samples/Hush/Art/scenes.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using MantisProject;

var game = new ProjectGame();
game.Reset();
string was = "";
int broken = 0, closet = -1;
float flash = 0;
foreach (var input in game.CommandReplay.Inputs)
{
    game.StepCommand(input.Input);
    string now = game.Phase.ToString();
    if (now != was) Console.WriteLine($"{game.Tick} {was = now}");
    if (game.Closet != closet) Console.WriteLine($"{game.Tick} closet {closet = game.Closet}");
    if (game.Doors.Count(d => d.Broken) is var b && b != broken) Console.WriteLine($"{game.Tick} doors broken {broken = b}");
    if (game.Storm.Flash > .5f && flash <= .5f) Console.WriteLine($"{game.Tick} flash");
    flash = game.Storm.Flash;
}
Console.WriteLine($"{game.Tick} end");
