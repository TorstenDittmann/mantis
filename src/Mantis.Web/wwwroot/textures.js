// A worker that turns pressed textures into the blocks that a GPU samples. TexturePress.cs describes the format and
// writes it. A message { id, bytes, format } is answered by { id, blocks } or { id, error }. The blocks are the sharp
// levels of the texture, largest first, as the file of an export without pressed textures would hold them.
const BC7 = 1, BC5 = 2;

const order = Array.from({ length: 64 }, (_, i) => i).sort((a, b) => {
    const da = (a & 7) + (a >> 3), db = (b & 7) + (b >> 3);
    return da - db || (da % 2 ? (a >> 3) - (b >> 3) : (a & 7) - (b & 7));
});
const classes = Uint8Array.from({ length: 91 }, (_, n) => [6, 8, 10, 13, 17, 22, 30, 42, 60, 90].reduce((k, limit) => k + (n >= limit), n < 6 ? n : 5));

// ---- The range coder

let input, position, range, code;

function open(bytes, at) {
    input = bytes;
    position = at;
    range = 0xffffffff;
    code = 0;
    for (let i = 0; i < 5; i++) code = (code << 8 | (position < input.length ? input[position++] : 0)) >>> 0;
}

function settle() {
    do {
        range = range << 8 >>> 0;
        code = (code << 8 | (position < input.length ? input[position++] : 0)) >>> 0;
    } while (range < 0x1000000);
}

function bit(odds, at) {
    const p = odds[at], bound = (range >>> 16) * p;
    let result = 0;
    if (code < bound) {
        range = bound;
        odds[at] = p + (65535 - p >> 5);
    } else {
        code -= bound;
        range -= bound;
        odds[at] = p - (p >> 5);
        result = 1;
    }
    if (range < 0x1000000) settle();
    return result;
}

function flat() {
    range = range >>> 1;
    let result = 0;
    if (code >= range) {
        code -= range;
        result = 1;
    }
    if (range < 0x1000000) settle();
    return result;
}

function magnitude(odds, at) {
    for (let n = 1; n < 14; n++) if (!bit(odds, at + n - 1)) return n;
    let bits = 0, result = 1;
    while (flat()) if (++bits > 24) throw new Error('It is damaged.');
    for (; bits > 0; bits--) result = result * 2 + flat();
    return result + 13;
}

// ---- One channel

class Model {
    constructor() {
        const even = count => new Uint16Array(count).fill(32768);
        this.zero = even(1024);
        this.size = even(512);
        this.end = even(320);
        this.first = even(128);
        this.sign = even(1);
        this.left = new Int32Array(64);
        this.own = new Int32Array(100);
        this.values = new Int32Array(64);
    }

    start(across) {
        this.above = new Int32Array(across * 64);
        this.endAbove = new Int32Array(across).fill(32);
        this.firstAbove = new Int32Array(across);
    }

    /** Read the next block's coefficients into `values`. Returns the highest one that is not zero. */
    read(bx) {
        const { zero, size, left, own, values, above, endAbove, firstAbove, first } = this;
        if (bx === 0) {
            left.fill(0);
            this.endLeft = endAbove[0];
            this.firstLeft = this.corner = firstAbove[0];
        }
        const before = this.firstLeft, corner = this.corner, up = firstAbove[bx];
        const guess = Math.max(Math.min(before, up), Math.min(Math.max(before, up), before + up - corner));
        const unrest = Math.min(7, Math.abs(before - corner) + Math.abs(up - corner) + 1 >> 1) * 16;
        let delta = 0;
        if (bit(first, unrest)) {
            const less = bit(this.sign, 0);
            delta = magnitude(first, unrest + 1);
            if (less) delta = -delta;
        }
        values.fill(0);
        values[0] = firstAbove[bx] = this.firstLeft = guess + delta;
        this.corner = up;

        const about = this.endLeft + endAbove[bx] >> 1;
        const group = (about === 0 ? 0 : about < 8 ? 1 : about < 24 ? 2 : about < 48 ? 3 : 4) * 64;
        let node = 1;
        for (let i = 0; i < 6; i++) node = node * 2 + bit(this.end, group + node);
        const end = this.endLeft = endAbove[bx] = node - 64, row = bx * 64;
        own.fill(0);
        for (let i = end; i > 0; i--) {
            const at = order[i], x = at & 7, y = at >> 3, a = y * 10 + x;
            const near = 2 * (own[a + 1] + own[a + 10]) + own[a + 11] + own[a + 2] + own[a + 20] + above[row + at] + left[at];
            const kind = classes[near < 90 ? near : 90];
            if (i !== end && !bit(zero, at * 16 + kind)) continue;
            const less = flat(), n = magnitude(size, ((x + y < 4 ? 16 : 0) + kind) * 16);
            values[at] = less ? -n : n;
            own[a] = n;
        }
        for (let i = 1; i < 64; i++) {
            const n = values[i];
            above[row + i] = left[i] = Math.min(n < 0 ? -n : n, 40);
        }
        return end;
    }
}

