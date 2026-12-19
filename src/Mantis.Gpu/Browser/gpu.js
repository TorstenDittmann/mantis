// The browser half of Mantis.Gpu. C# calls the webgpu.h functions it needs through [JSImport]; this module reads
// their descriptors from WebAssembly memory with the wasm32 layout in layout.js and calls navigator.gpu.
// Objects live in a handle table. Handle 0 is null, as in webgpu.h.
import { layout as L, enums as E } from './layout.js';

const UNDEFINED32 = 0xffffffff;
let runtime, adapter, device, canvas, context;
const objects = [null];
const free = [];
const errors = [];
// Buffers and textures released while a command buffer may still use them are destroyed after the next submit.
let retired = [];
// Staging buffers whose mapping lives only in wasm memory (see deviceCreateBuffer).
const shadowed = new WeakSet();

const put = object => {
    const id = free.length ? free.pop() : objects.length;
    objects[id] = object;
    return id;
};
const get = id => objects[id] ?? undefined;
// Extra references taken with addRef, as webgpu.h objects are reference counted.
const references = new Map();
const drop = id => {
    if (!id || objects[id] == null) return false;
    const count = references.get(id);
    if (count) {
        if (count === 1) references.delete(id);
        else references.set(id, count - 1);
        return false;
    }
    objects[id] = null;
    free.push(id);
    return true;
};

let view;
const dv = () => {
    const bytes = runtime.localHeapViewU8();
    if (!view || view.buffer !== bytes.buffer) view = new DataView(bytes.buffer);
    return view;
};
const u32 = (p, o = 0) => dv().getUint32(p + o, true);
const i32 = (p, o = 0) => dv().getInt32(p + o, true);
const f32 = (p, o = 0) => dv().getFloat32(p + o, true);
const f64 = (p, o = 0) => dv().getFloat64(p + o, true);
// 64-bit sizes and flags. All ones means "whole size" or "undefined".
const u64 = (p, o = 0) => {
    const lo = u32(p, o), hi = u32(p, o + 4);
    return hi === UNDEFINED32 && lo === UNDEFINED32 ? undefined : hi * 0x100000000 + lo;
};
const decoder = new TextDecoder();
const text = (p, o = 0) => {
    const data = u32(p, o), length = u32(p, o + 4);
    if (!data) return undefined;
    const bytes = runtime.localHeapViewU8();
    let end = data + length;
    if (length === UNDEFINED32) for (end = data; bytes[end]; end++);
    return decoder.decode(bytes.slice(data, end));
};
const array = (count, pointer, size, read) => {
    const items = [];
    for (let i = 0; i < count; i++) items.push(read(pointer + i * size));
    return items;
};
const optional = value => value === UNDEFINED32 ? undefined : value;

const kebab = name => name.replace(/([a-z0-9])([A-Z])/g, '$1-$2').toLowerCase();
const named = (table, value, overrides = {}) => {
    if (!value) return undefined;
    const name = E[table][value];
    if (name === undefined) throw new Error(`Unknown ${table} ${value}`);
    return overrides[name] ?? kebab(name);
};
const dimension = { '1D': '1d', '2D': '2d', '2DArray': '2d-array', 'Cube': 'cube', 'CubeArray': 'cube-array', '3D': '3d' };
const formats = {
    R8Unorm: 'r8unorm', RG8Unorm: 'rg8unorm', RGBA8Unorm: 'rgba8unorm', RGBA8UnormSrgb: 'rgba8unorm-srgb',
    BGRA8Unorm: 'bgra8unorm', BGRA8UnormSrgb: 'bgra8unorm-srgb', R16Float: 'r16float', RG16Float: 'rg16float',
    RGBA16Float: 'rgba16float', R32Float: 'r32float', RG32Float: 'rg32float', RGBA32Float: 'rgba32float',
    R32Uint: 'r32uint', RGB10A2Unorm: 'rgb10a2unorm', RG11B10Ufloat: 'rg11b10ufloat', Depth16Unorm: 'depth16unorm',
    Depth24Plus: 'depth24plus', Depth24PlusStencil8: 'depth24plus-stencil8', Depth32Float: 'depth32float',
    Depth32FloatStencil8: 'depth32float-stencil8', R8Snorm: 'r8snorm', RG8Snorm: 'rg8snorm', RGBA8Snorm: 'rgba8snorm',
};
const format = value => {
    if (!value) return undefined;
    const name = E.TextureFormat[value];
    if (formats[name]) return formats[name];
    // BC7RGBAUnormSrgb -> bc7-rgba-unorm-srgb, ASTC4x4Unorm -> astc-4x4-unorm.
    const bc = /^BC(\d)(RGBA|RG|R)(Unorm|Snorm|Ufloat|Float)(Srgb)?$/.exec(name);
    if (bc) return `bc${bc[1]}-${bc[2].toLowerCase()}-${bc[3].toLowerCase()}${bc[4] ? '-srgb' : ''}`;
    const astc = /^ASTC(\d+x\d+)(Unorm)(Srgb)?$/.exec(name);
    if (astc) return `astc-${astc[1]}-unorm${astc[3] ? '-srgb' : ''}`;
    throw new Error(`Unsupported texture format ${name}`);
};
const optionalBool = value => value === 0 ? false : value === 1 ? true : undefined;

