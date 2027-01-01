// Served with gpu.js only for the experiment. Use the original operations so a pending
// pipeline still holds back its draws. A memory growth between batches can replace the heap.
imports.renderBatch = (pass, address, count) => {
    const words = new Int32Array(runtime.localHeapViewU8().buffer, address, count);
    for (let i = 0; i < count;) {
        switch (words[i++]) {
            case 1:
                imports.renderPassEncoderDraw(pass, words[i++], words[i++], words[i++], words[i++]);
                break;
            case 2:
                imports.renderPassEncoderDrawIndexed(pass, words[i++], words[i++], words[i++], words[i++], words[i++]);
                break;
            case 3: {
                const index = words[i++], group = words[i++], length = words[i++];
                imports.renderPassEncoderSetBindGroup(pass, index, group, length, address + 4 * i);
                i += length;
                break;
            }
            case 4:
                imports.renderPassEncoderSetPipeline(pass, words[i++]);
                break;
            default: throw Error('Unknown render command');
        }
    }
};
