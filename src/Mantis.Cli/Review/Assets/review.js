'use strict';
const byId = id => document.getElementById(id);
const { runs, difference, map, web, beforeWeb, yaw, tick: initialTick, view: initialView } =
  JSON.parse(byId('data').textContent, (_, value, context) =>
    typeof value === 'number' && !Number.isSafeInteger(value) && context?.source && /^-?\d+$/.test(context.source)
      ? BigInt(context.source) : value);
const project = !map;
const title = project ? runs[0].run.scenario : 'Locked gate';
byId('scenario').textContent = title;
document.title = title + ' · Mantis replay review';
document.body.classList.toggle('project', project);
document.querySelector('.views').hidden = project && !web && !beforeWeb && !runs.some(item => item.image);
const query = new URLSearchParams(location.search);
const last = Math.max(...runs.map(({run}) => run.tick));
const first = byId('first');
const slider = byId('scrub');
const tickBox = byId('tick');
let tick = initialTick;
let view = ['2d', '3d'].includes(query.get('view')) ? query.get('view') : initialView;

function text(tag, value) {
  const node = document.createElement(tag);
  node.textContent = value;
  return node;
}

const points = [];
for (let t = 0; t <= last; t++) {
  if (runs.some(({run}) => run.frames[t]?.events.length)) points.push(t);
}
if (points.length <= 160) {
  for (const t of points) {
    const mark = document.createElement('i');
    mark.style.left = (100 * t / (last || 1)) + '%';
    if (t === difference?.tick) mark.className = 'current';
    byId('markers').append(mark);
  }
}
tickBox.max = slider.max = last;
tickBox.style.width = Math.max(3, String(last).length) + 'ch';
tickBox.onchange = () => seek(tickBox.valueAsNumber);
slider.oninput = () => seek(slider.valueAsNumber);
byId('back').onclick = () => seek(tick - 1);
byId('forward').onclick = () => seek(tick + 1);
byId('prev').onclick = () => seek(points.findLast(t => t < tick));
byId('next').onclick = () => seek(points.find(t => t > tick));
for (const mode of ['2d', '3d']) byId('view' + mode).onclick = () => { view = mode; seek(tick); };
document.addEventListener('keydown', e => {
  if (e.target.tagName === 'INPUT' || e.altKey || e.ctrlKey || e.metaKey) return;
  if (e.key === 'ArrowRight') seek(tick + 1);
  if (e.key === 'ArrowLeft') seek(tick - 1);
});

if (difference) {
  const {tick, objectId, field, expected, actual} = difference;
  const brief = value => {
    const display = field.startsWith('events[') && value?.kind ?
      [value.kind, value.reason].filter(Boolean).join(' · ') :
      JSON.stringify(value, (_, n) => typeof n === 'bigint' ? String(n) : n);
    return !display ? '—' : display.length > 48 ? display.slice(0, 45) + '…' : display;
  };
  first.append(text('b', 'First change · tick ' + tick),
    text('span', objectId + '.' + field + '   ' + brief(expected) + ' → ' + brief(actual)));
  first.title = 'Jump to the first difference';
  first.onclick = () => seek(tick);
} else {
  first.textContent = 'No differences across ' + last + ' ticks';
  first.disabled = true;
}

// Use an unambiguous path for each leaf. A key named "a.b" is distinct from the child b of a.
function flatten(state) {
  const leaves = new Map();
  function visit(value, path) {
    const entries = value && typeof value === 'object' ? Object.entries(value) : [];
    if (!entries.length) {
      if (path) leaves.set(path, typeof value === 'bigint' ? String(value) : JSON.stringify(value));
      return;
    }
    for (const [key, child] of entries) {
      const suffix = Array.isArray(value) ? '[' + key + ']' :
        /^[a-zA-Z_$][\w$]*$/.test(key) ? (path ? '.' : '') + key : '[' + JSON.stringify(key) + ']';
      visit(child, path + suffix);
    }
  }
  visit(state, '');
  return leaves;
}

