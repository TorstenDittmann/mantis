import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;

    // Check actual GPU copies alongside profiling. No instance may be sent a second
    // time for a different material slot, or for the second lighting pass.
    const geometry = GPUBufferUsage.VERTEX | GPUBufferUsage.INDEX;
    const writes = new Map(), ids = new Map();
    const identify = buffer => ids.get(buffer) ?? (ids.set(buffer, ids.size), ids.size - 1);
    const copy = GPUCommandEncoder.prototype.copyBufferToBuffer;
    GPUCommandEncoder.prototype.copyBufferToBuffer = function (source, sourceOffset, destination, destinationOffset, size) {
        if (destination.usage & geometry) {
            // Small buffers are parts of a larger one, so the place counts too.
            const key = `${identify(destination)}:${destinationOffset}`;
            if (writes.has(key)) throw Error('Buffer uploaded twice in one frame');
            writes.set(key, size);
        }
        return copy.call(this, source, sourceOffset, destination, destinationOffset, size);
    };

    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    return renderer.each(frames, async mode => {
        writes.clear();
        game.Draw(mode);
        const p = window.mantisProfile;
        const png = await renderer.png();
        // Live vertex and index buffers: the host's geometry buffers, independently of its counters.
        // The parts of a shared buffer count one by one.
        const buffers = renderer.live().buffers.filter(b => b.usage & geometry).length - p.sharedChunks + p.sharedBuffers;
        return { buffers, bytes: p.geometryBytes, upload: p.uploadedBytes,
            draws: p.drawCalls, triangles: p.triangles, png, writes: [...writes.values()] };
    });
}
