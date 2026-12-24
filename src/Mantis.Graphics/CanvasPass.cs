using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Scene.Canvas: a light map, the picture at the size of its art, and the way into the window. It draws at the output's
// size after the world and before the HUD, so render scale and anti-aliasing never touch it. Without a canvas nothing
// here compiles, allocates or records anything, and the other passes are the same either way.
public partial class GpuHost
{
    // Frames that an image stays on the device after its last use.
    private const int CanvasImageFrames = 240;

    private sealed class CanvasImage
    {
        public nint Handle;
        public ulong Revision, Used;
    }

    private readonly Dictionary<Atlas, CanvasImage> _canvasImages = [];
    private readonly List<ImageRegion> _canvasRegions = [];
    private byte[] _canvasPatch = [];
    private ulong _canvasFrame;
    private nint _spritePipeline, _outputSpritePipeline, _light2DPipeline, _canvasPipeline, _spriteBuffer, _light2DBuffer, _shadowMap2D, _noLight;
    private int _spriteCapacity, _light2DCapacity;
    private nint _canvasTarget, _canvasLight;
    private (int Width, int Height) _canvasSize;

    // Matches the Canvas block in sprite.vert.wgsl and light2d.vert.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct CanvasUniforms
    {
        public Vector4 Size, Offset;
    }

    // Matches the Place block in canvas.vert.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct CanvasPlace
    {
        public Vector4 Area, View, Bars;
    }

