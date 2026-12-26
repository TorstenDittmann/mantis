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
    private sealed class Sheet { public readonly List<(Print Print, Vertex[] Points)> Prints = []; public Batch? Done; public bool Stale; public float Made; }
    private static readonly Dictionary<(int, int), Sheet> Sheets = []; private static readonly HashSet<Print> Known = []; private static Prints? _of; private static int _changes = -1;

    private static float Half(Mark what) => what switch { Mark.Paw => .055f, Mark.Hoof => .085f, Mark.Bare => .19f, Mark.Geta => .17f, Mark.Sandal => .20f, Mark.Scuff => .32f, _ => .27f };
    private static (int, int) Key(Vector3 p) => ((int)MathF.Floor(p.X / Square), (int)MathF.Floor(p.Z / Square));

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var prints = Prints.Of(w); if (prints != _of) { Sheets.Clear(); Known.Clear(); (_of, _changes) = (prints, -1); }
        if (prints.All.Count == 0 && Sheets.Count == 0) return;
        if (_changes != prints.Changes)
        {
            // Those that are gone, and then the new ones, the youngest first: they are right before the eyes.
            var all = prints.All; if (Known.Count > 0) { var stays = new HashSet<Print>(all); foreach (var (key, sheet) in Sheets.ToArray()) { if (sheet.Prints.RemoveAll(p => !stays.Contains(p.Print)) > 0) sheet.Stale = true; if (sheet.Prints.Count == 0) Sheets.Remove(key); } Known.RemoveWhere(p => !stays.Contains(p)); }
            int left = Show.Stage != null ? 400 : AtOnce; for (int i = all.Count - 1; i >= 0 && left > 0; i--)
            {
                var p = all[i]; if (Known.Contains(p) || Vector3.Distance(p.At, canvas.Eye) > Seen + Square) continue; Known.Add(p); left--; var key = Key(p.At); if (!Sheets.TryGetValue(key, out var sheet)) Sheets[key] = sheet = new(); sheet.Prints.Add((p, Cloth(p))); sheet.Stale = true;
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

    private static void Make(Sheet sheet, float now)
    {
        var points = new List<Vertex>(); var faces = new List<uint>();
        foreach (var (p, cloth) in sheet.Prints)
        {
            uint first = (uint)points.Count; int n = Count(p); float stays = Math.Clamp(p.Stays, 0, 1), clear = Math.Clamp((stays - Prints.Reads * .5f) / .22f, 0, 1) + MathF.Max(0, stays - .4f) * 1.6f, dry = p.Floods ? -1 : 1 - Math.Clamp(.48f + .55f * stays, 0, 1);
            foreach (var v in cloth) points.Add(v with { Color = v.Color with { Z = clear, W = dry } });
            for (int k = 0; k < n; k++) for (int i = 0; i < n; i++) { uint a = first + (uint)(k * (n + 1) + i), b = a + (uint)n + 1; faces.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        }
        sheet.Done = new(new Mesh([.. points], [.. faces]) { Shading = Marks.Look }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent }; (sheet.Stale, sheet.Made) = (false, now);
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
