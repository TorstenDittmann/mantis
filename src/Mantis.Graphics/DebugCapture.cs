using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private DebugView _debug;

    /// <summary>
    /// Draw one channel of the lit world instead of the shaded frame, such as normals or object IDs. The
    /// main camera then draws single-sampled without HDR, bloom, lens, fog or HUD. Changing the view
    /// rebuilds the lit pipelines. See docs/render-debug.md.
    /// </summary>
    public DebugView Debug
    {
        get => _debug;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (value == _debug) return;
            // Overdraw blends additively and every debug view needs exact single-sample bytes.
            bool rebuild = (value == DebugView.Overdraw) != (_debug == DebugView.Overdraw)
                || AntialiasLitScenes && (value == DebugView.None) != (_debug == DebugView.None);
            _debug = value;
            if (rebuild) ReleaseLitColor();
        }
    }

    /// <summary>Keep the RGBA bytes of each captured frame in <see cref="Pixels"/>, top row first.</summary>
    public bool KeepPixels { get; set; }
    /// <summary>
    /// The same frame as RGBA16F while <see cref="HdrOutputStatus"/> is active, otherwise null. Colors are sRGB encoded
    /// with one as white, and the encoding goes on above it. <see cref="Pixels"/> clips them at white.
    /// </summary>
    public Half[]? HdrPixels { get; private set; }
    /// <summary>The last frame read back with <see cref="KeepPixels"/>, or null.</summary>
    public byte[]? Pixels { get; private set; }

    /// <summary>Draw a frame and return its RGBA bytes, top row first, without writing a file.</summary>
    public byte[] Read(Scene scene)
    {
        bool keep = KeepPixels;
        KeepPixels = true;
        try
        {
            Draw(scene);
            return Pixels!;
        }
        finally { KeepPixels = keep; }
    }

    private bool DebugMotion => _debug == DebugView.Motion;

    // Overdraw counts each fragment that passes the depth test. Alpha keeps the cleared value.
    private GPUColorTargetBlendState DebugBlend() => new()
    {
        EnableBlend = true,
        SrcColorBlendFactor = GPUBlendFactor.One,
        DstColorBlendFactor = GPUBlendFactor.One,
        SrcAlphaBlendFactor = GPUBlendFactor.Zero,
        DstAlphaBlendFactor = GPUBlendFactor.One,
        ColorBlendOp = GPUBlendOp.Add,
        AlphaBlendOp = GPUBlendOp.Add
    };

    private void SaveRgba(string? path, byte[] rgba)
    {
        if (KeepPixels) Pixels = rgba;
        if (path is null) return;
        Png.Save(path, RenderWidth, RenderHeight, rgba);
    }

    // Motion captures replace the color with the encoded vectors of the same frame.
    private void SaveMotion(string? path)
    {
        var rgba = new byte[checked(RenderWidth * RenderHeight * 4)];
        if (MotionVectors is { } vectors) RenderDebug.EncodeMotion(vectors, RenderWidth, RenderHeight, rgba);
        SaveRgba(path, rgba);
    }

    private byte[] CopyDownload(nint mapped)
    {
        var rgba = new byte[checked(Width * Height * 4)];
        Marshal.Copy(mapped, rgba, 0, rgba.Length);
        return rgba;
    }
}
