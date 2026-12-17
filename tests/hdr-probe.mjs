import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

// Inspect the real storage formats, including MSAA color and resolve targets.
// Stale half-float resources must disappear on a switch back to RGBA8.
function monitor(gl) {
    const live = new Map();
    for (const name of ['texStorage2D', 'renderbufferStorage', 'renderbufferStorageMultisample']) {
        const original = gl[name].bind(gl);
        const binding = name === 'texStorage2D' ? gl.TEXTURE_BINDING_2D : gl.RENDERBUFFER_BINDING;
        gl[name] = (...args) => {
            original(...args);
            live.set(gl.getParameter(binding), args[name === 'renderbufferStorage' ? 1 : 2]);
        };
    }
    for (const name of ['deleteTexture', 'deleteRenderbuffer']) {
        const original = gl[name].bind(gl);
        gl[name] = handle => {
            live.delete(handle);
            original(handle);
        };
    }
    return live;
}

export async function run({ study, quality, fallback }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Width;
    canvas.height = study.Height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic' });
    if (fallback) {
        const query = gl.getExtension.bind(gl);
        const hidden = ['EXT_color_buffer_float', 'EXT_color_buffer_half_float'];
        gl.getExtension = name => hidden.includes(name) ? null : query(name);
    }
    const live = monitor(gl);
    const stats = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    const game = stats.instrument({ Draw: index => Mantis.Probe.Program.Draw(index) });
    return study.Shots.map((_, index) => {
        game.Draw(index);
        const p = window.mantisProfile;
        for (const key of ['worldFormat', 'hdrStatus', 'hdrReason', 'targetCount'])
            if (p[key] !== stats[key]) throw Error('Stale profile field ' + key);
        const floats = [...live.values()].filter(f => f === gl.RGBA16F).length;
        const samples = p.quality.samples;
        const expected = p.hdrStatus === 'active' ? (samples > 1 ? 2 : 1) : 0;
        if (live.size !== p.targetCount || floats !== expected)
            throw Error(JSON.stringify({ index, formats: [...live.values()], expected, p }));
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed');
        return { format: p.worldFormat, status: p.hdrStatus, reason: p.hdrReason, samples,
            bytes: p.textures.targetBytes, count: p.targetCount, post: p.passes.postProcess !== null,
            png: canvas.toDataURL('image/png').split(',')[1] };
    });
}
