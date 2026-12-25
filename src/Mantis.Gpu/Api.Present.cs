using System.Text;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    /// <summary>The native window a swapchain presents to. Canvas is the page's canvas in the browser.</summary>
    public enum SurfaceKind { Xlib, Wayland, Win32, MetalLayer, Canvas, AndroidWindow }

    public readonly record struct SurfaceSource(SurfaceKind Kind, nint Display, nint Window);

    /// <summary>The page canvas's backing size in pixels. Only in the browser.</summary>
    public static (uint Width, uint Height) GetCanvasPixels()
    {
        if (!N.Gpu.IsBrowser) throw new PlatformNotSupportedException("Only the browser has a canvas.");
        return ((uint)Math.Max(N.Browser.CanvasWidth(), 0), (uint)Math.Max(N.Browser.CanvasHeight(), 0));
    }

    // One oversized triangle. Its UV (0, 0) is the top left of the source.
    private const string BlitSource = """
        @group(0) @binding(0) var source: texture_2d<f32>;
        @group(0) @binding(1) var sourceSampler: sampler;
        struct Out { @builtin(position) position: vec4f, @location(0) uv: vec2f };
        @vertex fn vs(@builtin(vertex_index) i: u32) -> Out {
            let uv = vec2f(f32((i << 1u) & 2u), f32(i & 2u));
            var o: Out;
            o.position = vec4f(uv * vec2f(2.0, -2.0) + vec2f(-1.0, 1.0), 0.0, 1.0);
            o.uv = uv;
            return o;
        }
        @fragment fn fs(input: Out) -> @location(0) vec4f {
            return textureSampleLevel(source, sourceSampler, input.uv, 0.0);
        }
        """;

    /// <summary>Create a swapchain for a native window. Size reports the window's current size in pixels.</summary>
    public static nint ClaimWindowForGPUDevice(nint device, SurfaceSource source, Func<(uint Width, uint Height)> size)
    {
        var owner = Get<Device>(device);
        var window = new Window { Size = size, Format = N.TextureFormat.BGRA8Unorm };
        return Attach(owner, window, source) ? Handle(window) : 0;
    }

    /// <summary>
    /// Let go of a window's native surface, as a phone asks before it takes the screen away. The swapchain stays valid
    /// and has no image to give until <see cref="RestoreGPUSwapchainSurface"/>.
    /// </summary>
    public static void DropGPUSwapchainSurface(nint device, nint window) =>
        ReleaseSurface(Get<Device>(device), Get<Window>(window));

    /// <summary>Give a swapchain a new native surface after <see cref="DropGPUSwapchainSurface"/>.</summary>
    public static bool RestoreGPUSwapchainSurface(nint device, nint window, SurfaceSource source)
    {
        var owner = Get<Device>(device);
        var owned = Get<Window>(window);
        ReleaseSurface(owner, owned);
        owned.Width = owned.Height = 0;
        bool hdr = owned.Hdr;
        if (!Attach(owner, owned, source)) return false;
        owned.Format = hdr ? N.TextureFormat.RGBA16Float : owned.Standard;
        return true;
    }

    // Create the native surface and choose its format and present modes.
    private static bool Attach(Device owner, Window window, SurfaceSource source)
    {
        nint surface;
        var descriptor = N.SurfaceDescriptor.Init;
        switch (source.Kind)
        {
            case SurfaceKind.Xlib:
            {
                var xlib = new N.SurfaceSourceXlibWindow
                {
                    Chain = new N.ChainedStruct { SType = N.SType.SurfaceSourceXlibWindow },
                    Display = (void*)source.Display,
                    Window = (ulong)source.Window
                };
                descriptor.NextInChain = &xlib.Chain;
                surface = W.InstanceCreateSurface(owner.Instance, &descriptor);
                break;
            }
            case SurfaceKind.Wayland:
            {
                var wayland = new N.SurfaceSourceWaylandSurface
                {
                    Chain = new N.ChainedStruct { SType = N.SType.SurfaceSourceWaylandSurface },
                    Display = (void*)source.Display,
                    Surface = (void*)source.Window
                };
                descriptor.NextInChain = &wayland.Chain;
                surface = W.InstanceCreateSurface(owner.Instance, &descriptor);
                break;
            }
            case SurfaceKind.Win32:
            {
                var hwnd = new N.SurfaceSourceWindowsHWND
                {
                    Chain = new N.ChainedStruct { SType = N.SType.SurfaceSourceWindowsHWND },
                    Hinstance = (void*)source.Display,
                    Hwnd = (void*)source.Window
                };
                descriptor.NextInChain = &hwnd.Chain;
                surface = W.InstanceCreateSurface(owner.Instance, &descriptor);
                break;
            }
            case SurfaceKind.AndroidWindow:
            {
                var android = new N.SurfaceSourceAndroidNativeWindow
                {
                    Chain = new N.ChainedStruct { SType = N.SType.SurfaceSourceAndroidNativeWindow },
                    Window = (void*)source.Window
                };
                descriptor.NextInChain = &android.Chain;
                surface = W.InstanceCreateSurface(owner.Instance, &descriptor);
                break;
            }
            case SurfaceKind.Canvas:
                surface = N.Browser.CanvasSurface();
                break;
            default:
            {
                var metal = new N.SurfaceSourceMetalLayer
                {
                    Chain = new N.ChainedStruct { SType = N.SType.SurfaceSourceMetalLayer },
                    Layer = (void*)source.Window
                };
                descriptor.NextInChain = &metal.Chain;
                surface = W.InstanceCreateSurface(owner.Instance, &descriptor);
                break;
            }
        }
        if (surface == 0) return Fail("wgpuInstanceCreateSurface failed.");
        window.Surface = surface;
        var capabilities = N.SurfaceCapabilities.Init;
        if (source.Kind == SurfaceKind.Canvas)
            window.Format = N.Browser.PreferredFormat() == "rgba8unorm" ? N.TextureFormat.RGBA8Unorm : N.TextureFormat.BGRA8Unorm;
        else if (W.SurfaceGetCapabilities(surface, owner.Adapter, &capabilities) == N.Status.Success)
        {
            // Present the RGBA8 frame as stored, without an sRGB conversion.
            var formats = new Span<N.TextureFormat>(capabilities.Formats, (int)capabilities.FormatCount);
            if (formats.Contains(N.TextureFormat.BGRA8Unorm)) window.Format = N.TextureFormat.BGRA8Unorm;
            else if (formats.Contains(N.TextureFormat.RGBA8Unorm)) window.Format = N.TextureFormat.RGBA8Unorm;
            else if (formats.Length > 0) window.Format = formats[0];
            window.PresentModes = new Span<N.PresentMode>(capabilities.PresentModes, (int)capabilities.PresentModeCount).ToArray();
            W.SurfaceCapabilitiesFreeMembers(capabilities);
        }
        (window.Standard, window.Canvas) = (window.Format, source.Kind == SurfaceKind.Canvas);
        // A page would otherwise compile this for the first frame of play, on the thread that draws every tab.
        if (source.Kind == SurfaceKind.Canvas) BlitPipeline(owner, window.Format);
        owner.Windows.Add(window);
        return true;
    }

    public static void ReleaseWindowFromGPUDevice(nint device, nint window)
    {
        if (window == 0) return;
        ReleaseSurface(Get<Device>(device), Get<Window>(window));
        Free(window);
    }

    private static void ReleaseSurface(Device device, Window window)
    {
        if (window.Surface == 0) return;
        Drain(device);
        if (window.Width > 0) W.SurfaceUnconfigure(window.Surface);
        W.SurfaceRelease(window.Surface);
        window.Surface = 0;
        device.Windows.Remove(window);
    }

    /// <summary>
    /// Wait for vertical blank before presenting. On by default. Off presents immediately where the surface allows
    /// tearing, otherwise in mailbox mode, which replaces queued frames; surfaces with neither keep vsync.
    /// </summary>
    public static void SetGPUSwapchainVsync(nint window, bool vsync)
    {
        var owned = Get<Window>(window);
        if (owned.Vsync == vsync) return;
        owned.Vsync = vsync;
        owned.Width = owned.Height = 0;
    }

    /// <summary>
    /// Whether the window can show RGBA16F images with values above white. Desktop surfaces hold linear sRGB primaries
    /// then, and a canvas sRGB encoded ones. A canvas also needs an HDR screen for this to be true.
    /// </summary>
    public static bool GPUSwapchainSupportsHdr(nint device, nint window)
    {
        var owned = Get<Window>(window);
        if (owned.Canvas) return N.Browser.CanvasHdr();
        if (owned.Surface == 0) return false;
        var capabilities = N.SurfaceCapabilities.Init;
        if (W.SurfaceGetCapabilities(owned.Surface, Get<Device>(device).Adapter, &capabilities) != N.Status.Success) return false;
        bool found = new Span<N.TextureFormat>(capabilities.Formats, (int)capabilities.FormatCount).Contains(N.TextureFormat.RGBA16Float);
        W.SurfaceCapabilitiesFreeMembers(capabilities);
        return found;
    }

    /// <summary>Show RGBA16F images from the next one on, or 8-bit ones again. Check <see cref="GPUSwapchainSupportsHdr"/> first.</summary>
    public static void SetGPUSwapchainHdr(nint window, bool hdr)
    {
        var owned = Get<Window>(window);
        if (owned.Hdr == hdr) return;
        owned.Hdr = hdr;
        owned.Format = hdr ? N.TextureFormat.RGBA16Float : owned.Standard;
        owned.Width = owned.Height = 0;
    }

    private static void Configure(Device device, Window window, uint width, uint height)
    {
        var config = N.SurfaceConfiguration.Init;
        config.Device = device.Handle;
        config.Format = window.Format;
        config.Usage = N.TextureUsage.RenderAttachment;
        config.Width = width;
        config.Height = height;
        config.AlphaMode = N.CompositeAlphaMode.Auto;
        config.PresentMode = PresentModeFor(window);
        // Desktop surfaces take their color space from the format. A canvas asks for the range above white by name.
        var color = N.SurfaceColorManagement.Init;
        if (window is { Hdr: true, Canvas: true })
        {
            color.Chain.SType = N.SType.SurfaceColorManagement;
            color.ColorSpace = N.PredefinedColorSpace.SRGB;
            color.ToneMappingMode = N.ToneMappingMode.Extended;
            config.NextInChain = &color.Chain;
        }
        W.SurfaceConfigure(window.Surface, &config);
        (window.Width, window.Height) = (width, height);
    }

    private static N.PresentMode PresentModeFor(Window window)
    {
        if (window.Vsync) return N.PresentMode.Fifo;
        // Wayland and Metal surfaces usually lack immediate presentation.
        if (window.PresentModes.Length == 0 || window.PresentModes.Contains(N.PresentMode.Immediate)) return N.PresentMode.Immediate;
        return window.PresentModes.Contains(N.PresentMode.Mailbox) ? N.PresentMode.Mailbox : N.PresentMode.Fifo;
    }

    /// <summary>wgpu-native's extension status for a window that is covered, minimized or not yet on screen.</summary>
    private const N.SurfaceGetCurrentTextureStatus Occluded = (N.SurfaceGetCurrentTextureStatus)0x00030001;

    /// <summary>
    /// Make a window's surface report no image, as a minimized, covered or busy window does, so tests can check
    /// what a host does without a drawable on any machine. <see cref="GPUSwapchainStub.None"/> restores the surface.
    /// </summary>
    public static void SetGPUSwapchainStub(nint window, GPUSwapchainStub stub) => Get<Window>(window).Stub = stub;

    /// <summary>Acquire the window's next image. A minimized, covered or busy window yields no texture and still succeeds.</summary>
    public static bool WaitAndAcquireGPUSwapchainTexture(nint commandBuffer, nint window, out nint swapchainTexture,
        out uint swapchainTextureWidth, out uint swapchainTextureHeight)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var owned = Get<Window>(window);
        swapchainTexture = 0;
        commands.WindowFrame = true;
        // The previous image has to be presented before the surface gives another.
        Drain(commands.Device);
        // Between two native surfaces there is nothing to show an image on.
        var (width, height) = owned.Stub == GPUSwapchainStub.ZeroSize || owned.Surface == 0 ? (0u, 0u) : owned.Size();
        swapchainTextureWidth = width;
        swapchainTextureHeight = height;
        if (width == 0 || height == 0) return true;
        if (width != owned.Width || height != owned.Height) Configure(commands.Device, owned, width, height);
        if (owned.Stub is GPUSwapchainStub.Timeout or GPUSwapchainStub.Occluded) return true;
        var current = N.SurfaceTexture.Init;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            W.SurfaceGetCurrentTexture(owned.Surface, &current);
            if (current.Status is N.SurfaceGetCurrentTextureStatus.SuccessOptimal or N.SurfaceGetCurrentTextureStatus.SuccessSuboptimal)
                break;
            if (current.Texture != 0) W.TextureRelease(current.Texture);
            current.Texture = 0;
            // A hidden or covered window has no image to give; skip the frame and try again on the next one.
            if (current.Status is N.SurfaceGetCurrentTextureStatus.Timeout or Occluded) return true;
            Configure(commands.Device, owned, width, height);
        }
        if (current.Texture == 0) return Fail("The window surface could not provide an image.");
        var view = N.TextureViewDescriptor.Init;
        var texture = new Texture
        {
            Handle = current.Texture,
            View = W.TextureCreateView(current.Texture, &view),
            Native = owned.Format,
            Format = owned.Hdr ? GPUTextureFormat.R16G16B16A16Float
                : owned.Format == N.TextureFormat.RGBA8Unorm ? GPUTextureFormat.R8G8B8A8Unorm : GPUTextureFormat.B8G8R8A8Unorm,
            Width = width,
            Height = height,
            Levels = 1,
            Samples = 1,
            Swapchain = true
        };
        commands.Presents.Add((owned, texture));
        swapchainTexture = Handle(texture);
        commands.PresentHandles.Add(swapchainTexture);
        return true;
    }

    private static nint BlitPipeline(Device device, N.TextureFormat format)
    {
        if (device.Blits.TryGetValue((format, false), out var pipeline)) return pipeline;
        if (device.BlitModule == 0)
        {
            var code = Encoding.UTF8.GetBytes(BlitSource);
            fixed (byte* text = code)
            {
                var source = new N.ShaderSourceWGSL
                {
                    Chain = new N.ChainedStruct { SType = N.SType.ShaderSourceWGSL },
                    Code = W.Text(text, code.Length)
                };
                var module = N.ShaderModuleDescriptor.Init;
                module.NextInChain = &source.Chain;
                device.BlitModule = W.DeviceCreateShaderModule(device.Handle, &module);
            }
            var entries = stackalloc N.BindGroupLayoutEntry[2];
            entries[0] = N.BindGroupLayoutEntry.Init;
            entries[0].Binding = 0;
            entries[0].Visibility = N.ShaderStage.Fragment;
            entries[0].Texture = new N.TextureBindingLayout { SampleType = N.TextureSampleType.Float, ViewDimension = N.TextureViewDimension._2D };
            entries[1] = N.BindGroupLayoutEntry.Init;
            entries[1].Binding = 1;
            entries[1].Visibility = N.ShaderStage.Fragment;
            entries[1].Sampler = new N.SamplerBindingLayout { Type = N.SamplerBindingType.Filtering };
            var layout = N.BindGroupLayoutDescriptor.Init;
            layout.EntryCount = 2;
            layout.Entries = entries;
            device.BlitLayout = W.DeviceCreateBindGroupLayout(device.Handle, &layout);
            var linear = N.SamplerDescriptor.Init;
            linear.AddressModeU = linear.AddressModeV = linear.AddressModeW = N.AddressMode.ClampToEdge;
            linear.MinFilter = linear.MagFilter = N.FilterMode.Linear;
            linear.MipmapFilter = N.MipmapFilterMode.Nearest;
            device.BlitLinear = W.DeviceCreateSampler(device.Handle, &linear);
            var nearest = N.SamplerDescriptor.Init;
            nearest.AddressModeU = nearest.AddressModeV = nearest.AddressModeW = N.AddressMode.ClampToEdge;
            nearest.MinFilter = nearest.MagFilter = N.FilterMode.Nearest;
            nearest.MipmapFilter = N.MipmapFilterMode.Nearest;
            device.NearestClamp = W.DeviceCreateSampler(device.Handle, &nearest);
        }
        var groups = stackalloc nint[1] { device.BlitLayout };
        var layoutInfo = N.PipelineLayoutDescriptor.Init;
        layoutInfo.BindGroupLayoutCount = 1;
        layoutInfo.BindGroupLayouts = groups;
        nint pipelineLayout = W.DeviceCreatePipelineLayout(device.Handle, &layoutInfo);
        var target = N.ColorTargetState.Init;
        target.Format = format;
        fixed (byte* vs = "vs"u8)
        fixed (byte* fs = "fs"u8)
        {
            var fragment = N.FragmentState.Init;
            fragment.Module = device.BlitModule;
            fragment.EntryPoint = W.Text(fs, 2);
            fragment.TargetCount = 1;
            fragment.Targets = &target;
            var descriptor = N.RenderPipelineDescriptor.Init;
            descriptor.Layout = pipelineLayout;
            descriptor.Vertex.Module = device.BlitModule;
            descriptor.Vertex.EntryPoint = W.Text(vs, 2);
            descriptor.Primitive.Topology = N.PrimitiveTopology.TriangleList;
            descriptor.Primitive.CullMode = N.CullMode.None;
            descriptor.Primitive.FrontFace = N.FrontFace.CCW;
            descriptor.Fragment = &fragment;
            pipeline = W.DeviceCreateRenderPipeline(device.Handle, &descriptor);
        }
        W.PipelineLayoutRelease(pipelineLayout);
        device.Blits[(format, false)] = pipeline;
        return pipeline;
    }

    private static void Blit(CommandBuffer commands, nint sourceView, nint targetView, N.TextureFormat format, bool linear,
        N.LoadOp load, N.Color clear, float x, float y, float w, float h, (uint X, uint Y, uint W, uint H)? scissor = null)
    {
        var device = commands.Device;
        nint pipeline = BlitPipeline(device, format);
        var entries = stackalloc N.BindGroupEntry[2];
        entries[0] = N.BindGroupEntry.Init;
        entries[0].Binding = 0;
        entries[0].TextureView = sourceView;
        entries[1] = N.BindGroupEntry.Init;
        entries[1].Binding = 1;
        entries[1].Sampler = linear ? device.BlitLinear : device.NearestClamp;
        var groupInfo = N.BindGroupDescriptor.Init;
        groupInfo.Layout = device.BlitLayout;
        groupInfo.EntryCount = 2;
        groupInfo.Entries = entries;
        nint group = W.DeviceCreateBindGroup(device.Handle, &groupInfo);
        commands.Groups.Add(group);
        var attachment = N.RenderPassColorAttachment.Init;
        attachment.View = targetView;
        attachment.LoadOp = load;
        attachment.StoreOp = N.StoreOp.Store;
        attachment.ClearValue = clear;
        var descriptor = N.RenderPassDescriptor.Init;
        descriptor.ColorAttachmentCount = 1;
        descriptor.ColorAttachments = &attachment;
        nint pass = W.CommandEncoderBeginRenderPass(commands.Encoder, &descriptor);
        W.RenderPassEncoderSetPipeline(pass, pipeline);
        W.RenderPassEncoderSetBindGroup(pass, 0, group, 0, null);
        W.RenderPassEncoderSetViewport(pass, x, y, w, h, 0, 1);
        if (scissor is { } part) W.RenderPassEncoderSetScissorRect(pass, part.X, part.Y, part.W, part.H);
        W.RenderPassEncoderDraw(pass, 3, 1, 0, 0);
        W.RenderPassEncoderEnd(pass);
        W.RenderPassEncoderRelease(pass);
    }

    public static void BlitGPUTexture(nint commandBuffer, in GPUBlitInfo info)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var source = Get<Texture>(info.Source.Texture);
        var target = Get<Texture>(info.Destination.Texture);
        var clear = new N.Color { R = info.ClearColor.R, G = info.ClearColor.G, B = info.ClearColor.B, A = info.ClearColor.A };
        Blit(commands, source.LevelView(info.Source.MipLevel), target.LevelView(info.Destination.MipLevel), target.Native,
            info.Filter == GPUFilter.Linear, info.LoadOp == GPULoadOp.Load ? N.LoadOp.Load : N.LoadOp.Clear, clear,
            info.Destination.X, info.Destination.Y, info.Destination.W, info.Destination.H);
    }

    /// <summary>Fill every level below the first with a linear downsample of the level above.</summary>
    public static void GenerateMipmapsForGPUTexture(nint commandBuffer, nint texture)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var owned = Get<Texture>(texture);
        for (uint level = 1; level < owned.Levels; level++)
        {
            uint w = Math.Max(1, owned.Width >> (int)level), h = Math.Max(1, owned.Height >> (int)level);
            Blit(commands, owned.LevelView(level - 1), owned.LevelView(level), owned.Native, true, N.LoadOp.Clear, default,
                0, 0, w, h);
        }
    }

    /// <summary>
    /// Fill a rectangle of one level with a linear downsample of the level above. It writes the same texels as
    /// <see cref="GenerateMipmapsForGPUTexture"/> and keeps the rest of the level.
    /// </summary>
    public static void GenerateMipmapForGPUTexture(nint commandBuffer, nint texture, uint level, uint x, uint y, uint width, uint height)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var owned = Get<Texture>(texture);
        uint w = Math.Max(1, owned.Width >> (int)level), h = Math.Max(1, owned.Height >> (int)level);
        Blit(commands, owned.LevelView(level - 1), owned.LevelView(level), owned.Native, true, N.LoadOp.Load, default,
            0, 0, w, h, (x, y, width, height));
    }
}
