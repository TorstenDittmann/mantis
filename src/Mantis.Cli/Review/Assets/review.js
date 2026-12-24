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
const writeAddress = addressWriter();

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
    const describe = command => Object.entries(command).map(([key, value]) =>
      key + ' ' + (Array.isArray(value) ? value.join(' + ') : value)).join(' · ');
    const {players, ...rest} = typeof frame.input === 'string' ? {} : frame.input;
    const input = typeof frame.input === 'string' ? frame.input : [describe(rest), ...(players ?? []).map((command, i) =>
      describe(command) && 'player ' + (i + 1) + ': ' + describe(command))].filter(Boolean).join(' · ') || 'Idle';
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
  article.classList.toggle('commands', run.format !== 'mantis.game/1' && project);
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
  inspector?.();
  query.set('tick', tick);
  query.set('view', view);
  byId('pin').href = document.documentElement.dataset.pin + '?' + query;
  if (location.protocol !== 'file:') writeAddress('?' + query);
}

// Scene inspector. Each pick map comes from `mantis pick --map` for the same build, run and tick,
// so a lookup here returns the layers a CLI or MCP pick reports for that pixel.
const inspector = (() => {
  const section = byId('inspect');
  const cameras = JSON.parse(byId('data').textContent).cameras ?? [];
  const maps = [null, null];
  const waiting = {};
  window.mantisPick = (hash, data) => { for (const done of waiting[hash] ?? []) done(data); };
  const ready = Promise.all(runs.map(({pick}, i) => !pick ? null : new Promise((resolve, reject) => {
    const hash = pick.replace(/\.pick\.js$/, '');
    (waiting[hash] ??= []).push(data => resolve(maps[i] = decode(data)));
    const script = document.createElement('script');
    script.src = pick;
    script.onerror = () => reject(new Error('Missing pick map ' + pick));
    document.head.append(script);
  })));
  let selected = /^\d+,\d+$/.test(query.get('pick') ?? '') ? query.get('pick').split(',').map(Number) : null;

  function decode(data) {
    const pixels = new Int32Array(data.width * data.height);
    for (let i = 0, at = 0; i < data.pixels.length; i += 2) {
      pixels.fill(data.pixels[i], at, at + data.pixels[i + 1]);
      at += data.pixels[i + 1];
    }
    return {...data, pixels};
  }

  // The same shape as the hit, layers and truncated fields of a CLI or MCP pick.
  function lookup(run, x, y) {
    const map = maps[run];
    if (!map || x < 0 || y < 0 || x >= map.width || y >= map.height) return null;
    const index = map.pixels[y * map.width + x];
    if (index < 0) return {hit: null, layers: [], truncated: false};
    const signature = map.signatures[index];
    const layers = signature.layers.map(([object, decision]) => ({...map.objects[object], decision}));
    const hit = layers.find(l => l.decision === 'visible' || l.decision === 'blended') ?? null;
    return {hit, layers, truncated: signature.truncated};
  }
  window.mantisInspect = lookup;

  if (!runs.some(item => item.pick) && !cameras.length) return null;
  section.hidden = false;
  const frames = [...section.querySelectorAll('.pick')];
  const colors = new Map();
  function color(id) {
    if (!colors.has(id)) {
      let h = 2166136261;
      for (const c of id) h = Math.imul(h ^ c.charCodeAt(0), 16777619);
      const hue = (h >>> 0) % 360;
      colors.set(id, [hue, 45 + (h >>> 9) % 30, 38 + (h >>> 17) % 22]);
    }
    return colors.get(id);
  }
  function rgb([h, s, l]) {
    s /= 100; l /= 100;
    const f = n => { const k = (n + h / 30) % 12; return 255 * (l - s * Math.min(l, 1 - l) * Math.max(-1, Math.min(k - 3, 9 - k, 1))); };
    return [f(0), f(8), f(4)];
  }

  const images = runs.map(({image}) => {
    if (!image) return null;
    const img = new Image();
    img.src = image;
    img.onload = () => paint();
    return img;
  });

  function paint() {
    frames.forEach((frame, i) => {
      const map = maps[i];
      const canvas = frame.querySelector('canvas');
      frame.hidden = !runs[i].pick;
      if (!map) return;
      canvas.width = map.width;
      canvas.height = map.height;
      const ctx = canvas.getContext('2d');
      const here = map.tick === tick && map.view === view;
      if (here && images[i]?.complete && images[i].naturalWidth) {
        ctx.drawImage(images[i], 0, 0, map.width, map.height);
      } else {
        // An object ID view: one color per object, darker for the surfaces behind a blended one.
        const pixels = ctx.createImageData(map.width, map.height);
        const shades = map.signatures.map(s => {
          const front = s.layers.find(([, d]) => d === 'visible' || d === 'blended');
          if (!front) return [17, 19, 39];
          const c = rgb(color(map.objects[front[0]].objectId));
          return front[1] === 'blended' ? c.map(v => v * .6 + 40) : c;
        });
        for (let p = 0; p < map.pixels.length; p++) {
          const c = map.pixels[p] < 0 ? [17, 19, 39] : shades[map.pixels[p]];
          pixels.data.set([c[0], c[1], c[2], here ? 255 : 90], p * 4);
        }
        ctx.putImageData(pixels, 0, 0);
      }
      if (selected && here) {
        const [x, y] = selected;
        ctx.strokeStyle = '#0d1020';
        ctx.lineWidth = Math.max(3, map.width / 160);
        for (const [stroke, width] of [['#0d1020', ctx.lineWidth], [i ? '#ffc370' : '#7ce6c6', ctx.lineWidth / 2.5]]) {
          ctx.strokeStyle = stroke;
          ctx.lineWidth = width;
          const r = map.width / 64;
          ctx.beginPath();
          ctx.arc(x + .5, y + .5, r, 0, 2 * Math.PI);
          ctx.moveTo(x + .5 - 2 * r, y + .5); ctx.lineTo(x + .5 - r, y + .5);
          ctx.moveTo(x + .5 + r, y + .5); ctx.lineTo(x + .5 + 2 * r, y + .5);
          ctx.moveTo(x + .5, y + .5 - 2 * r); ctx.lineTo(x + .5, y + .5 - r);
          ctx.moveTo(x + .5, y + .5 + r); ctx.lineTo(x + .5, y + .5 + 2 * r);
          ctx.stroke();
        }
      }
    });
  }

  const format = v => Array.isArray(v) ? '[' + v.map(n => typeof n === 'number' ? +n.toFixed(3) : n).join(', ') + ']' :
    typeof v === 'number' ? String(+v.toFixed(3)) : v ?? '—';
  function rows(layer) {
    if (!layer) return [];
    const {source, material: m} = layer;
    const list = [
      ['Stage', layer.stage],
      ['Source', source ? [source.file ?? source.asset, source.part].filter(Boolean).join(' · ') : 'Generated geometry'],
      ['Material', [m.name, m.kind, m.surface !== 'standard' ? m.surface : null].filter(Boolean).join(' · ')],
      ['Base color', format(m.baseColor)],
      ['Metal / rough', format(m.metallic) + ' / ' + format(m.roughness)],
    ];
    if (m.emissive.some(Boolean)) list.push(['Emissive', format(m.emissive)]);
    if (m.tint.some(v => v !== 1)) list.push(['Tint', format(m.tint)]);
    if (m.shader) list.push(['Shader', m.shader]);
    for (const [name, value] of Object.entries(m.parameters ?? {})) list.push([name, format(value)]);
    if (m.alphaMode) list.push(['Alpha', m.alphaMode + (m.doubleSided ? ' · double-sided' : '')]);
    return list;
  }

  // A sphere and a flat swatch from the material factors. Surface functions are not evaluated here.
  function preview(canvas, swatch, m) {
    const size = canvas.width = canvas.height = 96;
    const ctx = canvas.getContext('2d');
    const pixels = ctx.createImageData(size, size);
    const base = [0, 1, 2].map(c => m.baseColor[c] * m.tint[c]);
    const rough = Math.max(.045, m.roughness), a2 = rough ** 4;
    const light = [-.45, .6, .66], len = Math.hypot(...light);
    const L = light.map(v => v / len);
    const H = [L[0], L[1], L[2] + 1].map((v, _, h) => v / Math.hypot(...h));
    const encode = v => 255 * Math.min(1, Math.max(0, v / (1 + v))) ** (1 / 2.2) * 1.08;
    for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
      const nx = (x + .5) / size * 2.2 - 1.1, ny = 1.1 - (y + .5) / size * 2.2, r2 = nx * nx + ny * ny;
      if (r2 > 1) continue;
      const n = [nx, ny, Math.sqrt(1 - r2)];
      const nl = Math.max(0, n[0] * L[0] + n[1] * L[1] + n[2] * L[2]);
      const nh = Math.max(0, n[0] * H[0] + n[1] * H[1] + n[2] * H[2]), nv = Math.max(1e-3, n[2]);
      const d = nh * nh * (a2 - 1) + 1, D = a2 / (Math.PI * d * d);
      const k = (rough + 1) ** 2 / 8, G = nl / (nl * (1 - k) + k) * nv / (nv * (1 - k) + k);
      const color = base.map((b, c) => {
        const f0 = .04 * (1 - m.metallic) + b * m.metallic;
        const vh = Math.max(0, L[0] * H[0] + L[1] * H[1] + (L[2]) * H[2]);
        const F = f0 + (1 - f0) * (1 - vh) ** 5;
        const diffuse = (1 - m.metallic) * b / Math.PI;
        const specular = D * G * F / (4 * nl * nv + 1e-4);
        const ambient = .18 * (diffuse * Math.PI * (1 - m.metallic) + f0 * (1 - rough * .5));
        return (diffuse + specular) * nl * 3.2 + ambient + m.emissive[c];
      });
      pixels.data.set([...color.map(encode), 255], (y * size + x) * 4);
    }
    ctx.putImageData(pixels, 0, 0);
    swatch.style.background = 'rgb(' + base.map(v => 255 * Math.min(1, v) ** (1 / 2.2)).join(',') + ')';
  }

  function describe(i) {
    const box = frames[i].querySelector('.result');
    box.replaceChildren();
    if (!maps[i]) return;
    if (!selected) return box.append(text('p', 'Click either view to pick the same pixel in both runs.'));
    const [x, y] = selected;
    const here = lookup(i, x, y), there = lookup(1 - i, x, y);
    const hit = here?.hit;
    if (!hit) {
      const empty = text('p', 'Pixel ' + x + ', ' + y + ' shows the clear color.');
      empty.className = 'empty';
      return box.append(empty);
    }
    const title = text('h3', hit.objectId);
    title.append(text('small', 'draw ' + hit.draw + ' · instance ' + hit.instance + ' · pixel ' + x + ', ' + y));
    const tagline = text('span', hit.decision);
    tagline.className = 'decision';
    const other = new Map(rows(there?.hit));
    const list = document.createElement('dl');
    if (there?.hit?.objectId !== hit.objectId) title.classList.add('changed');
    for (const [label, value] of rows(hit)) {
      const row = document.createElement('div');
      row.style.display = 'contents';
      const dd = text('dd', value);
      if (there && other.get(label) !== value) dd.classList.add('changed');
      row.append(text('dt', label), dd);
      list.append(row);
    }
    const material = document.createElement('div');
    material.className = 'material';
    const sphere = document.createElement('canvas'), swatch = document.createElement('div');
    swatch.className = 'swatch';
    preview(sphere, swatch, hit.material);
    const note = text('p', hit.material.kind === 'surface' ? 'Preview from factors. The surface function runs only on the GPU.' :
      hit.material.kind === 'mapped' ? 'Preview from factors. Texture maps are not sampled.' : 'Preview from material factors.');
    material.append(sphere, swatch, note);
    const layers = document.createElement('ol');
    layers.className = 'layers';
    for (const layer of here.layers) {
      const item = document.createElement('li');
      item.append(text('b', layer.objectId), ' · ' + layer.decision + (layer.source ? ' · ' + (layer.source.part ?? layer.source.asset) : ''));
      layers.append(item);
    }
    if (here.truncated) layers.append(text('li', 'More surfaces cross this pixel.'));
    box.append(title, tagline, material, list, text('h2', 'Along the ray'), layers);
  }

  function choose(event, i) {
    const map = maps[i];
    if (!map || map.tick !== tick || map.view !== view) return;
    const canvas = event.currentTarget;
    const rect = canvas.getBoundingClientRect();
    const x = Math.min(map.width - 1, Math.floor((event.clientX - rect.left) / rect.width * map.width));
    const y = Math.min(map.height - 1, Math.floor((event.clientY - rect.top) / rect.height * map.height));
    select(x, y);
  }

  function select(x, y) {
    selected = [x, y];
    query.set('pick', x + ',' + y);
    byId('pin').href = document.documentElement.dataset.pin + '?' + query;
    if (location.protocol !== 'file:') writeAddress('?' + query);
    refresh();
  }
  window.mantisSelect = select;
  frames.forEach((frame, i) => frame.querySelector('canvas').onclick = event => choose(event, i));

  const list = byId('cameras');
  const buttons = cameras.map(camera => {
    const button = text('button', camera.name);
    button.title = 'Tick ' + camera.tick + ' · ' + camera.view.toUpperCase() + (camera.yaw ? ' · yaw ' + camera.yaw : '') +
      (camera.width ? ' · ' + camera.width + '×' + camera.height : '');
    button.onclick = () => { view = camera.view; seek(camera.tick); };
    list.append(button);
    return [button, camera];
  });
  const name = byId('camera-name');
  const command = () => {
    const size = maps.find(Boolean);
    return 'mantis bookmark --project . ' + (name.value.trim() || 'review') + ' --tick ' + tick + ' --view ' + view +
      (yaw ? ' --yaw ' + yaw : '') + (size ? ' --width ' + size.width + ' --height ' + size.height : '');
  };
  name.oninput = () => byId('camera-command').textContent = command();
  byId('camera-copy').onclick = () => navigator.clipboard?.writeText(command()).catch(() => {});

  function refresh() {
    const map = maps.find(Boolean);
    const here = map && map.tick === tick && map.view === view;
    byId('pick-hint').textContent = !runs.some(item => item.pick) ? 'No pick maps attached.' :
      !map ? 'Loading pick maps…' : here ? 'Click a view to pick. Both runs use the same pixel.' :
      'Pick maps cover tick ' + map.tick + ' · ' + map.view.toUpperCase() + '.';
    for (const [button, camera] of buttons) button.setAttribute('aria-pressed', camera.tick === tick && camera.view === view);
    byId('camera-command').textContent = command();
    paint();
    for (let i = 0; i < 2; i++) {
      if (here) describe(i);
      else frames[i].querySelector('.result').replaceChildren();
    }
  }
  ready.then(refresh, error => byId('pick-hint').textContent = error.message);
  return refresh;
})();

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
