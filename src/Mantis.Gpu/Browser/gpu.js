// The browser half of Mantis.Gpu. C# calls the webgpu.h functions it needs through [JSImport]; this module reads
// their descriptors from WebAssembly memory with the wasm32 layout in layout.js and calls navigator.gpu.
// Objects live in a handle table. Handle 0 is null, as in webgpu.h.
import { layout as L, enums as E } from './layout.js';

const UNDEFINED32 = 0xffffffff;
let runtime, adapter, device, canvas, context;
// Whether canvases accept values above white, once a page asked.
let extended = null;
const objects = [null];
const free = [];
const errors = [];
// A lost device takes every object with it. The page opens another one, and C# then builds a new renderer on it.
const loss = { options: {}, lost: false, gone: false, generation: 0, times: [], restored: [] };
// Buffers and textures released while a command buffer may still use them are destroyed after the next submit.
let retired = [];
// Staging buffers whose mapping lives only in wasm memory (see deviceCreateBuffer).
const shadowed = new WeakSet();
// Canvas textures belong to the canvas. Destroying one breaks Firefox, which can return the same texture from a
// later getCurrentTexture call; it expires on its own once presented.
const canvasTextures = new WeakSet();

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

// The timestamps of one frame's passes, for Api.Timing.cs. Its handle stands in for the query set of webgpu.h. The page
// cannot wait for the GPU, so reading goes on by itself and C# asks for the state. The states match TimingFrame.
class PassTimes {
    static READING = 4; static MAPPED = 5; static FAILED = 6;
    constructor(passes) {
        const size = 16 * passes;
        this.device = device;
        this.queries = device.createQuerySet({ type: 'timestamp', count: 2 * passes });
        this.resolved = device.createBuffer({ size, usage: GPUBufferUsage.QUERY_RESOLVE | GPUBufferUsage.COPY_SRC });
        this.readback = device.createBuffer({ size, usage: GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ });
    }
    async read(size) {
        this.state = PassTimes.READING;
        try {
            await this.device.queue.onSubmittedWorkDone();
            if (this.destroyed) return;
            const encoder = this.device.createCommandEncoder();
            encoder.resolveQuerySet(this.queries, 0, size / 8, this.resolved, 0);
            encoder.copyBufferToBuffer(this.resolved, 0, this.readback, 0, size);
            this.device.queue.submit([encoder.finish()]);
            await this.readback.mapAsync(GPUMapMode.READ, 0, size);
            this.state = PassTimes.MAPPED;
        } catch {
            // The device was lost or the renderer closed. The frame has no times.
            this.state = PassTimes.FAILED;
        }
    }
    destroy() {
        this.destroyed = true;
        for (const object of [this.queries, this.resolved, this.readback]) object.destroy();
    }
}
const timestampWrites = p => p ? {
    querySet: get(u32(p, L.PassTimestampWrites.querySet)).queries,
    beginningOfPassWriteIndex: u32(p, L.PassTimestampWrites.beginningOfPassWriteIndex),
    endOfPassWriteIndex: u32(p, L.PassTimestampWrites.endOfPassWriteIndex),
} : undefined;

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
    const descriptor = { label: text(p, L.RenderPassDescriptor.label), colorAttachments,
        timestampWrites: timestampWrites(u32(p, L.RenderPassDescriptor.timestampWrites)) };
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
    if (drop(id) && object?.destroy && !canvasTextures.has(object)) retired.push(object);
};

