import { dotnet } from './_framework/dotnet.js';
import { createRenderer } from './webgpu.js';

// Stream voxel chunks and edit vertices in place. The fixture checks the host's counters after every
// frame; the page checks live GPU buffers, the bytes copied into them and the frame's pixels.
export async function run() {
    const runtime = await dotnet.create();
    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const canvas = document.querySelector('canvas');
    canvas.width = 128;
    canvas.height = 80;

    const geometry = GPUBufferUsage.VERTEX | GPUBufferUsage.INDEX;
    let transferred = 0;
    const copy = GPUCommandEncoder.prototype.copyBufferToBuffer;
    GPUCommandEncoder.prototype.copyBufferToBuffer = function (source, sourceOffset, destination, destinationOffset, size) {
        if (destination.usage & geometry) transferred += size;
        return copy.call(this, source, sourceOffset, destination, destinationOffset, size);
    };
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const frames = [];
    runtime.setModuleImports('probe', {
        check(frame, count, uploaded, left, right) {
            const buffers = renderer.live().buffers.filter(b => b.usage & geometry).length;
            // The first frame also uploads the white atlas texel.
            if (buffers !== count || transferred !== uploaded - (frame === 0 ? 4 : 0))
                throw Error(JSON.stringify({ frame, buffers, count, uploaded, transferred }));
            transferred = 0;
            if (left >= 0) frames.push({ frame, left, right, image: renderer.pixels() });
        },
    });
    Mantis.Probe.Program.Run();
    const checked = [];
    for (const { frame, left, right, image } of frames) {
        const { width, pixels } = await image;
        const pixel = x => {
            const i = (40 * width + x) * 4;
            return pixels[i] << 16 | pixels[i + 1] << 8 | pixels[i + 2];
        };
        if (pixel(32) !== left || pixel(96) !== right)
            throw Error(JSON.stringify({ frame, left, right, actual: [pixel(32), pixel(96)] }));
        checked.push(frame);
    }
    return checked;
}
