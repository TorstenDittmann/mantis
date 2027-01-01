import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Draw every shot of the study in order and return the captured ones.
export async function run({ study }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Shots[0].Width;
    canvas.height = study.Shots[0].Height;
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', profile: true, capture: true });
    Mantis.Probe.Program.Load(JSON.stringify(study));
    return renderer.each(study.Shots, async (shot, index) => {
        if (canvas.width !== shot.Width) canvas.width = shot.Width;
        if (canvas.height !== shot.Height) canvas.height = shot.Height;
        const report = JSON.parse(Mantis.Probe.Program.Draw(index));
        if (shot.Capture) report.png = await renderer.png();
        return report;
    });
}
