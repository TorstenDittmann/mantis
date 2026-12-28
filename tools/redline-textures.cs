#!/usr/bin/env dotnet
// dotnet run -c Release tools/redline-textures.cs [-- --check]
// Reuse the scene preparer's exact mip filter, block encoders and web compressor
// for the loose, projected surface maps used by Redline.
// Compile the two CLI encoding files under their normal assembly name for
// access to Mantis.Rendering's shared block codec tables.
#:property AssemblyName=mantis
#:property PublishAot=false
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:include ../src/Mantis.Cli/Projects/TextureEncoder.cs
#:include ../src/Mantis.Cli/Projects/TextureMips.cs
using System.Security.Cryptography;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;

const string root = "samples/Redline/";
bool check = args.Contains("--check");
const string folder = root + "Assets/Surfaces/";
const string index = root + "Assets/surfaces.txt";
if (!check) Directory.CreateDirectory(folder);
List<string> entries = [];
foreach (var name in new[] { "forest-track", "forest-normal", "ocean", "scarlet", "spray" })
{
    bool normal = name == "forest-normal", mask = name == "spray";
    string source = root + "Art/Masters/" + name + (mask ? ".png" : ".jpg");
    using var input = File.OpenRead(source);
    var image = mask ? Assets.ReadPng(input) : Assets.ReadJpeg(input);
    var role = normal ? TextureRole.Normal : TextureRole.Color;
    var format = normal ? TextureFormat.Bc5 : TextureFormat.Bc7;
    int w = image.Width, h = image.Height;
    var levels = TextureMips.Chain(image.Pixels, w, h, role, null, 4096, default, blocks: true);
    using var blocks = new MemoryStream();
    foreach (var level in levels)
        blocks.Write(TextureEncoder.Encode(format, level.Pixels, level.Width, level.Height, default));
    var sharp = levels.TakeWhile(level => Math.Max(level.Width, level.Height) > 256).Select(level => level.Pixels).ToArray();
    var texture = new PreparedTexture(w, h, role, mask ? 4 : 8, [new TextureChain(format, w, h, blocks.ToArray())])
    {
        Pressed = TexturePress.Encode(sharp, w, h, role, normal ? 9 : mask ? 12 : 7)
    };
    using var output = new MemoryStream();
    texture.Save(output);
    var bytes = output.GetBuffer().AsSpan(0, (int)output.Length);
    // AssetFiles splits the content-addressed names into a preview and
    // independently downloaded sharp levels. A plain name embeds both.
    string digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
    string destination = folder + digest + ".mtex";
    entries.Add(name + " " + digest);
    if (check)
    {
        if (!bytes.SequenceEqual(File.ReadAllBytes(destination)))
            throw new InvalidDataException($"Regenerate {destination} from {source}");
    }
    else
    {
        using var file = File.Create(destination);
        file.Write(bytes);
    }
    Console.WriteLine($"{name} {w}x{h} {format} {texture.Levels} levels {bytes.Length} bytes");
}
string list = string.Join('\n', entries) + "\n";
if (check)
{
    if (!File.ReadAllLines(index).SequenceEqual(entries))
        throw new InvalidDataException($"Regenerate {index}");
}
else File.WriteAllText(index, list);
// Unreferenced content files still count towards every player download.
var current = entries.Select(line => line.Split(' ')[1]).ToHashSet();
foreach (var path in Directory.EnumerateFiles(folder, "*.mtex"))
    if (!current.Contains(Path.GetFileNameWithoutExtension(path)))
    {
        string message = $"Remove obsolete Redline bake before export: {path}";
        if (check) throw new InvalidDataException(message);
        Console.Error.WriteLine(message);
    }
