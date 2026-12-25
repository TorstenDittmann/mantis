"""Model the camp, the poles and the stones: python3 camp.py SCANS OUT.glb. SCANS holds the boulders of ASSETS.md as glTF."""
import math, random, sys
import bpy, bmesh
from mathutils import Vector, noise
from shapes import B, begin, box, export, finish, lathe, plate, rounded, tube, parts

random.seed(11)
WOOD, RED, ROPE, IRON = (.62, .46, .30), (.62, .16, .05), (.55, .46, .32), (.05, .05, .052)
WHITE = (.80, .77, .69)

# ---- The ger: a lattice wall and a flat cone under felt, tied with ropes. Its door looks at the truck, along -Z.
begin('ger')
R, WALL, PEAK, RING = 2.7, 1.5, 2.45, .55
SIDES = 96


def skin(r0, r1, y0, y1, rows, folds, name, color, gap=None, lap=0., out=0.):
    """One sheet of felt between two heights. It sags and has folds."""
    bm = bmesh.new()
    grid = []
    for j in range(rows + 1):
        t = j / rows
        row = []
        for i in range(SIDES + 1):
            a = math.tau * i / SIDES
            f = noise.noise(Vector((math.cos(a) * 3.1, math.sin(a) * 3.1, t * 1.3 + lap))) * folds + abs(noise.noise(Vector((math.cos(a) * 9, math.sin(a) * 9, t * .7 + 5 + lap)))) * folds * .8
            r = r0 + (r1 - r0) * t + f * (1 - .5 * t) + out
            y = y0 + (y1 - y0) * t + (noise.noise(Vector((math.cos(a) * 2, math.sin(a) * 2, 7 + lap))) * .05 if j in (0, rows) else 0)
            row.append(bm.verts.new(B((math.sin(a) * r, y, math.cos(a) * r))))
        grid.append(row)
    for j in range(rows):
        for i in range(SIDES):
            a = math.tau * (i + .5) / SIDES
            if gap and abs(a - math.pi) < gap:
                continue
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    return finish(bm, name, color)


skin(R, R - .03, -.35, WALL + .02, 14, .07, 'wool', WHITE, .21)
skin(R + .10, RING + .05, WALL - .22, PEAK, 16, .05, 'wool', (.84, .81, .73), None, 2., .02)
# A second, shorter sheet on the roof, and the flap over the smoke ring, folded back.
skin(R + .12, 1.5, WALL - .10, WALL + (PEAK - WALL) * .56, 8, .04, 'wool', (.76, .72, .63), None, 4., .05)
lathe('wood', (0, PEAK + .02, 0), 1, [(RING + .05, -.04), (RING + .05, .05), (RING - .03, .07), (RING - .05, -.04)], RED, 40)
for k in range(4):
    a = math.pi * k / 4
    tube('wood', [(math.cos(a) * RING, PEAK + .06, math.sin(a) * RING), (0, PEAK + .16, 0), (-math.cos(a) * RING, PEAK + .06, -math.sin(a) * RING)], .018, RED, 6)
plate('wool', [(-.62, -.62), (.62, -.62), (.62, .1), (-.62, .1)], .03, lambda a, b, d: (a, PEAK + .10 + d - max(0, abs(a) - .4) * .3, b + .15), (.70, .66, .57), .01)
# Ropes: around the wall, and over the roof.
for y, r in ((.35, R + .085), (.78, R + .085), (1.18, R + .10)):
    tube('rope', [(math.sin(a) * r, y + .02 * math.sin(a * 7 + y * 9), math.cos(a) * r) for a in (math.pi + .23 + (math.tau - .46) * i / 70 for i in range(71))], .016, ROPE, 6)
for k in range(10):
    a = math.tau * (k + .5) / 10
    pts = []
    for i in range(9):
        t = i / 8
        r = R + .16 + (RING + .12 - R - .16) * t
        b = a + (.5 if k % 2 else -.5) * (1 - t) * .5
        pts.append((math.sin(b) * r, WALL - .16 + (PEAK - WALL + .22) * t + .035, math.cos(b) * r))
    b = a + (.5 if k % 2 else -.5) * .5
    pts.insert(0, (math.sin(b) * (R + .11), .4, math.cos(b) * (R + .11)))
    tube('rope', pts, .014, ROPE, 6)
# The door in its frame.
D = -(R + .03)
for s in (-1, 1):
    box('wood', (s * .50, .66, D), (.11, 1.62, .20), RED, .012)
