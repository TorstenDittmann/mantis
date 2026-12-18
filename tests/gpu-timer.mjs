// Exercise asynchronous EXT_disjoint_timer_query_webgl2 without a GPU.
// Node 22+ loads the same ES modules shipped in the browser export.
import assert from 'node:assert/strict';
import { createProfiler, createRenderer } from '../src/Mantis.Web/wwwroot/webgl.js';

let scheduled = null;
globalThis.requestAnimationFrame = callback => {
    assert.equal(scheduled, null, 'multiple pollers');
    scheduled = callback;
    return 0; // Zero is a valid handle.
};
globalThis.cancelAnimationFrame = id => {
    assert.equal(id, 0);
    scheduled = null;
};
function poll() {
    const callback = scheduled;
    scheduled = null;
    assert.ok(callback, 'missing poller for a paused view');
    callback();
}

function fixture(available = true) {
    const ext = { TIME_ELAPSED_EXT: 1, GPU_DISJOINT_EXT: 2 };
    const live = new Set();
    let active = null;
    const gl = {
        QUERY_RESULT_AVAILABLE: 3, QUERY_RESULT: 4,
        getExtension(name) {
            assert.equal(name, 'EXT_disjoint_timer_query_webgl2');
            return available ? ext : null;
        },
        createQuery() {
            assert.ok(available);
            if (this.failAllocation) return null;
            const query = { ready: false, value: 1250000 };
            live.add(query);
            return query;
        },
        beginQuery(type, query) {
            assert.equal(type, ext.TIME_ELAPSED_EXT);
            assert.equal(active, null, 'overlapping timers');
            active = query;
        },
        endQuery(type) {
            assert.equal(type, ext.TIME_ELAPSED_EXT);
            assert.ok(active);
            active = null;
        },
        getQueryParameter(query, key) {
            assert.ok(live.has(query), 'read after deletion');
            if (key === this.QUERY_RESULT_AVAILABLE) return query.ready;
            assert.equal(key, this.QUERY_RESULT);
            assert.ok(query.ready && !this.disjoint, 'blocking or invalid read');
            return query.value;
        },
        deleteQuery(query) {
            assert.notEqual(query, active);
            assert.ok(live.delete(query), 'double delete');
        },
        isContextLost() { return this.lost; },
        getParameter(key) {
            assert.equal(key, ext.GPU_DISJOINT_EXT);
            return this.disjoint;
        }
    };
    const output = {};
    const meter = createProfiler(gl, 'Test', 'review', 1, output);
    const game = meter.instrument(Object.freeze({
        Seek(tick) { return tick; },
        Draw(lit, hud, fail, effects) {
            meter.beginSubmission();
            meter.recordFrame({
                targetCount: (lit ? 1 : 0) + (effects ? 2 : 0), atlasBytes: 4, geometryBytes: 0, uploadedBytes: 0
            }, new Float32Array(16), 0, 320, 180, lit && { size: 1024 }, effects && { samples: 1 });
            if (lit) {
                meter.beginPass('shadow', 1024);
                meter.endPass();
            }
            meter.beginPass('color');
            if (fail) throw Error('draw failed');
            meter.draw(6);
            meter.draw(12);
            meter.endPass();
            if (effects) {
                meter.beginPass('transparent');
                meter.endPass();
                meter.beginPass('postProcess');
                meter.draw(1);
                meter.endPass();
            }
            if (hud) {
                meter.beginPass('overlay');
                meter.endPass();
            }
        }
    }));
    return { game, live, gl, output, meter };
}

{
    const { game, output } = fixture(false);
    game.Seek(42);
    game.Draw(false, false);
    const p = output.mantisProfile;
    assert.equal(p.tick, 42);
    assert.equal(p.gpuStatus, 'unavailable');
    assert.deepEqual(p.quality, { preset: 'review', shadowSize: 0, samples: 1 });
    assert.deepEqual(p.stages, ['opaque']);
    assert.equal(p.targetCount, 0);
    assert.equal(p.passes.color.gpuMs, null);
    assert.equal(p.passes.shadow, null);
    assert.equal(p.passes.transparent, null);
    assert.equal(p.passes.postProcess, null);
    assert.equal(p.passes.overlay, null);
    for (const n of [p.simulationMs, p.sceneMs, p.submissionMs, p.passes.color.cpuMs])
        assert.ok(Number.isFinite(n) && n >= 0);
    assert.equal(scheduled, null);
}

