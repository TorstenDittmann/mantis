'use strict';
const catalog = {
  breakwater: {
    title: 'Breakwater', genre: 'Tactical stealth', icon: 'lighthouse',
    objective: 'Slip past the harbor patrols, steal the intel and make it back to the dock.',
    action: 'Interact or pulse',
    tip: 'Use the action button by the barricade to breach it, or by the case to take it. Elsewhere, a pulse stuns nearby guards.',
    alt: 'A lighthouse illuminates the harbor as guards patrol between warehouses.'
  },
  starfall: {
    title: 'Starfall', genre: 'Arcade shooter', icon: 'ship',
    objective: 'Weave through enemy fire, collect shards and take down the Crown.',
    action: 'Pulse',
    tip: 'Your ship fires automatically. Pick up shards to repair your hull and boost your guns. Pulse to clear incoming shots.',
    alt: 'A starfighter faces enemy ships above the glowing rim of a planet.'
  },
  'locked-gate': {
    title: 'The Locked Gate', genre: 'Puzzle', icon: 'key',
    objective: 'Find the golden key, unlock the gate and step through the glowing portal.',
    action: 'Use gate',
    tip: 'Walk onto the key to pick it up. Stand beside the gate to unlock it, then wait for the bars to clear.',
    alt: 'A tiny adventurer, a gold key and a mint portal share a floating stone courtyard.'
  }
};

const $ = selector => document.querySelector(selector);
const root = document.documentElement;
const games = root.dataset.games.split(' ');
const controls = $('dialog');
const choices = games.map((slug, index) => {
  const {title, genre, icon} = catalog[slug];
  const card = document.createElement('button');
  card.className = slug;
  card.innerHTML = '<svg aria-hidden="true"><use href="#' + icon + '"/></svg>' +
    '<span><strong>' + title + '</strong><small>' + genre + '</small></span>' +
    '<kbd aria-hidden="true">' + (index + 1) + '</kbd>';
  card.setAttribute('aria-keyshortcuts', String(index + 1));
  card.onclick = () => select(index);
  $('#choices').append(card);
  return card;
});

let selected = 0;
function select(index) {
  selected = (index + games.length) % games.length;
  const slug = games[selected], game = catalog[slug];
  root.dataset.selected = slug;
  choices.forEach((card, i) => card.setAttribute('aria-pressed', selected === i));
  $('#title').textContent = game.title;
  $('.genre').textContent = game.genre;
  $('#objective').textContent = game.objective;
  $('#cover').src = slug + '.png';
  $('#cover').alt = game.alt;
  $('#tip').textContent = game.tip;
  for (const label of document.querySelectorAll('.action')) label.textContent = game.action;
  $('#play').href = slug + '/index.html';
  $('#watch').href = slug + '/index.html?replay=1';
  if (location.protocol !== 'file:') history.replaceState(null, '', '#' + slug);
}

$('.help').onclick = () => controls.showModal();
$('#close').onclick = () => controls.close();
$('#prev').onclick = () => select(selected - 1);
$('#next').onclick = () => select(selected + 1);
document.addEventListener('keydown', event => {
  if (controls.open || event.altKey || event.metaKey || event.ctrlKey) return;
  if (event.key === 'ArrowRight') select(selected + 1);
  else if (event.key === 'ArrowLeft') select(selected - 1);
  else if (/^[1-3]$/.test(event.key) && Number(event.key) <= games.length) select(Number(event.key) - 1);
  else return;
  if (choices.includes(document.activeElement)) choices[selected].focus();
});

function selectFromLink() {
  select(Math.max(0, games.indexOf(location.hash.slice(1))));
}
window.addEventListener('hashchange', selectFromLink);
selectFromLink();
