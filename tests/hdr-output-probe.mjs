import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

const base64 = bytes => {
    let text = '';
    for (let i = 0; i < bytes.length; i += 0x8000) text += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
    return btoa(text);
};

const half = bits => {
    const sign = bits >> 15 ? -1 : 1, exponent = bits >> 10 & 31, fraction = bits & 1023;
    return sign * (exponent ? 2 ** (exponent - 15) * (1 + fraction / 1024) : fraction * 2 ** -24);
};

export async function run({ window: shown }) {
    // No test machine has an HDR screen. The canvas itself accepts extended values on any.
    let bright = true;
    const ask = window.matchMedia.bind(window);
    window.matchMedia = query => query === '(dynamic-range: high)' ? { matches: bright } : ask(query);
    const configure = GPUCanvasContext.prototype.configure;
    GPUCanvasContext.prototype.configure = function (options) {
        configure.call(this, { ...options, usage: options.usage | GPUTextureUsage.COPY_SRC });
    };
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 320;
    canvas.height = 192;
    const stats = await createRenderer(canvas, runtime, { quality: 'review', capture: !shown });
    const draw = mode => Mantis.Probe.Program.Draw(mode);
    if (!shown) {
        const result = {};
        for (const mode of ['plain', 'hdr', 'smooth', 'plain']) {
            const status = draw(mode), { pixels, values } = await stats.pixels();
            result[mode] = { status, pixels: base64(pixels), values: values ? Array.from(values) : null };
        }
        return result;
    }
    // Read the canvas texture in the same task as the draw, before the browser takes it.
    const read = async mode => {
        const status = draw(mode), context = canvas.getContext('webgpu');
        const { device, format, toneMapping } = context.getConfiguration(), size = format === 'rgba16float' ? 8 : 4;
        const row = Math.ceil(320 * size / 256) * 256, usage = GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ;
        const buffer = device.createBuffer({ size: row * 192, usage }), encoder = device.createCommandEncoder();
        encoder.copyTextureToBuffer({ texture: context.getCurrentTexture() }, { buffer, bytesPerRow: row }, [320, 192]);
        device.queue.submit([encoder.finish()]);
        await buffer.mapAsync(GPUMapMode.READ);
        const bytes = new DataView(buffer.getMappedRange()), values = [];
        for (let y = 0; y < 192; y++)
            for (let x = 0; x < 1280; x++)
                values.push(size === 8 ? half(bytes.getUint16(y * row + x * 2, true)) : bytes.getUint8(y * row + x) / 255);
        return { status, format, mode: toneMapping.mode, values };
    };
    const standard = await read('plain'), extended = await read('hdr');
    bright = false;
    await new Promise(resolve => setTimeout(resolve, 2100));
    return { standard, extended, moved: await read('hdr') };
}