function inspectState() {
  const [before, after] = runs.map(({run}) => flatten(run.frames[tick]?.state));
  const fields = new Set([...before.keys(), ...after.keys()]);
  const needle = byId('filter').value.toLowerCase();
  const onlyChanges = byId('changes').checked;
  const rows = document.createDocumentFragment();
  let changed = 0;
  for (const path of fields) {
    const a = before.get(path), b = after.get(path);
    if (a !== b) changed++;
    if ((onlyChanges && a === b) || !path.toLowerCase().includes(needle)) continue;
    const row = document.createElement('tr');
    row.classList.toggle('changed', a !== b);
    const name = text('th', path);
    name.scope = 'row';
    row.append(name, text('td', a ?? '—'), text('td', b ?? '—'));
    rows.append(row);
  }
  byId('counts').textContent = changed + ' of ' + fields.size + ' changed';
  byId('empty').hidden = rows.childElementCount > 0;
  byId('values').replaceChildren(rows);
}

if (project) {
  byId('state').hidden = false;
  byId('filter').oninput = byId('changes').onchange = inspectState;
}

function summary(frame) {
  if (!frame) return [];
  const s = frame.state;
  if (project) {
    const input = typeof frame.input === 'string' ? frame.input :
      Object.entries(frame.input).map(([key, value]) =>
        key + ' ' + (Array.isArray(value) ? value.join(' + ') : value)).join(' · ') || 'Idle';
    return [input, Object.keys(s).length, frame.events.length, frame.completed ? 'Complete' : 'Running'];
  }
  const gate = s.gate === 'opening' ? 'opening → ' + s.opensAt : s.gate + (s.opensAt == null ? '' : ' @ ' + s.opensAt);
  return [frame.input, '(' + s.x + ', ' + s.y + ')', s.key, gate];
}

const panels = runs.map(({run, trace, image, capture}, i) => {
  const article = byId(i ? 'after' : 'before');
  const preview = i ? web : beforeWeb;
  article.append(byId('panel').content.cloneNode(true));
  const get = selector => article.querySelector(selector);
  article.classList.toggle('commands', run.format === 'mantis.game/2');
  get('.tag').textContent = i ? 'After' : 'Before';
  get('.delay').textContent = project ? 'Seed ' + run.seed : run.delay + '-tick delay';
  const labels = project ? ['Input', 'Objects', 'Events', 'Status'] : ['Input', 'Player', 'Key', 'Gate'];
  const details = labels.map(label => {
    const row = document.createElement('div');
    const value = document.createElement('dd');
    value.className = label.toLowerCase();
    row.append(text('dt', label), value);
    get('dl').append(row);
    return value;
  });
  const build = 'Build ' + run.build.split('/').map(id => id.slice(0, 7)).join('/');
  get('.build').title = run.build;
  get('.trace').href = trace;
  if (image) get('.native').href = get('img').src = image;

  return () => {
    const frame = run.frames[tick];
    const other = runs[1-i].run.frames[tick];
    const showCapture = !!image && tick === initialTick && view === initialView;
    const captureTick = runs.some(item => item.image) && tick === initialTick && view === initialView;
    get('.scene').hidden = project && !captureTick;
    get('.native').hidden = !showCapture;
    get('canvas').hidden = project || !frame || showCapture;
    get('.ended').hidden = !!frame && (!project || showCapture);
    const ended = 'Trace ends at tick ' + run.tick;
    get('.ended').textContent = frame ? 'No capture for this run' : ended;
    get('.mode').textContent = !frame ? ended : showCapture ? 'Native · ' + capture.driver :
      project ? 'Run ' + run.runId.slice(0, 8) : 'State diagram · ' + view.toUpperCase();
    get('.build').textContent = build + (showCapture && capture.rendererBuild ? ' · Renderer ' + capture.rendererBuild.slice(0, 7) : '');
    get('.mode').title = showCapture && capture.rendererBuild ? 'Renderer ' + capture.rendererBuild : '';
    if (!project && frame && !showCapture) diagram(get('canvas'), frame.state);

    const here = summary(frame), there = summary(other);
    details.forEach((field, index) => {
      field.textContent = here[index] ?? '—';
      field.classList.toggle('changed', !!other && here[index] !== there[index]);
    });
    const log = get('ol');
    log.replaceChildren();
    for (const [index, e] of (frame?.events ?? []).entries()) {
      const row = text('li', e.kind);
      row.append(text('span', e.objectId + (e.reason ? ' · ' + e.reason : '')));
      const peer = other?.events[index];
      row.classList.toggle('changed', e.kind !== peer?.kind || e.objectId !== peer?.objectId || e.reason !== peer?.reason);
      log.append(row);
    }
    if (!log.childElementCount) log.append(text('li', frame ? 'No events' : '—'));
    get('.play').hidden = !preview || !frame || location.protocol === 'file:';
    if (preview && frame) {
      const link = new URLSearchParams({trace: '../' + trace, tick, view});
      if (!project) link.set('delay', run.delay);
      if (yaw || query.has('yaw')) link.set('yaw', query.get('yaw') ?? yaw);
      get('.play').href = preview + 'index.html?' + link;
      get('.play span').textContent = 'Play ' + article.id + ' at tick ' + tick;
    }
  };
});

