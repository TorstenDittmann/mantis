using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>
    /// Store static meshes on the GPU in 24 to 32 bytes per vertex instead of 48, and indices in 16 bits where they fit.
    /// Positions stay exact. Each mesh gets the smallest form that keeps its colors and UVs, and keeps the full one when
    /// none does. Skinned meshes, interface meshes and meshes whose vertices change in place always keep it. Set it before
    /// the first draw. Off by default. See docs/mesh-memory.md.
    /// </summary>
    public bool CompactGeometry
    {
        get;
        set
        {
            field = value;
            if (value) _compactUsed = true;
        }
    }
    private static volatile bool _compactUsed;

    // The layout most meshes will have, so that pipelines compile for it first.
    private GPUVertexLayout WorldLayout => CompactGeometry ? GPUVertexLayout.Compact : GPUVertexLayout.Full;

    // How a store's data goes to the GPU: the vertex layout, or the index width.
    private readonly record struct GeometryForm(GPUVertexLayout Layout, bool Short);

    private GeometryForm FormOf(GeometryStore<Vertex> store) => new(
        !CompactGeometry || store.Precision == GeometryPrecision.Full || store.Revision != 0 ? GPUVertexLayout.Full
            : store.Precision == GeometryPrecision.Data ? CompactVertices.LayoutsOf(store).Data : CompactVertices.LayoutsOf(store).Color, false);
    private GeometryForm FormOf(GeometryStore<uint> store) => new(default, CompactGeometry && !store.Computed && CompactVertices.FitsShort(store));
    private GeometryForm FormOf(GeometryStore store) => store switch
    {
        GeometryStore<Vertex> vertices => FormOf(vertices),
        GeometryStore<uint> indices => FormOf(indices),
        _ => default
    };

    private static int BytesOf(GeometryStore store, GeometryForm form) => store switch
    {
        GeometryStore<Vertex> => checked(store.Length * GPUVertexSize(form.Layout)),
        GeometryStore<SkinWeights> => checked(store.Length * Unsafe.SizeOf<SkinWeights>()),
        _ => form.Short ? checked(store.Length * 2 + 3) & ~3 : checked(store.Length * sizeof(uint))
    };

    private static void Encode(GeometryStore store, GeometryForm form, uint[]? order, Span<byte> destination)
    {
        if (store is GeometryStore<Vertex> vertices) CompactVertices.Pack(vertices.Load(), form.Layout, destination);
        else if (store is GeometryStore<SkinWeights> weights) MemoryMarshal.AsBytes(weights.Load().AsSpan()).CopyTo(destination);
        else CompactVertices.Pack(order ?? ((GeometryStore<uint>)store).Load(), form.Short, destination);
    }

    // Bind a mesh's indices, and tell the pass how its bound vertices are stored.
    private void BindGeometry(nint pass, Mesh mesh, GeometryStore<uint> indices)
    {
        SetGPUVertexLayout(pass, mesh.Skin != null ? GPUVertexLayout.Full : _buffers[mesh.VertexStore].Form.Layout);
        var buffer = _buffers[indices];
        BindGPUIndexBuffer(pass, new GPUBufferBinding { Buffer = buffer.Handle },
            buffer.Form.Short ? GPUIndexElementSize.IndexElementSize16Bit : GPUIndexElementSize.IndexElementSize32Bit);
    }

    // Plan the draw of a mesh in the other layout too, when it stands still in some frames and moves in others.
    private void PlanOtherLayout(nint pass, Mesh mesh)
    {
        if (!_preparing || !CompactGeometry || !mesh.VertexStore.Morphs) return;
        var store = mesh.VertexStore;
        var current = _buffers[store].Form.Layout;
        var other = current != GPUVertexLayout.Full || store.Precision == GeometryPrecision.Full ? GPUVertexLayout.Full
            : store.Precision == GeometryPrecision.Data ? CompactVertices.LayoutsOf(store).Data : CompactVertices.LayoutsOf(store).Color;
        if (other == current) return;
        SetGPUVertexLayout(pass, other);
        DrawGPUIndexedPrimitives(pass, (uint)mesh.IndexCount, 1, 0, 0, 0);
        SetGPUVertexLayout(pass, current);
    }

    // What the programs of a mesh need from its vertex data.
    private static void RequirePrecision(Mesh mesh)
    {
        if (mesh.Skin != null || mesh.Ui != null) mesh.VertexStore.Require(GeometryPrecision.Full);
        else if (mesh.Shading != null) mesh.VertexStore.Require(GeometryPrecision.Data);
    }
}

