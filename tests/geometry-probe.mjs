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
    // Track the end of the last copy in each staging buffer independently of the allocator.
    // The first frame mixes a padded atlas row with geometry and rolls over to another chunk.
    const ends = new Map(), writes = new Map();
    const textureCopy = GPUCommandEncoder.prototype.copyBufferToTexture;
    GPUCommandEncoder.prototype.copyBufferToTexture = function (source, destination, size) {
        ends.set(source.buffer, (source.offset ?? 0) + source.bytesPerRow * size.height);
        return textureCopy.call(this, source, destination, size);
    };
    const copy = GPUCommandEncoder.prototype.copyBufferToBuffer;
    GPUCommandEncoder.prototype.copyBufferToBuffer = function (source, sourceOffset, destination, destinationOffset, size) {
        if (destination.usage & geometry) {
            transferred += size;
            ends.set(source, sourceOffset + size);
        }
        return copy.call(this, source, sourceOffset, destination, destinationOffset, size);
    };
    const write = GPUQueue.prototype.writeBuffer;
    GPUQueue.prototype.writeBuffer = function (buffer, offset, data, start, size) {
        if (buffer.usage & GPUBufferUsage.COPY_SRC) {
            if (offset !== 0 || writes.has(buffer)) throw Error('Expected one staging write from offset zero');
            writes.set(buffer, size * data.BYTES_PER_ELEMENT);
        }
        return write.apply(this, arguments);
    };
    const renderer = await createRenderer(canvas, runtime, { quality: 'review', capture: true });
    const frames = [];
    runtime.setModuleImports('probe', {
        check(frame, count, uploaded, left, right, chunks, staging) {
            const buffers = renderer.live().buffers.filter(b => b.usage & geometry).length;
            // The first frame also uploads the white atlas texel.
            if (buffers !== count || transferred !== uploaded - (frame === 0 ? 4 : 0))
                throw Error(JSON.stringify({ frame, buffers, count, uploaded, transferred }));
            if (frame === 0 && ends.size < 2) throw Error('Missing staging rollover');
            if (writes.size !== ends.size || (uploaded === 0 && writes.size !== 0))
                throw Error(JSON.stringify({ frame, chunks: ends.size, writes: writes.size, uploaded }));
            const written = [...writes.values()].reduce((sum, bytes) => sum + bytes, 0);
            if (chunks !== writes.size || staging !== written)
                throw Error(JSON.stringify({ frame, chunks, writes: writes.size, staging, written }));
            for (const [buffer, end] of ends)
                if (writes.get(buffer) !== end)
                    throw Error(JSON.stringify({ frame, end, written: writes.get(buffer), capacity: buffer.size }));
            ends.clear();
            writes.clear();
            transferred = 0;
            if (left >= 0) frames.push({ frame, left, right, image: renderer.pixels() });
        },
    });
    await Mantis.Probe.Program.Run();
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
