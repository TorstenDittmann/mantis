import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';
import { readTexture } from './gpu.js';

const MOTION = 10, STEPS = 8;

// IEEE half floats, as the motion target stores them.
function half(bits) {
    const exponent = (bits >> 10) & 31, fraction = bits & 1023, sign = bits & 32768 ? -1 : 1;
    if (exponent === 0) return sign * 2 ** -14 * (fraction / 1024);
    if (exponent === 31) return fraction ? NaN : sign * Infinity;
    return sign * 2 ** (exponent - 15) * (1 + fraction / 1024);
}

// RenderDebug.Step: round half to even, then clamp to a byte.
function step(value) {
    let r = Math.round(value);
    if (Math.abs(value % 1) === .5 && r % 2) r -= 1;
    return Math.min(255, Math.max(0, r));
}

// The browser cannot wait for the motion download, so encode the host's motion target
// like RenderDebug.EncodeMotion does on the desktop.
async function motionPng(texture, width, height) {
    const raw = await readTexture(texture, width, height, 8);
    const v = new Uint16Array(raw.buffer, raw.byteOffset, raw.length / 2);
    const rgba = new Uint8ClampedArray(width * height * 4);
    for (let i = 0; i < rgba.length; i += 4) {
        rgba[i] = step(128 + half(v[i]) * width * .5 * STEPS);
        rgba[i + 1] = step(128 - half(v[i + 1]) * height * .5 * STEPS);
        rgba[i + 2] = step(half(v[i + 3]) * 255);
        rgba[i + 3] = 255;
    }
    const surface = new OffscreenCanvas(width, height);
    surface.getContext('2d').putImageData(new ImageData(rgba, width, height), 0, 0);
    const bytes = new Uint8Array(await (await surface.convertToBlob({ type: 'image/png' })).arrayBuffer());
    let text = '';
    for (let i = 0; i < bytes.length; i += 0x8000) text += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
    return btoa(text);
}

// Draw each debug pass of the fixture and return the frame. Motion draws the previous frame first.
export async function run({ requests }) {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 128;
    canvas.height = 64;
    // A multisampled canvas checks that debug frames still draw single-sampled.
    const renderer = await createRenderer(canvas, runtime, { quality: 'cinematic', profile: true, capture: true });
    Mantis.Web.WebRenderer.EnableProfiling();
    const game = renderer.instrument({ Draw: (view, second, env) => Mantis.Probe.Program.Render(view, second, env) });
    return renderer.each(requests, async ({ request, view, environment }) => {
        if (view === MOTION) game.Draw(view, false, environment);
        game.Draw(view, true, environment);
        const p = window.mantisProfile;
        let png;
        if (view === MOTION) {
            const texture = Mantis.Probe.Program.MotionTexture();
            if (!texture) throw new Error('No motion target');
            png = await motionPng(texture, canvas.width, canvas.height);
        } else png = await renderer.png();
        return { request, stages: p.stages, worldFormat: p.worldFormat ?? null, png };
    });
}