/// <summary>Chooses and writes the compact vertex layouts of <see cref="GPUVertexLayout"/>.</summary>
internal static class CompactVertices
{
    // An eighth of a texel of a 1024 texture.
    private const float UvError = 1f / 8192;
    // Data that a surface shader reads from a color. Fixed point keeps it for values up to 32.
    private const float DataError = 1f / 2048;
    private const int DataExponent = 5;
    // Shaders normalize normals, but a length other than one changes what interpolation gives.
    private const float NormalError = 1e-3f;

    public sealed record Layouts(GPUVertexLayout Color, GPUVertexLayout Data);
    private sealed record IndexWidth(bool Short);
    private static readonly IndexWidth ShortIndices = new(true), WideIndices = new(false);

    /// <summary>The smallest layout for a mesh with ordinary colors, and for one whose colors may hold data.</summary>
    public static Layouts LayoutsOf(GeometryStore<Vertex> store)
    {
        if (store.Encoding is Layouts known) return known;
        var layouts = Choose(store.Load());
        store.Encoding = layouts;
        return layouts;
    }

    public static bool FitsShort(GeometryStore<uint> store)
    {
        if (store.Encoding is not IndexWidth) Learn(store, store.Load());
        return ((IndexWidth)store.Encoding!).Short;
    }

    /// <summary>Find the forms of data that the store itself does not hold.</summary>
    public static void Learn(GeometryStore<Vertex> store, Vertex[] vertices) => store.Encoding ??= Choose(vertices);
    public static void Learn(GeometryStore<uint> store, uint[] indices) =>
        store.Encoding ??= indices.AsSpan().ContainsAnyExceptInRange(0u, ushort.MaxValue) ? WideIndices : ShortIndices;

    public static Layouts Choose(ReadOnlySpan<Vertex> vertices)
    {
        const GPUVertexLayout Full = GPUVertexLayout.Full;
        var layout = GPUVertexLayout.Compact;
        // Whether bytes, half floats or fixed point lose data, and whether V is always zero.
        bool dataByte = false, dataHalf = false, dataFixed = false, scalar = true;
        foreach (ref readonly var v in vertices)
        {
            float length = v.Normal.LengthSquared();
            if (!(length == 0 || MathF.Abs(length - 1) <= 2 * NormalError)) return new(Full, Full);
            var uv = Vector2.Abs(v.UV);
            // NaN fails every comparison and keeps the full vertex.
            if (!(uv.X <= float.MaxValue && uv.Y <= float.MaxValue)) return new(Full, Full);
            if ((layout & GPUVertexLayout.WideUv) == 0 && !FitsUv(v.UV)) layout |= GPUVertexLayout.WideUv;
            var c = v.Color;
            var a = Vector4.Abs(c);
            float peak = MathF.Max(MathF.Max(a.X, a.Y), MathF.Max(a.Z, a.W));
            if (!(a.X <= 65504 && a.Y <= 65504 && a.Z <= 65504 && a.W <= 65504)) return new(Full, Full);
            if (MathF.Min(MathF.Min(c.X, c.Y), MathF.Min(c.Z, c.W)) < 0 || peak > 1) layout |= GPUVertexLayout.WideColor;
            // Only plain white and black survive eight bits as data, and half floats lose more the larger they are.
            if (!dataByte) dataByte = Lost(c, UnpackColor(PackColor(c)));
            if (!dataHalf) dataHalf = Lost(c, new((float)(Half)c.X, (float)(Half)c.Y, (float)(Half)c.Z, (float)(Half)c.W));
            if (!dataFixed) dataFixed = Exponent(c) > DataExponent;
            scalar &= v.UV.Y == 0;
        }
        if (scalar && (layout & GPUVertexLayout.WideUv) != 0) layout ^= GPUVertexLayout.WideUv | GPUVertexLayout.ScalarUv;
        if (!dataByte) return new(layout, layout);
        if (!dataHalf) return new(layout, layout | GPUVertexLayout.WideColor);
        if (dataFixed) return new(layout, Full);
        // The color takes the exponent that a packed UV needs.
        var data = layout & ~GPUVertexLayout.WideColor | GPUVertexLayout.FixedColor;
        if ((data & (GPUVertexLayout.WideUv | GPUVertexLayout.ScalarUv)) == 0) data |= scalar ? GPUVertexLayout.ScalarUv : GPUVertexLayout.WideUv;
        return new(layout, data);

        static bool Lost(Vector4 a, Vector4 b)
        {
            var d = Vector4.Abs(a - b);
            return !(d.X <= DataError && d.Y <= DataError && d.Z <= DataError && d.W <= DataError);
        }
    }

