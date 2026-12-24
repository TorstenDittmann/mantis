"""Model the truck: python3 truck.py OUT.glb. The origin is that of Truck.cs."""
import math, sys
import bpy, bmesh
from mathutils import Vector, noise
from shapes import B, begin, box, export, finish, lathe, plate, rounded, tube

TEAL, DARK, IRON, CREAM = (.055, .20, .20), (.028, .03, .032), (.075, .078, .08), (.52, .47, .36)
begin('body')

# ---- Frame, engine and what hangs below

for s in (-1, 1):
    box('steel', (s * .42, .0, -.05), (.09, .2, 5.0), DARK, .01)
    box('steel', (s * .42, .11, -.05), (.14, .025, 5.0), DARK, .005)
for z in (-2.45, -1.7, -.9, -.1, .7, 1.6, 2.4):
    box('steel', (0, 0, z), (.86, .14, .1), DARK, .01)
box('steel', (0, -.02, 1.35), (.5, .42, .95), IRON, .05)
box('steel', (0, -.14, .35), (.34, .3, .6), IRON, .05)
tube('steel', [(0, -.18, .1), (0, -.26, -1.6)], .05, IRON)
# Tanks and boxes between the wheels.
lathe('steel', (.78, -.05, -.05), 2, [(0, -.42), (.2, -.42), (.24, -.39), (.24, -.2), (.25, -.19), (.25, -.17), (.24, -.16), (.24, .16), (.25, .17), (.25, .19), (.24, .2), (.24, .39), (.2, .42), (0, .42)], (.09, .11, .1), 28)
for z in (-.27, .17):
    box('steel', (.78, .1, z), (.54, .3, .035), DARK, .004)
lathe('steel', (.9, .2, .1), 1, [(0, .03), (.05, .03), (.05, -.05)], IRON, 14)
box('paint', (-.78, -.03, -.05), (.44, .4, .8), TEAL, .02)
box('steel', (-1.005, -.03, -.05), (.012, .3, .7), TEAL, .004)
for z in (-.25, .15):
    box('steel', (-1.015, .08, z), (.02, .07, .05), IRON, .006)
tube('steel', [(-.35, -.1, 1.2), (-.6, -.24, .9), (-.62, -.26, .55), (-.62, -.24, .5)], .035, (.12, .08, .06))

# ---- The cab, over the front wheels

LOW, SILL, TOP = .16, .84, 1.52
FRONT, BACK = 2.52, .86


def side_outline():
    """The cab from the side: (z, y). The wheel arch is cut out of its lower edge."""
    ps = [(BACK, LOW + .02), (BACK, TOP - .1), (BACK + .04, TOP - .03), (BACK + .12, TOP), (2.0, TOP), (2.13, TOP - .025), (2.2, TOP - .09), (2.44, SILL + .02), (FRONT, SILL - .1), (FRONT, LOW + .08), (FRONT - .05, LOW)]
    for i in range(0, 17):
        a = math.pi * i / 16
        ps.append((1.62 + .66 * math.cos(a), LOW - .04 + .4 * math.sin(a) + .02))
    return ps


