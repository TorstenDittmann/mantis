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
using System.Numerics;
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
string[] maps =
[
    "forest-track", "forest-normal", "ocean", "scarlet", "spray", "flake", "twill",
    "moss", "moss-height", "snow", "snow-height", "mire", "mire-height",
    "fan-worker", "fan-artist", "fan-shopper", "fan-student", "fan-neighbor", "fan-friend"
];
foreach (var name in maps)
{
    bool relief = name.EndsWith("-height", StringComparison.Ordinal);
    bool normal = relief || name == "forest-normal", mask = name == "spray";
    string directory = name is "flake" or "twill" ? "Tiles" : "Masters";
    string source = root + $"Art/{directory}/" + name + (mask ? ".png" : ".jpg");
    using var input = File.OpenRead(source);
    var image = mask ? Assets.ReadPng(input) : Assets.ReadJpeg(input);
    if (relief) image = Relief(image);
    var role = normal ? TextureRole.Normal : TextureRole.Color;
    var format = normal ? TextureFormat.Bc5 : TextureFormat.Bc7;
    int w = image.Width, h = image.Height;
    // A spectator is much smaller than the car in any driving view.
    int limit = name.StartsWith("fan-", StringComparison.Ordinal) ? 512 : 4096;
    var levels = TextureMips.Chain(image.Pixels, w, h, role, null, limit, default, blocks: true);
    (w, h) = (levels[0].Width, levels[0].Height);
    using var blocks = new MemoryStream();
    foreach (var level in levels)
        blocks.Write(TextureEncoder.Encode(format, level.Pixels, level.Width, level.Height, default));
    var sharp = levels.TakeWhile(level => Math.Max(level.Width, level.Height) > AssetFiles.PreviewSize).Select(level => level.Pixels).ToArray();
    var texture = new PreparedTexture(w, h, role, mask ? 4 : 8, [new TextureChain(format, w, h, blocks.ToArray())])
    {
        Pressed = sharp.Length == 0 ? null : TexturePress.Encode(sharp, w, h, role, normal ? 9 : mask ? 12 : 7)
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

// Match the old terrain normal field, including its periodic edge samples.
// Moving this work out of BuildPass saves the nested pixel loops in WASM.
static Atlas Relief(Atlas height)
{
    int w = height.Width, h = height.Height;
    byte[] pixels = new byte[w * h * 4];
    float H(int x, int y) => height.Pixels[((x + w) % w + (y + h) % h * w) * 4] / 255f;
    for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector3 n = Vector3.Normalize(new Vector3(H(x - 1, y) - H(x + 1, y), H(x, y - 1) - H(x, y + 1), .64f));
            int p = 4 * (x + y * w);
            pixels[p] = (byte)(127 + 127 * n.X);
            pixels[p + 1] = (byte)(127 + 127 * n.Y);
            pixels[p + 2] = (byte)(127 + 127 * n.Z);
            pixels[p + 3] = 255;
        }
    return new(w, h, pixels);
}
