#!/usr/bin/env dotnet
// List the moments of the recorded run: phases, visits, what the creature does to whom, and thunder. Usage: dotnet run -c Release samples/Hush/Art/scenes.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using MantisProject;

var game = new ProjectGame();
game.Reset();
string was = "";
float flash = 0;
var modes = new Dictionary<string, Mode>();
foreach (var input in game.CommandReplay.Inputs)
{
    game.StepCommand(input.Input);
    string now = $"{game.Phase}, visit {game.Wave + 1}{(game.Deed == Deed.None ? "" : $", {game.Deed} {game.Victim?.Who.Title}")}";
    if (now != was) Console.WriteLine($"{game.Tick} {was = now}");
    foreach (var man in game.Men)
        if (modes.GetValueOrDefault(man.Who.Name) != man.Mode)
        {
            modes[man.Who.Name] = man.Mode;
            if (man.Mode is Mode.Hunt or Mode.Flee or Mode.Cower or Mode.Stagger or Mode.Gone) Console.WriteLine($"{game.Tick}   {man.Who.Title}: {man.Mode}");
        }
    if (game.Storm.Flash > .5f && flash <= .5f) Console.WriteLine($"{game.Tick}   lightning");
    flash = game.Storm.Flash;
}
Console.WriteLine($"{game.Tick} end");