window = [(1.12, SILL + .05), (1.12, TOP - .14), (1.95, TOP - .14), (2.03, TOP - .19), (2.24, SILL + .05)]
for s in (-1, 1):
    # The sides lean in above the sill.
    def place(a, b, d, s=s):
        lean = max(0, b - SILL) * .16
        return (s * (1.0 - lean + d), b, a)
    plate('paint', side_outline(), .035, place, TEAL, .008, [window[::-1]])
    # Rubber around the glass, and the pane.
    ring = [place(a, b, .018) for a, b in window]
    tube('rubber', ring, .016, DARK, 8, True)
    plate('glass', window, .008, lambda a, b, d, s=s: place(a, b, d - .004), (1, 1, 1), 0)
    tube('steel', [place(1.42, SILL + .05, .012), place(1.42, TOP - .14, .012)], .012, DARK, 6)
    # The door: gaps as dark lines, hinges, a handle and a step.
    door = [(1.05, .5), (1.05, TOP - .08), (2.02, TOP - .08), (2.1, TOP - .14), (2.33, SILL), (2.36, .58), (2.24, .5)]
    tube('steel', [place(a, b, .019) for a, b in door], .0045, (.012, .02, .02), 5, True)
    tube('steel', [place(1.13, SILL - .1, .03), place(1.13, SILL - .1, .055), place(1.27, SILL - .1, .055), place(1.27, SILL - .1, .03)], .011, IRON, 8)
    for y in (.6, SILL - .05):
        box('paint', place(2.33 - (y - .6) * .1, y, .028), (.03, .1, .035), TEAL, .008)
    # Fender lips over the wheel.
    arch = [place(1.62 + .665 * math.cos(math.pi * i / 20), LOW - .02 + .41 * math.sin(math.pi * i / 20), .02) for i in range(21)]
    tube('rubber', arch, .03, DARK, 8)
    box('steel', (s * .98, -.1, .93), (.16, .03, .3), IRON, .006)
    for z in (.8, 1.06):
        box('steel', (s * .93, .05, z), (.05, .3, .025), DARK, .005)
    # Mirrors on their brackets.
    tube('steel', [place(2.3, SILL + .02, .02), (s * 1.24, SILL + .12, 2.36), (s * 1.26, SILL + .5, 2.32), place(2.12, TOP - .1, .02)], .011, DARK, 8)
    box('steel', (s * 1.27, SILL + .32, 2.33), (.19, .32, .035), DARK, .016)
    box('mirror', (s * 1.27, SILL + .32, 2.31), (.165, .29, .012), (1, 1, 1), .004)

# Roof, back wall, floor and front.
box('paint', (0, TOP - .012, 1.44), (1.78, .05, 1.14), TEAL, .022)
for x in (-.5, 0, .5):
    box('paint', (x, TOP + .018, 1.42), (.1, .018, .96), TEAL, .008)
box('paint', (0, (LOW + TOP) / 2, BACK + .02), (1.86, TOP - LOW - .06, .035), TEAL, .01)
box('steel', (0, SILL - .3, 1.65), (1.88, .05, 1.6), DARK, 0)
for x in (-.42, .42):
    box('steel', (x, SILL - .02, 1.28), (.52, .5, .14), (.05, .035, .028), .05)
    box('steel', (x, SILL - .18, 1.52), (.52, .12, .5), (.05, .035, .028), .05)
tube('steel', [(-.42 + .19 * math.cos(math.tau * i / 24), SILL + .12 + .17 * math.sin(math.tau * i / 24), 1.98 - .06 * math.sin(math.tau * i / 24)) for i in range(24)], .013, DARK, 6, True)
box('steel', (0, SILL - .03, 2.22), (1.76, .12, .28), DARK, .03)
plate('paint', rounded(1.98, SILL - LOW, .07, 4, 0, (LOW + SILL) / 2 - .02), .05, lambda a, b, d: (a, b, FRONT - .015 + d - max(0, b - .55) * .06), TEAL, .015)


def slope(a, b, d):
    """The leaning windshield frame: a across, b from the sill to the roof."""
    return (a * (1 - .16 * max(0, b) / .9), SILL + .0 + b * .955, 2.475 - b * .40 + d)


H = (TOP - SILL)
panes = [[(-.86, .07), (-.045, .07), (-.045, H - .09), (-.82, H - .09)], [(.045, .07), (.86, .07), (.82, H - .09), (.045, H - .09)]]
plate('paint', [(-.985, -.05), (.985, -.05), (.95, H - .03), (-.95, H - .03)], .04, slope, TEAL, .01, [p[::-1] for p in panes])
for p in panes:
    tube('rubber', [slope(a, b, .02) for a, b in p], .015, DARK, 8, True)
    plate('glass', p, .008, lambda a, b, d: slope(a, b, d - .002), (1, 1, 1), 0)
for s in (-1, 1):
    tube('steel', [slope(s * .5, .02, .035), slope(s * .3, .3, .04)], .007, DARK, 6)
    tube('rubber', [slope(s * .52, .29, .035), slope(s * .1, .32, .035)], .009, DARK, 6)
# A visor over the windshield.
box('paint', (0, TOP - .035, 2.23), (1.66, .02, .2), TEAL, .006, (-.16, 0, 0))

