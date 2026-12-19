using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>The page's canvas in the browser. gpu.js chose it when the page installed the WebGPU imports.</summary>
public sealed class CanvasWindow : IGpuWindow
{
    public SurfaceSource Surface() => new(SurfaceKind.Canvas, 0, 0);
    public (uint Width, uint Height) Pixels() => GetCanvasPixels();
    public void Dispose() { }
}
