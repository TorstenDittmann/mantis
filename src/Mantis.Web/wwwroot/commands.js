import { $, player } from './page.js';

// Standard gamepad order. Codes identify positions, independent of printed labels.
const padKeys = ['PadSouth', 'PadEast', 'PadWest', 'PadNorth', 'PadLeftShoulder', 'PadRightShoulder',
    'PadLeftTrigger', 'PadRightTrigger', 'PadBack', 'PadStart', 'PadLeftStick', 'PadRightStick',
    'PadDPadUp', 'PadDPadDown', 'PadDPadLeft', 'PadDPadRight'];
const direction = { north: 'Forward', south: 'Backward', west: 'Left', east: 'Right' };
const clamp = v => Math.max(-1, Math.min(1, v));
// The thumb stick of TouchControls.cs, in CSS pixels. Past the last value the player runs.
const stickRadius = 52, stickDeadZone = .12, sprintAt = 1.7;
// The same as InputControls.WithoutDeadZone.
const padStick = v => clamp(Math.sign(v) * Math.max(0, Math.abs(v) - .18) / .82);

export function bindCommands(canvas, game, host) {
    const keys = new Set(), touches = new Map(), padDown = new Set(), down = new Set();
    const { buttons, current, escapePauses, party, render } = settings(game);
    const hint = $('#look-hint');
    const help = $('#bindings');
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
    let leftPressure = 0, rightPressure = 0;
    // A page with these elements gets the stick and the buttons of the game. Another one has its own.
    const stick = document.querySelector('[data-stick]'), buttonArea = document.querySelector('[data-buttons]');
    const fingers = new Map();
    let thumb = null, thumbX = 0, thumbY = 0, shownButtons = '';
    let controller = false;
    let focused = document.hasFocus(), requesting = false, resume = false;

    // What each connected controller last reported, for a game with several players. C# decides who uses it.
    const pads = new Map();
    const keyboard = 0, touchscreen = -1;

    // Enter confirms a menu, as Space does.
    const enter = code => code === 'Enter' || code === 'NumpadEnter';
    const bound = code => party ? game.PartyKnows(code) : current[code] ?? (enter(code) ? 'Jump' : undefined);

    // The game may show the buttons of what the player holds.
    function use(pad) {
        if (pad === controller || party) return;
        game.UseController(controller = pad);
    }

    function hold(code) {
        if (keys.has(code)) return;
        use(false);
        keys.add(code);
        if (party) game.PartyControl(keyboard, code, 1);
        else merge();
    }

    function letGo(code) {
        if (!keys.delete(code)) return;
        if (party) game.PartyControl(keyboard, code, 0);
        else merge();
    }

    function pause() {
        if (!party) pressed |= buttons.Pause;
        else for (const value of [1, 0]) game.PartyControl(keyboard, 'Escape', value);
    }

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

    function clear(reset = false, restart = reset) {
        keys.clear();
        touches.clear();
        fingers.clear();
        dropThumb();
        drag = null;
        padDown.clear();
        mouseX = mouseY = x = y = yaw = pitch = 0;
        leftPressure = rightPressure = 0;
        if (party) {
            // A button that is still down counts again only after its release.
            game.PartyRelease(restart);
        }
        merge();
        pressed = 0;
        if (reset) released = 0;
        if (document.pointerLockElement === canvas) document.exitPointerLock();
    }

    // Use a real editable target for keyboard layouts, paste and IME. The
    // game renders the line. Only committed characters reach the tick queue.
    function syncText() {
        syncButtons();
        const editing = host.active() && game.WantsTextInput();
        if (editing === !editor.hidden) return;
        clear(true, false);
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

    // Report what changed on every controller, and which ones are gone.
    function pollAll() {
        let list = [];
        try { if (gamepads) list = navigator.getGamepads(); }
        catch { gamepads = false; }
        const connected = new Set();
        for (const pad of list) {
            if (!pad?.connected || pad.mapping !== 'standard') continue;
            const device = pad.index + 1;
            connected.add(device);
            // Another window has the controllers now. They stay with their players.
            if (!focused || document.hidden) continue;
            let last = pads.get(device);
            if (!last) pads.set(device, last = new Map());
            const report = (control, value) => {
                if ((last.get(control) ?? 0) === value) return;
                last.set(control, value);
                game.PartyControl(device, control, value);
            };
            padKeys.forEach((control, i) => report(control, (pad.buttons[i]?.value ?? 0) >= .5 ? 1 : 0));
            ['PadLeftX', 'PadLeftY', 'PadRightX', 'PadRightY'].forEach((control, i) => report(control, pad.axes[i] ?? 0));
        }
        for (const device of pads.keys()) {
            if (connected.has(device)) continue;
            pads.delete(device);
            game.PartyDisconnect(device);
        }
    }

    function poll() {
        if (!editor.hidden) return;
        if (party) return pollAll();
        let pad;
        if (focused && !document.hidden && gamepads) {
            // The embedding page may disallow the gamepad API.
            try { pad = navigator.getGamepads().find(p => p?.connected && p.mapping === 'standard'); }
            catch { gamepads = false; }
        }
        if (!pad && !(padDown.size || x || y || yaw || pitch || leftPressure || rightPressure)) return;
        const axis = i => padStick(pad?.axes[i] ?? 0);
        const active = i => (pad?.buttons[i]?.value ?? 0) >= .5;
        x = axis(0);
        y = -axis(1);
        yaw = .05 * axis(2);
        pitch = -.05 * axis(3);
        // As in LiveControls, keep fractional pressure only for triggers
        // bound to a direction. A button still crosses its threshold at .5.
        const pressure = i => {
            const action = current[padKeys[i]];
            if (!action || buttons[action]) return 0;
            return Math.min(1, Math.max(0, ((pad?.buttons[i]?.value ?? 0) - .05) / .95));
        };
        leftPressure = pressure(6);
        rightPressure = pressure(7);
        padDown.clear();
        for (let i = 0; i < padKeys.length; i++) {
            if (i === 6 && leftPressure || i === 7 && rightPressure) continue;
            if (active(i) && current[padKeys[i]]) padDown.add(padKeys[i]);
        }
        if (padDown.size || x || y || yaw || pitch || leftPressure || rightPressure) use(true);
        merge();
    }

    const key = action => down.has(action) ? 1 : Math.max(
        action === current.PadLeftTrigger ? leftPressure : 0, action === current.PadRightTrigger ? rightPressure : 0);
    function advance(ticks) {
        if (party) {
            const tick = game.AdvanceParty(ticks);
            syncText();
            return tick;
        }
        const tick = game.AdvanceCommands(ticks,
            clamp(x + thumbX + key('Right') - key('Left')),
            clamp(y - thumbY + key('Forward') - key('Backward')),
            key('LeanRight') - key('LeanLeft'),
            mouseX, mouseY, yaw, pitch, held, pressed, released);
        pressed = released = mouseX = mouseY = 0;
        // Sample even a tap that ended between ticks. Directions like Forward
        // have no pressed edge, so release the action only after sampling it.
        if (touches.has('menu')) lift('menu');
        syncText();
        return tick;
    }

    document.addEventListener('keydown', e => {
        if (help.open || !editor.hidden || e.altKey || e.metaKey) return;
        const code = e.code;
        if (code === 'Escape') {
            clear();
            if (escapePauses && host.active()) pause();
            else canvas.blur();
            return;
        }
        if (e.ctrlKey && !code.startsWith('Control') && !keys.has('ControlLeft') && !keys.has('ControlRight')) return;
        if (e.target.closest('button') && code === 'Space' || enter(code) && e.target !== canvas && e.target !== document.body) return;
        if (e.target.matches('input') && code.startsWith('Arrow')) return;
        if (code === 'Tab' && e.target !== canvas) return;
        if (bound(code)) {
            if (!e.repeat && host.activate()) {
                hold(code);
                // Someone who plays on with a key expects the mouse to look around again, too.
                if (player && matchMedia('(pointer: fine)').matches) capture();
            }
        } else if (player) {
            // Firefox opens its search with these.
            if (e.key === "'" || e.key === '/') e.preventDefault();
            return;
        }
        else if (code === 'KeyP') {
            if (!e.repeat) host.pause();
        } else if (code === 'Backspace') {
            if (!e.repeat) host.restart();
        } else if (code === 'Period') host.step();
        else if (code === 'Digit2' || code === 'Digit3') host.view(code === 'Digit3');
        else return;
        e.preventDefault();
    });
    document.addEventListener('keyup', e => {
        letGo(e.code);
        // macOS does not report the release of a key while Command is down.
        if (e.key === 'Meta') for (const code of [...keys]) if (!code.startsWith('Mouse')) letGo(code);
    });
    if (player) {
        // Ctrl is a key of many games, and Ctrl+W closes the page. No page can stop that outside of fullscreen, so ask.
        window.addEventListener('beforeunload', e => { if (locked()) e.preventDefault(); });
        document.addEventListener('fullscreenchange', () => {
            if (document.fullscreenElement) navigator.keyboard?.lock?.(Object.keys(current).filter(code => code.startsWith('Key'))).catch(() => {});
            else navigator.keyboard?.unlock?.();
        });
    }
    window.addEventListener('blur', () => {
        focused = false;
        clear();
        if (!editor.hidden) game.InputText('clear', '');
    });
    window.addEventListener('focus', () => { focused = true; });
    document.addEventListener('visibilitychange', () => { if (document.hidden) clear(); });

    function look(dx, dy) {
        if (party) return game.PartyMotion(dx, dy);
        if (dx || dy) use(false);
        mouseX += dx * .002;
        mouseY -= dy * .002;
    }

    const locked = () => document.pointerLockElement === canvas;
    function capture() {
        if (locked() || requesting || canvas.dataset.pointer === 'free') return;
        if (!canvas.requestPointerLock) return denied();
        requesting = true;
        try { canvas.requestPointerLock()?.catch(denied); }
        catch { denied(); }
    }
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
            if (escapePauses && host.active()) pause();
        }
        else if (!host.active()) document.exitPointerLock();
        if (player) document.body.classList.add('looked');
        else hint.textContent = locked() ? 'Esc to release' : 'Click to look';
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
        if (bound('Mouse' + e.button)) hold('Mouse' + e.button);
        capture();
    };
    window.addEventListener('mouseup', e => letGo('Mouse' + e.button));
    window.addEventListener('mousemove', e => {
        if (locked() || (((e.buttons & 3) || canvas.dataset.pointer === 'follow' && host.active()) && e.target === canvas) || keys.has('Mouse0') || keys.has('Mouse2'))
            look(e.movementX, e.movementY);
    });

    // Hit testing is independent of held buttons and never adds input to the recording.
    if (!party && canvas.dataset.pointer === 'free' && game.PointerHover) {
        function hover(x, y) {
            canvas.style.cursor = game.PointerHover(x, y) ? 'pointer' : '';
        }
        canvas.addEventListener('pointermove', e => {
            if (e.pointerType === 'touch' || !editor.hidden) return;
            const box = canvas.getBoundingClientRect();
            if (box.width && box.height) hover((e.clientX - box.left) / box.width, (e.clientY - box.top) / box.height);
        });
        canvas.addEventListener('pointerleave', () => hover(-1, -1));
    }

    // Touch look is independent of the held movement pad and action buttons.
    canvas.onpointerdown = e => {
        const box = canvas.getBoundingClientRect();
        if (!party && canvas.dataset.pointer === 'free' && editor.hidden && e.isPrimary && e.button === 0 && box.width && box.height) {
            const action = game.PointerAction?.((e.clientX - box.left) / box.width, (e.clientY - box.top) / box.height);
            if (action && host.activate()) {
                e.preventDefault(); // Do not also send the compatibility mouse press.
                use(false);
                press('menu', action);
                return;
            }
        }
        const left = stick && !thumb && e.clientX - box.left < box.width * .45;
        if (e.pointerType !== 'touch' || drag && !left || !host.activate()) return;
        if (!editor.hidden) return editor.focus({ preventScroll: true });
        e.preventDefault();
        if (left) moveThumb(thumb = { id: e.pointerId, x: e.clientX, y: e.clientY }, e);
        else drag = e;
        canvas.setPointerCapture(e.pointerId);
    };
    canvas.onpointermove = e => {
        if (thumb?.id === e.pointerId) return moveThumb(thumb, e);
        if (drag?.pointerId !== e.pointerId) return;
        look(e.clientX - drag.clientX, e.clientY - drag.clientY);
        drag = e;
    };
    canvas.onlostpointercapture = e => {
        if (thumb?.id === e.pointerId) dropThumb();
        if (drag?.pointerId === e.pointerId) drag = null;
    };

    function tilt(right, down, sprint) {
        if (party) {
            for (const [control, value, before] of [['PadLeftX', right, thumbX], ['PadLeftY', down, thumbY]])
                if (value !== before) game.PartyControl(touchscreen, control, value);
            if (sprint !== touches.has('thumb')) game.PartyControl(touchscreen, 'Sprint', Number(sprint));
        }
        [thumbX, thumbY] = [right, down];
        if (sprint) touches.set('thumb', 'Sprint');
        else touches.delete('thumb');
        if (!party) merge();
    }

    function moveThumb(from, e) {
        const [dx, dy] = [(e.clientX - from.x) / stickRadius, (e.clientY - from.y) / stickRadius];
        const length = Math.hypot(dx, dy);
        const scale = length <= stickDeadZone ? 0 : Math.min(1, (length - stickDeadZone) / (1 - stickDeadZone)) / length;
        if (scale) use(false);
        tilt(dx * scale, dy * scale, length > sprintAt);
        const box = stick.offsetParent?.getBoundingClientRect() ?? { left: 0, bottom: innerHeight };
        const reach = stickRadius / Math.max(1, length);
        stick.classList.add('held');
        stick.style.left = from.x - box.left + 'px';
        stick.style.bottom = box.bottom - from.y + 'px';
        stick.firstElementChild?.style.setProperty('translate', dx * reach + 'px ' + dy * reach + 'px');
    }

    function dropThumb() {
        if (!thumb) return;
        thumb = null;
        tilt(0, 0, false);
        stick.classList.remove('held');
        stick.style.left = stick.style.bottom = '';
        stick.firstElementChild?.style.removeProperty('translate');
    }

    // The game can change its buttons at any time. A finger keeps the one it holds, also after its element is gone.
    function syncButtons() {
        const next = buttonArea && game.TouchButtons();
        if (!next || next === shownButtons) return;
        shownButtons = next;
        buttonArea.replaceChildren(...JSON.parse(next).map(([action, text], place) => {
            const button = document.createElement('button');
            button.dataset.command = action;
            button.textContent = text;
            if (!text) button.setAttribute('aria-label', action);
            button.style.setProperty('--place', place);
            button.onpointerdown = e => {
                if (!editor.hidden || !host.activate()) return;
                e.preventDefault();
                press(e.pointerId, action);
                fingers.set(e.pointerId, e);
            };
            return button;
        }));
    }
    window.addEventListener('pointermove', e => {
        // A thumb that holds a button, such as Aim, can look around without letting go.
        const last = fingers.get(e.pointerId);
        if (!last) return;
        fingers.set(e.pointerId, e);
        look(e.clientX - last.clientX, e.clientY - last.clientY);
    });
    for (const end of ['pointerup', 'pointercancel'])
        window.addEventListener(end, e => { if (fingers.delete(e.pointerId)) lift(e.pointerId); });

    function press(id, action) {
        touches.set(id, action);
        if (party) game.PartyControl(touchscreen, action, 1);
        else merge();
    }
    function lift(id) {
        const action = touches.get(id);
        if (!touches.delete(id)) return;
        if (!party) merge();
        else if (![...touches.values()].includes(action)) game.PartyControl(touchscreen, action, 0);
    }
    for (const button of document.querySelectorAll('.touch button, button.touch')) {
        button.onpointerdown = e => {
            if (!editor.hidden || !host.activate()) return;
            e.preventDefault();
            button.setPointerCapture(e.pointerId);
            press(e.pointerId, button.dataset.command || direction[button.dataset.input]);
        };
        button.onlostpointercapture = e => lift(e.pointerId);
        // The page has this button for every game, and only some games open a menu.
        if (escapePauses && button.dataset.command === 'Pause') button.hidden = false;
    }

    $('#keys').onclick = () => {
        resume = host.playing();
        if (resume) host.pause();
        clear();
        render();
        help.showModal();
    };
    // This arrives with the browser's next picture. A key pressed before it already continued the game.
    help.onclose = () => { if (resume && !host.playing()) host.pause(); };
    return { clear, poll, advance, syncText };
}