# Face: grille, lamps, a band of cream, bumper, hooks and winch.
G = FRONT + .008
box('steel', (0, .47, G), (1.0, .3, .02), (.01, .011, .012), .004)
for i in range(6):
    box('paint', (0, .35 + i * .048, G + .016), (.98, .018, .022), CREAM, .005, (.35, 0, 0))
for x in (-.5, .5):
    box('paint', (x, .47, G + .012), (.03, .32, .03), CREAM, .006)
box('paint', (0, .72, FRONT - .003), (1.9, .06, .02), CREAM, .006)
for s in (-1, 1):
    x, y = s * .73, .47
    lathe('paint', (x, y, G - .01), 2, [(.15, 0), (.155, .03), (.14, .045), (.125, .035)], CREAM)
    lathe('steel', (x, y, G - .02), 2, [(.125, .045), (.08, .0), (0, -.02)], (.7, .7, .7))
    lathe('lamp', (x, y, G - .005), 2, [(.125, .034), (.09, .048), (.05, .055), (0, .057)], (1, 1, .95))
    lathe('amber', (s * .92, .60, G), 2, [(.045, 0), (.045, .02), (.03, .032), (0, .036)], (1, .42, .05), 16)
    # A stone guard.
    for k in (-.06, 0, .06):
        tube('steel', [(x + k, y - .15, G + .07), (x + k, y + .15, G + .07)], .005, DARK, 6)
    tube('steel', [(x + .15 * math.cos(math.tau * i / 24), y + .15 * math.sin(math.tau * i / 24), G + .07) for i in range(24)], .007, DARK, 6, True)
box('steel', (0, .06, FRONT + .1), (2.02, .22, .1), DARK, .025)
box('paint', (0, .1, FRONT + .152), (.46, .11, .008), CREAM, .003)
for s in (-1, 1):
    tube('steel', [(s * .62, .02, FRONT + .14), (s * .62, .02, FRONT + .24), (s * .62, .1, FRONT + .27), (s * .62, .15, FRONT + .23)], .02, (.35, .05, .03), 8)
    tube('steel', [(s * .95, .17, FRONT + .1), (s * .95, .5, FRONT + .14)], .008, DARK, 6)
    lathe('amber', (s * .95, .5, FRONT + .14), 1, [(0, -.02), (.018, -.02), (.018, .02), (0, .02)], (1, .42, .05), 10)
lathe('steel', (0, -.1, FRONT + .1), 0, [(0, -.3), (.1, -.3), (.1, -.26), (.055, -.25), (.055, .25), (.1, .26), (.1, .3), (0, .3)], IRON, 20)
for i in range(16):
    x = -.23 + i * .03
    tube('steel', [(x + .015 * math.cos(math.tau * k / 14 * 0), -.1 + .068 * math.cos(math.tau * k / 14), FRONT + .1 + .068 * math.sin(math.tau * k / 14)) for k in range(14)], .015, (.22, .2, .17), 5, True)

# On the roof: a rack with a spare can, a rolled rug, and a searchlight.
RACK = TOP + .14
for s in (-1, 1):
    tube('steel', [(s * .74, RACK, .95), (s * .74, RACK, 2.0)], .015, DARK, 8)
    for z in (1.0, 1.5, 1.95):
        tube('steel', [(s * .74, TOP, z), (s * .74, RACK + .1, z)], .012, DARK, 8)
    tube('steel', [(s * .74, RACK + .1, .95), (s * .74, RACK + .1, 2.0)], .015, DARK, 8)
for z in (.95, 1.15, 1.35, 1.55, 1.75, 2.0):
    tube('steel', [(-.74, RACK, z), (.74, RACK, z)], .012, DARK, 8)
for z in (.95, 2.0):
    tube('steel', [(-.74, RACK + .1, z), (.74, RACK + .1, z)], .015, DARK, 8)
