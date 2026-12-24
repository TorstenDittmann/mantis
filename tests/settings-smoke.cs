// Change multisampling and anisotropic filtering between frames, as a settings screen does. Every picture must equal that
// of a renderer which started with the same settings.
// Usage: dotnet run tests/settings-smoke.cs
// CI post: Change multisampling and texture filtering between frames on Vulkan
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-settings-");
    string native = Path.Combine(scratch.Path, "native");
    RenderProbe.Build(native, "settings", web: false);
    var rows = RenderProbe.Native(native, TimeSpan.FromSeconds(120), []).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(r => r.Trim().Split(' ')).ToArray();
    foreach (var row in rows) Console.WriteLine(string.Join(' ', row));
    Check.Equal(6, rows.Length);
    Check.That(rows.All(r => r[3] == "True"), "A changed setting draws another picture than a fresh renderer.");
    string Hash(int i) => rows[i][4];
    Check.That(rows[0][2] == "1" && rows[1][2] == "4" && rows[3][2] == "1", "samples");
    // Back at the first settings, the first picture returns. The textures ask for no anisotropy of their own.
    Check.That(Hash(0) == Hash(5) && Hash(0) == Hash(4), "restored");
    Check.Equal(4, rows.Select(r => r[4]).Distinct().Count());
    return Task.CompletedTask;
});
