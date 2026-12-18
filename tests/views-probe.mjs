import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ frames, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic' });
    const renderer = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: mode => Mantis.Probe.Program.Render(mode) });
    return frames.map(mode => {
        game.Draw(mode);
        const p = window.mantisProfile;
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('Camera view draw failed');
        return { textures: p.textures.renderTextures, stages: p.stages, views: p.passes.views?.drawCalls ?? 0,
            targets: p.targetCount, png };
    });
}
