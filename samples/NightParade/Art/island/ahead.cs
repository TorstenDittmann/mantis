#!/usr/bin/env dotnet
// Compute the heights and the trees of the whole island once, so that nobody waits for them. prepare.sh runs it when the island has changed.
// Usage: dotnet run -c Release --file samples/NightParade/Art/island/ahead.cs -- OUT
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=ahead
using MantisProject.Island;

string to = args[0]; Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))!); int trees;
using (var file = File.Create(to + ".new")) trees = Ahead.Write(file);
File.Move(to + ".new", to, true); Console.WriteLine($"{trees} trees and boulders, {new FileInfo(to).Length / 1024} KB");
// The skin of the hall of roots takes as long, so it lies beside the island.
string roots = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(to))!, "island-roots.ahead"); using (var file = File.Create(roots + ".new")) MantisProject.Pass.RootsAhead.Write(file);
File.Move(roots + ".new", roots, true); Console.WriteLine($"the hall of roots, {new FileInfo(roots).Length / 1024} KB");
