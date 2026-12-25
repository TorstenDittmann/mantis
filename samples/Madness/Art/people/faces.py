"""Our own faces of the expedition, from numbers alone: skin with eyes, mouth and ears, eyeballs, teeth, the line of the brows, and what a face can do.

  blender -b --python faces.py -- SKELETON OUTPUT [NAME ...]

SKELETON is a GLB with the man's bones. form.py holds the forms. Writes OUTPUT/head_NAME.glb, which sculpt.py finishes and paints, and OUTPUT/head_shapes.glb.
All heads have the same points in the same order. Nobody here is a real person.
"""
import bpy, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import form
from form import Man, ease, EYE, BALL

BONES, OUT, *ONLY = sys.argv[sys.argv.index('--') + 1:]
FACES = {
    # A geologist of fifty-four, long and dry, who has slept badly for a year.
    'dyer': Man(long=.008, high=.005, wide=-.04, jaww=-.06, noseL=-.0022, hump=1., noseW=.92, hollow=1.7, cheek=1.25, lips=.72, age=1.3, open=.93, ear=.98, back=.005, slope=.005, tilt=-.5, chin=1.1, seed=1),
    # Twenty-three, quick and thin, all eyes. The one people like at once.
    'danforth': Man(lipsW=.96, wide=-.05, jaww=-.10, noseW=.90, nose=1.0, noseL=.0004, hollow=1.35, cheek=1.1, jaw=.6, open=1.03, wing=22, back=.003, age=.05, brow=.85, lips=1.0, chin=1.15, long=.001, seed=2),
    # A biologist of fifty who fills a tent: broad, bearded, never in doubt.
    'lake': Man(square=.08, wide=.05, jaww=.03, noseW=1.16, nose=1.08, hump=.5, fat=.7, hollow=.4, brow=1.3, jaw=1.3, age=1., high=.003, neck=.05, chin=1.2, open=.95, seed=3),
    # Twenty-four, freckled, cheerful, with a gap in his moustache.
    'gedney': Man(wide=.02, jaww=-.02, noseL=.0030, nose=.88, noseW=1.08, fat=.45, hollow=.35, cheek=1.2, age=.15, long=-.003, cleft=1., wing=22, brow=.8, lipsW=1.05, tilt=.4, seed=4),
    # An engineer of forty-five with a boxer's nose and a level look.
    'pabodie': Man(square=.13, high=-.002, wide=.02, jaww=.035, noseW=1.12, nose=.92, hump=1.5, bent=.0022, brow=1.45, cheek=1.35, jaw=1.5, chin=1.35, cleft=.8, lips=.8, open=.90, age=.8, seed=5),
    # Four more faces for all the others, whom beard, cap and glasses tell apart.
    'old': Man(age=1.6, noseW=1.12, nose=1.15, noseL=-.0025, hollow=1.6, lips=.65, ear=1.03, slope=.009, back=.003, square=.05, open=.86, tilt=-1., cheek=1.2, wide=-.01, seed=6),
    'broad': Man(square=.18, high=-.005, wide=.07, jaww=.045, noseW=1.2, nose=.86, fat=.9, hollow=.3, cheek=1.5, open=.86, tilt=.7, age=.7, neck=.06, seed=7),
    'dark': Man(noseW=1.30, nose=.86, lips=1.45, cheek=1.35, brow=.95, hollow=.8, age=.4, high=.002, wide=-.01, seed=8),
    'lean': Man(back=.007, square=-.05, wide=-.06, jaww=-.12, long=.007, nose=1.08, noseW=.86, hollow=1.5, cheek=1.1, tilt=.8, lipsW=.92, age=.5, chin=1.1, seed=9),
}
scene = bpy.context.scene


