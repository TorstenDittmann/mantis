// The watch-only page of `mantis live`. Loads before main.js, which reads window.mantisLive.
// It follows the replay, shows what changed and swaps new game code into the running page. A change that needs
// another build of the whole page replaces it at the same tick.
const build = JSON.parse(document.getElementById('mantis-live').textContent);
const hot = globalThis.claude?.hot, storage = 'mantis-live';

// Files above a host's size limit arrive in parts. Hand them to the runtime as one response.
const whole = globalThis.fetch;
const parts = new Map(Object.entries(build.parts ?? {})
    .map(([path, info]) => [new URL(path, document.baseURI).href, info]));
if (parts.size) globalThis.fetch = (input, options) => {
    const url = new URL(input instanceof Request ? input.url : input, document.baseURI).href;
    const info = parts.get(url);
    if (!info) return whole(input, options);
    let index = 0, reader = null;
    const body = new ReadableStream({
        async pull(out) {
            for (;;) {
                if (!reader) {
                    if (index === info.count) return out.close();
                    const response = await whole(`${url}.${index++}.bin`, { cache: options?.cache, signal: options?.signal });
                    if (!response.ok) throw new Error(`Could not load part ${index} of ${info.count}.`);
                    reader = response.body.getReader();
                }
                const { done, value } = await reader.read();
                if (!done) return out.enqueue(value);
                reader = null;
            }
        },
        cancel(reason) { return reader?.cancel(reason); }
    });
    return Promise.resolve(new Response(body, { headers: { 'Content-Length': info.bytes, 'Content-Type': 'application/octet-stream' } }));
};

// A host that replaces the page hands the state over itself. Elsewhere it waits in this tab's storage.
function stored() {
    try { return JSON.parse(sessionStorage.getItem(storage)); } catch { return null; }
}
const resume = new Promise(resolve => {
    if (!hot?.ready) return resolve(hot?.data ?? stored() ?? {});
    hot.ready(data => resolve(data ?? stored() ?? {}));
    setTimeout(() => resolve(stored() ?? {}), 2000);
}).then(data => {
    const number = (value, fallback) => Number.isFinite(value) ? value : fallback;
    return { tick: Math.max(0, Math.trunc(number(data.tick, 0))), yaw: number(data.yaw, 0), flat: data.flat === true, paused: data.paused === true };
});

let kept = {};
resume.then(data => { kept = data; });
const live = window.mantisLive = {
    resume,
    // The newest change since this page was built, or null. main.js starts with it and then sets swap.
    update: null,
    started,
    swap: null,
    // main.js replaces this once the game runs. A build that fails to start keeps the last good moment.
    state: () => kept
};
function keep() {
    const state = live.state();
    try { sessionStorage.setItem(storage, JSON.stringify(state)); } catch { }
    return state;
}
hot?.snapshot?.(keep);
addEventListener('pagehide', keep);

const style = document.createElement('style');
style.textContent = `
#live { position: fixed; z-index: 20; left: 12px; top: 72px; max-width: min(360px, calc(100vw - 24px)); color: #fff;
    background: #0b1032e6; border: 1px solid #ffffff30; border-radius: 8px; font: 14px/1.4 system-ui, sans-serif; }
#live summary { padding: 8px 12px; cursor: pointer; }
#live div { padding: 0 12px 10px; max-height: 40vh; overflow: auto; }
#live p, #live ul { margin: 0 0 6px; }
#live ul { padding-left: 18px; }
#live pre { margin: 0; white-space: pre-wrap; overflow-wrap: anywhere; font: 12px/1.4 ui-monospace, monospace; }
#live[data-status=failed] { border-color: #ff8a80; }`;
document.head.append(style);
const panel = document.createElement('details'), summary = document.createElement('summary'), body = document.createElement('div');
panel.id = 'live';
panel.open = true;
summary.setAttribute('role', 'status');
panel.append(summary, body);
document.body.append(panel);

