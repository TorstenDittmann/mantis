import { $, player, quiet, start as started } from './page.js';

const canvas = $('canvas'), notice = $('#notice'), seek = $('#seek');
// A link to a player's page always opens the game itself.
const url = new URL(player ? location.pathname : location.href, location.origin), params = url.searchParams;
const inputs = ['none', 'north', 'east', 'south', 'west', 'use'];
// Set by live.js on a `mantis live` page, which follows the replay and hands its tick to the next build.
const live = window.mantisLive;
const capturing = params.get('capture') === '1';
// An invitation to an online room, as #join=wss%3A%2F%2F... Browsers never send this part of the address to a server.
const invitation = new URLSearchParams(location.hash.slice(1)).get('join') ?? '';

// What a game let go of once it was on the graphics device cannot go to a new one. Saves stay in the browser, so begin again and
// go on from there. Twice in a minute is no accident, and neither is a device that was given up. Then the player should see
// what is wrong.
function begunAgain() {
    try {
        const now = Date.now();
        if (!window.mantisRenderer?.restores || window.mantisRenderer.gone || now - Number(sessionStorage.getItem('mantis.restart')) < 60000) return false;
        sessionStorage.setItem('mantis.restart', String(now));
    } catch { return false; }
    location.reload();
    return true;
}

function fail(error) {
    console.error(error);
    if (begunAgain()) return;
    $('.camera').hidden = $('footer').hidden = true;
    notice.removeAttribute('aria-label');
    notice.textContent = error.message;
    notice.classList.add('error');
    notice.hidden = false;
}

function number(name, fallback, min, max, integer = true) {
    if (!params.has(name)) return fallback;
    const n = Number(params.get(name));
    if (!Number.isFinite(n) || n < min || n > max || (integer && !Number.isInteger(n)))
        throw new Error(`Invalid ${name} in the preview link.`);
    return n;
}

async function readTrace() {
    if (!params.has('trace')) return null;

    // Review exports pin traces beside the play directory by content hash.
    const path = params.get('trace');
    if (!/^\.\.\/[0-9a-f]{64}\.json$/.test(path))
        throw new Error('Expected a local review trace.');
    const response = await fetch(path, { mode: 'same-origin', redirect: 'error' });
    if (!response.ok) throw new Error('The pinned replay is unavailable.');
    const text = await response.text();
    if (!text) throw new Error('The pinned replay is empty.');
    return text;
}

// Films have no player controls. A pinned tick renders once, at full quality.
// During playback on hardware the canvas keeps its size and the renderer's dynamic resolution
// follows the frame budget. A software renderer still steps the canvas size with the display's
// recent frame cadence. Neither changes the 60 Hz simulation or the camera's field of view.
// A playing film draws every display refresh, blending between ticks.
async function cinematic(game, anchor, paused, yaw, renderer) {
    document.body.className = 'cinematic';
    canvas.removeAttribute('tabindex');
    canvas.setAttribute('aria-label', game.Title());
    let tick = anchor ? game.Seek(anchor) : 0;
    if (tick !== anchor && !live) throw new Error(`Film ended at tick ${tick}, before requested tick ${anchor}.`);
    if (live) live.state = () => ({ tick, yaw });
    const widths = [768, 960, 1280, 1600, 1920];
    let level = renderer.software && !paused ? 0 : widths.length - 1;
    let previous = 0, remainder = 0, elapsed = 0, frames = 0;

    function resize() {
        const w = Math.max(canvas.clientWidth, 1), h = Math.max(canvas.clientHeight, 1);
        const scale = Math.min(devicePixelRatio, widths[level] / Math.max(w, h));
        const width = Math.max(1, Math.round(w * scale)), height = Math.max(1, Math.round(h * scale));
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }
        return w / h;
    }

    function draw() {
        game.Draw(true, resize(), yaw, paused ? 1 : remainder);
        renderer.drawn();
        document.body.dataset.tick = tick;
    }

    function frame(time) {
        // Hold the film on its last picture while the next one's shaders compile.
        if (renderer.compiling) {
            previous = 0;
            requestAnimationFrame(frame);
            return;
        }
        // Slow software rendering may present just a few frames per second.
        // Advance every intervening tick, bounding catch-up after a tab sleeps.
        const delta = previous ? Math.min(2000, time - previous) : 0;
        previous = time;
        elapsed += delta;
        frames++;
        if (elapsed >= 1000 && renderer.software) {
            const average = elapsed / frames;
            if (average > 26) level = Math.max(0, level - (average > 65 ? 2 : 1));
            else if (average < 19) level = Math.min(widths.length - 1, level + 1);
            elapsed = frames = 0;
        }
        remainder += delta * .06;
        const steps = Math.floor(remainder);
        if (steps) {
            remainder -= steps;
            tick = game.Animate(steps);
        }
        // Skip a draw while the device is behind. The simulation keeps its pace.
        if (!renderer.behind) draw();
        else game.TraceSkippedDraw?.();
        requestAnimationFrame(frame);
    }

    // Drag to orbit, scroll or pinch to zoom, double-click or C to return to the film's camera.
    // A playing film redraws every refresh anyway. A paused one draws once per gesture.
    if (game.Orbits?.()) {
        canvas.style.touchAction = 'none';
        canvas.style.cursor = 'grab';
        const turn = (x, y, steps, reset) => {
            game.Orbit(x, y, steps, reset);
            // While a film plays, the next frame draws the latest camera.
            if (paused) renderer.settle(draw).catch(fail);
        };
        const pointers = new Map();
        let spread = 0;
        canvas.addEventListener('pointerdown', e => {
            pointers.set(e.pointerId, [e.clientX, e.clientY]);
            canvas.setPointerCapture(e.pointerId);
            canvas.style.cursor = 'grabbing';
        });
        canvas.addEventListener('pointermove', e => {
            const last = pointers.get(e.pointerId);
            if (!last) return;
            const [x, y] = [e.clientX, e.clientY];
            pointers.set(e.pointerId, [x, y]);
            if (pointers.size === 1) turn(x - last[0], y - last[1], 0, false);
            else if (pointers.size === 2) {
                const [a, b] = [...pointers.values()];
                const now = Math.hypot(a[0] - b[0], a[1] - b[1]);
                if (spread) turn(0, 0, (now - spread) / 40, false);
                spread = now;
            }
        });
        const release = e => {
            pointers.delete(e.pointerId);
            spread = 0;
            if (!pointers.size) canvas.style.cursor = 'grab';
        };
        canvas.addEventListener('pointerup', release);
        canvas.addEventListener('pointercancel', release);
        canvas.addEventListener('wheel', e => {
            e.preventDefault();
            const lines = e.deltaMode === 1 ? e.deltaY / 3 : e.deltaMode === 2 ? e.deltaY * 3 : e.deltaY / 100;
            turn(0, 0, -lines, false);
        }, { passive: false });
        canvas.addEventListener('dblclick', () => turn(0, 0, 0, true));
        window.addEventListener('keydown', e => {
            if (e.key.toLowerCase() === 'c' && !e.ctrlKey && !e.metaKey && !e.altKey) turn(0, 0, 0, true);
        });
    }
    await present(game, renderer, resize, draw, paused || capturing, () => {
        // A film that plays draws again anyway.
        if (paused) renderer.settle(draw).catch(fail);
    });
    if (live && game.LoadUpdate) live.swap = swapper(game, renderer, live.state, now => {
        tick = now;
        // The old picture stays up while shaders that only the new game uses compile.
        dirty = renderer.held;
    });
    notice.hidden = true;
    if (paused) window.addEventListener('resize', () => renderer.settle(draw).catch(fail));
    else requestAnimationFrame(frame);
}