{
    const { game, live, output, gl } = fixture();
    game.Seek(12);
    game.Draw(true, true, false, true);
    const first = output.mantisProfile;
    assert.deepEqual(first.stages, ['shadow', 'opaque', 'transparent', 'postProcess', 'hud']);
    assert.equal(first.targetCount, 3);
    const [shadow, color, transparent, post, overlay] = live;
    shadow.ready = color.ready = transparent.ready = overlay.ready = true;
    poll();
    assert.equal(first.gpuStatus, 'pending');
    assert.equal(first.passes.shadow.gpuMs, null, 'no partial publication');
    post.ready = true;
    post.value = 35000;
    transparent.value = 65000;
    overlay.value = 4000;
    poll();
    assert.equal(first.gpuStatus, 'ready');
    assert.equal(first.drawCalls, 3);
    assert.equal(first.triangles, 19);
    assert.equal(first.passes.color.drawCalls, 2);
    assert.equal(first.passes.color.triangles, 18);
    assert.equal(first.passes.shadow.drawCalls, 0);
    assert.equal(first.passes.shadow.triangles, 0);
    assert.equal(first.quality.shadowSize, 1024);
    assert.equal(first.passes.shadow.gpuMs, 1.25);
    assert.equal(first.passes.transparent.gpuMs, .065);
    assert.equal(first.passes.postProcess.gpuMs, .035);
    assert.equal(first.passes.overlay.gpuMs, .004);
    assert.equal(live.size, 0);
    assert.equal(scheduled, null);

    // Redraw the same tick, then seek backwards. Complete the newer query first.
    game.Draw();
    assert.equal(output.mantisProfile.simulationMs, 0);
    game.Seek(3);
    game.Draw();
    const [late, recent] = live;
    recent.ready = true;
    poll();
    assert.equal(output.mantisGpuProfile.tick, 3);
    late.ready = true;
    poll();
    assert.equal(output.mantisGpuProfile.frame, 3);
    assert.equal(output.mantisProfile.frame, 3);

    game.Draw();
    game.Draw();
    gl.disjoint = true;
    for (const query of live) query.ready = true;
    poll();
    assert.equal(output.mantisProfile.gpuStatus, 'disjoint');
    assert.equal(output.mantisProfile.passes.color.gpuMs, null);
    assert.equal(output.mantisGpuProfile, null);
    assert.equal(live.size, 0);
    assert.equal(scheduled, null);
}

{
    const { game, gl, output, live, meter } = fixture();
    for (let i = 0; i < 50; i++) game.Draw(true, true, false, true);
    assert.equal(live.size, 40);
    for (let i = 0; i < 180; i++) poll();
    assert.equal(live.size, 0);
    assert.equal(output.mantisProfile.gpuStatus, 'timeout');
    assert.equal(scheduled, null);

    game.Draw();
    const [broken] = live;
    broken.value = null;
    broken.ready = true;
    poll();
    assert.equal(output.mantisProfile.gpuStatus, 'invalid');
    assert.equal(output.mantisProfile.passes.color.gpuMs, null);
    assert.equal(live.size, 0);

    gl.failAllocation = true;
    game.Draw(true, true);
    assert.equal(output.mantisProfile.gpuStatus, 'invalid');
    assert.equal(scheduled, null);
    gl.failAllocation = false;
    assert.throws(() => game.Draw(true, false, true), /draw failed/);
    assert.equal(live.size, 0);
    game.Draw();
    meter.discard('page-hidden');
    assert.equal(live.size, 0);
    assert.equal(scheduled, null);
    game.Draw();
    gl.lost = true;
    poll();
    assert.equal(output.mantisProfile.gpuStatus, 'context-lost');
    assert.equal(live.size, 0);
    assert.equal(scheduled, null);
}