// ---- The inverse cosine transform, first along the rows, then along the columns

const cosines = Float32Array.from({ length: 64 }, (_, i) => Math.cos((2 * (i & 7) + 1) * (i >> 3) * Math.PI / 16) * (i < 8 ? Math.sqrt(.125) : .5));
const c0 = cosines[0], c1 = cosines[8], c2 = cosines[16], c3 = cosines[24], c5 = cosines[40], c6 = cosines[48], c7 = cosines[56];
const parts = new Float32Array(64);

function line(source, from, step, target, to, stride) {
    const s0 = source[from], s1 = source[from + step], s2 = source[from + 2 * step], s3 = source[from + 3 * step];
    const s4 = source[from + 4 * step], s5 = source[from + 5 * step], s6 = source[from + 6 * step], s7 = source[from + 7 * step];
    const p = c0 * (s0 + s4), q = c0 * (s0 - s4), r = c2 * s2 + c6 * s6, s = c6 * s2 - c2 * s6;
    const e0 = p + r, e3 = p - r, e1 = q + s, e2 = q - s;
    const o0 = c1 * s1 + c3 * s3 + c5 * s5 + c7 * s7, o1 = c3 * s1 - c7 * s3 - c1 * s5 - c5 * s7;
    const o2 = c5 * s1 - c1 * s3 + c7 * s5 + c3 * s7, o3 = c7 * s1 - c5 * s3 + c3 * s5 - c1 * s7;
    target[to] = e0 + o0;
    target[to + stride] = e1 + o1;
    target[to + 2 * stride] = e2 + o2;
    target[to + 3 * stride] = e3 + o3;
    target[to + 4 * stride] = e3 - o3;
    target[to + 5 * stride] = e2 - o2;
    target[to + 6 * stride] = e1 - o1;
    target[to + 7 * stride] = e0 - o0;
}

const half = new Float32Array(64);
function transform(target, at) {
    for (let y = 0; y < 8; y++) line(parts, y * 8, 1, half, y * 8, 1);
    for (let x = 0; x < 8; x++) line(half, x, 8, target, at + x, 8);
}

// ---- Blocks for the GPU, the counterpart of TextureEncoder.cs

const texels = new Uint8Array(64), first = new Float64Array(4), last = new Float64Array(4), low = new Int32Array(4), high = new Int32Array(4);
const bestLow = new Int32Array(4), bestHigh = new Int32Array(4), picks = new Int32Array(16), bestPicks = new Int32Array(16);
const weights = [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64], palette = new Int32Array(64), spread = new Float64Array(16);