// Optional one-shot player for a same-origin cinema page. The page owns the audio
// context so its first click can unlock sound even while WebAssembly is loading.
async function premiere(game, runtime, renderer, last) {
    document.body.className = 'cinematic';
    canvas.setAttribute('aria-label', game.Title());
    canvas.removeAttribute('tabindex');
    const sounds = setupAudio(runtime, game, true);
    let tick = 0, fraction = 0, previous, pending, playing = false, ended = false;
    const samples = [];
    let lastDraw;
    function draw() {
        const w = Math.max(canvas.clientWidth, 1), h = Math.max(canvas.clientHeight, 1);
        const scale = Math.min(devicePixelRatio, 1920 / w, 1080 / h);
        const width = Math.max(1, Math.round(w * scale)), height = Math.max(1, Math.round(h * scale));
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }
        game.Draw(true, w / h, 0, game.Completed() ? 1 : fraction);
        renderer.drawn();
        document.body.dataset.tick = tick;
    }
    function frame(time) {
        try {
            if (!playing || document.hidden) return;
            fraction += previous === undefined ? 0 : Math.max(0, time - previous) * .06;
            previous = time;
            const steps = Math.floor(fraction);
            fraction -= steps;
            if (steps > 0 && !game.Completed()) tick = game.Advance(Math.min(steps, last - tick), -1);
            // Triple buffer on hardware so a late queue callback needn't cost a refresh.
            // Slow software adapters still complete one frame before the next.
            if (!renderer.compiling && renderer.inFlight < (renderer.software ? 1 : 3)) {
                draw();
                // The last picture stays up while this one's shaders compile. The clock and the sound carry on.
                if (renderer.held) {
                    pending = requestAnimationFrame(frame);
                    return;
                }
                const now = performance.now();
                const interval = lastDraw === undefined ? 0 : now - lastDraw;
                samples.push([tick, interval, game.PlaybackScale(interval)]);
                lastDraw = now;
                if (game.Completed() || tick >= last) {
                    playing = false;
                    ended = true;
                    sounds?.stop();
                    awaitEnd();
                    return;
                }
            }
            pending = requestAnimationFrame(frame);
        } catch (error) {
            playing = false;
            sounds?.stop();
            parent.postMessage('film-error', location.origin);
            fail(error);
        }
    }
    async function awaitEnd() {
        await renderer.idle();
        requestAnimationFrame(() => parent.postMessage('film-ended', location.origin));
    }
    function sync() {
        cancelAnimationFrame(pending);
        lastDraw = undefined;
        previous = undefined;
        if (playing && !document.hidden) pending = requestAnimationFrame(frame);
    }
    document.addEventListener('visibilitychange', sync);
    // Compile the variants used in the action and the first moving frames with the
    // poster up. Advance normally so the mixer and history also run. Audio is detached.
    for (const sample of [Math.floor(last * .61), Math.floor(last * .8), 0]) {
        tick = game.Seek(sample);
        await renderer.settle(draw, shaders);
        await renderer.idle();
    }
    for (let i = 0; i < Math.min(12, last); i++) {
        await new Promise(requestAnimationFrame);
        tick = game.Advance(1, -1);
        await renderer.settle(draw, shaders);
        await renderer.idle();
    }
    tick = game.Seek(0);
    await renderer.settle(draw, shaders);
    await renderer.idle();
    assets?.follow(game, () => {});
    notice.hidden = true;
    window.mantisFilm = {
        get tick() { return tick; },
        snapshot: () => JSON.parse(game.Snapshot()),
        report: () => ({ samples: samples.slice(), width: canvas.width, height: canvas.height,
            adapter: renderer.adapter, software: renderer.software, browser: navigator.userAgent }),
        audio: context => sounds?.attach(context),
        pause() { playing = false; sync(); },
        play() {
            if (playing) return;
            if (ended) {
                sounds?.stop();
                tick = game.Seek(0);
                samples.length = 0;
                fraction = 0;
                ended = false;
            }
            playing = true;
            sync();
        },
    };
    parent.postMessage('film-ready', location.origin);
}