// Chrome compiles a pipeline from createRenderPipeline on the main thread of its GPU process, which also draws every
// other tab and the browser's own interface, so a scene with dozens of programs froze the whole browser. A page that
// compiles in the background gets a Pending entry in the handle table instead, and createRenderPipelineAsync replaces
// it once compiled. A draw with a pending pipeline is left out and marks its frame as held: the host does not present
// that frame, and the page draws again after compiled() resolves. Shader modules parse on the same thread, so they
// are created just before their pipeline, a few at a time: half of the processor's threads, but at most eight. On a
// laptop with 16 threads eight at once finished a sixth sooner than four, and sixteen no sooner than eight.
const THREADS = globalThis.navigator?.hardwareConcurrency ?? 4;
const COMPILE_LIMIT = Math.max(2, Math.min(4, THREADS - 2), Math.min(8, THREADS >> 1));
class Pending { failed = false; }
class ShaderSource {
    constructor(code, label) { this.code = code; this.label = label; }
    get module() {
        if (this.owner !== device) {
            this.owner = device;
            this.created = device.createShaderModule({ label: this.label, code: this.code });
        }
        return this.created;
    }
}
const compiling = {
    background: false, queue: [], running: 0, waiting: [],
    // Pipelines the game waits for: requested and finished. A recorded one counts from when the game asks for it.
    started: 0, finished: 0,
    // Whether the first complete picture is out.
    shown: false,
    // Whether the frame being recorded left out a draw, whether the last finished one did, and the pass doing so.
    skipped: false, held: false, pass: 0,
};
const native = descriptor => ({
    ...descriptor,
    vertex: { ...descriptor.vertex, module: descriptor.vertex.module.module },
    fragment: descriptor.fragment && { ...descriptor.fragment, module: descriptor.fragment.module.module },
});
// Why a pipeline of a lost device never arrives. The renderer that asked for it goes too, so nobody reports it.
const gone = new Error('The device was lost.');
// Recorded pipelines fill the time in which the game asks for none. They stop when it asks for its first one, because
// they would hold back the picture, and go on one at a time once the picture is out.
const room = job => job.wanted || compiling.started === 0 ? COMPILE_LIMIT : compiling.shown ? 1 : 0;
function pump() {
    while (compiling.queue.length && compiling.running < room(compiling.queue[0])) {
        const job = compiling.queue.shift(), { create, resolve, reject } = job, owner = device;
        const current = () => owner === device && !loss.lost;
        compiling.running++;
        // The descriptor is built here, so its shader modules are not created before their turn.
        new Promise(done => done(owner.createRenderPipelineAsync(create()))).then(
            pipeline => current() ? resolve(pipeline) : reject(gone),
            error => reject(current() ? error : gone)).finally(() => {
            compiling.running--;
            job.done = true;
            if (job.wanted) compiling.finished++;
            pump();
            if (compiling.finished === compiling.started) for (const done of compiling.waiting.splice(0)) done();
        });
    }
}
// What the game asked for goes before what an earlier visit recorded.
const enqueue = job => {
    const at = job.wanted ? compiling.queue.findIndex(other => !other.wanted) : -1;
    compiling.queue.splice(at < 0 ? compiling.queue.length : at, 0, job);
};
function launch(create, wanted) {
    const job = { create, wanted, done: false };
    job.pipeline = new Promise((resolve, reject) => Object.assign(job, { resolve, reject }));
    if (wanted) compiling.started++;
    enqueue(job);
    pump();
    return job;
}
const compile = create => launch(create, true).pipeline;
// The game asks for a recorded pipeline whose compile has not finished.
function want(job) {
    if (!job.wanted && !job.done) {
        job.wanted = true;
        compiling.started++;
        const at = compiling.queue.indexOf(job);
        if (at >= 0) {
            compiling.queue.splice(at, 1);
            enqueue(job);
            pump();
        }
    }
    return job.pipeline;
}

// A handle that holds a pipeline once it has compiled.
function later(work) {
    const pending = new Pending(), id = put(pending);
    work.then(pipeline => {
        // C# may have released the handle meanwhile, and another object may use its number.
        if (objects[id] === pending) objects[id] = pipeline;
    }, error => {
        if (error === gone) return;
        // C# throws this at its next submit. Its draws stay left out without holding frames back.
        pending.failed = true;
        console.error('WebGPU:', error.message);
        errors.push(error.message);
    });
    return id;
}

/** Resolves once every pipeline the game requested so far has compiled. */
export const compiled = () => compiling.finished === compiling.started ? Promise.resolve()
    : new Promise(resolve => compiling.waiting.push(resolve));
/** The first complete picture is out, so what earlier visits recorded and this one has not asked for may compile. */
export function pictureShown() {
    if (compiling.shown) return;
    compiling.shown = true;
    pump();
}
/** Background compilation: pipelines requested and finished, and whether the last frame was held back for one. */
export const compileState = () => ({ started: compiling.started, finished: compiling.finished, held: compiling.held });

