using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using Mantis.Game;

namespace Mantis.Cli;

/// <summary>Optional offline image conversion for glTF preparation. Runtime assets only need ReadPng.</summary>
internal static class GltfImages
{
    private const string Missing = "JPEG and non-baseline PNG conversion requires Python 3 with Pillow " +
        "available in isolated mode (python3 -I, or python -I on Windows). Alternatively use static " +
        "non-interlaced 8-bit indexed, RGB or RGBA PNGs.";

    public static byte[] Normalize(byte[] bytes, string mimeType)
    {
        if (bytes.Length > 128 * 1024 * 1024)
            throw new InvalidDataException("Image exceeds 128 MiB.");
        if (mimeType == "image/png")
        {
            if (!GltfPack.NeedsConversion(bytes))
            {
                using var stream = new MemoryStream(bytes, false);
                try { Assets.ReadPng(stream); }
                catch (IOException e) { throw new InvalidDataException("Invalid PNG data.", e); }
                return bytes;
            }
        }
        else if (mimeType != "image/jpeg" || bytes is not [255, 216, 255, ..])
            throw new InvalidDataException("Expected PNG or JPEG bytes matching the image MIME type.");

        var (width, height, rgba) = Decode(bytes);
        return AssetPrep.Png(width, height, rgba);
    }

    // Pass no paths or image content on the command line. Resolve only on PATH,
    // skipping relative entries and the implicit current-directory search on Windows.
    private static (int, int, byte[]) Decode(byte[] bytes)
    {
        string name = OperatingSystem.IsWindows() ? "python.exe" : "python3";
        string? executable = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Where(Path.IsPathFullyQualified).Select(path => Path.Combine(path, name)).FirstOrDefault(File.Exists);
        if (executable == null) throw new InvalidDataException(Missing);
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            ArgumentList = { "-I", "-c", Decoder }
        };
        using var python = new Process { StartInfo = start };
        try
        {
            if (!python.Start()) throw new InvalidDataException(Missing);
        }
        catch (Win32Exception e) { throw new InvalidDataException(Missing, e); }

        try
        {
            return Transfer(python, bytes).WaitAsync(TimeSpan.FromSeconds(20)).GetAwaiter().GetResult();
        }
        catch (TimeoutException e) { throw new InvalidDataException("Image conversion timed out after 20 seconds.", e); }
        catch (IOException e)
        {
            if (python.WaitForExit(1000) && python.ExitCode == 2) throw new InvalidDataException(Missing, e);
            throw new InvalidDataException("Expected a valid single-frame JPEG or PNG up to 8192 × 8192 pixels.", e);
        }
        finally
        {
            if (!python.HasExited) python.Kill(entireProcessTree: true);
        }
    }

    // The protocol is two big-endian dimensions and exactly one RGBA8 frame.
    // Drain diagnostics without forwarding arbitrary source metadata to the CLI.
    private static async Task<(int, int, byte[])> Transfer(Process python, byte[] bytes)
    {
        var errors = python.StandardError.BaseStream.CopyToAsync(Stream.Null);
        using (var input = python.StandardInput.BaseStream)
            await input.WriteAsync(bytes).ConfigureAwait(false);
        var output = python.StandardOutput.BaseStream;
        var header = new byte[8];
        await output.ReadExactlyAsync(header).ConfigureAwait(false);
        int width = BinaryPrimitives.ReadInt32BigEndian(header);
        int height = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(4));
        if (width is < 1 or > 8192 || height is < 1 or > 8192)
            throw new InvalidDataException("Image dimensions must be between 1 and 8192 pixels.");
        var rgba = new byte[width * height * 4];
        await output.ReadExactlyAsync(rgba).ConfigureAwait(false);
        if (await output.ReadAsync(header).ConfigureAwait(false) != 0)
            throw new InvalidDataException("Unexpected extra image data.");
        await python.WaitForExitAsync().ConfigureAwait(false);
        await errors.ConfigureAwait(false);
        if (python.ExitCode != 0) throw new InvalidDataException("Image conversion failed.");
        return (width, height, rgba);
    }

    private const string Decoder = """
        import io, struct, sys
        raw = sys.stdin.buffer.read()
        try:
            from PIL import Image
        except ImportError:
            sys.exit(2)
        Image.MAX_IMAGE_PIXELS = 8192 * 8192
        fmt = 'PNG' if raw.startswith(b'\x89') else 'JPEG'
        def open_image():
            return Image.open(io.BytesIO(raw), formats=[fmt])
        image = open_image()
        w, h = image.size
        if image.format != fmt or getattr(image, 'n_frames', 1) != 1 or not (1 <= w <= 8192 and 1 <= h <= 8192):
            sys.exit(3)
        if fmt == 'PNG':
            # Pillow's verify() stops just before the IEND checksum.
            if raw[-4:] != b'\xaeB\x60\x82':
                sys.exit(3)
            image.verify()
            image = open_image()
            # Pillow's direct I;16 to RGBA conversion clips values above 255.
            if image.mode.startswith('I'):
                values = image.convert('I')
                gray = values.point(lambda p: p * (1/256)).convert('L')
                if 'transparency' in image.info:
                    key = image.info['transparency']
                    alpha = bytes(0 if p == key else 255 for p in memoryview(values.tobytes()).cast('i'))
                    gray.putalpha(Image.frombytes('L', image.size, alpha))
                image = gray
        pixels = image.convert('RGBA').tobytes()
        sys.stdout.buffer.write(struct.pack('>II', w, h))
        sys.stdout.buffer.write(pixels)
        """;
}
