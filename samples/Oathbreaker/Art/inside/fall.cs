#!/usr/bin/env dotnet
// Let six pillars of the great hall fall with nobody in it, and keep how the rubble comes to rest, for a game that starts after the dawn.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/inside/fall.cs
//   Run Art/recipes.cs before and after it. Again whenever the hall's stones or Inside/Ruin.cs have changed.
#:project ../../Game.csproj
#:property PublishAot=false
using System.Runtime.CompilerServices;
using MantisProject;

Ruin.Bake(Path.Combine(Path.GetDirectoryName(Here())!, "fallen.kit"));
static string Here([CallerFilePath] string path = "") => path;
