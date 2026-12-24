"""Models Touchdown's vehicles from numbers. Run with Blender's Python: python cars.py OUT [NAME ...]

A body is a loft of cross-sections along the car, the cabin a loft of outlines upwards. Doors, lids, lamps and
windows are cut out of them as solids, so every shut line is a real gap. Front is -Y in Blender and +Z in the game.
"""
import math, os, sys
import bpy, bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FINE = True
MATS = {  # colour, metallic, roughness, emissive or alpha
    'paint': ((.8, .8, .8), 0, .4), 'chrome': ((.62, .63, .64), 1, .22), 'steel': ((.36, .36, .37), 1, .45), 'black': ((.022, .022, .023), 0, .55),
    'rubber': ((.018, .018, .018), 0, .88), 'gap': ((.004, .004, .004), 0, 1), 'under': ((.016, .015, .014), 0, .95), 'glass': ((.03, .04, .04), 0, .08),
    'lamp': ((.52, .54, .53), 0, .12), 'lamp_red': ((.34, .012, .010), 0, .25), 'lamp_amber': ((.62, .20, .02), 0, .3), 'lamp_blue': ((.02, .06, .5), 0, .25),
    'mirror': ((.7, .7, .7), 1, .25), 'seat_fabric': ((.10, .075, .060), 0, .95), 'interior': ((.045, .040, .036), 0, .85), 'plate': ((.62, .63, .60), 0, .5),
    'aerial': ((.55, .55, .55), 1, .3), 'plate_ink': ((.03, .05, .14), 0, .6), 'white': ((.58, .58, .56), 0, .5), 'wood': ((.13, .075, .040), 0, .7), 'alloy': ((.55, .55, .55), 1, .38),
}


def mat(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); c, metal, rough = MATS[name]; m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    if name == 'glass': b.inputs['Alpha'].default_value = .45
    return m


def curve(points):
    """A smooth curve through (s, value) pairs that never overshoots."""
    x, y = np.array(points, float).T; o = np.argsort(x); x, y = x[o], y[o]
    if len(x) == 1: return lambda s: y[0]
    h, d = np.diff(x), np.diff(y) / np.diff(x); m = np.zeros(len(x)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(x) - 1):
        if d[i - 1] * d[i] > 0: a, b = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; m[i] = (a + b) / (a / d[i - 1] + b / d[i])
    def f(s):
        s = min(max(s, x[0]), x[-1]); i = min(np.searchsorted(x, s, 'right') - 1, len(h) - 1); i = max(i, 0); t = (s - x[i]) / h[i]
        return (2*t**3 - 3*t*t + 1) * y[i] + (t**3 - 2*t*t + t) * h[i] * m[i] + (3*t*t - 2*t**3) * y[i+1] + (t**3 - t*t) * h[i] * m[i+1]
    return f


def rounded(points, radii, corner=4, closed=True):
    """A polygon with arcs for corners."""
    out = []; n = len(points); P = [np.array(p, float) for p in points]
    for i in range(n):
        r = radii[i] if hasattr(radii, '__len__') else radii
        if r <= 0 or (not closed and i in (0, n - 1)): out.append(tuple(P[i])); continue
        a, b = P[i-1] - P[i], P[(i+1) % n] - P[i]; la, lb = np.linalg.norm(a), np.linalg.norm(b); a, b = a / la, b / lb
        half = math.acos(np.clip(a @ b, -1, 1)) / 2; k = min(r / math.tan(half), la * .49, lb * .49) if half < 1.5705 else 1e-4
        p0, p2 = P[i] + a * k, P[i] + b * k
        for j in range(corner + 1):
            t = j / corner; w = math.sin(half); q = ((1-t)**2 * p0 + 2*w*t*(1-t) * P[i] + t*t * p2) / ((1-t)**2 + 2*w*t*(1-t) + t*t); out.append(tuple(q))
    return out


def new(name, verts, faces, material='paint'):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, v)) for v in verts], [], faces); me.materials.append(mat(material)); me.validate()
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o


def prism(poly, lo, hi, axis='x', material='gap'):
    """A polygon pushed along an axis. For x it is (s, z), for s (x, z), for z (x, s). lo and hi may be functions of the point."""
    def at(p, d): return {'x': (d, -p[0], p[1]), 's': (p[0], -d, p[1]), 'z': (p[0], -p[1], d)}[axis]
    f = (lambda v: v if callable(v) else (lambda p: v)); lo, hi = f(lo), f(hi); n = len(poly)
    return new('prism', [at(p, lo(p)) for p in poly] + [at(p, hi(p)) for p in poly], [tuple(range(n))[::-1], tuple(range(n, 2*n))] + [(i, (i+1) % n, n + (i+1) % n, n + i) for i in range(n)], material)


def box(x, s, z, r=0, material='black', seg=2):
    o = new('box', [(a, -b, c) for a in x for b in s for c in z], [(0,1,3,2), (4,6,7,5), (0,4,5,1), (2,3,7,6), (0,2,6,4), (1,5,7,3)], material)
    if r > 0: bevel(o, r, seg if FINE else 1)
    return o


def bevel(o, r, seg=2, angle=30):
    m = o.modifiers.new('b', 'BEVEL'); m.width = r; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(angle); m.use_clamp_overlap = True; m.harden_normals = False; apply(o)


def apply(o):
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)


def ribbon(points, wide=.005, closed=False):
    """The outline of a thin line, for a shut line."""
    P = [np.array(p, float) for p in points]; n = len(P); L, R = [], []
    for i in range(n):
        a = P[i] - P[i-1] if i or closed else P[1] - P[0]; b = P[(i+1) % n] - P[i] if i < n-1 or closed else a
        a, b = a / np.linalg.norm(a), b / np.linalg.norm(b); t = a + b; t /= np.linalg.norm(t); q = np.array([-t[1], t[0]]) / max(.4, t @ a) * wide / 2; L.append(P[i] + q); R.append(P[i] - q)
    return L, R


def groove(points, lo, hi, axis, wide=.005, closed=False):
    """A shut line as a solid: a ribbon along the points, pushed along an axis."""
    L, R = ribbon(points, wide, closed); n = len(L); f = (lambda v: v if callable(v) else (lambda p: v)); lo, hi = f(lo), f(hi)
    def at(p, d): return {'x': (d, -p[0], p[1]), 's': (p[0], -d, p[1]), 'z': (p[0], -p[1], d)}[axis]
    v = [q for i in range(n) for q in (at(L[i], lo(L[i])), at(R[i], lo(R[i])), at(R[i], hi(R[i])), at(L[i], hi(L[i])))]; m = n if closed else n - 1
    faces = [tuple(4 * (i % n) + k if j == 0 else 4 * ((i+1) % n) + k for j, k in ((0, a), (1, a), (1, (a+1) % 4), (0, (a+1) % 4))) for i in range(m) for a in range(4)]
    if not closed: faces += [(0, 1, 2, 3), tuple(4 * (n-1) + k for k in (3, 2, 1, 0))]
    return new('groove', v, faces, 'gap')


def both(make):
    """The same solid on the left and on the right."""
    return [make(1), make(-1)]


def combine(a, tools, how='DIFFERENCE', keep=False):
    for t in tools:
        for solver in ('MANIFOLD', 'EXACT'):
            m = a.modifiers.new('c', 'BOOLEAN'); m.operation = how; m.object = t; m.solver = solver
            if solver == 'EXACT': m.material_mode = 'TRANSFER'
            before = a.data.copy(); bpy.context.view_layer.objects.active = a
            for s in t.data.materials:
                if s.name not in a.data.materials: a.data.materials.append(s)
            try: bpy.ops.object.modifier_apply(modifier=m.name)
            except RuntimeError: pass
            if m.name in a.modifiers if a.modifiers else False: a.modifiers.clear()
            if len(a.data.polygons) and (how != 'DIFFERENCE' or len(a.data.polygons) != len(before.polygons) or solver == 'EXACT'): break
            old = a.data; a.data = before; bpy.data.meshes.remove(old)
        if not keep: bpy.data.objects.remove(t)
    return a


def copy(o):
    c = o.copy(); c.data = o.data.copy(); bpy.context.collection.objects.link(c); return c


def lathe(profile, at, material, seg=40, side=1):
    """Turn (radius, x) pairs around the axle. x grows outward."""
    if not FINE: seg = 20
    v, f, n = [], [], len(profile)
    for i in range(seg):
        a = 2 * math.pi * i / seg; v += [(at[0] + side * x, -(at[1] + r * math.cos(a)), at[2] + r * math.sin(a)) for r, x in profile]
    for i in range(seg):
        j = (i + 1) % seg; f += [(i*n+k, i*n+k+1, j*n+k+1, j*n+k) for k in range(n - 1)]
    o = new('lathe', v, f, material); return o


def tube(points, r, material='black', seg=8, closed=False):
    P = [Vector((p[0], -p[1], p[2])) for p in points]; v, f, n = [], [], len(P); up = None; seg = seg if FINE else 5
    for i in range(n):
        t = ((P[(i+1) % n] if closed or i < n-1 else P[i]) - (P[i-1] if closed or i else P[i])).normalized()
        if up is None: up = t.orthogonal().normalized()
        a = (up - t * up.dot(t)).normalized(); up = a; b = t.cross(a)
        v += [P[i] + (a * math.cos(k * 2 * math.pi / seg) + b * math.sin(k * 2 * math.pi / seg)) * r for k in range(seg)]
    for i in range(n if closed else n - 1):
        j = (i + 1) % n; f += [(i*seg+k, i*seg+(k+1) % seg, j*seg+(k+1) % seg, j*seg+k) for k in range(seg)]
    if not closed: f += [tuple(range(seg))[::-1], tuple((n-1)*seg+k for k in range(seg))]
    return new('tube', v, f, material)


