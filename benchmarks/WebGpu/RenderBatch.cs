using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Mantis.Gpu.Native;

// Experimental browser imports for SCALE-07. One synchronous recording thread, one pass per
// chunk. Only hold handles until the next release. The JS consumer never retains a heap view.
[SupportedOSPlatform("browser")]
internal static unsafe partial class RenderBatch
{
    private static readonly int[] Words = new int[1024];
    private static int _used;
    private static nint _pass;

    [JSImport("renderBatch", "mantis-gpu")]
    private static partial void Replay(nint pass, nint words, int count);

    private static void Flush()
    {
        int count = _used;
        if (count == 0) return;
        _used = 0;
        fixed (int* start = Words) Replay(_pass, (nint)start, count);
    }

    // Opcode followed by its arguments, see replay.js. Reserve the whole command before writing.
    private static int Start(nint pass, int opcode, int length)
    {
        if (pass != _pass || _used + length > Words.Length) Flush();
        _pass = pass;
        int at = _used;
        _used += length;
        Words[at] = opcode;
        return at + 1;
    }

    public static void RenderPassEncoderDraw(nint pass, int vertices, int instances, int first, int instance)
    {
        int i = Start(pass, 1, 5);
        Words[i] = vertices;
        Words[i + 1] = instances;
        Words[i + 2] = first;
        Words[i + 3] = instance;
    }

    public static void RenderPassEncoderDrawIndexed(nint pass, int indices, int instances, int first, int vertex, int instance)
    {
        int i = Start(pass, 2, 6);
        Words[i] = indices;
        Words[i + 1] = instances;
        Words[i + 2] = first;
        Words[i + 3] = vertex;
        Words[i + 4] = instance;
    }

    public static void RenderPassEncoderSetBindGroup(nint pass, int index, nint group, nint count, nint offsets)
    {
        if ((nuint)count > (nuint)(Words.Length - 4))
        {
            Flush();
            Browser.RenderPassEncoderSetBindGroup(pass, index, group, count, offsets);
            return;
        }
        int i = Start(pass, 3, 4 + (int)count);
        Words[i] = index;
        Words[i + 1] = (int)group;
        Words[i + 2] = (int)count;
        // Offsets are stack memory at the call site.
        new ReadOnlySpan<int>((void*)offsets, (int)count).CopyTo(Words.AsSpan(i + 3));
    }

    public static void RenderPassEncoderSetPipeline(nint pass, nint pipeline)
    {
        int i = Start(pass, 4, 2);
        Words[i] = (int)pipeline;
    }

    // Rare state changes and indirect draws take the original path in order, including 64-bit ranges.
    public static void RenderPassEncoderSetVertexBuffer(nint pass, int slot, nint buffer, long offset, long size)
    {
        Flush();
        Browser.RenderPassEncoderSetVertexBuffer(pass, slot, buffer, offset, size);
    }

    public static void RenderPassEncoderSetIndexBuffer(nint pass, nint buffer, int format, long offset, long size)
    {
        Flush();
        Browser.RenderPassEncoderSetIndexBuffer(pass, buffer, format, offset, size);
    }

    public static void RenderPassEncoderSetViewport(nint pass, float x, float y, float w, float h, float min, float max)
    {
        Flush();
        Browser.RenderPassEncoderSetViewport(pass, x, y, w, h, min, max);
    }

    public static void RenderPassEncoderSetScissorRect(nint pass, int x, int y, int w, int h)
    {
        Flush();
        Browser.RenderPassEncoderSetScissorRect(pass, x, y, w, h);
    }

    public static void RenderPassEncoderDrawIndexedIndirect(nint pass, nint buffer, uint offset)
    {
        Flush();
        Browser.RenderPassEncoderDrawIndexedIndirect(pass, buffer, offset);
    }

    public static void RenderPassEncoderEnd(nint pass) { Flush(); Browser.RenderPassEncoderEnd(pass); }
    public static void RenderPassEncoderRelease(nint pass) { Flush(); Browser.RenderPassEncoderRelease(pass); }
    public static void BufferRelease(nint buffer) { Flush(); Browser.BufferRelease(buffer); }
    public static void BindGroupRelease(nint group) { Flush(); Browser.BindGroupRelease(group); }
    public static void RenderPipelineRelease(nint pipeline) { Flush(); Browser.RenderPipelineRelease(pipeline); }
    public static void CommandEncoderRelease(nint encoder) { Flush(); Browser.CommandEncoderRelease(encoder); }
}
