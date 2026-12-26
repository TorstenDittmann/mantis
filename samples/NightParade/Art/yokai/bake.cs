#!/usr/bin/env dotnet
// Cast the body of the kappa three times, for a face at arm's length, for a fight and for the other bank. It takes a few seconds, which nobody should wait for in the game.
// Usage: dotnet run -c Release --file samples/NightParade/Art/yokai/bake.cs     Writes kappa-near.cast, kappa-middle.cast and kappa-far.cast under Assets/Yokai, which are not in Git.
// The game puts its own bones and material on it, see KappaLook.Baked.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Yokai/Clay.cs
#:include ../../Yokai/Noise.cs
#:include ../../Yokai/KappaBody.cs
#:include ../../Great/Cast.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Great;
using MantisProject.Yokai;

string folder = Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Yokai"); Directory.CreateDirectory(folder);
foreach (var (name, fine) in ((string, float)[])[("near", 2.1f), ("middle", 3.1f), ("far", 4.8f)])
{
    // Where a point of the hide was in the resting body is where it is now, so only what it is made of is stored. A point of the eye also keeps where it is on the ball.
    var part = KappaBody.Build(null, fine).Parts[0]; string path = Path.GetFullPath(Path.Combine(folder, $"kappa-{name}.cast"));
    Cast.Save(path, [new(name, [.. part.Mesh.Vertices.ToArray().Select(v => v with { Color = v.Color.W == KappaBody.Ball ? v.Color : new Vector4(0, 0, 0, v.Color.W), UV = Vector2.Clamp(v.UV, default, Vector2.One) })], [.. part.Mesh.Indices], [.. part.Influences], [.. part.Palette], [])]);
    Console.WriteLine($"kappa-{name}.cast: {part.Mesh.Indices.Length / 3:N0} triangles, {new FileInfo(path).Length / 1024:N0} KB");
}
static string Here([CallerFilePath] string path = "") => path;