// Plays blocks posted from the main thread. Keep at most half a second queued.
const mixProcessor = `
// Opt in for continuous beds such as engine and road noise. Keep the last
// 44 ms on the audio thread. Bridge a short empty queue without delaying
// normal playback, then fade out rather than replaying a stale mix forever.
class MixTail {
    constructor() {
        this.size = Math.round(sampleRate * .044);
        this.left = new Float32Array(this.size);
        this.right = new Float32Array(this.size);
        this.join = Math.round(sampleRate * .003);
        // A busy browser can leave the queue empty for nearly 300 ms
        // when changing stages. Extend the fade only on the worklet thread,
        // keeping the normal queue lead (and the input response) unchanged.
        this.limit = Math.round(sampleRate * .34);
        this.covered = 0;
        this.reset();
    }
    reset() {
        this.at = this.valid = this.gap = this.blend = 0;
    }
    process(left, right, short) {
        const live = left.length - short;
        for (let i = 0; i < left.length; i++) {
            const p = this.at;
            let l = left[i], r = right[i];
            if (i >= live) {
                if (this.valid < this.size || this.gap >= this.limit) continue;
                if (!this.gap) {
                    const last = p ? p - 1 : this.size - 1;
                    this.fromL = this.left[last];
                    this.fromR = this.right[last];
                }
                // Smooth the splice once. Writing it back keeps the next
                // wrap continuous, including when a gap spans many quanta.
                const t = Math.min(1, this.gap / this.join);
                l = this.fromL + (this.left[p] - this.fromL) * t;
                r = this.fromR + (this.right[p] - this.fromR) * t;
                const gain = Math.min(1, (this.limit - this.gap) / (this.limit - this.size));
                left[i] = l * gain;
                right[i] = r * gain;
                this.gap++;
                this.covered++;
                this.blend = this.join;
            } else if (this.blend) {
                const f = this.blend-- / this.join;
                const gain = Math.min(1, (this.limit - this.gap) / (this.limit - this.size));
                left[i] = l = l * (1 - f) + this.left[p] * gain * f;
                right[i] = r = r * (1 - f) + this.right[p] * gain * f;
                if (!this.blend) this.gap = 0;
            }
            this.left[p] = l;
            this.right[p] = r;
            if (this.valid < this.size) this.valid++;
            this.at = p + 1 === this.size ? 0 : p + 1;
        }
    }
}
class MantisMix extends AudioWorkletProcessor {
    constructor(options) {
        super();
        this.tail = options?.processorOptions?.tail ? new MixTail() : null;
        this.queue = [];
        this.offset = 0;
        this.queued = 0;
        // An underrun is a run of quanta that found the queue empty after blocks had arrived.
        this.primed = false;
        this.starving = false;
        this.underruns = 0;
        this.starved = 0;
        this.reported = 0;
        this.port.onmessage = ({ data }) => {
            if (data === 'flush') {
                this.queue = []; this.offset = 0; this.queued = 0;
                this.primed = this.starving = false;
                this.tail?.reset();
                return;
            }
            this.primed = true;
            this.queue.push(data);
            this.queued += data.length / 2;
            while (this.queued > sampleRate / 2 && this.queue.length > 1) {
                this.queued -= (this.queue.shift().length - this.offset) / 2;
                this.offset = 0;
            }
        };
    }
    process(inputs, outputs) {
        const [left, right] = outputs[0];
        let short = 0;
        for (let i = 0; i < left.length; i++) {
            const block = this.queue[0];
            if (!block) { left[i] = right[i] = 0; short++; continue; }
            left[i] = block[this.offset];
            right[i] = block[this.offset + 1];
            this.offset += 2;
            this.queued--;
            if (this.offset >= block.length) { this.queue.shift(); this.offset = 0; }
        }
        if (this.primed && this.tail) this.tail.process(left, right, short);
        if (short && this.primed) {
            if (!this.starving) this.underruns++;
            this.starved += short;
        }
        this.starving = short > 0 && this.primed;
        // Report at most ten times a second, and only after something changed.
        if (this.starved !== this.reported && currentFrame - (this.sentAt ?? -sampleRate) >= sampleRate / 10) {
            this.reported = this.starved;
            this.sentAt = currentFrame;
            this.port.postMessage({ underruns: this.underruns, starved: this.starved, covered: this.tail?.covered ?? 0 });
        }
        return true;
    }
}
registerProcessor('mantis-mix', MantisMix);
`;

function setupAudio(runtime, game, external = false) {
    const button = $('#mute');
    // Mix in at most 8192 frames per call. Each underrun the worklet
    // reports adds 40 ms of lead, up to 240 ms, so a page that keeps stalling trades latency for continuity.
    const tail = !external && !!document.querySelector('canvas[data-audio-tail]');
    // Opt in only for games whose rumble events announce expensive collisions.
    // Leave room for a 110 ms scenery build and a few worklet quanta.
    // A menu change or panel rebuild gets a separate temporary reserve.
    const impacts = tail && !!document.querySelector('canvas[data-impact-audio]');
    const trace = params.has('audiotrace'), lead = { min: impacts ? .128 : .08, max: .24, step: .04 };
    let context, node, open = false, muted = false, resuming = false, sent = 0, pump = 0, ahead = lead.min;
    let reserveUntil = 0, reserves = 0, inputPending = false, recoverAt = 0;
    const health = { underruns: 0, starvedFrames: 0, coveredFrames: 0, resyncs: 0 };

    function audible() {
        return open && context.state === 'running' && !muted && !document.hidden;
    }
    function targetLead() {
        return reserveUntil && context.currentTime < reserveUntil ? Math.max(ahead, .168) : ahead;
    }
    function reserveInput(event) {
        // A pointer press can select a stage before the click arrives. Only
        // arm the refill here. Mix the new sounds after the next Advance.
        if (event.isTrusted && audible()) inputPending = true;
    }
    function impact() {
        // Called from Advance after the mixer receives the hit. Wait until
        // Advance returns to mix it, even for keyboard players with no pad.
        if (!audible()) return;
        reserveUntil = context.currentTime + .85;
        reserves++;
    }
    function resetQueue() {
        sent = reserveUntil = 0;
        inputPending = false;
        if (impacts) ahead = lead.min;
    }
    function sync() {
        if (!open) return;
        const on = audible();
        game.AudioEnable(on);
        if (!on) {
            node.port.postMessage('flush');
            resetQueue();
        }
    }
    function stop() {
        if (!open) return;
        game.AudioStop();
        node.port.postMessage('flush');
        resetQueue();
    }
    function disable() {
        button.hidden = true;
        muted = true;
        sync();
    }
    function setMuted(value, blocked = false) {
        muted = value;
        button.setAttribute('aria-pressed', muted);
        button.title = blocked ? 'Sound blocked. Retry sound (M)' : muted ? 'Unmute sound (M)' : 'Mute sound (M)';
        button.setAttribute('aria-label', blocked ? 'Retry sound' : 'Mute sound');
        $('#mute use').setAttribute('href', muted ? '#silent' : '#speaker');
        sync();
    }
    function mix() {
        if (!audible()) return;
        const rate = context.sampleRate, now = context.currentTime * rate;
        // Don't let a single expensive menu frame add permanent latency to
        // a long drive. Drain one step per five seconds of stable playback.
        if (impacts && ahead > lead.min && context.currentTime >= recoverAt) {
            ahead = Math.max(lead.min, ahead - lead.step);
            recoverAt = context.currentTime + 5;
        }
        // After a stall the queue has drained. Start again from the clock rather than fall behind.
        if (sent < now) {
            if (sent > 0) health.resyncs++;
            sent = now;
        }
        let wanted = Math.floor(now + targetLead() * rate - sent);
        while (wanted >= 128) {
            const frames = Math.min(wanted, 8192), at = game.AudioMix(frames) >>> 2;
            const block = runtime.localHeapViewF32().slice(at, at + 2 * frames);
            node.port.postMessage(block, [block.buffer]);
            sent += frames;
            wanted -= frames;
        }
    }
    // A timer that becomes due inside a long draw cannot feed the worklet.
    // After advancing the game, top up an aging queue before encoding GPU
    // commands. Let the temporary reserve drain without dropping samples.
    function beforeDraw() {
        if (!audible()) return;
        if (inputPending) {
            inputPending = false;
            reserveUntil = Math.max(reserveUntil, context.currentTime + .05);
        }
        // Refill even a slightly aged queue on the opt-in path. mix() skips
        // the crossing to WASM if fewer than 128 samples are needed.
        if (impacts || sent / context.sampleRate - context.currentTime < targetLead() - .012) mix();
    }
    async function connect(next) {
        open = false;
        context = next;
        resetQueue();
        context.addEventListener('statechange', sync);
        const url = URL.createObjectURL(new Blob([mixProcessor], { type: 'text/javascript' }));
        try { await context.audioWorklet.addModule(url); } finally { URL.revokeObjectURL(url); }
        node = new AudioWorkletNode(context, 'mantis-mix', { numberOfInputs: 0, outputChannelCount: [2],
            processorOptions: { tail } });
        // A new context brings a new worklet whose counts start again from zero.
        const base = { ...health };
        node.port.onmessage = ({ data }) => {
            if (base.underruns + data.underruns > health.underruns) {
                ahead = Math.min(lead.max, ahead + lead.step);
                recoverAt = context.currentTime + 5;
            }
            health.underruns = base.underruns + data.underruns;
            health.starvedFrames = base.starvedFrames + data.starved;
            health.coveredFrames = base.coveredFrames + data.covered;
        };
        node.connect(context.destination);
        game.AudioOpen(context.sampleRate, trace);
        open = true;
        clearInterval(pump);
        pump = setInterval(mix, 20);
    }
    async function unlock(event) {
        if (!event.isTrusted || muted || resuming || button.hidden) return;
        try {
            if (!context || context.state === 'closed') {
                resuming = true;
                await connect(new AudioContext({ latencyHint: 'interactive' }));
            }
            // Some embedded browsers keep this promise pending until activation.
            // One attempt is enough. Never queue sounds against a stopped clock.
            if (context.state !== 'running') {
                resuming = true;
                await context.resume();
            }
            sync();
        } catch (error) {
            if (error?.name === 'NotAllowedError' || error?.name === 'SecurityError') {
                if (!muted) setMuted(true, true);
            } else disable();
        } finally { resuming = false; }
    }
    // Tests read the mixer's counters and, with ?audiotrace, its commands.
    // Underruns count the times the worklet ran dry while playing, and lead is the current mix-ahead in seconds.
    window.mantisAudio = () => open ? { ...JSON.parse(game.AudioStatus()), ...health, lead: targetLead(),
        ...(impacts ? { reserves } : {}) } : null;
    if (typeof AudioContext !== 'function' || typeof AudioWorkletNode !== 'function') return null;

    if (external) {
        // The premiere owns the context and unlocks it during the viewer's click.
        // Keep one worklet across mute, pause and replay. Late module loads must
        // respect a mute or tab switch that happened while loading.
        document.addEventListener('visibilitychange', sync);
        return {
            stop,
            async attach(next) {
                muted = !next;
                if (muted || resuming || (open && context === next)) return sync();
                resuming = true;
                try {
                    await connect(next);
                    sync();
                } catch (error) {
                    muted = true;
                    console.warn('Film sound unavailable', error);
                } finally { resuming = false; }
            },
        };
    }

    function toggle(event) {
        setMuted(!muted);
        if (!muted) unlock(event);
    }
    button.hidden = false;
    button.onclick = toggle;
    if (impacts) document.addEventListener('pointerdown', reserveInput);
    document.addEventListener('click', event => {
        if (!button.contains(event.target)) unlock(event);
    });
    document.addEventListener('keydown', event => {
        if (button.hidden || event.repeat || event.altKey || event.metaKey || event.ctrlKey) return;
        if (event.code === 'KeyM') toggle(event);
        else {
            if (impacts) reserveInput(event);
            unlock(event);
        }
    });
    document.addEventListener('visibilitychange', sync);
    // Loops follow the ticks. Silence them while playback holds, and the next tick restarts them.
    return { stop, beforeDraw: tail ? beforeDraw : null, impact: impacts ? impact : null,
        hold: () => { if (open) game.AudioHold(); } };
}

