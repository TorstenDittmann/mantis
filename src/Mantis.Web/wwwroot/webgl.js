import { litVertex, litFragment, shadowVertex, shadowFragment } from './lighting.js';

const vertex = `#version 300 es
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
layout(location = 4) in mat4 model;
layout(location = 8) in vec4 tint;
uniform mat4 viewProjection;
out vec4 albedo;
out vec2 coord;

void main() {
    gl_Position = viewProjection * model * vec4(position, 1.0);
    // The shared projection uses a 0..1 depth range. WebGL expects -1..1.
    gl_Position.z = 2.0 * gl_Position.z - gl_Position.w;
    vec3 sun = normalize(vec3(-.5, 1., .35));
    float light = all(equal(normal, vec3(0.))) ? 1.
        : .58 + .42 * max(0., dot(normalize(mat3(model) * normal), sun));
    albedo = color * tint * vec4(vec3(light), 1.);
    coord = uv;
}`;

const fragment = `#version 300 es
precision highp float;
uniform sampler2D atlas;
in vec4 albedo;
in vec2 coord;
out vec4 pixel;

void main() {
    pixel = albedo * texture(atlas, coord);
    if (pixel.a < .01) discard;
}`;

export function createRenderer(canvas, runtime, { cinematic, paused, commands, quality = 'auto', profile = false }) {
    if (!['auto', 'review', 'standard', 'cinematic'].includes(quality))
        throw new Error('Invalid quality. Expected auto, review, standard or cinematic.');
    const gl = canvas.getContext('webgl2', {
        alpha: false, antialias: quality === 'auto' ? cinematic : quality === 'cinematic',
        powerPreference: cinematic ? 'high-performance' : 'default'
    });
    if (!gl) throw new Error('WebGL 2 is unavailable. Enable graphics acceleration or use a browser with software rendering.');
    const info = (cinematic || commands || profile) && gl.getExtension('WEBGL_debug_renderer_info');
    const renderer = info ? gl.getParameter(info.UNMASKED_RENDERER_WEBGL) : '';
    // Profiling must not change the automatic quality of a simple game.
    const software = !!(cinematic || commands) && /swiftshader|llvmpipe|softpipe|software/i.test(renderer);
    const meter = profile ? createProfiler(gl, renderer || gl.getParameter(gl.RENDERER) || 'WebGL 2',
        quality, Math.max(1, gl.getParameter(gl.SAMPLES))) : null;

    function pipeline(vs, fs) {
        const program = gl.createProgram();
        for (const [type, source] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
            const shader = gl.createShader(type);
            gl.shaderSource(shader, source);
            gl.compileShader(shader);
            if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader));
            gl.attachShader(program, shader);
            gl.deleteShader(shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
        gl.useProgram(program);
        const uniforms = { program };
        for (const name of ['viewProjection', 'lightViewProjection', 'eyeTime', 'sunExposure', 'flash', 'haze', 'material'])
            uniforms[name] = gl.getUniformLocation(program, name);
        gl.uniform1i(gl.getUniformLocation(program, 'atlas'), 0);
        gl.uniform1i(gl.getUniformLocation(program, 'shadowMap'), 1);
        return uniforms;
    }

    function texture() {
        const texture = gl.createTexture();
        gl.bindTexture(gl.TEXTURE_2D, texture);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
        return texture;
    }

    // Allocate programs and the depth-only target only for scenes with lights.
    function shadows() {
        const lowPower = quality === 'auto' && !paused && (software || matchMedia('(pointer: coarse)').matches);
        const size = quality === 'review' || lowPower ? 1024 : 2048;
        const framebuffer = gl.createFramebuffer();
        gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer);
        gl.activeTexture(gl.TEXTURE1);
        const map = texture();
        gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, size, size);
        gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, map, 0);
        gl.drawBuffers([gl.NONE]);
        gl.readBuffer(gl.NONE);
        if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE)
            throw new Error('Cannot create the shadow map.');
        gl.activeTexture(gl.TEXTURE0);
        return { framebuffer, size, shadow: pipeline(shadowVertex, shadowFragment), lit: pipeline(litVertex, litFragment) };
    }

    let basic, light;
    gl.enable(gl.DEPTH_TEST);
    gl.depthFunc(gl.LEQUAL);
    gl.enable(gl.BLEND);
    gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    texture();

    const vertices = [], indices = [], instances = [];
    const stats = { drawCalls: 0, uploadedBytes: 0, geometryBuffers: 0, geometryBytes: 0, vertexArrays: 0, software };
    if (meter) {
        stats.instrument = meter.instrument;
        canvas.addEventListener('webglcontextlost', () => meter.discard('context-lost'));
        window.addEventListener('pagehide', () => meter.discard('page-hidden'));
    }
    function setTexture(data, width, height) {
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE,
            runtime.localHeapViewU8(), data >>> 0);
        stats.uploadedBytes += width * height * 4;
    }

    // .NET owns the source data. WebGL copies directly from the current wasm
    // heap within each synchronous import, so growing the heap is safe.
    function upload(target, slot, src, bytes, mode) {
        gl.bindBuffer(target, slot.buffer);
        if (slot.capacity >= bytes && slot.capacity <= 2 * bytes) {
            gl.bufferSubData(target, 0, runtime.localHeapViewU8(), src >>> 0, bytes);
        } else {
            gl.bufferData(target, runtime.localHeapViewU8(), mode, src >>> 0, bytes);
            stats.geometryBytes += bytes - slot.capacity;
            slot.capacity = bytes;
        }
        stats.uploadedBytes += bytes;
    }

    function newBuffer() {
        stats.geometryBuffers++;
        return { buffer: gl.createBuffer(), capacity: 0 };
    }

    function releaseBuffer(slot) {
        gl.deleteBuffer(slot.buffer);
        stats.geometryBuffers--;
        stats.geometryBytes -= slot.capacity;
    }

    function releaseVao(group) {
        if (!group.vao) return;
        group.vertex.groups.delete(group);
        group.index.groups.delete(group);
        gl.deleteVertexArray(group.vao);
        group.vertex = group.index = group.vao = null;
        stats.vertexArrays--;
    }

    // A VAO can keep a deleted mesh's buffers alive, including when its instance
    // group survives but has no active pass this frame. Detach those references too.
    function retire(vertexIds, vertexCount, indexIds, indexCount, groupIds, groupCount) {
        gl.bindVertexArray(null);
        const ids = runtime.localHeapViewI32();
        for (let i = 0; i < groupCount; i++) {
            const id = ids[(groupIds >>> 2) + i];
            releaseVao(instances[id]);
            releaseBuffer(instances[id]);
            instances[id] = null;
        }
        retireSlots(vertices, vertexIds, vertexCount);
        retireSlots(indices, indexIds, indexCount);

        function retireSlots(slots, pointer, count) {
            for (let i = 0; i < count; i++) {
                const id = ids[(pointer >>> 2) + i], slot = slots[id];
                for (const group of slot.groups) releaseVao(group);
                releaseBuffer(slot);
                slots[id] = null;
            }
        }
    }

    function setVertices(id, data, bytes, dynamic) {
        const vertex = vertices[id] ??= { ...newBuffer(), groups: new Set() };
        upload(gl.ARRAY_BUFFER, vertex, data, bytes, dynamic ? gl.DYNAMIC_DRAW : gl.STATIC_DRAW);
    }

    function setIndices(id, data, count) {
        const index = indices[id] ??= { ...newBuffer(), groups: new Set() };
        // ELEMENT_ARRAY_BUFFER is VAO state. Do not edit a previous draw's bindings.
        gl.bindVertexArray(null);
        upload(gl.ELEMENT_ARRAY_BUFFER, index, data, count * 4, gl.STATIC_DRAW);
        index.count = count;
    }

    function setInstances(id, data, count) {
        const group = instances[id] ??= newBuffer();
        upload(gl.ARRAY_BUFFER, group, data, count * 80, gl.DYNAMIC_DRAW);
        group.count = count;
    }

    // Hundreds of spatial batches can share a mesh. Keep a VAO per instance
    // slot so both passes can reuse all attribute pointers on subsequent frames.
    function bind(vertex, index, group) {
        if (!group.vao) {
            group.vao = gl.createVertexArray();
            stats.vertexArrays++;
        }
        gl.bindVertexArray(group.vao);
        if (group.vertex === vertex && group.index === index) return;
        group.vertex?.groups.delete(group);
        group.index?.groups.delete(group);
        group.vertex = vertex;
        group.index = index;
        vertex.groups.add(group);
        index.groups.add(group);
        gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, index.buffer);
        gl.bindBuffer(gl.ARRAY_BUFFER, vertex.buffer);
        // Vertex: XYZ, normal, RGBA, UV. Instance: 4x4 model matrix, RGBA.
        for (let i = 0; i < 9; i++) gl.enableVertexAttribArray(i);
        gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 48, 0);
        gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 48, 12);
        gl.vertexAttribPointer(2, 4, gl.FLOAT, false, 48, 24);
        gl.vertexAttribPointer(3, 2, gl.FLOAT, false, 48, 40);
        gl.bindBuffer(gl.ARRAY_BUFFER, group.buffer);
        for (let j = 0; j < 5; j++) {
            gl.vertexAttribDivisor(j + 4, 1);
            gl.vertexAttribPointer(j + 4, 4, gl.FLOAT, false, 80, j * 16);
        }
    }

    // Keep the bits in sync with Mantis.Rendering.RenderPass.
    const COLOR = 1, SHADOW = 2, OVERLAY = 4;
    const identity = new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);
    function drawPass(shader, matrix, draws, count, lighting, pass) {
        const data = runtime.localHeapViewF32(), ids = runtime.localHeapViewI32();
        const start = draws >>> 2;
        gl.useProgram(shader.program);
        // Column-major GLSL reads System.Numerics row vectors transposed.
        if (pass === OVERLAY) gl.uniformMatrix4fv(shader.viewProjection, false, identity);
        else gl.uniformMatrix4fv(shader.viewProjection, false, data, matrix >>> 2, 16);
        if (lighting) {
            const p = lighting >>> 2;
            gl.uniformMatrix4fv(shader.lightViewProjection, false, data, p, 16);
            gl.uniform4fv(shader.eyeTime, data, p + 16, 4);
            gl.uniform4fv(shader.sunExposure, data, p + 20, 4);
            gl.uniform4fv(shader.flash, data, p + 24, 4);
            gl.uniform4fv(shader.haze, data, p + 28, 4);
        }
        let hasOverlay = false;
        let material = -1;
        // WebRenderer sends vertex, index, instance, surface and pass for each draw.
        for (let i = start; i < start + count; i += 5) {
            if (ids[i + 4] & OVERLAY) hasOverlay = true;
            if (!(ids[i + 4] & pass)) continue;
            const surface = ids[i + 3];
            // Water, smoke and sky receive light without casting a shadow.
            if (pass === SHADOW && (surface === 2 || surface === 5 || surface === 7)) continue;
            if (lighting && material !== surface) {
                gl.uniform4f(shader.material, surface, 0, 0, 0);
                material = surface;
            }
            const vertex = vertices[ids[i]], index = indices[ids[i + 1]], group = instances[ids[i + 2]];
            bind(vertex, index, group);
            gl.drawElementsInstanced(gl.TRIANGLES, index.count, gl.UNSIGNED_INT, 0, group.count);
            stats.drawCalls++;
        }
        return hasOverlay;
    }

    function submit(matrix, color, draws, count, lighting) {
        stats.drawCalls = 0;
        if (lighting) {
            light ??= shadows();
            meter?.beginPass('shadow', light.size);
            gl.bindFramebuffer(gl.FRAMEBUFFER, light.framebuffer);
            gl.viewport(0, 0, light.size, light.size);
            gl.clear(gl.DEPTH_BUFFER_BIT);
            drawPass(light.shadow, matrix, draws, count, lighting, SHADOW);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
            meter?.endPass();
        } else {
            basic ??= pipeline(vertex, fragment);
        }
        const data = runtime.localHeapViewF32(), p = color >>> 2;
        meter?.beginPass('color');
        gl.viewport(0, 0, canvas.width, canvas.height);
        gl.clearColor(data[p], data[p + 1], data[p + 2], data[p + 3]);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        const overlay = drawPass(lighting ? light.lit : basic, matrix, draws, count, lighting, COLOR);
        meter?.endPass();
        if (overlay) {
            basic ??= pipeline(vertex, fragment);
            meter?.beginPass('overlay');
            gl.clear(gl.DEPTH_BUFFER_BIT);
            drawPass(basic, matrix, draws, count, 0, OVERLAY);
            meter?.endPass();
        }
    }
    runtime.setModuleImports('renderer', {
        setTexture, setVertices, setIndices, setInstances, retire, submit, beginSubmission: () => meter?.beginSubmission()
    });
    return stats;
}

