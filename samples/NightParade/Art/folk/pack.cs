#!/usr/bin/env dotnet
// Pack the near heads and the hair of everybody, which folk.cs has made, into the small files of Folk/Near.cs.
// After: folk.cs
// Usage: dotnet run -c Release --file samples/NightParade/Art/folk/pack.cs     Writes Assets/Folk/NAME.near and NAME.hair for each NAME_head.glb. With names behind -- only those.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Folk/Near.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Folk;

string here = Path.GetDirectoryName(Here())!, assets = Path.GetFullPath(Path.Combine(here, "..", "..", "Assets", "Folk")); long before = 0, after = 0;
Parallel.ForEach(Directory.GetFiles(here, "*_head.glb").Order(StringComparer.Ordinal), head =>
{
    string who = Path.GetFileName(head)[..^"_head.glb".Length]; if (args.Length > 0 && !args.Contains(who)) return;
    foreach (var (from, to) in new[] { (head, who + ".near"), (Path.Combine(here, who + "_hair.glb"), who + ".hair") })
    {
        using var file = File.OpenRead(from); var rig = Assets.ReadRig(file); string made = Path.Combine(assets, to); Near.Save(made, rig.Parts.Select((p, i) => Take(rig, p, to.EndsWith(".hair") && i == 0 && p.Name == "hair" ? 12 : p.Name == "bristles" ? 4 : 0))); long now = new FileInfo(made).Length; Interlocked.Add(ref before, file.Length); Interlocked.Add(ref after, now);
        // What comes out again must be what went in.
        using var again = File.OpenRead(made); var clock = System.Diagnostics.Stopwatch.StartNew(); var back = Near.Load(again, [.. rig.Bones]); double ms = clock.Elapsed.TotalMilliseconds;
        for (int i = 0; i < rig.Parts.Count; i++) { var (a, b) = (rig.Parts[i], back.Parts[i]); if (a.Name is not ("teeth" or "under" or "skin") && a.Mesh.Indices.Length != b.Mesh.Indices.Length || a.Morphs.Count != b.Morphs.Count) throw new InvalidDataException($"{to}: {a.Name} came back with other triangles."); }
        if (args.Length > 0) Console.WriteLine($"  {to} {file.Length / 1024} KB to {now / 1024} KB, {ms:0} ms, parts {string.Join(" ", rig.Parts.Select(p => $"{p.Name}:{p.Mesh.VertexCount}/{p.Mesh.Indices.Length / 3}/{p.Morphs.Count}"))}");
    }
});
Console.WriteLine($"  heads and hair: {before / 1e6:0.0} MB to {after / 1e6:0.0} MB");

