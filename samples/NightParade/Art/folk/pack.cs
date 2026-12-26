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
        for (int i = 0; i < rig.Parts.Count; i++) { var (a, b) = (rig.Parts[i], back.Parts[i]); if (a.Mesh.Indices.Length != b.Mesh.Indices.Length || a.Morphs.Count != b.Morphs.Count) throw new InvalidDataException($"{to}: {a.Name} came back with other triangles."); }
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
    return new(part.Name, at, [.. part.Mesh.Indices], [.. part.Influences], [.. part.Palette], [.. shapes], row);
}
static string Here([CallerFilePath] string path = "") => path;
