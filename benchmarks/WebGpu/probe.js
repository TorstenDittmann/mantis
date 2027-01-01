// Served with gpu.js only on a separate diagnostic page. Count actual imports separately
// from operations executed inside replay. Leave both the profiler and the queue policy alone.
const calls = {}, operations = {};
let commands;
let bytes = 0, replaying = false;
for (const [name, fn] of Object.entries(imports)) {
    imports[name] = (...args) => {
        if (!replaying) calls[name] = (calls[name] ?? 0) + 1;
        if (name !== 'renderBatch') {
            operations[name] = (operations[name] ?? 0) + 1;
            if (commands && name.startsWith("renderPassEncoder")) {
                const values = args.slice();
                if (name === "renderPassEncoderSetBindGroup")
                    values[4] = Array.from(new Uint32Array(runtime.localHeapViewU8().buffer, args[4], args[3]));
                commands.push([name, ...values]);
            }
            return fn(...args);
        }
        if (args[2] <= 0 || args[2] > 1024) throw Error('Invalid batch length');
        bytes += args[2] * 4;
        replaying = true;
        try { return fn(...args); }
        finally { replaying = false; }
    };
}

// Request optional timestamps on this page only. Resolve after the last pass in the
// original command buffer, read after the sample window. No extra queue submissions.
const request = GPUAdapter.prototype.requestDevice;
GPUAdapter.prototype.requestDevice = function(options) {
    if (this.features.has('timestamp-query')) options.requiredFeatures.push('timestamp-query');
    return request.call(this, options);
};
let sample;
const encoder = GPUCommandEncoder.prototype;
for (const name of ['beginRenderPass', 'beginComputePass']) {
    const begin = encoder[name];
    encoder[name] = function(descriptor) {
        if (sample) {
            const timestampWrites = { querySet: sample.queries,
                beginningOfPassWriteIndex: sample.next++, endOfPassWriteIndex: sample.next++ };
            descriptor = { ...descriptor, timestampWrites };
        }
        return begin.call(this, descriptor);
    };
}
const finish = encoder.finish;
encoder.finish = function(...args) {
    if (sample && sample.next) {
        const { queries, next, resolve, result } = sample;
        this.resolveQuerySet(queries, 0, next, resolve, 0);
        this.copyBufferToBuffer(resolve, 0, result, 0, next * 8);
    }
    return finish.apply(this, args);
};

const samples = [];
window.startProbe = () => {
    for (const counts of [calls, operations]) for (const key in counts) delete counts[key];
    bytes = 0;
    commands = [];
    if (!device.features.has('timestamp-query')) return;
    sample = {
        queries: device.createQuerySet({ type: 'timestamp', count: 128 }), next: 0,
        resolve: device.createBuffer({ size: 1024, usage: GPUBufferUsage.QUERY_RESOLVE | GPUBufferUsage.COPY_SRC }),
        result: device.createBuffer({ size: 1024, usage: GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ }),
    };
    samples.push(sample);
};
window.endProbe = () => {
    window.lastCommands = commands;
    commands = null;
    sample = null;
    if (calls.queueSubmit !== 1 || calls.commandEncoderFinish !== 1) throw Error('Expected one frame encoder');
    return JSON.stringify({ calls, operations, bytes });
};
window.timestamps = async () => {
    const elapsed = [];
    for (const { result, queries, resolve, next } of samples) {
        await result.mapAsync(GPUMapMode.READ);
        const t = new BigUint64Array(result.getMappedRange());
        if (next && t[next - 1] > t[0]) elapsed.push(Number(t[next - 1] - t[0]) / 1e6);
        result.unmap();
        for (const item of [queries, resolve, result]) item.destroy();
    }
    return elapsed;
};
