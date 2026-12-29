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
bool tarmacOnly = args.Contains("--tarmac");
const string folder = root + "Assets/Surfaces/";
const string index = root + "Assets/surfaces.txt";
if (!check) Directory.CreateDirectory(folder);
List<string> entries = [];
string[] maps =
[
    "forest-track", "forest-normal", "ocean", "scarlet", "spray", "flake", "twill",
    "moss", "moss-height", "asphalt", "asphalt-height", "mire", "mire-height",
    "fan-worker", "fan-artist", "fan-shopper", "fan-student", "fan-neighbor", "fan-friend"
];
foreach (var name in maps)
{
    bool tarmac = name is "asphalt" or "asphalt-height";
    if (tarmacOnly && !tarmac)
    {
        entries.Add(File.ReadLines(index).Single(line => line.StartsWith(name + " ", StringComparison.Ordinal)));
        continue;
    }
    bool relief = name.EndsWith("-height", StringComparison.Ordinal);
    bool normal = relief || name == "forest-normal", mask = name == "spray";
    string directory = name is "flake" or "twill" ? "Tiles" : "Masters";
    string source = root + $"Art/{directory}/" + name + (mask ? ".png" : ".jpg");
    using var input = tarmac ? null : File.OpenRead(source);
    var image = tarmac ? Asphalt(relief) : mask ? Assets.ReadPng(input!) : Assets.ReadJpeg(input!);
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

// Tileable 9.1 m asphalt with polished wheel paths, pale aggregate, tar
// repairs and narrow cracks. Share the grain and seams between both maps.
static Atlas Asphalt(bool heights)
{
    const int n = 1024;
    byte[] data = new byte[n * n * 4];
    static float Grain(int x, int y, int size)
    {
        uint h = unchecked((uint)((x & (size - 1)) * 551017 + (y & (size - 1)) * 109093));
        h = unchecked((h ^ (h >> 15)) * 2246822519u);
        h = unchecked((h ^ (h >> 13)) * 3266489917u);
        return ((h ^ (h >> 16)) & 65535) / 65535f;
    }
    static float Noise(int x, int y, int span)
    {
        int i = x / span, j = y / span, count = n / span;
        float a = (x % span) / (float)span, b = (y % span) / (float)span;
        return float.Lerp(float.Lerp(Grain(i, j, count), Grain(i + 1, j, count), a),
            float.Lerp(Grain(i, j + 1, count), Grain(i + 1, j + 1, count), a), b);
    }
    static byte Channel(float value) => (byte)Math.Clamp(value, 0, 255);
    for (int y = 0; y < n; y++)
    {
        float path = 10 * MathF.Sin(y * MathF.Tau / n) + 3 * MathF.Sin(5 * y * MathF.Tau / n);
        for (int x = 0; x < n; x++)
        {
            float broad = Noise(x, y, 128), wear = Noise(x, y, 32), grit = Noise(x, y, 2);
            float stone = Grain(x, y, n), fleck = MathF.Max(0, stone + grit - 1.58f);
            float rut = (MathF.Abs(x - 512 - path) - 99) / 34;
            float polish = 1 - .29f * MathF.Exp(-rut * rut);
            float joint = MathF.Abs(broad - .545f + .13f * (wear - .5f) + .039f * (Noise(x, y, 8) - .5f));
            float seam = Math.Clamp(1 - joint * 134, 0, 1) * Math.Clamp(3 * wear - .72f, 0, 1);
            float shade = 72 + (broad - .5f) * 20 + (wear - .5f) * 11 + (stone - .5f) * 39
                + (grit - .5f) * 29 - 42 * seam + 137 * fleck;
            float v = heights ? 128 + ((grit - .5f) * 20 + (stone - .5f) * 22 + 25 * fleck) * polish - seam * 32
                : shade * (.59f + .41f * polish);
            int at = (y * n + x) * 4;
            data[at] = Channel(v);
            data[at + 1] = Channel(v + (heights ? 0 : 1));
            data[at + 2] = Channel(v + (heights ? 0 : 2));
            data[at + 3] = 255;
        }
    }
    return new(n, n, data);
}
