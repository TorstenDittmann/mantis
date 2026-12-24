"""What a man carries into the city: a canvas rucksack with a flap, a rolled blanket, a coil of rope and an ice axe.

  blender -b --python pack.py -- PACKS WORK

Reads WORK/man.blend for the coat that it hangs on, and writes WORK/pack.glb, pack_mid.glb and pack_far.glb with one part, "pack", on the skeleton of everybody.
The canvas is cut too large and falls over what is in the sack, so its folds are those of cloth.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tailor import *
import finish

with bpy.data.libraries.load(f'{WORK}/man.blend') as (there, here): here.objects = ['clothes', 'hood_up']
coat, hood = here.objects
for o in (coat, hood):
    scene.collection.objects.link(o)
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None
bpy.context.view_layer.update()
worn = tree_of(coat); behind = tree_of(hood)
TOP, LOW = NECK.z - .085, WAIST + .015
print('PACK from', LOW, 'to', TOP, 'waist', WAIST, 'hood reaches', max(v.co.y for v in hood.data.vertices), 'down to', min(v.co.z for v in hood.data.vertices))
back = []
for k in range(9):
    z = LOW + (TOP - LOW) * k / 8; hits = [worn.ray_cast(Vector((x / 100, .6, z)), Vector((0, -1, 0)))[0] for x in range(-13, 14, 2)]
    back.append(max([h.y for h in hits if h is not None] or [.12]))
back = [max(back[max(0, k - 1):k + 2]) for k in range(9)]


def wall(z):
    """Where the coat ends behind him."""
    t = max(0, min(7.999, (z - LOW) / (TOP - LOW) * 8)); k = int(t); return back[k] + (back[k + 1] - back[k]) * (t - k)


def sack(name, mid, w, h, d, grow, frames, lumps, seed, against=None, cols=104, rows_=72, pull=0.0):
    """A sack around lumpy things. mid is the middle of its bottom on the side of the man, w its width, h its height, d its depth."""
    def form(inset, bumps):
        rows = []
        for j in range(rows_ + 9):
            # The last rows close it above and below.
            t = max(0, min(1, (j - 4) / rows_)); shut = max(0, 4 - j, j - rows_ - 4) / 4.5; z = mid.z + inset + (h - 2 * inset) * t
            wide, deep = w * (1 - .10 * t - .16 * t ** 5) / 2, d * (1 - .22 * t + .10 * math.sin(math.pi * min(1, t * 1.5))) / 2; ring = []
            for i in range(cols):
                a = TAU * i / cols; c, s = math.cos(a), math.sin(a); r = 1 / (abs(c) ** 3.2 + abs(s) ** 3.2) ** (1 / 3.2)
                p = Vector((c * r * (wide - inset), s * r * (deep - inset), 0)) * (1 - shut ** 2.2)
                away = Vector((c, s, 0)); p += away * bumps * noise.noise(Vector((p.x * 9, p.y * 9 + seed, z * 9))) * (1 - shut)
                base = against(z) if against else mid.y
                ring.append(Vector((mid.x + p.x, max(base + inset, base + deep + p.y), z)))
            rows.append(ring)
        return closed(name, rows)
    inner = form(.010, lumps); collider(inner, .003); o = form(0, lumps * .5)
    pins = {}
    for v in o.data.vertices:
        base = against(v.co.z) if against else mid.y
        if v.co.y < base + .004: pins[v.index] = 1.0
    settle(o, frames, grow=grow, stiff=22, bend=1.2, pins=pins, gravity=.9, itself=False)
    bpy.data.objects.remove(inner); unwrap(o); kind(o, 'canvas'); return o


bag = sack('bag', Vector((0, 0, LOW)), .345, TOP - LOW, .185, .10, 46, .030, 1, wall)
collider(bag, .003); on_bag = tree_of(bag)
sides = []
for s in (1, -1):
    z = LOW + .035; hit = on_bag.ray_cast(Vector((s * .5, wall(z) + .085, z + .08)), Vector((-s, 0, 0)))[0]
    o = sack(f'side{s}', Vector((0, -.055, 0)), .125, .185, .068, .09, 30, .016, 5 + s, None, 56, 34)
    turn = Matrix.Translation(Vector((hit.x - s * .008, wall(z) + .090, z))) @ Matrix.Rotation(-s * math.pi / 2, 4, 'Z') @ Matrix.Translation(Vector((0, .055, 0)))
    o.data.transform(turn); sides.append(o)

# ---- The flap over the top, one sheet that falls

rows = []; heart = Vector((0, wall(TOP) + .080, TOP - .150)); high = max(v.co.z for v in bag.data.vertices)
for j in range(48):
    # Directions from the middle of the sack: up behind his shoulders, over the top and down on the far side.
    a = -.50 + 2.28 * j / 47; d = Vector((0, math.sin(a), math.cos(a))); row = []
    for i in range(60):
        x = (i / 59 - .5) * .325; hit = None; inside = 0
        while hit is None and inside < 12: hit = on_bag.ray_cast(heart + Vector((x * (1 - inside * .08), 0, 0)) + d * .4, -d, .5)[0]; inside += 1
        p = hit if hit is not None else heart + d * .15
        row.append(Vector((x, p.y, p.z - .012 * max(0, inside - 1))) + d * .008)
    rows.append(row)
for _ in range(4): rows = [rows[0]] + [[rows[j][i] if i in (0, 59) else (rows[j - 1][i] + rows[j + 1][i] + rows[j][i - 1] + rows[j][i + 1] + rows[j][i] * 2) / 6 for i in range(60)] for j in range(1, 47)] + [rows[-1]]
flap = tube('flap', rows, closed=False)
settle(flap, 26, grow=.030, stiff=24, bend=1.6, pins={i: 1.0 for i in range(120)}, gravity=.8)
m = flap.modifiers.new('t', 'SOLIDIFY'); m.thickness, m.offset = .0045, 1; apply(flap, {'SOLIDIFY'})
if sum(p.normal.dot(p.center - Vector((0, wall(TOP) + .08, TOP - .1))) for p in flap.data.polygons) < 0: flap.data.flip_normals()
unwrap(flap); kind(flap, 'canvas')
shell = join('shell', [bag, flap] + sides); on = tree_of(shell)


def out_at(x, z, lift=.0):
    hit = on.ray_cast(Vector((x, .8, z)), Vector((0, -1, 0)))[0]; return (hit if hit is not None else Vector((x, wall(z) + .17, z))) + Vector((0, lift, 0))


def smooth(path, times=4):
    for _ in range(times): path = [path[0]] + [(path[i - 1] + path[i] * 2 + path[i + 1]) / 4 for i in range(1, len(path) - 1)] + [path[-1]]
    return path


def buckle(at, w=.017, h=.015):
    pts = []
    for i in range(29):
        a = TAU * i / 28; c, s = math.cos(a), math.sin(a); r = 1 / max(abs(c) ** 5 + abs(s) ** 5, 1e-6) ** .2; pts.append(at + Vector((c * w * r, .006, s * h * r)))
    return roll('buckle', pts[:-1], .0021, 0, 7)


leather, metal, rope, wool = [], [], [], []
for x in (-.092, .092):
    low = LOW + .055; path = smooth([out_at(x, TOP - .02 - (TOP - .02 - low) * k / 47) for k in range(48)], 3)
    leather.append(ribbon(path, .021, lambda p, i: Vector((0, 1, .05)), .0032, 'strap', over=on)); metal.append(buckle(out_at(x, TOP - .215, .006)))

# ---- The blanket, rolled and held by two straps

R = .056; ROLL = Vector((0, wall(TOP) + .086, 0)); ROLL.z = max(h.z for h in (on.ray_cast(Vector((x / 100, ROLL.y, 3)), Vector((0, 0, -1)))[0] for x in range(-10, 11, 2)) if h is not None) + R * .93; rows = []
for i in range(41):
    x = (i / 40 - .5) * .43; tight = 1 - .20 * sum(math.exp(-((x - g) / .017) ** 2) for g in (-.105, .105)) + .06 * noise.noise(Vector((x * 9, 2, 0))); row = []
    for k in range(131):
        a = TAU * 3.25 * k / 130; r = (.010 + (R - .010) * k / 130 + .0016 * noise.noise(Vector((x * 14, a, 1)))) * tight; loose = .006 * noise.noise(Vector((a * .6, 7, 0)))
        row.append(ROLL + Vector((x + loose * (1 if x > 0 else -1) * (abs(x) / .215) ** 6, math.cos(a - .9) * r * 1.06, math.sin(a - .9) * r)))
    rows.append(row)
blanket = tube('blanket', rows, closed=False); m = blanket.modifiers.new('t', 'SOLIDIFY'); m.thickness, m.offset = .0052, 0; apply(blanket, {'SOLIDIFY'}); unwrap(blanket); kind(blanket, 'knit'); wool.append(blanket)
for x in (-.105, .105):
    ring = [ROLL + Vector((x, math.cos(TAU * k / 48) * R * .90, math.sin(TAU * k / 48) * R * .85)) for k in range(49)]; leather.append(ribbon(ring, .019, lambda p, i: Vector((0, p.y - ROLL.y, p.z - ROLL.z)), .003, 'band')); metal.append(buckle(ROLL + Vector((x, R * .93, 0)), .015, .013))

# ---- The rope: three strands twisted, in five turns, tied around the middle of its upper end


def cord(path, r, name, lay=.034):
    """Three strands that wind around each other."""
    line = [path[0]]; step = .0062
    for p in path[1:]:
        while (p - line[-1]).length > step: line.append(line[-1] + (p - line[-1]).normalized() * step)
    n = len(line); rows = []; side = Vector((0, 1, 0))
    for i, p in enumerate(line):
        way = (line[min(n - 1, i + 1)] - line[max(0, i - 1)]).normalized(); side = (side - way * side.dot(way)).normalized(); over = way.cross(side); turn = TAU * i * step / lay; end = min(1, .55 + .25 * min(i, n - 1 - i))
        rows.append([p + (side * math.cos(b) + over * math.sin(b)) * r * end * (1 + .17 * math.cos(3 * (b - turn / 3 * 1.0))) for b in [TAU * k / 9 for k in range(9)]])
    return tube(name, rows)


HANG_ = Vector((.018, 0, TOP - .035)); path = []
for k in range(5 * 60 + 14):
    a = TAU * k / 60 + math.pi / 2; turn = k / 60; i = int(turn); u = turn - i; wide, tall = .083 + .010 * math.sin(i * 2.3 + 1), .150 + .012 * math.sin(i * 1.7)
    low = (1 - math.sin(a)) / 2; x = HANG_.x + math.cos(a) * wide * (.45 + .75 * low ** .7) + .010 * math.sin(turn * 2.1); z = HANG_.z + (math.sin(a) - 1) * tall
    path.append((x, z, .007 + .0088 * (i % 3) + .004 * math.sin(turn * 5) + .010 * (1 - low)))
path = smooth([out_at(max(-.16, min(.16, x)), max(LOW + .03, z), y) for x, z, y in path], 14); rope.append(cord(path, .0060, 'coil'))
knot = sum(path[::60], Vector()) / len(path[::60]); knot = Vector((HANG_.x, out_at(HANG_.x, HANG_.z - .035).y + .016, HANG_.z - .045)); wrap = []
for k in range(6 * 24):
    a = TAU * k / 24; wrap.append(knot + Vector((math.cos(a) * .036, math.sin(a) * .024, -.030 + .0118 * k / 24)))
wrap += [wrap[-1] + Vector((.01 * k / 4, .004, .010 * k / 4)) for k in range(1, 5)]; rope.append(cord(wrap, .0060, 'wrap'))

# ---- The axe: head down in a loop, its shaft up beside the blanket

X = -.128; foot = out_at(X, LOW + .045, .019); tip = Vector((X - .012, ROLL.y + R + .017, TOP + .255)); way = (tip - foot).normalized(); flat = Vector((1, 0, 0)); deep = way.cross(flat).normalized()
shaft = [[foot + way * (tip - foot).length * k / 14 + (flat * math.cos(b) * .0105 + deep * math.sin(b) * .0155) * (1 if 0 < k < 14 else .75) for b in [TAU * i / 14 for i in range(14)]] for k in range(15)]
leather.append(closed('shaft', shaft))
head = []
for k in range(33):
    # From the broad blade over the eye to the point of the pick, which bends towards the shaft.
    t = k / 32; x = -.098 + .285 * t; blade = ease(.30, 0, t); pick = ease(.42, 1, t); eye = math.exp(-((t - .345) / .075) ** 2)
    at = foot + flat * x + way * (-.012 + .034 * pick * pick + .012 * blade); tall, thick = .0085 + .008 * eye - .0072 * pick - .0058 * blade, .0060 + .026 * blade + .0115 * eye - .0035 * pick
    head.append([at + way * math.cos(b) * tall + deep * math.sin(b) * thick for b in [TAU * i / 12 for i in range(12)]])
metal.append(closed('head', head)); spike = [[tip + way * z + (flat * math.cos(b) + deep * math.sin(b)) * r for b in [TAU * i / 10 for i in range(10)]] for z, r in ((-.05, .0135), (-.002, .0125), (.0, .006), (.05, .0008))]; metal.append(closed('spike', spike))
for t in (.10, .62): c = foot + way * (tip - foot).length * t; leather.append(ribbon([c + flat * math.cos(TAU * k / 24) * .017 + deep * math.sin(TAU * k / 24) * .021 for k in range(25)], .015, lambda p, i, c=c: p - c, .0025, 'loop'))

# ---- Two straps over his shoulders and under his arms

straps = []
for s in (1, -1):
    c = Vector((s * .095, MIDDLE, NECK.z - .16)); ways = [(.0, 1, .30), (0, .9, .75), (.02, .45, 1), (.03, 0, 1), (.03, -.5, 1), (.02, -1, .55), (.05, -1, 0), (.14, -1, -.55), (.42, -.9, -.95), (.8, -.35, -1.25), (.75, .30, -1.45), (.35, .9, -1.5)]
    path = []
    for k in range(80):
        u = k / 79 * (len(ways) - 1); i = min(len(ways) - 2, int(u)); d = Vector(ways[i]).normalized().lerp(Vector(ways[i + 1]).normalized(), u - i).normalized(); d.x *= s
        hit = worn.ray_cast(c, d, .5)[0]; path.append((hit if hit is not None else c + d * .16) + d * .004)
    path = smooth(path, 8); o = ribbon(path, .036, lambda p, i, c=c: p - c, .0045, 'carry', over=worn); straps.append(o)
    spot = path[44]; b = roll('buckle', [spot + Vector((math.cos(TAU * i / 24) * .023, -.013, math.sin(TAU * i / 24) * .015)) for i in range(24)], .0024, 0, 7); straps.append(kind(b, 'metal'))
    weights_from(coat, o, 6); kind(o, 'leather'); weights_from(coat, b, 0)

# ---- Together. How loose a place is tells the game what swings: the coil the more the lower, and the edge of the flap a little.

for o, what in [(o, 'leather') for o in leather] + [(o, 'metal') for o in metal]: kind(o, what)
swing = lambda p: .08 + .9 * ease(HANG_.z - .01, HANG_.z - .30, p.z)
for o in rope: kind(o, 'hide', swing)
load = [shell] + leather + metal + rope + wool
for o in load:
    rigid(o, 'spine_03')
    for v in o.data.vertices: w = .35 * ease(LOW + .25, LOW, v.co.z); o.vertex_groups['spine_03'].add([v.index], 1 - w, 'REPLACE'); o.vertex_groups['spine_02'].add([v.index], w, 'REPLACE')
pack = join('pack', load + straps)
coat.name, hood.name = 'clothes', 'hood_up'
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o not in (pack, coat, hood): bpy.data.objects.remove(o)
for m in list(pack.modifiers): pack.modifiers.remove(m)
bpy.ops.wm.save_as_mainfile(filepath=f'{WORK}/pack.blend')
finish.colour([pack, coat], rig, {'pack': ('clothes',)}); bpy.data.objects.remove(hood); print('PACK', len(pack.data.vertices), finish.size(pack))
for name, most in (('pack', 60000), ('pack_mid', 13000), ('pack_far', 1500)): finish.fewer([pack], lambda o: most / finish.size(o)); finish.write(f'{WORK}/{name}.glb', [pack], False, rig)
