// Exercise asynchronous EXT_disjoint_timer_query_webgl2 without a GPU.
// Node 22+ loads the same ES modules shipped in the browser export.
import assert from 'node:assert/strict';
import { createProfiler } from '../src/Mantis.Web/wwwroot/webgl.js';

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
        Draw(lit, hud, fail) {
            meter.beginSubmission();
            if (lit) {
                meter.beginPass('shadow', 1024);
                meter.endPass();
            }
            meter.beginPass('color');
            if (fail) throw Error('draw failed');
            meter.endPass();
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
    assert.equal(p.passes.color.gpuMs, null);
    assert.equal(p.passes.shadow, null);
    assert.equal(p.passes.overlay, null);
    for (const n of [p.simulationMs, p.sceneMs, p.submissionMs, p.passes.color.cpuMs])
        assert.ok(Number.isFinite(n) && n >= 0);
    assert.equal(scheduled, null);
}

{
    const { game, live, output, gl } = fixture();
    game.Seek(12);
    game.Draw(true, true);
    const first = output.mantisProfile;
    const [shadow, color, overlay] = live;
    shadow.ready = color.ready = true;
    poll();
    assert.equal(first.gpuStatus, 'pending');
    assert.equal(first.passes.shadow.gpuMs, null, 'no partial publication');
    overlay.ready = true;
    overlay.value = 4000;
    poll();
    assert.equal(first.gpuStatus, 'ready');
    assert.equal(first.quality.shadowSize, 1024);
    assert.equal(first.passes.shadow.gpuMs, 1.25);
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
    for (let i = 0; i < 50; i++) game.Draw(true, true);
    assert.equal(live.size, 24);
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

console.log('Passed WebGL pass timing, delayed results, invalidation, bounded backlog and cleanup.');
