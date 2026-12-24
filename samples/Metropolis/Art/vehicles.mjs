// Pack vehicles for the traffic: one mesh for the body and one for a wheel per level of detail, without pictures.
// node vehicles.mjs IN OUT slug:near:far ...   IN holds <slug>.<lod>.glb from models.mjs.
// The alpha of COLOR_0 is the baked shade. The game fills in the rest with the place on the vehicle.
// U is four times the kind of part plus its metalness in thirds plus its roughness. V packs the color in 565 bits.
import { NodeIO, Document } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import sharp from 'sharp';
const KINDS = { paint: 1, glass: 2, light_front: 3, lamp: 3, light_rear: 4, lamp_red: 4, red: 4, lamp_amber: 5, amber: 5, roof_sign: 6, dest: 6, screen: 0 };
const kind = n => { n = n.replace(/_body.*$/, ''); return KINDS[n] ?? 0; };
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const [from, to, ...jobs] = process.argv.slice(2);
const mul = (m, [x, y, z], w) => [m[0] * x + m[4] * y + m[8] * z + m[12] * w, m[1] * x + m[5] * y + m[9] * z + m[13] * w, m[2] * x + m[6] * y + m[10] * z + m[14] * w];
const linear = c => { c /= 255; return c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4; };
async function pixels(t) { const { data, info } = await sharp(t.getImage()).ensureAlpha().raw().toBuffer({ resolveWithObject: true }); return (u, v, k) => { const x = Math.min(info.width - 1, Math.floor((u - Math.floor(u)) * info.width)), y = Math.min(info.height - 1, Math.floor((v - Math.floor(v)) * info.height)); return data[(y * info.width + x) * 4 + k]; }; }
async function gather(root, stop, inverse) {
  const o = { p: [], n: [], c: [], t: [], i: [] }, cache = new Map();
  const walk = async node => {
    if (stop(node)) return;
    const mesh = node.getMesh();
    if (mesh) for (const prim of mesh.listPrimitives()) {
      const m = prim.getMaterial(), w = node.getWorldMatrix(), P = prim.getAttribute('POSITION'), N = prim.getAttribute('NORMAL');
      if (/lace/.test(m.getName())) continue;
      const pick = async t => { if (!t) return null; if (!cache.has(t)) cache.set(t, await pixels(t)); return cache.get(t); };
      const color = await pick(m.getBaseColorTexture()), rough = await pick(m.getMetallicRoughnessTexture()), ao = await pick(m.getOcclusionTexture());
      const uv = prim.getAttribute('TEXCOORD_' + (m.getBaseColorTextureInfo()?.getTexCoord() ?? 0)), uvAo = prim.getAttribute('TEXCOORD_' + (m.getOcclusionTextureInfo()?.getTexCoord() ?? 0));
      const f = m.getBaseColorFactor(), k = kind(m.getName()), flip = w[0] * (w[5] * w[10] - w[6] * w[9]) - w[4] * (w[1] * w[10] - w[2] * w[9]) + w[8] * (w[1] * w[6] - w[2] * w[5]) < 0;
      const I = prim.getIndices().getArray();
      for (let i = 0; i < I.length; i += 3) {
        const corner = [0, flip ? 2 : 1, flip ? 1 : 2].map(c => {
          const v = I[i + c], a = uv?.getElement(v, []) ?? [0, 0], b = uvAo?.getElement(v, []) ?? [0, 0];
          const n = mul(w, N.getElement(v, []), 0), l = Math.hypot(...n) || 1;
          return { p: mul(w, P.getElement(v, []), 1).map((x, k) => x - inverse[k]), n: n.map(x => x / l), a, ao: ao ? ao(b[0], b[1], 0) / 255 : 1 };
        });
        // One color per triangle, from the middle of its picture.
        const u = (corner[0].a[0] + corner[1].a[0] + corner[2].a[0]) / 3, t = (corner[0].a[1] + corner[1].a[1] + corner[2].a[1]) / 3;
        const rgb = [0, 1, 2].map(c => f[c] * (color ? linear(color(u, t, c)) : 1));
        let part = k;
        if (color && rgb[0] > .25 && rgb[1] < rgb[0] * .4) part = 1;
        if (part == 5) part = corner[0].p[0] > 0 ? 5 : 7;
        const metal = Math.round(3 * m.getMetallicFactor() * (rough ? rough(u, t, 2) / 255 : 1));
        const r = Math.min(.96, Math.max(.03, Math.round(16 * m.getRoughnessFactor() * (rough ? rough(u, t, 1) / 255 : 1)) / 16));
        const q = rgb.map(x => Math.sqrt(Math.min(1, Math.max(0, x)))), code = (Math.round(q[0] * 31) << 11 | Math.round(q[1] * 63) << 5 | Math.round(q[2] * 31)) / 65536;
        for (const c of corner) {
          o.i.push(o.p.length / 3);
          o.p.push(...c.p); o.n.push(...c.n); o.c.push(0, 0, 0, c.ao); o.t.push(part * 4 + metal + r, code);
        }
      }
    }
    for (const c of node.listChildren()) await walk(c);
  };
  await walk(root);
  return o;
}
function weld(o) {
  const seen = new Map(), out = { p: [], n: [], c: [], t: [], i: [] };
  for (const v of o.i) {
    const key = [o.p, o.n, o.c].map((a, k) => { const s = k == 2 ? 4 : 3; return a.slice(v * s, v * s + s).map(x => Math.round(x * 4000)).join(); }).join('|') + '|' + o.t[v * 2].toFixed(3) + '|' + o.t[v * 2 + 1].toFixed(6);
    let at = seen.get(key);
    if (at === undefined) { at = out.p.length / 3; seen.set(key, at); out.p.push(...o.p.slice(v * 3, v * 3 + 3)); out.n.push(...o.n.slice(v * 3, v * 3 + 3)); out.c.push(...o.c.slice(v * 4, v * 4 + 4)); out.t.push(...o.t.slice(v * 2, v * 2 + 2)); }
    out.i.push(at);
  }
  return out;
}
for (const job of jobs) {
  const [slug, ...lods] = job.split(':');
  const doc = new Document(), buffer = doc.createBuffer(), scene = doc.createScene(slug), material = doc.createMaterial('car').setRoughnessFactor(.5).setMetallicFactor(0);
  const said = [];
  for (const [level, lod] of lods.entries()) {
    const src = await io.read(`${from}/${slug}.${lod}.glb`), nodes = src.getRoot().listNodes();
    const wheels = nodes.filter(n => /^wheel_(FL|FR|RL|RR|F|R)$/.test(n.getName()));
    const add = (name, g, at) => {
      g = weld(g);
      const acc = (type, a) => doc.createAccessor().setType(type).setArray(new Float32Array(a)).setBuffer(buffer);
      const prim = doc.createPrimitive().setMaterial(material).setAttribute('POSITION', acc('VEC3', g.p)).setAttribute('NORMAL', acc('VEC3', g.n)).setAttribute('COLOR_0', acc('VEC4', g.c)).setAttribute('TEXCOORD_0', acc('VEC2', g.t))
        .setIndices(doc.createAccessor().setType('SCALAR').setArray(g.p.length / 3 > 65535 ? new Uint32Array(g.i) : new Uint16Array(g.i)).setBuffer(buffer));
      scene.addChild(doc.createNode(name).setMesh(doc.createMesh(name).addPrimitive(prim)).setTranslation(at));
      said.push(`${name} ${g.i.length / 3}`);
    };
    for (const root of src.getRoot().listScenes()[0].listChildren()) add('body' + level, await gather(root, n => wheels.includes(n), [0, 0, 0]), [0, 0, 0]);
    for (const w of wheels) if (level == 0 || /L$|_F$/.test(w.getName()) && !/_R/.test(w.getName())) {
      const at = w.getWorldTranslation();
      // One wheel stands for all four; the other nodes only say where they go.
      if (/_FL$|_F$/.test(w.getName())) add('wheel' + level, await gather(w, () => false, at), at);
      else scene.addChild(doc.createNode(w.getName()).setTranslation(at));
    }
  }
  const glb = await io.writeBinary(doc);
  (await import('node:fs')).writeFileSync(`${to}/${slug}.glb`, glb);
  console.log(slug, (glb.length / 1024) | 0, 'KB', said.join(', '));
}