// Safari stops a page that changes its address more than 100 times in 30 seconds, as while someone drags the seek bar.
// Write at once most of the time, and every .6 s after 40 changes.
function addressWriter() {
    const times = [];
    let next = '', waiting = false;
    function write() {
        waiting = false;
        times.push(performance.now());
        history.replaceState(null, '', next);
    }
    return address => {
        next = String(address);
        while (times.length && performance.now() - times[0] > 30000) times.shift();
        if (waiting) return;
        if (times.length < 40) return write();
        waiting = true;
        setTimeout(write, 600);
    };
}
const writeAddress = player ? () => {} : addressWriter();

// Gamepad input does not count as activity, so the screen would dim in the middle of a game. The browser lets go of the
// lock when the page is hidden, and may refuse one, as on a low battery.
function screenKeeper() {
    let wanted = false, lock = null, asking = false;
    async function sync() {
        if (asking || !navigator.wakeLock) return;
        asking = true;
        try {
            while (wanted && !document.hidden && (!lock || lock.released)) lock = await navigator.wakeLock.request('screen');
            if (!wanted && lock) {
                await lock.release();
                lock = null;
            }
        } catch { /* The game plays on without it. */ } finally { asking = false; }
    }
    document.addEventListener('visibilitychange', sync);
    return on => {
        if (on === wanted) return;
        wanted = on;
        sync();
    };
}

// The loading notice shows downloaded megabytes against a known total, and shimmers while the total is unknown.
// Tenths of a megabyte until the scale reaches 10 MB, then whole megabytes.
const megabytes = (bytes, scale = bytes) => (bytes / 1048576).toFixed(scale < 10485760 ? 1 : 0);
function progress(text, loaded = 0, total = 0) {
    if (notice.classList.contains('error')) return;
    const bar = $('.loader');
    // A compressed response can report fewer bytes than its body holds. Count those without a total.
    if (total > 0 && loaded <= total) {
        text = `${text} ${megabytes(loaded, total)} of ${megabytes(total)} MB`;
        bar.style.setProperty('--share', loaded / total);
        bar.setAttribute('aria-valuenow', Math.round(loaded / total * 100));
        bar.setAttribute('aria-valuetext', text);
    } else {
        if (loaded > 0) text = `${text} ${megabytes(loaded)} MB`;
        bar.removeAttribute('aria-valuenow');
        bar.removeAttribute('aria-valuetext');
    }
    $('#loaded').textContent = text;
}

// Shaders compile in the background before the first frame shows.
const shaders = (done, total) => progress(`Preparing shaders ${done} of ${total}`);

// Bytes of everything the page needs before it can start, across the runtime and the assets. The bar waits until
// each part has named its files, so it never moves backwards.
const downloads = {
    parts: new Map(), unknown: 0, queued: false,
    set(name, loaded, total) {
        this.parts.set(name, { loaded: Math.min(loaded, total), total });
        if (this.queued) return;
        this.queued = true;
        requestAnimationFrame(() => this.report());
    },
    report() {
        this.queued = false;
        if (this.unknown) return;
        let loaded = 0, total = 0;
        for (const part of this.parts.values()) loaded += part.loaded, total += part.total;
        if (loaded >= total) progress('Starting');
        else progress('Loading', loaded, total);
    }
};