def mesh(name, V, F, uv, weights, rig, colour):
    """uv has one place for each corner of a face, or for each point. weights: bone name to a number for each point."""
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, v)) for v in V], [], F); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); layer = m.uv_layers.new(name='UVMap').data
    uv = np.asarray(uv); m.materials.append(bpy.data.materials.new(name))
    at = [q for q in uv] if len(uv) == len(layer) else [uv[l.vertex_index] for l in m.loops]
    for l, q in zip(layer, at): l.uv = q
    m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); m.update()
    for bone, w in weights.items():
        g = o.vertex_groups.new(name=bone)
        for i in np.nonzero(w > .004)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
    o.modifiers.new('a', 'ARMATURE').object = rig; o.parent = rig
    c = m.color_attributes.new('Color', 'FLOAT_COLOR', 'POINT'); m.color_attributes.active_color = c
    full = np.ones((len(V), 4), np.float32); full[:, :3] = colour; c.data.foreach_set('color', full.ravel()); return o


def held(P):
    """How neck and back share a head."""
    x, y, z = P.T; s = z - .33 * (y + .03); head = ease(1.578, 1.612, s); back = ease(1.566, 1.532, z) * .85 * (1 - head); return {'head': head, 'neck_01': 1 - head - back, 'spine_03': back}


def hairy(P):
    """Where hair grows: from a line over the brow that steps back at the temples, down before the ears, and to the nape."""
    x, y, z = P.T; a = np.abs(x); line = 1.7640 + .0085 * np.exp(-((a - .040) / .014) ** 2) - .004 * np.exp(-(x / .010) ** 2)
    line = np.where(y > -.098, 1.7640 + (1.690 - 1.7640) * ease(-.098, -.076, y), line); line = np.where(y > -.066, 1.690 + (1.720 - 1.690) * ease(-.066, -.058, y), line); line = np.where(y > -.030, 1.720 + (1.628 - 1.720) * ease(-.030, -.010, y), line); return z > line


def cheeks(P, nose, m):
    """Green is cold skin, blue is where a beard grows."""
    x, y, z = P.T; a = np.abs(x); d = lambda c: np.linalg.norm(P - c, axis=1); cold = 1 - ease(.012, .034, d(nose + (0, .008, .004)))
    for s in (1, -1): cold = np.maximum(cold, .75 * (1 - ease(.012, .036, d(nose + (s * .041, .030, .006)))))
    green = np.maximum(cold, .5 * ease(.076, .083, a) * ease(1.640, 1.660, z)); line = 1.642 - .030 * (1 - ease(.030, .060, a)) + .034 * ease(-.10, -.066, y)
    beard = (1 - ease(line - .008, line + .006, z)) * ease(1.566, 1.592, z) * ease(-.050, -.072, y); beard = np.maximum(beard, (.35 + .65 * ease(.002, .009, a)) * (1 - ease(.022, .034, a)) * ease(1.6265, 1.6310, z) * (1 - ease(1.6395, 1.6440, z)) * (y < -.12))
    return green, beard * ease(.85, 1.25, np.hypot(x / .0275, (z - 1.6200) / .0100))


def ball():
    """An eyeball that looks at -Y, with the clear front standing out a little. Its picture has the pupil in the middle."""
    V, F, uv = [], [], []; N, R = 32, 20
    for s in (1, -1):
        k = len(V); c = np.array([s * EYE[0], EYE[1], EYE[2]]); V.append(c - (0, BALL + .0006, 0)); uv.append((.5, .5))
        for i in range(1, R + 1):
            t = i / R * 2.1; r = BALL + .0006 * float(ease(.62, .15, t))
            for j in range(N): b = j / N * math.tau; V.append(c + r * np.array([math.sin(t) * math.cos(b), -math.cos(t), math.sin(t) * math.sin(b)])); uv.append((.5 + s * .23 * t * math.cos(b), .5 + .23 * t * math.sin(b)))
        F += [(k, k + 1 + j, k + 1 + (j + 1) % N) for j in range(N)]; F += [(k + 1 + (i - 1) * N + j, k + 1 + i * N + j, k + 1 + i * N + (j + 1) % N, k + 1 + (i - 1) * N + (j + 1) % N) for i in range(1, R) for j in range(N)]
    return np.array(V), F, np.array(uv), 1 + R * N


