// The watch-only page of `mantis live`. Loads before main.js, which reads window.mantisLive.
// It follows the replay, shows what changed and brings the next build to the same tick.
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
function show(status = 'ready', error = null) {
    panel.dataset.status = status;
    const time = build.builtAt && new Date(build.builtAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    const now = build.revision ? `Build ${build.revision}, ${time}` : 'No build yet';
    summary.textContent = status === 'failed' ? `${now}. The newest change does not build.`
        : status === 'building' ? `${now}. Building${build.revision ? ' a change' : ''}…`
        : status === 'offline' ? `${now}. mantis live has stopped.` : now;
    body.replaceChildren();
    if (error) body.append(line('pre', error));
    else {
        if (build.note) body.append(line('p', build.note));
        if (build.edited?.length) {
            const list = document.createElement('ul');
            for (const file of build.edited) list.append(line('li', file));
            if (build.more) list.append(line('li', `and ${build.more} more`));
            body.append(line('p', 'Changed files'), list);
        }
    }
    body.hidden = !body.childElementCount;
}
show();

// Only the local server answers live.json. A hosted page is replaced by its host.
if (build.watch) {
    let last = '';
    const poll = async () => {
        let state;
        try { state = await (await whole('./live.json', { cache: 'no-store' })).json(); }
        catch { state = { revision: build.revision, status: 'offline' }; }
        if (state.revision !== build.revision && state.status !== 'offline') {
            keep();
            return location.reload();
        }
        const key = JSON.stringify(state);
        if (key !== last) show(state.status, state.error);
        last = key;
        setTimeout(poll, 500);
    };
    poll();
}