// The pipeline cache, the browser half of Api.PipelineCache.cs. Every render pipeline the page creates is recorded
// as a recipe: its state as JSON, with shader modules named by a hash of their WGSL and layouts by their entries.
// The next load of the same game on the same adapter and browser build compiles every recorded pipeline with
// createRenderPipelineAsync, and hands it out when C# asks for the same recipe. A page that compiles in the background
// goes on meanwhile, and a pipeline asked for early waits for the compile that already runs. The recipe is the key, so
// an edited shader never matches a stale entry; entries no session uses again are pruned. A changed adapter
// description, browser version or recipe format discards the whole cache. Records live in IndexedDB.
// The WGSL lies beside the records, one entry per text, because all of it together is megabytes: a page that finds one
// new shader during play then writes that one.
// Games on one site share the database, so each keeps a record of its own. Otherwise a small game would compile the
// shaders of every other one. A game is known by its page's folder and the name that the export put into the page,
// because two games can take turns at one local address.
const CACHE_FORMAT = 3;
const GAME = globalThis.document
    ? location.pathname.replace(/[^/]*$/, '') + (document.querySelector('meta[name=mantis-game]')?.content ?? document.title) : '';
// Records of games nobody opened for this long make room.
const FORGET_MS = 90 * 24 * 3600 * 1000;
const cache = {
    enabled: false, store: null, keep: 4, invalidated: null, error: null,
    loaded: 0, pruned: 0, warmed: 0, warmMs: 0, hits: 0, compiled: 0, modulesReused: 0, modulesCompiled: 0,
    // Pipelines still compiling ahead of use while the page goes on.
    pending: 0, deferred: false,
    // Recipe JSON -> the compile of a recorded pipeline that has not finished.
    warming: new Map(),
    // Recipe JSON -> sessions since last use. Hash -> { code, module }. Recipe JSON -> compiled pipeline.
    entries: new Map(), modules: new Map(), warm: new Map(),
    // Recipe JSON of warmed pipelines the page asked for, at least once.
    served: new Set(),
    // Hashes of the WGSL in the database.
    stored: new Set(),
    key: '', driver: '', dirty: false, saving: null,
};
// Shader module -> hash of its WGSL; bind group layout -> entries; pipeline layout -> its groups' entries.
const recipes = new WeakMap();

// A 53-bit hash of a string, as hex. Module lookups compare the full text too, so a collision cannot hand out the wrong module.
const hash = text => {
    let h1 = 0xdeadbeef, h2 = 0x41c6ce57;
    for (let i = 0; i < text.length; i++) {
        const c = text.charCodeAt(i);
        h1 = Math.imul(h1 ^ c, 2654435761);
        h2 = Math.imul(h2 ^ c, 1597334677);
    }
    h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507) ^ Math.imul(h2 ^ (h2 >>> 13), 3266489909);
    h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507) ^ Math.imul(h1 ^ (h1 >>> 13), 3266489909);
    return (4294967296 * (2097151 & h2) + (h1 >>> 0)).toString(16).padStart(14, '0') + text.length.toString(16);
};

// The descriptor with its GPU objects replaced by their recipes, as JSON, or null when one is unknown.
const recipeOf = descriptor => {
    const layout = recipes.get(descriptor.layout);
    const vertex = recipes.get(descriptor.vertex.module);
    const fragment = descriptor.fragment && recipes.get(descriptor.fragment.module);
    if (!layout || !vertex || (descriptor.fragment && !fragment)) return null;
    const { label, ...rest } = descriptor;
    return JSON.stringify({
        ...rest, layout,
        vertex: { ...descriptor.vertex, module: vertex },
        fragment: descriptor.fragment && { ...descriptor.fragment, module: fragment },
    });
};

const databaseRequest = request => new Promise((resolve, reject) => {
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
});

const openDatabase = () => {
    const request = indexedDB.open('mantis-pipelines', CACHE_FORMAT);
    request.onupgradeneeded = () => {
        const store = request.result;
        for (const name of [...store.objectStoreNames]) store.deleteObjectStore(name);
        store.createObjectStore('adapters');
        // Keyed by adapter and hash.
        store.createObjectStore('shaders');
    };
    return databaseRequest(request).then(store => {
        // A page with a newer format in another tab may replace the database. This page then stops recording.
        store.onversionchange = () => {
            cache.enabled = false;
            store.close();
        };
        return store;
    });
};
const shadersOf = key => IDBKeyRange.bound([key], [key, []]);

