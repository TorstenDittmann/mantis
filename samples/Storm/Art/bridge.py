"""Build the room that the ship is steered from: python bridge.py SOURCES ../Assets/bridge.glb. SOURCES comes from scans.py.

It stands in the ship's own meters, like ship.py. Bridge.cs moves the wheel, the lever, the wipers, the needles, and
all that swings or rolls about when the ship heels.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from shapes import Glb, Model, TAU, photo, plain, spin, unit
import scans

SOURCES, OUT = sys.argv[1:3]
rng = np.random.default_rng(7)
pic = lambda name, slot: f'{SOURCES}/t/{name}/{slot}.jpg'

FLOOR, CEIL = 28., 30.95
SILL, HEAD = 28.92, 30.72
LOW, HIGH = -61.62, -61.06          # The windows lean out: X at the sill and at the head.
WINGS, BACK, WING_BACK, ROOM = 15.8, -75.4, -69.0, 13.
WINDOWS = 17

m = Model({k: v for k, v in dict(wall=2.2, trim=1.4, floor=2.4, desk=1.6, dark=.8, steel=1.2, rubber=1, leather=.7, wood=1.3, glass=1, radar=1, chart=1, conning=1, dial=1, red=1, white=1, paper=1, lamp=1, night=1, label=1).items()})
part = lambda: Model(m.tiles)


def face(model, mat, p, n, uv=((0, 1), (1, 1), (1, 0), (0, 0)), tint=1):
    p = np.asarray(p, float)
    t = [(0, 1, 2), (0, 2, 3)] if np.cross(p[1] - p[0], p[2] - p[0]) @ np.asarray(n, float) > 0 else [(0, 2, 1), (0, 3, 2)]
    model.put(mat, p, [unit(n)] * 4, uv, t, tint)


# Floor and ceiling
def slab(mat, y, up, tint):
    for x0, x1, w in ((BACK, WING_BACK, ROOM), (WING_BACK, LOW + .1, WINGS)):
        x, z = np.meshgrid(np.linspace(x0, x1, 9), np.linspace(-w, w, 33), indexing='ij')
        p = np.stack([x, np.full_like(x, y), z], -1)
        m.grid(mat, p, p[..., [0, 2]] / m.tiles[mat], tint, flip=up)
slab('floor', FLOOR, True, .9)
slab('wall', CEIL, False, .55)
for z in np.arange(-15, 15.1, 1.5): m.box('trim', ((BACK + LOW) / 2 if abs(z) < 13 else -65.3, CEIL - .01, z), (13.6 if abs(z) < 13 else 7.2, .03, .04), None, .004, .5)
for x in np.arange(-75, -61.5, 1.5): m.box('trim', (x, CEIL - .01, 0), (.04, .03, 2 * (WINGS if x > -69 else ROOM)), None, .004, .5)

# The front: a wall to the sill, leaning windows, and a beam over them.
wide = 2 * WINGS / WINDOWS
m.box('wall', (LOW - .02, (FLOOR + SILL) / 2, 0), (.10, SILL - FLOOR, 2 * WINGS), None, .01, .75)
m.box('trim', (LOW - .16, SILL + .0, 0), (.36, .05, 2 * WINGS), None, .012, .55)
m.box('wall', (HIGH - .02, (HEAD + CEIL) / 2 + .02, 0), (.10, CEIL - HEAD + .06, 2 * WINGS), None, .01, .5)
lean = np.arctan2(HIGH - LOW, HEAD - SILL)
turn = spin((0, 0, 1), -lean)
tall = np.hypot(HIGH - LOW, HEAD - SILL)
mid = np.array(((LOW + HIGH) / 2, (SILL + HEAD) / 2, 0))
for i in range(WINDOWS + 1):
    z = -WINGS + wide * i
    m.box('trim', mid + (0, 0, z), (.16, tall + .06, .12), turn, .02, .5)
    m.box('rubber', mid + np.array((.02, 0, 0)) + (0, 0, z), (.05, tall, .17), turn, .01, .6)
for i in range(WINDOWS):
    z = -WINGS + wide * (i + .5)
    h = wide / 2 - .06
    for a, b in ((LOW, SILL), (HIGH, HEAD)): m.box('rubber', (a, b + (.03 if b == SILL else -.03), z), (.07, .07, 2 * h), turn, .01, .6)
    face(m, 'glass', [(LOW + .03, SILL, z - h), (LOW + .03, SILL, z + h), (HIGH + .03, HEAD, z + h), (HIGH + .03, HEAD, z - h)], (-1, .3, 0),
         ((0, 1), (1, 1), (1, 0), (0, 0)), (i / 32, 1 if 5 <= i <= 11 else 0, 0))
# Sides of the wings and their backs, with windows and doors.
def window_x(z, x0, x1, inward):
    """A pane in a wall along X."""
    for x in (x0, x1): m.box('trim', (x, (SILL + HEAD) / 2, z), (.12, HEAD - SILL + .1, .14), None, .02, .5)
    face(m, 'glass', [(x0, SILL, z), (x1, SILL, z), (x1, HEAD, z), (x0, HEAD, z)], (0, 0, inward), ((0, 1), (1, 1), (1, 0), (0, 0)), (20 / 32, 0, 0))
for s in (1, -1):
    z = s * (WINGS + .02)
    m.box('wall', ((WING_BACK + LOW) / 2, (FLOOR + SILL) / 2, z), (LOW - WING_BACK, SILL - FLOOR, .1), None, .01, .75)
    m.box('wall', ((WING_BACK + LOW) / 2, (HEAD + CEIL) / 2 + .02, z), (LOW - WING_BACK + .6, CEIL - HEAD + .04, .1), None, .01, .5)
    for a, b in zip(np.linspace(WING_BACK, LOW, 5)[:-1], np.linspace(WING_BACK, LOW, 5)[1:]): window_x(z, a, b, -s)
    m.box('wall', ((WING_BACK), (FLOOR + CEIL) / 2, s * 14.4), (.1, CEIL - FLOOR, 2.9), None, .01, .7)
    m.box('wall', ((BACK + WING_BACK) / 2, (FLOOR + CEIL) / 2, s * ROOM), (WING_BACK - BACK, CEIL - FLOOR, .1), None, .01, .7)
    # The door to the deck, with its lever, a round window and a sign.
    d = np.array((WING_BACK + .07, 0, s * 14.4))
    m.box('trim', d + (0, FLOOR + 1.06, 0), (.08, 2.12, 1.02), None, .03, .45)
    m.box('white', d + (.05, FLOOR + 1.05, 0), (.05, 1.95, .86), None, .05, .62)
    m.ring('steel', d + (.09, FLOOR + 1.6, 0), (1, 0, 0), .17, .025, .8, 24, 8)
    m.lathe('dark', d + (.08, FLOOR + 1.6, 0), [(.16, 0), (.16, .005), (0, .005)], 24, .3, axis=(1, 0, 0))
    m.tube('steel', [d + (.10, FLOOR + 1.05, -.3 * s), d + (.17, FLOOR + 1.05, -.3 * s), d + (.17, FLOOR + 1.0, -.08 * s)], .018, 8, 1)
    face(m, 'label', [d + (.085, FLOOR + 2.28 + y, w * .42) for w, y in (((s * 0 + 1), 0), (-1, 0), (-1, .16), (1, .16))], (1, 0, 0), ((0, .25), (1, .25), (1, 0), (0, 0)))
m.box('wall', (BACK, (FLOOR + CEIL) / 2, 0), (.1, CEIL - FLOOR, 2 * ROOM), None, .01, .7)
for z in (-6, 6):
    m.box('trim', (BACK + .06, FLOOR + 1.05, z), (.08, 2.1, .98), None, .03, .5)
    m.box('wood', (BACK + .1, FLOOR + 1.03, z), (.05, 2.0, .86), None, .02, .7)
    m.tube('steel', [(BACK + .13, FLOOR + 1.0, z - .33), (BACK + .19, FLOOR + 1.0, z - .33), (BACK + .19, FLOOR + 1.0, z - .2)], .014, 8)

# The console before the windows. Its top slopes toward the person at the wheel.
X0, X1 = -63.32, -62.42
def console(z0, z1, top=1.02, tint=.8):
    w, c = z1 - z0, (z0 + z1) / 2
    m.box('desk', ((X0 + X1) / 2 + .06, FLOOR + .43, c), (X1 - X0 - .12, .86, w), None, .02, tint * .7)
    m.box('dark', (X0 + .1, FLOOR + .06, c), (.1, .12, w), None, .01, .5)
    s = spin((0, 0, 1), .26)
    m.box('desk', ((X0 + X1) / 2, FLOOR + top - .06, c), (X1 - X0 + .02, .05, w + .02), s, .015, tint)
    m.box('desk', (X1 - .03, FLOOR + top - .04, c), (.07, .32, w + .02), None, .02, tint * .8)
    return s
slope = console(-3.4, -.52); console(.52, 3.4); console(-.52, .52, 1.0)
def on_desk(u, v, z): return np.array((u, v, 0)) @ slope + ((X0 + X1) / 2, FLOOR + .985, z)
def panel(mat, z, w, h, u=.02, rise=.012, tint=1):
    """A lit surface on the slope, seen from behind the console."""
    p = [on_desk(a * h / 2 + u, rise, z + b * w / 2) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))]
    face(m, mat, p, np.array((0, 1, 0)) @ slope, tint=tint)
def buttons(z, u, n, step=.045, rows=1):
    for i in range(n):
        for j in range(rows):
            c = on_desk(u - j * step, .012, z + (i - (n - 1) / 2) * step)
            glow = rng.random()
            m.box('night' if glow > .86 else 'dark', c, (.022, .018, .022), slope, .004, (1, .25, .08) if glow > .93 else (.2, 1, .4) if glow > .86 else .5 + .6 * rng.random())
# Two big screens stand up on the console like monitors.
stand = spin((0, 0, 1), -.72)
def monitor(mat, z, w=.62, h=.56, yaw=0.):
    t = stand @ spin((0, 1, 0), yaw)
    c = np.array((X0 + .47, FLOOR + 1.14, z))
    m.box('dark', c + np.array((.035, 0, 0)) @ t, (.06, h + .07, w + .07), t, .015, .8)
    m.box('dark', c + (.1, -.18, 0), (.16, .16, .2), None, .02, .6)
    q = np.array([(-.001, a * h / 2, b * w / 2) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))]) @ t + c
    face(m, mat, q, np.array((-1, 0, 0)) @ t)
monitor('radar', -1.12, .56, .56, -.20)
monitor('chart', 1.12, .56, .56, .20)
panel('conning', 0, .40, .20, .12)
for z in (-2.5, 2.5):
    panel('dark', z, 1.3, .6, .0, .004, .35)
    buttons(z, .2, 22, .05, 5)
buttons(-.42, -.28, 6, .04, 2); buttons(1.1, -.32, 14, .05, 1); buttons(-1.1, -.32, 14, .05, 1); buttons(.75, .22, 4, .05, 3); buttons(-.75, .22, 4, .05, 3)
for z in (-3.0, -2.0, 2.0, 3.0): # telephones
    c = on_desk(-.22, .03, z)
    m.box('dark', c, (.2, .05, .09), slope, .015, .4)
    for u in (-.075, .075): m.box('dark', c + np.array((u, .035, 0)) @ slope, (.06, .05, .075), slope, .018, .7)
    m.box('dark', c + np.array((0, .055, 0)) @ slope, (.19, .025, .04), slope, .01, .7)
m.tube('steel', [(X0 - .10, FLOOR + .86, -3.4), (X0 - .10, FLOOR + .86, -.62)], .021, 10, 1)
m.tube('steel', [(X0 - .10, FLOOR + .86, .62), (X0 - .10, FLOOR + .86, 3.4)], .021, 10, 1)
for z in (-3.35, -2, -.66, .66, 2, 3.35): m.tube('steel', [(X0 - .10, FLOOR + .86, z), (X0 + .05, FLOOR + .84, z)], .014, 8, 1)
# The stand of the wheel and a grating to stand on.
m.box('desk', (-63.42, FLOOR + .5, 0), (.26, 1.0, .46), None, .04, .55)
m.box('desk', (-63.44, FLOOR + 1.02, 0), (.24, .14, .42), spin((0, 0, 1), .5), .03, .6)
for x in np.arange(-64.5, -63.6, .075): m.box('wood', (x, FLOOR + .03, 0), (.045, .05, 1.3), None, .008, .55 + .3 * rng.random())
# Long shelf under the other windows, with a rail.
for s in (1, -1):
    m.box('desk', (LOW - .42, FLOOR + .86, s * 9.6), (.66, .05, 11.6), None, .015, .6)
    m.box('desk', (LOW - .38, FLOOR + .42, s * 9.6), (.5, .82, 11.4), None, .015, .5)
    for z in np.arange(4.4, 15.4, 1.15): m.box('trim', (LOW - .64, FLOOR + .45, s * z), (.02, .7, 1.08), None, .01, .6)
    m.tube('steel', [(LOW - .82, FLOOR + .9, s * 4), (LOW - .82, FLOOR + .9, s * 15.3)], .021, 10, 1)
    for z in np.arange(4.1, 15.4, 1.85): m.tube('steel', [(LOW - .82, FLOOR + .9, s * z), (LOW - .7, FLOOR + .84, s * z)], .014, 8, 1)
# Overhead panel with round instruments. Each has a number in its color, which the needle shader reads.
m.box('desk', (-61.92, CEIL - .17, 0), (.42, .30, 4.6), spin((0, 0, 1), -.35), .03, .5)
over = spin((0, 0, 1), -.62)
for i in range(6):
    z = -1.75 + .7 * i
    c = np.array((-62.12, CEIL - .22, z))
    m.lathe('dark', c, [(.145, -.02), (.145, .02), (.125, .025), (.125, .012)], 30, .6, axis=np.array((-1, 0, 0)) @ over)
    q = np.array([(-.013, a * .125, b * .125) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))]) @ over + c
    face(m, 'dial', q, np.array((-1, 0, 0)) @ over, tint=((i + .5) / 8, 0, 0))
# Rails under the ceiling to hold on to, and lamps.
for x in (-66.2, -70.5): m.tube('steel', [(x, CEIL - .22, -12.4), (x, CEIL - .22, 12.4)], .02, 8, .8)
for x in (-66.2, -70.5):
    for z in np.arange(-12.2, 12.5, 2.44): m.tube('steel', [(x, CEIL - .22, z), (x, CEIL, z)], .013, 6, .8)
for x, z in ((-64.4, -3.6), (-64.4, 3.6), (-68.3, 0), (-68.3, -7), (-68.3, 7), (-65, -11.5), (-65, 11.5), (-73, -3.2), (-73, 3.2)):
    m.lathe('trim', np.array((x, CEIL - .06, z)), [(.13, .06), (.13, .02), (.11, 0), (.09, .012)], 20, .7)
    m.lathe('night', np.array((x, CEIL - .045, z)), [(.092, 0), (0, -.012)], 20, (1, .10, .04) if x > -70 else (1, .72, .42))
# Two chairs on rails beside the wheel.
def chair(x, z):
    b = np.array((x, FLOOR, z))
    m.box('dark', b + (0, .03, 0), (1.0, .05, .36), None, .01, .5)
    m.tube('steel', [b + (0, .04, 0), b + (0, .56, 0)], .06, 14, .8)
    m.box('leather', b + (.02, .64, 0), (.54, .15, .54), None, .06, .9)
    back = spin((0, 0, 1), .16)
    m.box('leather', b + (-.30, 1.05, 0), (.14, .74, .52), back, .06, .9)
    m.box('leather', b + (-.36, 1.52, 0), (.12, .24, .34), back, .05, .9)
    for s in (1, -1):
        m.box('leather', b + (.02, .90, .33 * s), (.44, .07, .09), None, .03, .8)
        m.tube('steel', [b + (.1, .58, .3 * s), b + (.1, .88, .33 * s)], .018, 8)
chair(-64.75, -2.35); chair(-64.75, 2.35)

# Behind: the chart table with its lamp, lockers, and a low wall with radios.
m.box('desk', (-70.4, FLOOR + .45, 4.6), (1.25, .9, 3.0), None, .02, .55)
m.box('wood', (-70.4, FLOOR + .92, 4.6), (1.35, .05, 3.1), None, .015, .7)
for i in range(4): m.box('trim', (-69.76, FLOOR + .18 + .2 * i, 4.6), (.02, .17, 2.8), None, .008, .5)
face(m, 'paper', [(-70.95, FLOOR + .95, 3.55), (-70.95, FLOOR + .95, 5.35), (-69.95, FLOOR + .95, 5.35), (-69.95, FLOOR + .95, 3.55)], (0, 1, 0))
m.box('desk', (-70.4, FLOOR + .6, -4.6), (.8, 1.2, 3.4), None, .02, .55)
for i in range(3):
    for j in range(3): m.box('dark', (-69.99, FLOOR + .42 + .3 * j, -5.7 + 1.1 * i), (.04, .26, .98), None, .01, .4 + .2 * ((i + j) % 2))
for i in range(40):
    c = (-69.965, FLOOR + .36 + .3 * rng.integers(0, 3) + .12 * rng.random(), -6.1 + 3 * rng.random())
    m.box('night', c, (.012, .012, .012), None, .002, [(.15, 1, .3), (1, .5, .1), (1, .12, .05), (.2, .5, 1)][rng.integers(0, 4)])
for z in np.arange(-11.8, -8, .62): m.box('trim', (BACK + .33, FLOOR + 1.0, z), (.56, 2.0, .6), None, .02, .55)
for z in np.arange(8.4, 12.4, .62): m.box('trim', (BACK + .33, FLOOR + 1.0, z), (.56, 2.0, .6), None, .02, .55)

# Moving parts. Their origins are the points they turn around.
wheel = part()
wheel.ring('leather', (0, 0, 0), (-1, 0, 0), .235, .0175, .75, 48, 12)
wheel.lathe('steel', np.zeros(3), [(.055, -.02), (.055, .025), (.04, .035), (0, .035)], 24, 1, axis=(-1, 0, 0))
for a in (TAU / 4, TAU / 4 + TAU / 3, TAU / 4 - TAU / 3):
    w = np.array((0, np.sin(a), np.cos(a)))
    side = np.cross((1, 0, 0), w)
    wheel.bar('steel', w * .04, w * .232, .032, .010, .004, .9, up=(1, 0, 0))
wheel.tube('dark', [(0, 0, 0), (.17, -.05, 0)], .035, 14, .5)
wheel.box('red', (-.004, .235, 0), (.038, .03, .02), None, .006, .8)
lever = part()
lever.tube('steel', [(0, 0, 0), (0, .15, 0)], .011, 10, 1)
lever.tube('dark', [(0, .15, -.045), (0, .15, .045)], .022, 14, .5)
quadrant = part()
quadrant.box('dark', (0, -.02, 0), (.26, .06, .13), None, .02, .5)
quadrant.lathe('dark', np.array((0, 0, -.055)), [(0, 0), (.09, 0), (.09, .11), (0, .11)], 24, .6, axis=(0, 0, 1))
for i, a in enumerate(np.linspace(-.9, .9, 9)): quadrant.box('night', (np.sin(a) * .093, np.cos(a) * .093, .035), (.004, .004, .03), spin((0, 0, 1), -a), .001, (1, .6, .25))
wiper = part()
wiper.box('dark', (0, 0, 0), (.02, tall - .16, .022), None, .004, .4)
wiper.box('dark', (.012, tall / 2 - .06, 0), (.05, .08, .10), None, .01, .5)
wiper.box('steel', (.02, 0, 0), (.012, tall - .3, .012), None, .003, .7)

print('light')
m.shade(rays=40, reach=2.4, dark=.32, blockers={'wall', 'floor', 'desk', 'dark', 'steel', 'leather', 'wood', 'white', 'rubber'})

# Things from Poly Haven.
g = Glb()
props = {}
def prop(name, triangles, to, size=512, into=m):
    """Put a scan into the room, or into a part that moves, as its own material. to places its points."""
    for k, (key, (p, n, uv, t)) in enumerate(scans.scan(SOURCES, name, triangles).items()):
        mat = f'{name}-{k}'
        q, w = to(p), to(p + n * .01)
        w = unit(w - q)
        into.tiles[mat] = 1
        into.put(mat, q, w, uv, t)
        props.setdefault(mat, (name, size, key))
def at(x, y, z, turn=0., scale=1., tilt=None):
    r = spin((0, 1, 0), turn)
    if tilt is not None: r = tilt @ r
    return lambda p: (p * scale) @ r + (x, y, z)
prop('korean_fire_extinguisher_01', 2000, at(-75.0, FLOOR, 4.6, TAU / 4))
prop('life_jacket', 1500, at(-75.25, FLOOR + 1.0, -7.2, TAU / 4))
prop('life_jacket', 1500, at(-75.2, FLOOR + 1.0, 7.3, TAU / 4 + .06))
prop('wall_clock', 1200, at(BACK + .08, FLOOR + 2.45, 0, TAU / 4))
prop('fire_alarm', 900, at(BACK + .07, FLOOR + 1.5, 3.9, TAU / 4))
prop('desk_lamp_arm_01', 2500, at(-70.8, FLOOR + .95, 3.45, -.4))
prop('binder_notebook', 2500, at(-70.35, FLOOR + .955, 5.75, 1.2))
prop('seadogs_compass', 1800, at(-70.2, FLOOR + .955, 4.0, .5, 1.3))

# Things that do not stay in their places. Those that roll lie along X with their middle at the origin, the others stand on it.
def lying(middle, scale=1.):
    r = spin((0, 0, 1), TAU / 4)
    return lambda p: ((p - middle) * scale) @ r
flask, jug, bottle, glasses, clip, lamp = (part() for _ in range(6))
prop('modified_thermos', 1500, lying((0, .15, 0)), into=flask)
prop('plastic_thermos', 1200, lying((0, .16, 0)), into=jug)
prop('korean_fire_extinguisher_01', 2000, lying((0, .30, 0)), into=bottle)
prop('binoculars', 2500, at(0, 0, 0, .5), into=glasses)
prop('clipboard', 1000, at(0, 0, 0, TAU / 4), into=clip)
prop('hanging_industrial_lamp', 1800, at(0, 0, 0, 0, .42), into=lamp)
# A handset at the end of its curly cord. The hook is the origin.
cord = part()
k = np.linspace(0, 1, 260)
cord.tube('dark', np.stack([.017 * np.cos(k * 34 * TAU) * np.minimum(1, 8 * k), -.60 * k, .017 * np.sin(k * 34 * TAU) * np.minimum(1, 8 * k)], 1), .0035, 6, .7)
cord.box('dark', (0, -.69, 0), (.045, .17, .05), None, .014, .9)
cord.box('dark', (-.012, -.63, 0), (.06, .055, .062), None, .016, .8)
cord.box('steel', (-.043, -.63, 0), (.004, .03, .036), None, .001, .8)
cord.box('red', (.0, -.70, .028), (.02, .05, .008), None, .003, .8)

# Pictures: a paper chart of the way to North Haven, and signs.
def chart():
    im = Image.new('RGB', (1024, 576), (222, 212, 182)); d = ImageDraw.Draw(im)
    f = lambda s: ImageFont.load_default(s)
    r = np.random.default_rng(2)
    for k in range(6):
        x = np.linspace(0, 1024, 60); y = 60 + 80 * k + 34 * np.sin(x / 150 + k * 1.3) + 12 * np.sin(x / 41 + k)
        d.line(list(zip(x, y)), (150, 170, 175), 1)
    land = [(840, 0), (850, 90), (800, 130), (830, 200), (905, 236), (930, 262), (1024, 270), (1024, 0)]
    d.polygon(land, (206, 180, 120), (90, 70, 40))
    d.polygon([(1024, 330), (930, 338), (900, 372), (842, 390), (826, 470), (860, 576), (1024, 576)], (206, 180, 120), (90, 70, 40))
    for _ in range(170):
        x, y = r.integers(10, 800), r.integers(10, 560)
        d.text((x, y), str(r.integers(18, 96)), (92, 98, 110), f(12))
    for y in range(0, 576, 96): d.line([(0, y), (1024, y)], (160, 150, 130), 1)
    for x in range(0, 1024, 128): d.line([(x, 0), (x, 576)], (160, 150, 130), 1)
    d.line([(40, 340), (300, 322), (560, 286), (790, 300), (960, 300)], (150, 30, 30), 3)
    for x, y in ((300, 322), (560, 286), (790, 300)): d.ellipse([x - 6, y - 6, x + 6, y + 6], outline=(150, 30, 30), width=2)
    d.text((880, 292), 'NORTH HAVEN', (40, 34, 30), f(16)); d.text((470, 500), 'APPROACHES TO NORTH HAVEN', (40, 34, 30), f(20))
    c = np.array((190, 150))
    for a in np.arange(0, 360, 10):
        w = np.array((np.cos(np.radians(a)), np.sin(np.radians(a)))); d.line([tuple(c + w * 62), tuple(c + w * (74 if a % 30 else 84))], (130, 40, 80), 1)
    d.ellipse([116, 76, 264, 224], outline=(130, 40, 80)); d.line([(190, 60), (190, 240)], (130, 40, 80), 1); d.line([(100, 150), (280, 150)], (130, 40, 80), 1)
    a = np.asarray(im, float); a *= (.90 + .1 * np.random.default_rng(1).random(a.shape[:2]))[..., None]
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))
def label():
    im = Image.new('RGB', (512, 384), (26, 74, 44)); d = ImageDraw.Draw(im)
    for i, (t, c) in enumerate((('DECK', (26, 84, 50)), ('RELIEF CARGO', (30, 40, 60)), ('MIND YOUR STEP', (150, 110, 20)), ('PETREL', (20, 20, 22)))):
        d.rectangle([0, 96 * i, 512, 96 * i + 96], c); d.text((256, 96 * i + 48), t, (235, 235, 228), ImageFont.load_default(56), anchor='mm')
    return im

def paint(name, base, mean, tint=(1, 1, 1), gray=1., rough=1., metal=0., bump=1., size=512, contrast=.6):
    return g.material(name, photo(pic(base, 'diff'), size, gray, mean, contrast, tint), photo(pic(base, 'nor'), size), photo(pic(base, 'arm'), size), rough, metal, bump)
flat = lambda name, c, rough=.5, metal=0., glow=None: g.material(name, rough=rough, metal=metal, factor=(*c, 1), glow=glow)
mats = {
    'wall': paint('wall', 'blue_metal_plate', .46, (1, .97, .88), .97, .8, contrast=.35, bump=.4),
    'trim': flat('trim', (.46, .45, .41), .5),
    'floor': paint('floor', 'concrete_wall_006', .085, (.86, 1.05, .98), .9, .75, contrast=.5, bump=.35, size=1024),
    'desk': paint('desk', 'rusty_metal_sheet', .19, (.92, 1, .98), .95, .75, contrast=.3, bump=.4),
    'dark': flat('dark', (.035, .035, .037), .42),
    'steel': flat('steel', (.62, .61, .58), .28, 1.),
    'rubber': flat('rubber', (.02, .02, .02), .7),
    'leather': paint('leather', 'fabric_leather_01', .035, (1, .9, .8), .5, .8, contrast=1, size=1024),
    'wood': paint('wood', 'worn_planks', .16, (1.1, .92, .75), .5, .7, contrast=.7),
    'white': flat('white', (.60, .60, .56), .4),
    'red': flat('red', (.5, .03, .02), .35),
    'night': g.material('night', rough=.5, factor=(1, 1, 1, 1), glow=(1, 1, 1)),
    'paper': g.material('paper', chart(), rough=.8),
    'label': g.material('label', label(), rough=.5),
    **{k: g.material(k, rough=.1, factor=(0, 0, 0, 1)) for k in ('glass', 'radar', 'chart', 'conning', 'dial', 'lamp')},
}
for mat, (name, size, key) in props.items():
    picture = lambda slot: plain(scans.image(SOURCES, name, slot, key), size)
    try: mats[mat] = g.material(mat, picture('color'), picture('normal'), picture('arm'), 1, 1)
    except KeyError: mats[mat] = mats['dark']      # The glass of a clock has no pictures.
g.model('room', m, mats)
for name, model in (('wheel', wheel), ('lever', lever), ('quadrant', quadrant), ('wiper', wiper), ('flask', flask), ('jug', jug), ('bottle', bottle),
                    ('glasses', glasses), ('clip', clip), ('lamp', lamp), ('cord', cord)): g.model(name, model, mats)
g.save(OUT)