function seek(requested) {
  if (Number.isInteger(requested)) tick = Math.min(Math.max(requested, 0), last);
  slider.value = tickBox.value = tick;
  slider.style.setProperty('--pct', 100 * tick / (last || 1) + '%');
  byId('back').disabled = tick === 0;
  byId('forward').disabled = tick === last;
  byId('prev').disabled = !points.length || tick <= points[0];
  byId('next').disabled = !points.length || tick >= points.at(-1);
  for (const mode of ['2d','3d']) byId('view' + mode).setAttribute('aria-pressed', mode === view);
  byId('clock').textContent = 'Tick ' + tick + ' / ' + last + '  ·  ' + (tick / 60).toFixed(3) + ' s';
  for (const paint of panels) paint();
  if (project) inspectState();
  query.set('tick', tick);
  query.set('view', view);
  byId('pin').href = document.documentElement.dataset.pin + '?' + query;
  if (location.protocol !== 'file:') history.replaceState(null, '', '?' + query);
}

const availability = byId('availability');
availability.textContent = !web && !beforeWeb ? 'Replay only · No web build attached.' : location.protocol === 'file:' ?
  'Serve this folder over HTTP to play the web build.' : 'Web preview · Gameplay is checked against the selected trace.';
if (runs.some(run => run.image)) {
  const jump = text('button', 'Native capture · tick ' + initialTick + ' · ' + initialView.toUpperCase());
  jump.onclick = () => { view = initialView; seek(initialTick); };
  availability.append('  ', jump);
}
seek(query.has('tick') && /^\d+$/.test(query.get('tick')) ? Number(query.get('tick')) : initialTick);