const adapterKey = () => {
    const info = adapter.info ?? {};
    return [info.vendor, info.architecture, info.device, GAME].map(part => part ?? '').join('|');
};

async function openCache(keep, defer) {
    const start = performance.now();
    cache.key = adapterKey();
    cache.driver = [adapterName(), navigator.userAgent, `recipe ${CACHE_FORMAT}`].join(' | ');
    cache.keep = keep;
    try {
        cache.store = await openDatabase();
        const read = cache.store.transaction(['adapters', 'shaders']);
        const [record, names, texts] = await Promise.all([
            databaseRequest(read.objectStore('adapters').get(cache.key)),
            databaseRequest(read.objectStore('shaders').getAllKeys(shadersOf(cache.key))),
            databaseRequest(read.objectStore('shaders').getAll(shadersOf(cache.key))),
        ]);
        const stored = new Map(names.map(([, h], i) => [h, texts[i]]));
        for (const h of stored.keys()) cache.stored.add(h);
        if (record && record.format !== CACHE_FORMAT) cache.invalidated = 'format';
        else if (record && record.driver !== cache.driver) cache.invalidated = 'driver';
        else if (record) {
            for (const [key, idle] of record.entries) cache.entries.set(key, idle);
            cache.loaded = cache.entries.size;
            for (const [key, idle] of cache.entries) {
                const recipe = JSON.parse(key);
                const missing = [recipe.vertex.module, recipe.fragment?.module].some(h => h && !stored.has(h));
                if (idle + 1 > keep || missing) {
                    cache.entries.delete(key);
                    cache.pruned++;
                } else cache.entries.set(key, idle + 1);
            }
            for (const key of cache.entries.keys()) {
                const recipe = JSON.parse(key);
                for (const h of [recipe.vertex.module, recipe.fragment?.module])
                    if (h && !cache.modules.has(h)) {
                        const module = new ShaderSource(stored.get(h));
                        recipes.set(module, h);
                        cache.modules.set(h, { code: stored.get(h), module });
                    }
            }
        }
    } catch (error) {
        cache.error = String(error?.message ?? error);
        return;
    }
    cache.enabled = true;
    cache.deferred = defer;
    cache.pending = cache.entries.size;
    // Compile everything, a few at a time so other tabs keep drawing. A recipe that no longer compiles is dropped. A page
    // that compiles in the background sets its game up meanwhile. In a deferred warm-up without that, a pipeline asked
    // for before its compile finished is compiled again where it is first used.
    const warming = Promise.all([...cache.entries.keys()].map(async key => {
        const recipe = JSON.parse(key);
        // A page that waits for all of them shows how many are left.
        const work = launch(() => native({
            ...recipe,
            layout: device.createPipelineLayout({ bindGroupLayouts: recipe.layout.map(entries => device.createBindGroupLayout({ entries })) }),
            vertex: { ...recipe.vertex, module: cache.modules.get(recipe.vertex.module).module },
            fragment: recipe.fragment && { ...recipe.fragment, module: cache.modules.get(recipe.fragment.module).module },
        }), !compiling.background);
        cache.warming.set(key, work);
        try {
            const pipeline = await work.pipeline;
            // Keep only pipelines nobody compiled at use in the meantime.
            if (!cache.served.has(key)) {
                cache.warm.set(key, pipeline);
                cache.warmed++;
            }
        } catch (error) {
            if (error === gone) return;
            // A page that asked for it meanwhile compiles it itself and records it again.
            if (!cache.served.has(key)) cache.entries.delete(key);
            cache.pruned++;
        } finally {
            cache.warming.delete(key);
            cache.pending--;
        }
    })).then(() => {
        cache.warmMs = performance.now() - start;
        cache.dirty = true;
        forgetGames().catch(() => {});
        return saveCache();
    });
    if (!defer && !compiling.background) await warming;
}

