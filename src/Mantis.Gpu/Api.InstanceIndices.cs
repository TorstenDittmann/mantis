using System.Text;
using System.Text.RegularExpressions;

namespace Mantis.Gpu;

// Draws whose instances stay where they are. A compute pass writes only which ones it wants, and the vertex stage reads
// them from a storage buffer. As with compact vertices, a pipeline is written once for whole instances in a vertex
// buffer, and drawing with indices builds a variant of it with a rewritten entry point.
public static unsafe partial class Api
{
    /// <summary>What the per-instance buffers of engine instances hold.</summary>
    public enum GPUInstanceLayout : byte
    {
        /// <summary>The 80-byte instance: four rows of the transform, then the tint.</summary>
        Full = 0,
        /// <summary>The place of the instance in a storage buffer, as one word.</summary>
        Index = 1,
        /// <summary>The place, then three floats that replace the last column of the transform's first three rows.</summary>
        IndexAndParts = 2
    }

    public const int GPUFullInstanceSize = 80;

    /// <summary>Bytes per instance of a layout.</summary>
    public static int GPUInstanceSize(GPUInstanceLayout layout) => layout switch
    {
        GPUInstanceLayout.Index => 4, GPUInstanceLayout.IndexAndParts => 16, _ => GPUFullInstanceSize
    };

    /// <summary>
    /// What the buffers of engine instances hold for the next draws of this pass, and the storage buffer that the indices
    /// name. Every pass starts with Full, which needs none.
    /// </summary>
    public static void SetGPUInstanceLayout(nint renderPass, GPUInstanceLayout layout, nint instances = 0)
    {
        var pass = Get<RenderPass>(renderPass);
        if (layout != GPUInstanceLayout.Full && pass.Instances.Handle != instances)
        {
            pass.Instances = (instances, Get<Buffer>(instances));
            pass.TexturesDirty = true;
        }
        if (pass.InstanceLayout == layout) return;
        pass.InstanceLayout = layout;
        pass.Variant = null;
        pass.BuffersDirty = true;
    }

    // Beside the bits of the vertex layout. The bind group layout only depends on whether there is a storage buffer.
    private const int InstanceBit = LayoutBit + 5;
    private const ulong InstanceMask = 3ul << InstanceBit, StorageBit = 1ul << InstanceBit;
    private static GPUInstanceLayout InstancesOf(ulong vertexSignature) => (GPUInstanceLayout)((vertexSignature & InstanceMask) >> InstanceBit);

    private static bool HoldsInstances(in GPUVertexBufferDescription buffer) =>
        buffer.InputRate == GPUVertexInputRate.Instance && buffer.Pitch == GPUFullInstanceSize;

    // The vertex stage's part of a variant's key: its textures and how its buffers store vertices and instances.
    private static ulong VertexSignature(RenderPass pass, Pipeline pipeline) =>
        WithLayout(Signature(pipeline.Vertex, pass.VertexTextures), pipeline.DrawsVertices ? pass.Layout : default)
        | (pipeline.DrawsInstances ? (ulong)pass.InstanceLayout << InstanceBit : 0);

    // The first buffer names the instance. Another one, with the previous transforms, holds the same for instances that
    // stand still, so the entry point reads it no more.
    private static uint IndexLocation(ReadOnlySpan<GPUVertexAttribute> attributes, ReadOnlySpan<GPUVertexBufferDescription> buffers)
    {
        uint slot = uint.MaxValue;
        foreach (var buffer in buffers) if (HoldsInstances(buffer)) slot = Math.Min(slot, buffer.Slot);
        return FirstLocation(attributes, slot);
    }

    private static uint FirstLocation(ReadOnlySpan<GPUVertexAttribute> attributes, uint slot)
    {
        uint location = uint.MaxValue;
        foreach (var attribute in attributes) if (attribute.BufferSlot == slot) location = Math.Min(location, attribute.Location);
        return location;
    }

    /// <summary>
    /// Rewrite a vertex shader's entry point to take the place of its instance, and read its rows from a storage buffer at
    /// this binding of the vertex textures' group.
    /// </summary>
    internal static string IndexedInstanceShader(string code, GPUInstanceLayout layout, uint binding,
        ReadOnlySpan<GPUVertexAttribute> attributes, ReadOnlySpan<GPUVertexBufferDescription> buffers)
    {
        const string Name = "mantis_instance", Rows = "mantis_instances";
        int entry = code.IndexOf("@vertex", StringComparison.Ordinal);
        int open = entry < 0 ? -1 : code.IndexOf('{', entry);
        if (open < 0) throw new InvalidOperationException("Expected a vertex entry point.");
        bool parts = layout == GPUInstanceLayout.IndexAndParts;
        string head = code[entry..open], index = parts ? Name + ".x" : Name;
        var body = new StringBuilder();
        foreach (var buffer in buffers)
        {
            if (!HoldsInstances(buffer)) continue;
            foreach (var attribute in attributes)
            {
                if (attribute.BufferSlot != buffer.Slot) continue;
                var match = Regex.Match(head, $@"@location\({attribute.Location}\)\s*(\w+)\s*:\s*vec4<f32>\s*,?\s*");
                if (!match.Success) continue;
                head = head.Remove(match.Index, match.Length);
                uint row = attribute.Offset / 16;
                string value = $"{Rows}[{index}].rows[{row}]";
                if (parts && row < 3) value = $"vec4<f32>({value}.xyz, bitcast<f32>({Name}.{"yzw"[(int)row]}))";
                body.Append($"\n    let {match.Groups[1].Value} = {value};");
            }
        }
        head = InputList().Replace(head, $"$0@location({IndexLocation(attributes, buffers)}) {Name}: {(parts ? "vec4<u32>" : "u32")}, ", 1);
        return $$"""
            {{code[..entry]}}struct MantisInstance {
                rows: array<vec4<f32>, 5>,
            }
            @group(0) @binding({{binding}})
            var<storage, read> {{Rows}}: array<MantisInstance>;

            {{head}}{{{body}}{{code[(open + 1)..]}}
            """;
    }
}