// Descriptor readers, one per webgpu.h struct.
const read = {
    extent: p => ({ width: u32(p, L.Extent3D.width), height: u32(p, L.Extent3D.height),
        depthOrArrayLayers: u32(p, L.Extent3D.depthOrArrayLayers) }),
    origin: p => ({ x: u32(p, L.Origin3D.x), y: u32(p, L.Origin3D.y), z: u32(p, L.Origin3D.z) }),
    bufferCopy: p => {
        const layout = p + L.TexelCopyBufferInfo.layout;
        return {
            buffer: get(u32(p, L.TexelCopyBufferInfo.buffer)),
            offset: u64(layout, L.TexelCopyBufferLayout.offset) ?? 0,
            bytesPerRow: optional(u32(layout, L.TexelCopyBufferLayout.bytesPerRow)),
            rowsPerImage: optional(u32(layout, L.TexelCopyBufferLayout.rowsPerImage)),
        };
    },
    textureCopy: p => ({
        texture: get(u32(p, L.TexelCopyTextureInfo.texture)),
        mipLevel: u32(p, L.TexelCopyTextureInfo.mipLevel),
        origin: read.origin(p + L.TexelCopyTextureInfo.origin),
        aspect: named('TextureAspect', u32(p, L.TexelCopyTextureInfo.aspect)) ?? 'all',
    }),
    blendComponent: p => ({
        operation: named('BlendOperation', u32(p, L.BlendComponent.operation)) ?? 'add',
        srcFactor: named('BlendFactor', u32(p, L.BlendComponent.srcFactor)) ?? 'one',
        dstFactor: named('BlendFactor', u32(p, L.BlendComponent.dstFactor)) ?? 'zero',
    }),
    stencil: p => ({
        compare: named('CompareFunction', u32(p, L.StencilFaceState.compare)) ?? 'always',
        failOp: named('StencilOperation', u32(p, L.StencilFaceState.failOp)) ?? 'keep',
        depthFailOp: named('StencilOperation', u32(p, L.StencilFaceState.depthFailOp)) ?? 'keep',
        passOp: named('StencilOperation', u32(p, L.StencilFaceState.passOp)) ?? 'keep',
    }),
};

