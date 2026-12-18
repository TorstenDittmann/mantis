import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

export async function run({ width, height, grid }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = width;
    canvas.height = height;
    createRenderer(canvas, runtime, { quality: 'review' });
    const gl = canvas.getContext('webgl2');
    return grid.Lights.map((_, index) => {
        Mantis.Probe.Program.Render(JSON.stringify(grid), index);
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed');
        return canvas.toDataURL('image/png').split(',')[1];
    });
}
