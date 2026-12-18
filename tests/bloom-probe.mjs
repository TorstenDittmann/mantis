import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Width;
    canvas.height = study.Height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic' });
    // Count live textures so a released bloom chain is visible.
    const live = new Set();
    const create = gl.createTexture.bind(gl), remove = gl.deleteTexture.bind(gl);
    gl.createTexture = () => { const t = create(); live.add(t); return t; };
    gl.deleteTexture = t => { live.delete(t); remove(t); };
    const stats = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    const game = stats.instrument({ Draw: index => Mantis.Probe.Program.Draw(index) });
    return study.Shots.map((_, index) => {
        game.Draw(index);
        const p = window.mantisProfile;
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed at shot ' + index);
        return { status: p.hdrStatus, levels: p.bloomLevels, samples: p.quality.samples, count: p.targetCount,
            bytes: p.textures.targetBytes, textures: live.size,
            png: canvas.toDataURL('image/png').split(',')[1] };
    });
}
