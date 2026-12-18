import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ frames, screen, effects, time }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 192;
    canvas.height = 96;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });
    createRenderer(canvas, runtime, { quality: 'review' });
    return frames.map(mode => {
        Mantis.Probe.Program.Render(screen, effects, time, mode);
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('Screen function draw failed');
        return canvas.toDataURL('image/png').split(',')[1];
    });
}
