#!/usr/bin/env dotnet
// Sculpt the vampires of Oathbreaker: clay for flesh, a loom for cloth, functions for steel, and the skin that binds them to the skeleton.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/foes/foes.cs -- [--near | --far] [NAME...]   Names: strigoi, thrall-hook, thrall-fork, thrall-torch
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Body/Rig.cs
#:include ../../Foes/Frames.cs
#:include Clay.cs
#:include Mesher.cs
#:include Kiln.cs
#:include Sheet.cs
#:include Loom.cs
#:include Body.cs
#:include Strigoi.cs
#:include Villagers.cs
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!;
var names = args.Where(a => !a.StartsWith('-')).ToArray(); bool Wanted(string name) => names.Length == 0 || names.Contains(name);
bool near = !args.Contains("--far"), far = !args.Contains("--near");
if (Wanted("strigoi")) Cast("strigoi", Strigoi.Fire);
if (Wanted("thrall-hook")) Cast("thrall-hook", Villagers.Hook);
if (Wanted("thrall-fork")) Cast("thrall-fork", Villagers.Fork);
if (Wanted("thrall-torch")) Cast("thrall-torch", Villagers.Torch);
void Cast(string name, Action<string, float, string> fire) { if (near) fire(here, name == "strigoi" ? .95f : .72f, name); if (far) fire(here, .16f, name + "_far"); }

static string Here([CallerFilePath] string path = "") => path;