// Drop what games recorded that nobody opened for a long time.
async function forgetGames() {
    const transaction = cache.store.transaction(['adapters', 'shaders'], 'readwrite');
    const adapters = transaction.objectStore('adapters');
    const [keys, records] = await Promise.all([databaseRequest(adapters.getAllKeys()), databaseRequest(adapters.getAll())]);
    keys.forEach((key, i) => {
        if (key === cache.key || Date.now() - records[i].opened < FORGET_MS) return;
        adapters.delete(key);
        transaction.objectStore('shaders').delete(shadersOf(key));
    });
}

// Write the record and the shaders it does not have yet when pipelines were recorded or used since the last write, and
// drop shaders that no entry uses. Only one write runs at a time.
function saveCache() {
    if (!cache.enabled || !cache.dirty || cache.saving) return cache.saving;
    cache.dirty = false;
    const used = new Set();
    for (const key of cache.entries.keys()) {
        const recipe = JSON.parse(key);
        for (const h of [recipe.vertex.module, recipe.fragment?.module])
            if (h) used.add(h);
    }
    const record = { format: CACHE_FORMAT, driver: cache.driver, opened: Date.now(), entries: [...cache.entries] };
    const transaction = cache.store.transaction(['adapters', 'shaders'], 'readwrite');
    transaction.objectStore('adapters').put(record, cache.key);
    const shaders = transaction.objectStore('shaders');
    for (const h of used)
        if (!cache.stored.has(h)) {
            shaders.put(cache.modules.get(h).code, [cache.key, h]);
            cache.stored.add(h);
        }
    for (const h of cache.stored)
        if (!used.has(h)) {
            shaders.delete([cache.key, h]);
            cache.stored.delete(h);
        }
    cache.saving = new Promise(resolve => {
        transaction.oncomplete = resolve;
        transaction.onerror = transaction.onabort = () => {
            cache.error = String(transaction.error?.message ?? 'write failed');
            // Nothing of it was kept. The next write brings every shader again.
            cache.stored.clear();
            resolve();
        };
    }).then(() => {
        cache.saving = null;
        if (cache.dirty) setTimeout(saveCache, 0);
    });
    return cache.saving;
}

/** Wait until the pipeline cache has written what the page recorded so far, for tests and pages about to close. */
export async function flushPipelineCache() {
    while (cache.saving || (cache.enabled && cache.dirty)) await (cache.saving ?? saveCache());
}

/** Drop the stored pipeline cache of every adapter, for example to measure a cold start. */
export async function clearPipelineCache() {
    const store = await openDatabase();
    const transaction = store.transaction(['adapters', 'shaders'], 'readwrite');
    transaction.objectStore('adapters').clear();
    transaction.objectStore('shaders').clear();
    await new Promise(resolve => { transaction.oncomplete = resolve; });
    store.close();
}

const pipelineStats = () => JSON.stringify({
    enabled: cache.enabled, store: cache.enabled ? `indexeddb:mantis-pipelines/${cache.key}` : null,
    invalidated: cache.invalidated, loaded: cache.loaded, pruned: cache.pruned, warmed: cache.warmed,
    warmMs: cache.warmMs, hits: cache.hits, compiled: cache.compiled, modulesReused: cache.modulesReused,
    modulesCompiled: cache.modulesCompiled, entries: cache.entries.size, error: cache.error,
    served: [...cache.served].filter(key => cache.warm.has(key)).length, pending: cache.pending, deferred: cache.deferred,
});