box('wood', (0, 1.47, D), (1.12, .12, .22), RED, .012)
box('wood', (0, -.08, D), (1.12, .14, .24), RED, .012)
for s in (-1, 1):
    box('wood', (s * .225, .69, D - .02), (.43, 1.38, .05), (.70, .25, .07), .008)
    for y in (.36, .98):
        box('wood', (s * .225, y, D - .05), (.27, .42, .02), (.10, .27, .30), .006)
        lathe('wood', (s * .225, y, D - .06), 2, [(0, -.012), (.09, -.012), (.10, 0), (.06, .012)], (.78, .58, .16), 24)
lathe('metal', (.06, .68, D - .06), 2, [(0, -.05), (.018, -.05), (.018, .01)], IRON, 12)
# Warm light falls out between the wall and the door and through the ring.
box('glow', (0, .69, D + .02), (.92, 1.40, .01), (1, 1, 1), 0)
lathe('glow', (0, PEAK + .0, 0), 1, [(0, .0), (RING - .06, .0)], (1, 1, 1), 32)
# The stove pipe.
tube('metal', [(.24, PEAK - .3, -.18), (.24, PEAK + .95, -.18)], .065, IRON, 14)
lathe('metal', (.24, PEAK + 1.03, -.18), 1, [(.0, .08), (.15, 0), (.145, -.02), (0, .03)], IRON, 18)
for a in range(3):
    t = math.tau * a / 3
    tube('metal', [(.24 + .055 * math.cos(t), PEAK + .92, -.18 + .055 * math.sin(t)), (.24 + .055 * math.cos(t), PEAK + 1.03, -.18 + .055 * math.sin(t))], .008, IRON, 5)

# ---- What stands around it
begin('yard')
# A lamp on a post beside the door.
tube('wood', [(-1.5, -.5, -3.5), (-1.47, 1.72, -3.52)], .045, (.42, .32, .22), 9)
tube('metal', [(-1.47, 1.66, -3.52), (-1.33, 1.75, -3.56), (-1.22, 1.70, -3.6)], .011, IRON, 6)
lathe('metal', (-1.22, 1.44, -3.6), 1, [(0, -.16), (.075, -.16), (.075, -.12), (.05, -.10)], IRON, 18)
lathe('glow', (-1.22, 1.44, -3.6), 1, [(.045, -.10), (.062, -.03), (.055, .05), (.03, .09)], (1, 1, 1), 18)
lathe('metal', (-1.22, 1.44, -3.6), 1, [(.03, .09), (.075, .10), (.05, .15), (.03, .19), (0, .2)], IRON, 18)
for s in (-1, 1):
    tube('metal', [(-1.22 + s * .06, 1.33, -3.6), (-1.22 + s * .085, 1.45, -3.6), (-1.22 + s * .05, 1.6, -3.6), (-1.22, 1.68, -3.6)], .005, IRON, 5)
# Split wood in a stack between two stakes.
for s in (-1, 1):
    tube('wood', [(3.4 + s * .95, -.4, -1.6), (3.4 + s * .97, 1.0, -1.6)], .035, (.5, .38, .26), 8)
for row in range(8):
    for k in range(13 - row % 2):
        x, y = 3.4 - .86 + (k + (row % 2) * .5) * .143, .05 + row * .115
        r = .062 + .012 * random.random()
        z = -1.6 + random.uniform(-.05, .05)
        n = random.choice((3, 4, 5))
        a0 = random.random() * 6
        lathe('wood', (x, y, z), 2, [(0, -.24), (r, -.24), (r * 1.02, .24), (0, .24)], tuple(c * random.uniform(.75, 1.15) for c in (.62, .47, .31)), n + 2)
# A rail for the horses, with a saddle blanket on it.
for x in (-4.9, -7.1):
    tube('wood', [(x, -.5, -2.2), (x + .03, 1.35, -2.2)], .055, (.45, .35, .25), 9)
tube('wood', [(-4.7, 1.22, -2.2), (-7.3, 1.27, -2.2)], .045, (.5, .39, .28), 9)
bm = bmesh.new()
rows = []
for j in range(21):
    t = j / 20
    row = []
    for i in range(15):
        x = -6.3 + i * .055
        y = 1.30 - abs(t - .5) * 1.3 if abs(t - .5) > .06 else 1.30
        z = -2.2 + math.copysign(min(.06, abs(t - .5) * .5), t - .5) + .015 * math.sin(i * .9 + t * 4)
        row.append(bm.verts.new(B((x, y, z))))
    rows.append(row)
for j in range(20):
    for i in range(14):
        bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
