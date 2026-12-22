#!/usr/bin/env dotnet
// Forge the three fallen brothers. Their plate comes from the knight's own workshop, so this tool borrows it, and then ruins it.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/foes/brothers.cs -- [--quick] [--helm] [NAME...]   Names: ilie, matei, toma
// --helm forges the head and the weapon only, which is enough to judge them.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include ../knight/Smith.cs
#:include ../knight/Helm.cs
#:include ../knight/Harness.cs
#:include ../knight/Arms.cs
#:include ../knight/Flesh.cs
#:include ../knight/Baker.cs
#:include ../../Body/Rig.cs
#:include Ruin.cs
#:include Keepsakes.cs
#:include Fallen.cs
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!; var names = args.Where(a => !a.StartsWith('-')).ToArray(); int rays = args.Contains("--quick") ? 10 : 48;
// The trunk, the arms and the legs are the same for all three until something happens to them.
string bench = Path.Combine(Path.GetTempPath(), "oathbreaker-forge"); string common = Path.Combine(bench, "common"); Directory.CreateDirectory(common);
(string Name, Action<Smith> Forge)[] body = [("torso", Harness.Trunk), ("arm", Harness.Arm), ("leg", Harness.Leg)]; string[] sources = [.. new[] { "Smith.cs", "Harness.cs" }.Select(f => File.ReadAllText(Path.Combine(here, "../knight", f)))]; string mark = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Concat(sources))));
bool fresh = File.Exists(Path.Combine(common, "mark")) && File.ReadAllText(Path.Combine(common, "mark")) == mark;
foreach (var (name, head, arms, ruin) in ((string, Action<Smith>, Action<Smith>, Func<Baker.Ruin>)[])[("ilie", Fallen.Hound, Fallen.Greatsword, Fallen.Gate), ("matei", Fallen.Kettle, Fallen.Halberd, Fallen.Tower), ("toma", Helm.Forge, Arms.Forge, Fallen.Vigil)])
{
    if (names.Length > 0 && !names.Contains(name)) continue; string folder = Path.Combine(bench, name); Directory.CreateDirectory(folder); var smith = new Smith { Tool = Path.Combine(here, "../../../../tools/sculta/node_modules/sculta-3d/bin/sculta.mjs") };
    foreach (var (part, forge) in body) { forge(smith); smith.Save(common, part, null, !fresh); }
    smith.Wait(); if (!fresh) { File.WriteAllText(Path.Combine(common, "mark"), mark); fresh = true; }
    foreach (var (part, _) in body) File.Copy(Path.Combine(common, part + ".glb"), Path.Combine(folder, part + ".glb"), true);
    head(smith); smith.Save(folder, "helm", null); arms(smith); smith.Save(folder, "arms", null); smith.Wait();
    if (!args.Contains("--helm"))
    {
        // The plates are finished, so what hangs on them can be laid on.
        Console.WriteLine($"{name}: relics"); if (name == "ilie") Keepsakes.Gate(smith, new(folder, "helm", "torso", "arm", "leg")); else if (name == "matei") { Keepsakes.Tower(smith, new(folder, "helm", "torso", "arm", "leg"), phi => Fallen.Brim(phi)); Keepsakes.Pole(smith); } else Keepsakes.Office(smith, new(folder, "helm", "torso", "arm"));
        smith.Save(folder, "relics", null); smith.Wait();
    }
    string[] all = args.Contains("--helm") ? ["helm", "arms"] : ["helm", "torso", "arm", "leg", "arms", "relics"]; var damage = ruin(); Baker.Bake(folder, name, all, smith, rays, ruin: parts => Baker.Break(parts, damage), dense: .26f, dark: Baker.Dark);
    // Torn edges hold on to their small triangles, so the model for the other side of a room is broken more roughly.
    if (!args.Contains("--helm")) { Baker.Bake(folder, name + "-rough", all, smith, 8, ruin: parts => Baker.Break(parts, damage, rough: true), dense: .5f, dark: (part, t) => Baker.Dark(part, t, 150)); File.Copy(Path.Combine(folder, name + "-rough_mid.glb"), Path.Combine(folder, name + "_mid.glb"), true); }
    foreach (string file in (string[])[name, name + "_mid", name + "_far"]) { File.Copy(Path.Combine(folder, file + ".glb"), Path.Combine(here, file + ".glb"), true); Console.WriteLine($"{file}: {new FileInfo(Path.Combine(here, file + ".glb")).Length / 1024} KB"); }
}

static string Here([CallerFilePath] string path = "") => path;
