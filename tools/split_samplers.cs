// Rewrite combined GLSL samplers as the separate texture and sampler pairs WGSL needs.
// Usage: dotnet run tools/split_samplers.cs -- SOURCE OUTPUT [SOURCE OUTPUT ...]
//
// Sampler n of a set becomes texture binding 2n and sampler binding 2n + 1, and a macro keeps the
// original name usable in texture calls. The WebGPU device binds in the same order.
// src/Mantis.Graphics/Shaders/compile.sh runs this for every shader.
#:property PublishAot=false
using System.Text.RegularExpressions;

var files = args.SkipWhile(a => a == "--").ToArray();
if (files.Length == 0 || files.Length % 2 != 0)
{
    Console.Error.WriteLine("Usage: dotnet run tools/split_samplers.cs -- SOURCE OUTPUT [SOURCE OUTPUT ...]");
    return 2;
}
var pattern = new Regex(@"^(layout\([^)]*\)|SAMPLER\(\d+\))\s*uniform\s+sampler([23]D)\s+(\w+)\s*;", RegexOptions.Multiline);
for (var i = 0; i < files.Length; i += 2)
{
    var source = File.ReadAllText(files[i]).ReplaceLineEndings("\n");
    File.WriteAllText(files[i + 1], pattern.Replace(source, Split));
}
return 0;

static string Split(Match match)
{
    string layout = match.Groups[1].Value, kind = match.Groups[2].Value, name = match.Groups[3].Value, group;
    int index;
    var binding = Regex.Match(layout, @"binding\s*=\s*(\d+)");
    if (binding.Success)
        (index, group) = (int.Parse(binding.Groups[1].Value), Regex.Match(layout, @"set\s*=\s*(\d+)").Groups[1].Value);
    else
        (index, group) = (int.Parse(Regex.Match(layout, @"SAMPLER\((\d+)\)").Groups[1].Value), "2");
    return $"layout(set={group}, binding={2 * index}) uniform texture{kind} {name}Texture; "
        + $"layout(set={group}, binding={2 * index + 1}) uniform sampler {name}Sampler;\n"
        + $"#define {name} sampler{kind}({name}Texture, {name}Sampler)";
}