    // Debug captures hold exact values of the world, so they stay free of it.
    private void DrawCanvas(nint commands, Scene scene)
    {
        if (scene.Canvas is not { } canvas || _debug != DebugView.None)
        {
            if (_canvasTarget != 0 && scene.Canvas == null) ReleaseCanvas(pipelines: false);
            return;
        }
        var frame = canvas.Frame;
        if (_canvasSize != (frame.TargetWidth, frame.TargetHeight))
        {
            ReleaseTarget(_canvasTarget);
            ReleaseTarget(_canvasLight);
            _canvasTarget = _canvasLight = 0;
            _canvasSize = (frame.TargetWidth, frame.TargetHeight);
        }
        const GPUTextureUsageFlags usage = GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler;
        if (_canvasTarget == 0) _canvasTarget = Target(frame.TargetWidth, frame.TargetHeight, Rgba, usage);
        if (canvas.HasLight && _canvasLight == 0) _canvasLight = Target(frame.TargetWidth, frame.TargetHeight, FloatColor, usage);
        _spritePipeline = _spritePipeline != 0 ? _spritePipeline : Pooled(new("sprite", Format: Rgba), () => BuildCanvasPipeline("sprite", 2, Rgba, 4, GPUBlendFactor.OneMinusSrcAlpha));
        _canvasPipeline = _canvasPipeline != 0 ? _canvasPipeline
            : Pooled(new("canvas", Format: _outputFormat), () => BuildCanvasPipeline("canvas", 1, _outputFormat, 0, GPUBlendFactor.OneMinusSrcAlpha));
        if (canvas.Lights.Length > 0 && _light2DPipeline == 0)
            _light2DPipeline = Pooled(new("light2d"), () => BuildCanvasPipeline("light2d", 1, FloatColor, 4, GPUBlendFactor.One));

        UploadCanvas(commands, canvas);
        if (canvas.HasLight) DrawCanvasLight(commands, canvas);

        var ground = canvas.Background ?? default;
        // Screen art goes straight into the window when the camera stands between two art pixels.
        bool exact = canvas.Output == (Width, Height), apart = exact && frame.Shift != default;
        if (apart && _outputSpritePipeline == 0)
            _outputSpritePipeline = Pooled(new("sprite", Format: _outputFormat), () => BuildCanvasPipeline("sprite", 2, _outputFormat, 4, GPUBlendFactor.OneMinusSrcAlpha));
        var pass = CanvasTargetPass(commands, _canvasTarget, new(ground.X * ground.W, ground.Y * ground.W, ground.Z * ground.W, ground.W));
        try { DrawSprites(commands, pass, _spritePipeline, canvas, apart ? false : null, new() { Size = new(frame.TargetWidth, frame.TargetHeight, 1, canvas.HasLight ? 1 : 0) }); }
        finally { EndGPURenderPass(pass); }

        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = Output, LoadOp = GPULoadOp.Load, StoreOp = GPUStoreOp.Store }];
        pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _canvasPipeline);
            Push(commands, PlaceCanvas(canvas, exact));
            ReadOnlySpan<GPUTextureSamplerBinding> picture = [new() { Texture = _canvasTarget, Sampler = UiSampler }];
            BindGPUFragmentSamplers(pass, 0, picture, 1);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            if (apart) DrawSprites(commands, pass, _outputSpritePipeline, canvas, true, new() { Size = new(Width, Height, frame.Scale, 0), Offset = new(frame.Left, frame.Top, 0, 0) });
        }
        finally { EndGPURenderPass(pass); }
    }

    private CanvasPlace PlaceCanvas(Canvas2D canvas, bool exact)
    {
        var frame = canvas.Frame;
        var bars = canvas.View.Fit == PixelFit.Bars ? new Vector4(canvas.BarColor, 1) : canvas.Background is { W: >= 1 } ground ? ground : default;
        if (exact)
            return new() { Area = new(frame.Left, frame.Top, frame.Width, frame.Height), View = new(frame.Shift, frame.Scale, frame.Scale < 1 ? 1 : 0), Bars = bars };
        // A capture of another size than the game drew for.
        Vector2 size = frame.Visible * frame.Unit;
        float scale = MathF.Min(Width / size.X, Height / size.Y);
        if (scale >= 1) scale = MathF.Floor(scale);
        size = Vector2.Min(new(MathF.Floor(size.X * scale + .5f), MathF.Floor(size.Y * scale + .5f)), new(Width, Height));
        return new() { Area = new(MathF.Floor((Width - size.X) / 2), MathF.Floor((Height - size.Y) / 2), size.X, size.Y), View = new(0, 0, scale, scale < 1 ? 1 : 0), Bars = bars };
    }

    private nint CanvasTargetPass(nint commands, nint target, Vector4 clear)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = target, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store, ClearColor = new() { R = clear.X, G = clear.Y, B = clear.Z, A = clear.W }
        }];
        return Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
    }

    private void DrawCanvasLight(nint commands, Canvas2D canvas)
    {
        var frame = canvas.Frame;
        var pass = CanvasTargetPass(commands, _canvasLight, new(canvas.Ambient, 1));
        try
        {
            if (canvas.Lights.Length == 0) return;
            BindGPUGraphicsPipeline(pass, _light2DPipeline);
            static float Part(float value) => value - 4 * MathF.Floor(value / 4);
            Push(commands, new CanvasUniforms { Size = new(frame.TargetWidth, frame.TargetHeight, 0, 0), Offset = new(Part(frame.Origin.X), Part(frame.Origin.Y), 0, 0) });
            ReadOnlySpan<GPUTextureSamplerBinding> shadows = [new() { Texture = _shadowMap2D != 0 ? _shadowMap2D : _noLight, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, shadows, 1);
            ReadOnlySpan<GPUBufferBinding> lamps = [new() { Buffer = _light2DBuffer }];
            BindGPUVertexBuffers(pass, 0, lamps, 1);
            DrawGPUPrimitives(pass, 6, (uint)canvas.Lights.Length, 0, 0);
            DrawCalls++;
        }
        finally { EndGPURenderPass(pass); }
    }

    // All segments, or only those of the screen or of the world.
    private void DrawSprites(nint commands, nint pass, nint pipeline, Canvas2D canvas, bool? screen, in CanvasUniforms uniforms)
    {
        if (canvas.Sprites.Length == 0) return;
        BindGPUGraphicsPipeline(pass, pipeline);
        Push(commands, uniforms);
        ReadOnlySpan<GPUBufferBinding> sprites = [new() { Buffer = _spriteBuffer }];
        BindGPUVertexBuffers(pass, 0, sprites, 1);
        nint sampler = canvas.View.Smooth ? UiSampler : _sampler, light = uniforms.Size.W != 0 ? _canvasLight : _noLight;
        foreach (ref readonly var segment in canvas.Segments)
        {
            if (screen is { } wanted && wanted != segment.Screen) continue;
            nint image = segment.Image.Feed is { } feed ? _views.TryGetValue(feed, out var view) ? view.Image : 0 : _canvasImages[segment.Image].Handle;
            if (image == 0) continue;
            ReadOnlySpan<GPUTextureSamplerBinding> bindings = [new() { Texture = image, Sampler = sampler }, new() { Texture = light, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, bindings, 2);
            DrawGPUPrimitives(pass, 6, (uint)segment.Count, 0, (uint)segment.First);
            DrawCalls++;
            Triangles += 2 * segment.Count;
        }
    }

    private void UploadCanvas(nint commands, Canvas2D canvas)
    {
        _canvasFrame++;
        var copy = Require(BeginGPUCopyPass(commands));
        try
        {
            if (_noLight == 0)
            {
                _noLight = Texture(1, 1, FloatColor, GPUTextureUsageFlags.Sampler);
                UploadToGPUTexture(copy, MemoryMarshal.AsBytes<Half>([Half.One, Half.One, Half.One, Half.One]), Region(_noLight, 1, 1));
            }
            Fill(copy, ref _spriteBuffer, ref _spriteCapacity, MemoryMarshal.AsBytes(canvas.Sprites));
            Fill(copy, ref _light2DBuffer, ref _light2DCapacity, MemoryMarshal.AsBytes(canvas.Lights));
            if (canvas.Shadows.Count > 0)
            {
                if (_shadowMap2D == 0) _shadowMap2D = Texture(ShadowMap2D.Width, ShadowMap2D.Rows, FloatColor, GPUTextureUsageFlags.Sampler);
                UploadToGPUTexture(copy, MemoryMarshal.AsBytes(canvas.Shadows.Texels), Region(_shadowMap2D, ShadowMap2D.Width, canvas.Shadows.Count));
            }
            foreach (ref readonly var segment in canvas.Segments)
                if (segment.Image.Feed == null) KeepCanvasImage(copy, segment.Image);
        }
        finally { EndGPUCopyPass(copy); }
        if (_canvasFrame % 60 != 0) return;
        foreach (var (image, resident) in _canvasImages)
        {
            if (_canvasFrame - resident.Used < CanvasImageFrames) continue;
            ReleaseGPUTexture(_device, resident.Handle);
            _canvasImages.Remove(image);
        }

        void Fill(nint copy, ref nint buffer, ref int capacity, ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length == 0) return;
            if (capacity < bytes.Length)
            {
                if (buffer != 0) ReleaseGPUBuffer(_device, buffer);
                capacity = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(bytes.Length, 1 << 14));
                buffer = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Usage = GPUBufferUsageFlags.Vertex, Size = (uint)capacity }));
            }
            bytes.CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = buffer, Size = (uint)bytes.Length }));
            UploadedBytes += bytes.Length;
        }
    }

    private void KeepCanvasImage(nint copy, Atlas image)
    {
        if (!_canvasImages.TryGetValue(image, out var resident)) _canvasImages.Add(image, resident = new());
        if (resident.Used == _canvasFrame) return;
        resident.Used = _canvasFrame;
        bool created = resident.Handle == 0;
        if (!created && resident.Revision == image.Revision) return;
        if (image.Pixels.Length != checked(image.Width * image.Height * 4)) throw new ArgumentException("An image must contain one RGBA8 pixel per texel.");
        if (created)
        {
            resident.Handle = Texture(image.Width, image.Height, Rgba, GPUTextureUsageFlags.Sampler);
            _canvasRegions.Clear();
            _canvasRegions.Add(new(0, 0, image.Width, image.Height));
        }
        else image.Changes.Since(resident.Revision, _canvasRegions);
        resident.Revision = image.Revision;
        foreach (var region in _canvasRegions)
        {
            int row = region.Width * 4, bytes = row * region.Height;
            if (_canvasPatch.Length < bytes) _canvasPatch = new byte[bytes];
            for (int y = 0; y < region.Height; y++)
                image.Pixels.AsSpan(((region.Y + y) * image.Width + region.X) * 4, row).CopyTo(_canvasPatch.AsSpan(y * row));
            UploadToGPUTexture(copy, _canvasPatch.AsSpan(0, bytes), Region(resident.Handle, region.Width, region.Height) with { X = (uint)region.X, Y = (uint)region.Y });
            UploadedBytes += bytes;
        }
    }

    // Premultiplied colors over what is there, or added to it. Attributes are vectors of an instance.
    private nint BuildCanvasPipeline(string name, uint samplers, GPUTextureFormat format, int attributeCount, GPUBlendFactor under)
    {
        nint vertex = EngineShader($"{name}.vert", GPUShaderStage.Vertex, 0, 1), fragment = 0;
        try
        {
            fragment = EngineShader($"{name}.frag", GPUShaderStage.Fragment, samplers, 0);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName(name, null, GPUSampleCount.SampleCount1, null),
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = false, EnableDepthWrite = false },
                TargetInfo = new() { HasDepthStencilTarget = false }
            };
            GPUVertexBufferDescription[] buffers = attributeCount == 0 ? []
                : [new() { Slot = 0, Pitch = (uint)attributeCount * 16, InputRate = GPUVertexInputRate.Instance }];
            GPUVertexAttribute[] attributes = [.. Enumerable.Range(0, attributeCount).Select(i => Attribute((uint)i, 0, (uint)i * 16))];
            ReadOnlySpan<GPUColorTargetDescription> targets = [new()
            {
                Format = format,
                BlendState = new()
                {
                    EnableBlend = true,
                    SrcColorBlendFactor = GPUBlendFactor.One, DstColorBlendFactor = under,
                    SrcAlphaBlendFactor = GPUBlendFactor.One, DstAlphaBlendFactor = under,
                    ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
                }
            }];
            return Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    private void ReleaseCanvas(bool pipelines)
    {
        ReleaseTarget(_canvasTarget);
        ReleaseTarget(_canvasLight);
        foreach (var (_, resident) in _canvasImages) ReleaseGPUTexture(_device, resident.Handle);
        _canvasImages.Clear();
        if (_spriteBuffer != 0) ReleaseGPUBuffer(_device, _spriteBuffer);
        if (_light2DBuffer != 0) ReleaseGPUBuffer(_device, _light2DBuffer);
        if (_shadowMap2D != 0) ReleaseGPUTexture(_device, _shadowMap2D);
        if (_noLight != 0) ReleaseGPUTexture(_device, _noLight);
        _canvasTarget = _canvasLight = _spriteBuffer = _light2DBuffer = _shadowMap2D = _noLight = 0;
        _spriteCapacity = _light2DCapacity = 0;
        _canvasSize = default;
        if (!pipelines) return;
        if (_spritePipeline != 0) ReleasePipeline(_spritePipeline);
        if (_light2DPipeline != 0) ReleasePipeline(_light2DPipeline);
        ReleaseCanvasOutput();
        _spritePipeline = _light2DPipeline = 0;
    }

    // The programs that draw into the output, whose format changes with HDR.
    private void ReleaseCanvasOutput()
    {
        if (_canvasPipeline != 0) ReleasePipeline(_canvasPipeline);
        if (_outputSpritePipeline != 0) ReleasePipeline(_outputSpritePipeline);
        _canvasPipeline = _outputSpritePipeline = 0;
    }
}
