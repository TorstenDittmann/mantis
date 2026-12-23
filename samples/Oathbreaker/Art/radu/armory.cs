#!/usr/bin/env dotnet
// Forge Radu Corvane, the lord of the castle: the knight's limbs in black steel under the feathers, mask and crown of a raven.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/radu/armory.cs -- [--only mask,trunk,wings,limbs,sabre] [--quick]
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include ../knight/Smith.cs
#:include ../knight/Harness.cs
#:include ../knight/Flesh.cs
#:include ../knight/Baker.cs
#:include Lord.cs
#:include ../../Body/Rig.cs
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!;
string? Option(string name) => args.SkipWhile(a => a != name).Skip(1).FirstOrDefault();
var only = Option("--only")?.Split(',');
var smith = new Smith();
(string Name, Action<Smith> Forge)[] models = [("mask", Lord.Mask), ("trunk", Lord.Trunk), ("wings", Lord.Wings), ("limbs", Lord.Limbs), ("sabre", Lord.Sabre)];
foreach (var (name, forge) in models) { forge(smith); smith.Save(here, name, Option("--render"), only == null || only.Contains(name)); }
smith.Wait();
Baker.Bake(here, "radu", [.. models.Select(m => m.Name)], smith, args.Contains("--quick") ? 10 : 64, Lord.Build, .034f);

static string Here([CallerFilePath] string path = "") => path;
