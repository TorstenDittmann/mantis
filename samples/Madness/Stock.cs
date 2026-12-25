using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The prepared assets, by group. Only what a chapter names in <see cref="Chapter.Packs"/> is in memory. A recipe puts its assets into groups,
/// see Art/recipes.cs. Whatever is in no group is always there, so keep that small.
/// </summary>
internal static class Stock
{
    public static Assets Core { get; } = Assets.Load(typeof(ProjectGame).Assembly);

    /// <summary>The assets of a group, with everything that is always there. Inside <see cref="Place.Load"/> and Draw it is ready.</summary>
    public static Assets Of(string group)
    {
        if (!Core.Groups.Contains(group)) return Core;
        if (s_named is { } named && !named.Contains(group) && !Late(group) && Unnamed.Add(group)) Console.Error.WriteLine($"This chapter shows something from '{group}' and does not name it in its Packs. A browser cannot wait for it and stops here.");
        var load = Core.LoadGroup(group); return load.IsCompleted ? load.Assets : Work.Alone ? throw new InvalidOperationException($"The assets '{group}' are not loaded. Name them in the Packs of the chapter.") : load.Wait();
    }
    /// <summary>Whether the chapter names this group. Tools without a chapter have everything.</summary>
    public static bool Named(string group) => s_named?.Contains(group) ?? true;
    /// <summary>What was shown although the chapter did not name it. Art/rehearse.cs fails when there is any.</summary>
    public static HashSet<string> Unnamed { get; } = []; private static string[]? s_named;

    private static readonly List<System.Collections.IDictionary> s_passing = []; private static readonly List<Action> s_forget = [];
    /// <summary>A store of what a chapter has made for itself, such as meshes and materials. It is emptied when another chapter begins. Without that a page is full before the story ends.</summary>
    public static T Passing<T>(T store) where T : System.Collections.IDictionary { lock (s_passing) s_passing.Add(store); return store; }
    /// <summary>Do this once, when the next chapter begins: let go of something that was just made.</summary>
    public static void Passing(Action forget) { lock (s_passing) s_forget.Add(forget); }
    /// <summary>Another chapter begins. Let go of everything that belonged to the one before.</summary>
    public static void Leave()
    {
        lock (s_ahead) { s_ahead.Clear(); s_heavy = 0; } s_send.Clear(); s_leaving = null; lock (s_late) s_late.Clear(); lock (s_passing) { foreach (var store in s_passing) store.Clear(); foreach (var forget in s_forget) forget(); s_forget.Clear(); }
        // The next chapter must find the room of this one, because the memory of a page only ever grows.
        if (Work.Alone) GC.Collect();
    }

    /// <summary>
    /// Say that nobody but the graphics card needs this mesh any more. A page then lets go of its vertices once they are drawn, which is most of what a
    /// city weighs. After this nobody may read <see cref="Mesh.Vertices"/> or wrap the mesh with another material: MAD_LIGHT=1 shows such a mistake on a desktop.
    /// </summary>
    public static Mesh Drawn(this Mesh mesh) { if (Work.Light) Wait([mesh], () => mesh.DropCpuCopy()); return mesh; }
    /// <summary>The same for a body that moves: skin, hair and all. Its geometry is shared by everybody who has it, so say it when the last of them is made or when the others only take the part with <see cref="SkinPart.With"/>.</summary>
    public static SkinnedModel Drawn(this SkinnedModel model) { if (Work.Light) Wait([.. model.CreatePose(SkinningMode.Gpu).Meshes], () => model.DropCpuCopy()); return model; }
    private static void Wait(IReadOnlyList<Mesh> meshes, Action gone) { lock (s_ahead) { s_ahead.Enqueue((meshes, gone)); s_heavy += meshes.Sum(Weight); } }
    private static long Weight(Mesh mesh) => mesh.VertexCount * (long)System.Runtime.CompilerServices.Unsafe.SizeOf<Vertex>() + mesh.IndexCount * 4L; private static long s_heavy;

