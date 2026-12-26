using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>How <see cref="Prints"/> look: with the surface of <see cref="Marks"/>, eight metres of them in one mesh. What fades or is new is made again, a little in each picture.</summary>
internal static class PrintsPicture
{
    private const float Square = 8, Seen = 30; private const int AtOnce = 10;
    private sealed class Sheet { public readonly List<(Print Print, Vertex[] Points)> Prints = []; public Batch? Done; public Mesh? Mesh; public int Room; public bool Stale; public float Made; }
    private static readonly Dictionary<(int, int), Sheet> Sheets = []; private static readonly HashSet<Print> Known = [], Stays = []; private static readonly List<(int, int)> Empty = []; private static readonly Stack<Sheet> Spare = []; private static Prints? _of; private static int _changes = -1;

    private static float Half(Mark what) => what switch { Mark.Paw => .055f, Mark.Hoof => .085f, Mark.Bare => .19f, Mark.Geta => .17f, Mark.Sandal => .20f, Mark.Scuff => .32f, _ => .27f };
    private static (int, int) Key(Vector3 p) => ((int)MathF.Floor(p.X / Square), (int)MathF.Floor(p.Z / Square));

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var prints = Prints.Of(w); if (prints != _of) { Sheets.Clear(); Known.Clear(); (_of, _changes) = (prints, -1); }
        if (prints.All.Count == 0 && Sheets.Count == 0) return;
        if (_changes != prints.Changes)
        {
            // Those that are gone, and then the new ones, the youngest first: they are right before the eyes.
            var all = prints.All; if (Known.Count > 0) { Stays.Clear(); foreach (var p in all) Stays.Add(p); foreach (var (key, sheet) in Sheets) { if (sheet.Prints.RemoveAll(static p => !Stays.Contains(p.Print)) > 0) sheet.Stale = true; if (sheet.Prints.Count == 0) Empty.Add(key); } foreach (var key in Empty) if (Sheets.Remove(key, out var sheet)) Spare.Push(sheet); Empty.Clear(); Known.RemoveWhere(static p => !Stays.Contains(p)); }
            int left = Show.Stage != null ? 400 : AtOnce; for (int i = all.Count - 1; i >= 0 && left > 0; i--)
            {
                var p = all[i]; if (Known.Contains(p) || Vector3.Distance(p.At, canvas.Eye) > Seen + Square) continue; Known.Add(p); left--; var key = Key(p.At); if (!Sheets.TryGetValue(key, out var sheet)) Sheets[key] = sheet = Spare.TryPop(out var old) ? old : new(); sheet.Prints.Add((p, Cloth(p))); sheet.Stale = true;
            }
            if (left > 0) _changes = prints.Changes;
        }
        int again = 0; foreach (var ((x, z), sheet) in Sheets)
        {
            var middle = new Vector3((x + .5f) * Square, canvas.Eye.Y - 1.5f, (z + .5f) * Square); if (!canvas.Sees(middle, Square, Seen)) continue;
            if (sheet.Done == null || sheet.Stale || canvas.Time - sheet.Made > 1.5f && again++ < 1) Make(sheet, canvas.Time);
            canvas.Scene.Batches.Add(sheet.Done!.Value);
        }
    }

    // The land under a print never changes, only how much of it is left.
    private static Vertex[] Cloth(Print p)
    {
        var ahead = p.Ahead; var right = Right(ahead); float size = Size(p), half = Half(p.Mark) * size, own = (p.Number * .618034f + .13f) % 1; int n = Count(p); var all = new Vertex[(n + 1) * (n + 1)]; float lift = .006f + .0006f * (p.Number % 6);
        for (int k = 0, at = 0; k <= n; k++) for (int i = 0; i <= n; i++)
        {
            float u = (i / (float)n * 2 - 1) * half, v = (k / (float)n * 2 - 1) * half; var q = Ground.On(p.At + Scale(right, u) + Scale(ahead, v), lift);
            var up = Vector3.Normalize(new(Ground.Height(q.X - .2f, q.Z) - Ground.Height(q.X + .2f, q.Z), .4f, Ground.Height(q.X, q.Z - .2f) - Ground.Height(q.X, q.Z + .2f)));
            all[at++] = new(q, up, new(((int)p.Mark + .98f * Woods.Trodden(q.X, q.Z)) / 11, (MathF.Floor(own * 64) + .98f * Woods.Moss(q.X, q.Z)) / 64, 1, 0), new Vector2(p.Left ? -u : u, v) / size);
        }
        return all;
    }
    // A heavy foot spreads.
    private static float Size(Print p) => p.Size * ((p.Mark is Mark.Paw or Mark.Hoof ? 1.15f : 1) + .16f * MathF.Max(0, p.Deep - .4f));
    private static int Count(Print p) => Math.Clamp((int)(Half(p.Mark) * Size(p) * 2 / .10f), 1, 5);

    // Every print has the same room in the mesh, five by five fields, so that a new one or a paler one is written into the points that are there. A small print has fewer fields, and the rest have no size.
    private const int Side = 6, Points = Side * Side, More = 24;
    private static void Make(Sheet sheet, float now)
    {
        if (sheet.Mesh == null || sheet.Prints.Count > sheet.Room)
        {
            sheet.Room = (sheet.Prints.Count + More - 1) / More * More; var faces = new uint[sheet.Room * (Side - 1) * (Side - 1) * 6]; int f = 0;
            for (int r = 0; r < sheet.Room; r++) for (int k = 0; k < Side - 1; k++) for (int i = 0; i < Side - 1; i++) { uint a = (uint)(r * Points + k * Side + i), b = a + Side; foreach (uint corner in (ReadOnlySpan<uint>)[a, a + 1, b + 1, a, b + 1, b]) faces[f++] = corner; }
            sheet.Mesh = new(new Vertex[sheet.Room * Points], faces) { Shading = Marks.Look }; sheet.Done = new(sheet.Mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent };
        }
        var points = sheet.Mesh.Vertices; int at = 0;
        foreach (var (p, cloth) in sheet.Prints)
        {
            int n = Count(p); float stays = Math.Clamp(p.Stays, 0, 1), clear = Math.Clamp((stays - Prints.Reads * .5f) / .22f, 0, 1) + MathF.Max(0, stays - .4f) * 1.6f, dry = p.Floods ? -1 : 1 - Math.Clamp(.48f + .55f * stays, 0, 1);
            for (int k = 0; k < Side; k++) for (int i = 0; i < Side; i++) { ref readonly var v = ref cloth[Math.Min(k, n) * (n + 1) + Math.Min(i, n)]; points[at++] = v with { Color = v.Color with { Z = clear, W = dry } }; }
        }
        var rest = sheet.Prints[0].Points[0]; while (at < points.Length) points[at++] = rest; sheet.Mesh.MarkVerticesChanged(); (sheet.Stale, sheet.Made) = (false, now);
    }

    /// <summary>For the studio: four who went the same way. A man, one who carries more and more, a dog and a deer.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string how)
    {
        Blade.Drill.Rains = how != "dry"; var prints = Prints.Of(w); var road = Isle.Beds.SelectMany(b => b.Zip(b.Skip(1))).MinBy(p => Far(p.First, new(-1130, 0, 600))); Vector3 at = road.First, on = Unit(Flat(road.Second - at)), side = Right(on);
        void Walk(Mark mark, float off, float stride, float apart, Func<float, float> deep) { object who = new(); int k = 0; for (float s = -1; s < 12; s += stride, k++) prints.Leave(who, mark, at + Scale(on, s) + Scale(side, off + (k % 2 == 0 ? -apart : apart)), on, k % 2 == 0, deep(s / 12)); }
        Walk(Mark.Sandal, -.75f, .70f, .10f, _ => .36f); Walk(Mark.Sandal, 0, .62f, .11f, t => .35f + .65f * t); Walk(Mark.Paw, .55f, .46f, .05f, _ => .30f); Walk(Mark.Hoof, .95f, .52f, .05f, _ => .40f); Walk(Mark.Bare, 1.35f, .5f, .07f, _ => .30f);
        return (at - Scale(on, .6f), Math.Atan2(-on.X, -on.Z));
    }
}
