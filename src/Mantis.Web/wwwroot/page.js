// `mantis export web --player` marks its page, which shows the game alone. See docs/player-page.md.
export const player = document.querySelector('meta[name=mantis-page]')?.content === 'player';

// The engine's page has every control. A player's page has the ones that its author wants, and the scripts keep the
// others as elements that nobody sees.
const spares = new Map();
export function $(selector) {
    const found = document.querySelector(selector);
    if (found || !player) return found;
    if (!spares.has(selector)) spares.set(selector, document.createElement('div'));
    return spares.get(selector);
}

// Wait for a click on #start, if the page has one. It lets the sound play and takes the pointer.
export async function start(canvas, draw) {
    const button = document.querySelector('#start');
    if (!button) return;
    const resized = new ResizeObserver(draw);
    resized.observe(canvas);
    document.body.classList.add('waiting');
    button.focus({ preventScroll: true });
    await new Promise(done => { button.onclick = done; });
    resized.disconnect();
    document.body.classList.remove('waiting');
    if (canvas.dataset.pointer !== 'free' && matchMedia('(pointer: fine)').matches && document.body.classList.contains('commands'))
        canvas.requestPointerLock?.()?.catch(() => {});
}

// Mark the page while nobody moves the pointer, so that it can hide the pointer and its buttons, and give the
// keyboard back to the game after a click on one of them.
export function quiet(canvas) {
    let timer;
    const wake = () => {
        document.body.classList.remove('idle');
        clearTimeout(timer);
        timer = setTimeout(() => document.body.classList.add('idle'), 2500);
    };
    document.addEventListener('pointermove', wake);
    document.addEventListener('pointerdown', wake);
    $('nav').addEventListener('click', () => canvas.focus({ preventScroll: true }));
    canvas.focus({ preventScroll: true });
    wake();
}