    private static readonly Queue<(IReadOnlyList<Mesh> Meshes, Action Gone)> s_ahead = []; private static readonly Queue<(Mesh Mesh, long Weight, long Gone)> s_send = []; private static IEnumerator<bool>? s_leaving;
    /// <summary>How much still waits to leave the memory.</summary>
    public static int Leaving => s_ahead.Count + s_send.Count + (s_leaving == null ? 0 : 1);
    /// <summary>So much waits that whoever makes more has to rest. A single wall can be 60 MB, so it is weighed and not counted.</summary>
    public static bool Full { get { lock (s_ahead) return s_heavy > 24 << 20; } }
    /// <summary>
    /// Send what <see cref="Drawn(Mesh)"/> was said of to the graphics card with this picture, some megabytes at a time and without showing it. So a chapter leaves the memory of the page
    /// while its first page is being read, and nothing has to go there when a dog comes close. Before it goes it gets the coarser nets that <see cref="Thrift"/> draws from afar.
    /// </summary>
    /// <param name="spare">How many milliseconds this may take. A page that is read has more of them than a picture in which somebody runs.</param>
    /// <param name="megabytes">How much may go with this picture.</param>
    public static void Ahead(Scene scene, float spare, int megabytes = 12)
    {
        long end = System.Diagnostics.Stopwatch.GetTimestamp() + (long)(spare / 1000 * System.Diagnostics.Stopwatch.Frequency);
        do { if (s_leaving == null) { lock (s_ahead) { if (!s_ahead.TryDequeue(out var next)) break; s_leaving = Go(next.Meshes, next.Gone).GetEnumerator(); } } if (!s_leaving.MoveNext()) s_leaving = null; } while (System.Diagnostics.Stopwatch.GetTimestamp() < end);
        for (long room = (long)megabytes << 20; room > 0 && s_send.TryDequeue(out var next);) { room -= next.Weight; lock (s_ahead) s_heavy -= next.Gone; scene.Batches.Add(new(next.Mesh, [new(Matrix4x4.CreateTranslation(0, -400, 0), Vector4.One)]) { Passes = RenderPass.None }); }
        static IEnumerable<bool> Go(IReadOnlyList<Mesh> meshes, Action gone) 
        {
            var (coarser, drawn) = (new List<Mesh>(), new List<Mesh>()); var send = new List<(Mesh, long, long)>();
            foreach (var mesh in meshes)
            {
                // All pieces of a net share its points, so only the first one brings them along.
                drawn.Clear(); foreach (bool _ in Thrift.Leave(mesh, coarser, drawn)) yield return true; long points = mesh.VertexCount * 80L; foreach (var piece in drawn) { send.Add((piece, points + piece.IndexCount * 4L, 0)); points = 0; } send.Add((mesh, points + mesh.IndexCount * 4L, Weight(mesh)));
            }
            foreach (var mesh in coarser) mesh.DropCpuCopy(); gone(); foreach (var one in send) s_send.Enqueue(one); yield return true;
        }
    }

    // The names on the planes, which stand or fly in most chapters, and the torch and the ice axe. Chapter 1 has none of them.
    private static readonly string[] Afterwards = ["casts-letters", "tools"];
    /// <summary>Every group that it needs only after its first minutes.</summary>
    public static string[] Later(Chapter chapter) => [.. Shelves.Later(chapter.Number).Concat(chapter.Later).Except(For(chapter))];
    /// <summary>Every group that a chapter needs before its first picture.</summary>
    public static string[] For(Chapter chapter) => [.. ((string[])[.. chapter.Packs, .. Desk.Packs, .. Shelves.For(chapter.Number), .. Outfit.Packs(chapter.Number), .. Armory.Packs(chapter.Number), .. ElderLook.Packs(chapter.Number), .. chapter.Number > 1 ? Afterwards : []]).Distinct()];

    private static readonly HashSet<string> s_late = [];
    /// <summary>
    /// Is a group there? If not, it begins to load and stays until the chapter ends. This is for what can come a moment late, such as a man whom the chapter
    /// does not name: ask again with the next picture. Tools on a desktop wait for it.
    /// </summary>
    public static bool Here(string group)
    {
        if (!Core.Groups.Contains(group)) return true; if (s_named?.Contains(group) != true) { lock (Delayed) Delayed.Add(group); lock (s_late) s_late.Add(group); }
        var load = Core.LoadGroup(group); if (!load.IsCompleted && !Work.Alone) load.Wait(); return load.IsCompleted;
    }

    /// <summary>What came late because no list names it for its chapter. Art/rehearse.cs writes it down.</summary>
    public static HashSet<string> Delayed { get; } = [];

    /// <summary>A raw file of a group, such as a cast, or null when there is none.</summary>
    public static Stream? Open(string group, string path) { Of(group); return Assets.Open(typeof(ProjectGame).Assembly, path); }

    /// <summary>
    /// The chapter is ready. What it needs only after its first minutes loads now, and after that a page downloads what the next chapter needs, so that
    /// nobody waits at a page of the book.
    /// </summary>
    public static void Next(Chapter now)
    {
        string[] later = [.. Later(now).Where(Core.Groups.Contains)], have = [.. For(now), .. later]; foreach (string group in later) Core.LoadGroup(group);
        if (now.Number < Book.Count) { var next = Book.Open(now.Number + 1); foreach (string group in For(next).Concat(Later(next)).Except(have)) if (Core.Groups.Contains(group)) Core.FetchAhead(group); }
    }

    /// <summary>Begin to load what a chapter needs, and forget the rest, but not what it needs later. Returns whether all of it is there.</summary>
    /// <param name="whole">Somebody goes on in the middle of the chapter, so that "later" may be now.</param>
    public static bool Fetch(Chapter chapter, bool wait, bool whole = false)
    {
        if (s_chapter != chapter) (s_chapter, s_first, s_later) = (chapter, For(chapter), Later(chapter)); bool ready = Fetch(s_first, wait); if (whole || wait) foreach (string group in s_later) if (Core.Groups.Contains(group)) { var load = Core.LoadGroup(group); if (wait) load.Wait(); ready &= load.IsCompleted; } if (whole ? ready : wait) Takes.Gather(); return ready;
    }
    private static Chapter? s_chapter; private static string[] s_first = [], s_later = [];
    private static bool Fetch(string[] groups, bool wait)
    {
        s_named = [.. groups, .. s_later]; foreach (string old in Core.LoadedGroups.ToArray()) if (!groups.Contains(old) && !s_later.Contains(old) && !Late(old)) { Core.Unload(old); Relief.Forget(); }
        bool ready = true; foreach (string group in groups) if (Core.Groups.Contains(group)) { var load = Core.LoadGroup(group); if (wait) load.Wait(); ready &= load.IsCompleted; }
        if (ready) Takes.Gather(); return ready;
    }
    private static bool Late(string group) { lock (s_late) return s_late.Contains(group); }
}
