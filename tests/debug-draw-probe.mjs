import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ requests }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 256;
    canvas.height = 128;
    const renderer = await createRenderer(canvas, runtime, { quality: 'cinematic', profile: true, capture: true });
    const game = renderer.instrument({ Draw: request => Mantis.Probe.Program.Render(request) });
    return renderer.each(requests, async request => {
        game.Draw(request);
        return { request, png: await renderer.png() };
    });
}