/** The pipeline cache counters, as C# reads them through Api.GetGPUPipelineStats. */
export const pipelineCacheStats = () => JSON.parse(pipelineStats());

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
    pipelineCacheStats: pipelineStats,
    canvasWidth: () => canvas?.width ?? 0,
    canvasHeight: () => canvas?.height ?? 0,
    preferredFormat: () => navigator.gpu.getPreferredCanvasFormat(),
    // Browsers without toneMapping ignore it and clip at white. They lack getConfiguration, or leave the option out of it.
    canvasHdr: () => {
        if (!globalThis.matchMedia?.('(dynamic-range: high)').matches || typeof context?.getConfiguration !== 'function') return false;
        if (extended === null) {
            const probe = new OffscreenCanvas(1, 1).getContext('webgpu');
            try {
                probe.configure({ device, format: 'rgba16float', toneMapping: { mode: 'extended' } });
                extended = probe.getConfiguration()?.toneMapping?.mode === 'extended';
            } catch { extended = false; }
            probe?.unconfigure();
        }
        return extended;
    },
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
            // The only chained struct is SurfaceColorManagement.
            ...u32(p, L.SurfaceConfiguration.nextInChain) && { colorSpace: 'srgb', toneMapping: { mode: 'extended' } },
        });
    },
    surfaceUnconfigure: surface => get(surface)?.context.unconfigure(),
    surfaceGetCurrentTexture: (surface, p) => {
        const texture = get(surface).context.getCurrentTexture();
        canvasTextures.add(texture);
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
        const code = text(chain, L.ShaderSourceWGSL.code);
        if (!cache.enabled) {
            cache.modulesCompiled++;
            return put(new ShaderSource(code, text(p, L.ShaderModuleDescriptor.label)));
        }
        const h = hash(code);
        const shared = cache.modules.get(h);
        if (shared?.code === code) {
            cache.modulesReused++;
            return put(shared.module);
        }
        cache.modulesCompiled++;
        const module = new ShaderSource(code, text(p, L.ShaderModuleDescriptor.label));
        // A colliding hash keeps the first module; this one is used but not cached.
        if (!shared) {
            recipes.set(module, h);
            cache.modules.set(h, { code, module });
        }
        return put(module);
    },
    shaderModuleRelease: release,

    deviceCreateBindGroupLayout: (_, p) => {
        const entries = array(u32(p, L.BindGroupLayoutDescriptor.entryCount), u32(p, L.BindGroupLayoutDescriptor.entries), L.BindGroupLayoutEntry.$size, layoutEntry);
        const layout = device.createBindGroupLayout({ label: text(p, L.BindGroupLayoutDescriptor.label), entries });
        recipes.set(layout, entries);
        return put(layout);
    },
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
    deviceCreatePipelineLayout: (_, p) => {
        const bindGroupLayouts = array(u32(p, L.PipelineLayoutDescriptor.bindGroupLayoutCount), u32(p, L.PipelineLayoutDescriptor.bindGroupLayouts), 4, l => get(u32(l)));
        const layout = device.createPipelineLayout({ label: text(p, L.PipelineLayoutDescriptor.label), bindGroupLayouts });
        const groups = bindGroupLayouts.map(group => recipes.get(group));
        if (groups.every(Boolean)) recipes.set(layout, groups);
        return put(layout);
    },
    pipelineLayoutRelease: release,
    deviceCreateRenderPipeline: (_, p, mayWait) => {
        const descriptor = renderPipeline(p);
        const key = cache.enabled ? recipeOf(descriptor) : null;
        const warm = key && cache.warm.get(key);
        if (warm) {
            cache.hits++;
            cache.served.add(key);
            if (cache.entries.get(key) !== 0) {
                cache.entries.set(key, 0);
                cache.dirty = true;
            }
            return put(warm);
        }
        const early = key && mayWait && compiling.background && cache.warming.get(key);
        if (early) {
            cache.hits++;
            cache.entries.set(key, 0);
            cache.dirty = true;
            // One that no longer compiles is tried again with what the game asked for, which reports the reason.
            return later(want(early).then(pipeline => {
                cache.served.add(key);
                return pipeline;
            }, error => {
                if (error === gone) throw error;
                cache.entries.set(key, 0);
                cache.compiled++;
                return compile(() => native(descriptor));
            }));
        }
        cache.compiled++;
        if (key) {
            // Marks a recipe a deferred warm-up has not finished, so its late result is not kept as unused.
            cache.served.add(key);
            cache.entries.set(key, 0);
            cache.dirty = true;
        }
        if (!mayWait || !compiling.background) return put(device.createRenderPipeline(native(descriptor)));
        return later(compile(() => native(descriptor)));
    },
    // Pipelines requested in the background that have not finished compiling.
    compilingPipelines: () => compiling.background ? compiling.started - compiling.finished : 0,
    // Whether the frame recorded since the last call left out draws whose pipeline was still compiling.
    takeHeldDraws: () => {
        compiling.held = compiling.skipped;
        compiling.skipped = false;
        return compiling.held;
    },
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
            compute: { module: get(u32(compute, L.ComputeState.module)).module, entryPoint: text(compute, L.ComputeState.entryPoint) },
        }));
    },
    commandEncoderBeginComputePass: (encoder, p) =>
        put(get(encoder).beginComputePass(p ? { label: text(p, L.ComputePassDescriptor.label),
            timestampWrites: timestampWrites(u32(p, L.ComputePassDescriptor.timestampWrites)) } : undefined)),
    computePassEncoderSetPipeline: (pass, pipeline) => get(pass).setPipeline(get(pipeline)),
    computePassEncoderSetBindGroup: (pass, index, group) => get(pass).setBindGroup(index, get(group)),
    computePassEncoderDispatchWorkgroups: (pass, x, y, z) => get(pass).dispatchWorkgroups(x, y, z),
    computePassEncoderEnd: pass => get(pass).end(),

    renderPassEncoderSetPipeline: (pass, pipeline) => {
        const target = get(pipeline);
        if (target instanceof Pending) {
            compiling.pass = pass;
            if (!target.failed) compiling.skipped = true;
            return;
        }
        compiling.pass = 0;
        get(pass).setPipeline(target);
    },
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
    renderPassEncoderSetScissorRect: (pass, x, y, width, height) => get(pass).setScissorRect(x, y, width, height),
    renderPassEncoderDraw: (pass, vertices, instances, firstVertex, firstInstance) => {
        if (compiling.pass !== pass) get(pass).draw(vertices, instances, firstVertex, firstInstance);
    },
    renderPassEncoderDrawIndexed: (pass, indices, instances, firstIndex, baseVertex, firstInstance) => {
        if (compiling.pass !== pass) get(pass).drawIndexed(indices, instances, firstIndex, baseVertex, firstInstance);
    },
    renderPassEncoderDrawIndexedIndirect: (pass, buffer, offset) => {
        if (compiling.pass !== pass) get(pass).drawIndexedIndirect(get(buffer), offset);
    },
    renderPassEncoderEnd: pass => {
        compiling.pass = 0;
        get(pass).end();
    },
    renderPassEncoderRelease: release,

    queueWriteBuffer: (queue, buffer, offset, data, size) =>
        get(queue).writeBuffer(get(buffer), offset, runtime.localHeapViewU8(), data, size),
    queueSubmit: (queue, count, commands) => {
        get(queue).submit(array(count, commands, 4, c => get(u32(c))));
        for (const object of retired) object.destroy();
        retired = [];
        // Record pipelines this frame created for the next page load.
        if (cache.dirty) saveCache();
    },

    passTimesCreate: passes => put(new PassTimes(passes)),
    // Ask for the timestamps of the work submitted so far. passTimesState says when they are there.
    passTimesRead: (times, size) => { get(times).read(size); },
    passTimesState: times => get(times).state,
    passTimesTake: (times, target, size) => {
        const { readback } = get(times);
        // A device that was just lost takes the mapping with it.
        try { runtime.localHeapViewU8().set(new Uint8Array(readback.getMappedRange(0, size)), target); }
        catch { return false; }
        readback.unmap();
        return true;
    },
    // A command buffer may still write the queries, so they go after the next submit.
    passTimesRelease: retire,

    release,
    addRef: id => references.set(id, (references.get(id) ?? 0) + 1),
};