const layoutEntry = p => {
    const entry = { binding: u32(p, L.BindGroupLayoutEntry.binding), visibility: Number(u64(p, L.BindGroupLayoutEntry.visibility)) };
    const buffer = p + L.BindGroupLayoutEntry.buffer;
    const sampler = p + L.BindGroupLayoutEntry.sampler;
    const texture = p + L.BindGroupLayoutEntry.texture;
    const storage = p + L.BindGroupLayoutEntry.storageTexture;
    if (u32(buffer, L.BufferBindingLayout.type) > 1)
        entry.buffer = {
            type: named('BufferBindingType', u32(buffer, L.BufferBindingLayout.type)),
            hasDynamicOffset: !!u32(buffer, L.BufferBindingLayout.hasDynamicOffset),
            minBindingSize: u64(buffer, L.BufferBindingLayout.minBindingSize) ?? 0,
        };
    if (u32(sampler, L.SamplerBindingLayout.type) > 1)
        entry.sampler = { type: named('SamplerBindingType', u32(sampler, L.SamplerBindingLayout.type)) };
    if (u32(texture, L.TextureBindingLayout.sampleType) > 1)
        entry.texture = {
            sampleType: named('TextureSampleType', u32(texture, L.TextureBindingLayout.sampleType)),
            viewDimension: named('TextureViewDimension', u32(texture, L.TextureBindingLayout.viewDimension), dimension) ?? '2d',
            multisampled: !!u32(texture, L.TextureBindingLayout.multisampled),
        };
    if (u32(storage, L.StorageTextureBindingLayout.access) > 1)
        entry.storageTexture = {
            access: named('StorageTextureAccess', u32(storage, L.StorageTextureBindingLayout.access)),
            format: format(u32(storage, L.StorageTextureBindingLayout.format)),
            viewDimension: named('TextureViewDimension', u32(storage, L.StorageTextureBindingLayout.viewDimension), dimension) ?? '2d',
        };
    return entry;
};

const vertexLayout = p => ({
    arrayStride: u64(p, L.VertexBufferLayout.arrayStride),
    stepMode: named('VertexStepMode', u32(p, L.VertexBufferLayout.stepMode)) ?? 'vertex',
    attributes: array(u32(p, L.VertexBufferLayout.attributeCount), u32(p, L.VertexBufferLayout.attributes),
        L.VertexAttribute.$size, a => ({
            format: named('VertexFormat', u32(a, L.VertexAttribute.format)),
            offset: u64(a, L.VertexAttribute.offset),
            shaderLocation: u32(a, L.VertexAttribute.shaderLocation),
        })),
});

const colorTarget = p => {
    const target = { format: format(u32(p, L.ColorTargetState.format)), writeMask: Number(u64(p, L.ColorTargetState.writeMask)) };
    const blend = u32(p, L.ColorTargetState.blend);
    if (blend) target.blend = { color: read.blendComponent(blend + L.BlendState.color), alpha: read.blendComponent(blend + L.BlendState.alpha) };
    return target;
};

const renderPipeline = p => {
    const vertex = p + L.RenderPipelineDescriptor.vertex;
    const primitive = p + L.RenderPipelineDescriptor.primitive;
    const multisample = p + L.RenderPipelineDescriptor.multisample;
    const descriptor = {
        label: text(p, L.RenderPipelineDescriptor.label),
        layout: get(u32(p, L.RenderPipelineDescriptor.layout)) ?? 'auto',
        vertex: {
            module: get(u32(vertex, L.VertexState.module)),
            entryPoint: text(vertex, L.VertexState.entryPoint),
            buffers: array(u32(vertex, L.VertexState.bufferCount), u32(vertex, L.VertexState.buffers), L.VertexBufferLayout.$size, vertexLayout),
        },
        primitive: {
            topology: named('PrimitiveTopology', u32(primitive, L.PrimitiveState.topology)) ?? 'triangle-list',
            stripIndexFormat: named('IndexFormat', u32(primitive, L.PrimitiveState.stripIndexFormat)),
            frontFace: named('FrontFace', u32(primitive, L.PrimitiveState.frontFace)) ?? 'ccw',
            cullMode: named('CullMode', u32(primitive, L.PrimitiveState.cullMode)) ?? 'none',
            unclippedDepth: !!u32(primitive, L.PrimitiveState.unclippedDepth) || undefined,
        },
        multisample: {
            count: u32(multisample, L.MultisampleState.count) || 1,
            mask: u32(multisample, L.MultisampleState.mask),
            alphaToCoverageEnabled: !!u32(multisample, L.MultisampleState.alphaToCoverageEnabled),
        },
    };
    const depth = u32(p, L.RenderPipelineDescriptor.depthStencil);
    if (depth)
        descriptor.depthStencil = {
            format: format(u32(depth, L.DepthStencilState.format)),
            depthWriteEnabled: optionalBool(u32(depth, L.DepthStencilState.depthWriteEnabled)),
            depthCompare: named('CompareFunction', u32(depth, L.DepthStencilState.depthCompare)),
            stencilFront: read.stencil(depth + L.DepthStencilState.stencilFront),
            stencilBack: read.stencil(depth + L.DepthStencilState.stencilBack),
            stencilReadMask: u32(depth, L.DepthStencilState.stencilReadMask),
            stencilWriteMask: u32(depth, L.DepthStencilState.stencilWriteMask),
            depthBias: i32(depth, L.DepthStencilState.depthBias),
            depthBiasSlopeScale: f32(depth, L.DepthStencilState.depthBiasSlopeScale),
            depthBiasClamp: f32(depth, L.DepthStencilState.depthBiasClamp),
        };
    const fragment = u32(p, L.RenderPipelineDescriptor.fragment);
    if (fragment)
        descriptor.fragment = {
            module: get(u32(fragment, L.FragmentState.module)),
            entryPoint: text(fragment, L.FragmentState.entryPoint),
            targets: array(u32(fragment, L.FragmentState.targetCount), u32(fragment, L.FragmentState.targets), L.ColorTargetState.$size, colorTarget),
        };
    return descriptor;
};

