using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The photographs that the player takes. When the shutter falls, the world is drawn once more through the lens of that camera into a picture of its own, and
/// that picture stays. So a print in the notebook shows what this player aimed at, as steady as the hands were. Facts such as "plate.0.7" say in a save which
/// plates came out and how well, from 0 to 9. Whoever comes back on another day gets the print that somebody else made from about the same place.
/// </summary>
internal sealed class Album
{
    /// <summary>What there is to photograph, by the names that <see cref="Fly.Sights"/> gives, and what Dyer writes below.</summary>
    public static readonly (string Name, string Note)[] Plates = [("the round tower", "The tower, from below its roof."), ("the ramparts", "The ramparts, which nobody built."), ("the dry river", "D. counted the bridges, and stopped."),
        // The six from Lake's camp, which nobody was to see.
        ("the shelter", "Five of them. The wind did not lay them in a row."), ("the wall of the dogs", "Broken from within, on the side of the tents."), ("the tins", "One, two, three, five, eight."), ("Lake's table", "His knives. They cleaned them."), ("the grave", "It has a name on it."), ("what had waited", "It was holding a tin.")];
    /// <summary>So many of them are taken from the air, in chapter 7. The others belong to chapter 6.</summary>
    public const int Flown = 3;
    /// <summary>A plate below this has nothing on it.</summary>
    private const int Least = 3; private const float Wide = .070f, Tall = .0483f;
    private readonly RenderTexture?[] _taken = new RenderTexture?[Plates.Length]; private readonly CameraPose?[] _waits = new CameraPose?[Plates.Length]; private readonly int[] _good = new int[Plates.Length]; private readonly ShaderMaterial?[] _looks = new ShaderMaterial?[Plates.Length];

    private static int Good(World world, int plate) => world.Facts.Where(f => f.StartsWith($"plate.{plate}.")).Select(f => f[^1] - '0').DefaultIfEmpty(-1).Max();
    /// <summary>The page with the prints that came out: a number with one bit for each.</summary>
    public static string Page(World world) => $"plates:{Enumerable.Range(0, Flown).Sum(i => Good(world, i) >= Least ? 1 << i : 0)}";

    /// <summary>The two pages with what was photographed in the camp, three on each. Dyer shows them to nobody.</summary>
    public static (string Left, string Right) Camp(World world) { string Side(int from) => $"plates:{Enumerable.Range(from, 3).Sum(i => Good(world, i) >= Least ? 1 << i : 0)}"; return (Side(Flown), Side(Flown + 3)); }
    public static bool Took(World world) => Enumerable.Range(Flown, Plates.Length - Flown).Any(i => Good(world, i) >= Least);

    /// <summary>Watch for the shutter. Only a better plate takes the place of one that is there.</summary>
    public void Tick(World world)
    {
        foreach (var cue in world.Cues) if (cue is { Name: "plate", What: { } what } && Array.FindIndex(Plates, p => p.Name == what) is >= 0 and var i)
        {
            int good = Math.Clamp((int)(cue.Strength * 10), 0, 9); if (good <= Good(world, i)) continue; world.Facts.RemoveWhere(f => f.StartsWith($"plate.{i}.")); world.Facts.Add($"plate.{i}.{good}");
            // In the plane the camera is held out of the window, clear of the propeller. On the ground it is clear of the hands.
            var at = cue.At + Vector3.Normalize(cue.Direction) * (i < Flown ? 7 : .75f); _waits[i] = new(at, at + cue.Direction, i < Flown ? .74f : Kodak.Lens);
        }
        for (int i = 0; i < Plates.Length; i++) _good[i] = Good(world, i);
    }

    /// <summary>Expose what waits, together with the next picture of the world.</summary>
    public void Expose(Scene scene) { for (int i = 0; i < _waits.Length; i++) if (_waits[i] is { } pose) { scene.Views.Add(CameraView.Look(_taken[i] ??= new(1008, 672), pose)); _waits[i] = null; _looks[i] = null; } }

    /// <summary>Where the middle of a print lies on its page, from 0 to 1 of the page, and how it is turned.</summary>
    public static (Vector2 At, float Turn) Spot(int plate) => (plate % 3) switch { 0 => (new(.40f, .225f), .035f), 1 => (new(.60f, .525f), -.028f), _ => (new(.39f, .825f), .019f) };

    /// <summary>Lay the prints of a page into the book.</summary>
    /// <param name="page">The size of a page.</param>
    /// <param name="high">How high the page is at a distance from the spine, from 0 to 1.</param>
    public void Lie(Scene scene, string name, in Matrix4x4 book, Vector2 page, Func<float, float> high, float frost, bool right = false)
    {
        int mask = int.Parse(name.AsSpan(name.IndexOf(':') + 1)); for (int i = 0; i < Plates.Length; i++)
        {
            if ((mask & 1 << i) == 0) continue; var (spot, turn) = Spot(i); var middle = new Vector2((spot.X - (right ? 0 : 1)) * page.X, (spot.Y - .5f) * page.Y); var (sin, cos) = SinCos(turn); const int n = 14; var v = new Vertex[(n + 1) * (n + 1)]; var ids = new List<uint>();
            Vector3 Point(float a, float b) { float x = (a - .5f) * Wide, z = (b - .5f) * Tall, px = middle.X + x * cos + z * sin, pz = middle.Y - x * sin + z * cos; return new(px, high(Math.Clamp(Abs(px) / page.X, 0, 1)) + .0007f + .0016f * Pow(Abs(a - .5f) * 2, 3) * Abs(b - .5f) * 2, pz); }
            for (int k = 0; k <= n; k++) for (int j = 0; j <= n; j++) { float a = j / (float)n, b = k / (float)n; const float e = .02f; v[k * (n + 1) + j] = new(Point(a, b), Vector3.Normalize(Vector3.Cross(Point(a, b + e) - Point(a, b - e), Point(a + e, b) - Point(a - e, b))), Vector4.One, new(a, b)); if (j < n && k < n) { uint q = (uint)(k * (n + 1) + j); ids.AddRange([q, q + n + 1, q + 1, q + 1, q + n + 1, q + n + 2]); } }
            scene.Add(new Mesh(v, [.. ids]) { Shading = Look(i).With("tone", new Vector4(Pow(1 - _good[i] / 9f, 1.5f), i + 1, frost, 0)) }, [new Instance(book, Vector4.One)]);
        }
    }
    private ShaderMaterial Look(int i) => _looks[i] ??= Stock.Core.Surface("story_photo").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f)).With("plate", new TextureMap(_taken[i]?.Image ?? Other(i), WrapS: 33071, WrapT: 33071));

    /// <summary>The print of somebody else: width, height and one byte of grey for each point.</summary>
    private static Atlas Other(int plate)
    {
        using var file = typeof(Album).Assembly.GetManifestResourceStream($"plate{plate}.print") ?? throw new InvalidOperationException($"plate{plate}.print is missing."); using var data = new BinaryReader(new System.IO.Compression.BrotliStream(file, System.IO.Compression.CompressionMode.Decompress));
        int w = data.ReadUInt16(), h = data.ReadUInt16(); var grey = data.ReadBytes(w * h); var pixels = new byte[w * h * 4]; for (int i = 0; i < grey.Length; i++) { pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = grey[i]; pixels[i * 4 + 3] = 255; } return new(w, h, pixels);
    }
}
