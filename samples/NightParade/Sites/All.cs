using System.Numerics;

namespace MantisProject.Sites;

/// <summary>Everything that has a file in this folder, asked together. To add one that is not here yet, write its file and put its name into the list, in the order of the alphabet.</summary>
internal static partial class All
{
    private static Site[]? _each;
    public static Site[] Each => _each ??=
    [
        Abbot,
        Afar,
        Bathhouse,
        Bell,
        Child,
        Castle,
        Charcoal,
        DenAfter, Dolls, Dreaded,
        Empty,
        Faces,
        Fan,
        FirstGate,
        Gatehouse,
        Hall,
        Hares, Reasons,
        Icefall,
        WindStonesSite,
        Ladle, LampRow,
        Keel, Tarry, Bowl, Tags, Below, Topmast, Blown, Carps, Nets, Birds,
        Row,
        DryStep, Net, Line, Cave,
        LongRoads,
        MillHouse,
        Monastery, Morning,
        Listener,
        Orchard, ThirdStep,
        Own,
        Paper,
        PaperHouse,
        Landmarks,
        Stones,
        Count,
        UnderDam,
        Parade,
        Ropeway, BehindTheWater, Saddle_, Sister_, Still_,
        Roots,
        Salt,
        Smithy,
        Snare,
        Sled, Letters, Loot, Forgot, Fort, Well, Knots, Bees, Five, Slats, Refuge, Homing, Crossers, Shelter,
        Grave,
        Monkeys,
        Stall,
        Guidepost, Beacons,
        Sticks,
        NightTrunks,
        NightStem,
        Tanuki,
        Tea,
        Temple,
        Travellers,
        Lane, Beach, Snowed, Mornings, Noodles, Marked, Waded, Dimmed, Pasted, Argued, Tenth_, Emptied, Bowed, Sacks,
        After, Letter, Sixtieth, Shoes,
        Umbrellas,
        Under,
        Waited,
        Wary,
        Watch,
        Wayside, WoodsEdge,
        WhiteRoads,
        WetWoman,
        Whale,
        Harbour, Menders, Cups, Tower,
        Strandways,
        Paving, Paving_,
        Boiler,
        Caped, EmptyBowl,
        Kamakura,
        Wreck, Kite,
    ];

    private static readonly Lazy<Func<Vector3, bool>[]> _open = new(() => [.. Each.Select(s => s.Open).OfType<Func<Vector3, bool>>()]), _bare = new(() => [.. Each.Select(s => s.Bare).OfType<Func<Vector3, bool>>()]);

    private static readonly Lazy<Func<float, float, float, float>[]> _dig = new(() => [.. Each.Select(s => s.Dig).OfType<Func<float, float, float, float>>()]);
    public static float Dig(float x, float z, float high) { foreach (var dig in _dig.Value) high = dig(x, z, high); return high; }

    public static Site? Of(string id) => Array.Find(Each, s => s.Id == id);
    public static bool Open(Vector3 p) { foreach (var ask in _open.Value) if (ask(p)) return true; return false; }
    public static bool Bare(Vector3 p) { foreach (var ask in _bare.Value) if (ask(p)) return true; return false; }

    public static void Tick(ProjectGame w) { foreach (var s in Each) if (s.Tick != null && s.Near(w.Hunter.Feet)) s.Tick(w); }
    public static void Forget(ProjectGame w) { foreach (var s in Each) s.Forget?.Invoke(w); }
    public static IEnumerable<Handle> Handles(ProjectGame w) { foreach (var s in Each) if (s.Handles != null && s.Near(w.Hunter.Feet)) foreach (var h in s.Handles(w)) yield return h; }
    public static bool Asks(ProjectGame w) { foreach (var s in Each) if (s.Asks?.Invoke(w) == true) return true; return false; }
    public static (string Do, string Then)[]? Choices(ProjectGame w) { foreach (var s in Each) if (s.Choices?.Invoke(w) is { } all) return all; return null; }
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input) { foreach (var s in Each) if (s.Hands?.Invoke(w, input) == true) return true; return false; }
    public static IEnumerable<Blade.Beam> Beams(ProjectGame w) { foreach (var s in Each) if (s.Beams != null && s.Near(w.Hunter.Feet)) foreach (var beam in s.Beams(w)) yield return beam; }
    public static float? Water(ProjectGame w, Vector3 at) { foreach (var s in Each) if (s.Water != null && s.Near(w.Hunter.Feet) && s.Water(w, at) is { } level) return level; return null; }
    public static Vector3? Dives(ProjectGame w, Vector3 from, Vector3 to) { foreach (var s in Each) if (s.Dives != null && s.Near(from) && s.Dives(w, from, to) is { } at) return at; return null; }
    public static bool Warm(ProjectGame w, Vector3 at) { foreach (var s in Each) if (s.Warm?.Invoke(w, at) == true) return true; return false; }
    public static Vector3? Mouth(ProjectGame w, string text) { foreach (var s in Each) if (s.Mouth?.Invoke(w, text) is { } at) return at; return null; }
    public static OwnSky? Sky(ProjectGame w) { foreach (var s in Each) if (s.Sky != null && s.Near(w.Hunter.Feet) && s.Sky(w) is { } sky) return sky; return null; }
    public static float Lid(ProjectGame w, float blend) { float lid = 0; foreach (var s in Each) if (s.Lid != null) lid = MathF.Max(lid, s.Lid(w, blend)); return lid; }

    // Which of them have been asked to come, and in a browser what is still to be made.
    private static readonly Dictionary<string, Task> _asked = []; private static readonly Queue<Action> _parts = []; private static int _pictures;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        foreach (var s in Each)
        {
            bool late = false;
            if (s.Parts != null)
            {
                float far = Vector3.Distance(canvas.Eye, s.At()); _asked.TryGetValue(s.Id, out var comes);
                if (comes == null && far < s.Ahead) _asked[s.Id] = comes = Comes(s.Parts());
                if (comes?.IsFaulted == true) comes.GetAwaiter().GetResult();
                // Nobody waits for a place that is still far away: it comes into the picture when all of it has been made.
                late = comes?.IsCompleted != true && (far > 70 || !Backstage.Sudden) && !Show.Still;
            }
            if (!late && s.Draw != null && s.Near(canvas.Eye)) { s.Draw(canvas, w); Weight.Part("site " + s.Id, canvas.Scene); }
        }
        if (_parts.Count > 0 && ++_pictures % 4 == 0) _parts.Dequeue()();
    }

    private static Task Comes(IEnumerable<Action> parts)
    {
        if (!OperatingSystem.IsBrowser()) return Backstage.Parts(parts);
        var done = new TaskCompletionSource(); foreach (var part in parts) _parts.Enqueue(part); _parts.Enqueue(done.SetResult); return done.Task;
    }
}