const renderPass = p => {
    const colorAttachments = array(u32(p, L.RenderPassDescriptor.colorAttachmentCount), u32(p, L.RenderPassDescriptor.colorAttachments),
        L.RenderPassColorAttachment.$size, a => {
            const clear = a + L.RenderPassColorAttachment.clearValue;
            return {
                view: get(u32(a, L.RenderPassColorAttachment.view)),
                depthSlice: optional(u32(a, L.RenderPassColorAttachment.depthSlice)),
                resolveTarget: get(u32(a, L.RenderPassColorAttachment.resolveTarget)),
                loadOp: named('LoadOp', u32(a, L.RenderPassColorAttachment.loadOp)),
                storeOp: named('StoreOp', u32(a, L.RenderPassColorAttachment.storeOp)),
                clearValue: { r: f64(clear, L.Color.r), g: f64(clear, L.Color.g), b: f64(clear, L.Color.b), a: f64(clear, L.Color.a) },
            };
        });
    const descriptor = { label: text(p, L.RenderPassDescriptor.label), colorAttachments };
    const d = u32(p, L.RenderPassDescriptor.depthStencilAttachment);
    if (d) {
        const depth = descriptor.depthStencilAttachment = {
            view: get(u32(d, L.RenderPassDepthStencilAttachment.view)),
            depthReadOnly: !!u32(d, L.RenderPassDepthStencilAttachment.depthReadOnly),
            stencilReadOnly: !!u32(d, L.RenderPassDepthStencilAttachment.stencilReadOnly),
        };
        if (!depth.depthReadOnly) {
            depth.depthLoadOp = named('LoadOp', u32(d, L.RenderPassDepthStencilAttachment.depthLoadOp));
            depth.depthStoreOp = named('StoreOp', u32(d, L.RenderPassDepthStencilAttachment.depthStoreOp));
            depth.depthClearValue = f32(d, L.RenderPassDepthStencilAttachment.depthClearValue);
        }
        // Mantis targets have no stencil aspect. WebGPU rejects stencil operations on them.
        const stencilLoad = u32(d, L.RenderPassDepthStencilAttachment.stencilLoadOp);
        if (stencilLoad && !depth.stencilReadOnly) {
            depth.stencilLoadOp = named('LoadOp', stencilLoad);
            depth.stencilStoreOp = named('StoreOp', u32(d, L.RenderPassDepthStencilAttachment.stencilStoreOp));
            depth.stencilClearValue = u32(d, L.RenderPassDepthStencilAttachment.stencilClearValue);
        }
    }
    return descriptor;
};

const release = id => drop(id);
const retire = id => {
    const object = get(id);
    if (drop(id) && object?.destroy) retired.push(object);
};