finish(bm, 'wool', (.45, .09, .05))
# Sacks and a chest by the door, which the last truck brought.
for x, y, z, s, t in ((1.35, .22, -3.15, 1, .2), (1.85, .2, -2.95, .92, 1.1), (1.62, .56, -3.05, .9, .6)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=14, radius=1)
    for v in bm.verts:
        p = v.co.normalized()
        q = Vector([math.copysign(abs(c) ** .7, c) for c in p])
        w = noise.noise(q * 2.2 + Vector((x, z, 0))) * .13 + noise.noise(q * 6 + Vector((x, z, 3))) * .05
        q = q * (1 + w)
        c, d = math.cos(t), math.sin(t)
        v.co = B((x + (q.x * .33 * c - q.y * .23 * d) * s, y + q.z * .19 * s, z + (q.x * .33 * d + q.y * .23 * c) * s))
    finish(bm, 'canvas', (.55, .47, .34))

# ---- A pole that marks the way: a heap of stones, a post and blue scarves, which are cut here and move in the shader
begin('pole')
tube('wood', [(0, -.4, 0), (.02, 1.3, .01), (.05, 2.9, .0)], .05, (.55, .43, .30), 10)
tube('wood', [(.24, -.1, .1), (-.02, 1.55, -.02)], .03, (.5, .39, .28), 8)
tube('wood', [(-.26, -.1, .06), (.05, 1.45, .02)], .03, (.47, .36, .26), 8)
for y in (1.36, 1.42, 1.48, 2.70, 2.76, 2.82):
    lathe('rope', (.03 + .015 * (y - 1.3), y, 0), 1, [(.05, -.03), (.066, 0), (.05, .03)], ROPE, 14)
for k, (y, turn, long, wide) in enumerate(((2.78, 0, 1.25, .20), (2.72, .5, 1.0, .17), (2.62, -.4, .85, .18), (1.46, .25, .8, .16), (1.40, -.3, .65, .15))):
    bm = bmesh.new()
    grid = []
    for i in range(25):
        t = i / 24
        row = []
        for j in range(5):
            w = (j / 4 - .5) * wide * (.35 + .65 * min(1, t * 4))
            row.append(bm.verts.new(B((.05 + .012 * k, y + w - t * t * .18 * long, .05 + long * t))))
        grid.append(row)
    for i in range(24):
        for j in range(4):
            bm.faces.new((grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]))
    # The red channel holds how free a place is, green tells the scarves apart.
    o = finish(bm, 'scarf', (1, 1, 1))
    tint = o.data.color_attributes['Color']
    for f in o.data.polygons:
        for l in f.loop_indices:
            z = -o.data.vertices[o.data.loops[l].vertex_index].co.y
            tint.data[l].color = ((z - .05) / long, k / 5, (z - .05) / 1.25, 1)

# ---- Stones, cut down from scans. Each has the size -1 to 1 along X.
scans = sys.argv[1]
SIZES = {0: 2600, 1: 420}
for index, name in enumerate(('namaqualand_boulder_05', 'namaqualand_boulder_06', 'boulder_01', 'rock_07')):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f'{scans}/{name}/{name}.gltf')
    fresh = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    rock = fresh[0]
    mesh = rock.data
    mesh.transform(rock.matrix_world)
    low = Vector([min(v.co[i] for v in mesh.vertices) for i in range(3)])
    high = Vector([max(v.co[i] for v in mesh.vertices) for i in range(3)])
    long = max(high[0] - low[0], high[1] - low[1])
    turned = high[1] - low[1] > high[0] - low[0]
    for level, count in SIZES.items():
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=long * .0005)
        for v in bm.verts:
            p = (v.co - (low + high) / 2) * (2 / long)
            v.co = Vector((p.y, -p.x, p.z)) if turned else p
        copy = bpy.data.meshes.new('r')
        bm.to_mesh(copy)
        bm.free()
        o = bpy.data.objects.new('r', copy)
        bpy.context.collection.objects.link(o)
        faces = sum(len(p.vertices) - 2 for p in copy.polygons)
        if faces > count:
            m = o.modifiers.new('d', 'DECIMATE')
            m.ratio = count / faces
        done = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(o)
        bm = bmesh.new()
        bm.from_mesh(done)
        begin(f'stone{index}{level}')
        o = finish(bm, 'rock', (1, 1, 1))
        o.data.shade_smooth()
    for o in list(bpy.data.objects):
        if o not in before and not any(o in g for g in parts.values()):
            bpy.data.objects.remove(o)

export(sys.argv[2])