// Endpoints on the axis along which the block's colors vary most.
function extremes() {
    let m0 = 0, m1 = 0, m2 = 0, m3 = 0;
    for (let i = 0; i < 64; i += 4) { m0 += texels[i]; m1 += texels[i + 1]; m2 += texels[i + 2]; m3 += texels[i + 3]; }
    m0 /= 16; m1 /= 16; m2 /= 16; m3 /= 16;
    let rr = 0, rg = 0, rb = 0, ra = 0, gg = 0, gb = 0, ga = 0, bb = 0, ba = 0, aa = 0;
    for (let i = 0; i < 64; i += 4) {
        const r = texels[i] - m0, g = texels[i + 1] - m1, b = texels[i + 2] - m2, a = texels[i + 3] - m3;
        rr += r * r; rg += r * g; rb += r * b; ra += r * a; gg += g * g; gb += g * b; ga += g * a; bb += b * b; ba += b * a; aa += a * a;
    }
    let x = 0, y = 0, z = 0, w = 0;
    const most = Math.max(rr, gg, bb, aa);
    if (rr === most) x = 1; else if (gg === most) y = 1; else if (bb === most) z = 1; else w = 1;
    for (let i = 0; i < 6; i++) {
        const nx = rr * x + rg * y + rb * z + ra * w, ny = rg * x + gg * y + gb * z + ga * w;
        const nz = rb * x + gb * y + bb * z + ba * w, nw = ra * x + ga * y + ba * z + aa * w;
        const length = Math.sqrt(nx * nx + ny * ny + nz * nz + nw * nw);
        if (length < 1e-6) { x = y = z = w = 0; break; }
        x = nx / length; y = ny / length; z = nz / length; w = nw / length;
    }
    let from = Infinity, to = -Infinity;
    for (let i = 0; i < 64; i += 4) {
        const t = (texels[i] - m0) * x + (texels[i + 1] - m1) * y + (texels[i + 2] - m2) * z + (texels[i + 3] - m3) * w;
        if (t < from) from = t;
        if (t > to) to = t;
    }
    first[0] = m0 + x * from; first[1] = m1 + y * from; first[2] = m2 + z * from; first[3] = m3 + w * from;
    last[0] = m0 + x * to; last[1] = m1 + y * to; last[2] = m2 + z * to; last[3] = m3 + w * to;
}

// Seven bits per channel and one low bit that the four share.
function quantize(value, q) {
    let best = 0, least = Infinity;
    for (let p = 0; p < 2; p++) {
        let error = 0;
        for (let c = 0; c < 4; c++) {
            const v = Math.min(127, Math.max(0, Math.round((value[c] - p) / 2))) * 2 + p, d = v - value[c];
            error += d * d;
        }
        if (error < least) { least = error; best = p; }
    }
    for (let c = 0; c < 4; c++) q[c] = Math.min(127, Math.max(0, Math.round((value[c] - best) / 2))) * 2 + best;
}