// Open an adapter and a device on it, or leave both unset when the browser has none.
async function connect() {
    const found = await navigator.gpu?.requestAdapter({ powerPreference: 'high-performance', ...loss.options });
    if (!found) return false;
    const requiredFeatures = ['texture-compression-bc', 'texture-compression-astc', 'float32-filterable', 'indirect-first-instance',
        'timestamp-query']
        .filter(feature => found.features.has(feature));
    const requiredLimits = {};
    for (const name of ['maxTextureDimension2D', 'maxBindGroups', 'maxSampledTexturesPerShaderStage',
        'maxSamplersPerShaderStage', 'maxUniformBufferBindingSize', 'maxVertexBuffers', 'maxVertexAttributes',
        'maxColorAttachmentBytesPerSample', 'maxInterStageShaderVariables'])
        requiredLimits[name] = found.limits[name];
    const opened = await found.requestDevice({ requiredFeatures, requiredLimits });
    opened.addEventListener('uncapturederror', event => {
        if (opened !== device || loss.lost) return;
        console.error('WebGPU:', event.error.message);
        errors.push(event.error.message);
    });
    [adapter, device] = [found, opened];
    opened.lost.then(info => { if (opened === device) recover(info); });
    return true;
}

// Browsers lose the device when the graphics driver restarts, their GPU process ends or the system changes the
// graphics card. A device lost for the third time within a minute stays lost: the page itself is likely the cause.
async function recover(info) {
    loss.lost = true;
    console.warn(`WebGPU: device lost: ${info.message || info.reason}`);
    const now = performance.now();
    loss.times = [...loss.times.filter(time => now - time < 60000), now];
    let opened = false;
    // A driver that restarts has no adapter for a moment.
    for (let wait = 100; loss.times.length < 3 && !opened && wait <= 6400; wait *= 2) {
        await new Promise(resolve => setTimeout(resolve, wait));
        try { opened = await connect(); }
        catch (error) { console.warn('WebGPU: no new device yet:', error.message); }
    }
    errors.length = 0;
    retired = [];
    if (opened) {
        // Pipelines compile again where they are used. A record belongs to one adapter.
        cache.warm.clear();
        cache.warming.clear();
        if (cache.key !== adapterKey()) cache.enabled = false;
        compiling.skipped = compiling.held = false;
        loss.generation++;
    } else {
        loss.gone = true;
        errors.push(`The graphics device was lost and could not be opened again. Reload the page. ${info.message}`);
    }
    loss.lost = false;
    for (const done of loss.restored.splice(0)) done();
}

