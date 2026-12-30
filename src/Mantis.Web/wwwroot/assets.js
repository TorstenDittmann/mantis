// Downloads the files of an export with separate assets. Every file is named by the hash of its bytes, so a copy in
// the browser's cache stays valid across releases. The core files load beside the runtime. Groups load when the game
// asks for them, and the sharper levels of textures follow once the scene is up.
const parallel = 8, parallelDetails = 3;

async function inflate(bytes, size) {
    const stream = new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'));
    const data = new Uint8Array(await new Response(stream).arrayBuffer());
    if (data.length !== size) throw new Error('It has the wrong size.');
    return data;
}

// Pressed textures become GPU blocks in workers, so that the game goes on meanwhile. They start with the first one.
function openPress(limit = 3, temporary = false) {
    const workers = [], waiting = new Map();
    let next = 0, last = 0;
    function stop() {
        for (const w of workers) w.terminate();
        workers.length = 0;
    }
    return async function restore(bytes, format, source) {
        if (!workers.length) for (let i = Math.min(limit, Math.max(1, (navigator.hardwareConcurrency || 2) - 2)); i > 0; i--) {
            const worker = new Worker(new URL('./textures.js', import.meta.url), { type: 'module' });
            worker.onmessage = ({ data: { id, blocks, error } }) => {
                if (!waiting.has(id)) return;
                const { resolve, reject } = waiting.get(id);
                waiting.delete(id);
                if (error) reject(new Error(error)); else resolve(blocks);
                if (temporary && !waiting.size) stop();
            };
            worker.onerror = event => {
                for (const { reject } of waiting.values()) reject(new Error(event.message || 'The worker for textures does not start.'));
                waiting.clear();
                stop();
            };
            workers.push(worker);
        }
        return new Promise((resolve, reject) => {
            waiting.set(++last, { resolve, reject });
            workers[next++ % workers.length].postMessage({ id: last, bytes, format, source }, bytes ? [bytes.buffer] : []);
        });
    };
}

async function check(bytes, file) {
    if (!globalThis.crypto?.subtle) return;
    const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes));
    const name = Array.from(digest.subarray(0, 16), b => b.toString(16).padStart(2, '0')).join('');
    if (!file.startsWith(name + '.')) throw new Error('It is damaged.');
}

// Collect a body of a known size.
async function collect(response, size, received) {
    if (!response.ok) throw new Error(`The server answered ${response.status}.`);
    const bytes = new Uint8Array(size), reader = response.body.getReader();
    let at = 0;
    for (let part; !(part = await reader.read()).done; received?.(at)) {
        if (at + part.value.length > size) throw new Error('It has the wrong size.');
        bytes.set(part.value, at);
        at += part.value.length;
    }
    if (at !== size) throw new Error('It has the wrong size.');
    return bytes;
}

// Workers use the same byte count, hash and decompression checks as the page.
export async function readAsset(site, entry, options, received, remote) {
    const bytes = remote ? await remote : await collect(await fetch(new URL(entry.file, site), options), entry.bytes, received);
    await check(bytes, entry.file);
    return entry.gzip ? inflate(bytes, entry.size) : bytes;
}

// Many hosts limit the size of a site, so a large game can leave files with other sites. `address` names a JSON file
// that lists the files of each. Such a site has a page that reads its own files and hands them over, since its host
// may not let other sites fetch them. That page says 'mantis-store' once it listens.
function openStores(address) {
    const homes = new Map(), frames = new Map();
    const listed = (async () => {
        const response = await fetch(address, { cache: 'force-cache', credentials: 'same-origin' });
        if (!response.ok) throw new Error(`The list of stores is unavailable. The server answered ${response.status}.`);
        for (const [home, files] of Object.entries(await response.json())) for (const file of files) homes.set(file, home);
    })();
    // Every download waits for the list and reports its failure.
    listed.catch(() => {});

    function open(home) {
        const known = frames.get(home);
        if (known) return known;
        const frame = document.createElement('iframe');
        const opened = new Promise((resolve, reject) => {
            const late = setTimeout(() => reject(new Error('Its site does not answer.')), 60000);
            addEventListener('message', function hear({ source, data }) {
                if (source !== frame.contentWindow || data !== 'mantis-store') return;
                clearTimeout(late);
                removeEventListener('message', hear);
                resolve(frame.contentWindow);
            });
        });
        opened.catch(() => { frames.delete(home); frame.remove(); });
        frames.set(home, opened);
        frame.hidden = true;
        frame.src = home;
        document.body.append(frame);
        return opened;
    }

    return {
        async home(file) {
            await listed;
            return homes.get(file);
        },
        async read(home, { file, bytes }, { again, received, signal }) {
            const page = await open(home), { port1: port, port2: other } = new MessageChannel();
            return await new Promise((resolve, reject) => {
                const stop = () => { port.postMessage('stop'); reject(signal.reason); };
                port.onmessage = ({ data }) => {
                    if (data.at !== undefined) return received?.(data.at);
                    signal?.removeEventListener('abort', stop);
                    port.close();
                    if (data.error) reject(new Error(data.error)); else resolve(data.bytes);
                };
                if (signal?.aborted) return stop();
                signal?.addEventListener('abort', stop, { once: true });
                page.postMessage({ file, bytes, again }, new URL(home).origin, [other]);
            });
        }
    };
}

