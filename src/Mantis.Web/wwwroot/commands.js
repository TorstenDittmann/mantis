// Bit assignments match Mantis.Game.PlayerButtons. Bindings are physical codes,
// so the same key positions work with non-US layouts.
const buttons = {
    Space: 1, ShiftLeft: 2, ShiftRight: 2, KeyC: 4, ControlLeft: 4, ControlRight: 4,
    KeyZ: 8, Mouse2: 16, Mouse0: 32, KeyF: 64, KeyR: 128, KeyV: 256, KeyX: 512,
    Pause: 1024, Tab: 2048
};
const movement = new Set(['KeyW', 'KeyS', 'KeyA', 'KeyD', 'KeyQ', 'KeyE',
    'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight']);
const direction = { north: 'KeyW', south: 'KeyS', west: 'KeyA', east: 'KeyD' };
// Standard gamepad order. The two shoulder buttons contribute to lean.
const padKeys = ['Space', 'KeyC', 'KeyR', 'KeyF', null, null, 'Mouse2', 'Mouse0',
    'Tab', 'Pause', 'ShiftLeft', 'KeyZ', 'KeyV', 'KeyX'];
const clamp = v => Math.max(-1, Math.min(1, v));
const stick = v => clamp(Math.sign(v) * Math.max(0, Math.abs(v) - .18) / .82);