/** Whether the device is lost and no other one is open yet. Pages keep their last picture until restored() resolves. */
export const deviceLost = () => loss.lost;
/** How often another device replaced a lost one. */
export const deviceGeneration = () => loss.generation;
/** Whether a lost device was given up. Nothing draws any more on this page. */
export const deviceGone = () => loss.gone;
/** Resolves once a lost device is replaced or given up. The next submit reports the latter. */
export const restored = () => loss.lost ? new Promise(resolve => loss.restored.push(resolve)) : Promise.resolve();
/** The device in use. A lost one is replaced, so do not keep it. */
export const currentDevice = () => device;

/**
 * Open the adapter and device before .NET draws, then register the imports. Call once per page. A page may call
 * openDevice with the same options first, so that the device opens and recorded pipelines compile while it downloads.
 * pipelineCache: false turns the pipeline cache off; { keep: n } prunes entries unused for n page loads (default 4).
 * With the cache on, every pipeline an earlier load of this game recorded is compiled before this returns, unless
 * { defer: true } or background: true lets them compile while the page starts.
 * background: true compiles pipelines without blocking the browser. The page must then draw again, after
 * compiled() resolves, whenever compileState().held is true. Without it a frame waits for its pipelines.
 * Returns the device, or null when the browser has no WebGPU.
 */
export async function install(dotnetRuntime, target, options) {
    runtime = dotnetRuntime;
    canvas = target;
    await (opening ?? open(options));
    opening = null;
    runtime.setModuleImports('mantis-gpu', imports);
    return device ?? null;
}

let opening = null;
/** The first half of install, which needs no runtime. Resolves to the device, or null without WebGPU. */
export const openDevice = options => opening ??= open(options);

async function open({ pipelineCache = true, background = false, ...options } = {}) {
    compiling.background = background;
    loss.options = options;
    if (await connect() && pipelineCache && typeof indexedDB !== 'undefined')
        await openCache(Number.isInteger(pipelineCache.keep) ? pipelineCache.keep : 4, pipelineCache.defer === true);
    return device ?? null;
}

/**
 * Copy an RGBA8 texture into a buffer behind the work already queued and resolve with its rows, unpadded.
 * Pass the handle C# got from Api.GetGPUTextureNative. Other formats pass their bytes per pixel and get raw bytes.
 */
export async function readTexture(handle, width, height, pixelBytes = 4, layer = 0) {
    const rowBytes = width * pixelBytes, padded = Math.ceil(rowBytes / 256) * 256;
    const buffer = device.createBuffer({ size: padded * height, usage: GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ });
    const encoder = device.createCommandEncoder();
    encoder.copyTextureToBuffer({ texture: get(handle), origin: [0, 0, layer] }, { buffer, bytesPerRow: padded }, [width, height]);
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