class Car:
    def __init__(c, p):
        c.p = p; c.L = p['length'] / 2; c.parts = []; c.w = curve(p['wide']); c.top = curve(p['top']); c.bot = curve(p['bottom']); c.mid = curve(p.get('crease', [(0, .62)]))
        c.crown = p.get('crown', .022); c.rail = p.get('rail', .035); c.shoulder = p.get('shoulder', .05); c.belly = p.get('belly', .035)
        c.front, c.back = p.get('wheels', (1.5, -1.42)); c.r = p.get('radius', .335); c.rim = p.get('rim', .19); c.track = p.get('track', .10); c.axle = p.get('axle', c.r)

    # ---- surfaces

    def bend(c, x, s, z):
        """Bow the nose and the tail in plan and lean them."""
        p = c.p; w = c.w(s); k = max(0, 1 - (c.L - s) / .55) ** 1.5; q = max(0, 1 - (c.L + s) / .55) ** 1.5; zm = .55
        s2 = s - k * (p.get('nose_bow', .05) * min(1.2, abs(x) / w) ** 2.4 + p.get('nose_lean', .10) * (z - zm)) + q * (p.get('tail_bow', .035) * min(1.2, abs(x) / w) ** 2.4 - p.get('tail_lean', -.06) * (z - zm))
        return x, s2, z

    def section(c, s, grow=0, inset=0):
        w, t, b, m = c.w(s) + grow - inset, c.top(s) + grow - inset, c.bot(s) - grow + inset, c.mid(s); m = min(max(m, b + .12), t - .10); sh = c.shoulder
        pts = [(0, b), (w - .10, b), (w - c.belly, b + .06), (w, m), (w - c.rail, t - sh), (w - c.rail - .055, t - .008), (0, t + c.crown)]
        k = 5 if FINE else 2; q = rounded(pts, [0, .03, .06, c.p.get('crease_r', .10), c.p.get('edge_r', .035), .06, 0], k, False); mid = []
        # Enough points on the long flat runs to follow the plan of the nose.
        for i, (a, e) in enumerate(zip(q, q[1:])):
            n = max(1, int(math.hypot(a[0] - e[0], a[1] - e[1]) // 1.0)); mid.append(a)
            if i in (0, len(q) - 2):
                for j in range(1, 8): mid.append((a[0] + (e[0] - a[0]) * j / 8, a[1] + (e[1] - a[1]) * j / 8 + (c.crown * .5 * math.sin(math.pi * j / 8) if i else 0)))
        return mid + [q[-1]]

    def shell(c, grow=0, name='body'):
        """The body below the windows, larger by grow on every side."""
        r = c.p.get('end_r', .045); n = 5 if FINE else 2; L = c.L; step = .06 if FINE else .16
        S = [(-L + r - r * math.cos(a * math.pi / 2 / n) , r - r * math.sin(a * math.pi / 2 / n)) for a in range(n + 1)] + [(s, 0) for s in np.arange(-L + r + step, L - r - step / 2, step)] + [(L - r + r * math.sin(a * math.pi / 2 / n), r - r * math.cos(a * math.pi / 2 / n)) for a in range(n + 1)]
        V, F = [], []; ring = None
        for s, inset in S:
            half = c.section(s, grow, inset); loop = half + [(-x, z) for x, z in half[-2:0:-1]]; ring = len(loop); e = s + (grow if s > 0 else -grow) * (abs(s) / L) ** 8
            for x, z in loop: q = c.bend(x, s, z); V.append((q[0], -(q[1] + e - s), q[2]))
        m = len(S); F = [(i*ring+k, i*ring+(k+1) % ring, (i+1)*ring+(k+1) % ring, (i+1)*ring+k) for i in range(m - 1) for k in range(ring)]; h = ring // 2
        # The ends are grids between the four edges, bent like the rest, so that they bow with the bumper.
        for base, (s, inset) in ((0, S[0]), ((m-1) * ring, S[-1])):
            half = c.section(s, grow, inset); e = grow if s > 0 else -grow; R = h - 16; flip = lambda q: (-q[0], q[1]); at = lambda k: base + k % ring; P = lambda k: np.array(half[k] if k <= h else flip(half[ring - k])); low = lambda j: 8 - j if j <= 8 else ring + 8 - j; high = lambda j: h - 8 + j; ids = {}
            for r in range(R + 1):
                for j in range(17):
                    if r == 0: ids[r, j] = at(low(j)); continue
                    if r == R: ids[r, j] = at(high(j)); continue
                    if j == 0: ids[r, j] = at(8 + r); continue
                    if j == 16: ids[r, j] = at(ring - 8 - r); continue
                    u, v = j / 16, r / R; x, z = (1-v) * P(low(j) % ring) + v * P(high(j)) + (1-u) * P(8 + r) + u * P(ring - 8 - r) - (1-u) * (1-v) * P(8) - u * (1-v) * P(ring - 8) - (1-u) * v * P(h - 8) - u * v * P(ring - h + 8)
                    b = c.bend(x, s, z); ids[r, j] = len(V); V.append((b[0], -(b[1] + e), b[2]))
            F += [(ids[r, j], ids[r, j+1], ids[r+1, j+1], ids[r+1, j]) for r in range(R) for j in range(16)]
        return new(name, V, F)

    def pillar(c, z, front):
        """Where the windscreen or the rear window stands at a height."""
        g = c.p['cabin']; t = (z - g['belt']) / (g['roof'] - g['belt']); a, b = g['screen'] if front else g['rear']; return a + (b - a) * t + (.035 if front else -.02) * math.sin(math.pi * min(max(t, 0), 1))

    def half(c, z):
        g = c.p['cabin']; t = (z - g['belt']) / (g['roof'] - g['belt']); a, b = g['half']; return a + (b - a) * t + .018 * math.sin(math.pi * min(max(t, 0), 1))

    def cabin(c, grow=0, down=.05, cap=True):
        """The roof and its pillars as one solid, larger by grow."""
        g = c.p['cabin']; r = g.get('edge', .06); zr = g['roof']; n = 6 if FINE else 3; Z = [(g['belt'] - down, 0)] + [(g['belt'] + (zr - r - g['belt']) * i / 8, 0) for i in range(9)] + [(zr - r + r * math.sin(a * math.pi / 2 / n), r * (1 - math.cos(a * math.pi / 2 / n))) for a in range(1, n + 1)]
        V, F = [], []; N = None; bow = g.get('bow', .10); rc = g.get('corner', .09)
        def outline(z, inset):
            f, b, h = c.pillar(z, True) + grow - inset, c.pillar(z, False) - grow + inset, c.half(z) + grow - inset; k = 5 if FINE else 2
            q = rounded([(h, b), (h, f - bow * .75)], 0) ; m = 14 if FINE else 6; pts = []
            nose = [(h * math.cos(math.pi * i / m), 0) for i in range(m + 1)]
            # Right side forward, across the bowed screen, back along the left, and across the rear window.
            flat = [(h - rc, f - bow)] ; ring = rounded([(h, b + .0), (h, f - bow), (h * .55, f - bow * .22), (0, f), (-h * .55, f - bow * .22), (-h, f - bow), (-h, b), (-h * .5, b - bow * .32), (0, b - bow * .42), (h * .5, b - bow * .32)], [rc, rc, .5, .6, .5, rc, rc, .5, .6, .5], k)
            return ring
        for z, inset in Z: ring = outline(z, inset); N = len(ring); V += [(x, -s, z + (c.p.get('roof_crown', .03) * 0)) for x, s in ring]
        if cap:
            last = np.array(outline(*[Z[-1][0], Z[-1][1]])); mid = np.array([0, (last[:, 1].max() + last[:, 1].min()) / 2]); hi = g.get('crown', .035); steps = [.93, .8, .6, .4, .2] if FINE else [.7, .35]
            for k in steps: V += [(x, -s, zr + grow + hi * (1 - k * k)) for x, s in mid + (last - mid) * k]
            rows = len(Z) + len(steps)
            for i in range(N): V[(len(Z) - 1) * N + i] = (*V[(len(Z) - 1) * N + i][:2], zr + grow)
        else: rows = len(Z)
        F = [(i*N+k, i*N+(k+1) % N, (i+1)*N+(k+1) % N, (i+1)*N+k) for i in range(rows - 1) for k in range(N)] + [tuple(range(N))[::-1], tuple((rows-1)*N+k for k in range(N))]
        return new('cabin', V, F)

    # ---- parts

    def add(c, *o): c.parts += o; return o[0] if o else None

    def skin(c, shape, shell, thick, material):
        """A strip that lies on the body: the part of a slightly larger body inside a shape."""
        o = shell(thick); combine(o, [shell(-.01)]); o.data.materials.clear(); o.data.materials.append(mat(material)); return combine(o, shape if isinstance(shape, list) else [shape], 'INTERSECT') and c.dress(o, material)

    def dress(c, o, material):
        o.data.materials.clear(); o.data.materials.append(mat(material))
        for f in o.data.polygons: f.material_index = 0
        c.add(o); return o

    def windows(c):
        """Side windows as (s, z) outlines, the screen and the rear window as (x, z) outlines."""
        g = c.p['cabin']; lo, hi = g['belt'] + g.get('sill', .042), g['roof'] - g.get('head', .095); side = []
        for w in g['side']:
            (a, b), (d, e) = w; F = lambda v, z: v(z) if callable(v) else v; side.append(rounded([(F(a, lo), lo), (F(b, lo), lo), (F(e, hi), hi), (F(d, hi), hi)], g.get('pane_r', .035), 4))
        pil = g.get('post', .075); screen = rounded([(-c.half(lo) + pil, lo), (c.half(lo) - pil, lo), (c.half(hi) - pil * .9, hi + .02), (-c.half(hi) + pil * .9, hi + .02)], .06, 4)
        rl = lo + g.get('rear_sill', 0); rear = rounded([(-c.half(rl) + pil * g.get('rear_post', 1.4), rl), (c.half(rl) - pil * g.get('rear_post', 1.4), rl), (c.half(hi) - pil * 1.3, hi + .01), (-c.half(hi) + pil * 1.3, hi + .01)], .06, 4)
        return side, screen, rear

    def build(c):
        p, g, L = c.p, c.p['cabin'], c.L; body = c.shell(); cab = c.cabin(); smooth = [copy(body), copy(cab)]
        mid = (c.pillar(g['roof'], True) + c.pillar(g['roof'], False)) / 2; side, screen, rear = c.windows(); far = 1.4
        combine(body, [cab], 'UNION')
        # Hollow cabin.
        lo, hi = g.get('floor', (c.pillar(g['belt'], False) + .30, c.pillar(g['belt'], True) - .12)); wide = min(c.w(lo), c.w(hi)) - .11
        if FINE or p.get('open'):
            combine(body, [new_mat(c.cabin(-.032, .09), 'interior')]); combine(body, [box((-wide, wide), (lo, hi), (.36, g['belt'] - .06), 0, 'interior')])
        def panes(grow=0):
            ex = lambda q: q if not grow else grown(q, grow)
            return [prism(ex(w), lambda v: x * (c.half(v[1]) - .13), x * far, 'x', 'black') for w in side for x in (1, -1)] + [prism(ex(screen), mid, c.pillar(g['belt'], True) + .06, 's', 'black')] + ([prism(ex(rear), c.pillar(g['belt'], False) - .06, mid - .1, 's', 'black')] if g.get('rear_glass', True) else [])
        combine(body, panes())
        # Panes lie a little inside the skin, with a trim around each.
        for t in panes(.004):
            pane = c.cabin(-.012); combine(pane, [c.cabin(-.016)]); combine(pane, [t], 'INTERSECT'); c.dress(pane, 'glass')
        for t, hole in zip(panes(.014), panes(-.002)):
            ring = c.cabin(.004); combine(ring, [c.cabin(-.018)]); combine(ring, [t], 'INTERSECT'); combine(ring, [hole]); c.dress(ring, g.get('trim', 'chrome'))
        # Wheel houses.
        arch = p.get('arch', c.r + .055)
        for s in (c.front, c.back):
            for x in (1, -1): combine(body, [prism(arc(s, c.axle, arch), x * (c.w(s) - .30), x * (c.w(s) + .2), 'x', 'under')])
        if 'bed' in p:
            a, b, floor = p['bed']; h = c.w((a + b) / 2) - .085; combine(body, [box((-h, h), (a, b), (floor, 1.6), 0, 'paint')])
            c.add(*[box((-h + .04 + i * (2*h - .08) / 9, -h + .04 + (i + .55) * (2*h - .08) / 9), (a + .01, b - .01), (floor - .002, floor + .014), 0, 'paint') for i in range(9)])
            for x in (1, -1): c.add(box(sorted((x * (h - .20), x * (h + .01))), (c.back - .40, c.back + .40), (floor, floor + .26), .05, 'paint'))
        # Shut lines.
        cuts = []
        for line in p.get('doors', []):
            for x in (1, -1): cuts.append(groove(line, x * .60, x * far, 'x', p.get('gap', .006)))
        for line in p.get('lids', []): cuts.append(groove(line, lambda q: c.top(q[1]) - .06, lambda q: c.top(q[1]) + .12, 'z', p.get('gap', .006)))
        for line in p.get('tail', []): cuts.append(groove(line, -L - .2, -L + .22, 's', p.get('gap', .006)))
        if FINE: combine(body, cuts)
        else: [bpy.data.objects.remove(o) for o in cuts]
        for f in p['fit']: f(c, body)
        if 'chassis' in p:
            me = body.data; me.materials.append(mat('under')); k = me.materials.find('under')
            for f in me.polygons:
                if -f.center.y < p['chassis']: f.material_index = k
        body.name = 'body'; c.add(body); c.polish(body, smooth)
        for f in p.get('dress', []): f(c)
        c.wheels(); c.cockpit() if FINE or p.get('open') else None
        return c

    def polish(c, body, smooth):
        """Soften cut edges, then give the outer skin the normals of the uncut surface, so that reflections run on undisturbed."""
        if FINE: bevel(body, .0022, 1, 38)
        me = body.data; me.shade_smooth(); trees = []
        for o in smooth:
            b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=b.faces); b.normal_update(); n = [v.normal.copy() for v in b.verts]; faces = [[v.index for v in f.verts] for f in b.faces]; co = [v.co.copy() for v in b.verts]; trees.append((BVHTree.FromPolygons(co, faces), co, faces, n)); b.free(); bpy.data.objects.remove(o)
        me.set_sharp_from_angle(angle=math.radians(32)); base = [Vector(n.vector) for n in me.corner_normals]; out = list(base); from mathutils.interpolate import poly_3d_calc
        paint = me.materials.find('paint')
        for f in me.polygons:
            if f.material_index != paint: continue
            for tree, co, faces, n in trees:
                q = tree.find_nearest(f.center)
                if q[0] is None or q[3] > .0016 or q[1].dot(f.normal) < .9: continue
                for l in f.loop_indices:
                    v = me.vertices[me.loops[l].vertex_index].co; h = tree.find_nearest(v)
                    if h[3] < .0016 and h[1].dot(f.normal) > .8:
                        t = faces[h[2]]; w = poly_3d_calc([co[i] for i in t], h[0]); m = sum((n[i] * a for i, a in zip(t, w)), Vector()); 
                        if m.length > .1 and m.normalized().dot(f.normal) > .75: out[l] = m.normalized()
                break
        me.normals_split_custom_set(out)

    def wheels(c):
        p = c.p; w = p.get('tyre', .215)
        for s in (c.front, c.back):
            for x in (1, -1):
                at = (x * (c.w(s) - c.track), s, c.axle); R, r = c.r, c.rim; h = w / 2
                tyre = [(r, -h + .01), (r + .02, -h - .004), ((R + r) / 2, -h - .014), (R - .022, -h), (R - .006, -h + .022)]
                n = 5 if FINE else 0
                for i in range(n):  # tread with grooves
                    a, b = -h + .03 + (w - .06) * i / n, -h + .03 + (w - .06) * (i + 1) / n; tyre += [(R, a), (R, b - .008), (R - .009, b - .006), (R - .009, b - .001)]
                tyre += [] if FINE else [(R, -h + .03), (R, h - .03)]
                tyre += [(R - .006, h - .022), (R - .022, h), ((R + r) / 2, h + .014), (r + .02, h + .004), (r, h - .01)]
                t = c.add(lathe(tyre, at, 'rubber', 48, x)); block(t, at, R, c.r)
                getattr(c, 'rim_' + p.get('rims', 'steel'))(at, r, h, x)
                c.add(lathe([(.001, -h - .05), (r + .015, -h - .05), (r + .015, h - .06), (r - .03, h - .065), (.001, h - .075)], at, 'under', 24, x))

    def rim_steel(c, at, r, h, x):
        """A steel wheel with a chrome trim ring and a dish cap."""
        c.add(lathe([(r + .012, h + .001), (r + .010, h + .010), (r - .004, h + .012), (r - .022, h - .002), (r - .035, h - .014)], at, 'chrome', 40, x))
        c.add(lathe([(r - .034, h - .014), (r - .05, h - .030), (r - .085, h - .020), (.062, h - .022), (.06, h - .06)], at, c.p.get('wheel_paint', 'steel'), 40, x))
        c.add(lathe([(.066, h - .024), (.066, h - .006), (.058, h + .006), (.03, h + .013), (.0005, h + .015)], at, 'chrome', 28, x))
        for k in range(10):
            a = k * math.pi / 5; q = r - .058; c.add(lathe([(.0005, 0), (.011, 0)], (at[0] + x * (h - .0195), at[1] + q * math.cos(a), at[2] + q * math.sin(a)), 'gap', 8, x)) if FINE else None

    def rim_cover(c, at, r, h, x):
        """A pressed wheel cover with ribs."""
        c.add(lathe([(r + .012, h), (r + .010, h + .012), (r - .006, h + .014), (r - .02, h + .002), (r - .06, h - .004), (.075, h + .006), (.066, h + .018), (.02, h + .022), (.0005, h + .023)], at, 'alloy', 44, x))
        if FINE:
            for k in range(22):
                a = k * 2 * math.pi / 22; d = np.array([math.cos(a), math.sin(a)]); n = np.array([-d[1], d[0]]) * .0065; q = [d * (r - .025) + n * 1.5, d * .085 + n * .6, d * .085 - n * .6, d * (r - .025) - n * 1.5]
                c.add(new('slot', [(at[0] + x * (h + v), -(at[1] + u[0]), at[2] + u[1]) for u in q for v in (.0035,)], [(0, 1, 2, 3) if x < 0 else (3, 2, 1, 0)], 'gap'))

    def rim_spoke(c, at, r, h, x):
        """Eight broad spokes and a deep rim."""
        c.add(lathe([(r + .012, h), (r + .010, h + .010), (r - .006, h + .010), (r - .018, h - .012), (r - .022, h - .075)], at, 'alloy', 44, x)); c.add(lathe([(r, h - .078), (.001, h - .078)], at, 'gap', 24, x))
        for k in range(8):
            a = k * math.pi / 4; d = np.array([math.cos(a), math.sin(a)]); n = np.array([-d[1], d[0]]); q = [d * (r - .014) + n * .034, d * .05 + n * .018, d * .05 - n * .018, d * (r - .014) - n * .034]
            o = new('spoke', [(at[0] + x * v, -(at[1] + u[0]), at[2] + u[1]) for v in (h - .050, h - .012) for u in q], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'alloy'); bevel(o, .006, 2) if FINE else None; c.add(o)
        c.add(lathe([(.07, h - .055), (.07, h - .008), (.05, h + .004), (.0005, h + .006)], at, 'alloy', 24, x)); c.add(lathe([(.034, h + .004), (.030, h + .020), (.0005, h + .022)], at, 'chrome', 20, x))

    def cockpit(c):
        g = c.p['cabin']; b = g['belt']; front = c.pillar(b, True); w = c.half(b) - .06; seat = g.get('seats', [front - 1.35]); fl = .36
        c.add(box((-w, w), (front - .42, front - .04), (b - .22, b - .015), .035, 'interior', 3)); c.add(box((-w, w), (front - .30, front - .02), (fl, b - .2), 0, 'interior'))
        c.add(box((w * .5 - .20, w * .5 + .20), (front - .47, front - .30), (b - .16, b + .03), .03, 'black', 3))   # hood over the dials
        cx = w * .5; ring = [(cx + .19 * math.cos(a), front - .60 + .07 * math.sin(a), b - .06 + .178 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 28, False)]; c.add(tube(ring, .013, 'black', 8, True)); c.add(tube([(cx - .18, front - .60, b - .06), (cx, front - .57, b - .08), (cx + .18, front - .60, b - .06)], .012, 'black')); c.add(tube([(cx, front - .57, b - .08), (cx, front - .35, b - .14)], .03, 'black'))
        for s in seat:
            for x in ((-1, 1) if s == seat[0] else (0,)):
                a, d = (x * w * .5 - w * .43, x * w * .5 + w * .43) if x else (-w * .93, w * .93)
                c.add(box((a, d), (s - .02, s + .50), (fl, .60), .06, 'seat_fabric', 3)); back = c.add(box((a, d), (s - .13, s + .05), (.55, b + .10), .055, 'seat_fabric', 3))
                for v in back.data.vertices: v.co.y += (v.co.z - .55) * .26
                if x: hr = c.add(box((x * w * .5 - .13, x * w * .5 + .13), (s - .30, s - .20), (b + .13, b + .30), .04, 'seat_fabric', 3)); c.add(tube([(x * w * .5, s - .25, b + .05), (x * w * .5, s - .25, b + .16)], .008, 'steel'))
        z = g['roof'] - .10; f = c.pillar(z, True); c.add(box((-.12, .12), (f - .17, f - .15), (z - .06, z), .01, 'black'))


def new_mat(o, material): o.data.materials.clear(); o.data.materials.append(mat(material)); return o


def grown(poly, d):
    P = [np.array(q, float) for q in poly]; n = len(P); area = sum(P[i][0] * P[(i+1) % n][1] - P[(i+1) % n][0] * P[i][1] for i in range(n)); out = []; k = 1 if area > 0 else -1
    for i in range(n):
        a, b = P[i] - P[i-1], P[(i+1) % n] - P[i]; a = a / max(1e-9, np.linalg.norm(a)); b = b / max(1e-9, np.linalg.norm(b)); t = a + b; t /= max(1e-9, np.linalg.norm(t)); out.append(tuple(P[i] + np.array([t[1], -t[0]]) * k * d / max(.5, t @ a)))
    return out


def arc(s, z, r, flat=.0):
    n = 40 if FINE else 20; return [(s + r * math.cos(a), z + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n, False)]


def block(o, at, R, r):
    """Cross cuts in the shoulders of the tread."""
    if not FINE: return
    n = len(o.data.vertices)
    for v in o.data.vertices:
        y, z = v.co.y + at[1], v.co.z - at[2]; d = math.hypot(y, z)
        if d > R - .008 and round(math.atan2(z, y) / (2 * math.pi) * 48) % 2: k = (d - .004) / d; v.co.y = y * k - at[1]; v.co.z = z * k + at[2]


# ---- fittings: each takes the car, and those that cut the body take it too

def stamp(poly, deep, axis='s', front=True, material='black'):
    """Sink a shape into the nose or the tail."""
    def f(c, body):
        for x in (1, -1) if poly[0][0] * poly[1][0] > 0 or min(q[0] for q in poly) > 0 else (1,):
            q = [(x * a, z) for a, z in fill(poly)]; lo, hi = (lambda v: face(c, *v) - deep, c.L + .3) if front else (-c.L - .3, lambda v: face(c, *v, False) + deep); combine(body, [prism(q, lo, hi, 's', material)])
    return f


def fill(poly, step=.06):
    """More points along the long edges, so that a shape can follow a bowed nose."""
    out = []
    for a, b in zip(poly, [*poly[1:], poly[0]]): n = max(1, int(math.hypot(a[0] - b[0], a[1] - b[1]) / step)); out += [(a[0] + (b[0] - a[0]) * j / n, a[1] + (b[1] - a[1]) * j / n) for j in range(n)]
    return out


def face(c, x, z, front=True):
    """Where the nose or the tail lies at a point."""
    s = c.L if front else -c.L; return c.bend(x, s, z)[1]


def slab(c, poly, thick, out, front=True, material='chrome', r=.0, curved=True):
    """A plate that follows the nose or the tail. out is how far its face stands off."""
    poly = fill(poly); f = lambda d: (lambda q: face(c, q[0], q[1], front) + (d if front else -d)); lo, hi = f(out - thick), f(out)
    o = prism(poly, lo, hi, 's', material); bevel(o, r, 2) if r and FINE else None; return c.add(o)


def rect(x0, x1, z0, z1, r=.0, k=4, across=0):
    q = rounded([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], r, k) if r else [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    if not across: return q
    # Points along the long edges, for plates that follow a bowed nose.
    out = []
    for a, b in zip(q, q[1:] + q[:1]):
        n = max(1, int(abs(a[0] - b[0]) / across)); out += [(a[0] + (b[0] - a[0]) * j / n, a[1] + (b[1] - a[1]) * j / n) for j in range(n)]
    return out


def frame(c, poly, wide, out, thick, front, material):
    poly = fill(poly); inner, outer = poly, grown(poly, wide); f = lambda d: (lambda q: face(c, q[0], q[1], front) + (d if front else -d)); a = prism(outer, f(out - thick), f(out), 's', material); combine(a, [prism(inner, -9, 9, 's', material)]); bevel(a, wide * .3, 2, 40) if FINE else None; return c.add(a)


def bumper(c, z0, z1, out, front=True, material='chrome', wrap=.55, strip=True, deep=.13):
    """A bar that follows the nose and wraps around the corners, with a rubber strip and end caps."""
    end = c.L if front else -c.L; sign = 1 if front else -1; w = c.w(end * .97); pts = []
    line = [(x, face(c, x, (z0 + z1) / 2, front) + sign * out) for x in np.linspace(-w + .06, w - .06, 17 if FINE else 7)]
    line = [(-w - .012, end - sign * wrap), (-w - .016, end - sign * .10), (-w + .012, line[0][1] - sign * .045)] + line + [(w - .012, line[-1][1] - sign * .045), (w + .016, end - sign * .10), (w + .012, end - sign * wrap)]
    line = rounded(line, [0, .05, .06] + [0] * (len(line) - 6) + [.06, .05, 0], 4 if FINE else 1, False)
    h = (z1 - z0) / 2; zm = (z0 + z1) / 2; prof = rounded([(0, -h), (.05, -h * .8), (.05, h * .8), (0, h), (-deep * .4, h * .9), (-deep * .4, -h * .9)], [.02, .02, .02, .02, 0, 0], 3)
    c.add(sweep(line, zm, prof, sign, material))
    if strip: s = [(.049, -h * .32), (.062, -h * .26), (.062, h * .26), (.049, h * .32)]; c.add(sweep(line, zm, s, sign, 'black'))


def sweep(line, z, profile, sign, material):
    """Push a profile of (out, up) along a line in plan."""
    P = [np.array(p, float) for p in line]; n = len(P); m = len(profile); V = []
    for i in range(n):
        a = P[i] - P[i-1] if i else P[1] - P[0]; b = P[i+1] - P[i] if i < n - 1 else a; a, b = a / np.linalg.norm(a), b / np.linalg.norm(b); t = a + b; t /= np.linalg.norm(t); q = np.array([-t[1], t[0]]) * sign / max(.6, t @ a)
        V += [(P[i][0] + q[0] * o, -(P[i][1] + q[1] * o), z + u) for o, u in profile]
    F = [(i*m+k, i*m+(k+1) % m, (i+1)*m+(k+1) % m, (i+1)*m+k) for i in range(n - 1) for k in range(m)] + [tuple(range(m))[::-1], tuple((n-1)*m+k for k in range(m))]
    return new('sweep', V, F, material)


def grille(x, z0, z1, bars=7, posts=0, material='chrome', surround=.016, bar='chrome', x0=None, thick=.006):
    """A dark opening with bars and a frame."""
    def f(c, body):
        q = rect(-x if x0 is None else x0, x, z0, z1, .012, 3, .12); stamp(q, .07, material='gap')(c, body)
        if surround: frame(c, rect(-x if x0 is None else x0, x, z0, z1, .012, 3, .12), surround, .010, .05, True, material)
        a = -x if x0 is None else x0
        for i in range(1, bars + 1): z = z0 + (z1 - z0) * i / (bars + 1); slab(c, rect(a, x, z - thick / 2, z + thick / 2, 0, 0, .12), .03, -.012, True, bar)
        for i in range(1, posts + 1): u = a + (x - a) * i / (posts + 1); slab(c, rect(u - .0022, u + .0022, z0, z1), .03, -.016, True, bar)
    return f


def lamps(x0, x1, z0, z1, count=1, amber=None, surround=.012, material='chrome'):
    """Square sealed-beam headlights in a bright frame, and an amber lamp beside or below them."""
    def f(c, body):
        w = (x1 - x0) / count
        stamp(rect(x0, x1, z0, z1, .014, 3), .10)(c, body)
        for x in (1, -1):
            frame(c, [(x * a, z) for a, z in rect(x0, x1, z0, z1, .014, 3)][::x], surround, .008, .05, True, material)
            for i in range(count):
                a, b = x0 + w * i + .010, x0 + w * (i + 1) - .010; q = sorted((x * a, x * b)); lens = rect(q[0], q[1], z0 + .010, z1 - .010, .02, 3)
                slab(c, lens, .03, -.016, True, 'lamp', .008)
                if FINE:
                    for k in range(1, 9): u = q[0] + (q[1] - q[0]) * k / 9; slab(c, rect(u - .0012, u + .0012, z0 + .02, z1 - .02), .004, -.0145, True, 'lamp')
            if amber: a = sorted((x * amber[0], x * amber[1])); slab(c, rect(a[0], a[1], amber[2], amber[3], .008, 2), .04, .006, True, 'lamp_amber', .005)
    return f


def round_lamps(x, z, r, amber=None):
    def f(c, body):
        ring = lambda u, k: [(u + k * math.cos(a), z + k * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 28 if FINE else 14, False)]
        stamp(ring(x, r), .09, material='black')(c, body)
        for s in (1, -1):
            frame(c, ring(s * x, r), .014, .012, .05, True, 'chrome'); e = face(c, s * x, z)
            dome = lathe([(r - .004, 0), (r - .02, .012), (r * .5, .026), (.0005, .030)], (0, 0, 0), 'lamp', 32, 1)
            for v in dome.data.vertices: v.co = Vector((s * x + v.co.y, -(e - .02 + v.co.x), z + v.co.z))
            c.add(dome)
            if amber: c.add(new_mat(copy(dome), 'lamp_amber')); q = c.parts[-1]; [setattr(v, 'co', Vector((s * amber[0] + (v.co.x - s * x) * amber[2] / r, v.co.y - .012, amber[1] + (v.co.z - z) * amber[2] / r))) for v in q.data.vertices]
    return f


def tail_lamps(x0, x1, z0, z1, ribs=4, white=.22, amber=0, surround=.010, sunk=.006):
    """Ribbed red lamps with a white part for reversing."""
    def f(c, body):
        stamp(rect(x0, x1, z0, z1, .012, 3), .05, front=False, material='black')(c, body)
        for x in (1, -1):
            if surround: frame(c, rect(*sorted((x * x0, x * x1)), z0, z1, .012, 3), surround, .007, .04, False, 'chrome')
            w = x1 - x0; parts = [(x0 + .004, x0 + w * white, 'white'), (x0 + w * white + .003, x1 - w * amber, 'lamp_red')] + ([(x1 - w * amber + .003, x1 - .004, 'lamp_amber')] if amber else [])
            for a, b, m in parts:
                if b - a < .012: continue
                slab(c, rect(*sorted((x * a, x * b)), z0 + .004, z1 - .004, .008, 2), .03, -sunk + .004, False, m, .004)
                if FINE:
                    for k in range(1, ribs + 1): z = z0 + (z1 - z0) * k / (ribs + 1); slab(c, rect(*sorted((x * a, x * b)), z - .003, z + .003), .01, -sunk + .009, False, m)
    return f


def handles(points, material='chrome', wide=.17):
    def f(c, body):
        for s, z in points:
            for x in (1, -1):
                w = side(c, s, z); combine(body, [prism(rounded([(s - wide / 2, z - .026), (s + wide / 2, z - .026), (s + wide / 2, z + .022), (s - wide / 2, z + .022)], .012, 3), x * (w - .022), x * (w + .2), 'x', 'black')])
                c.add(box(sorted((x * (w - .006), x * (w + .010))), (s - wide * .46, s + wide * .46), (z - .002, z + .019), .006, material))
        for x in (1, -1): s, z = points[0]; w = side(c, s - .0, z - .055); c.add(lathe([(.012, -.004), (.012, .003), (.009, .005), (.0005, .005)], (x * w, s, z - .06), material, 14, x))
    return f


def side(c, s, z):
    """How far out the side of the body lies at a point."""
    q = c.section(s); best = 0
    for (a, b), (d, e) in zip(q, q[1:]):
        if min(b, e) - 1e-6 <= z <= max(b, e) + 1e-6 and abs(e - b) > 1e-6: best = max(best, a + (d - a) * (z - b) / (e - b))
    return best


def mirrors(s, z, material='chrome', size=(.17, .10), arm=.10):
    def f(c):
        g = c.p['cabin']; w = max(c.half(z), side(c, s, g['belt'] - .03) - .03)
        for x in (1, -1):
            a = x * (w + arm); o = c.add(box(sorted((a, a + x * size[0])), (s - .02, s + .055), (z, z + size[1]), .022, material, 3)); c.add(box(sorted((a + x * .012, a + x * (size[0] - .012))), (s - .0235, s - .018), (z + .012, z + size[1] - .012), 0, 'mirror'))
            c.add(tube([(x * (w - .03), s, z - .03), (x * (w + .03), s + .01, z + .01), (a + x * .03, s + .02, z + size[1] * .4)], .011, material if material == 'chrome' else 'black'))
    return f


def molding(z, tall, s0, s1, out=.010, material='black'):
    """A strip along the flanks, cut where the doors open."""
    def f(c):
        g = c.p.get('gap', .006); stops = sorted({s for line in c.p.get('doors', []) for (a, b), (d, e) in zip(line, line[1:]) if min(b, e) < z < max(b, e) for s in [a + (d - a) * (z - b) / (e - b)]}); r = c.p.get('arch', c.r + .055); arches = [(q - r - .02, q + r + .02) for q in (c.front, c.back) if abs(z - c.axle) < r]
        runs = []; at = s0
        for a, b in sorted([(s - g / 2, s + g / 2) for s in stops] + arches):
            if a > at: runs.append((at, min(a, s1)))
            at = max(at, b)
            if at >= s1: break
        if at < s1: runs.append((at, s1))
        for a, b in runs:
            if b - a < .03: continue
            for x in (1, -1):
                n = max(2, int((b - a) / .12)); P = [a + (b - a) * i / n for i in range(n + 1)]; V = [q for s in P for q in [(x * (side(c, s, z) - .006), -s, z - tall / 2), (x * (side(c, s, z) + out * .7), -s, z - tall / 2), (x * (side(c, s, z) + out), -s, z - tall * .25), (x * (side(c, s, z) + out), -s, z + tall * .25), (x * (side(c, s, z) + out * .7), -s, z + tall / 2), (x * (side(c, s, z) - .006), -s, z + tall / 2)]]
                c.add(new('strip', V, [(i*6+k, i*6+(k+1) % 6, (i+1)*6+(k+1) % 6, (i+1)*6+k) for i in range(n) for k in range(6)] + [tuple(range(6))[::-1], tuple(n*6+k for k in range(6))], material))
    return f


def lips(out=.012, wide=.030, material='paint'):
    """Raised edges around the wheel arches."""
    def f(c):
        r = c.p.get('arch', c.r + .055); n = 36 if FINE else 16
        for s in (c.front, c.back):
            for x in (1, -1):
                P = [(s + math.cos(a), c.axle + math.sin(a), a) for a in np.linspace(-.35, math.pi + .35, n)]; V = []
                for _, _, a in P:
                    for k, o in ((-.004, -.03), (-.004, out), (wide * .5, out), (wide, .0005), (wide, -.02)):
                        q = (s + (r + k) * math.cos(a), c.axle + (r + k) * math.sin(a)); z = max(q[1], c.bot(q[0]) + .0); V.append((x * (side(c, q[0], max(z, c.bot(q[0]) + .07)) + o), -q[0], z))
                c.add(new('lip', V, [(i*5+k, i*5+(k+1) % 5, (i+1)*5+(k+1) % 5, (i+1)*5+k) for i in range(n - 1) for k in range(5)], material))
    return f


SEGMENTS = {'0': 'abcdef', '1': 'bc', '2': 'abged', '3': 'abgcd', '4': 'fgbc', '5': 'afgcd', '6': 'afgedc', '7': 'abc', '8': 'abcdefg', '9': 'abcdfg', 'A': 'abcefg', 'C': 'afed', 'E': 'afged', 'F': 'afge', 'H': 'fbgec', 'J': 'bcde', 'L': 'fed', 'P': 'abfge', 'U': 'fbcde', 'S': 'afgcd'}


def number(x, z, text, front=False):
    """A registration plate with pressed figures."""
    def f(c):
        slab(c, rect(-.152 + x, .152 + x, z, z + .152, .012, 3), .006, .016, front, 'plate'); n = len(text); w = .030; step = .27 / n; d = -1 if not front else 1
        frame(c, rect(-.150 + x, .150 + x, z + .002, z + .150, .012, 3), .005, .021, .012, front, 'steel')
        if not FINE: return
        slab(c, rect(x - .10, x + .10, z + .122, z + .134), .002, .0165, front, 'plate_ink')
        for i, ch in enumerate(text):
            u = x + d * (-.135 + step * (i + .5)) ; h = .033; b = z + .028; t = .0042; S = {'a': (-w/2, w/2, 2*h, 2*h), 'b': (w/2, w/2, h, 2*h), 'c': (w/2, w/2, 0, h), 'd': (-w/2, w/2, 0, 0), 'e': (-w/2, -w/2, 0, h), 'f': (-w/2, -w/2, h, 2*h), 'g': (-w/2, w/2, h, h)}
            for k in SEGMENTS.get(ch, ''):
                a, e, p, q = S[k]; a, e = sorted((d * a, d * e)); slab(c, rect(u + a - t, u + e + t, b + p - t, b + q + t), .002, .0175, front, 'plate_ink')
    return f


def wipers(c):
    g = c.p['cabin']; z = g['belt'] + .03
    for x in (-.45, .22):
        f = lambda u, k: c.pillar(k, True) - g.get('bow', .10) * abs(u / c.half(k)) ** 2 + .022
        c.add(tube([(x + .42 * t, f(x + .42 * t, z + .10 * t), z + .10 * t) for t in np.linspace(0, 1, 6)], .006, 'black', 6)); c.add(tube([(x + .02, f(x, z) + .05, z - .035), (x + .2, f(x + .2, z + .05) + .012, z + .052)], .007, 'black', 6))


def aerial(s, x=.72, tall=.75):
    def f(c): z = c.top(s) + .01; c.add(tube([(x, s, z - .01), (x, s, z + .03)], .010, 'chrome')); c.add(tube([(x, s, z), (x + .01, s - .06, z + tall)], .0022, 'aerial', 5))
    return f


def below(c):
    """What shows under a car, and when it is turned over: floor, engine, axle, tank and pipes."""
    b = c.bot(0); w = c.w(0) - .16; z = b + .02
    c.add(box((-w + .1, w - .1), (c.back + .5, c.front - .5), (z - .05, z + .03), .01, 'under')); c.add(box((-.28, .28), (c.front - .45, c.front + .30), (z - .08, z + .1), .04, 'under')); c.add(tube([(0, c.front - .4, z), (0, c.back, c.axle)], .04, 'steel'))
    for s in (c.front, c.back): c.add(tube([(-c.w(s) + .25, s, c.axle), (c.w(s) - .25, s, c.axle)], .045 if s == c.back else .035, 'under'))
    c.add(tube([(.3, c.front - .3, z - .03), (.32, 0, z - .06), (.34, c.back + .55, z - .06), (.52, c.back + .3, c.axle + .16), (.56, c.back - .3, c.axle + .12), (.58, c.back - .5, b + .0), (.58, -c.L + .10, b + .04)], .024, 'steel')); c.add(box((.22, .48), (-.7, -.1), (z - .13, z - .02), .05, 'steel')); c.add(box((-.45, .30), (c.back - .85, c.back - .40), (b - .03, b + .15), .04, 'under'))


# ---- the cars. s runs from the tail to the nose, z is up, all in metres

def blinker(s, z, wide=.17, tall=.075, material='lamp_amber', out=.008):
    """A marker lamp on the flank."""
    return lambda c: c.add(*[box(sorted((x * (side(c, s, z) - .02), x * (side(c, s, z) + out))), (s - wide / 2, s + wide / 2), (z - tall / 2, z + tall / 2), .004, material) for x in (1, -1)])


def light_bar(c):
    z = c.p['cabin']['roof'] + .022; s = -.15; c.add(box((-.50, .50), (s - .13, s + .13), (z + .02, z + .05), .01, 'chrome'))
    for a, b, m in ((-.56, -.14, 'lamp_blue'), (.14, .56, 'lamp_red'), (-.13, .13, 'white')): c.add(box((a, b), (s - .14, s + .14), (z + .05, z + .17), .025, m, 3))


def push_bar(z0, z1, wide=.42, out=.16):
    """Tubes in front of the grille."""
    def f(c):
        s = face(c, 0, z1) + out
        for z in (z1, (z0 + z1) / 2): c.add(tube([(x, s - .05 * (abs(x) / wide) ** 3, z) for x in np.linspace(-wide, wide, 9)], .021, 'chrome', 10))
        for x in (-wide * .82, -wide * .28, wide * .28, wide * .82): c.add(tube([(x, s - .02, z1 + .01), (x, s - .02, z0), (x, s - .2, z0 - .06)], .019, 'chrome', 10))
    return f


def roll_bar(c):
    """A tube over the bed with four lamps on it."""
    g = c.p['cabin']; s = c.p['bed'][1] - .22; z = g['roof'] + .10; w = .70
    for d in (0, .09): c.add(tube(rounded([(-w, c.p['bed'][2]), (-w * .90, z), (w * .90, z), (w, c.p['bed'][2])], [0, .16, .16, 0], 6, False) and [(x, s - d, y) for x, y in rounded([(-w, c.p['bed'][2]), (-w * .90, z), (w * .90, z), (w, c.p['bed'][2])], [0, .16, .16, 0], 6, False)], .026, 'chrome', 12))
    for x in (-.42, -.14, .14, .42):
        c.add(lathe([(.0005, -.05), (.05, -.045), (.082, 0), (.082, .03)], (0, 0, 0), 'black', 24)); o = c.parts[-1]
        for v in o.data.vertices: v.co = Vector((x + v.co.y, -(s + .05 + v.co.x), z + .11 + v.co.z))
        c.add(lathe([(.079, .026), (.05, .036), (.0005, .040)], (0, 0, 0), 'lamp', 24)); o = c.parts[-1]
        for v in o.data.vertices: v.co = Vector((x + v.co.y, -(s + .05 + v.co.x), z + .11 + v.co.z))


def rack(s0, s1):
    """Rails on the roof."""
    def f(c):
        g = c.p['cabin']; z = g['roof'] + .065; w = c.half(g['roof']) - .10
        for x in (1, -1): c.add(tube([(x * w, s0, z - .05), (x * w, s0 + .06, z), (x * w, s1 - .06, z), (x * w, s1, z - .05)], .011, 'chrome'))
        for s in np.linspace(s0 + .15, s1 - .15, 4): c.add(tube([(-w, s, z), (w, s, z)], .009, 'chrome'))
    return f


def spare(z=.98):
    def f(c):
        s = -c.L - .16; t = lathe([(.18, -.10), (.34, -.10), (.37, -.07), (.37, .07), (.34, .10), (.18, .10)], (0, 0, 0), 'rubber', 40); k = lathe([(.19, .06), (.17, .085), (.08, .06), (.06, .09), (.0005, .092)], (0, 0, 0), 'steel', 32)
        for o in (t, k):
            for v in o.data.vertices: v.co = Vector((v.co.y, -(s - v.co.x), z + v.co.z))
            c.add(o)
    return f


def cargo(s0, s1, z0, z1, wide):
    """The box of a delivery truck: ribbed sheet walls, rails, a roll-up door and marker lamps."""
    def f(c):
        c.add(box((-wide, wide), (s0, s1), (z0, z1), .02, 'white')); n = int((s1 - s0) / .30)
        for x in (1, -1):
            for i in range(n + 1): s = s0 + .05 + (s1 - s0 - .1) * i / n; c.add(box(sorted((x * (wide - .01), x * (wide + .009))), (s - .012, s + .012), (z0 + .08, z1 - .08), 0, 'white'))
            for z in (z0 + .04, z1 - .04): c.add(box(sorted((x * (wide - .01), x * (wide + .018))), (s0, s1), (z - .04, z + .04), .006, 'alloy'))
            for s in (s0, s1): c.add(box(sorted((x * (wide - .04), x * (wide + .02))), (s - .02, s + .02), (z0, z1), .006, 'alloy'))
            c.add(box(sorted((x * (wide - .16), x * (wide - .04))), (s0 - .02, s0 + .02), (z0 + .02, z0 + .10), .005, 'lamp_red')); c.add(box(sorted((x * (wide - .10), x * (wide - .03))), (s0 - .015, s0), (z1 - .09, z1 - .05), .004, 'lamp_red'))
        for i in range(9): z = z0 + .1 + (z1 - z0 - .25) * i / 9; c.add(box((-wide + .09, wide - .09), (s0 - .008, s0), (z, z + (z1 - z0 - .25) / 9 - .012), 0, 'white'))
        c.add(box((-wide + .1, wide - .1), (s0 - .06, s0 + .2), (z0 - .30, z0 - .22), .01, 'black')); c.add(box((-.45, .45), (s0, s1), (z0 - .22, z0), 0, 'under'))
    return f


def sedan():
    A = lambda z: 1.02 - (z - .93) * 1.14      # front edge of the door glass
    C = lambda z: -1.13 + (z - .93) * .55
    return dict(length=5.02, wide=[(-2.51, .845), (-2.2, .885), (-1.4, .915), (0, .925), (1.3, .915), (2.1, .89), (2.51, .855)],
        top=[(-2.51, .93), (-2.35, .955), (-1.5, .965), (-1.1, .945), (1.0, .935), (1.4, .925), (2.0, .89), (2.51, .83)], bottom=[(-2.51, .36), (-2.1, .30), (-1.8, .23), (1.8, .22), (2.2, .24), (2.51, .30)], crease=[(-2.5, .70), (0, .69), (2.5, .67)],
        cabin=dict(belt=.93, roof=1.40, screen=(1.10, .40), rear=(-1.50, -1.02), half=(.845, .655), bow=.09, crown=.028, side=[((.045, A), (.045, lambda z: A(z))), ((lambda z: -.80, -.045), (lambda z: -.80, -.045)), ((lambda z: C(z), -.845), (lambda z: C(z), -.845))], floor=(-1.25, .98), seats=[-.35, -1.20], rear_sill=.02),
        doors=[[(1.085, .27), (1.085, .80), (1.07, .925)], [(0, .27), (0, 1.33)], [(1.085, .27), (0, .27), (-1.0, .27)], [(-1.0, .27), (-1.06, .40), (-1.16, .62), (-1.17, .925)]],
        lids=[[(-.80, 2.40), (-.80, 1.22), (-.72, 1.16), (.72, 1.16), (.80, 1.22), (.80, 2.40)], [(-.78, 2.40), (.78, 2.40)], [(-.80, -2.42), (-.80, -1.62), (-.74, -1.57), (.74, -1.57), (.80, -1.62), (.80, -2.42)]],
        tail=[[(-.60, .985), (-.60, .56), (.60, .56), (.60, .985)]], nose_lean=.10, tail_lean=-.10,
        fit=[grille(.40, .545, .745, 5, 22, thick=.004), lamps(.455, .80, .565, .735, 2), tail_lamps(.62, .835, .60, .80, 5, .0, .28), handles([(.16, .80), (-.98, .80)])],
        dress=[lambda c: bumper(c, .36, .50, .05), lambda c: bumper(c, .38, .53, .05, False), molding(.60, .045, -2.42, 2.40), lambda c: c.add(*[box(sorted((x * (side(c, 2.30, .66) - .01), x * (side(c, 2.30, .66) + .008))), (2.25, 2.42), (.62, .70), .004, 'lamp_amber') for x in (1, -1)]), lips(), mirrors(.86, .965, 'chrome'), number(0, .60, '7JH 482'.replace(' ', '')), wipers, aerial(1.75), below], rims='cover')


def wagon():
    """The sedan with a long roof, a rack and a tailgate."""
    p = sedan(); A = p['cabin']['side'][0][0][1]; D = lambda z: -2.16 + (z - .93) * .42
    p['cabin'].update(rear=(-2.36, -2.10), half=(.845, .665), side=[((.045, A), (.045, A)), ((-.86, -.045), (-.86, -.045)), ((D, -.945), (D, -.945))], roof=1.42, floor=(-2.0, .98), rear_post=1.1)
    p.update(top=[(-2.51, .93), (-2.35, .945), (-1.5, .945), (1.0, .935), (1.4, .925), (2.0, .89), (2.51, .83)], lids=p['lids'][:2], tail=[[(-.76, .925), (-.76, .54), (.76, .54), (.76, .925)]],
        doors=p['doors'][:1] + [[(0, .27), (0, 1.35)], [(1.085, .27), (0, .27), (-1.0, .27)], [(-1.0, .27), (-1.04, .40), (-1.0, .70), (-.905, .93), (-.905, 1.35)]])
    p['fit'] = [grille(.40, .545, .745, 9, 0, thick=.010), lamps(.455, .80, .565, .735, 1, (.76, .835, .565, .735)), tail_lamps(.78, .870, .56, .90, 7, .0, .0), handles([(.16, .80), (-.80, .80)])]
    p['dress'] = [lambda c: bumper(c, .36, .50, .05), lambda c: bumper(c, .38, .53, .05, False), molding(.60, .045, -2.42, 2.40, .010, 'chrome'), blinker(2.33, .66, .15), lips(), mirrors(.86, .985, 'chrome'), number(0, .60, '42F718'), wipers, aerial(1.75), below, rack(-2.0, .10),
        lambda c: c.add(box((-.10, .10), (-c.L - .02, -c.L + .03), (.80, .83), .008, 'chrome'))]
    return p


def saloon():
    """An older four-door with round lamps and more chrome."""
    A = lambda z: .80 - (z - .95) * 1.0
    return dict(length=5.35, wide=[(-2.67, .88), (-2.2, .93), (-1.4, .965), (0, .97), (1.3, .965), (2.2, .945), (2.67, .915)], top=[(-2.67, .92), (-2.5, .955), (-1.6, .965), (-1.2, .955), (.9, .945), (1.4, .945), (2.2, .925), (2.67, .885)],
        bottom=[(-2.67, .38), (-2.2, .32), (-1.9, .24), (1.9, .23), (2.3, .26), (2.67, .33)], crease=[(-2.6, .80), (0, .80), (2.6, .79)], crease_r=.05, edge_r=.03, wheels=(1.62, -1.45), radius=.35, rim=.195,
        cabin=dict(belt=.95, roof=1.415, screen=(.95, .36), rear=(-1.50, -1.12), half=(.87, .68), bow=.10, crown=.030, side=[((.045, A), (.045, A)), ((-.86, -.045), (-.86, -.045))], floor=(-1.25, .84), seats=[-.42, -1.25], rear_post=1.6),
        doors=[[(.965, .28), (.965, .945)], [(0, .28), (0, 1.35)], [(.965, .28), (-.92, .28)], [(-.92, .28), (-1.0, .45), (-1.10, .66), (-1.02, .85), (-.945, .945)]],
        lids=[[(-.84, 2.56), (-.84, 1.10), (-.76, 1.03), (.76, 1.03), (.84, 1.10), (.84, 2.56)], [(-.82, 2.56), (.82, 2.56)], [(-.84, -2.58), (-.84, -1.64), (-.77, -1.58), (.77, -1.58), (.84, -1.64), (.84, -2.58)]], tail=[[(-.52, .97), (-.52, .56), (.52, .56), (.52, .97)]],
        nose_bow=.03, nose_lean=.02, tail_lean=-.05, fit=[grille(.38, .54, .80, 13, 0, thick=.007), round_lamps(.52, .69, .083), round_lamps(.715, .69, .083), tail_lamps(.54, .87, .62, .80, 3, .25, .0), handles([(.14, .835), (-.80, .835)])],
        dress=[lambda c: bumper(c, .36, .51, .05, True, 'chrome', .62, False, .16), lambda c: bumper(c, .38, .54, .05, False, 'chrome', .62, False, .16), molding(.46, .030, -2.5, 2.5, .009, 'chrome'), blinker(2.45, .60, .16, .05), blinker(-2.45, .66, .14, .05, 'lamp_red'), lips(.006, .018, 'chrome'), mirrors(.74, .985, 'chrome', (.15, .10), .06), number(0, .60, '3P9 615'.replace(' ', '')), wipers, aerial(1.9), below], rims='steel')


def police():
    p = sedan(); p['cabin']['trim'] = 'black'; p['rims'] = 'steel'; p['wheel_paint'] = 'black'; p['dress'] = p['dress'] + [light_bar, push_bar(.42, .74, .36, .14)]; return p


def coupe():
    """Long nose, short tail, two doors."""
    A = lambda z: .40 - (z - .90) * 1.15; B = lambda z: -.98 + (z - .90) * .9
    return dict(length=4.95, wide=[(-2.47, .87), (-1.9, .945), (-1.35, .965), (-.4, .93), (1.4, .955), (2.1, .93), (2.47, .885)], top=[(-2.47, .90), (-2.3, .93), (-1.4, .955), (-.6, .91), (.6, .90), (1.4, .905), (2.1, .87), (2.47, .80)],
        bottom=[(-2.47, .40), (-2.0, .32), (-1.7, .22), (1.8, .21), (2.1, .24), (2.47, .32)], crease=[(-2.4, .74), (-1.3, .76), (0, .66), (1.4, .72), (2.4, .68)], crease_r=.14, wheels=(1.52, -1.32), radius=.34, rim=.195, tyre=.235, rims='spoke',
        cabin=dict(belt=.90, roof=1.295, screen=(.66, .02), rear=(-1.72, -.92), half=(.84, .60), bow=.12, crown=.028, sill=.05, head=.085, side=[((-.62, A), (-.62, A)), ((B, -.70), (B, -.70))], floor=(-1.0, .55), seats=[-.62], rear_post=2.0, rear_sill=.04),
        doors=[[(.68, .26), (.68, .905)], [(.68, .26), (-.62, .26)], [(-.62, .26), (-.70, .40), (-.70, .905)]], lids=[[(-.80, 2.36), (-.80, .84), (-.72, .77), (.72, .77), (.80, .84), (.80, 2.36)], [(-.78, 2.36), (.78, 2.36)], [(-.76, -2.38), (-.76, -1.86), (.76, -1.86), (.76, -2.38)]],
        fit=[grille(.38, .47, .67, 4, 1), round_lamps(.52, .58, .080), round_lamps(.71, .58, .080), tail_lamps(.36, .80, .60, .74, 2, .0, .0), handles([(-.50, .78)])],
        dress=[lambda c: bumper(c, .34, .44, .03, True, 'chrome', .4, False), lambda c: bumper(c, .40, .51, .03, False, 'chrome', .4, False), lips(.008, .022), mirrors(.42, .93, 'chrome', (.13, .09), .05), number(0, .58, 'L52 907'.replace(' ', '')), wipers, below])


def pickup():
    """A plain half-ton truck."""
    A = lambda z: .80 - (z - 1.12) * .95
    return dict(length=5.30, wide=[(-2.65, .945), (-2.3, .965), (0, .975), (1.6, .97), (2.3, .955), (2.65, .925)], top=[(-2.65, 1.135), (.9, 1.125), (1.3, 1.12), (2.2, 1.09), (2.65, 1.04)], bottom=[(-2.65, .52), (-2.2, .44), (2.0, .42), (2.65, .48)], crease=[(-2.6, .88), (2.6, .88)], crease_r=.05, edge_r=.028, end_r=.035,
        wheels=(1.68, -1.52), radius=.375, rim=.205, arch=.455, tyre=.235, axle=.375, track=.13, bed=(-2.57, -.56, .80), nose_bow=.03, nose_lean=.03, tail_bow=.0, tail_lean=0,
        cabin=dict(belt=1.12, roof=1.72, screen=(.90, .44), rear=(-.46, -.38), half=(.885, .70), bow=.09, crown=.03, side=[((-.24, A), (-.24, A))], floor=(-.40, .82), seats=[-.28], trim='black', rear_post=1.6),
        doors=[[(.93, .46), (.93, 1.12)], [(.93, .46), (-.32, .46)], [(-.32, .46), (-.32, 1.62)], [(-.505, .40), (-.505, 1.20)]], lids=[[(-.86, 2.56), (-.86, 1.05), (-.80, .99), (.80, .99), (.86, 1.05), (.86, 2.56)], [(-.84, 2.56), (.84, 2.56)]], tail=[[(-.74, 1.2), (-.74, .66), (.74, .66), (.74, 1.2)]],
        fit=[grille(.50, .70, .95, 4, 0, 'chrome', .020), lamps(.56, .82, .775, .945, 1), lamps(.56, .82, .70, .745, 1, None, .006, 'black'), tail_lamps(.79, .905, .66, 1.02, 6, .0, .25), handles([(-.18, .985)])],
        dress=[lambda c: bumper(c, .44, .62, .05, True, 'chrome', .35, False), lambda c: bumper(c, .46, .60, .06, False, 'chrome', .12, False), molding(.74, .055, -2.58, 2.56, .010), blinker(2.50, .86, .12, .14), lips(.016, .035), mirrors(.66, 1.17, 'chrome', (.17, .22), .10), number(0, .62, 'CP4 291'.replace(' ', '')), wipers, aerial(1.2, .78), below], rims='steel')


def lifted():
    """The same truck on big tyres, with a bar over the bed, lamps on it and tubes in front."""
    p = pickup(); p.update(radius=.44, axle=.31, rim=.21, arch=.515, tyre=.31, track=.10, rims='spoke'); p['dress'] = [d for d in p['dress']] + [roll_bar, push_bar(.60, .98, .52, .17), lambda c: c.add(*[tube([(x * .98, -1.0 + .1, .40), (x * 1.0, -.2, .36), (x * 1.0, .7, .36), (x * .98, 1.05, .40)], .030, 'chrome', 10) for x in (1, -1)])]; return p


def offroad():
    """A square two-door with round lamps and its spare on the tail."""
    A = lambda z: .56 - (z - 1.12) * .75
    return dict(length=4.55, wide=[(-2.27, .90), (0, .92), (2.0, .915), (2.27, .89)], top=[(-2.27, 1.115), (.7, 1.115), (1.2, 1.12), (2.27, 1.08)], bottom=[(-2.27, .52), (-1.9, .46), (1.8, .46), (2.27, .52)], crease=[(-2.2, .95), (2.2, .95)], crease_r=.04, edge_r=.022, end_r=.030, belly=.02,
        wheels=(1.36, -1.22), radius=.385, rim=.205, arch=.47, tyre=.25, axle=.375, track=.09, nose_bow=.01, nose_lean=.0, tail_bow=0, tail_lean=0,
        cabin=dict(belt=1.115, roof=1.80, screen=(.68, .40), rear=(-2.24, -2.18), half=(.865, .755), bow=.05, corner=.05, crown=.03, side=[((-.42, A), (-.42, A)), ((-2.0, -.52), (-2.0, -.52))], floor=(-1.9, .55), seats=[-.36, -1.25], trim='black', rear_post=1.3),
        doors=[[(.64, .50), (.64, 1.115)], [(.64, .50), (-.47, .50)], [(-.47, .50), (-.47, 1.70)]], lids=[[(-.80, 2.20), (-.80, .80), (.80, .80), (.80, 2.20)], [(-.80, 2.18), (.80, 2.18)]], tail=[[(-.70, 1.2), (-.70, .60), (.70, .60), (.70, 1.2)]],
        fit=[grille(.46, .76, .98, 0, 11, 'paint', .014, 'paint'), round_lamps(.655, .87, .095), tail_lamps(.76, .855, .70, .96, 4, .0, .3), handles([(-.33, .985)])],
        dress=[lambda c: bumper(c, .46, .60, .06, True, 'white', .10, False), lambda c: bumper(c, .46, .60, .05, False, 'white', .10, False), blinker(2.05, .98, .10, .05), lips(.022, .05, 'black'), mirrors(.46, 1.17, 'black', (.15, .17), .08), number(-.50, .63, '814 044'.replace(' ', '')), wipers, below, spare(1.02)], rims='steel', wheel_paint='white')


def van():
    """A one-box van with a stub of a nose."""
    A = lambda z: 1.52 - (z - 1.20) * .62
    return dict(length=5.10, wide=[(-2.55, .955), (-2.3, .985), (1.6, .985), (2.2, .965), (2.55, .92)], top=[(-2.55, 1.19), (1.5, 1.185), (1.9, 1.15), (2.55, 1.02)], bottom=[(-2.55, .44), (-2.2, .38), (2.0, .36), (2.55, .42)], crease=[(-2.5, .92), (2.5, .90)], crease_r=.06, end_r=.05,
        wheels=(1.72, -1.45), radius=.355, rim=.20, arch=.425, tyre=.225, axle=.355, track=.12, nose_lean=.14, tail_bow=.02, tail_lean=.0,
        cabin=dict(belt=1.18, roof=2.02, screen=(1.66, 1.10), rear=(-2.50, -2.44), half=(.945, .83), bow=.12, corner=.09, edge=.09, crown=.05, head=.24, side=[((.62, A), (.62, A)), ((-.62, .48), (-.62, .48)), ((-2.2, -.74), (-2.2, -.74))], floor=(-2.1, 1.40), seats=[.42, -.75, -1.7], trim='black', rear_post=1.6),
        doors=[[(1.58, .42), (1.58, 1.18)], [(1.58, .42), (.55, .42)], [(.55, .42), (.55, 1.88)], [(-.68, .42), (-.68, 1.88)], [(.55, .42), (-.68, .42)]], lids=[[(-.78, 2.46), (-.78, 1.86), (.78, 1.86), (.78, 2.46)], [(-.76, 2.44), (.76, 2.44)]], tail=[[(0, .56), (0, 1.88)], [(-.80, 1.88), (-.80, .56), (.80, .56), (.80, 1.88)]],
        fit=[grille(.46, .66, .88, 4, 0), lamps(.52, .80, .70, .87, 1), tail_lamps(.84, .93, .66, 1.06, 6, .0, .25), handles([(.70, 1.03), (.40, 1.03)])],
        dress=[lambda c: bumper(c, .42, .57, .05, True, 'chrome', .4, False), lambda c: bumper(c, .44, .58, .05, False, 'chrome', .3, False), molding(.74, .06, -2.46, 2.40, .009), blinker(2.36, .80, .10, .14), lips(), mirrors(1.36, 1.25, 'black', (.16, .20), .09), number(-.40, .64, '6HC 350'.replace(' ', '')), wipers, below], rims='steel')


def box_truck():
    """A van's cab in front of a box body."""
    p = van(); g = p['cabin']; A = g['side'][0][0][1]
    p.update(chassis=1.30, length=6.60, wide=[(-3.3, .80), (.9, .82), (1.35, .985), (2.4, .985), (2.95, .965), (3.3, .92)], top=[(-3.3, .80), (1.1, .80), (1.35, 1.16), (2.25, 1.185), (2.65, 1.15), (3.3, 1.02)], bottom=[(-3.3, .56), (1.1, .50), (1.5, .38), (2.8, .36), (3.3, .42)], crease=[(-3.3, .68), (1.1, .68), (1.4, .9), (3.3, .90)], wheels=(2.47, -1.85), radius=.40, rim=.215, arch=.47, axle=.40, track=.06)
    A2 = lambda z: A(z) + .75
    g.update(screen=(2.41, 1.85), rear=(1.36, 1.42), half=(.945, .83), side=[((1.55, A2), (1.55, A2))], floor=(1.45, 2.15), seats=[1.55], rear_glass=False, rear_post=1.6)
    p['doors'] = [[(2.33, .42), (2.33, 1.18)], [(2.33, .42), (1.48, .42)], [(1.48, .42), (1.48, 1.88)]]; p['lids'] = [[(-.78, 3.21), (-.78, 2.61), (.78, 2.61), (.78, 3.21)]]; p['tail'] = []
    p['fit'] = [grille(.46, .66, .88, 4, 0), lamps(.52, .80, .70, .87, 1), handles([(1.62, 1.03)])]
    p['dress'] = [lambda c: bumper(c, .42, .57, .05, True, 'chrome', .4, False), blinker(3.11, .80, .10, .14), mirrors(2.11, 1.25, 'black', (.18, .30), .22), wipers, below, cargo(-3.4, 1.22, .95, 3.10, 1.10)]; return p


CARS = {'sedan': sedan, 'saloon': saloon, 'wagon': wagon, 'police': police, 'coupe': coupe, 'pickup': pickup, 'pickup-lifted': lifted, 'offroad': offroad, 'van': van, 'box-truck': box_truck}


def finish(c, out):
    objs = [o for o in c.parts if o is not None and o.name in bpy.data.objects and len(o.data.polygons)]
    for o in objs:
        if o.name != 'body': o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(35))
        for m in list(o.modifiers): o.modifiers.remove(m)
    bpy.ops.object.select_all(action='DESELECT'); body = next(o for o in objs if o.name == 'body')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); me = body.data
    used = {}
    for i, m in enumerate(me.materials): used.setdefault(m.name if m else 'black', []).append(i)
    # A box map in metres, so that the game's scans and dirt lie on it at their own scale.
    uv = me.uv_layers.get('UVMap') or me.uv_layers.new(name='UVMap')
    for f in me.polygons:
        n = f.normal; a = max(range(3), key=lambda i: abs(n[i])); i, j = [(1, 2), (0, 2), (0, 1)][a]
        for l in f.loop_indices: v = me.vertices[me.loops[l].vertex_index].co; uv.data[l].uv = (v[i], v[j])
    bpy.ops.object.material_slot_remove_unused(); tris = sum(len(f.vertices) - 2 for f in me.polygons)
    bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', use_selection=True, export_yup=True, export_apply=False, export_tangents=False)
    return tris


def make(name, out, fine=True):
    global FINE
    FINE = fine; bpy.ops.wm.read_factory_settings(use_empty=True); c = Car(CARS[name]()); c.build(); return finish(c, out)


if __name__ == '__main__':
    import time
    folder = sys.argv[1]; names = sys.argv[2:] or [f'{n}.{q}' for n in CARS for q in (0, 2)]
    for n in names:
        t = time.time(); base, q = n.rsplit('.', 1); tris = make(base, os.path.join(folder, n + '.glb'), q == '0'); print(n, tris, 'triangles', round(time.time() - t, 1), 's')
