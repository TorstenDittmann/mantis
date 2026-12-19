import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgl.js';

// Draw every shot, repeating timed shots, and return the canvas, the effects that ran and, where
// asked, the motion vectors counted from the top left like the SDL readback.
export async function run({ study, quality }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = study.Shots[0].Width;
    canvas.height = study.Shots[0].Height;
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: quality === 'cinematic', preserveDrawingBuffer: true });
    const stats = createRenderer(canvas, runtime, { quality, profile: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    Mantis.Probe.Program.Setup(JSON.stringify(study));
    const game = stats.instrument({ Draw: index => Mantis.Probe.Program.Draw(index) });
    const pixel = new Uint8Array(4);
    return study.Shots.map((shot, index) => {
        const times = [];
        for (let r = 1; r < shot.Repeat; r++) {
            const start = performance.now();
            game.Draw(index);
            gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
            times.push(performance.now() - start);
        }
        game.Draw(index);
        if (gl.getError() !== gl.NO_ERROR || gl.isContextLost()) throw Error('WebGL draw failed at shot ' + index);
        const p = window.mantisProfile;
        times.sort((a, b) => a - b);
        const report = { Name: shot.Name, Effects: p.effects, Count: p.targetCount, Bytes: p.textures.targetBytes,
            Ms: times.length ? times[Math.floor(times.length / 2)] : 0, Temporal: p.temporalStatus };
        if (shot.Motion) {
            const motion = stats.readMotion(), w = shot.Width, h = shot.Height;
            const flipped = new Float32Array(w * h * 4);
            for (let y = 0; y < h; y++) flipped.set(motion.subarray((h - 1 - y) * w * 4, (h - y) * w * 4), y * w * 4);
            const bytes = new Uint8Array(flipped.buffer);
            let text = '';
            for (let i = 0; i < bytes.length; i += 8192) text += String.fromCharCode(...bytes.subarray(i, i + 8192));
            report.motion = btoa(text);
        }
        report.png = canvas.toDataURL('image/png').split(',')[1];
        return report;
    });
}