export function bindCommands(canvas, game, host) {
    const keys = new Set(), touches = new Map(), down = new Set();
    const hint = document.querySelector('#look-hint');
    const help = document.querySelector('#bindings');
    let gamepads = !!navigator.getGamepads;
    let held = 0, pressed = 0, released = 0;
    let mouseX = 0, mouseY = 0, drag = null;
    let padBits = 0, x = 0, y = 0, yaw = 0, pitch = 0, lean = 0;
    let focused = document.hasFocus(), requesting = false, resume = false;

    // Merge sources before detecting edges. Releasing one of two bindings for
    // crouch must not release the logical button while the other is still down.
    function merge() {
        down.clear();
        for (const code of keys) down.add(code);
        for (const code of touches.values()) down.add(code);
        let next = padBits;
        for (const code of down) next |= buttons[code] ?? 0;
        pressed |= next & ~held;
        released |= held & ~next;
        held = next;
    }

    function clear(reset = false) {
        keys.clear();
        touches.clear();
        drag = null;
        mouseX = mouseY = padBits = x = y = yaw = pitch = lean = 0;
        merge();
        pressed = 0;
        if (reset) released = 0;
        if (document.pointerLockElement === canvas) document.exitPointerLock();
    }

    function poll() {
        let pad;
        if (focused && !document.hidden && gamepads) {
            // The embedding page may disallow the gamepad API.
            try { pad = navigator.getGamepads().find(p => p?.connected && p.mapping === 'standard'); }
            catch { gamepads = false; }
        }
        if (!pad && !(padBits || x || y || yaw || pitch || lean)) return;
        const axis = i => stick(pad?.axes[i] ?? 0);
        const active = i => (pad?.buttons[i]?.value ?? 0) >= .5;
        x = axis(0);
        y = -axis(1);
        yaw = .05 * axis(2);
        pitch = -.05 * axis(3);
        lean = Number(active(5)) - Number(active(4));
        padBits = 0;
        for (let i = 0; i < padKeys.length; i++)
            if (padKeys[i] && active(i)) padBits |= buttons[padKeys[i]];
        merge();
    }

    const key = (a, b) => Number(down.has(a) || down.has(b));
    function advance(ticks) {
        const tick = game.AdvanceCommands(ticks,
            clamp(x + key('KeyD', 'ArrowRight') - key('KeyA', 'ArrowLeft')),
            clamp(y + key('KeyW', 'ArrowUp') - key('KeyS', 'ArrowDown')),
            clamp(lean + key('KeyE') - key('KeyQ')),
            mouseX, mouseY, yaw, pitch, held, pressed, released);
        pressed = released = mouseX = mouseY = 0;
        return tick;
    }

    document.addEventListener('keydown', e => {
        if (help.open || e.altKey || e.metaKey) return;
        const code = e.code;
        if (code === 'Escape') {
            clear();
            canvas.blur();
            return;
        }
        if (e.ctrlKey && !code.startsWith('Control') && !keys.has('ControlLeft') && !keys.has('ControlRight')) return;
        if (e.target.closest('button') && code === 'Space') return;
        if (e.target.matches('input') && code.startsWith('Arrow')) return;
        if (code === 'Tab' && e.target !== canvas) return;
        if (code in buttons || movement.has(code)) {
            if (!e.repeat && host.activate()) {
                keys.add(code);
                merge();
            }
        } else if (code === 'KeyP') {
            if (!e.repeat) host.pause();
        } else if (code === 'Backspace') {
            if (!e.repeat) host.restart();
        } else if (code === 'Period') host.step();
        else if (code === 'Digit2' || code === 'Digit3') host.view(code === 'Digit3');
        else return;
        e.preventDefault();
    });
    document.addEventListener('keyup', e => { if (keys.delete(e.code)) merge(); });
    window.addEventListener('blur', () => { focused = false; clear(); });
    window.addEventListener('focus', () => { focused = true; });
    document.addEventListener('visibilitychange', () => { if (document.hidden) clear(); });

    function look(dx, dy) {
        mouseX += dx * .002;
        mouseY -= dy * .002;
    }

    const locked = () => document.pointerLockElement === canvas;
    function denied() {
        requesting = false;
        hint.textContent = 'Drag to look';
    }
    document.addEventListener('pointerlockerror', denied);
    document.addEventListener('pointerlockchange', () => {
        requesting = false;
        if (!locked()) clear();
        else if (!host.active()) document.exitPointerLock();
        hint.textContent = locked() ? 'Esc to release' : 'Click to look';
    });
    canvas.oncontextmenu = e => e.preventDefault();
    canvas.onmousedown = e => {
        if ((e.button !== 0 && e.button !== 2) || !host.activate()) return;
        e.preventDefault();
        keys.add('Mouse' + e.button);
        merge();
        if (locked() || requesting) return;
        if (!canvas.requestPointerLock) return denied();
        requesting = true;
        try { canvas.requestPointerLock()?.catch(denied); }
        catch { denied(); }
    };
    window.addEventListener('mouseup', e => { if (keys.delete('Mouse' + e.button)) merge(); });
    window.addEventListener('mousemove', e => {
        if (locked() || keys.has('Mouse0') || keys.has('Mouse2')) look(e.movementX, e.movementY);
    });

    // Touch look is independent of the held movement pad and action buttons.
    canvas.onpointerdown = e => {
        if (e.pointerType !== 'touch' || drag || !host.activate()) return;
        e.preventDefault();
        drag = e;
        canvas.setPointerCapture(e.pointerId);
    };
    canvas.onpointermove = e => {
        if (drag?.pointerId !== e.pointerId) return;
        look(e.clientX - drag.clientX, e.clientY - drag.clientY);
        drag = e;
    };
    canvas.onlostpointercapture = e => { if (drag?.pointerId === e.pointerId) drag = null; };
    for (const button of document.querySelectorAll('.touch button')) {
        button.onpointerdown = e => {
            if (!host.activate()) return;
            e.preventDefault();
            button.setPointerCapture(e.pointerId);
            touches.set(e.pointerId, button.dataset.command || direction[button.dataset.input]);
            merge();
        };
        button.onlostpointercapture = e => { touches.delete(e.pointerId); merge(); };
    }

    document.querySelector('#keys').onclick = () => {
        resume = host.playing();
        if (resume) host.pause();
        help.showModal();
    };
    help.onclose = () => { if (resume) host.pause(); };
    return { clear, poll, advance };
}
