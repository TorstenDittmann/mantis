// Workflow tabs: click or use arrow keys to switch the terminal panel.
const tabs = [...document.querySelectorAll('[role="tab"]')];
function select(tab) {
  for (const t of tabs) {
    const on = t === tab;
    t.setAttribute('aria-selected', String(on));
    t.tabIndex = on ? 0 : -1;
    document.getElementById(t.getAttribute('aria-controls')).hidden = !on;
  }
}
tabs.forEach((tab, i) => {
  tab.addEventListener('click', () => select(tab));
  tab.addEventListener('keydown', (e) => {
    const d = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 }[e.key];
    if (!d) return;
    e.preventDefault();
    const next = tabs[(i + d + tabs.length) % tabs.length];
    next.focus();
    select(next);
  });
});

// Hero scrubber: hovering a marker moves the fill and the tick readout.
const marks = [...document.querySelectorAll('[data-tick]')];
const fill = document.querySelector('[data-fill]');
const label = document.querySelector('[data-tick-label]');
function show(mark) {
  for (const m of marks) m.classList.toggle('is-active', m === mark);
  fill.style.width = mark.style.getPropertyValue('--x');
  label.textContent = 'tick ' + mark.dataset.tick.padStart(4, '0');
}
for (const m of marks) {
  m.addEventListener('mouseenter', () => show(m));
  m.addEventListener('focus', () => show(m));
}

// Copy button for the get-started commands, without the prompt characters.
for (const btn of document.querySelectorAll('[data-copy]')) {
  btn.addEventListener('click', async () => {
    const text = document.getElementById(btn.dataset.copy).innerText
      .split('\n').map((l) => l.replace(/^\$ /, '')).join('\n');
    try {
      await navigator.clipboard.writeText(text);
      btn.textContent = 'Copied';
    } catch {
      btn.textContent = 'Select to copy';
    }
    setTimeout(() => (btn.textContent = 'Copy'), 1600);
  });
}