// One measurement owns all queries for its frame. Never attach delayed GPU
// results to a newer CPU frame, even if a paused view redraws the same tick.
export function createProfiler(gl, driver, preset, samples, output = window) {
    const ext = gl.getExtension('EXT_disjoint_timer_query_webgl2');
    const pending = [];
    let pollId = null, serial = 0, tick = 0, simulationMs = 0;
    let current, pass, passStart, drawing, submission;
    output.mantisGpuProfile = null;

    function release(frame, status) {
        frame.data.gpuStatus = status;
        for (const { query } of frame.queries) gl.deleteQuery(query);
    }

    function discard(status) {
        if (pollId !== null) cancelAnimationFrame(pollId);
        pollId = null;
        for (const frame of pending) release(frame, status);
        pending.length = 0;
        output.mantisGpuProfile = null;
    }

    function schedule() {
        if (pollId === null && pending.length) pollId = requestAnimationFrame(poll);
    }

    function poll() {
        pollId = null;
        if (gl.isContextLost()) return discard('context-lost');
        // Checking availability never waits for completion. A disjoint event
        // invalidates every outstanding interval, including any just completed.
        for (const frame of pending)
            frame.ready = frame.queries.every(({ query }) => gl.getQueryParameter(query, gl.QUERY_RESULT_AVAILABLE));
        if (gl.getParameter(ext.GPU_DISJOINT_EXT)) return discard('disjoint');
        for (let i = pending.length - 1; i >= 0; i--) {
            const frame = pending[i];
            if (!frame.ready && ++frame.polls < 180) continue;
            pending.splice(i, 1);
            if (!frame.ready) {
                release(frame, 'timeout');
                continue;
            }
            const ns = frame.queries.map(({ query }) => gl.getQueryParameter(query, gl.QUERY_RESULT));
            if (ns.some(n => !Number.isFinite(n) || n < 0)) {
                release(frame, 'invalid');
                continue;
            }
            frame.queries.forEach(({ pass }, j) => { pass.gpuMs = ns[j] / 1e6; });
            release(frame, 'ready');
            if (!output.mantisGpuProfile || output.mantisGpuProfile.frame < frame.data.frame)
                output.mantisGpuProfile = frame.data;
        }
        schedule(); // Paused games may never submit another frame.
    }

    function beginSubmission() {
        if (!current) return;
        submission = performance.now();
        current.data.sceneMs = submission - drawing;
    }

    function beginPass(name, shadowSize) {
        if (!current) return;
        if (name === 'shadow') current.data.quality.shadowSize = shadowSize;
        pass = current.data.passes[name] = { cpuMs: 0, gpuMs: null };
        if (current.data.gpuStatus === 'pending') {
            const query = gl.createQuery();
            if (query) {
                current.queries.push({ pass, query });
                gl.beginQuery(ext.TIME_ELAPSED_EXT, query);
            } else current.data.gpuStatus = 'invalid';
        }
        passStart = performance.now();
    }

    function endPass() {
        if (!current) return;
        pass.cpuMs = performance.now() - passStart;
        if (current.data.gpuStatus === 'pending') gl.endQuery(ext.TIME_ELAPSED_EXT);
        pass = null;
    }

    function instrument(host) {
        // The .NET exports are read-only. Decorate only the simulation entry
        // points and Draw. Do not charge startup or trace validation to a tick.
        const game = Object.create(host);
        for (const name of ['Seek', 'Advance', 'AdvanceCommands', 'Animate']) {
            if (!host[name]) continue;
            Object.defineProperty(game, name, { value(...args) {
                const start = performance.now();
                tick = host[name](...args);
                simulationMs += performance.now() - start;
                return tick;
            } });
        }
        Object.defineProperty(game, 'Draw', { value(...args) {
            // Bound outstanding work to eight frames (at most 24 queries).
            if (pending.length === 8) release(pending.shift(), 'backlog');
            const data = {
                frame: ++serial, tick, quality: { preset, shadowSize: 0, samples }, driver,
                simulationMs, sceneMs: null, submissionMs: null,
                passes: { shadow: null, color: null, overlay: null },
                gpuStatus: ext ? 'pending' : 'unavailable'
            };
            simulationMs = 0;
            current = { data, queries: [], polls: 0 };
            drawing = performance.now();
            try {
                host.Draw(...args);
                data.submissionMs = performance.now() - submission;
                if (data.gpuStatus === 'pending') pending.push(current);
                else release(current, data.gpuStatus);
                output.mantisProfile = data;
            } catch (error) {
                if (pass) endPass();
                release(current, 'invalid');
                throw error;
            } finally {
                current = null;
            }
            schedule();
        } });
        return game;
    }

    return { instrument, beginSubmission, beginPass, endPass, discard };
}