static Near.Piece Take(SkinnedModel rig, SkinPart part, int row)
{
    var at = part.Mesh.Vertices.ToArray(); var shapes = new List<(string, Vector3[], Vector3[])>();
    if (part.Morphs.Count > 0)
    {
        var alone = new SkinnedModel([part], [.. rig.Bones], []); var pose = alone.CreatePose();
        foreach (string shape in part.Morphs)
        {
            var few = new float[alone.Morphs.Count]; few[alone.FindMorph(shape)] = 1; pose.SetMorphs(few); var now = pose.Meshes[0].Vertices; var by = new Vector3[at.Length]; var turns = new Vector3[at.Length];
            for (int i = 0; i < at.Length; i++) { by[i] = now[i].Position - at[i].Position; turns[i] = now[i].Normal - at[i].Normal; } shapes.Add((shape, by, turns));
        }
    }
    var piece = new Near.Piece(part.Name, at, [.. part.Mesh.Indices], [.. part.Influences], [.. part.Palette], [.. shapes], row); return part.Name is "teeth" or "under" ? Band(piece, part.Name == "teeth") : part.Name == "skin" && piece.Shapes.Length > 0 ? Parted(piece) : piece;
}
// Deep between the lips the skin of the upper one goes over into that of the lower one. With few triangles that fold lies before the teeth, and an open mouth hung full of brown rags. It is cut open there.
static Near.Piece Parted(Near.Piece old)
{
    var jaw = old.Shapes.First(s => s.Name == "jawOpen").By; var at = old.Vertices; var index = new List<uint>();
    for (int i = 0; i < old.Indices.Length; i += 3)
    {
        int a = (int)old.Indices[i], b = (int)old.Indices[i + 1], c = (int)old.Indices[i + 2]; float grows = MathF.Max((jaw[a] - jaw[b]).Length(), MathF.Max((jaw[b] - jaw[c]).Length(), (jaw[c] - jaw[a]).Length())); float open = (at[a].Color.X + at[b].Color.X + at[c].Color.X) / 3;
        if (grows > .0085f && open < .5f) { if (Environment.GetEnvironmentVariable("PARTED") != null) Console.WriteLine($"    cut {(at[a].Position + at[b].Position + at[c].Position) / 3 * 1000:0} grows {grows * 1000:0.0} open {open:0.00}"); continue; } if (Environment.GetEnvironmentVariable("PARTED") != null && grows > .0045f) Console.WriteLine($"    kept {(at[a].Position + at[b].Position + at[c].Position) / 3 * 1000:0} grows {grows * 1000:0.0} open {open:0.00}");
        index.AddRange([old.Indices[i], old.Indices[i + 1], old.Indices[i + 2]]);
    }
    return old with { Indices = [.. index] };
}
// Teeth are one light band with a round edge, as a brush would set them. Cut out one by one and with few triangles they were splinters. Whoever has lost two keeps the dark gap.
static Near.Piece Band(Near.Piece old, bool upper)
{
    var at = old.Vertices; float left = at.Min(v => v.Position.X), right = at.Max(v => v.Position.X), size = (right - left) / (upper ? .0475f : .0465f), middle = (left + right) / 2, front = at.Where(v => MathF.Abs(v.Position.X - middle) < .006f * size).Max(v => v.Position.Z), edge = upper ? at.Min(v => v.Position.Y) : at.Max(v => v.Position.Y);
    bool gone = !at.Any(v => MathF.Abs(v.Position.X - middle - (upper ? -.0205f : .0085f) * size) < .0016f && MathF.Abs(v.Position.Y - edge) < .0035f * size); const int columns = 14, rows = 4; var all = new Vertex[(columns + 1) * rows]; var near = new int[all.Length]; float down = upper ? 1 : -1;
    for (int c = 0; c <= columns; c++) for (int r = 0; r < rows; r++)
    {
        // From the gum over the face to the edge, and a little way back under it.
        float a = (c * 2f / columns - 1) * 1.25f, w = (upper ? .0215f : .0200f) * size, d = (upper ? .025f : .024f) * size; var out_ = Vector3.Normalize(new Vector3(MathF.Sin(a) * w, 0, MathF.Cos(a) * d)); float high = r switch { 0 => .0090f, 1 => .0040f, 2 => .0006f, _ => .0002f } * size, back = r switch { 0 => .0012f, 1 => 0, 2 => .0005f, _ => .0032f } * size; if (r >= 2) high += .0011f * size * MathF.Pow(MathF.Abs(a), 2);
        var p = new Vector3(middle + w * MathF.Sin(a), edge + down * high, front - d * (1 - MathF.Cos(a))) - out_ * back; int k = c * rows + r, best = 0; float far = 9; for (int i = 0; i < at.Length; i++) { float off = Vector3.DistanceSquared(at[i].Position, p); if (off < far) (far, best) = (off, i); }
        var way = Vector3.Normalize(out_ + new Vector3(0, r switch { 0 => .25f, 1 => 0, 2 => -.5f, _ => -1.6f } * down, 0)); near[k] = best; all[k] = at[best] with { Position = p, Normal = way, Color = at[best].Color with { X = r switch { 0 => .55f, 3 => .5f, _ => 1 } * (gone && c == (upper ? 4 : 9) ? .08f : 1) } };
    }
    var index = new List<uint>(); for (int c = 0; c < columns; c++) for (int r = 0; r + 1 < rows; r++) { uint a = (uint)(c * rows + r), b = a + rows; foreach (var (i, j, k) in new[] { (a, b, a + 1), (b, b + 1, a + 1) }) { var n = Vector3.Cross(all[j].Position - all[i].Position, all[k].Position - all[i].Position); index.AddRange(Vector3.Dot(n, all[i].Normal) > 0 ? [i, j, k] : [i, k, j]); } }
    return old with { Vertices = all, Indices = [.. index], Weights = [.. near.Select(i => old.Weights[i])], Shapes = [.. old.Shapes.Select(s => (s.Item1, near.Select(i => s.Item2[i]).ToArray(), new Vector3[all.Length]))] };
}
static string Here([CallerFilePath] string path = "") => path;