// A diagram of recorded state, independent of the native renderer and the optional Wasm build.
function diagram(canvas, state) {
  const ctx = canvas.getContext('2d');
  const iso = view === '3d';
  const ink = '#12142a', gold = '#ffc474', mint = '#79ffda', cream = '#fff2da';
  ctx.setTransform(2, 0, 0, 2, 640, 360);
  ctx.lineJoin = 'round';
  ctx.lineCap = 'round';
  const sky = ctx.createRadialGradient(0, 10, 0, 0, 0, 360);
  sky.addColorStop(0, '#3b3b68');
  sky.addColorStop(1, '#14172d');
  ctx.fillStyle = sky;
  ctx.fillRect(-320, -180, 640, 360);
  for (let i = 0; i < 96; i++) {
    const x = (i * 97) % 640 - 320, y = (i * i * 59) % 359 - 180;
    ctx.fillStyle = i % 3 ? '#999bee59' : '#f8ddb292';
    ctx.fillRect(x, y, 1.7, 1.7);
    if (i % 6 === 1) {
      ctx.fillRect(x - 2, y, 6, 1.5);
      ctx.fillRect(x, y - 3, 1.5, 8);
    }
  }
  function shape(points, fill, line = ink, width = 2) {
    ctx.beginPath();
    for (const point of points) ctx.lineTo(...point);
    if (fill) { ctx.closePath(); ctx.fillStyle = fill; ctx.fill(); }
    ctx.strokeStyle = line;
    ctx.lineWidth = width;
    ctx.stroke();
  }
  function oval(x, y, rx, ry, fill) {
    ctx.beginPath();
    ctx.ellipse(x, y, rx, ry, 0, 0, 2*Math.PI);
    ctx.fillStyle = fill;
    ctx.fill();
  }

  const [a,b,c,d] = iso ? [55, 14, -33, 37] : [61, 0, 0, 61];
  function tile(height, fill, rim) {
    ctx.save();
    ctx.transform(a, b, c, d, 0, -height);
    const r = .49;
    shape([[-r,-r],[r,-r],[r,r],[-r,r]], fill, rim, .025);
    ctx.restore();
  }
  oval(0, iso ? 73 : 130, 206, iso ? 81 : 42, '#070b204f');
  map.forEach((row, j) => [...row].forEach((item, i) => {
    const x = i - (row.length - 1) / 2, y = j - (map.length - 1) / 2;
    ctx.save();
    ctx.translate(x*a + y*c, x*b + y*d);
    const wall = item === '#';
    const h = wall ? (iso ? (j > 1 ? 8 : 23) : 5) : 0;
    if (iso) {
      const p = [(a-c)/2, (b-d)/2], q = [(a+c)/2, (b+d)/2];
      const left = [-p[0],-p[1]], offset = ([x,y], n) => [x, y+n];
      for (const [from,to,color] of [[left,q,'#343652'],[q,p,'#252641']]) {
        shape([offset(from, -h), offset(to, -h), offset(to, 18), offset(from, 18)], color, ink, 1.2);
      }
    }
    const base = wall ? '#6c7295' : (i+j)%2 ? '#454966' : '#494e70';
    tile(h, base, ink);
    if (wall) {
      ctx.save();
      ctx.scale(.89,.89);
      tile(h/.89, (i+j)%2 ? '#787ca5' : '#8084aa', '#a3a3c6');
      ctx.restore();
    }
    if (item === 'E') {
      ctx.shadowColor = mint;
      ctx.shadowBlur = 24;
      shape([[0,-20],[18,-3],[0,14],[-18,-3]], '#17454f', mint, 3);
      shape([[-4,-10],[4,-3],[-4,4]], null, mint, 4);
    }
    if (item === 'K' && state.key === 'on-floor') {
      oval(0,13,16,4,ink);
      shape([[-12,7],[4,-9],[-12,7],[-8,11]], null, gold, 6);
      oval(7,-11,10,10,gold);
      oval(7,-11,5,5,ink);
    }
    if (item === 'G' && state.gate !== 'open') {
      ctx.save();
      ctx.transform(1,0,c/d,1,0,0);
      shape([[0,-d/2],[0,d/2]], null, ink, 18);
      shape([[0,-d/2],[0,d/2]], null, gold, 7);
      for (const y of [-d/2, d/2]) shape([[-9,y],[9,y]], null, gold, 5);
      ctx.restore();
      oval(0,0,15,15,ink);
      oval(0,0,12,12,gold);
      if (state.gate === 'locked') {
        oval(0,-2,4,4,ink);
        shape([[0,-1],[0,6]], null, ink, 3);
      } else shape([[0,-7],[0,0],[5,3]], null, ink, 3);
    }
    if (i === state.x && j === state.y) {
      oval(0,13,21,6,'#1313279e');
      shape([[-10,-4],[-19,8],[-32,4],[-22,-3]], '#ff895b');
      shape([[-11,-6],[-12,11],[12,11],[11,-6]], gold, ink, 3);
      oval(0,-13,21,19,ink);
      oval(0,-13,18,16,cream);
      oval(4,-10,14,10,ink);
      for (const x of [1,10]) oval(x,-10,1.8,3.4,gold);
      shape([[0,-29],[-4,-37],[-12,-38],[0,-29],[8,-40],[9,-32]], mint, mint, 2);
    }
    ctx.restore();
  }));
}
