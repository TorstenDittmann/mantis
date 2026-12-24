// Standard gamepad order. Codes identify positions, independent of printed labels.
const padKeys = ['PadSouth', 'PadEast', 'PadWest', 'PadNorth', 'PadLeftShoulder', 'PadRightShoulder',
    'PadLeftTrigger', 'PadRightTrigger', 'PadBack', 'PadStart', 'PadLeftStick', 'PadRightStick',
    'PadDPadUp', 'PadDPadDown', 'PadDPadLeft', 'PadDPadRight'];
const direction = { north: 'Forward', south: 'Backward', west: 'Left', east: 'Right' };
const clamp = v => Math.max(-1, Math.min(1, v));
// The same as InputControls.WithoutDeadZone.
const stick = v => clamp(Math.sign(v) * Math.max(0, Math.abs(v) - .18) / .82);

export function bindCommands(canvas, game, host) {
    const keys = new Set(), touches = new Map(), padDown = new Set(), down = new Set();
    const { buttons, current, escapePauses, render } = settings(game);
    const hint = document.querySelector('#look-hint');
    const help = document.querySelector('#bindings');
    const editor = document.createElement('input');
    editor.id = 'text-entry';
    editor.hidden = true;
    editor.autocomplete = 'off';
    editor.spellcheck = false;
    editor.setAttribute('aria-label', 'Game text entry');
    editor.setAttribute('autocapitalize', 'off');
    canvas.parentElement.append(editor);
    let gamepads = !!navigator.getGamepads;
    let held = 0, pressed = 0, released = 0;
    let mouseX = 0, mouseY = 0, drag = null;
    let x = 0, y = 0, yaw = 0, pitch = 0;
    let focused = document.hasFocus(), requesting = false, resume = false;

    // Enter confirms a menu, as Space does.
    const enter = code => code === 'Enter' || code === 'NumpadEnter';
    const bound = code => current[code] ?? (enter(code) ? 'Jump' : undefined);

    // Merge sources before detecting edges. Releasing one of two bindings for
    // crouch must not release the logical button while the other is still down.
    function merge() {
        down.clear();
        for (const code of keys) down.add(bound(code));
        for (const code of padDown) down.add(current[code]);
        for (const action of touches.values()) down.add(action);
        let next = 0;
        for (const action of down) next |= buttons[action] ?? 0;
        pressed |= next & ~held;
        released |= held & ~next;
        held = next;
    }

    function clear(reset = false) {
        keys.clear();
        touches.clear();
        drag = null;
        padDown.clear();
        mouseX = mouseY = x = y = yaw = pitch = 0;
        merge();
        pressed = 0;
        if (reset) released = 0;
        if (document.pointerLockElement === canvas) document.exitPointerLock();
    }

    // Use a real editable target for keyboard layouts, paste and IME. The
    // game renders the line. Only committed characters reach the tick queue.
    function syncText() {
        const editing = host.active() && game.WantsTextInput();
        if (editing === !editor.hidden) return;
        clear(true);
        game.InputText('clear', '');
        editor.value = '';
        editor.hidden = !editing;
        if (editing) editor.focus({ preventScroll: true });
        else if (host.active()) canvas.focus({ preventScroll: true });
    }

    function commitText() {
        if (editor.value && !editor.hidden) game.InputText('input', editor.value);
        editor.value = '';
    }
    editor.oninput = e => { if (!e.isComposing) commitText(); };
    editor.oncompositionend = commitText;
    editor.onkeydown = e => {
        e.stopPropagation();
        if (e.isComposing || !['Backspace', 'Enter', 'Escape'].includes(e.key)) return;
        e.preventDefault();
        if (!e.repeat || e.key === 'Backspace') game.InputText(e.key, '');
    };

    function poll() {
        if (!editor.hidden) return;
        let pad;
        if (focused && !document.hidden && gamepads) {
            // The embedding page may disallow the gamepad API.
            try { pad = navigator.getGamepads().find(p => p?.connected && p.mapping === 'standard'); }
            catch { gamepads = false; }
        }
        if (!pad && !(padDown.size || x || y || yaw || pitch)) return;
        const axis = i => stick(pad?.axes[i] ?? 0);
        const active = i => (pad?.buttons[i]?.value ?? 0) >= .5;
        x = axis(0);
        y = -axis(1);
        yaw = .05 * axis(2);
        pitch = -.05 * axis(3);
        padDown.clear();
        for (let i = 0; i < padKeys.length; i++)
            if (active(i) && current[padKeys[i]]) padDown.add(padKeys[i]);
        merge();
    }

    const key = action => Number(down.has(action));
    function advance(ticks) {
        const tick = game.AdvanceCommands(ticks,
            clamp(x + key('Right') - key('Left')),
            clamp(y + key('Forward') - key('Backward')),
            key('LeanRight') - key('LeanLeft'),
            mouseX, mouseY, yaw, pitch, held, pressed, released);
        pressed = released = mouseX = mouseY = 0;
        syncText();
        return tick;
    }

    document.addEventListener('keydown', e => {
        if (help.open || !editor.hidden || e.altKey || e.metaKey) return;
        const code = e.code;
        if (code === 'Escape') {
            clear();
            if (escapePauses && host.active()) pressed |= buttons.Pause;
            else canvas.blur();
            return;
        }
        if (e.ctrlKey && !code.startsWith('Control') && !keys.has('ControlLeft') && !keys.has('ControlRight')) return;
        if (e.target.closest('button') && code === 'Space' || enter(code) && e.target !== canvas && e.target !== document.body) return;
        if (e.target.matches('input') && code.startsWith('Arrow')) return;
        if (code === 'Tab' && e.target !== canvas) return;
        if (bound(code)) {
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
    window.addEventListener('blur', () => {
        focused = false;
        clear();
        if (!editor.hidden) game.InputText('clear', '');
    });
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
        if (!locked()) {
            clear();
            // The browser takes Escape for itself while it holds the pointer, so losing the pointer means Escape.
            if (escapePauses && host.active()) pressed |= buttons.Pause;
        }
        else if (!host.active()) document.exitPointerLock();
        hint.textContent = locked() ? 'Esc to release' : 'Click to look';
    });
    canvas.oncontextmenu = e => e.preventDefault();
    canvas.onmousedown = e => {
        if (!editor.hidden) {
            e.preventDefault();
            editor.focus({ preventScroll: true });
            return;
        }
        if ((e.button !== 0 && e.button !== 2) || !host.activate()) return;
        e.preventDefault();
        if (current['Mouse' + e.button]) keys.add('Mouse' + e.button);
        merge();
        if (locked() || requesting) return;
        if (!canvas.requestPointerLock) return denied();
        requesting = true;
        try { canvas.requestPointerLock()?.catch(denied); }
        catch { denied(); }
    };
    window.addEventListener('mouseup', e => { if (keys.delete('Mouse' + e.button)) merge(); });
    window.addEventListener('mousemove', e => {
        if (locked() || ((e.buttons & 3) && e.target === canvas) || keys.has('Mouse0') || keys.has('Mouse2'))
            look(e.movementX, e.movementY);
    });

    // Touch look is independent of the held movement pad and action buttons.
    canvas.onpointerdown = e => {
        if (e.pointerType !== 'touch' || drag || !host.activate()) return;
        if (!editor.hidden) return editor.focus({ preventScroll: true });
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
            if (!editor.hidden || !host.activate()) return;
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
        clear();
        render();
        help.showModal();
    };
    help.onclose = () => { if (resume) host.pause(); };
    return { clear, poll, advance, syncText };
}

function settings(game) {
    const { storage, defaults, choices, buttons, escapePauses } = JSON.parse(game.CommandOptions());
    const get = id => document.getElementById(id);
    const list = get('binding-list'), message = get('binding-message');
    const current = Object.create(null);
    const isPad = code => code.startsWith('Pad');
    const names = {
        ArrowUp: '↑', ArrowDown: '↓', ArrowLeft: '←', ArrowRight: '→',
        ControlLeft: 'L Ctrl', ControlRight: 'R Ctrl', ShiftLeft: 'L Shift', ShiftRight: 'R Shift',
        Mouse0: 'L click', Mouse2: 'R click', PadSouth: 'South / A', PadEast: 'East / B',
        PadWest: 'West / X', PadNorth: 'North / Y', PadLeftShoulder: 'LB', PadRightShoulder: 'RB',
        PadLeftTrigger: 'LT', PadRightTrigger: 'RT'
    };
    const label = code => names[code] ?? code.replace(/^(Pad|Key)/, '').replace(/([a-z])([A-Z])/g, '$1 $2');
    let controller = false, saved = defaults;

    function status(text, pending = false) {
        message.textContent = text || 'Scroll for more actions.';
        get('swap').hidden = get('cancel-swap').hidden = !pending;
        get('reset-bindings').hidden = pending;
    }

    function apply(data) {
        saved = data;
        for (const code in current) delete current[code];
        Object.assign(current, JSON.parse(data));
        const key = action => label(Object.keys(current).find(code => !isPad(code) && current[code] === action));
        get('jump-key').textContent = key('Jump');
        get('interact-key').textContent = key('Interact');
        if (get('bindings').open) render();
    }

    function commit(data) {
        apply(data);
        try {
            if (data === defaults) localStorage.removeItem(storage);
            else localStorage.setItem(storage, data);
            status(data === defaults ? 'Project controls restored.' : 'Saved on this device.');
        } catch { status('Storage unavailable. Changes apply to this session only.'); }
    }

    function edit(select, from) {
        const to = select.value;
        if (from === to) return;
        select.value = from;
        const change = swap => {
            commit(game.ChangeBindings(saved, from, to, swap));
            list.querySelector('[data-control="' + to + '"]').focus();
        };
        if (!current[to]) return change(false);
        status(label(to) + ' controls ' + label(current[to]) + '. Swap with ' + label(from) + '?', true);
        get('swap').onclick = () => change(true);
        get('cancel-swap').onclick = () => { status(''); select.focus(); };
        get('swap').focus();
    }

    function render() {
        get('keyboard').setAttribute('aria-pressed', !controller);
        get('controller-tab').setAttribute('aria-pressed', controller);
        list.replaceChildren();
        const rows = new Map();
        for (const [code, action] of Object.entries(current)) {
            if (isPad(code) !== controller) continue;
            if (!rows.has(action)) {
                const row = document.createElement('div');
                const name = document.createElement('span');
                name.textContent = label(action);
                row.append(name);
                list.append(row);
                rows.set(action, row);
            }
            const row = rows.get(action);
            const select = document.createElement('select');
            select.dataset.control = code;
            select.setAttribute('aria-label', label(action) + ' binding ' + row.childElementCount);
            for (const choice of choices)
                if (isPad(choice) === controller) select.add(new Option(label(choice), choice));
            select.value = code;
            select.onchange = () => edit(select, code);
            row.append(select);
        }
    }

    get('keyboard').onclick = () => { controller = false; status(''); render(); };
    get('controller-tab').onclick = () => { controller = true; status(''); render(); };
    get('reset-bindings').onclick = () => commit(defaults);
    get('bindings').addEventListener('close', () => status(''));
    status('');
    try {
        const data = localStorage.getItem(storage);
        apply(data === null ? defaults : game.ChangeBindings(data, '', '', false));
    } catch {
        apply(defaults);
        status('Could not read saved controls. Using project defaults.');
    }
    return { current, buttons, escapePauses, render };
}
