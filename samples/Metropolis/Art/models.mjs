// Fetch models from tevy.dev and write plain GLBs: no mesh compression, floats, JPEG or PNG pictures.
// npm install @gltf-transform/core@4.5 @gltf-transform/extensions@4.5 @gltf-transform/functions@4.5 meshoptimizer@1.3 sharp@0.35 three@0.180
// node models.mjs OUT slug:lod:color:data ...   color and data are the largest edges of the pictures.
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS, KHRTextureBasisu } from '@gltf-transform/extensions';
import { dequantize, prune, dedup, listTextureSlots, flatten } from '@gltf-transform/functions';
import { MeshoptDecoder } from 'meshoptimizer';
import sharp from 'sharp';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require = createRequire(import.meta.url);
const libs = path.join(path.dirname(require.resolve('three')), '../examples/jsm/libs/basis');
// The transcoder is a CommonJS file inside a package of modules.
const loaded = { exports: {} };
new Function('module', 'exports', 'require', '__dirname', '__filename', fs.readFileSync(path.join(libs, 'basis_transcoder.js'), 'utf8'))(loaded, loaded.exports, require, libs, 'basis_transcoder.js');
const basis = await loaded.exports({ wasmBinary: fs.readFileSync(path.join(libs, 'basis_transcoder.wasm')) });
basis.initializeBasis();
await MeshoptDecoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder });
const [out, ...jobs] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
await Promise.all(jobs.map(async job => {
  const [slug, lod, color = 1024, data = 512] = job.split(':');
  const meta = await (await fetch(`https://tevy.dev/models/${slug}.json`)).json();
  const file = (meta.files ?? meta.versions[0].files).find(f => f.lod == lod);
  const doc = await io.readBinary(new Uint8Array(await (await fetch('https://tevy.dev' + file.path)).arrayBuffer()));
  for (const t of doc.getRoot().listTextures()) {
    if (t.getMimeType() !== 'image/ktx2') continue;
    const k = new basis.KTX2File(t.getImage());
    if (!k.isValid() || !k.startTranscoding()) throw new Error(slug);
    const w = k.getWidth(), h = k.getHeight(), px = new Uint8Array(k.getImageTranscodedSizeInBytes(0, 0, 0, 13));
    k.transcodeImage(px, 0, 0, 0, 13, 0, -1, -1);
    const alpha = k.getHasAlpha(); k.close(); k.delete();
    const slots = listTextureSlots(t), size = slots.some(s => /baseColor|emissive/.test(s)) ? +color : +data;
    let img = sharp(px, { raw: { width: w, height: h, channels: 4 } });
    if (Math.max(w, h) > size) img = img.resize(Math.round(w * size / Math.max(w, h)));
    t.setImage(alpha ? await img.png().toBuffer() : await img.removeAlpha().jpeg({ quality: 90, chromaSubsampling: '4:4:4' }).toBuffer()).setMimeType(alpha ? 'image/png' : 'image/jpeg');
  }
  await doc.transform(dequantize(), prune({ keepAttributes: true }), dedup());
  for (const e of doc.getRoot().listExtensionsUsed()) if (/basisu|meshopt/.test(e.extensionName)) e.dispose();
  const glb = await io.writeBinary(doc);
  fs.writeFileSync(`${out}/${slug}.${lod}.glb`, glb);
  console.log(slug, lod, (glb.length / 1024) | 0, 'KB', doc.getRoot().listTextures().map(t => t.getName() + ':' + t.getSize()).join(' '));
}));
