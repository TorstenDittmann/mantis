using System.Text;
using System.Text.RegularExpressions;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// Compact forms of the engine's 48-byte vertex. A pipeline is written once for the full vertex. Drawing with
// another layout builds a variant of it: the same shader with a decoder in front, and other vertex attributes.
public static unsafe partial class Api
{
    /// <summary>
    /// How a vertex buffer stores position, normal, color and UV. Compact is 24 bytes: the position as three floats,
    /// the normal in 28 bits, RGBA8 color with square-root RGB, and two 16-bit UVs that share a 4-bit exponent stored
    /// beside the normal. The other flags go with Compact. Wide and fixed-point parts each add four bytes.
    /// </summary>
    [Flags]
    public enum GPUVertexLayout : byte
    {
        /// <summary>The 48-byte vertex, all 32-bit floats.</summary>
        Full = 0,
        Compact = 1,
        /// <summary>Color as four half floats.</summary>
        WideColor = 2,
        /// <summary>UV as two floats.</summary>
        WideUv = 4,
        /// <summary>Color as four signed 16-bit parts that use the exponent. The UV must be wide or scalar then.</summary>
        FixedColor = 8,
        /// <summary>U as one float. V is zero.</summary>
        ScalarUv = 16
    }

    public const int GPUFullVertexSize = 48;

    /// <summary>Bytes per vertex of a layout.</summary>
    public static int GPUVertexSize(GPUVertexLayout layout) => layout == GPUVertexLayout.Full ? GPUFullVertexSize
        : 24 + ((layout & (GPUVertexLayout.WideColor | GPUVertexLayout.FixedColor)) != 0 ? 4 : 0) + ((layout & GPUVertexLayout.WideUv) != 0 ? 4 : 0);

    /// <summary>The layout of the per-vertex buffers that the next draws of this pass bind. Every pass starts with Full.</summary>
    public static void SetGPUVertexLayout(nint renderPass, GPUVertexLayout layout)
    {
        var pass = Get<RenderPass>(renderPass);
        if (pass.Layout == layout) return;
        pass.Layout = layout;
        pass.Variant = null;
        pass.BuffersDirty = true;
    }

    // The vertex stage never samples depth arrays, so their bits of its signature hold the layout.
    private const int LayoutBit = DepthArrayBit;
    private const ulong LayoutMask = 31ul << LayoutBit;
    private static GPUVertexLayout LayoutOf(ulong vertexSignature) => (GPUVertexLayout)((vertexSignature & LayoutMask) >> LayoutBit);
    private static ulong WithLayout(ulong vertexSignature, GPUVertexLayout layout) => vertexSignature | ((ulong)layout << LayoutBit);

    // Buffers that hold engine vertices. The second one of a motion pipeline holds the previous positions.
    private static bool HoldsVertices(in GPUVertexBufferDescription buffer) =>
        buffer.InputRate == GPUVertexInputRate.Vertex && buffer.Pitch == GPUFullVertexSize;

    private static (N.VertexFormat Format, uint Offset) CompactAttribute(uint offset, GPUVertexLayout layout)
    {
        bool Has(GPUVertexLayout flag) => (layout & flag) != 0;
        return offset switch
        {
            0 => (N.VertexFormat.Float32x3, 0),
            12 => (N.VertexFormat.Uint32, 12),
            24 => (Has(GPUVertexLayout.WideColor) ? N.VertexFormat.Float16x4 : Has(GPUVertexLayout.FixedColor) ? N.VertexFormat.Sint16x4
                : N.VertexFormat.Unorm8x4, 16),
            40 => (Has(GPUVertexLayout.WideUv) ? N.VertexFormat.Float32x2 : Has(GPUVertexLayout.ScalarUv) ? N.VertexFormat.Float32
                : N.VertexFormat.Uint32, Has(GPUVertexLayout.WideColor | GPUVertexLayout.FixedColor) ? 24u : 20u),
            _ => throw new InvalidOperationException($"No compact attribute replaces the one at byte {offset} of a vertex.")
        };
    }

