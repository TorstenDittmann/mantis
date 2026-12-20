// Imported only by the streaming film export. All mandatory files fit into a few
// independent gzip ranges. Keep the default .NET loader for JavaScript modules.
import { bundles, views, details } from "./bridge-layout.js";

function progress(value) {
    if (parent !== window) parent.postMessage({ type: "film-progress", message:
        value < 100 ? "Loading the scene… " + value + "%" : "Starting the scene…" }, location.origin);
}
async function check(bytes, integrity) {
    const hash = await crypto.subtle.digest("SHA-256", bytes);
    if ("sha256-" + btoa(String.fromCharCode(...new Uint8Array(hash))) !== integrity)
        throw new Error("Invalid asset integrity");
}
async function inflate(response, size, onBytes) {
    if (!response.ok || !response.body) throw new Error("Scene file unavailable");
    const output = new Uint8Array(size);
    const reader = response.body.pipeThrough(new DecompressionStream("gzip")).getReader();
    let offset = 0;
    for (;;) {
        const { value, done } = await reader.read();
        if (done) break;
        output.set(value, offset);
        offset += value.length;
        onBytes?.(value.length);
    }
    if (offset !== size) throw new Error("Incomplete scene file");
    return output;
}

const ready = new Map();
const total = bundles.reduce((s, file) => s + file.size, 0);
let received = 0, last = -1;
function count(delta) {
    received += delta;
    const pct = Math.floor(100 * received / total);
    if (pct > last) progress(last = pct);
}
function bundle(index) {
    const file = bundles[index];
    if (!ready.has(index))
        ready.set(index, fetch(file.url, { cache: "force-cache" }).then(r => inflate(r, file.size, count)));
    return ready.get(index);
}
// Start network I/O in parallel with module import and GPU setup on the play gesture.
for (let i = 0; i < bundles.length; i++) bundle(i).catch(() => {});

export function boot(dotnet, fail) {
    async function load(name, integrity) {
        const { index, start, size } = views[name];
        const bytes = (await bundle(index)).subarray(start, start + size);
        await check(bytes, integrity);
        return new Response(bytes, { headers: { "Content-Type": "application/wasm" } });
    }
    return dotnet.withResourceLoader((type, name, url, integrity) =>
        Object.hasOwn(views, name) ? load(name, integrity).catch(e => { fail(e); throw e; }) : undefined);
}
const nextFrame = () => new Promise(requestAnimationFrame);

export async function sharpen(game) {
    ready.clear();
    const astc = game.TextureEncoding() === "astc4x4";
    const list = details.filter(file => file.width % 4 || file.height % 4 ? file.format !== 3 : (file.format === 3) === astc);
    const state = window.mantisDetail = { expected: list.length, applied: 0, missed: 0, bytes: 0 };
    let cursor = 0, applying = Promise.resolve();
    async function worker() {
        while (cursor < list.length) {
            const file = list[cursor++];
            try {
                const response = await fetch("detail/" + file.name, { integrity: file.integrity, cache: "force-cache", priority: "low" });
                const data = await inflate(response, file.raw);
                state.bytes += file.bytes;
                // Serialize uploads so a warm cache cannot enqueue all 24 textures on one frame.
                applying = applying.then(async () => {
                    await nextFrame();
                    let prefix = data;
                    if (file.shuffle) {
                        prefix = new Uint8Array(data.length);
                        for (let lane=0, pos=0; lane<16; lane++)
                            for (let j=lane; j<data.length; j+=16) prefix[j]=data[pos++];
                    }
                    game.RefineImage(file.path, file.format, file.width, file.height, prefix);
                    state.applied++;
                }).catch(error => { state.missed++; console.warn("Retained base mip chain", file.name, error); });
                await applying;
            } catch (error) {
                state.missed++;
                console.warn("Retained base mip chain", file.name, error);
            }
        }
    }
    await Promise.all([worker(),worker(),worker()]);
}