// Run the shipped submit path even if the test host lacks WebGL or MSAA.
// Observe allocation/deletion rather than trusting the renderer's counters.
function checkRenderer(colorExtension) {
    globalThis.window = { addEventListener() {} };
    const images = new Set(), buffers = new Set(), enabled = new Set(), calls = [];
    const pbr = [], locals = [];
    const textures = [], filters = [], samplers = new Set(), vaos = new Set();
    let vao;
    let viewport, lightMatrix, unit, localUnit, localCount;
    let environmentUnit, header, environment, uploadError = 0;
    let halves = new Uint16Array(1024);
    let hooks, bound, program, surface, write = true, rejectMultisample = false;
    let linear, postTint, read, rejectFloat = false, floatSamples = [2];
    function allocate(set) {
        const item = {};
        set.add(item);
        return item;
    }
    const gl = new Proxy({
        drawingBufferWidth: 640, drawingBufferHeight: 360,
        getExtension: key => key === colorExtension ? {} : null, isContextLost: () => false,
        NO_ERROR: 0, getError() { const code = uploadError; uploadError = 0; return code; },
        getParameter: key => key === 'SAMPLES' ? 4 : 'Mock',
        getInternalformatParameter: (_, format) => format === 'RGBA16F' ? floatSamples : format === 'RGBA8' ? [4, 2] : [2],
        getShaderParameter: () => true, getProgramParameter: () => true,
        createProgram: () => ({}), useProgram: value => program = value,
        getUniformLocation: (_, name) => name,
        uniform1i(name, value) {
            program[name] = value;
            if (name === 'localShadowMap') localUnit = value;
            if (name === 'environmentMap') environmentUnit = value;
        },
        uniform4f(name, x, y, z, w) {
            if (name === 'material') { surface = x; linear = y; }
            if (name === 'postTint') postTint = [x, y, z, w];
            if (name === 'localLights[0]') { localCount = x; header = [x, y, z, w]; }
        },
        uniform4fv(name, data, start, count) {
            if (name.startsWith('pbr')) pbr.push([name, ...data.subarray(start, start + count)]);
            if (name === 'localLights[0]') {
                localCount = data[start];
                header = [...data.subarray(start, start + 4)];
                locals.push([name, start, count]);
            }
        },
        uniformMatrix4fv(name, transpose, data, start, count) {
            assert.equal(transpose, false);
            if (name === 'lightViewProjection') lightMatrix = start;
            if (name === 'localMatrices[0]') locals.push([name, start, count]);
        },
        createTexture: () => allocate(images), deleteTexture: value => assert.ok(images.delete(value)),
        createSampler: () => allocate(samplers), deleteSampler: value => assert.ok(samplers.delete(value)),
        samplerParameteri(sampler, key, value) { sampler[key] = value; },
        bindSampler(index, sampler) { filters[index] = sampler; },
        generateMipmap() { textures[unit].mips = true; },
        createVertexArray: () => allocate(vaos), deleteVertexArray: value => assert.ok(vaos.delete(value)),
        bindVertexArray(value) { vao = value; },
        vertexAttribPointer(index, ...args) { if (index === 9) vao.uv1 = args; },
        createRenderbuffer: () => allocate(images), deleteRenderbuffer: value => assert.ok(images.delete(value)),
        createFramebuffer: () => allocate(buffers), deleteFramebuffer: value => assert.ok(buffers.delete(value)),
        bindFramebuffer(target, value) {
            if (target === 'READ_FRAMEBUFFER') read = value;
            else bound = value;
        },
        activeTexture(value) { unit = value; },
        bindTexture(_, handle) {
            textures[unit] = handle;
            if (unit === 'TEXTURE4') environment = handle;
        },
        texParameteri(_, name, value) {
            if (unit === 'TEXTURE4') environment[name] = value;
        },
        texImage2D(_, level, format, w, h, border, channels, type, data, offset) {
            if (format === 'SRGB8_ALPHA8' || format === 'RGBA8') {
                assert.equal(type, 'UNSIGNED_BYTE');
                textures[unit].upload = [format, w, h, offset];
            }
            if (format !== 'RGBA16F') return;
            assert.deepEqual([unit, level, border, channels, type], ['TEXTURE4', 0, 0, 'RGBA', 'HALF_FLOAT']);
            assert.equal(data, halves, 'use the current heap view after memory growth');
            environment.upload = [w, h, offset, data[offset]];
        },
        texStorage2D(_, levels, format, width, height) {
            bound.format = format;
            bound.storage = [unit, width, height];
        },
        renderbufferStorageMultisample(_, samples, format) {
            assert.equal(samples, 2, 'expected common color and depth sample count');
            bound.multisample = true;
            if (format !== 'DEPTH_COMPONENT24') bound.format = format;
        },
        checkFramebufferStatus() {
            if ((bound.multisample && rejectMultisample) || (bound.format === 'RGBA16F' && rejectFloat))
                return 'INCOMPLETE';
            return 'FRAMEBUFFER_COMPLETE';
        },
        depthMask: value => write = value,
        enable: key => enabled.add(key), disable: key => enabled.delete(key),
        viewport(...box) { viewport = box; },
        clear() { if (bound) bound.clears = (bound.clears ?? 0) + 1; },
        drawElementsInstanced() {
            assert.ok(enabled.has('DEPTH_TEST') && enabled.has('BLEND'));
            calls.push({ bound, write, program, surface, linear, viewport, lightMatrix, localUnit, localCount,
                environmentUnit, header, maps: { ...textures }, filters: filters.slice(), uv1: vao.uv1 });
        },
        blitFramebuffer() {
            assert.equal(read.format, bound.format, 'resolve texture and multisample color should match');
            calls.push('resolve');
        },
        drawArrays(mode, start, count) {
            assert.equal(bound, null);
            assert.deepEqual([mode, start, count], ['TRIANGLES', 0, 3]);
            assert.ok(!enabled.has('DEPTH_TEST') && !enabled.has('BLEND'));
            calls.push('post');
        }
    }, { get: (target, key) => target[key] ?? (/^[A-Z]/.test(key) ? key : () => {}) });
    // Water requests both transparent and shadow but is skipped by the shadow shader.
    let draws = new Int32Array([0, 0, 0, 0, 3, 0, 0, 0, 2, 10, 0, 0, 0, 0, 4]);
    const floats = Float32Array.from({ length: 128 + 452 }, (_, i) => i / 8);
    const runtime = {
        localHeapViewI32: () => draws, localHeapViewF32: () => floats,
        localHeapViewU8: () => new Uint8Array(256), localHeapViewU16: () => halves,
        setModuleImports: (_, imports) => hooks = imports
    };
    const canvas = { getContext: () => gl, addEventListener() {} };
    const stats = createRenderer(canvas, runtime, { quality: 'cinematic', profile: true });
    const game = stats.instrument({
        Draw(plan, light, tint, upload) {
            calls.length = 0;
            hooks.beginSubmission();
            upload?.();
            hooks.submit(128, 0, 0, draws.length, light, plan, tint, 0);
        }
    });
    function check(targetCount, framebuffers, samples, targetBytes, environmentBytes = 0) {
        const profile = window.mantisProfile;
        assert.equal(stats.targetCount, targetCount);
        assert.equal(profile.targetCount, targetCount);
        assert.equal(profile.quality.samples, samples);
        assert.equal(profile.width, gl.drawingBufferWidth);
        assert.equal(profile.height, gl.drawingBufferHeight);
        assert.equal(profile.drawCalls, calls.filter(call => call !== 'resolve').length);
        assert.equal(profile.geometryBytes, 192 + 24 + 240);
        assert.equal(profile.textures.targetCount, targetCount);
        assert.equal(profile.textures.targetBytes, targetBytes);
        assert.equal(stats.environmentBytes, environmentBytes);
        assert.equal(profile.textures.environmentBytes, environmentBytes);
        assert.equal(profile.textures.materialBytes, 0);
        assert.equal(images.size, targetCount + (environmentBytes ? 2 : 1), 'atlas, optional environment and targets');
        assert.equal(buffers.size, framebuffers);
    }
    game.Draw(0x54321, 4, 8, () => {
        hooks.setTexture(0, 4, 3);
        hooks.setVertices(0, 0, 192, false);
        hooks.setIndices(0, 0, 6);
        hooks.setInstances(0, 0, 3);
    });
    const shadowBytes = 2048 * 2048 * 4;
    check(4, 3, 2, shadowBytes + 640 * 360 * 20);
    const full = window.mantisProfile;
    assert.deepEqual(calls[1].header, [0, -1, 0, 0], 'legacy lighting must start with no environment');
    assert.equal(calls[1].environmentUnit, 0);
    assert.equal(full.textures.atlasBytes, 48);
    assert.equal(full.uploadedBytes, 48 + full.geometryBytes);
    assert.equal(full.triangles, 25, '4 passes × 2 triangles × 3 instances plus 1 fullscreen triangle');
    assert.equal(full.passes.views, null, 'no camera views in this frame');
    for (const [name, pass] of Object.entries(full.passes)) {
        if (name === 'views') continue;
        assert.equal(pass.drawCalls, 1);
        assert.equal(pass.triangles, name === 'postProcess' ? 1 : 6);
    }
    const matrix = Array.from(floats.slice(32, 48));
    floats.fill(0);
    assert.deepEqual(full.viewProjection, matrix, 'matrix must not alias the WASM heap');
    const [shadow, opaque, alpha, resolve, post, hud] = calls;
    assert.deepEqual(window.mantisProfile.stages, ['shadow', 'opaque', 'transparent', 'postProcess', 'hud']);
    assert.notEqual(shadow.bound, opaque.bound);
    assert.ok(opaque.bound.multisample);
    assert.equal(alpha.bound, opaque.bound);
    assert.equal(alpha.program, opaque.program);
    assert.ok(opaque.write && !alpha.write && hud.write);
    assert.deepEqual([resolve, post, hud.bound], ['resolve', 'post', null]);
    game.Draw(0x54321, 4, 8);
    assert.equal(window.mantisProfile.uploadedBytes, 0);
    assert.equal(window.mantisProfile.textures.atlasBytes, 48, 'atlas remains resident');
    assert.equal(calls[1].bound, opaque.bound, 'reuse same-sized targets');
    gl.drawingBufferWidth++;
    rejectMultisample = true;
    game.Draw(0x54321, 4, 8);
    check(3, 2, 1, shadowBytes + 641 * 360 * 8);
    assert.ok(!buffers.has(opaque.bound) && buffers.has(shadow.bound));
    assert.ok(!calls.includes('resolve'));
    game.Draw(0x5321, 4, 0);
    check(1, 1, 4, shadowBytes);
    assert.equal(calls[1].bound, null, 'draw directly when post is off');
    game.Draw(0x2, 0, 0, () => {
        hooks.setTexture(0, 2, 2);
        hooks.setInstances(0, 0, 2); // Reuse capacity but upload only two instances.
    });
    check(0, 0, 4, 0);
    assert.equal(window.mantisProfile.uploadedBytes, 16 + 160);
    assert.equal(window.mantisProfile.textures.atlasBytes, 16);
    assert.equal(window.mantisProfile.triangles, 4);
    assert.equal(calls.length, 1, 'dispatch only the scheduled stages');
    assert.deepEqual(window.mantisProfile.stages, ['opaque']);
    assert.deepEqual(pbr, [], 'legacy frames never read material uniforms');

    // Nonzero header and material pointers. Slot 0 is a conventional surface,
    // slots 1 and 2 have different PBR values and slot 3 is transparent only.
    draws = new Int32Array([99, 0, 0, 0, 1, 3, 0, 0, 0, 8, 3, 0, 0, 0, 8, 3, 0, 0, 0, 8, 8]);
    for (let i = 64; i < floats.length; i++) floats[i] = i;
    calls.length = 0;
    stats.instrument({ Draw() {
        hooks.beginSubmission();
        hooks.submit(128, 0, 4, 20, 4, 0x321, 0, 256);
    } }).Draw();
    assert.deepEqual(calls.map(call => call.surface), [1, 8, 8, 1, 8, 8, 8]);
    const expected = [];
    for (let offset of [84, 104, 84, 104, 124]) {
        for (const name of ['pbrBase', 'pbrEmissionNormal', 'pbrFactors', 'pbrRegion', 'pbrTransmission']) {
            expected.push([name, offset, offset + 1, offset + 2, offset + 3]);
            offset += 4;
        }
    }
    assert.deepEqual(pbr, expected, 'rebind each material in shadow, opaque and transparent passes');
    assert.equal(window.mantisProfile.uploadedBytes, 0, 'uniforms are not geometry or atlas uploads');

    // Two PBR batches, followed by a sparse face list in the same mock heap.
    // Point in slot 1, spot in slot 3. Matrix offsets must use tile IDs, not loop indices.
    assert.equal(window.mantisProfile.localShadowFaces, 0);
    assert.deepEqual(locals, []);
    const tiles = [6, 7, 8, 9, 10, 11, 18];
    draws = new Int32Array([0, 0, 0, 8, 3, 0, 0, 0, 8, 8, ...tiles]);
    const lights = stats.instrument({ Draw(count, faces) {
        calls.length = locals.length = 0;
        floats.set([count, -1, 0, 0], 128);
        hooks.beginSubmission();
        hooks.submit(128, 0, 0, 10, 4, 0x321, 0, 256, 0, count ? 128 * 4 : 0, 10 * 4, faces);
    } });
    lights.Draw(4, tiles.length);
    const tileSize = 2048 / 8;
    check(2, 2, 4, shadowBytes + 24 * tileSize ** 2 * 4);
    const atlas = calls[1].bound;
    assert.deepEqual(atlas.storage, ['TEXTURE3', 6 * tileSize, 4 * tileSize]);
    assert.equal(atlas.format, 'DEPTH_COMPONENT24');
    assert.equal(atlas.clears, 1);
    const lit = window.mantisProfile;
    assert.equal(lit.localShadowFaces, 7);
    assert.equal(stats.localShadowFaces, 7);
    assert.deepEqual(lit.stages, ['shadow', 'opaque', 'transparent']);
    assert.equal(lit.passes.shadow.drawCalls, 8);
    assert.equal(lit.passes.shadow.triangles, 32);
    assert.equal(lit.triangles, 40);
    assert.equal(lit.uploadedBytes, 0);
    assert.deepEqual(locals, [['localLights[0]', 128, 12], ['localMatrices[0]', 140, 384]]);
    for (const [i, tile] of tiles.entries()) {
        const face = calls[1 + i];
        assert.equal(face.bound, atlas);
        assert.equal(face.program, calls[0].program);
        assert.equal(face.lightMatrix, 140 + tile * 16);
        assert.deepEqual(face.viewport, [tile % 6 * tileSize, Math.floor(tile / 6) * tileSize, tileSize, tileSize]);
    }
    for (const world of calls.slice(8)) {
        assert.equal(world.lightMatrix, 1, 'restore sun matrix for receiving geometry');
        assert.equal(world.localUnit, 3);
        assert.equal(world.localCount, 4);
        assert.deepEqual(world.viewport, [0, 0, gl.drawingBufferWidth, gl.drawingBufferHeight]);
    }
    draws[10] = 0;
    lights.Draw(1, 1);
    assert.equal(calls[1].bound, atlas, 'reuse atlas for a single spotlight');
    assert.equal(atlas.clears, 2);
    assert.equal(window.mantisProfile.passes.shadow.drawCalls, 2);
    lights.Draw(1, 0);
    check(1, 1, 4, shadowBytes);
    assert.ok(!buffers.has(atlas));
    assert.equal(window.mantisProfile.localShadowFaces, 0);
    assert.equal(window.mantisProfile.passes.shadow.drawCalls, 1);
    assert.deepEqual(locals, [['localLights[0]', 128, 12]]);
    assert.equal(calls[1].localUnit, 1, 'sample valid depth after atlas release');
    assert.equal(calls[1].localCount, 1);
    lights.Draw(0, 0);
    assert.equal(calls[1].localCount, 0, 'clear stale uniforms when all local lights are removed');

    // An environment needs the lighting header even without any local lights.
    // Rotate and dim the same map, replace it, then disable it while keeping the sun.
    const sky = stats.instrument({ Draw(values, upload) {
        calls.length = 0;
        hooks.beginSubmission();
        upload?.();
        if (values) floats.set(values, 128);
        hooks.submit(128, 0, 0, 10, 4, 0x321, 0, 256, 0, values ? 128 * 4 : 0);
    } });
    halves[14] = 0x3c00;
    sky.Draw([0, 2, 1, 0], () => hooks.setEnvironment(28, 12, 16));
    check(1, 1, 4, shadowBytes, 12 * 16 * 8);
    assert.equal(window.mantisProfile.uploadedBytes, 12 * 16 * 8);
    assert.equal(unit, 'TEXTURE0');
    const first = environment;
    assert.deepEqual(first.upload, [12, 16, 14, 0x3c00]);
    assert.deepEqual([first.TEXTURE_MIN_FILTER, first.TEXTURE_MAG_FILTER], ['LINEAR', 'LINEAR']);
    assert.deepEqual([first.TEXTURE_WRAP_S, first.TEXTURE_WRAP_T], ['CLAMP_TO_EDGE', 'CLAMP_TO_EDGE']);
    for (const world of calls.slice(1)) {
        assert.equal(world.environmentUnit, 4);
        assert.deepEqual(world.header, [0, 2, 1, 0]);
    }
    sky.Draw([0, 0, 0, 1]);
    assert.deepEqual(calls[1].header, [0, 0, 0, 1], 'zero intensity does not disable the environment');
    assert.equal(environment, first);
    assert.equal(window.mantisProfile.uploadedBytes, 0);
    halves = new Uint16Array(4096);
    halves[29] = 0x4000;
    uploadError = 0x0505;
    assert.throws(() => hooks.setEnvironment(58, 18, 24), /Environment upload failed/);
    assert.equal(environment, first, 'failed swap must leave the previous texture bound');
    assert.equal(unit, 'TEXTURE0');
    check(1, 1, 4, shadowBytes, 12 * 16 * 8);
    sky.Draw([1, .5, -1, 0], () => hooks.setEnvironment(58, 18, 24));
    check(1, 1, 4, shadowBytes, 18 * 24 * 8);
    assert.equal(window.mantisProfile.uploadedBytes, 18 * 24 * 8);
    assert.ok(!images.has(first));
    assert.deepEqual(environment.upload, [18, 24, 29, 0x4000]);
    assert.deepEqual(calls[1].header, [1, .5, -1, 0]);

    // Interleave legacy and mapped draws, including a cutout caster in the
    // sun and local shadow passes and a second mapped primitive in alpha.
    draws = new Int32Array(128);
    draws.set([0, 0, 0, 8, 3, 0, 0, 0, 9, 3, 0, 0, 0, 8, 8, 0, 0, 0, 9, 8]);
    draws.set([0, 0, 0, 1, 1, 1, 1, 1, 1, 0, 1], 32 + 11);
    draws.set([0, 0, 1, -1, 0, -1, 0, -1, 0, -1, 0], 32 + 33);
    const mappedGame = stats.instrument({ Draw(upload) {
        calls.length = 0;
        hooks.beginSubmission();
        upload?.();
        hooks.submit(128, 0, 0, 20, 4, 0x321, 0, 256, 0, 512, 400, 1, 128);
    } });
    mappedGame.Draw(() => {
        hooks.setUv1(0, 96, 32);
        hooks.setMaterialTexture(0, 12, 5, 3, true, true);
        hooks.setMaterialTexture(1, 12, 5, 3, false, false);
        hooks.setMaterialSampler(0, 10497, 33648, 9987, 9729);
        hooks.setMaterialSampler(1, 33071, 10497, 9728, 9728);
    });
    const profile = window.mantisProfile;
    assert.equal(profile.geometryBytes, 192 + 24 + 240 + 32);
    assert.equal(profile.uploadedBytes, 32 + 2 * 60);
    assert.equal(profile.textures.materialBytes, 60 + 8 + 4 + 60, 'NPOT mip chain 5x3, 2x1, 1x1');
    assert.equal(profile.textures.targetBytes, shadowBytes + 24 * tileSize ** 2 * 4);
    assert.equal(profile.triangles, 32);
    assert.deepEqual(calls.map(c => c.surface), [8, 9, 8, 9, 8, 9, 8, 9]);
    const depth = calls[1], color = calls[5], blend = calls[7];
    assert.equal(depth.program, calls[3].program);
    assert.notEqual(depth.program, color.program);
    assert.notEqual(color.program, calls[4].program);
    assert.equal(color.program, blend.program);
    assert.equal(depth.program.baseMap, 5);
    assert.equal(depth.program.normalMap, undefined);
    assert.deepEqual(['baseMap', 'normalMap', 'metalRoughMap', 'occlusionMap', 'emissiveMap'].map(k => color.program[k]),
        [5, 6, 7, 8, 9]);
    assert.equal(color.program.environmentMap, 4);
    assert.equal(color.program.localShadowMap, 3);
    assert.ok(color.write && !blend.write);
    assert.deepEqual(depth.uv1, [2, 'FLOAT', false, 8, 0]);
    assert.deepEqual(color.uv1, depth.uv1);
    assert.equal(calls[4].uv1, undefined);
    assert.equal(depth.maps.TEXTURE5, color.maps.TEXTURE5);
    assert.equal(color.maps.TEXTURE9, color.maps.TEXTURE5);
    assert.deepEqual(color.maps.TEXTURE5.upload, ['SRGB8_ALPHA8', 5, 3, 12]);
    assert.deepEqual(color.maps.TEXTURE6.upload, ['RGBA8', 5, 3, 12]);
    assert.ok(color.maps.TEXTURE5.mips && !color.maps.TEXTURE6.mips);
    assert.equal(color.filters[9], blend.filters[5]);
    assert.equal(blend.filters[9], null, 'clear stale sampler on an absent map');
    assert.deepEqual(color.filters[5], { TEXTURE_WRAP_S: 10497, TEXTURE_WRAP_T: 33648,
        TEXTURE_MIN_FILTER: 9987, TEXTURE_MAG_FILTER: 9729 });
    mappedGame.Draw(() => hooks.addMips(1));
    assert.equal(window.mantisProfile.uploadedBytes, 0);
    assert.equal(window.mantisProfile.textures.materialBytes, 144);
    mappedGame.Draw(() => {
        hooks.setMaterialTexture(0, 44, 2, 2, true, true);
        hooks.setMaterialSampler(0, 10497, 33071, 9985, 9728);
    });
    assert.ok(!images.has(color.maps.TEXTURE5) && !samplers.has(color.filters[5]));
    assert.equal(window.mantisProfile.uploadedBytes, 16);
    assert.equal(window.mantisProfile.textures.materialBytes, 72 + 16 + 4);
    draws.set([0, 1], 120);
    hooks.retireMaps(480, 1, 480, 2, 480, 2);
    assert.equal(vaos.size, 0, 'retire any VAO still referencing UV1');
    assert.equal(samplers.size, 0);
    draws = new Int32Array([0, 0, 0, 8, 3, 0, 0, 0, 8, 8]);
    sky.Draw(null, () => hooks.setEnvironment(0, 0, 0));
    check(1, 1, 4, shadowBytes);
    assert.ok(!images.has(environment));
    assert.equal(window.mantisProfile.uploadedBytes, 0);
    assert.equal(calls[1].environmentUnit, 0);
    assert.deepEqual(calls[1].header, [0, -1, 0, 0]);

    draws = new Int32Array([0, 0, 0, 8, 3]);
    floats.set([.25, .5, 1], 2);
    rejectMultisample = false;
    const hdr = stats.instrument({ Draw(exposure) {
        calls.length = 0;
        hooks.beginSubmission();
        hooks.submit(128, 0, 0, 5, 4, 0x421, 8, 256, exposure);
    } });
    function render(exposure, expectedStatus, samples, bytesPerPixel) {
        hdr.Draw(exposure);
        const active = expectedStatus === 'active';
        const format = active ? 'rgba16f' : 'rgba8';
        check(samples > 1 ? 4 : 3, samples > 1 ? 3 : 2, samples,
            shadowBytes + gl.drawingBufferWidth * gl.drawingBufferHeight * bytesPerPixel);
        for (const data of [stats, window.mantisProfile]) {
            assert.equal(data.hdrStatus, expectedStatus);
            assert.equal(data.worldFormat, format);
            if (expectedStatus === 'fallback') assert.ok(data.hdrReason);
            else assert.equal(data.hdrReason, null);
        }
        assert.equal(calls[1].bound.format, format.toUpperCase());
        assert.equal(calls[1].linear, active ? 1 : 0);
        assert.deepEqual(postTint, [.25, .5, 1, active ? exposure : 0]);
        return calls[1].bound;
    }
    if (!colorExtension) {
        const fallback = render(1, 'fallback', 2, 20);
        assert.match(stats.hdrReason, /extension/);
        assert.equal(render(4, 'fallback', 2, 20), fallback);
        return;
    }
    const half = render(1, 'active', 2, 32); // Zero exposure stops gives a multiplier of one.
    assert.equal(render(4, 'active', 2, 32), half, 'changing exposure must reuse targets');
    const ldr = render(0, 'off', 2, 20);
    assert.ok(!buffers.has(half));
    floatSamples = []; // Depth and RGBA8 still support 2x, but RGBA16F does not.
    render(.5, 'active', 1, 12);
    assert.ok(!buffers.has(ldr));
    rejectFloat = true;
    gl.drawingBufferHeight++;
    const fallback = render(2, 'fallback', 2, 20);
    assert.match(stats.hdrReason, /RGBA16F/);
    assert.equal(render(1, 'fallback', 2, 20), fallback);
    rejectFloat = false;
    gl.drawingBufferHeight++;
    render(1, 'active', 1, 12);
    assert.ok(!buffers.has(fallback));
}

checkRenderer('EXT_color_buffer_float');
checkRenderer('EXT_color_buffer_half_float');
checkRenderer(null);
console.log('Passed WebGL graph dispatch, mapped PBR, local shadows, environment maps, HDR fallback, target lifecycle, pass timing, invalidation and bounded backlog.');
