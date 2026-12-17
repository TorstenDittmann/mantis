import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });

    // Check actual writes alongside profiling. No instance may be sent a second
    // time for a different material slot, or for the second lighting pass.
    const writes = new Map(), live = new Set();
    for (const method of ['bufferData', 'bufferSubData']) {
        const send = gl[method].bind(gl);
        gl[method] = (...args) => {
            const buffer = gl.getParameter(args[0] === gl.ARRAY_BUFFER
                ? gl.ARRAY_BUFFER_BINDING : gl.ELEMENT_ARRAY_BUFFER_BINDING);
            if (writes.has(buffer)) throw Error('Buffer uploaded twice in one frame');
            writes.set(buffer, args[4]); // byte count in the Uint8Array overload
            live.add(buffer);
            send(...args);
        };
    }
    const remove = gl.deleteBuffer.bind(gl);
    gl.deleteBuffer = buffer => {
        remove(buffer);
        if (!live.delete(buffer) || gl.isBuffer(buffer)) throw Error('Unexpected buffer retirement');
    };

    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    return frames.map(mode => {
        writes.clear();
        game.Draw(mode);
        const p = window.mantisProfile;
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('Pose draw failed');
        return { buffers: renderer.geometryBuffers, bytes: p.geometryBytes, upload: p.uploadedBytes,
            draws: p.drawCalls, triangles: p.triangles, png, live: live.size, writes: [...writes.values()] };
    });
}