def teeth():
    """Fourteen teeth above and fourteen below, each a rounded block of its own, in two bows of gum."""
    V, F, uv, low = [], [], [], []; N, R = 12, 7
    def bow(s, wide, deep): return np.array([wide * math.sin(s), -.1100 - deep * math.cos(s)])
    # Middle of each tooth in degrees along the bow, its width, height and depth.
    kinds = [(7.4, .0085, .0098, .0062), (21.5, .0066, .0088, .0060), (34.5, .0076, .0100, .0072), (47.5, .0070, .0080, .0086), (60, .0070, .0076, .0090), (75, .0098, .0068, .0100), (92, .0096, .0062, .0098)]; cell = 0
    for up in (1, 0):
        wide, deep = (.0262, .0392) if up else (.0242, .0358)
        for s in (1, -1):
            for t, w, h, d in kinds:
                if not up: w *= .86 if t < 30 else .97; h *= .92
                a = math.radians(t); p = bow(a * s, wide, deep); q = bow(a * s + .01, wide, deep) - p; q /= np.linalg.norm(q); out = np.array([q[1], -q[0]]); k = len(V); r = np.random.default_rng(int(t * 10) + 7 * up + s); lean = r.normal(0, .06); drop = r.normal(0, .0003)
                q = q * math.cos(lean) + out * math.sin(lean); out = np.array([q[1], -q[0]]); edge = (1.6168 if up else 1.6166) + drop - (.0006 if up else -.0002) * (t > 40)
                for i in range(R + 1):
                    e = i / R; body = min(1, (1 - (1 - min(1, e / .30)) ** 2.6) ** .5 + .02) * (1 - .22 * e ** 2); thick = (.30 + .70 * min(1, e * 1.6) if t < 40 else .80 + .2 * min(1, e * 2)) * (body if e < .2 else 1 - .15 * e)
                    for j in range(N):
                        b = j / N * math.tau; c_, s_ = math.cos(b), math.sin(b); c_, s_ = np.sign(c_) * abs(c_) ** .72, np.sign(s_) * abs(s_) ** .80; at = p + q * (c_ * w / 2 * body) + out * (s_ * d / 2 * thick - .0012 * (1 - e) ** 2 * (t < 40)); V.append((at[0], at[1], edge + (1 if up else -1) * e * h)); low.append(1 - up); uv.append(((cell % 7 + .08 + .84 * j / N) / 7, (cell // 7 + .06 + .88 * e) / 4 * .5))
                    if i: F += [(k + (i - 1) * N + j, k + (i - 1) * N + (j + 1) % N, k + i * N + (j + 1) % N, k + i * N + j) if up == (np.cross(q, out) > 0) else (k + (i - 1) * N + (j + 1) % N, k + (i - 1) * N + j, k + i * N + j, k + i * N + (j + 1) % N) for j in range(N)]
                V.append((*(p - out * .0012 * (t < 40)), edge)); low.append(1 - up); uv.append(((cell % 7 + .5) / 7, (cell // 7 + .01) / 4 * .5)); F += [(len(V) - 1, k + (j + 1) % N, k + j) if up == (np.cross(q, out) > 0) else (len(V) - 1, k + j, k + (j + 1) % N) for j in range(N)]; cell += 1
    crowns = len(V)
    # The gums: a rounded roll along each bow, scalloped between the teeth. Behind the lower one lies the tongue.
    for up in (1, 0):
        k = len(V); M, Q = 60, 10; wide, deep = (.0262, .0392) if up else (.0242, .0358); sgn = 1 if up else -1; z0 = (1.6168 + .0078) if up else (1.6166 - .0074)
        for i in range(M + 1):
            a = (i / M - .5) * 2 * 1.78; p = bow(a, wide, deep); q = bow(a + .01, wide, deep) - p; q /= np.linalg.norm(q); out = np.array([q[1], -q[0]]); near = min(abs(abs(math.degrees(a)) - t) / 7 for t, *_ in kinds); scallop = .0012 * min(1, near) - .0004
            for j in range(Q):
                b = j / Q * math.tau; at = p + out * (.0040 * math.cos(b)); V.append((at[0], at[1], z0 + sgn * (.0052 + .0060 * math.sin(b)) - sgn * scallop * max(0, -math.sin(b)))); low.append(1 - up); uv.append((.02 + .96 * i / M, .55 + .10 * (1 - up) + .09 * j / Q))
            if i: F += [(k + (i - 1) * Q + j, k + (i - 1) * Q + (j + 1) % Q, k + i * Q + (j + 1) % Q, k + i * Q + j)[::-sgn] for j in range(Q)]
    k = len(V); M, Q = 16, 16
    for i in range(M + 1):
        t = i / M; half = .0185 * math.sin(math.pi * min(1, .06 + .94 * t) ** .5 * .62 + .0) ** .7 if t > 0 else .002; y = -.1425 + .062 * t
        for j in range(Q): b = j / Q * math.tau; V.append((half * math.cos(b), y, 1.6085 + .0050 * math.sin(math.pi * min(1, .15 + t)) + .0042 * math.sin(b) - .0012 * math.exp(-(math.cos(b) * half / .002) ** 2) * (math.sin(b) > 0))); low.append(1); uv.append((.05 + .9 * t, .78 + .2 * j / Q))
        if i: F += [(k + (i - 1) * Q + j, k + i * Q + j, k + i * Q + (j + 1) % Q, k + (i - 1) * Q + (j + 1) % Q) for j in range(Q)]
    return np.array(V), F, np.array(uv), np.array(low)


def key(o, moves):
    o.shape_key_add(name='Basis'); here = np.array([tuple(v.co) for v in o.data.vertices])
    for n, d in moves.items():
        if np.abs(d).max() < 2e-5: continue
        o.shape_key_add(name=n).data.foreach_set('co', (here + d).astype(np.float32).ravel())


def export(name, parts, rig):
    bpy.ops.object.select_all(action='DESELECT')
    for o in [rig] + parts: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/head_{name}.glb', export_format='GLB', use_selection=True, export_animations=False, export_vertex_color='ACTIVE', export_active_vertex_color_when_no_material=True, export_materials='EXPORT', export_image_format='NONE',
        export_tangents=False, export_morph=True, export_morph_normal=False, export_all_influences=False, export_yup=True, export_apply=False)


def whole(m, fine, ear):
    """Head and ears in one: places, faces, picture places for each corner, who belongs to the lower lip, and which points are head."""
    V, F, uv, low, same = form.build(m, fine); parts = [(V, F, uv)]
    for s in (1, -1): v, f, q = form.ear(m, *ear); parts.append((v * (s, 1, 1), f if s < 0 else [g[::-1] for g in f], form.place(q, s < 0)))
    for s in (1, -1): v, f, q = form.tear(m); parts.append((v * (s, 1, 1), f if s < 0 else [g[::-1] for g in f], form.place(q, s < 0)))
    at, faces, corners = 0, [], []; F = [list(dict.fromkeys(f)) for f in F]
    for k, (v, f, q) in enumerate(parts):
        for g in f:
            seen, own = set(), []
            for i in g:
                j = int(same[i]) if k == 0 else i
                if j not in seen: seen.add(j); own.append(i)
            if len(own) > 2: faces.append([at + (int(same[i]) if k == 0 else i) for i in own]); corners += [q[i] for i in own]
        at += len(v)
    places = np.concatenate([p[0] for p in parts]); return places, faces, np.array(corners), V, low, places[len(V):]


def build(name, man):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.gltf(filepath=BONES); rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); rig.name = 'Man'
    for o in list(bpy.data.objects):
        if o is not rig: bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    for side, s in (('l', 1), ('r', -1)):
        b = rig.data.edit_bones.get('eye_' + side) or rig.data.edit_bones.new('eye_' + side); b.parent = rig.data.edit_bones['head']; d = b.tail - b.head; c = rig.matrix_world.inverted() @ __import__('mathutils').Vector((s * EYE[0], EYE[1], EYE[2])); b.head, b.tail = c, c + (d if d.length > .001 else __import__('mathutils').Vector((0, -.02, 0)))
    bpy.ops.object.mode_set(mode='OBJECT')
    P, F, uv, V, low, more = whole(man, 1, (72, 26)); nose = P[np.argmin(P[:, 1])]; green, blue = cheeks(P, nose, man); used = np.zeros(len(P), bool); used[[i for f in F for i in f]] = True; keep = np.nonzero(used)[0]; new = np.full(len(P), -1); new[keep] = np.arange(len(keep))
    skin = mesh('skin', P[keep], [[int(new[i]) for i in f] for f in F], uv, {b: w[keep] for b, w in held(P).items()}, rig, np.stack([np.ones(len(keep)), green[keep], blue[keep]], 1))
    q, f, u, _, _, _ = whole(man, .46, (26, 9)); g, b = cheeks(q, nose, man); far = mesh('far', q, f, u, held(q), rig, np.stack([np.full(len(q), .9), g, b], 1))
    on = hairy(P[keep]) & (keep < len(V)); at = P[keep][on]; scalp = mesh('scalp', at, [(i, i + 1, i + 2) for i in range(len(at) - 2)], np.zeros((len(at), 2)), {'head': np.ones(len(at))}, rig, (.9, 0, 0))
    v, f, u, half = ball(); left = np.arange(len(v)) < half; eyes = mesh('eyes', v, f, u, {'eye_l': left * 1., 'eye_r': ~left * 1.}, rig, (1, 0, 0))
    v, f, u, l = teeth(); mouth = mesh('teeth', v, f, u, {'head': np.ones(len(v))}, rig, (1, 0, 0)); key(mouth, {'jawOpen': form.opened(v, l * 1.)})
    # The brows are a line of points on the bone over the eyes. The game sets hairs along it.
    line = [(s * x, z + dz) for s in (1, -1) for x, z in zip(np.linspace(.012, .0555, 24), 1.7078 + .0034 * np.sin(np.linspace(.1, 2.6, 24)) - .0022 * np.linspace(0, 1, 24) ** 3 + man.tilt * .0006) for dz in (-.0011, .0011)]
    pts = np.array([V[np.argmin((V[:, 0] - x) ** 2 + (V[:, 2] - z) ** 2 + 9 * (V[:, 1] > -.06))] for x, z in line]); brows = mesh('brows', pts, [(i, i + 1, i + 2) for i in range(len(pts) - 2) if i != 46 and i != 47], np.zeros((len(pts), 2)), {'head': np.ones(len(pts))}, rig, (.9, 0, 0))
    parts = [skin, far, scalp, eyes, mouth, brows]
    if name == 'danforth' or 'shapes' in ONLY:
        twin = skin.copy(); twin.data = skin.data.copy(); scene.collection.objects.link(twin); key(twin, {n: d[keep] for n, d in form.shapes(man, 1, V, low, more, np.zeros(len(more), int)).items()}); export('shapes', [twin], rig); print('SHAPES', len(twin.data.shape_keys.key_blocks) - 1); bpy.data.objects.remove(twin)
    # Red is how open a point lies to the sky.
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 48; scene.world = scene.world or bpy.data.worlds.new('w'); scene.world.light_settings.distance = .12
    for o in (far, scalp, brows): o.hide_render = True
    bpy.ops.object.select_all(action='DESELECT')
    for o in (skin, eyes, mouth): o.data.color_attributes.active_color = o.data.color_attributes.new('open', 'FLOAT_COLOR', 'POINT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    for o in (skin, eyes, mouth):
        n = len(o.data.vertices); a, c = np.empty(n * 4, np.float32), np.empty(n * 4, np.float32); o.data.color_attributes['open'].data.foreach_get('color', a); o.data.color_attributes['Color'].data.foreach_get('color', c); c[0::4] = a[0::4]
        if o is mouth:
            for q in range(3): c[q::4] = .30 + .70 * np.clip(np.repeat(ease(-.118, -.146, np.array([v.co.y for v in o.data.vertices])), 1), 0, 1)
        o.data.color_attributes['Color'].data.foreach_set('color', c); o.data.color_attributes.remove(o.data.color_attributes['open']); o.data.color_attributes.active_color = o.data.color_attributes['Color']
    export(name, parts, rig)
    for o in parts: print('PART', name, o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons))


for name in [n for n in ONLY if n != 'shapes'] or FACES: build(name, FACES[name])