function line(tag, text) {
    const element = document.createElement(tag);
    element.textContent = text;
    return element;
}
// What the panel names: the build of this page, or the change that runs now.
let shown = build;
function show(status = 'ready', error = null) {
    panel.dataset.status = status;
    const time = shown.builtAt && new Date(shown.builtAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    const now = shown.revision ? `Build ${shown.revision}, ${time}` : 'No build yet';
    summary.textContent = status === 'failed' ? `${now}. The newest change does not work.`
        : status === 'building' ? `${now}. Building${shown.revision ? ' a change' : ''}…`
        : status === 'offline' ? `${now}. mantis live has stopped.` : now;
    body.replaceChildren();
    if (error) body.append(line('pre', error));
    else {
        if (shown.note) body.append(line('p', shown.note));
        if (shown.edited?.length) {
            const list = document.createElement('ul');
            for (const file of shown.edited) list.append(line('li', file));
            if (shown.more) list.append(line('li', `and ${shown.more} more`));
            body.append(line('p', 'Changed files'), list);
        }
    }
    body.hidden = !body.childElementCount;
}
show();

// Swaps run one at a time. `tried` is the newest revision this page has handled, `assets` the newest asset set it uses.
let tried = build.revision, assets = build.assets ?? 0, broken = false, problem = null;
function started(update, error) {
    tried = update.revision;
    if (error) return failed(error);
    shown = update;
    assets = update.assets;
    show();
}
function failed(error) {
    console.error(error);
    problem = error.message ?? String(error);
    show('failed', problem);
}
// The page that hosts the game can refuse to load itself again. Then say what to do.
function reload() {
    keep();
    if (build.watch) location.reload();
    else failed(new Error('Reload the page to see the newest change.'));
}
async function swap(update) {
    tried = update.revision;
    problem = null;
    // A game that stopped with an error cannot hand over. The next page starts with the newest code.
    if (broken) return reload();
    try {
        if (!await live.swap({ code: update.code, assets: update.assets !== assets })) return reload();
        shown = update;
        assets = update.assets;
        show();
    } catch (error) {
        failed(error);
    }
}
addEventListener('error', event => {
    if (!live.swap || !event.error) return;
    broken = true;
    failed(event.error);
});

if (build.watch) {
    // The local server answers live.json with the newest revision and serves its code.
    const status = async () => (await whole('./live.json', { cache: 'no-store' })).json();
    const download = async state => {
        const response = await whole(`./code/${state.revision}`, { cache: 'no-store' });
        return response.ok ? { ...state, code: new Uint8Array(await response.arrayBuffer()) } : null;
    };
    const same = state => state.session === build.session && state.base === build.revision;
    const ours = state => same(state) && state.revision > tried;
    live.update = status().then(state => ours(state) ? download(state) : null).catch(() => null);
    let last = '';
    const poll = async () => {
        let state;
        try { state = await status(); }
        catch { state = { status: 'offline' }; }
        if (state.status !== 'offline' && !same(state)) return reload();
        // While the first game still starts, main.js takes the update. Ask again afterwards.
        if (live.swap && ours(state)) {
            const update = await download(state).catch(() => null);
            if (update) await swap(update);
            last = '';
        }
        const key = JSON.stringify([state.status, state.error, problem]);
        if (key !== last) show(problem && state.status === 'ready' ? 'failed' : state.status, state.error ?? problem);
        last = key;
        setTimeout(poll, 250);
    };
    poll();
} else if (globalThis.claude?.use) {
    // A hosted page listens to the document that the agent writes after `mantis live --out DIR --update FILE`.
    let waiting = null, busy = false, arrived;
    const first = new Promise(resolve => { arrived = resolve; });
    // The game does not wait for a slow or missing store. A late change is swapped in instead.
    live.update = Promise.race([first, new Promise(resolve => setTimeout(resolve, 3000, null))]).then(() => {
        const update = waiting;
        waiting = null;
        return update;
    });
    const decode = async data => ({
        ...data,
        code: new Uint8Array(await new Response(new Blob([Uint8Array.from(atob(data.code), c => c.charCodeAt(0))]).stream()
            .pipeThrough(new DecompressionStream('gzip'))).arrayBuffer())
    });
    const next = async () => {
        if (busy) return;
        busy = true;
        while (live.swap && waiting) {
            const update = waiting;
            waiting = null;
            if (update.revision > tried) await swap(update);
        }
        busy = false;
        if (waiting) setTimeout(next, 250);
    };
    claude.use('db').then(db => {
        if (!db) return arrived();
        db.doc('live/current').onSnapshot(async snapshot => {
            const data = snapshot.exists ? snapshot.data() : null;
            try {
                if (data?.base === build.revision && data.revision > Math.max(tried, waiting?.revision ?? 0)) {
                    waiting = await decode(data);
                    next();
                }
            } catch (error) { failed(error); }
            if (data || !snapshot.metadata.fromCache) arrived();
        }, () => arrived());
    }, () => arrived());
}