// Exports with separate assets name their index in the page. Their files download beside the runtime.
const site = $('meta[name=mantis-assets]')?.content;
const stores = $('meta[name=mantis-stores]')?.content;
// Exports name the runtime's own module too. Ask for this largest file at once, not after the scripts that lead to it.
const first = $('meta[name=mantis-runtime]')?.content;
const early = first && fetch(new URL('./_framework/' + first, import.meta.url), { cache: 'force-cache', credentials: 'same-origin' });
// The runtime asks for it again if this fails.
early?.catch(() => {});
let assets = null;

// Upload and compile what the game says it will show, so its first appearance does not stall play.
async function prepareLooks(game, resize, renderer, streamTextures) {
    resize();
    const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
    // Browsers hold the timers of a hidden page back to one a second. A message is not, so a game also gets ready
    // while the player looks at another tab.
    const turn = () => !document.hidden ? pause(0) : new Promise(resolve => {
        const { port1, port2 } = new MessageChannel();
        port1.onmessage = () => { port1.close(); resolve(); };
        port2.postMessage(null);
    });
    let total = 0, left;
    // What the game builds itself. Fast steps share a turn of the page.
    for (let done, last = -1, shown = performance.now(); (done = game.LoadStep?.() ?? -1) >= 0; last = done) {
        // A game that reports the same share again may be waiting for a download. Downloads only arrive while a timer
        // runs, because the page continues after yield() before it does anything else.
        const waits = done === last;
        if (performance.now() - shown < (waits ? 5 : 50)) continue;
        progress(`${$('#loaded').dataset.preparing ?? 'Building'} ${Math.round(done * 100)}%`);
        // A timer waits at least 4 ms each time.
        await (waits ? pause(0) : globalThis.scheduler?.yield?.() ?? turn());
        shown = performance.now();
    }
    while ((left = game.PrepareLook?.(true, Math.max(1, canvas.clientWidth) / Math.max(1, canvas.clientHeight)) ?? -1) >= 0) {
        total = left;
        progress($('#loaded').dataset.preparing ?? 'Preparing');
        await turn();
    }
    if (total === 0) return;
    // The looks have registered their texture previews. Opted-in players can
    // refine them while the shaders compile. Keep the preview fallback on a
    // slow connection and resume normal pacing on the first draw.
    if (streamTextures) assets?.prepare(game);
    // A call takes about 8 ms to ask for shaders. Ask again at once while there are more to ask for, so that the
    // graphics card never runs out of them, and otherwise when one may be ready.
    while ((left = game.BuildLooks()) > 0) {
        shaders(Math.max(0, total - left), total);
        await (left > renderer.pending ? turn() : Promise.race([renderer.compiled(), pause(50)]));
    }
}

// Draw until a frame is complete. A captured or paused picture also waits for every texture to be sharp, so it is
// the same on each visit. A running scene starts with previews and sharpens as it plays.
async function present(game, renderer, resize, draw, complete, redraw = () => {}) {
    // Captures draw one picture and a live page starts often. Neither waits for what comes later.
    if (!capturing && !live) await prepareLooks(game, resize, renderer, !complete && canvas.hasAttribute('data-prepare-textures'));
    renderer.restored(redraw);
    await renderer.settle(draw, shaders);
    // The first frame can load more textures. Forget frames that were drawn with previews.
    while (complete && await assets?.complete(game, (loaded, total) => progress('Loading textures', loaded, total))) {
        game.ResetHistory();
        await renderer.settle(draw, shaders);
    }
    assets?.follow(game, redraw);
    // The graphics card still has to take in everything the first frame uploaded. Let it finish behind the notice, or
    // play starts with a stall.
    await renderer.idle();
}

// Fetch the runtime's WebAssembly through a reader that counts bytes against the boot config's payload sizes.
// The runtime's own module, which holds all code of an ahead-of-time build, stays the response of the network: only
// then does the browser compile it while it arrives and keep the machine code for the next visit. The page counts
// and checks a copy. The other files are small.
// A fetch with integrity metadata hands over the body only once all of it has arrived, so the page checks
// the same hash itself. Resources without a size or a supported hash take the runtime's own fetch.
function counted(dotnet) {
    const algorithms = { sha256: 'SHA-256', sha384: 'SHA-384', sha512: 'SHA-512' };
    const sizes = new Map(), caches = new Map();
    const count = (name, bytes) => downloads.set('runtime/' + name, bytes, sizes.get(name));
    async function download(name, url, integrity, cache, streams) {
        const again = () => fetch(url, { cache, credentials: 'same-origin' });
        const response = await (name === first ? early.then(r => r.ok && !r.bodyUsed ? r : again(), again) : again());
        if (!response.ok || !response.body) return response;
        if (!streams) return received(name, response, integrity);
        // Shows a damaged file itself. A broken connection reaches the runtime through the original.
        received(name, response.clone(), integrity).catch(() => {});
        return response;
    }
    async function received(name, response, integrity) {
        const reader = response.body.getReader(), chunks = [];
        let size = 0;
        for (let part; !(part = await reader.read()).done;) {
            chunks.push(part.value);
            size += part.value.length;
            count(name, size);
        }
        const body = new Uint8Array(size);
        let offset = 0;
        for (const chunk of chunks) body.set(chunk, offset), offset += chunk.length;
        count(name, sizes.get(name));
        if (integrity) {
            const split = integrity.indexOf('-');
            const digest = new Uint8Array(await crypto.subtle.digest(algorithms[integrity.slice(0, split)], body));
            if (btoa(String.fromCharCode(...digest)) !== integrity.slice(split + 1)) {
                // The runtime logs a failed download and waits. Show the failure instead of a stalled bar.
                const error = new Error(`The download of ${name} is damaged. Reload the page to try again.`);
                fail(error);
                throw error;
            }
        }
        return new Response(body, { status: response.status, statusText: response.statusText, headers: response.headers });
    }
    return dotnet
        .withModuleConfig({ onConfigLoaded(config) {
            for (const group of ['wasmNative', 'coreAssembly', 'assembly'])
                for (const resource of config.resources?.[group] ?? []) {
                    if (!(resource.payloadSize > 0)) continue;
                    sizes.set(resource.name, resource.payloadSize);
                    caches.set(resource.name, resource.cache ?? (config.disableNoCacheFetch ? undefined : 'no-cache'));
                    count(resource.name, 0);
                }
            downloads.unknown--;
            if (sizes.size) downloads.report();
        } })
        .withResourceLoader((type, name, url, integrity) => {
            if (!sizes.has(name) || !globalThis.crypto?.subtle) return undefined;
            if (integrity && !algorithms[integrity.slice(0, integrity.indexOf('-'))]) return undefined;
            return download(name, url, integrity, caches.get(name), type === 'dotnetwasm');
        });
}