    private static bool FitsUv(Vector2 uv)
    {
        int exponent = Exponent(uv);
        if (exponent > 15) return false;
        var d = Vector2.Abs(UnpackUv(PackUv(uv, exponent), (uint)exponent << 28) - uv);
        return d.X <= UvError && d.Y <= UvError;
    }

    // The smallest power of two whose signed 16-bit fractions reach both coordinates, or 16.
    private static int Exponent(Vector2 uv) => Math.Max(Exponent(uv.X), Exponent(uv.Y));
    private static int Exponent(Vector4 color) => Math.Max(Exponent(color.AsVector2()), Exponent(new Vector2(color.Z, color.W)));
    private static int Exponent(float value)
    {
        int exponent = 0;
        while (exponent < 16 && Steps(value, exponent) is not (>= short.MinValue and <= short.MaxValue)) exponent++;
        return exponent;
    }

    private static float Steps(float value, int exponent) => MathF.Round(value * (32768f / (1 << exponent)));

    private static uint PackUv(Vector2 uv, int exponent) =>
        (ushort)(short)Steps(uv.X, exponent) | (uint)(ushort)(short)Steps(uv.Y, exponent) << 16;

    /// <summary>The same arithmetic as mantisUv in the vertex shader.</summary>
    internal static Vector2 UnpackUv(uint uv, uint normal) =>
        new Vector2((short)uv, (short)(uv >> 16)) * ((1u << (int)(normal >> 28)) / 32768f);

    private const int NormalSteps = 8191;

    internal static uint PackNormal(Vector3 n)
    {
        if (n == Vector3.Zero) return 0x2000; // -8192 in the low 14 bits
        n /= MathF.Abs(n.X) + MathF.Abs(n.Y) + MathF.Abs(n.Z);
        var o = new Vector2(n.X, n.Y);
        if (n.Z < 0) o = new((1 - MathF.Abs(n.Y)) * (n.X >= 0 ? 1 : -1), (1 - MathF.Abs(n.X)) * (n.Y >= 0 ? 1 : -1));
        int x = (int)MathF.Round(o.X * NormalSteps), y = (int)MathF.Round(o.Y * NormalSteps);
        return (uint)x & 0x3fff | ((uint)y & 0x3fff) << 14;
    }

    /// <summary>The same arithmetic as mantisNormal in the vertex shader.</summary>
    internal static Vector3 UnpackNormal(uint p)
    {
        int x = (int)(p << 18) >> 18, y = (int)(p << 4) >> 18;
        if (x == -8192) return Vector3.Zero;
        var o = new Vector2(x, y) / NormalSteps;
        float z = 1 - MathF.Abs(o.X) - MathF.Abs(o.Y), t = MathF.Max(-z, 0);
        return Vector3.Normalize(new(o.X + (o.X >= 0 ? -t : t), o.Y + (o.Y >= 0 ? -t : t), z));
    }

