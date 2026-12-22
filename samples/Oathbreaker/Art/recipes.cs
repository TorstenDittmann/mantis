#!/usr/bin/env dotnet
// Join Art/recipes/*.json into Art/prepare.json, so that every part of the game keeps its own recipe.
// Usage: dotnet run samples/Oathbreaker/Art/recipes.cs
#:property PublishAot=false
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

var here = Path.GetDirectoryName(Here())!;
var whole = new JsonObject();
foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json").Order(StringComparer.Ordinal))
    foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(file))!.AsObject().ToArray())
    {
        if (value is not JsonObject entries) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}' must be an object.");
        var target = whole[section] as JsonObject; if (target == null) whole[section] = target = [];
        foreach (var (name, entry) in entries)
            if (!target.TryAdd(name, entry?.DeepClone())) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}.{name}' is already taken.");
    }
// Packed geometry has a reader of its own in the game and needs no preparation.
string kits = Path.Combine(here, "..", "Assets", "Kits"); Directory.CreateDirectory(kits);
foreach (string kit in Directory.GetFiles(here, "*.kit", SearchOption.AllDirectories)) File.Copy(kit, Path.Combine(kits, Path.GetFileName(kit)), true);
whole["license"] = "Original models, sounds and surface functions by the Mantis authors, MIT";
File.WriteAllText(Path.Combine(here, "prepare.json"), whole.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");

static string Here([CallerFilePath] string path = "") => path;