// A `mantis live` page swaps the game's code while the last picture stays up. The new game follows the replay in
// slices between frames, so the running one keeps moving, and takes over at the same tick.
function swapper(game, renderer, view, moved) {
    const pause = () => new Promise(resolve => document.hidden ? setTimeout(resolve, 50) : requestAnimationFrame(resolve));
    return async ({ code, assets }) => {
        if (assets) await game.MountAssetPacks(new URL('assets/', document.baseURI).href);
        const last = game.LoadUpdate(code, assets, 0);
        if (last < 0) return false;
        const started = performance.now();
        // Spend more of each frame when the new game falls behind.
        while (!game.PrepareUpdate(Math.min(view().tick, last), 6 + (performance.now() - started) / 100)) await pause();
        const { flat, yaw } = view();
        const tick = game.ApplyUpdate(!flat, canvas.width / canvas.height, yaw);
        renderer.drawn();
        document.title = game.Cinematic() ? game.Title() : game.Title() + ' · Mantis';
        moved(tick, last);
        return true;
    };
}

async function start() {
    // The runtime names its files in counted.
    downloads.unknown++;
    if (site) {
        downloads.unknown++;
        assets = (async () => {
            const { openAssets } = await import('./assets.js');
            let known = false;
            const opened = openAssets(new URL(site, document.baseURI), (file, loaded, total) => {
                if (!known) known = true, downloads.unknown--;
                downloads.set('assets/' + file, loaded, total);
            }, stores && new URL(stores, document.baseURI));
            // Low-priority worker requests can overlap the core download as
            // soon as its index is known. Core and runtime remain critical.
            if (player && !capturing && !live && canvas.hasAttribute('data-prepare-textures')) opened.warm();
            await opened.core;
            return opened;
        })();
        // Awaited below, after the runtime. Show a failed download at once.
        assets.catch(fail);
    }
    // The device opens and the shaders of earlier visits compile beside the download. A browser without WebGPU says so
    // before it has downloaded the game.
    const graphics = import('./webgpu.js');
    graphics.then(({ openRenderer }) => openRenderer({ capture: capturing, background: !capturing })).catch(fail);
    const [{ dotnet }, { createRenderer }, trace] = await Promise.all([
        import('./_framework/dotnet.js'), graphics, readTrace()
    ]);
    // A page has 2 GB. The collector would let a large game grow by a third before it looks for garbage again.
    const runtime = await counted(dotnet).withEnvironmentVariable('MONO_GC_PARAMS', 'soft-heap-limit=1g').create();
    progress('Starting');
    const config = runtime.getConfig();
    const { Mantis } = await runtime.getAssemblyExports(config.mainAssemblyName);
    let game = Mantis.Web.Program;
    const resume = await live?.resume;
    const setting = number('seed', 0, -2147483648, 2147483647);
    const standalone = !live && !trace && !params.has('tick') && params.get('replay') !== '1';
    if (invitation && (!standalone || !game.Room)) throw new Error('An invitation opens a live game. Remove the replay from the address.');
    // Rumble a player's controller, counted from 1, where the Gamepad API offers dual-rumble. 0 is the one the commands follow.
    let onImpact;
    runtime.setModuleImports('gamepad', {
        rumble(index, strong, weak, duration) {
            onImpact?.();
            if (!navigator.getGamepads || document.hidden) return;
            try {
                const pad = navigator.getGamepads().find(p => p?.connected && p.mapping === 'standard' && (!index || p.index === index - 1));
                pad?.vibrationActuator?.playEffect('dual-rumble', {
                    duration, strongMagnitude: Math.min(1, Math.max(0, strong)), weakMagnitude: Math.min(1, Math.max(0, weak))
                }).catch(() => {});
            } catch { }
        }
    });
    runtime.setModuleImports('profiles', {
        read: key => localStorage.getItem(key),
        write: (key, value) => localStorage.setItem(key, value)
    });
    // Packed exports fetch core.mpak next. The host reports its bytes, with a total of 0 when the size is unknown.
    runtime.setModuleImports('loading', {
        progress: (loaded, total) => progress(loaded >= total && total > 0 ? 'Starting' : 'Loading assets', loaded, total)
    });
    // A change since the page's own build is newer than its Game assembly. Start with it.
    const update = game.LoadUpdate ? await live?.update : null;
    if (assets) {
        assets = await assets;
        runtime.setModuleImports('assets', assets.imports);
        game.MountAssetFiles(await assets.core);
        window.mantisAssets = assets.status;
        progress('Starting');
    } else if (game.MountAssetPacks) {
        await game.MountAssetPacks(new URL('assets/', document.baseURI).href);
        progress('Starting');
    }
    if (params.has('draw')) game.ShowDebugDraw(params.get('draw'));
    let last;
    if (update) try {
        last = game.LoadUpdate(update.code, true, setting);
        live.started(update);
    } catch (error) {
        live.started(update, error);
    }
    if (last === undefined && standalone && game.ConfigureLive) {
        game.ConfigureLive(setting, invitation);
        // A player's page never shows the game's own recording, and some take seconds to make.
        last = player && !game.Cinematic?.() ? 0 : game.LastTick();
    }
    last ??= game.Configure(setting, trace ?? '');
    if (game.Seed) {
        const seed = game.Seed();
        if (params.has('seed') && seed !== setting)
            throw new Error('The requested seed differs from the pinned replay.');
        document.body.dataset.seed = seed;
    }

    const film = game.Cinematic?.() ?? false;
    const paused = film && params.has('tick');
    const commands = !film && !!game.Commands?.();
    const profile = params.get('profile') === '1';
    const quality = params.get('quality') ?? 'auto';
    // capture=1 draws offscreen and keeps each frame readable through window.mantisRenderer.png() and pixels(),
    // for tests in headless browsers that cannot read a WebGPU canvas. Players see the canvas.
    const capture = capturing;
    // budget=16.7 or budget=off and scale=0.5-1 or scale=0.75 set dynamic resolution, as MANTIS_FRAME_BUDGET and
    // MANTIS_RENDER_SCALE do on the desktop.
    const resolution = params.has('budget') || params.has('scale')
        ? `${params.get('budget') ?? ''}|${params.get('scale') ?? ''}` : '';
    // hdr=1 and smooth-edges=1 are MANTIS_HDR and MANTIS_SMOOTH_EDGES on the desktop.
    const hdr = params.get('hdr') === '1', smoothEdges = params.get('smooth-edges') === '1';
    const stats = await createRenderer(canvas, runtime, { cinematic: film, quality, profile, capture, resolution, playback: film && !paused, hdr, smoothEdges,
        // A capture waits for each frame instead, so every frame it reads is complete.
        background: !capture });
    window.mantisRenderer = stats;
    // The slowest frames so far and where their time went. trace-frames=1 adds pose changes. See docs/frame-traces.md.
    if (params.get('trace-frames') === '1') Mantis.Web.WebRenderer.EnableTracing();
    window.mantisFrameTrace = () => {
        const json = game.FrameTraceJson?.();
        return json ? JSON.parse(json) : null;
    };
    if (profile) {
        Mantis.Web.WebRenderer.EnableProfiling();
        game = stats.instrument(game);
    }
    const title = game.Title();
    // An edit can shorten the replay. Continue from its last tick then.
    const anchor = resume ? Math.min(resume.tick, last) : number('tick', 0, 0, trace ? last : 36000);
    const yaw = resume ? resume.yaw : number('yaw', 0, -10000, 10000, false);
    document.title = film || player ? title : title + ' · Mantis';
    if (film && !paused && !trace && parent !== window && params.get('premiere') === '1')
        await premiere(game, runtime, stats, last);
    else if (film) await cinematic(game, anchor, paused, yaw, stats);
    else {
        const controls = commands ? await import('./commands.js') : null;
        await play(game, runtime, trace, anchor, last, yaw, title, controls, stats, resume, hook => { onImpact = hook; });
    }
    document.body.dataset.ready = 'true';
    performance.mark('mantis-ready');
    if (!player) console.info('Mantis', { trace: params.get('trace'), runtime: config.mainAssemblyName, stats });
}