lathe('steel', (-.5, TOP + .2, 2.06), 2, [(0, -.08), (.05, -.08), (.095, -.01), (.1, .05), (.09, .055)], DARK, 24)
lathe('lamp', (-.5, TOP + .2, 2.06), 2, [(.09, .05), (.05, .06), (0, .063)], (1, 1, .95), 24)
# A bundle in felt and a rug, tied down.
lathe('felt', (.1, RACK + .19, 1.2), 0, [(0, -.6), (.1, -.61), (.17, -.58), (.18, 0), (.17, .58), (.1, .61), (0, .6)], (.62, .57, .48), 28)
lathe('felt', (.0, RACK + .14, 1.55), 0, [(0, -.66), (.06, -.67), (.13, -.65), (.13, .65), (.06, .67), (0, .66)], (.36, .07, .045), 24)
for x in (-.3, .35):
    tube('rope', [(x, RACK + .02, 1.0), (x, RACK + .24, 1.03), (x, RACK + .385, 1.2), (x, RACK + .3, 1.36), (x, RACK + .28, 1.55), (x, RACK + .2, 1.68), (x, RACK + .01, 1.7)], .012, (.5, .4, .26), 7)

# The pipe on the right side that breathes above the dust, and the exhaust behind the cab.
tube('steel', [(-1.03, .5, 2.44), (-1.07, .62, 2.42), (-1.07, SILL, 2.36), (-.99, TOP + .02, 2.17), (-.98, TOP + .2, 2.12)], .04, DARK, 12)
lathe('steel', (-.98, TOP + .24, 2.12), 1, [(0, -.05), (.05, -.05), (.085, -.02), (.085, .06), (.04, .09), (0, .09)], DARK, 20)
tube('steel', [(.72, -.05, .72), (.72, .3, .74), (.72, 1.5, .74), (.72, 1.62, .7)], .042, (.16, .1, .07), 12)
lathe('steel', (.72, .9, .74), 1, [(.044, -.4), (.075, -.38), (.075, .38), (.044, .4)], (.2, .15, .12), 20)

# ---- The bed: planks in an iron frame, hoops and canvas

FLOOR, W, Z0, Z1 = .46, 1.04, -2.66, .56
box('steel', (0, FLOOR - .08, (Z0 + Z1) / 2), (2.04, .08, Z1 - Z0), DARK, .01)
for i in range(9):
    box('wood', (-.93 + i * .232, FLOOR, (Z0 + Z1) / 2), (.22, .04, Z1 - Z0 - .04), (.8, .78, .75), .006)
for s in (-1, 1):
    for k in range(3):
        box('wood', (s * W, FLOOR + .13 + k * .165, (Z0 + Z1) / 2), (.035, .155, Z1 - Z0), (.14, .42, .41), .008)
    for z in (Z0 + .03, -1.86, -1.05, -.24, Z1 - .03):
        box('steel', (s * (W + .022), FLOOR + .25, z), (.02, .6, .07), DARK, .005)
    box('steel', (s * (W + .024), FLOOR + .56, (Z0 + Z1) / 2), (.03, .035, Z1 - Z0), DARK, .006)
    # Mud guards behind the rear wheels, and lamps.
    arch = [(-1.68 + .68 * math.cos(math.radians(8 + 164 * i / 14)), -.3 + .72 * math.sin(math.radians(8 + 164 * i / 14))) for i in range(15)]
    inner = [(z * 1.0, y - .02) for z, y in arch[::-1]]
    plate('steel', arch + inner, .3, lambda a, b, d, s=s: (s * (.95 + d), b, a), DARK, .004)
    box('rubber', (s * .93, -.18, -2.42), (.34, .42, .014), DARK, .004)
    box('steel', (s * .82, .2, Z0 - .02), (.3, .12, .05), DARK, .012)
    box('tail', (s * .87, .2, Z0 - .05), (.13, .09, .03), (.9, .02, .01), .01)
    box('amber', (s * .735, .2, Z0 - .05), (.09, .09, .03), (1, .42, .05), .01)
for k in range(3):
    box('wood', (0, FLOOR + .13 + k * .165, Z0), (2.06, .155, .035), (.14, .42, .41), .008)
    box('wood', (0, FLOOR + .13 + k * .165, Z1), (2.06, .155, .035), (.14, .42, .41), .008)
for x in (-.7, 0, .7):
    box('steel', (x, FLOOR + .25, Z0 - .024), (.07, .56, .02), DARK, .005)
box('steel', (0, .0, Z0 + .06), (1.7, .12, .08), DARK, .015)

# Canvas over five hoops. It sags between them, hangs to the side boards and is laced with a rope.
LOWEST, HIGH = FLOOR + .34, 1.62