const imports = {
    adapter: () => put(adapter),
    device: () => device ? put(device) : 0,
    queue: () => put(device.queue),
    adapterInfo: () => {
        const info = adapter.info ?? {};
        return [info.vendor ?? '', info.architecture ?? '', info.device ?? '', info.description ?? ''].join('\n');
    },
    limit: name => Number(device.limits[name] ?? 0),
    hasFeature: name => device.features.has(name),
    pushErrorScope: filter => device.pushErrorScope(filter),
    popErrorScope: () => device.popErrorScope().then(error => error && errors.push(error.message)),
    takeErrors: () => errors.length ? errors.splice(0).join(' ') : null,
    userAgent: () => navigator.userAgent,
    canvasWidth: () => canvas?.width ?? 0,
    canvasHeight: () => canvas?.height ?? 0,
    preferredFormat: () => navigator.gpu.getPreferredCanvasFormat(),
    canvasSurface: () => {
        context ??= canvas.getContext('webgpu');
        return context ? put({ context }) : 0;
    },
    surfaceConfigure: (surface, p) => {
        const s = get(surface);
        s.format = format(u32(p, L.SurfaceConfiguration.format));
        s.context.configure({
            device, format: s.format, alphaMode: 'opaque',
            usage: Number(u64(p, L.SurfaceConfiguration.usage)),
        });
    },
    surfaceUnconfigure: surface => get(surface)?.context.unconfigure(),
    surfaceGetCurrentTexture: (surface, p) => {
        const texture = get(surface).context.getCurrentTexture();
        dv().setUint32(p + L.SurfaceTexture.texture, put(texture), true);
        dv().setUint32(p + L.SurfaceTexture.status, 1, true); // SuccessOptimal
    },

    // Buffers mapped at creation are upload staging. C# fills a shadow in wasm memory, so the browser needs no
    // mapping: the shadow goes through queue.writeBuffer, which runs before any later submit. This also avoids
    // Chrome's limit on large mappedAtCreation allocations, which fails under memory pressure.
    deviceCreateBuffer: (_, p) => {
        const staged = !!u32(p, L.BufferDescriptor.mappedAtCreation);
        let usage = Number(u64(p, L.BufferDescriptor.usage));
        if (staged) usage = (usage & ~GPUBufferUsage.MAP_WRITE) | GPUBufferUsage.COPY_DST;
        const buffer = device.createBuffer({ label: text(p, L.BufferDescriptor.label), usage, size: u64(p, L.BufferDescriptor.size) });
        if (staged) shadowed.add(buffer);
        return put(buffer);
    },
    bufferWriteMapped: (buffer, offset, data, size) => {
        const target = get(buffer);
        if (shadowed.has(target)) {
            device.queue.writeBuffer(target, offset, runtime.localHeapViewU8(), data, size);
            return;
        }
        new Uint8Array(target.getMappedRange(offset, size)).set(runtime.localHeapViewU8().subarray(data, data + size));
    },
    bufferUnmap: buffer => {
        const target = get(buffer);
        if (!shadowed.delete(target)) target.unmap();
    },
    bufferRelease: retire,

    deviceCreateTexture: (_, p) => {
        const viewFormats = array(u32(p, L.TextureDescriptor.viewFormatCount), u32(p, L.TextureDescriptor.viewFormats), 4, f => format(u32(f)));
        return put(device.createTexture({
            label: text(p, L.TextureDescriptor.label),
            usage: Number(u64(p, L.TextureDescriptor.usage)),
            dimension: named('TextureDimension', u32(p, L.TextureDescriptor.dimension), dimension) ?? '2d',
            size: read.extent(p + L.TextureDescriptor.size),
            format: format(u32(p, L.TextureDescriptor.format)),
            mipLevelCount: u32(p, L.TextureDescriptor.mipLevelCount),
            sampleCount: u32(p, L.TextureDescriptor.sampleCount),
            viewFormats,
        }));
    },
    textureCreateView: (texture, p) => {
        const descriptor = p ? {
            label: text(p, L.TextureViewDescriptor.label),
            format: format(u32(p, L.TextureViewDescriptor.format)),
            dimension: named('TextureViewDimension', u32(p, L.TextureViewDescriptor.dimension), dimension),
            baseMipLevel: u32(p, L.TextureViewDescriptor.baseMipLevel),
            mipLevelCount: optional(u32(p, L.TextureViewDescriptor.mipLevelCount)),
            baseArrayLayer: u32(p, L.TextureViewDescriptor.baseArrayLayer),
            arrayLayerCount: optional(u32(p, L.TextureViewDescriptor.arrayLayerCount)),
            aspect: named('TextureAspect', u32(p, L.TextureViewDescriptor.aspect)) ?? 'all',
        } : undefined;
        return put(get(texture).createView(descriptor));
    },
    textureRelease: retire,
    textureViewRelease: release,

    deviceCreateSampler: (_, p) => put(device.createSampler({
        label: text(p, L.SamplerDescriptor.label),
        addressModeU: named('AddressMode', u32(p, L.SamplerDescriptor.addressModeU)),
        addressModeV: named('AddressMode', u32(p, L.SamplerDescriptor.addressModeV)),
        addressModeW: named('AddressMode', u32(p, L.SamplerDescriptor.addressModeW)),
        magFilter: named('FilterMode', u32(p, L.SamplerDescriptor.magFilter)),
        minFilter: named('FilterMode', u32(p, L.SamplerDescriptor.minFilter)),
        mipmapFilter: named('MipmapFilterMode', u32(p, L.SamplerDescriptor.mipmapFilter)),
        lodMinClamp: f32(p, L.SamplerDescriptor.lodMinClamp),
        lodMaxClamp: f32(p, L.SamplerDescriptor.lodMaxClamp),
        compare: named('CompareFunction', u32(p, L.SamplerDescriptor.compare)),
        maxAnisotropy: dv().getUint16(p + L.SamplerDescriptor.maxAnisotropy, true),
    })),
    samplerRelease: release,

    deviceCreateShaderModule: (_, p) => {
        // The WGSL source is the chained ShaderSourceWGSL.
        const chain = u32(p, L.ShaderModuleDescriptor.nextInChain);
        return put(device.createShaderModule({ label: text(p, L.ShaderModuleDescriptor.label), code: text(chain, L.ShaderSourceWGSL.code) }));
    },
    shaderModuleRelease: release,

    deviceCreateBindGroupLayout: (_, p) => put(device.createBindGroupLayout({
        label: text(p, L.BindGroupLayoutDescriptor.label),
        entries: array(u32(p, L.BindGroupLayoutDescriptor.entryCount), u32(p, L.BindGroupLayoutDescriptor.entries), L.BindGroupLayoutEntry.$size, layoutEntry),
    })),
    bindGroupLayoutRelease: release,
    deviceCreateBindGroup: (_, p) => put(device.createBindGroup({
        label: text(p, L.BindGroupDescriptor.label),
        layout: get(u32(p, L.BindGroupDescriptor.layout)),
        entries: array(u32(p, L.BindGroupDescriptor.entryCount), u32(p, L.BindGroupDescriptor.entries), L.BindGroupEntry.$size, e => {
            const binding = u32(e, L.BindGroupEntry.binding);
            const buffer = u32(e, L.BindGroupEntry.buffer), sampler = u32(e, L.BindGroupEntry.sampler);
            const view = u32(e, L.BindGroupEntry.textureView);
            if (buffer) return { binding, resource: { buffer: get(buffer), offset: u64(e, L.BindGroupEntry.offset) ?? 0, size: u64(e, L.BindGroupEntry.size) } };
            const resource = get(sampler || view);
            if (!resource) throw new Error(`Bind group entry ${binding} names a released object (${sampler || view})`);
            return { binding, resource };
        }),
    })),
    bindGroupRelease: release,
    deviceCreatePipelineLayout: (_, p) => put(device.createPipelineLayout({
        label: text(p, L.PipelineLayoutDescriptor.label),
        bindGroupLayouts: array(u32(p, L.PipelineLayoutDescriptor.bindGroupLayoutCount), u32(p, L.PipelineLayoutDescriptor.bindGroupLayouts), 4, l => get(u32(l))),
    })),
    pipelineLayoutRelease: release,
    deviceCreateRenderPipeline: (_, p) => put(device.createRenderPipeline(renderPipeline(p))),
    renderPipelineRelease: release,

    deviceCreateCommandEncoder: () => put(device.createCommandEncoder()),
    commandEncoderBeginRenderPass: (encoder, p) => put(get(encoder).beginRenderPass(renderPass(p))),
    commandEncoderCopyBufferToBuffer: (encoder, source, sourceOffset, destination, destinationOffset, size) =>
        get(encoder).copyBufferToBuffer(get(source), sourceOffset, get(destination), destinationOffset, size),
    commandEncoderCopyBufferToTexture: (encoder, source, destination, size) =>
        get(encoder).copyBufferToTexture(read.bufferCopy(source), read.textureCopy(destination), read.extent(size)),
    commandEncoderCopyTextureToBuffer: (encoder, source, destination, size) =>
        get(encoder).copyTextureToBuffer(read.textureCopy(source), read.bufferCopy(destination), read.extent(size)),
    commandEncoderCopyTextureToTexture: (encoder, source, destination, size) =>
        get(encoder).copyTextureToTexture(read.textureCopy(source), read.textureCopy(destination), read.extent(size)),
    commandEncoderFinish: encoder => put(get(encoder).finish()),
    commandEncoderRelease: release,
    commandBufferRelease: release,

    deviceCreateComputePipeline: (_, p) => {
        const compute = p + L.ComputePipelineDescriptor.compute;
        return put(device.createComputePipeline({
            label: text(p, L.ComputePipelineDescriptor.label),
            layout: get(u32(p, L.ComputePipelineDescriptor.layout)) ?? 'auto',
            compute: { module: get(u32(compute, L.ComputeState.module)), entryPoint: text(compute, L.ComputeState.entryPoint) },
        }));
    },
    commandEncoderBeginComputePass: (encoder, p) =>
        put(get(encoder).beginComputePass(p ? { label: text(p, L.ComputePassDescriptor.label) } : undefined)),
    computePassEncoderSetPipeline: (pass, pipeline) => get(pass).setPipeline(get(pipeline)),
    computePassEncoderSetBindGroup: (pass, index, group) => get(pass).setBindGroup(index, get(group)),
    computePassEncoderDispatchWorkgroups: (pass, x, y, z) => get(pass).dispatchWorkgroups(x, y, z),
    computePassEncoderEnd: pass => get(pass).end(),

    renderPassEncoderSetPipeline: (pass, pipeline) => get(pass).setPipeline(get(pipeline)),
    renderPassEncoderSetBindGroup: (pass, index, group, count, offsets) => {
        const dynamic = count ? new Uint32Array(runtime.localHeapViewU8().buffer, offsets, count) : undefined;
        get(pass).setBindGroup(index, get(group), dynamic ?? []);
    },
    renderPassEncoderSetVertexBuffer: (pass, slot, buffer, offset, size) =>
        get(pass).setVertexBuffer(slot, get(buffer), offset, size < 0 ? undefined : size),
    renderPassEncoderSetIndexBuffer: (pass, buffer, indexFormat, offset, size) =>
        get(pass).setIndexBuffer(get(buffer), named('IndexFormat', indexFormat), offset, size < 0 ? undefined : size),
    renderPassEncoderSetViewport: (pass, x, y, width, height, minDepth, maxDepth) =>
        get(pass).setViewport(x, y, width, height, minDepth, maxDepth),
    renderPassEncoderDraw: (pass, vertices, instances, firstVertex, firstInstance) =>
        get(pass).draw(vertices, instances, firstVertex, firstInstance),
    renderPassEncoderDrawIndexed: (pass, indices, instances, firstIndex, baseVertex, firstInstance) =>
        get(pass).drawIndexed(indices, instances, firstIndex, baseVertex, firstInstance),
    renderPassEncoderEnd: pass => get(pass).end(),
    renderPassEncoderRelease: release,

    queueWriteBuffer: (queue, buffer, offset, data, size) =>
        get(queue).writeBuffer(get(buffer), offset, runtime.localHeapViewU8(), data, size),
    queueSubmit: (queue, count, commands) => {
        get(queue).submit(array(count, commands, 4, c => get(u32(c))));
        for (const object of retired) object.destroy();
        retired = [];
    },
    release,
    addRef: id => references.set(id, (references.get(id) ?? 0) + 1),
};