/**
 * Start downloading the index and the core files. `site` is the index's address and `count(file, loaded, total)`
 * receives the bytes of each core file, first with 0 loaded. `core` resolves once the game can start. `lent` is the
 * address of the list of files that other sites hold, if there are any.
 */
export function openAssets(site, count, lent) {
    const status = { files: 0, bytes: 0, ahead: 0, textures: { expected: 0, applied: 0, missed: 0 } };
    const stores = lent && openStores(lent), restore = openPress();

    // A damaged or missing download gets one more try past the cache.
    async function download(entry, name, { received, signal, priority } = {}) {
        for (let attempt = 0; ; attempt++) {
            try {
                received?.(0);
                const home = await stores?.home(entry.file);
                const remote = home && stores.read(home, entry, { again: attempt > 0, received, signal });
                const data = await readAsset(site, entry,
                    { cache: attempt ? 'reload' : 'force-cache', credentials: 'same-origin', signal, priority }, received, remote);
                status.files++;
                status.bytes += entry.bytes;
                return data;
            } catch (error) {
                if (signal?.aborted) throw error;
                if (attempt) throw new Error(`Could not load ${name}. ${error.message} Reload the page to try again.`, { cause: error });
            }
        }
    }

    // Run work on every item, a few at a time. The first failure stops the rest.
    async function each(items, limit, work) {
        let next = 0, failed = false;
        await Promise.all(Array.from({ length: Math.min(limit, items.length) }, async () => {
            while (next < items.length && !failed) {
                try { await work(items[next++]); }
                catch (error) { failed = true; throw error; }
            }
        }));
    }

    let text = '';
    const groups = new Map(), details = new Map(), loads = new Map();
    const index = (async () => {
        const response = await fetch(site, { cache: 'force-cache', credentials: 'same-origin' });
        if (!response.ok) throw new Error(`The asset index is unavailable. The server answered ${response.status}.`);
        text = await response.text();
        for (const entry of JSON.parse(text).files) {
            const name = entry.group ?? 'core';
            if (!groups.has(name)) groups.set(name, new Map());
            // Two assets with the same content share one file.
            groups.get(name).set(entry.file, entry);
            for (const encoding of entry.detail?.encodings ?? []) details.set(encoding.file, { ...encoding, path: entry.path });
        }
    })();

    // A group's bytes stay here because a game may open a file at any time, until it unloads the group.
    function load(group, received) {
        const running = loads.get(group);
        if (running) return running.done;
        const stop = new AbortController(), files = new Map();
        const started = { files, stop, done: (async () => {
            await index;
            const entries = [...groups.get(group)?.values() ?? []];
            for (const entry of entries) received(entry, 0);
            try {
                await each(entries, parallel, async entry => {
                    files.set(entry.file, await download(entry, entry.path,
                        { received: loaded => received(entry, loaded), signal: stop.signal }));
                });
            } catch (error) {
                stop.abort();
                if (loads.get(group) === started) loads.delete(group);
                throw error;
            }
        })() };
        loads.set(group, started);
        return started.done;
    }

    // Groups that the game needs soon go into the browser's cache, a few files at a time and never beside a load. The
    // scene on the screen comes first, so nothing starts before it is up and its textures are sharp.
    const wanted = [], early = new Set(), formats = new Set();
    let fetching = false;
    async function ahead() {
        if (fetching || !redraw) return;
        fetching = true;
        await index.catch(() => {});
        while (wanted.length) {
            await refining;
            const files = [];
            for (const entry of groups.get(wanted.shift())?.values() ?? []) {
                files.push(entry.file);
                const all = entry.detail?.encodings ?? [];
                // Only the encoding that this graphics card takes, once a texture has shown which one that is.
                if (all.length) files.push((all.find(e => formats.has(e.format)) ?? all[0]).file);
            }
            await each(files.filter(file => !early.has(file)), 2, async file => {
                await Promise.allSettled([refining, ...[...loads.values()].map(({ done }) => done)]);
                early.add(file);
                if (await stores?.home(file)) return;
                try {
                    const response = await fetch(new URL(file, site), { cache: 'force-cache', credentials: 'same-origin', priority: 'low' });
                    await response.arrayBuffer();
                    status.ahead++;
                } catch { early.delete(file); }
            });
        }
        fetching = false;
    }

    const core = load('core', (entry, loaded) => count(entry.file, loaded, entry.bytes));
    // The page awaits this later. A failure before that must not count as unhandled.
    core.catch(() => {});

    let game = null, redraw = null, waiting = false, turn = Promise.resolve(), refining = turn;
    const opening = new Map();
    const nextFrame = () => new Promise(resolve => document.hidden ? setTimeout(resolve, 50) : requestAnimationFrame(resolve));

    // Fetch sharper levels in the background and add one texture per frame, so uploads do not stall the picture.
    async function refine(paced, progress) {
        waiting = false;
        const list = JSON.parse(game.TextureDetails()).map(([id, file]) => ({ id, entry: details.get(file) }));
        status.textures.expected += list.length;
        for (const { entry } of list) formats.add(entry.format);
        const total = list.reduce((sum, item) => sum + item.entry.bytes, 0);
        let loaded = 0;
        // Already queued work has its own limit inside the workers. A large
        // texture must not block smaller results that are ready to upload.
        const slots = opening.size + (paced && redraw ? parallelDetails : parallel);
        await each(list, slots, async ({ id, entry }) => {
            try {
                const pending = opening.get(entry.file);
                opening.delete(entry.file);
                let data = pending && await pending;
                if (data) {
                    status.files++;
                    status.bytes += entry.bytes;
                } else {
                    data = await download(entry, entry.path, { priority: paced ? 'low' : 'auto' });
                    if (entry.pressed) data = await restore(data, entry.format);
                }
                progress?.(loaded += entry.bytes, total);
                await (turn = turn.catch(() => {}).then(async () => {
                    // Before the first draw there is no picture to interrupt.
                    // The GPU may leave animation callbacks waiting for a
                    // shader. Resume normal pacing as soon as play starts.
                    if (paced && redraw) await nextFrame();
                    game.RefineTexture(id, data, paced);
                    status.textures.applied++;
                    redraw?.();
                }));
            } catch (error) {
                // The preview stays. The game still works.
                status.textures.missed++;
                console.warn(error);
            }
        });
        return list.length;
    }
    function follow() {
        if (!redraw || waiting) return;
        waiting = true;
        // Textures of one group arrive together. Collect them.
        refining = new Promise(resolve => setTimeout(() => refine(true).catch(console.warn).then(resolve)));
    }

    return {
        core: core.then(() => text),
        status,
        /** The functions that the .NET host imports as 'assets'. */
        imports: {
            fetch(group, progress) {
                const sizes = new Map();
                return load(group, (entry, bytes) => {
                    sizes.set(entry, bytes);
                    let loaded = 0, total = 0;
                    for (const [file, n] of sizes) loaded += n, total += file.bytes;
                    if (total) progress(loaded / total);
                });
            },
            cancel: group => loads.get(group)?.stop.abort(),
            read(file) {
                for (const { files } of loads.values()) if (files.has(file)) return files.get(file);
                return null;
            },
            release(group) {
                loads.get(group)?.stop.abort();
                loads.delete(group);
            },
            ahead(group) {
                wanted.push(group);
                ahead();
            },
            added: follow
        },
        // Short jobs first. On machines with spare cores give large surfaces
        // their own queue so even a 4K road cannot delay a forest of cutouts.
        // Only a single encoding is unambiguous before device selection.
        async warm() {
            if (stores) return;
            try { await index; } catch { return; } // core reports the same failure
            const large = navigator.hardwareConcurrency >= 8 ? openPress(2, true) : restore;
            const entries = [...groups.get('core')?.values() ?? []]
                .filter(e => e.detail?.encodings.length === 1 && e.detail.encodings[0].pressed)
                .sort((a, b) => a.detail.width - b.detail.width);
            // The largest maps take longest to decode. Start them first on
            // their dedicated workers, keeping the short queue independent.
            if (large !== restore)
                entries.sort((a, b) => Number(b.detail.width >= 4096) - Number(a.detail.width >= 4096));
            for (const item of entries) {
                const entry = item.detail.encodings[0];
                const decode = item.detail.width >= 2048 ? large : restore;
                if (!opening.has(entry.file))
                    opening.set(entry.file, decode(null, entry.format, { site: site.href, entry }).catch(() => null));
            }
        },
        /** Start refining known previews alongside opening shader compilation. */
        prepare(host) {
            game = host;
            refining = refine(true).catch(console.warn);
        },
        /**
         * Load the sharper levels of all textures the game has loaded, now and later, while it runs.
         * `drawn` hears about each one, so a still picture can draw again.
         */
        follow(host, drawn) {
            game = host;
            redraw = drawn;
            follow();
            ahead();
        },
        /** Load the sharper levels at once, for a picture that must be complete. Resolves to how many there were. */
        complete(host, progress) {
            game = host;
            return refine(false, progress);
        }
    };
}
