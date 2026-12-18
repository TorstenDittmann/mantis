import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ width, height, frames }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });
    const renderer = createRenderer(canvas, runtime, { quality: 'review', profile: true });
    return frames.map(mode => {
        Mantis.Probe.Program.Render(width, height, mode);
        const png = canvas.toDataURL('image/png').split(',')[1];
        if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('WebGL hall draw failed');
        return { faces: renderer.localShadowFaces, png };
    });
}