function bc7(output, at) {
    extremes();
    let least = Infinity;
    for (let pass = 0; pass < 3; pass++) {
        quantize(first, low);
        quantize(last, high);
        for (let k = 0; k < 16; k++) for (let c = 0; c < 4; c++) palette[k * 4 + c] = (64 - weights[k]) * low[c] + weights[k] * high[c] + 32 >> 6;
        // The palette lies on a line, so the nearest entry is beside the projection.
        const d0 = high[0] - low[0], d1 = high[1] - low[1], d2 = high[2] - low[2], d3 = high[3] - low[3];
        const length = d0 * d0 + d1 * d1 + d2 * d2 + d3 * d3, scale = length > 0 ? 15 / length : 0;
        let error = 0;
        for (let i = 0; i < 16; i++) {
            const r = texels[i * 4], g = texels[i * 4 + 1], b = texels[i * 4 + 2], a = texels[i * 4 + 3];
            const t = ((r - low[0]) * d0 + (g - low[1]) * d1 + (b - low[2]) * d2 + (a - low[3]) * d3) * scale;
            const k = t <= 0 ? 0 : t >= 15 ? 15 : t + .5 | 0, e0 = palette[k * 4] - r, e1 = palette[k * 4 + 1] - g, e2 = palette[k * 4 + 2] - b, e3 = palette[k * 4 + 3] - a;
            picks[i] = k;
            error += e0 * e0 + e1 * e1 + e2 * e2 + e3 * e3;
        }
        if (error < least) {
            least = error;
            bestLow.set(low);
            bestHigh.set(high);
            bestPicks.set(picks);
        }
        if (error === 0 || pass === 2) break;
        // The endpoints that fit these picks best.
        let aa = 0, ab = 0, bb = 0;
        for (let i = 0; i < 16; i++) {
            const b = spread[i] = weights[picks[i]] / 64;
            aa += (1 - b) * (1 - b); ab += (1 - b) * b; bb += b * b;
        }
        const det = aa * bb - ab * ab;
        if (Math.abs(det) < 1e-6) break;
        for (let c = 0; c < 4; c++) {
            let ax = 0, bx = 0;
            for (let i = 0; i < 16; i++) { const v = texels[i * 4 + c]; ax += (1 - spread[i]) * v; bx += spread[i] * v; }
            first[c] = Math.min(255, Math.max(0, (ax * bb - bx * ab) / det));
            last[c] = Math.min(255, Math.max(0, (bx * aa - ax * ab) / det));
        }
    }
    // The first pick has an implied leading zero.
    const turn = bestPicks[0] >= 8, a = turn ? bestHigh : bestLow, b = turn ? bestLow : bestHigh, flip = turn ? 15 : 0;
    const r0 = a[0] >> 1, r1 = b[0] >> 1, g0 = a[1] >> 1, g1 = b[1] >> 1, b0 = a[2] >> 1, b1 = b[2] >> 1, a0 = a[3] >> 1, a1 = b[3] >> 1;
    const words = [64 | r0 << 7 | r1 << 14 | g0 << 21 | g1 << 28, g1 >> 4 | b0 << 3 | b1 << 10 | a0 << 17 | a1 << 24 | (a[0] & 1) << 31];
    for (let i = 0; i < 4; i++) { output[at + i] = words[0] >>> 8 * i; output[at + 4 + i] = words[1] >>> 8 * i; }
    // The other end's low bit, three bits for the first texel and four for every other one.
    output[at + 8] = b[0] & 1 | (bestPicks[0] ^ flip) << 1 | (bestPicks[1] ^ flip) << 4;
    for (let i = 1; i < 8; i++) output[at + 8 + i] = bestPicks[2 * i] ^ flip | (bestPicks[2 * i + 1] ^ flip) << 4;
}

const ramp = new Int32Array(8);
function bc4(channel, output, at) {
    let from = 255, to = 0;
    for (let i = channel; i < 64; i += 4) { from = Math.min(from, texels[i]); to = Math.max(to, texels[i]); }
    ramp[0] = to;
    ramp[1] = from;
    // A block of one value uses index 0.
    for (let k = 1; k < 7; k++) ramp[k + 1] = Math.floor(((7 - k) * to + k * from + 3) / 7);
    output[at] = to;
    output[at + 1] = from;
    let bits = 0, held = 0, next = at + 2;
    for (let i = 0; i < 16; i++) {
        const v = texels[i * 4 + channel];
        let best = 0;
        for (let k = 1; k < 8 && to > from; k++) if (Math.abs(ramp[k] - v) < Math.abs(ramp[best] - v)) best = k;
        bits |= best << held;
        for (held += 3; held >= 8; held -= 8, bits >>= 8) output[next++] = bits;
    }
}

// ---- Whole textures