def hoop(t):
    """From the left board over the top to the right one."""
    r = .34
    straight = HIGH - r - LOWEST
    flat = 2 * (W + .085 - r)
    arc = r * math.pi / 2
    total = 2 * straight + 2 * arc + flat
    d = t * total
    x0 = W + .085
    if d < straight:
        return x0, LOWEST + d
    d -= straight
    if d < arc:
        a = d / r
        return x0 - r + r * math.cos(a), HIGH - r + r * math.sin(a)
    d -= arc
    if d < flat:
        return x0 - r - d, HIGH + .05 * math.sin(math.pi * d / flat)
    d -= flat
    if d < arc:
        a = math.pi / 2 + d / r
        return -(x0 - r) + r * math.cos(a), HIGH - r + r * math.sin(a)
    return -x0, HIGH - r - (d - arc)


bm = bmesh.new()
U, V = 72, 76
grid = []
hoops = 4
for j in range(V + 1):
    z = Z0 - .03 + (Z1 - Z0 + .06) * j / V
    row = []
    for i in range(U + 1):
        t = i / U
        x, y = hoop(t)
        phase = (j / V * hoops) % 1
        sag = math.sin(math.pi * phase) ** 1
        ridge = (1 - abs(2 * phase - 1)) if False else 0
        top = 1 - abs(2 * t - 1) * 1.0
        inward = Vector((x, 0, y)) - Vector((0, 0, FLOOR + .55))
        inward.normalize()
        # Folds run down from each hoop, and the cloth hangs in between.
        fold = noise.noise(Vector((z * 5.5, t * 3.2, 3))) * .016 + noise.noise(Vector((z * 15 + t * 4, t * 9, 9))) * .006
        depth = .042 * sag * (.35 + top) + fold * (.4 + sag)
        if t < .13 or t > .87:
            depth -= .02 * math.sin(z * 14 + 1.5 * noise.noise(Vector((z * 2, 1, 1)))) * (1 - min(t, 1 - t) / .13)
        row.append(bm.verts.new(B((x - inward.x * depth, y - inward.z * depth, z))))
    grid.append(row)
for j in range(V):
    for i in range(U):
        bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
canvas = finish(bm, 'canvas', (.74, .70, .60))
# Its two ends. The rear one is a flap of its own, rolled up a little.
for z, low in ((Z0 - .02, FLOOR + .62), (Z1 + .02, FLOOR + .5)):
    bm = bmesh.new()
    rows = []
    for j in range(25):
        row = []
        for i in range(41):
            t = .02 + .96 * i / 40
            x, y = hoop(t)
            c = Vector((0, low if j == 24 else 0))
            k = j / 24
            yy = y + (max(low, min(y, low)) - y) * k
            out = .02 * noise.noise(Vector((x * 4, yy * 1.2, z))) + .012 * math.sin(x * 9 + z)
            row.append(bm.verts.new(B((x * (1 - .0 * k), yy, z + (out - .012) * (1 if z < 0 else -1) * min(1, k * 4)))))
        rows.append(row)
    for j in range(24):
        for i in range(40):
            q = (rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i])
            if len({tuple(round(c, 4) for c in v.co) for v in q}) == 4:
                bm.faces.new(q)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0008)
    finish(bm, 'canvas', (.70, .66, .57))
for s in (-1, 1):
    lace = []
    for i in range(29):
        z = Z0 + .05 + (Z1 - Z0 - .1) * i / 28
        lace.append((s * (W + (.10 if i % 2 else .085)), LOWEST + (.035 if i % 2 else -.075), z))
    tube('rope', lace, .007, (.5, .4, .26), 6)
    # Perforated sand boards on the side.
    z0, z1, y0, y1 = -1.72, -.42, FLOOR + .05, FLOOR + .36
    holes = []
    for a in range(9):
        for b in range(2):
            cz, cy = z0 + .12 + a * (z1 - z0 - .24) / 8, y0 + .09 + b * .13
            holes.append([(cz + .036 * math.cos(-math.tau * k / 12), cy + .036 * math.sin(-math.tau * k / 12)) for k in range(12)])
    plate('steel', [(z0, y0), (z1, y0), (z1, y1), (z0, y1)], .02, lambda a, b, d, s=s: (s * (W + .055 + d), b, a), (.30, .29, .26), .004, holes)