async function play(game, runtime, trace, anchor, last, yaw, title, controls, renderer, resume, listenForImpact) {
    const action = game.ActionLabel();
    const switchable = game.SupportsViewSwitch?.() ?? true;
    $('.views').hidden = !switchable;
    $('h1').textContent = title;
    $('#action').textContent = action;
    $('[data-input=use]').textContent = action;
    canvas.setAttribute('aria-label', title + '. Move with the arrow keys. Space: ' + action + '.');
    const sounds = game.Seed && game.AudioOpen ? setupAudio(runtime, game) : null;
    listenForImpact(sounds?.impact);
    const keepScreen = screenKeeper();
    let end = Math.max(last, anchor);
    let is3D = resume ? !resume.flat : params.get('view') !== '2d';
    let tick = game.Seek(anchor), completed = game.Completed();
    const autoplay = resume ? !resume.paused : params.get('replay') === '1';
    let live = !resume && !trace && !params.has('tick') && !autoplay, playing = live || autoplay, dirty = true;
    params.delete('replay');
    let previous = 0, remainder = 0, drag = null;
    const actions = [];
    seek.max = end;
    const commands = controls?.bindCommands(canvas, game, {
        active: () => live && playing,
        playing: () => playing,
        pause: togglePlay,
        restart: () => rewind(0, true, true),
        step, view: changeView,
        activate() {
            if (completed) return false;
            if (!live || !playing) takeControl();
            else if (document.activeElement !== canvas) canvas.focus({ preventScroll: true });
            return true;
        }
    });
    // An authority owns an online game, so a player cannot pause, rewind or restart it.
    const room = () => { const json = game.Room?.(); return json ? JSON.parse(json) : null; };
    window.mantisRoom = room;
    if (invitation) document.body.classList.add('online');
    if (commands) {
        document.body.classList.add('commands');
        canvas.setAttribute('aria-label', player ? title : title + '. Click to look, Escape to release. Open Controls for bindings.');
        $('#keys').hidden = $('#step').hidden = false;
        $('#full').title = 'Fullscreen';
    }

    function update() {
        dirty = true;
        completed = game.Completed();
        if (player) {
            const again = document.querySelector('#again');
            if (completed && live && !again && tick > 0 && !invitation) return rewind(0, true, true);
            if (again) again.hidden = !completed || !!invitation;
            if (completed) document.exitPointerLock?.();
            document.body.classList.toggle('completed', completed);
        }
        if (completed || (!live && tick === end)) playing = false;
        if (!playing) sounds?.hold();
        document.body.classList.toggle('live', live);
        if (!playing) commands?.clear();
        commands?.syncText();
        canvas.classList.toggle('orbit', is3D && !commands);
        $('#step').disabled = completed || (!live && tick === end);
        $('#flat').setAttribute('aria-pressed', !is3D);
        $('#depth').setAttribute('aria-pressed', is3D);
        $('.camera').hidden = $('#orbit-hint').hidden = !is3D || !!commands;
        $('#check').textContent = trace && !live ? '✓ Matches trace' : '';
        keepScreen(playing);
        const text = playing ? 'Pause' : 'Play';
        $('#play').title = text;
        $('#play').setAttribute('aria-label', text);
        $('#play use').setAttribute('href', playing ? '#bars' : '#triangle');
        $('#switch span').textContent = live ? 'Watch replay' : 'Take control';
        $('#switch use').setAttribute('href', live ? '#triangle' : '#controller');
        const outcome = completed && game.Succeeded && !game.Succeeded() ? 'Defeat' : 'Cleared';
        $('#mode').textContent = completed ? outcome : invitation ? connection() : live ? 'Live' : 'Replay';

        params.set('view', is3D ? '3d' : '2d');
        params.set('yaw', yaw.toFixed(4));
        if (!live) params.set('tick', tick);
        // A live page keeps its place itself, and its host may not allow a changed address.
        if (!resume) writeAddress(url);
    }

    function connection() {
        const { status, slot, problem } = room();
        switch (status) {
            case 'playing': return `Online · Player ${slot + 1}`;
            case 'connecting': return 'Connecting';
            case 'reconnecting': return 'Reconnecting';
            case 'left': return 'Left the room';
            default: return problem ?? 'No connection';
        }
    }

    function rewind(target, asPlayer, resume) {
        if (invitation) return;
        commands?.clear(true);
        sounds?.stop();
        if (!asPlayer) game.CloseProfile?.();
        live = asPlayer;
        playing = resume;
        actions.length = 0;
        tick = game.Seek(target);
        previous = remainder = 0;
        update();
    }

    function togglePlay() {
        if (invitation) return;
        if (completed || (!live && tick === end)) return rewind(0, live, true);
        playing = !playing;
        previous = 0;
        update();
    }

    function step() {
        if (invitation) return;
        if (completed || (!live && tick === end)) return;
        playing = false;
        previous = remainder = 0;
        tick = live ? commands.advance(1) : game.Advance(1, -1);
        update();
    }

    function takeControl() {
        canvas.focus({ preventScroll: true });
        if (completed) return rewind(0, true, true);
        live = playing = true;
        previous = 0;
        update();
    }

    function act(input) {
        if (completed) return;
        if (!live || !playing) takeControl();
        canvas.focus({ preventScroll: true });
        if (actions.length < 12) actions.push(inputs.indexOf(input));
    }

    function changeView(value) {
        if (!switchable) return;
        is3D = value;
        update();
    }
    function rotate(amount) {
        if (!is3D) return;
        yaw = (yaw + amount) % (2 * Math.PI);
        update();
    }

    let pixelRatio = devicePixelRatio, shownTick = -1;
    function frame(time) {
        if (devicePixelRatio !== pixelRatio) {
            pixelRatio = devicePixelRatio;
            dirty = true;
        }
        if (live && playing) commands?.poll();
        // Hold the game on its last picture while the next one's shaders compile.
        const compiling = renderer.compiling;
        // A game that waits for a level still draws, but its time stands still.
        if (compiling || game.Waiting?.()) previous = 0;
        if (playing && previous) {
            // Fixed 60 Hz gameplay, independent of display refresh rate.
            remainder += Math.min(time - previous, 250) * .06;
            let steps = Math.floor(remainder);
            remainder -= steps;
            if (!live) steps = Math.min(steps, end - tick);
            if (steps > 0) {
                while (actions.length && steps > 0) {
                    tick = game.Advance(1, actions.shift());
                    steps--;
                }
                if (steps) tick = live && commands ? commands.advance(steps) : game.Advance(steps, live ? 0 : -1);
                if (game.Completed() || (!live && tick === end)) {
                    // Keep the scene moving for someone who only watches.
                    if (resume && !live) rewind(0, false, true);
                    else update();
                }
                dirty = true;
            }
        }
        previous = compiling ? 0 : time;
        // The tick readout follows the simulation, also while a slow device skips draws.
        if (shownTick !== tick) {
            shownTick = tick;
            $('#tick').textContent = 'Tick ' + tick;
            if (!live) seek.value = tick;
        }
        // Draw every refresh and blend from the previous tick while ticks are still arriving.
        const moving = playing && !completed && (live || tick < end);
        if (moving) dirty = true;
        // Skip a draw while the device is behind. The simulation keeps its pace.
        if (dirty) sounds?.beforeDraw?.();
        if (dirty && !compiling) {
            if (!renderer.behind) draw(moving);
            else game.TraceSkippedDraw?.();
        }
        requestAnimationFrame(frame);
    }

    function resize() {
        const scale = Math.min(2, devicePixelRatio, 2560 / canvas.clientWidth);
        const w = Math.max(1, Math.round(canvas.clientWidth * scale));
        const h = Math.max(1, Math.round(canvas.clientHeight * scale));
        if (canvas.width !== w || canvas.height !== h) {
            canvas.width = w;
            canvas.height = h;
        }
        return w / h;
    }

    function draw(moving = false) {
        game.Draw(is3D, resize(), yaw, moving ? remainder : 1);
        renderer.drawn();
        // A held frame showed nothing. Draw it again once its shaders have compiled.
        dirty = renderer.held;
    }

    if (invitation) setInterval(() => { if (!completed) $('#mode').textContent = connection(); }, 250);
    if (resume) window.mantisLive.state = () => ({ tick, yaw, flat: !is3D, paused: !playing });
    if (tick !== anchor && !resume) throw new Error(`Replay ended at tick ${tick}, before requested tick ${anchor}.`);
    await present(game, renderer, resize, draw, capturing, () => { dirty = true; });
    if (resume) {
        const page = window.mantisLive;
        if (game.LoadUpdate) page.swap = swapper(game, renderer, page.state, (now, length) => {
            // The new game follows its replay, also when someone was playing.
            sounds?.stop();
            actions.length = 0;
            live = false;
            tick = now;
            seek.max = end = length;
            $('h1').textContent = game.Title();
            update();
        });
    }
    document.body.classList.remove('loading');
    notice.hidden = true;
    $('header').hidden = $('footer').hidden = false;
    $('#play').onclick = togglePlay;
    if (commands) $('#step').onclick = step;
    $('#restart').onclick = () => rewind(0, live && !trace, true);
    // Only a player's page has this one.
    if (player) $('#again').onclick = () => {
        rewind(0, true, true);
        canvas.focus({ preventScroll: true });
    };
    $('#flat').onclick = () => changeView(false);
    $('#depth').onclick = () => changeView(true);
    $('#left').onclick = () => rotate(-Math.PI / 6);
    $('#right').onclick = () => rotate(Math.PI / 6);
    $('#switch').onclick = () => live ? rewind(0, false, true) : takeControl();
    seek.oninput = () => rewind(Number(seek.value), false, false);
    if (!commands) bindLegacy();

    function bindLegacy() {
        for (const button of document.querySelectorAll('[data-input]'))
            button.onclick = () => act(button.dataset.input);

        canvas.onpointerdown = e => {
            canvas.focus();
            if (!is3D) return;
            drag = e.clientX;
            canvas.setPointerCapture(e.pointerId);
        };
        canvas.onpointermove = e => {
            if (drag === null) return;
            yaw = (yaw + (e.clientX - drag) * .009) % (2 * Math.PI);
            drag = e.clientX;
            dirty = true;
        };
        canvas.onlostpointercapture = () => { drag = null; update(); };

        const movement = {
            KeyW: 'north', KeyA: 'west', KeyS: 'south', KeyD: 'east', Space: 'use',
            ArrowUp: 'north', ArrowLeft: 'west', ArrowDown: 'south', ArrowRight: 'east'
        };
        document.addEventListener('keydown', event => {
            if (event.altKey || event.metaKey || event.ctrlKey) return;
            const key = event.code;
            if (event.target === seek && key.startsWith('Arrow')) return;
            if (key === 'Space' && event.target.closest('button')) return;
            if (key in movement) {
                if (!event.repeat) act(movement[key]);
            } else if (player && (key === 'KeyP' || key === 'KeyR')) return;
            else if (key === 'KeyP') togglePlay();
            else if (key === 'KeyR') rewind(0, live && !trace, true);
            else if (key === 'Digit2' || key === 'Digit3') changeView(key === 'Digit3');
            else if (key === 'KeyV') changeView(!is3D);
            else if (key === 'KeyQ' || key === 'KeyE') rotate(key === 'KeyQ' ? -Math.PI / 6 : Math.PI / 6);
            else if (key === 'KeyF') $('#full').click();
            else return;
            event.preventDefault();
        });
    }

    $('#full').hidden = !document.fullscreenEnabled;
    $('#full').onclick = () => document.fullscreenElement ?
        document.exitFullscreen() : document.documentElement.requestFullscreen();
    new ResizeObserver(() => { dirty = true; }).observe(canvas);
    document.addEventListener('visibilitychange', () => { previous = 0; });
    if (player) {
        await started(canvas, () => draw());
        quiet(canvas);
    }
    update();
    requestAnimationFrame(frame);
}

window.addEventListener('error', e => fail(e.error || new Error(e.message)));
start().catch(fail);