    // Square roots spread eight bits much as sRGB does, and keep zero and one exact.
    internal static uint PackColor(Vector4 c)
    {
        static uint Byte(float value) => (uint)MathF.Round(Math.Clamp(value, 0, 1) * 255);
        return Byte(MathF.Sqrt(MathF.Max(c.X, 0))) | Byte(MathF.Sqrt(MathF.Max(c.Y, 0))) << 8
            | Byte(MathF.Sqrt(MathF.Max(c.Z, 0))) << 16 | Byte(c.W) << 24;
    }

    internal static Vector4 UnpackColor(uint c)
    {
        var v = new Vector4(c & 255, c >> 8 & 255, c >> 16 & 255, c >> 24) / 255;
        return new(v.X * v.X, v.Y * v.Y, v.Z * v.Z, v.W);
    }

    public static void Pack(ReadOnlySpan<Vertex> vertices, GPUVertexLayout layout, Span<byte> destination)
    {
        if (layout == GPUVertexLayout.Full)
        {
            MemoryMarshal.AsBytes(vertices).CopyTo(destination);
            return;
        }
        bool wideColor = (layout & GPUVertexLayout.WideColor) != 0, fixedColor = (layout & GPUVertexLayout.FixedColor) != 0;
        bool wideUv = (layout & GPUVertexLayout.WideUv) != 0, scalarUv = (layout & GPUVertexLayout.ScalarUv) != 0;
        int stride = GPUVertexSize(layout), uvAt = wideColor || fixedColor ? 24 : 20;
        for (int i = 0; i < vertices.Length; i++)
        {
            ref readonly var v = ref vertices[i];
            var to = destination.Slice(i * stride, stride);
            uint normal = PackNormal(v.Normal);
            MemoryMarshal.Write(to, v.Position);
            if (wideColor)
            {
                var half = MemoryMarshal.Cast<byte, Half>(to.Slice(16, 8));
                (half[0], half[1], half[2], half[3]) = ((Half)v.Color.X, (Half)v.Color.Y, (Half)v.Color.Z, (Half)v.Color.W);
            }
            else if (fixedColor)
            {
                int exponent = Exponent(v.Color);
                normal |= (uint)exponent << 28;
                var parts = MemoryMarshal.Cast<byte, short>(to.Slice(16, 8));
                for (int c = 0; c < 4; c++) parts[c] = (short)Steps(v.Color[c], exponent);
            }
            else MemoryMarshal.Write(to[16..], PackColor(v.Color));
            if (scalarUv) MemoryMarshal.Write(to[uvAt..], v.UV.X);
            else if (wideUv) MemoryMarshal.Write(to[uvAt..], v.UV);
            else
            {
                int exponent = Exponent(v.UV);
                normal |= (uint)exponent << 28;
                MemoryMarshal.Write(to[uvAt..], PackUv(v.UV, exponent));
            }
            MemoryMarshal.Write(to[12..], normal);
        }
    }

    public static void Pack(ReadOnlySpan<uint> indices, bool narrow, Span<byte> destination)
    {
        if (!narrow)
        {
            MemoryMarshal.AsBytes(indices).CopyTo(destination);
            return;
        }
        var to = MemoryMarshal.Cast<byte, ushort>(destination);
        int i = 0;
        if (Vector.IsHardwareAccelerated)
        {
            for (; i <= indices.Length - Vector<ushort>.Count; i += Vector<ushort>.Count)
            {
                var low = new Vector<uint>(indices[i..]);
                var high = new Vector<uint>(indices[(i + Vector<uint>.Count)..]);
                Vector.Narrow(low, high).CopyTo(to[i..]);
            }
        }
        for (; i < indices.Length; i++) to[i] = (ushort)indices[i];
        // Buffers are whole words.
        if (to.Length > indices.Length) to[indices.Length..].Clear();
    }
}
