using System.IO.Compression;
using System.Text;

namespace Mantis.Rendering;

/// <summary>
/// A shader program that waits, compressed, until a renderer builds the next pipeline with it. A game with a hundred surfaces
/// holds 70 MB of text otherwise, and reads each text a few times.
/// </summary>
internal sealed class PackedText
{
    private readonly byte[] _packed;
    private readonly int _bytes;
    // Whoever reads it often in a row, or right after it was loaded, gets the same text.
    private readonly WeakReference<string> _again;

    public PackedText(string text)
    {
        byte[] data = Encoding.UTF8.GetBytes(text);
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.Fastest, leaveOpen: true)) deflate.Write(data);
        (_packed, _bytes, _again) = (packed.ToArray(), data.Length, new(text));
    }

    public byte[] Utf8()
    {
        var data = new byte[_bytes];
        using var inflate = new DeflateStream(new MemoryStream(_packed), CompressionMode.Decompress);
        inflate.ReadExactly(data);
        return data;
    }

    public override string ToString()
    {
        if (_again.TryGetTarget(out string? text)) return text;
        text = Encoding.UTF8.GetString(Utf8());
        _again.SetTarget(text);
        return text;
    }
}
