#!/usr/bin/env dotnet
// Cast the dog, the hind, the otter and the cat ahead, once for each distance and once for their shadows. It takes seconds, which nobody should wait for in the game.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hounds/bake.cs     Writes dog-touch.cast, dog-near.cast, dog-middle.cast, dog-far.cast, dog-shade.cast and the same for the hind, the otter and the cat, and find-NAME.cast for each thing on the trail, in Assets/Hounds.
// The game puts its own bones and materials on it and lets the fur grow, see Hounds/DogCoat.cs.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Great/Cast.cs
#:include ../../Hounds/Kept.cs
#:include ../../Hounds/Clay.cs
#:include ../../Hounds/DogBody.cs
#:include ../../Hounds/DogCoat.cs
#:include ../../Hounds/HindBody.cs
#:include ../../Hounds/OtterBody.cs
#:include ../../Hounds/CatBody.cs
#:include ../../Hounds/Craft.cs
#:include ../../Hounds/FindShapes.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Hounds;

Parallel.ForEach(DogBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"dog-{l.Name}.cast"), DogBody.Cast(l.Detail), DogBody.Bones));
Parallel.ForEach(HindBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"hind-{l.Name}.cast"), HindBody.Cast(l.Detail), HindBody.Bones));
Parallel.ForEach(OtterBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"otter-{l.Name}.cast"), OtterBody.Cast(l.Detail), OtterBody.Bones));
Parallel.ForEach(CatBody.Levels, l => Write(Path.Combine(Path.GetDirectoryName(Here())!, $"cat-{l.Name}.cast"), CatBody.Cast(l.Detail), CatBody.Bones));
// The things on the trail, once for each distance. Each is made as finely as its number of triangles allows.
(string Name, int Most, float Least)[] distances = [("touch", 36000, 0), ("near", 9000, .012f), ("far", 3600, .05f), ("shade", 1500, .09f)];
Parallel.ForEach(Finds.All, look =>
{
    var parts = distances.Select(d =>
    {
        float detail = 1, least = d.Least; var mesh = Finds.Make(look, detail, least)!;
        // It gets coarser first. When that is not enough, small things are left out.
        while (mesh.Indices.Length / 3 > d.Most && (detail > .12f || least < d.Least + .13f)) { if (detail > .12f) detail *= .86f; else least = MathF.Max(.02f, least * 1.25f); mesh = Finds.Make(look, detail, least)!; }
        return new SkinPart(d.Name, mesh, [0], [Matrix4x4.Identity], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), mesh.Vertices.Length)]);
    });
    Write(Path.Combine(Path.GetDirectoryName(Here())!, $"find-{look}.cast"), [.. parts], 1);
});
static string Here([CallerFilePath] string path = "") => path;

static void Write(string path, SkinPart[] parts, int _)
{
    string to = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", "..", "Assets", "Hounds")); Directory.CreateDirectory(to); path = Path.Combine(to, Path.GetFileNameWithoutExtension(path) + ".cast");
    Kept.Save(path, parts); Console.WriteLine($"{Path.GetFileName(path)}: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Mesh.Indices.Length / 3:N0}"))} triangles, {new FileInfo(path).Length / 1024:N0} KB");
}
