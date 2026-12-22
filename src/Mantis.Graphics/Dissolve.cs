using System.Text.RegularExpressions;
using Mantis.Gpu;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Instances of a resident page that change their level or reach the end of their distance dissolve: both levels draw,
// each into its part of a fine pattern, so together they fill every pixel once. Only those instances draw with programs
// that leave out pixels. The others keep the GPU's early depth test. The compute pass writes the part into the last row
// of the transform, which is free in an affine one. See resident.comp.wgsl.
//
// The programs are made here from the compiled ones, so surfaces prepared before need no new preparation. Depth, motion
// and color use the same pixel position and therefore leave out the same pixels.
public partial class GpuHost
{
    // Free in every program but those of surfaces prepared for an early engine, which fill all 16 slots.
    private const string PartSlot = "@location(13)";
    private const string PartInput = PartSlot + " @interpolate(flat) mantisPart: vec3<f32>";

    private static readonly Regex Entry = new(@"fn main\((.*?)\) (?:-> (.*?) )?\{\r?\n", RegexOptions.Singleline | RegexOptions.CultureInvariant);
    private static readonly Regex ModelRow = new(@"= ((?:previousModel|model)[012]_);", RegexOptions.CultureInvariant);
    private static readonly Regex PixelInput = new(@"@builtin\(position\) (\w+):", RegexOptions.CultureInvariant);

    // An old prepared surface switches its levels at once.
    private static bool CanDissolve(Mesh mesh) => mesh.Shading is not { Shader: var shader } ||
        (mesh.Maps != null ? shader.MappedWgsl! : shader.Wgsl).Contains("struct MantisDraw {", StringComparison.Ordinal);

    /// <summary>Pass the part on, and give the program a clean transform.</summary>
    internal static string DissolveVertex(string code)
    {
        const string position = "@builtin(position) @invariant vec4<f32>";
        var entry = Entry.Match(code);
        if (!entry.Success || code.Contains(PartSlot + " @interpolate(flat) member", StringComparison.Ordinal))
            throw new InvalidOperationException("This vertex program cannot dissolve.");
        string head = code[..entry.Index], main = ModelRow.Replace(code[entry.Index..], "= vec4<f32>($1.xyz, 0f);");
        const string part = "vec3<f32>(model0_.w, model1_.w, model2_.w)";
        if (entry.Groups[2].Value == position)
        {
            head = head.Replace("@vertex", "struct VertexOutput {\n    @builtin(position) @invariant position: vec4<f32>,\n    " +
                PartInput + ",\n}\n\n@vertex", StringComparison.Ordinal);
            main = main.Replace("-> " + position, "-> VertexOutput", StringComparison.Ordinal);
            main = Regex.Replace(main, @"return (\w+);", $"return VertexOutput($1, {part});");
        }
        else
        {
            int start = head.IndexOf("struct VertexOutput {", StringComparison.Ordinal), end = head.IndexOf('}', start);
            head = head.Insert(end, "    " + PartInput + ",\n");
            main = Regex.Replace(main, @"return VertexOutput\((.*)\);", $"return VertexOutput($1, {part});");
        }
        return head + main;
    }

    /// <summary>Leave out the pixels of a fragment program that do not belong to the part.</summary>
    internal static string DissolveFragment(string code)
    {
        var entry = Entry.Match(code);
        if (!entry.Success || code.Contains(PartSlot, StringComparison.Ordinal))
            throw new InvalidOperationException("This fragment program cannot dissolve.");
        var inputs = entry.Groups[1];
        string added = (inputs.Length == 0 ? "" : ", ") + PartInput, pixel = PixelInput.Match(inputs.Value) is { Success: true } known
            ? known.Groups[1].Value : "mantisPixel";
        if (pixel == "mantisPixel") added += ", @builtin(position) mantisPixel: vec4<f32>";
        return code.Insert(entry.Index + entry.Length, $"    mantisDissolve({pixel}.xy, mantisPart);\n").Insert(inputs.Index + inputs.Length, added) + """

            // Interleaved gradient noise, which spreads the values of 0 to 1 evenly over any few neighboring pixels.
            fn mantisDissolve(pixel: vec2<f32>, part: vec3<f32>) {
                let noise = fract(52.9829189f * fract(dot(floor(pixel), vec2<f32>(0.06711056f, 0.00583715f))) + part.z);
                if (noise < part.x || noise >= part.y) {
                    discard;
                }
            }

            """;
    }

    private static byte[] DissolveShader(byte[] code, GPUShaderStage stage)
    {
        string text = System.Text.Encoding.UTF8.GetString(code);
        return System.Text.Encoding.UTF8.GetBytes(stage == GPUShaderStage.Vertex ? DissolveVertex(text) : DissolveFragment(text));
    }
}
