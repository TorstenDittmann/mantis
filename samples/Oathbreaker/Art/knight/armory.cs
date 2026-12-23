#!/usr/bin/env dotnet
// Forge the knight of Oathbreaker. Every plate is a Sculta sheet of steel with a real thickness, laid over one anatomy.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/knight/armory.cs -- [--only helm,torso,arm,leg,arms] [--render DIR] [--quick]
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include Smith.cs
#:include Helm.cs
#:include Harness.cs
#:include Arms.cs
#:include Flesh.cs
#:include Baker.cs
#:include Brawn.cs
#:include Worn.cs
#:include ../foes/Ruin.cs
#:include ../../Body/Rig.cs
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!;
string? Option(string name) => args.SkipWhile(a => a != name).Skip(1).FirstOrDefault();
var only = Option("--only")?.Split(','); string? render = Option("--render");
var smith = new Smith();
(string Name, Action<Smith> Forge)[] models = [("helm", Helm.Forge), ("torso", Harness.Trunk), ("arm", Harness.Arm), ("leg", Harness.Leg), ("arms", Arms.Forge)];
foreach (var (name, forge) in models) { forge(smith); smith.Save(here, name, render, only == null || only.Contains(name)); }
smith.Wait();
Brawn.Bands(smith); Baker.Bake(here, "knight", [.. models.Select(m => m.Name)], smith, args.Contains("--quick") ? 10 : 64, ruin: parts => Worn.Wear(Brawn.Grow(parts, smith)));

static string Here([CallerFilePath] string path = "") => path;
