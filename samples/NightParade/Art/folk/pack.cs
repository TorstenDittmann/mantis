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
    var jaw = old.Shapes.First(s => s.Name == "jawOpen").By; var at = old.Vertices.ToArray(); var index = new List<uint>(); var rim = new HashSet<int>(); float most = jaw.Max(v => v.Length()), jawFront = at.Max(v => v.Position.Z), middle = (at.Min(v => v.Position.X) + at.Max(v => v.Position.X)) / 2; float Lip(Vector3 p) => at.Max(v => MathF.Abs(v.Position.X - p.X) < .005f && MathF.Abs(v.Position.Y - p.Y) < .010f ? v.Position.Z : -9);
    for (int i = 0; i < old.Indices.Length; i += 3)
    {
        int a = (int)old.Indices[i], b = (int)old.Indices[i + 1], c = (int)old.Indices[i + 2]; float grows = MathF.Max((jaw[a] - jaw[b]).Length(), MathF.Max((jaw[b] - jaw[c]).Length(), (jaw[c] - jaw[a]).Length())); float open = (at[a].Color.X + at[b].Color.X + at[c].Color.X) / 3;
        float still = MathF.Min(jaw[a].Length(), MathF.Min(jaw[b].Length(), jaw[c].Length())), goes = MathF.Max(jaw[a].Length(), MathF.Max(jaw[b].Length(), jaw[c].Length())); bool lips = at[a].Position.Z > jawFront - .040f && MathF.Abs(at[a].Position.X - middle) < .016f; if (grows > .0085f && open < .5f || lips && still < .35f * most && goes > .55f * most) { foreach (int k in (int[])[a, b, c]) if (at[k].Color.X < .45f || at[k].Position.Z < Lip(at[k].Position) - .0035f) rim.Add(k); continue; }
        index.AddRange([old.Indices[i], old.Indices[i + 1], old.Indices[i + 2]]);
    }
    // Whatever else lies deep between the lips hangs before the dark as well.
    if (rim.Count > 0)
    {
        float mouth = rim.Average(k => at[k].Position.Y); var deep = Enumerable.Range(0, at.Length).Where(k => MathF.Abs(at[k].Position.X - middle) < .0195f && MathF.Abs(at[k].Position.Y - mouth) < .009f && at[k].Color.X < .36f && at[k].Position.Z > jawFront - .060f && at[k].Position.Z < Lip(at[k].Position) - .0030f).ToHashSet(); rim.UnionWith(deep);
        var kept = new List<uint>(); for (int i = 0; i < index.Count; i += 3) if (!(deep.Contains((int)index[i]) && deep.Contains((int)index[i + 1]) && deep.Contains((int)index[i + 2]))) kept.AddRange([index[i], index[i + 1], index[i + 2]]); index = kept;
    }
    // What is left of the fold goes back behind its own lip and into the dark, so that the edge of the mouth is the edge of the lips and not a row of rags.
    foreach (int k in rim)
    {
        // At the corners the lips are one, and nothing goes anywhere.
        float inner = Math.Clamp((.0195f - MathF.Abs(at[k].Position.X - middle)) / .008f, 0, 1); at[k] = at[k] with { Position = at[k].Position + new Vector3(0, jaw[k].Length() > most * .4f ? -.0045f : .0032f, jaw[k].Length() > most * .4f ? -.0080f : -.0040f) * inner, Color = at[k].Color with { X = 0 } };
    }
    return old with { Vertices = at, Indices = [.. index] };
}
// Teeth are one light band with a round edge, as a brush would set them. Cut out one by one and with few triangles they were splinters. Whoever has lost two keeps the dark gap.
static Near.Piece Band(Near.Piece old, bool upper)
{
    var at = old.Vertices; float left = at.Min(v => v.Position.X), right = at.Max(v => v.Position.X), size = (right - left) / (upper ? .0475f : .0465f), middle = (left + right) / 2, front = at.Where(v => MathF.Abs(v.Position.X - middle) < .006f * size).Max(v => v.Position.Z), edge = upper ? at.Min(v => v.Position.Y) : at.Max(v => v.Position.Y) - .0035f; // the lower row only shows in a wide open mouth
    bool gone = !at.Any(v => MathF.Abs(v.Position.X - middle - (upper ? -.0205f : .0085f) * size) < .0016f && MathF.Abs(v.Position.Y - edge - (upper ? 0 : .0035f)) < .0035f * size); const int columns = 14, rows = 4; var all = new Vertex[(columns + 1) * rows]; var near = new int[all.Length]; float down = upper ? 1 : -1;
    for (int c = 0; c <= columns; c++) for (int r = 0; r < rows; r++)
    {
        // From the gum over the face to the edge, and a little way back under it.
        float a = (c * 2f / columns - 1) * 1.25f, w = (upper ? .0215f : .0200f) * size, d = (upper ? .025f : .024f) * size; var out_ = Vector3.Normalize(new Vector3(MathF.Sin(a) * w, 0, MathF.Cos(a) * d)); float high = r switch { 0 => .0090f, 1 => .0040f, 2 => .0006f, _ => .0002f } * size, back = r switch { 0 => .0012f, 1 => 0, 2 => .0005f, _ => .0032f } * size; if (r >= 2) high += .0011f * size * MathF.Pow(MathF.Abs(a), 2);
        var p = new Vector3(middle + w * MathF.Sin(a), edge + down * high, front - d * (1 - MathF.Cos(a))) - out_ * back; int k = c * rows + r, best = 0; float far = 9; for (int i = 0; i < at.Length; i++) { float off = Vector3.DistanceSquared(at[i].Position, p); if (off < far) (far, best) = (off, i); }
        var way = Vector3.Normalize(out_ + new Vector3(0, r switch { 0 => .25f, 1 => 0, 2 => -.5f, _ => -1.6f } * down, 0)); near[k] = best; all[k] = at[best] with { Position = p, Normal = way, Color = at[best].Color with { X = r switch { 0 => .55f, 3 => .5f, _ => 1 } * (gone && c == (upper ? 4 : 9) ? .08f : 1) } };
    }
    var index = new List<uint>(); for (int c = 0; c < columns; c++) for (int r = 0; r + 1 < rows; r++) { uint a = (uint)(c * rows + r), b = a + rows; foreach (var (i, j, k) in new[] { (a, b, a + 1), (b, b + 1, a + 1) }) { var n = Vector3.Cross(all[j].Position - all[i].Position, all[k].Position - all[i].Position); index.AddRange(Vector3.Dot(n, all[i].Normal) > 0 ? [i, j, k] : [i, k, j]); } }
    int own = all.Length; if (!upper)
    {
        // Behind the teeth it is dark. Without it one looked through the open mouth at the sky. The lower teeth nobody misses, and what one paints is the upper row and the dark. The cloth of it hangs from the upper jaw, and its lower end goes down with the lower one.
        var more = new List<Vertex>(); var whose = new List<int>(); index.Clear(); own = 0; for (int c = 0; c <= 8; c++) for (int r = 0; r <= 3; r++) { float a = (c / 4f - 1) * 1.35f; var p = new Vector3(middle + r switch { 0 or 1 => .0235f, 2 => .0195f, _ => .0140f } * size * MathF.Sin(a), edge + r switch { 0 => .0155f, 1 => .0040f, 2 => -.0075f, _ => -.0165f } * size, front - (.0045f + .0007f * r * r) * size - .024f * size * (1 - MathF.Cos(a))); whose.Add(near[Math.Clamp(c * 2 - 1, 0, columns) * rows]); more.Add(at[whose[^1]] with { Position = p, Normal = Vector3.UnitZ, Color = at[whose[^1]].Color with { X = .015f } }); }
        for (int c = 0; c < 8; c++) for (int r = 0; r < 3; r++) { uint a = (uint)(own + c * 4 + r), b = a + 4; index.AddRange([a, a + 1, b, b, a + 1, b + 1]); } all = [.. more]; near = [.. whose];
    }
    return old with { Vertices = all, Indices = [.. index], Weights = [.. near.Select(i => old.Weights[i])], Shapes = [.. old.Shapes.Select(s => (s.Item1, near.Select((i, k) => s.Item2[i] * (k < own ? 1 : ((k - own) % 4) switch { 0 => 0, 1 => .35f, _ => 1 })).ToArray(), new Vector3[all.Length]))] };
}
static string Here([CallerFilePath] string path = "") => path;