function settings(game) {
    const { players, party, choices, buttons, escapePauses } = JSON.parse(game.CommandOptions());
    // The player whose bindings the dialog shows.
    let player = 0;
    const get = id => $('#' + id);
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
    let controller = false, saved;

    function status(text, pending = false) {
        message.textContent = text || 'Scroll for more actions.';
        get('swap').hidden = get('cancel-swap').hidden = !pending;
        get('reset-bindings').hidden = pending;
    }

    function apply(data) {
        saved = data;
        if (party) game.PartyBind(player, data);
        for (const code in current) delete current[code];
        Object.assign(current, JSON.parse(data));
        const key = action => label(Object.keys(current).find(code => !isPad(code) && current[code] === action));
        get('jump-key').textContent = key('Jump');
        get('interact-key').textContent = key('Interact');
        if (get('bindings').open) render();
    }

    function commit(data) {
        apply(data);
        const { storage, defaults } = players[player];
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
            commit(game.ChangeBindings(player, saved, from, to, swap));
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
    get('reset-bindings').onclick = () => commit(players[player].defaults);
    get('bindings').addEventListener('close', () => status(''));
    function load(index) {
        player = index;
        const { storage, defaults } = players[player];
        status('');
        try {
            const data = localStorage.getItem(storage);
            apply(data === null ? defaults : game.ChangeBindings(player, data, '', '', false));
        } catch {
            apply(defaults);
            status('Could not read saved controls. Using project defaults.');
        }
        for (const [i, tab] of [...get('binding-players').children].entries()) tab.setAttribute('aria-pressed', i === player);
    }

    if (players.length > 1) {
        get('binding-players').hidden = false;
        get('binding-players').append(...players.map((_, i) => {
            const tab = document.createElement('button');
            tab.textContent = 'Player ' + (i + 1);
            tab.onclick = () => load(i);
            return tab;
        }));
    }
    // The hints on the page name the first player's keys, so that player comes last.
    for (let i = players.length - 1; i >= 0; i--) load(i);
    return { current, buttons, escapePauses, party, render };
}
