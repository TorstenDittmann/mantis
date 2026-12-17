using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Surface = Mantis.Rendering.Surface;
using static SDL3.SDL;

namespace Mantis.Sdl;

/// <summary>Owns SDL on the calling thread. Use one host at a time.</summary>
public sealed partial class SdlHost : IDisposable
{
    private const GPUTextureFormat Rgba = GPUTextureFormat.R8G8B8A8Unorm;
    private const GPUTextureFormat Depth = GPUTextureFormat.D32Float;
    private readonly nint _device, _window, _color, _depth, _sampler, _pipeline;
    private bool _claimed, _disposed;
    private nint _download;

    public int Width { get; }
    public int Height { get; }
    public string Driver { get; }
    public int DrawCalls { get; private set; }
    /// <summary>Geometry, instance and atlas payload for the last draw, excluding camera uniforms.</summary>
    public int UploadedBytes { get; private set; }

    public SdlHost(int width, int height, bool offscreen) : this(width, height, offscreen, "Mantis") { }

    public SdlHost(int width, int height, bool offscreen, string title)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        try
        {
            if (offscreen)
                Check(SetHintWithPriority("SDL_VIDEO_DRIVER", "offscreen", HintPriority.Override));
            Check(Init(InitFlags.Video));
            var metal = OperatingSystem.IsMacOS();
            _device = Require(CreateGPUDevice(metal ? GPUShaderFormat.MSL : GPUShaderFormat.SPIRV,
                false, metal ? "metal" : "vulkan"));
            string? name = GetStringProperty(GetGPUDeviceProperties(_device), "SDL.gpu.device.name", "unknown");
            int version = GetVersion();
            Driver = $"SDL {version / 1000000}.{version / 1000 % 1000}.{version % 1000} / {GetGPUDeviceDriver(_device)} / {name}";
            AntialiasLitScenes = DefaultMultisampling(Driver);

            if (!offscreen)
            {
                _window = Require(CreateWindow(title, width, height, 0));
                Check(ClaimWindowForGPUDevice(_device, _window));
                _claimed = true;
            }

            _color = Texture(width, height, Rgba, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
            _depth = Texture(width, height, Depth, GPUTextureUsageFlags.DepthStencilTarget);
            _sampler = Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
            {
                MinFilter = GPUFilter.Nearest,
                MagFilter = GPUFilter.Nearest,
                AddressModeU = GPUSamplerAddressMode.ClampToEdge,
                AddressModeV = GPUSamplerAddressMode.ClampToEdge,
                AddressModeW = GPUSamplerAddressMode.ClampToEdge
            }));
            _pipeline = CreatePipeline("scene", 1);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public IEnumerable<string> Poll()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        while (PollEvent(out var e))
        {
            if ((EventType)e.Type is EventType.Quit or EventType.WindowCloseRequested)
                yield return "quit";
            else if ((EventType)e.Type == EventType.KeyDown && !e.Key.Repeat)
                yield return e.Key.Key.ToString().ToLowerInvariant();
        }
    }

    public void Draw(Scene scene, string? pngPath = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        UploadedBytes = DrawCalls = 0;
        if (scene.Lighting.HasValue) EnsureLighting();
        if (pngPath is not null && _download == 0)
            _download = Transfer(checked(Width * Height * 4), GPUTransferBufferUsage.Download);

        nint commands = Require(AcquireGPUCommandBuffer(_device));
        try
        {
            Upload(commands, scene);
            if (scene.Lighting.HasValue) Render(commands, scene, shadow: true);
            Render(commands, scene, shadow: false);
            if (pngPath is not null)
            {
                var pass = Require(BeginGPUCopyPass(commands));
                DownloadFromGPUTexture(pass, Region(_color, Width, Height),
                    new GPUTextureTransferInfo { TransferBuffer = _download });
                EndGPUCopyPass(pass);
            }
            if (_window != 0)
                Present(commands);
        }
        catch
        {
            CancelGPUCommandBuffer(commands);
            // Nothing queued by this frame reached the device.
            ReleaseUploads();
            throw;
        }

        Check(SubmitGPUCommandBuffer(commands));
        // Offscreen runs have no swapchain to bound the queue. Include GPU execution in their timings.
        if (_window == 0 || pngPath is not null)
            Check(WaitForGPUIdle(_device));
        if (pngPath is not null)
            SaveImage(pngPath);
    }

    // Matches the shared std140 vertex block. Both passes use the same
    // camera, sun, time and surface so animated geometry casts matching shadows.
    [StructLayout(LayoutKind.Sequential)]
    private struct LitUniforms
    {
        public Matrix4x4 Camera;
        public Lighting Lighting;
        public Vector4 Material;
    }

    private static void Push<T>(nint commands, in T value) where T : unmanaged
    {
        var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in value, 1));
        PushGPUVertexUniformData(commands, 0, bytes, (uint)bytes.Length);
    }

    private void Render(nint commands, Scene scene, bool shadow)
    {
        bool lit = scene.Lighting.HasValue;
        bool resolve = lit && !shadow && _multisampleColor != 0;
        var background = scene.ClearColor;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = resolve ? _multisampleColor : _color,
            ResolveTexture = resolve ? _color : 0,
            LoadOp = GPULoadOp.Clear,
            StoreOp = resolve ? GPUStoreOp.Resolve : GPUStoreOp.Store,
            ClearColor = new FColor { R = background.X, G = background.Y, B = background.Z, A = background.W }
        }];
        var depth = new GPUDepthStencilTargetInfo
        {
            Texture = shadow ? _shadowMap : resolve ? _multisampleDepth : _depth,
            ClearDepth = 1,
            LoadOp = GPULoadOp.Clear,
            StoreOp = shadow ? GPUStoreOp.Store : GPUStoreOp.DontCare,
            StencilLoadOp = GPULoadOp.DontCare,
            StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = shadow
            ? Require(BeginGPURenderPass(commands, nint.Zero, 0, depth))
            : Require(BeginGPURenderPass(commands, colors, 1, depth));
        try
        {
            BindGPUGraphicsPipeline(pass, shadow ? _shadowPipeline : lit ? _litPipeline : _pipeline);
            if (!shadow)
            {
                ReadOnlySpan<GPUTextureSamplerBinding> textures =
                [
                    new() { Texture = _atlas, Sampler = _sampler },
                    new() { Texture = _shadowMap, Sampler = _sampler }
                ];
                BindGPUFragmentSamplers(pass, 0, textures, lit ? 2u : 1u);
            }
            var uniforms = new LitUniforms { Camera = scene.ViewProjection, Lighting = scene.Lighting.GetValueOrDefault() };
            if (!lit) Push(commands, uniforms.Camera);
            Surface? previous = null;
            Span<GPUBufferBinding> bindings = stackalloc GPUBufferBinding[2];
            var required = shadow ? RenderPass.Shadow : RenderPass.Color;
            foreach (var batch in scene.Batches)
            {
                if ((batch.Passes & required) == 0) continue;
                var (mesh, instances) = batch;
                if (instances.Length == 0 || mesh.Indices.Length == 0)
                    continue;
                if (shadow && mesh.Surface is Surface.Water or Surface.Smoke or Surface.Sky)
                    continue;
                if (lit && previous != mesh.Surface)
                {
                    uniforms.Material.X = (float)mesh.Surface;
                    Push(commands, uniforms);
                    previous = mesh.Surface;
                }
                bindings[0] = new() { Buffer = _buffers[mesh.Vertices] };
                bindings[1] = new() { Buffer = _buffers[instances] };
                BindGPUVertexBuffers(pass, 0, bindings, 2);
                BindGPUIndexBuffer(pass, new GPUBufferBinding { Buffer = _buffers[mesh.Indices] },
                    GPUIndexElementSize.IndexElementSize32Bit);
                DrawGPUIndexedPrimitives(pass, (uint)mesh.Indices.Length, (uint)instances.Length, 0, 0, 0);
                DrawCalls++;
            }
        }
        finally { EndGPURenderPass(pass); }
    }

    private void Present(nint commands)
    {
        Check(WaitAndAcquireGPUSwapchainTexture(commands, _window, out var screen, out var width, out var height));
        if (screen == 0) return; // Minimized.
        BlitGPUTexture(commands, new GPUBlitInfo
        {
            Source = new() { Texture = _color, W = (uint)Width, H = (uint)Height },
            Destination = new() { Texture = screen, W = width, H = height },
            LoadOp = GPULoadOp.DontCare,
            Filter = GPUFilter.Nearest
        });
    }

    private void SaveImage(string path)
    {
        nint pixels = Require(MapGPUTransferBuffer(_device, _download, false));
        try
        {
            var format = GetPixelFormatFromGPUTextureFormat(Rgba);
            nint surface = Require(CreateSurfaceFrom(Width, Height, format, pixels, Width * 4));
            try { Check(SavePNG(surface, path)); }
            finally { DestroySurface(surface); }
        }
        finally { UnmapGPUTransferBuffer(_device, _download); }
    }

    private static void Check(bool ok, [CallerArgumentExpression(nameof(ok))] string call = "")
    {
        if (!ok)
            throw new InvalidOperationException($"SDL {call.Split('(')[0]} failed: {GetError()}");
    }

    private static nint Require(nint handle, [CallerArgumentExpression(nameof(handle))] string call = "")
    {
        Check(handle != 0, call);
        return handle;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_device != 0)
        {
            WaitForGPUIdle(_device);
            if (_claimed) ReleaseWindowFromGPUDevice(_device, _window);
            if (_download != 0) ReleaseGPUTransferBuffer(_device, _download);
            ReleaseUploads();
            if (_litPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _litPipeline);
            if (_shadowPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _shadowPipeline);
            if (_shadowMap != 0) ReleaseGPUTexture(_device, _shadowMap);
            ReleaseMultisample();
            if (_pipeline != 0) ReleaseGPUGraphicsPipeline(_device, _pipeline);
            if (_sampler != 0) ReleaseGPUSampler(_device, _sampler);
            if (_depth != 0) ReleaseGPUTexture(_device, _depth);
            if (_color != 0) ReleaseGPUTexture(_device, _color);
            DestroyGPUDevice(_device);
        }
        if (_window != 0) DestroyWindow(_window);
        Quit();
    }
}
