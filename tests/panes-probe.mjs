import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

export async function run({ quality, run }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = run.Steps[0].Width;
    canvas.height = run.Steps[0].Height;
    const renderer = await createRenderer(canvas, runtime, { quality, capture: true });
    Mantis.Probe.Program.Setup(JSON.stringify(run));
    let report;
    const game = renderer.instrument({ Draw: index => { report = JSON.parse(Mantis.Probe.Program.Draw(index)); } });
    return renderer.each(run.Steps, async (step, index) => {
        if (canvas.width !== step.Width) canvas.width = step.Width;
        if (canvas.height !== step.Height) canvas.height = step.Height;
        game.Draw(index);
        report.png = await renderer.png();
        return report;
    });
}
