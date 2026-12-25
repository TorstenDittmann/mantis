#!/usr/bin/env dotnet
// Turn a picture that `mantis capture` took of the game into a print for the notebook: grey, a third of the size, packed.
// Usage: dotnet run samples/Madness/Art/story/print.cs -- PICTURE.png NAME      writes Art/story/prints/NAME.print
#:property PublishAot=false
using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.CompilerServices;

static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
var file = File.ReadAllBytes(args[0]); int w = 0, h = 0; var packed = new MemoryStream();
for (int at = 8; at < file.Length;) { int size = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at)); string kind = System.Text.Encoding.ASCII.GetString(file, at + 4, 4); if (kind == "IHDR") (w, h) = (BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at + 8)), BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at + 12))); if (kind == "IDAT") packed.Write(file, at + 8, size); at += size + 12; }
packed.Position = 0; var raw = new MemoryStream(); new ZLibStream(packed, CompressionMode.Decompress).CopyTo(raw); var line = raw.GetBuffer(); int stride = w * 4 + 1; for (int y = 0; y < h; y++) if (line[y * stride] != 0) throw new("Only pictures of mantis capture, which have no filter.");
const int Wide = 504, Tall = 336; var grey = new byte[Wide * Tall]; for (int y = 0; y < Tall; y++) for (int x = 0; x < Wide; x++)
{
    // Plates of that time see blue as white and red as black.
    double sum = 0; int n = 0; for (int v = y * h / Tall; v < (y + 1) * h / Tall; v++) for (int u = x * w / Wide; u < (x + 1) * w / Wide; u++, n++) { int i = v * stride + 1 + u * 4; sum += .10 * line[i] + .48 * line[i + 1] + .42 * line[i + 2]; } grey[y * Wide + x] = (byte)Math.Round(sum / n / 2) is var half ? (byte)Math.Min(255, half * 2) : (byte)0;
}
string to = Path.Combine(Here(), "prints", args[1] + ".print"); using (var o = new BinaryWriter(new BrotliStream(File.Create(to), CompressionLevel.SmallestSize))) { o.Write((ushort)Wide); o.Write((ushort)Tall); o.Write(grey); } Console.WriteLine($"{args[1]}: {new FileInfo(to).Length / 1024} KB");
