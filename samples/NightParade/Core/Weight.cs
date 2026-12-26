using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What each piece brings into the picture. NIGHT_WEIGHT=1 prints it for every picture, and weigh.sh sorts it. NIGHT_WEIGHT=each also names every mesh of the buildings. Nothing in the game asks for it.
/// The first number is in the picture, the second in the maps of the sun, before anything out of sight is left out. Plants and ground choose for themselves, see <c>Island.Cost</c>.
/// </summary>
internal static class Weight
{
    private static readonly bool Asked = Environment.GetEnvironmentVariable("NIGHT_WEIGHT") is "1" or "each";
    private static readonly bool Each = Environment.GetEnvironmentVariable("NIGHT_WEIGHT") == "each";
    private static readonly List<(string Piece, int To)> Pieces = [];

    /// <summary>Milliseconds that each piece took in this picture, and how many bytes it let go, for Art/hitches.cs and Art/journey.cs. Null as long as nobody asks.</summary>
    public static List<(string Piece, double Took, long Let)>? Took; private static long _at, _let;
    public static void Begin() { Pieces.Clear(); Took?.Clear(); _at = System.Diagnostics.Stopwatch.GetTimestamp(); _thread = Environment.CurrentManagedThreadId; if (Took != null) _let = GC.GetAllocatedBytesForCurrentThread(); }

    private static int _thread;
    /// <summary>Something was made while the picture waited for it. What is made beside the game does not count.</summary>
    public static void Waited(string what, long began) { if (Took != null && Environment.CurrentManagedThreadId == _thread) Took.Add(("MADE " + what, (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency, 0)); }

    /// <summary>The same for one place or one animal of a piece, only for journey.cs.</summary>
    public static void Part(string part, Scene scene) { if (Took != null) Of(part, scene); }

    /// <summary>Everything that was added to the scene since the last call belongs to this piece.</summary>
    public static void Of(string piece, Scene scene) { if (Took != null) { long now = System.Diagnostics.Stopwatch.GetTimestamp(); Took.Add((piece, (now - _at) * 1000.0 / System.Diagnostics.Stopwatch.Frequency, GC.GetAllocatedBytesForCurrentThread() - _let)); _at = System.Diagnostics.Stopwatch.GetTimestamp(); _let = GC.GetAllocatedBytesForCurrentThread(); } if (Asked) Pieces.Add((piece, scene.Batches.Count)); }

    public static void Tell(Scene scene)
    {
        int most = scene.SunShadows?.Cascades ?? 0, i = 0;
        foreach (var (piece, to) in Pieces)
        {
            long seen = 0, cast = 0; int draws = to - i;
            for (; i < to; i++)
            {
                var b = scene.Batches[i]; long all = b.Mesh.IndexCount / 3L * b.Instances.Length;
                if ((b.Passes & ~RenderPass.Shadow) != 0) { seen += all; if (Each && piece is ("homes" or "mikoshi" or "beside people")) Console.Error.WriteLine($"EACH {all} {b.Id}"); }
                if ((b.Passes & RenderPass.Shadow) != 0) cast += all * System.Numerics.BitOperations.PopCount((uint)(b.ShadowCascades & (1 << most) - 1));
            }
            if (draws > 0) Console.Error.WriteLine($"WEIGHT {piece} {seen} {cast} {draws}");
        }
    }
}