# A spade and an ax on the left side of the bed, a ladder at the back.
tube('wood', [(W + .06, FLOOR + .43, .42), (W + .06, FLOOR + .43, -.7 + .35)], .017, (.85, .7, .5), 10)
# The spare wheel behind the cab stands on its edge and is part of the body.


def wheel(center, axis_sign=1):
    R, half = .54, .19
    cx, cy, cz = center
    prof = [(.335, half * .82), (.36, half * .95), (.43, half * 1.04), (.485, half * 1.0), (.512, half * .88), (.52, half * .6), (.522, 0), (.52, -half * .6), (.512, -half * .88), (.485, -half * 1.0), (.43, -half * 1.04), (.36, -half * .95), (.335, -half * .82)]
    lathe('rubber', center, 0, prof, (.03, .029, .028), 56)
    # Lugs in a herringbone, over the shoulder.
    n = 22
    for i in range(n):
        for s in (-1, 1):
            bm = bmesh.new()
            a0 = math.tau * (i + (.5 if s > 0 else 0)) / n
            rows = []
            for k in range(6):
                u = k / 5
                x = s * (.012 + u * half * 1.0)
                a = a0 + s * 0 + u * u * .16
                top = R if u < .85 else R - (u - .85) * .2
                base = .5 - max(0, u - .7) * .1
                w = .034 + .012 * u
                rows.append([bm.verts.new(B((cx + x, cy + math.cos(a + da / r) * r, cz + math.sin(a + da / r) * r))) for da, r in ((-w, base), (-w * .8, top), (w * .8, top), (w, base))])
            for p, q in zip(rows, rows[1:]):
                for j in range(3):
                    bm.faces.new((p[j], p[j + 1], q[j + 1], q[j]))
            bm.faces.new(rows[0])
            bm.faces.new(rows[-1][::-1])
            finish(bm, 'rubber', (.032, .031, .03), .006, 1)
    s = axis_sign
    lathe('paint', center, 0, [(.345, -half * .8), (.33, -half * .74), (.325, 0), (.33, half * .66), (.35, half * .8), (.338, half * .86), (.315, half * .74), (.30, half * .3), (.285, half * .12), (.20, half * .26), (.175, half * .52), (.12, half * .56), (0, half * .56)][::1], CREAM, 40)
    lathe('steel', center, 0, [(.3, -half * .4), (.1, -half * .5), (0, -half * .5)], DARK, 24)
    lathe('steel', (cx + half * .56, cy, cz), 0, [(.085, 0), (.085, .05), (.07, .075), (0, .08)], DARK, 20)
    for i in range(6):
        a = math.tau * i / 6
        lathe('steel', (cx + half * .54, cy + math.cos(a) * .135, cz + math.sin(a) * .135), 0, [(.017, 0), (.017, .028), (.009, .036), (0, .036)], IRON, 6)
    for i in range(8):
        a = math.tau * (i + .5) / 8
        lathe('steel', (cx + half * .14, cy + math.cos(a) * .243, cz + math.sin(a) * .243), 0, [(.032, .012), (.028, .02), (0, .02)], (.008, .008, .008), 12)
    # Letters on the wall of the tire would be a brand, so two raised rings do.
    for r in (.40, .455):
        for q in (-1, 1):
            lathe('rubber', (cx + q * half * 1.02, cy, cz), 0, [(r + .006, -.004 * q), (r + .003, .005 * q), (r - .003, .005 * q), (r - .006, -.004 * q)], (.036, .035, .034), 56)


begin('wheel')
wheel((0, 0, 0))
begin('body')
wheel((-.38, .98, .7))
begin('axle')
# One axle: from hub to hub around its middle.
tube('steel', [(-.8, 0, 0), (.8, 0, 0)], .055, IRON, 14)
lathe('steel', (.1, 0, 0), 2, [(0, -.17), (.12, -.15), (.17, -.05), (.17, .05), (.1, .16), (.05, .24), (0, .24)], IRON, 24)
for s in (-1, 1):
    box('steel', (s * .5, .03, 0), (.12, .09, .16), DARK, .01)
    lathe('steel', (s * .72, 0, 0), 0, [(0, -.06), (.13, -.06), (.13, .06), (0, .06)], DARK, 20)

export(sys.argv[1])
