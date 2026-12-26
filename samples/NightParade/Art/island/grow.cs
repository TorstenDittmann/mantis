#!/usr/bin/env dotnet
// Grow the surfaces and the leaf cards of the island from numbers. No photographs, no scans.
// Usage: dotnet run samples/NightParade/Art/island/grow.cs -- NAME...             make these in made/, or all of them
//        dotnet run samples/NightParade/Art/island/grow.cs -- look OUT.png NAME...  a quick picture: twice as near, the whole tile, four tiles from afar
#:property PublishAot=false
#:property ExperimentalFileBasedProgramEnableIncludeDirective=true
#:include core.cs
#:include strokes.cs
#:include forest.cs
#:include leaves.cs
#:include boughs.cs
#:include needles.cs
#:include cedars.cs
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

string here = Path.GetDirectoryName(Here())!, made = Path.Combine(here, "made"); Directory.CreateDirectory(made);
// The shader of the ground takes the slope of these from their height.
string[] flat = ["litter", "moss", "shingle"];
bool look = args is ["look", ..]; string[] names = look ? args[2..] : args;
if (look) { Easel.Save(args[1], [.. ForestWorks.All.Where(r => names.Contains(r.Name)).Select(r => { var w = System.Diagnostics.Stopwatch.StartNew(); var m = r.Pour(); Console.WriteLine($"{r.Name}: {w.Elapsed.TotalSeconds:0.0} s, {m.Report()}"); return Easel.Look(m); })]); return; }
foreach (var r in ForestWorks.All.Where(r => names.Length == 0 || names.Contains(r.Name))) { r.Pour().Write(Path.Combine(made, r.Name), !flat.Contains(r.Name)); Console.WriteLine(r.Name); }
if (names.Length == 0 || names.Contains("leaves")) { Leaves.Write(Path.Combine(made, "leaves")); Console.WriteLine("leaves"); }
if (names.Length == 0 || names.Contains("boughs")) { Boughs.Write(Path.Combine(made, "boughs")); Console.WriteLine("boughs"); }
if (names.Length == 0 || names.Contains("cedars")) { Cedars.Write(Path.Combine(made, "cedars")); Console.WriteLine("cedars"); }
if (names.Length == 0 || names.Contains("needles")) { Needles.Write(Path.Combine(made, "needles")); Console.WriteLine("needles"); }
// One small scene for each, so that `mantis prepare` compresses the pictures.
foreach (string name in ForestWorks.All.Select(r => r.Name).Append("leaves").Append("boughs").Append("needles").Append("cedars"))
{
    bool cut = name is "leaves" or "boughs" or "needles" or "cedars"; var square = new byte[96]; Buffer.BlockCopy((float[])[0, 0, 0, .01f, 0, 0, 0, .01f, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1], 0, square, 0, 96);
    var pbr = new JsonObject { ["baseColorTexture"] = new JsonObject { ["index"] = 0 } }; if (!flat.Contains(name)) pbr["metallicRoughnessTexture"] = new JsonObject { ["index"] = 1 }; var material = new JsonObject { ["name"] = name, ["pbrMetallicRoughness"] = pbr };
    if (cut) { material["alphaMode"] = "MASK"; material["alphaCutoff"] = .4; material["doubleSided"] = true; material["normalTexture"] = new JsonObject { ["index"] = 2 }; material["occlusionTexture"] = new JsonObject { ["index"] = 1 }; }
    string[] parts = cut ? ["color", "facts", "normal"] : flat.Contains(name) ? ["color"] : ["color", "facts"];
    var scene = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(0) }), ["nodes"] = new JsonArray(new JsonObject { ["mesh"] = 0, ["name"] = name }),
        ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = 96, ["uri"] = "data:application/octet-stream;base64," + Convert.ToBase64String(square) }), ["bufferViews"] = new JsonArray(new JsonObject { ["buffer"] = 0, ["byteLength"] = 96 }),
        ["accessors"] = new JsonArray(new JsonObject { ["bufferView"] = 0, ["componentType"] = 5126, ["count"] = 3, ["type"] = "VEC3", ["min"] = new JsonArray(0, 0, 0), ["max"] = new JsonArray(.01, .01, 0) }, new JsonObject { ["bufferView"] = 0, ["byteOffset"] = 36, ["componentType"] = 5126, ["count"] = 3, ["type"] = "VEC3" }, new JsonObject { ["bufferView"] = 0, ["byteOffset"] = 72, ["componentType"] = 5126, ["count"] = 3, ["type"] = "VEC2" }),
        ["meshes"] = new JsonArray(new JsonObject { ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2 }, ["material"] = 0 }) }),
        ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = cut ? 33071 : 10497, ["wrapT"] = cut ? 33071 : 10497 }), ["images"] = new JsonArray([.. parts.Select(p => (JsonNode)new JsonObject { ["uri"] = $"{name}-{p}.png" })]),
        ["textures"] = new JsonArray([.. parts.Select((_, i) => (JsonNode)new JsonObject { ["sampler"] = 0, ["source"] = i })]), ["materials"] = new JsonArray(material),
    };
    File.WriteAllText(Path.Combine(made, name + ".gltf"), scene.ToJsonString());
}

static string Here([CallerFilePath] string path = "") => path;