    // The vertex module for the layouts in a signature with a reference for the caller, compiled on first use and kept with the device.
    // Builder threads call this too.
    private static nint LoadVertexModule(Pipeline pipeline, ulong signature, out double ms)
    {
        var (device, shader) = (pipeline.Device, pipeline.Vertex);
        var (layout, instances) = (LayoutOf(signature), InstancesOf(signature));
        if (layout == GPUVertexLayout.Full && instances == GPUInstanceLayout.Full) return LoadModule(device, shader, out ms);
        var code = shader.Code ??= device.Cache is { } cache && shader.Hash is { } hash ? File.ReadAllBytes(ShaderPath(cache, hash))
            : throw new InvalidOperationException("The text of a vertex shader is missing.");
        var key = (shader.Hash ?? Hash(code), layout, instances);
        ShaderSource? source;
        bool added = false;
        lock (device.CompactModules)
            if (added = !device.CompactModules.TryGetValue(key, out source))
                device.CompactModules.Add(key, source = new(
                    () =>
                    {
                        string text = Encoding.UTF8.GetString(code);
                        if (layout != GPUVertexLayout.Full) text = CompactVertexShader(text, layout);
                        if (instances != GPUInstanceLayout.Full)
                            text = IndexedInstanceShader(text, instances, 2 * shader.Samplers, pipeline.Attributes, pipeline.Buffers);
                        return Encoding.UTF8.GetBytes(text);
                    }, null) { Recorded = true });
        // The recipe names the original text, which nothing compiles when every mesh is compact.
        if (added && device.Cache is { } store && shader.Hash is { } original)
            lock (store.Modules) StoreText(device, store, original, code);
        return source!.Load(device, out ms);
    }

    /// <summary>Rewrite a vertex shader's entry point to take compact normals, colors and UVs, and decode them first.</summary>
    internal static string CompactVertexShader(string code, GPUVertexLayout layout)
    {
        int entry = code.IndexOf("@vertex", StringComparison.Ordinal);
        int open = entry < 0 ? -1 : code.IndexOf('{', entry);
        if (open < 0) throw new InvalidOperationException("Expected a vertex entry point.");
        string head = code[entry..open], body = "";
        const string Normal = "mantis_packed_normal", Color = "mantis_packed_color", Uv = "mantis_packed_uv";
        bool Has(GPUVertexLayout flag) => (layout & flag) != 0;
        if (Input(1, "vec3<f32>", "u32", Normal) is { } normal) body += $"\n    let {normal} = mantisNormal({Normal});";
        else head = InputList().Replace(head, $"$0@location(1) {Normal}: u32, ", 1);
        if (Has(GPUVertexLayout.FixedColor))
        {
            if (Input(2, "vec4<f32>", "vec4<i32>", Color) is { } data)
                body += $"\n    let {data} = vec4<f32>({Color}) * mantisStep({Normal});";
        }
        else if (!Has(GPUVertexLayout.WideColor) && Input(2, "vec4<f32>", "vec4<f32>", Color) is { } color)
            body += $"\n    let {color} = vec4<f32>({Color}.rgb * {Color}.rgb, {Color}.a);";
        if (Has(GPUVertexLayout.ScalarUv))
        {
            if (Input(3, "vec2<f32>", "f32", Uv) is { } u) body += $"\n    let {u} = vec2<f32>({Uv}, 0f);";
        }
        else if (!Has(GPUVertexLayout.WideUv) && Input(3, "vec2<f32>", "u32", Uv) is { } coordinates)
            body += $"\n    let {coordinates} = mantisUv({Uv}, {Normal});";
        return code[..entry] + Decoders + head + "{" + body + code[(open + 1)..];

        string? Input(int location, string type, string packed, string name)
        {
            var match = Regex.Match(head, $@"@location\({location}\)\s*(\w+)\s*:\s*{Regex.Escape(type)}");
            if (!match.Success) return null;
            head = head[..match.Index] + $"@location({location}) {name}: {packed}" + head[(match.Index + match.Length)..];
            return match.Groups[1].Value;
        }
    }

    [GeneratedRegex(@"fn\s+\w+\s*\(")]
    private static partial Regex InputList();

    // Bits 0 to 13 and 14 to 27 hold the signed octahedral coordinates. -8192 in the first marks a zero normal. Bits 28
    // to 31 hold an exponent for the UV or a fixed-point color, whose signed 16-bit parts count steps of
    // 2^exponent / 32768.
    private const string Decoders = """
        fn mantisNormal(p: u32) -> vec3<f32> {
            let q = vec2<i32>(bitcast<i32>(p << 18u) >> 18u, bitcast<i32>(p << 4u) >> 18u);
            if (q.x == -8192i) { return vec3<f32>(0f, 0f, 0f); }
            let o = vec2<f32>(q) / 8191f;
            let z = 1f - abs(o.x) - abs(o.y);
            let t = max(-z, 0f);
            return normalize(vec3<f32>(o.x + select(t, -t, o.x >= 0f), o.y + select(t, -t, o.y >= 0f), z));
        }

        fn mantisUv(uv: u32, normal: u32) -> vec2<f32> {
            let q = vec2<i32>(bitcast<i32>(uv << 16u) >> 16u, bitcast<i32>(uv) >> 16u);
            return vec2<f32>(q) * mantisStep(normal);
        }

        fn mantisStep(normal: u32) -> f32 {
            return f32(1u << (normal >> 28u)) / 32768f;
        }


        """;
}
