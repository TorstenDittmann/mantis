// The starter game that `mantis new` writes, ported from templates/game/Game.cs and Harbor.cs.
(() => {
  const W = 7, H = 5, DUCKS = [[1, 2], [4, 0], [6, 3]], REEFS = [[0, 0], [2, 1], [2, 3], [5, 2], [4, 4]];
  const REPLAY = { 15: 'use', 30: 'west', 45: 'use', 60: 'east', 75: 'north', 90: 'north', 105: 'use', 120: 'east', 135: 'east', 150: 'south', 165: 'south', 180: 'east', 195: 'south', 210: 'use' };
  const DIR = { north: [0, -1], south: [0, 1], east: [1, 0], west: [-1, 0] };
  class Harbor {
    constructor(range = 1, o = {}) { this.range = range; this.ducks = o.ducks || DUCKS; this.reefs = o.reefs || REEFS; this.reset(); }
    reset() { this.tick = 0; this.boat = [3, 2]; this.last = [3, 2]; this.saved = this.ducks.map(() => false); this.rescued = 0; this.signal = ''; this.until = 0; this.events = []; }
    get complete() { return this.ducks.length > 0 && this.rescued === this.ducks.length; }
    emit(kind, id, reason) { this.events.push({ tick: this.tick, kind, id, reason }); }
    say(t) { this.signal = t; this.until = this.tick + 36; }
    step(input) {
      if (this.complete) return;
      this.tick++; this.last = this.boat;
      if (!input) return;
      if (input === 'use') {
        for (let i = 0; i < this.ducks.length; i++) {
          const d = Math.abs(this.ducks[i][0] - this.boat[0]) + Math.abs(this.ducks[i][1] - this.boat[1]);
          if (this.saved[i] || d > this.range) continue;
          this.saved[i] = true; this.rescued++; this.emit('rescued', 'duck-' + (i + 1));
          if (this.complete) this.emit('completed', 'goal');
          this.say('SAVED'); return;
        }
        this.emit('rescue-missed', 'player', 'out-of-range'); this.say('CLOSER'); return;
      }
      const [dx, dy] = DIR[input], n = [this.boat[0] + dx, this.boat[1] + dy];
      const at = l => l.findIndex(p => p[0] === n[0] && p[1] === n[1]), duck = at(this.ducks);
      if (n[0] < 0 || n[0] >= W || n[1] < 0 || n[1] >= H) this.emit('move-blocked', 'shore', 'boundary');
      else if (at(this.reefs) >= 0) this.emit('move-blocked', 'reef', 'solid');
      else if (duck >= 0 && !this.saved[duck]) this.emit('move-blocked', 'duck-' + (duck + 1), 'rescue-first');
      else { this.boat = n; this.until = 0; this.emit('moved', 'player'); return; }
      this.say(duck >= 0 ? 'RESCUE' : 'BLOCKED');
    }
    get status() { return this.complete ? 'ALL SAFE' : this.tick < this.until ? this.signal : 'RESCUE'; }
    state() {
      const s = { player: { x: this.boat[0], y: this.boat[1] }, goal: { rescued: this.rescued, total: this.ducks.length, completed: this.complete } };
      this.ducks.forEach((d, i) => s['duck-' + (i + 1)] = { x: d[0], y: d[1], rescued: this.saved[i] });
      return s;
    }
    snap() { return { tick: this.tick, boat: [...this.boat], last: [...this.last], saved: [...this.saved], rescued: this.rescued, status: this.status, state: this.state(), input: REPLAY[this.tick] || 'none' }; }
    static run(range, until = 210) { const g = new Harbor(range), out = [g.snap()]; while (g.tick < until && !g.complete) { g.step(REPLAY[g.tick + 1]); out.push(g.snap()); } out.events = g.events; while (out.length <= until) out.push(out[out.length - 1]); return out; }
    static diff(a, b) { for (let t = 0; t < a.length; t++) for (const o in a[t].state) for (const f in a[t].state[o]) if (a[t].state[o][f] !== b[t].state[o][f]) return { tick: t, object: o, field: f, before: a[t].state[o][f], after: b[t].state[o][f] }; return null; }
  }
  Harbor.REPLAY = REPLAY;
  // Fixed positions let the surface shimmer without generating the same random field every frame.
  let seed = 7;
  const random = () => (seed = seed * 16807 % 2147483647) / 2147483647;
  const waves = [[], []];
  for (let i = 0; i < 170; i++)
    waves[i % 6 ? 0 : 1].push({ x: random() * 21 - 10.5, z: random() * 16 - 8, length: .1 + random() * .6, phase: i });
  // Each piece is a box, as in the engine's version.
  const hex = (c, k) => `rgb(${Math.min(255, (c >> 16) * k) | 0},${Math.min(255, (c >> 8 & 255) * k) | 0},${Math.min(255, (c & 255) * k) | 0})`;
  function draw(cv, snap, o = {}) {
    const r = cv.getBoundingClientRect(), dpr = Math.min(2, devicePixelRatio || 1), w = r.width, h = r.height; if (!w || !h) return;
    if (cv.width !== (w * dpr | 0) || cv.height !== (h * dpr | 0)) { cv.width = w * dpr | 0; cv.height = h * dpr | 0; }
    const c = cv.getContext('2d'); c.setTransform(dpr, 0, 0, dpr, 0, 0);
    const yaw = (o.yaw || 0) + .32, flat = o.flat, t = o.time || 0, size = Math.max(flat ? 6.4 : 7.4, 8.4 / (w / h)), k = h / size;
    const cy = Math.cos(yaw), sy = Math.sin(yaw), q = Math.SQRT1_2;
    const P = flat ? (x, y, z) => [w / 2 + x * k, h / 2 + (z * .94 - y * .33) * k] : (x, y, z) => { const X = x * cy - z * sy, Z = x * sy + z * cy; return [w / 2 + X * k, h / 2 + (Z * q - y * q) * k]; };
    const depth = (x, z) => flat ? z : x * sy + z * cy;
    const poly = (pts, f) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.fillStyle = f; c.fill(); c.strokeStyle = f; c.lineWidth = .6; c.stroke(); };
    const box = (x, y, z, W, H, D, col, a = 0) => {
      const ca = Math.cos(a), sa = Math.sin(a), pt = (i, j, l) => { const X = i * W / 2, Z = l * D / 2; return P(x + X * ca + Z * sa, y + j * H / 2, z - X * sa + Z * ca); };
      const face = (nx, nz, pts, s) => { const X = nx * ca + nz * sa, Z = -nx * sa + nz * ca; if ((flat ? Z : X * sy + Z * cy) > .01) poly(pts, hex(col, s + .12 * X)); };
      face(1, 0, [pt(1, -1, -1), pt(1, 1, -1), pt(1, 1, 1), pt(1, -1, 1)], .74); face(-1, 0, [pt(-1, -1, -1), pt(-1, 1, -1), pt(-1, 1, 1), pt(-1, -1, 1)], .66);
      face(0, 1, [pt(-1, -1, 1), pt(1, -1, 1), pt(1, 1, 1), pt(-1, 1, 1)], .82); face(0, -1, [pt(-1, -1, -1), pt(1, -1, -1), pt(1, 1, -1), pt(-1, 1, -1)], .7);
      poly([pt(-1, 1, -1), pt(1, 1, -1), pt(1, 1, 1), pt(-1, 1, 1)], hex(col, 1));
    };
    if (o.sea !== null) {
      const g = c.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, o.sea?.[0] || '#167fab');
      g.addColorStop(1, o.sea?.[1] || '#0a376e');
      c.fillStyle = g;
      c.fillRect(0, 0, w, h);
      c.lineWidth = Math.max(1, k * .035);
      waves.forEach((group, i) => {
        c.strokeStyle = i ? '#61ceea' : 'rgba(40,150,200,.6)';
        c.beginPath();
        for (const wave of group) {
          const shimmer = Math.sin(t * .9 + wave.phase) * .08;
          c.moveTo(...P(wave.x + shimmer, -.17, wave.z));
          c.lineTo(...P(wave.x + wave.length, -.17, wave.z));
        }
        c.stroke();
      });
      poly([P(-3.6, -.4, -2.6), P(3.6, -.4, -2.6), P(3.6, -.4, 2.6), P(-3.6, -.4, 2.6)], '#062f6066');
    } else c.clearRect(0, 0, w, h);
    box(0, -.11, 0, 7.24, .16, 5.24, 0x85e3df);
    for (let x = -3; x <= 3; x++) for (let z = -2; z <= 2; z++) { const a = [[-.5, -.5], [.5, -.5], [.5, .5], [-.5, .5]].map(p => P(x + p[0], 0, z + p[1])); poly(a, (x + z) % 2 ? '#26bfcb' : '#23c9c4'); }
    const things = [];
    if (o.hover) { const [X, Y] = o.hover; poly([[-.5, -.5], [.5, -.5], [.5, .5], [-.5, .5]].map(p => P(X - 3 + p[0], 0, Y - 2 + p[1])), 'rgba(255,255,255,.55)'); }
    (o.reefs || REEFS).forEach(([X, Y], ri) => { const x = X - 3, z = Y - 2; things.push([depth(x, z), () => {
      box(x, .02, z, .97, .03, .9, 0xebfffa); box(x, .09, z, .9, .12, .8, 0xffc873); box(x, .17, z, .7, .06, .66, 0x89da68); box(x - .29, .24, z + .22, .22, .16, .22, 0x688598);
      if (o.reefs ? ri === 0 : X === 0) { for (let i = 0; i < 5; i++) box(x, .3 + i * .22, z, .52 - i * .04, .22, .52 - i * .04, i % 2 ? 0xff4e3d : 0xfff9dd); box(x, 1.35, z, .59, .1, .59, 0x132747); box(x, 1.53, z, .32, .3, .32, 0xffcf31); box(x, 1.71, z, .49, .11, .49, 0xff4e3d); box(x, 1.83, z, .21, .14, .21, 0xff4e3d); }
      else { box(x, .48, z, .1, .57, .1, 0x995232); for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3 + z * .4; box(x + .21 * Math.cos(a), .71 + i * .012, z - .21 * Math.sin(a), .46, .075, .16, i % 2 ? 0x51ce62 : 0x079163, a); } box(x, .81, z, .17, .16, .17, 0xc0ee51); } }]); });
    (o.ducks || DUCKS).forEach(([X, Y], i) => { if (snap.saved[i]) return; const x = X - 3, z = Y - 2, y = .13 + .03 * Math.sin(t * 3 + i); things.push([depth(x, z), () => {
      c.save(); c.strokeStyle = '#fff'; c.lineWidth = Math.max(1, k * .03); c.setLineDash([k * .09, k * .07]); c.beginPath(); for (let a = 0; a <= 6.4; a += .2) { const p = P(x + Math.cos(a) * .42, .01, z + Math.sin(a) * .42); a ? c.lineTo(...p) : c.moveTo(...p); } c.stroke(); c.restore();
      box(x, y, z, .48, .22, .34, 0xffcf31); box(x - .24, y + .12, z, .12, .14, .2, 0xf2b81f); box(x + .12, y + .26, z, .28, .28, .28, 0xffdc4a); box(x + .31, y + .24, z, .14, .08, .16, 0xff8a2b); box(x + .19, y + .31, z + .14, .06, .07, .02, 0x132747); }]); });
    const last = o.previous?.boat || snap.last, f = o.blend ?? 1, bx = last[0] + (snap.boat[0] - last[0]) * f - 3, bz = last[1] + (snap.boat[1] - last[1]) * f - 2;
    if (f < 1 && (last[0] !== snap.boat[0] || last[1] !== snap.boat[1])) {
      const dx = snap.boat[0] - last[0], dz = snap.boat[1] - last[1];
      c.beginPath();
      for (const side of [-1, 1]) {
        c.moveTo(...P(bx + side * dz * .28, .01, bz - side * dx * .28));
        c.lineTo(...P(bx - dx * .72 + side * dz * .46, .01, bz - dz * .72 - side * dx * .46));
      }
      c.strokeStyle = `rgba(239,255,250,${Math.sin(f * Math.PI)})`;
      c.lineWidth = k * .05;
      c.stroke();
    }
    things.push([depth(bx, bz) + .05, () => { const y = .18 + .033 * Math.sin(t * 4), x = bx, z = bz; box(x, .03, z, .89, .035, .68, 0x118496); box(x, y, z, .83, .24, .55, 0xff4e3d); box(x, y + .14, z, .79, .06, .58, 0xfff9dd); box(x, y + .34, z, .42, .3, .38, 0xfff9dd); box(x, y + .36, z, .43, .12, .39, 0x132747); box(x, y + .47, z, .5, .07, .44, 0xff4e3d); box(x + .24, y + .58, z, .12, .35, .16, 0x132747); box(x - .06, y + .51, z, .08, .015, .27, 0xfff9dd); box(x - .06, y + .51, z, .27, .015, .08, 0xfff9dd); for (let i = 0; i < 3; i++) { const a = (i / 3 + t * .67) % 1, s = .12 * (1 - a); box(x + .24 + a * .3, y + .87 + a * .43, z, s, s, s, 0xfff9dd); } }]);
    things.sort((a, b) => a[0] - b[0]).forEach(x => x[1]());
  }
  Harbor.DUCKS = DUCKS; Harbor.REEFS = REEFS;
  Harbor.tile = (cv, px, py) => { const w = cv.clientWidth, h = cv.clientHeight, k = h / Math.max(7.4, 8.4 / (w / h)), X = (px - w / 2) / k, Z = (py - h / 2) / k / Math.SQRT1_2, cy = Math.cos(.32), sy = Math.sin(.32), x = Math.round(X * cy + Z * sy + 3), y = Math.round(-X * sy + Z * cy + 2); return x >= 0 && x < W && y >= 0 && y < H ? [x, y] : null; };
  window.Harbor = Harbor; Harbor.draw = draw;
})();
