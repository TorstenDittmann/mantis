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