/**
 * Open the adapter and device before .NET starts, then register the imports. Call once per page.
 * Returns the device, or null when the browser has no WebGPU.
 */
export async function install(dotnetRuntime, target, options = {}) {
    runtime = dotnetRuntime;
    canvas = target;
    adapter = await navigator.gpu?.requestAdapter({ powerPreference: 'high-performance', ...options });
    if (adapter) {
        const requiredFeatures = ['texture-compression-bc', 'texture-compression-astc', 'float32-filterable']
            .filter(feature => adapter.features.has(feature));
        const requiredLimits = {};
        for (const name of ['maxTextureDimension2D', 'maxBindGroups', 'maxSampledTexturesPerShaderStage',
            'maxSamplersPerShaderStage', 'maxUniformBufferBindingSize', 'maxVertexBuffers', 'maxVertexAttributes',
            'maxColorAttachmentBytesPerSample', 'maxInterStageShaderVariables'])
            requiredLimits[name] = adapter.limits[name];
        device = await adapter.requestDevice({ requiredFeatures, requiredLimits });
        device.addEventListener('uncapturederror', event => {
            console.error('WebGPU:', event.error.message);
            errors.push(event.error.message);
        });
        device.lost.then(info => {
            if (info.reason === 'destroyed') return;
            console.error(`WebGPU: device lost: ${info.message}`);
            errors.push(`Device lost: ${info.message}`);
        });
    }
    runtime.setModuleImports('mantis-gpu', imports);
    return device ?? null;
}

