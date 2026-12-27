#!/usr/bin/env dotnet
// Grow the shared surfaces of the game from numbers: cloth from its threads, wood from its rings, stone from its beds and cracks. No photographs, no scans.
// Usage: dotnet run samples/NightParade/Art/foundry/foundry.cs -- NAME...            make these where they are missing or older than their recipe. Without names all of them.
//                                                                                Art/recipes.cs does it by itself for all that the game names.
//        dotnet run samples/NightParade/Art/foundry/foundry.cs -- look OUT.png NAME...   a quick picture in raking light: twice as near, once the tile, and four tiles from afar
// Each surface has two pictures in made/: NAME-color (sRGB, height in alpha) and NAME-facts (slope right and up, roughness, light that reaches it). They stay out of Git.
// All of them take about four minutes once. With MANTIS_FOUNDRY_CACHE=DIR they are taken from there, or put there for the next checkout.
// The recipes are in the files beside this one: wood.cs, earth.cs, reed.cs, wares.cs, cloth.cs, metal.cs, hide.cs, and one for each piece that needs surfaces of its own.
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:property ExperimentalFileBasedProgramEnableIncludeDirective=true
#:include core.cs
#:include cloth.cs
#:include wood.cs
#:include earth.cs
#:include reed.cs
#:include wares.cs
#:include metal.cs
#:include hide.cs
#:include island.cs
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string here = Path.GetDirectoryName(Here())!, made = Path.Combine(here, "made"); Directory.CreateDirectory(made);
var all = new List<Recipe>(); all.AddRange(ClothWorks.All); all.AddRange(WoodWorks.All); all.AddRange(EarthWorks.All); all.AddRange(ReedWorks.All); all.AddRange(WareWorks.All); all.AddRange(MetalWorks.All); all.AddRange(HideWorks.All); all.AddRange(IslandWorks.All);
if (args is ["look", ..])
{
    var sheets = args[2..].Select(name => { var watch = System.Diagnostics.Stopwatch.StartNew(); var r = all.Single(r => r.Name == name); var m = r.Pour(); Console.WriteLine($"{name}: {watch.Elapsed.TotalSeconds:0.0} s, {m.Report()}"); return Easel.Look(m); }).ToList();
    Easel.Save(args[1], sheets); return;
}
// Two at a time: each recipe already uses every core, but its writing does not.
if (args.Length > 0) all.RemoveAll(r => !args.Contains(r.Name));
Parallel.ForEach(all, new ParallelOptions { MaxDegreeOfParallelism = 2 }, r =>
{
    // The core and the file that holds the recipe decide whether it has to be poured again.
    string sum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(here, "core.cs")) + File.ReadAllText(Path.Combine(here, r.File)))))[..16], mark = Path.Combine(made, r.Name + ".sum");
    if (File.Exists(mark) && File.ReadAllText(mark) == sum) return;
    string[] parts = ["color", "facts"]; string? store = Environment.GetEnvironmentVariable("MANTIS_FOUNDRY_CACHE"); string To(string part) => Path.Combine(made, $"{r.Name}-{part}.png"); string Stored(string part) => Path.Combine(store!, $"{r.Name}-{sum}-{part}.png");
    if (store is { Length: > 0 } && parts.All(p => File.Exists(Stored(p)))) { foreach (string p in parts) File.Copy(Stored(p), To(p), true); File.WriteAllText(mark, sum); return; }
    var m = r.Pour(); m.Write(Path.Combine(made, r.Name)); File.WriteAllText(mark, sum);
    if (store is { Length: > 0 }) { Directory.CreateDirectory(store); foreach (string p in parts) { string half = Stored(p) + "." + Environment.ProcessId; File.Copy(To(p), half, true); File.Move(half, Stored(p), true); } } Console.WriteLine($"poured {r.Name}");
});
// All that houses are made of on one picture: Homes/Sheet.cs has the same names in the same order.
string[] names = ["clay", "lime", "loam", "granite", "fieldstone", "ash", "thatch", "reedends", "tatami", "mat", "washi", "tile", "lacquer", "castiron", "glaze", "stoneware", "cedar", "hinoki", "smoked", "floor", "bamboo", "straw", "canvas", "rope", "steel", "brass", "rust", "paint", "drywall"];
if (names.All(n => !all.Any(r => r.Name == n) || File.Exists(Path.Combine(made, n + ".sum"))))
{
    string sum = string.Concat(names.Select(n => all.Any(r => r.Name == n) ? File.ReadAllText(Path.Combine(made, n + ".sum")) : "-")) + "3", mark = Path.Combine(made, "sheet.sum");
    if (!File.Exists(mark) || File.ReadAllText(mark) != sum)
    {
        foreach (string kind in (string[])["color", "facts"]) Png.Write(Path.Combine(made, $"sheet-{kind}.png"), Easel.Sheet([.. names.Select(n => all.Any(r => r.Name == n) ? Path.Combine(made, $"{n}-{kind}.png") : null)], kind == "color"), Easel.Cell * 8, Easel.Cell * 3, 4);
        File.WriteAllText(mark, sum);
    }
}
// One scene for each surface: a small square that carries the material, so that `mantis prepare` compresses the pictures.
var square = new byte[108]; Buffer.BlockCopy((float[])[0, 0, 0, .01f, 0, 0, 0, .01f, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1], 0, square, 0, 96);
foreach (string name in all.Select(r => r.Name).Append("sheet"))
{
    var images = new JsonArray(); foreach (string k in (string[])["color", "facts"]) images.Add(new JsonObject { ["uri"] = $"{name}-{k}.png" });
    var scene = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(0) }), ["nodes"] = new JsonArray(new JsonObject { ["mesh"] = 0, ["name"] = name }),
        ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = 96, ["uri"] = "data:application/octet-stream;base64," + Convert.ToBase64String(square, 0, 96) }), ["bufferViews"] = new JsonArray(new JsonObject { ["buffer"] = 0, ["byteLength"] = 96 }),
        ["accessors"] = new JsonArray(new JsonObject { ["bufferView"] = 0, ["componentType"] = 5126, ["count"] = 3, ["type"] = "VEC3", ["min"] = new JsonArray(0, 0, 0), ["max"] = new JsonArray(.01, .01, 0) }, new JsonObject { ["bufferView"] = 0, ["byteOffset"] = 36, ["componentType"] = 5126, ["count"] = 3, ["type"] = "VEC3" }, new JsonObject { ["bufferView"] = 0, ["byteOffset"] = 72, ["componentType"] = 5126, ["count"] = 3, ["type"] = "VEC2" }),
        ["meshes"] = new JsonArray(new JsonObject { ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2 }, ["material"] = 0 }) }),
        ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }), ["images"] = images,
        ["textures"] = new JsonArray([.. Enumerable.Range(0, 2).Select(i => (JsonNode)new JsonObject { ["sampler"] = 0, ["source"] = i })]),
        ["materials"] = new JsonArray(new JsonObject { ["name"] = name, ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = new JsonObject { ["index"] = 0 }, ["metallicRoughnessTexture"] = new JsonObject { ["index"] = 1 } } }),
    };
    string file = Path.Combine(made, name + ".gltf"), text = scene.ToJsonString(); if (!File.Exists(file) || File.ReadAllText(file) != text) File.WriteAllText(file, text);
}

static string Here([CallerFilePath] string path = "") => path;