/** The blocks of every level in a pressed texture, back to back, in one of the two formats. */
export function restore(bytes, format) {
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
    if (view.getUint32(0, true) !== 0x4853504d || format !== BC7 && format !== BC5) throw new Error('It has an unknown format.');
    const width = view.getUint16(4, true), height = view.getUint16(6, true), count = bytes[8], mask = bytes[9], color = bytes[11] !== 0;
    const planes = [0, 1, 2, 3].filter(c => mask >> c & 1), steps = Float32Array.from({ length: 64 }, (_, i) => bytes[10] * (1 + .5 * ((i & 7) + (i >> 3)) / 14));
    const size = level => [Math.max(1, width >> level), Math.max(1, height >> level)];
    let total = 0;
    for (let level = 0; level < count; level++) { const [w, h] = size(level); total += (w + 3 >> 2) * (h + 3 >> 2) * 16; }
    const blocks = new Uint8Array(total), block = new Float32Array(256), rows = new Uint8ClampedArray((width + 8) * 32);
    open(bytes, 16);
    let models, guess = null, at = 0;
    for (let level = 0; level < count; level++) {
        const [w, h] = size(level), across = w + 7 >> 3, down = h + 7 >> 3, line = across * 32;
        if (level < 2) models = [0, 1, 2, 3].map(() => new Model());
        for (const model of models) model.start(across);
        const [hw, hh] = size(level + 1), next = level + 1 < count ? new Uint8Array(hw * hh * 4) : null;
        for (let by = 0; by < down; by++) {
            for (let bx = 0; bx < across; bx++) {
                for (const c of planes) {
                    const model = models[c], end = model.read(bx), q = model.values;
                    if (end === 0) block.fill(q[0] * steps[0] / 8, c * 64, c * 64 + 64);
                    else {
                        for (let i = 0; i < 64; i++) parts[i] = q[i] * steps[i];
                        transform(block, c * 64);
                    }
                }
                for (let y = 0; y < 8; y++) {
                    const from = guess ? (Math.min(by * 8 + y, h - 1) * w + bx * 8) * 4 : 0;
                    for (let x = 0; x < 8; x++) {
                        const i = y * 8 + x, to = y * line + (bx * 8 + x) * 4, before = from + Math.min(x, w - 1 - bx * 8) * 4;
                        let r = block[i], g = block[64 + i], b = block[128 + i];
                        if (color) { const v = r, p = g; r = v - b + p; g = v + b; b = v - b - p; }
                        // The array rounds and clamps.
                        rows[to] = mask & 1 ? r + (guess ? guess[before] : 128) : bytes[12];
                        rows[to + 1] = mask & 2 ? g + (guess ? guess[before + 1] : 128) : bytes[13];
                        rows[to + 2] = mask & 4 ? b + (guess ? guess[before + 2] : 128) : bytes[14];
                        rows[to + 3] = mask & 8 ? block[192 + i] + (guess ? guess[before + 3] : 128) : bytes[15];
                    }
                }
            }
            // Eight rows hold two rows of blocks. The last texels repeat where the image ends inside a block.
            for (let y = by * 8; y < by * 8 + 8 && y < h; y += 4)
                for (let x = 0; x < w; x += 4, at += 16) {
                    for (let i = 0; i < 16; i++) {
                        const from = Math.min(y + (i >> 2), h - 1) % 8 * line + Math.min(x + (i & 3), w - 1) * 4;
                        for (let c = 0; c < 4; c++) texels[i * 4 + c] = rows[from + c];
                    }
                    if (format === BC7) bc7(blocks, at);
                    else { bc4(0, blocks, at); bc4(1, blocks, at + 8); }
                }
            // The average is what the next level is a difference to.
            if (next) for (let y = 0; y < 4 && by * 4 + y < hh; y++) {
                const top = 2 * y * line, below = h > 1 ? line : 0, right = w > 1 ? 4 : 0;
                for (let x = 0, to = (by * 4 + y) * hw * 4; x < hw; x++)
                    for (let c = 0, a = top + 2 * x * 4; c < 4; c++, a++) next[to++] = rows[a] + rows[a + right] + rows[a + below] + rows[a + below + right] + 2 >> 2;
            }
        }
        guess = next;
    }
    return blocks;
}

if (typeof WorkerGlobalScope !== 'undefined' && self instanceof WorkerGlobalScope) {
    // One opening request per worker at a time. The main thread can spend
    // several seconds building a scene without delaying the next download.
    let queue = Promise.resolve();
    onmessage = ({ data: { id, bytes, format, source } }) => {
        queue = queue.then(async () => {
            try {
                if (source) {
                    const { readAsset } = await import('./assets.js');
                    bytes = await readAsset(source.site, source.entry,
                        { cache: 'force-cache', credentials: 'same-origin', priority: 'low' });
                }
                const blocks = restore(bytes, format);
                postMessage({ id, blocks }, [blocks.buffer]);
            } catch (error) { postMessage({ id, error: error.message }); }
        });
    };
}