/**
 * Copy an RGBA8 texture into a buffer behind the work already queued and resolve with its rows, unpadded.
 * Pass the handle C# got from Api.GetGPUTextureNative. Other formats pass their bytes per pixel and get raw bytes.
 */
export async function readTexture(handle, width, height, pixelBytes = 4) {
    const rowBytes = width * pixelBytes, padded = Math.ceil(rowBytes / 256) * 256;
    const buffer = device.createBuffer({ size: padded * height, usage: GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ });
    const encoder = device.createCommandEncoder();
    encoder.copyTextureToBuffer({ texture: get(handle) }, { buffer, bytesPerRow: padded }, [width, height]);
    device.queue.submit([encoder.finish()]);
    await buffer.mapAsync(GPUMapMode.READ);
    const source = new Uint8Array(buffer.getMappedRange());
    const pixels = new Uint8ClampedArray(rowBytes * height);
    for (let y = 0; y < height; y++) pixels.set(source.subarray(y * padded, y * padded + rowBytes), y * rowBytes);
    buffer.destroy();
    return pixels;
}

/** The adapter's vendor, architecture, device and description, for logs and software detection. */
export const adapterName = () => {
    const info = adapter?.info ?? {};
    return [info.vendor, info.architecture, info.device, info.description].filter(Boolean).join(' ');
};

/** The canvas texture format the page presents in. */
export const canvasFormat = () => navigator.gpu?.getPreferredCanvasFormat();

/**
 * The textures and buffers C# still holds, for tests that check resources are released.
 * Textures carry format, size and usage; buffers carry size and usage.
 */
export const live = () => {
    const textures = [], buffers = [];
    for (const object of objects) {
        if (object instanceof GPUTexture)
            textures.push({ format: object.format, width: object.width, height: object.height,
                layers: object.depthOrArrayLayers, mips: object.mipLevelCount, samples: object.sampleCount, usage: object.usage });
        else if (object instanceof GPUBuffer) buffers.push({ size: object.size, usage: object.usage });
    }
    return { textures, buffers };
};
