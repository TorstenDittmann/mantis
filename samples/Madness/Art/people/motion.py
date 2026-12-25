"""How the men walk, run, talk, fall and get up, made of numbers alone. acts.py turns it into clips. No recording and no library goes in.

A gait is one function of the way through its cycle. It knows where each foot stands, and the hips go as high as both legs allow. A single movement is a row of poses
with times: the feet stay where they are planted, and the hips follow a path of their own, so that a fall falls like a weight and does not float.
"""
from pose import *


def rise_(a, b, t): return smooth((t - a) / (b - a))


def curve(keys, t):
    """A smooth way through [(time, value or tuple)]. It stands still at both ends."""
    if t <= keys[0][0]: return keys[0][1]
    if t >= keys[-1][0]: return keys[-1][1]
    i = next(k for k in range(len(keys) - 1) if t < keys[k + 1][0]); one = not isinstance(keys[0][1], tuple); val = lambda k: (keys[k][1],) if one else keys[k][1]
    def slope(k):
        if k in (0, len(keys) - 1): return [0] * len(val(k))
        # A turning point is a rest, so nothing overshoots.
        out = []
        for a, b, c in zip(val(k - 1), val(k), val(k + 1)):
            l, r = (b - a) / (keys[k][0] - keys[k - 1][0]), (c - b) / (keys[k + 1][0] - keys[k][0]); out.append(0 if l * r <= 0 else 2 * l * r / (l + r))
        return out
    (a, b), h = (keys[i][0], keys[i + 1][0]), keys[i + 1][0] - keys[i][0]; u = (t - a) / h; m0, m1 = slope(i), slope(i + 1)
    r = tuple((2 * u ** 3 - 3 * u ** 2 + 1) * p + (u ** 3 - 2 * u ** 2 + u) * h * s + (3 * u ** 2 - 2 * u ** 3) * q + (u ** 3 - u ** 2) * h * e for p, q, s, e in zip(val(i), val(i + 1), m0, m1))
    return r[0] if one else r


def around(keys, t, long=1.0):
    """The same for a movement that repeats."""
    t %= long; full = [(k - long, v) for k, v in keys[-2:]] + list(keys) + [(k + long, v) for k, v in keys[:2]]; return curve(full, t)


# ---- Gaits

HEEL = .175
LEG = {s: (head[f'calf_{s}'] - head[f'thigh_{s}']).length + (head[f'foot_{s}'] - head[f'calf_{s}']).length for s in 'lr'}


def tread(own, speed, cycle, duty, front, strike, push, lift, sink=0.0):
    """One foot: where its ball is ahead of the hips and above the ground, and how far its toes point up."""
    way = speed * cycle
    if own < duty:
        k = own / duty; pitch = strike * (1 - rise_(0, .20, k)) - push * rise_(.42, 1.0, k) ** 1.2
        return front - way * own, HEEL * math.sin(max(0, pitch)) - sink * rise_(0, .25, k) * (1 - rise_(.8, 1, k)), pitch
    # In the air it leaves with the speed of the ground and comes back to it, so it neither kicks nor scuffs.
    k = (own - duty) / (1 - duty); a, b = front - way * duty, front; v = -way * (1 - duty)
    z = (2 * k ** 3 - 3 * k ** 2 + 1) * a + (k ** 3 - 2 * k ** 2 + k) * v * .7 + (3 * k ** 2 - 2 * k ** 3) * b + (k ** 3 - k ** 2) * v * .55
    pitch = curve([(0, -push), (.12, -push * 1.12), (.55, -push * .10), (.85, strike * 1.1), (1, strike)], k)
    return z, HEEL * math.sin(max(0, pitch)) + lift * math.sin(math.pi * k ** .8) ** 1.3, pitch


def gait(f, seconds):
    """One cycle of a gait as poses. First each moment finds how high the legs let the hips go, and then that way is smoothed, because a heavy trunk does not jerk."""
    n = round(seconds * RATE); most = [f(k / n).hips.z for k in range(n)]; w = [math.exp(-(d / n / .055) ** 2) for d in range(-n // 2, n // 2)]
    way = [sum(most[(k + d) % n] * q for d, q in zip(range(-n // 2, n // 2), w)) / sum(w) for k in range(n)]; out = [f(k / n, way[k]) for k in range(n)]; return out + out[:1], seconds


def carry(p, feet, high, splay, reach=.992):
    """Lowers the hips until both legs reach their feet, or puts them at a given height, and sets the feet down."""
    drop = 0
    for s, (x, z, up, pitch) in feet.items():
        q = Quaternion((0, 0, 1), (1 if s == 'l' else -1) * splay * .35) @ Quaternion((1, 0, 0), -pitch); ankle = V(x, head[f'ball_{s}'].z + up, z) - q @ (head[f'ball_{s}'] - head[f'foot_{s}'])
        d = ankle - p.at(f'thigh_{s}'); flat = d.x * d.x + d.y * d.y; tall = math.sqrt(max(.01, (LEG[s] * reach) ** 2 - flat)); drop = max(drop, -d.z - tall)
    p.hips = p.hips + Vector((0, 0, -drop)) if not high else Vector((p.hips.x, p.hips.y, high))
    for s, (x, z, up, pitch) in feet.items(): foothold(p, s, V(x, head[f'ball_{s}'].z + up, z), pitch, splay)


def pelvis(p, yaw, list_, back=.9):
    """The hips turn and tip with the legs, and the back takes it out again."""
    p.spin('pelvis', Quaternion((0, 0, 1), yaw) @ Quaternion((0, 1, 0), list_)); p.spin('spine_01', Quaternion((0, 1, 0), -list_ * back * .6) @ Quaternion((0, 0, 1), -yaw * .5)); p.spin('spine_02', Quaternion((0, 1, 0), -list_ * back * .4) @ Quaternion((0, 0, 1), -yaw * .5))


def arm(p, s, swing, out_, bent, low=.78, reach=.20, ahead=.05, curl=.75):
    """An arm that swings with the step, thick with its sleeve. Swing goes from -1 behind to 1 ahead, and bent from 0 to 1 lifts the forearm."""
    side = 1 if s == 'l' else -1; f = max(0, swing); top = p.at(f'upperarm_{s}'); y = low + .035 * swing * swing + .05 * f + bent * (.27 + .10 * f); z = -top.y * .6 + ahead + reach * swing + bent * .16
    hand(p, s, (side * (out_ - .05 * f * (1 + bent)), y, z), (-side * (.05 + .35 * bent * f), -1 + 1.15 * bent, .16 + .30 * f + .75 * bent), (-side, 0, .12), curl, (side * .45, -.15 - .5 * bent, -1))


def walking(u, high=None):
    """1.4 metres in a second, as one walks in boots on snow: the heel comes first, the hips dip into each step and rise over the leg that stands."""
    c = lambda at: math.cos(TAU * (u - at)); cc = lambda at: math.cos(2 * TAU * (u - at)); T, D = 1.10, .62; p = Pose()
    trunk(p, V(.022 * c(.30), .958 + .015 * cc(.31), .010 * cc(.16)), .085 + .018 * cc(.06), .085 * c(.02), .05 + .02 * cc(.10))
    pelvis(p, -.10 * c(.0), -.045 * c(.26))
    feet = {}
    for s, side, own in (('l', 1, u % 1), ('r', -1, (u + .5) % 1)): z, up, pitch = tread(own, 1.4, T, D, .470, .34, 1.10, .030); feet[s] = side * (.092 + .012 * math.sin(math.pi * max(0, (own - D) / (1 - D)))), z, up, pitch
    carry(p, feet, high, .35)
    # The arms hang from the shoulders and come a little after them.
    arm(p, 'l', -c(.05), .335, .10 + .06 * max(0, -c(.09))); arm(p, 'r', c(.05) * .92, .335, .10 + .06 * max(0, c(.09)))
    p.spin(HEAD, Quaternion((0, 1, 0), .012 * c(.3)))
    return p


def running(u, high=None):
    """3.2 metres in a second in heavy clothes. Both feet leave the ground, and he lands with bent knees and sinks into it."""
    c = lambda at: math.cos(TAU * (u - at)); cc = lambda at: math.cos(2 * TAU * (u - at)); T, D = .76, .345; p = Pose()
    trunk(p, V(.016 * c(.20), .925 - .036 * cc(.19), .012 * cc(.05)), .27 + .035 * cc(.22), .20 * c(.0), .10 + .03 * cc(.24))
    pelvis(p, -.16 * c(-.02), -.055 * c(.18))
    feet = {}
    for s, side, own in (('l', 1, u % 1), ('r', -1, (u + .5) % 1)):
        z, up, pitch = tread(own, 3.2, T, D, .365, .10, 1.10, .10); k = max(0, (own - D) / (1 - D))
        # The heel comes up behind him before the knee drives on.
        up += .17 * math.exp(-((k - .30) / .20) ** 2) * (k > 0); feet[s] = side * .075, z, up, pitch - .35 * math.exp(-((k - .30) / .20) ** 2) * (k > 0)
    carry(p, feet, high, .25, .985)
    arm(p, 'l', -c(.03), .30, .80, reach=.17, ahead=.0, curl=1.2); arm(p, 'r', c(.03), .30, .80, reach=.17, ahead=.0, curl=1.2)
    for s, side in (('l', 1), ('r', -1)): p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * (.06 + .03 * cc(.2))))
    return p


def trudging(u, high=None):
    """.95 metres in a second against the storm. He lies on the wind, pulls each boot high out of the snow, sets it down flat and has to push himself over it, so his trunk works with
    every step. One arm guards his face, and the head looks away under it."""
    c = lambda at: math.cos(TAU * (u - at)); cc = lambda at: math.cos(2 * TAU * (u - at)); T, D = 1.36, .66; p = Pose()
    # He sinks onto each new step, hangs there, and heaves himself forward over it.
    trunk(p, V(.042 * c(.34), .900 + .020 * cc(.36), .030 * cc(.44)), .52 + .075 * cc(.50), .15 * c(.02), .40 - .06 * cc(.12))
    pelvis(p, -.13 * c(-.02), -.070 * c(.30), .8); p.spin('spine_02', Quaternion((0, 1, 0), .035 * c(.28))); feet = {}
    for s, side, own in (('l', 1, u % 1), ('r', -1, (u + .5) % 1)):
        z, up, pitch = tread(own, .95, T, D, .400, .06, .80, .085); k = max(0, (own - D) / (1 - D)); knee = math.exp(-((k - .48) / .24) ** 2) * (k > 0)
        feet[s] = side * (.120 + .030 * math.sin(math.pi * k)), z, up + .085 * knee, pitch - .25 * knee
    carry(p, feet, high, .45)
    p.spin(HEAD, Quaternion((0, 0, 1), -.24 + .03 * c(.1)) @ Quaternion((0, 1, 0), .06))
    p.spin('clavicle_l', Quaternion((0, 1, 0), -.28)); face = p.at(HEAD) + V(.085 + .012 * c(.2), .115 + .015 * cc(.55), .245); handhold(p, 'l', face, V(-1, .34, -.05), V(0, .25, -1), .40, V(1, -.55, .20))
    # The other arm works like a hammer: slow, bent, behind the step.
    w = c(.07); p.spin('clavicle_r', Quaternion((0, 1, 0), .16)); top = p.at('upperarm_r'); hand(p, 'r', (-.345 + .05 * max(0, w), .845 + .055 * max(0, w) + .02 * cc(.5), -top.y - .10 + .215 * w), (.12, -.75, .55 + .25 * w), (1, 0, .12), 1.2, (-.45, -.35, -1))
    return p


# ---- Standing

def breathe(p, a, deep=1.0):
    """The chest comes up and the shoulders with it."""
    p.spin('spine_02', Quaternion((1, 0, 0), -.010 * a * deep)); p.spin('neck_01', Quaternion((1, 0, 0), .008 * a * deep))
    for s, side in (('l', 1), ('r', -1)): p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * .022 * (a + 1) * deep))


def lounge(u, left=None, right=None, twist=0.0, nod=0.0, lean=.03, breaths=2):
    """He stands on one leg more than on the other, changes over, and breathes. left and right place the hands."""
    a = around([(0, 1.0), (.36, 1.0), (.50, -.75), (.86, -.75)], u); b = wave(u, breaths, -.2); p = Pose()
    trunk(p, V(.040 * a, .962 - .004 * abs(a), .004 * wave(u, 1, .3)), lean + .012 * wave(u, 1, .15), twist - .03 * a, nod + .015 * wave(u, 1, .6)); pelvis(p, .05 * a, -.050 * a, 1.1); breathe(p, b)
    carry(p, {'l': (.135, .19, 0, 0), 'r': (-.155, .08, 0, 0)}, 0, .55, .997)
    p.spin(HEAD, Quaternion((0, 1, 0), -.025 * a))
    for s, side, at in (('l', 1, left), ('r', -1, right)):
        if at: at(p, u); continue
        hand(p, s, (side * .325 + .030 * a, .800 + .006 * b, .075 - .012 * side * a), (-side * .06, -1, .16), (-side, 0, .15), .62, (side * .5, -.15, -1))
    return p


def idling(u): return lounge(u)


def telling(u):
    """He talks with his hands: one shows, the other keeps the time, and both sink between two thoughts."""
    beat = lambda at: math.exp(-(((u - at + .5) % 1 - .5) / .022) ** 2)
    def left(p, _):
        x, y, z = around([(0, (.16, 1.02, .34)), (.12, (.20, 1.12, .40)), (.30, (.25, 1.10, .42)), (.46, (.12, 1.01, .33)), (.62, (.11, 1.03, .33)), (.74, (.17, 1.13, .39)), (.90, (.15, 1.05, .35))], u); hand(p, 'l', (x, y - .035 * (beat(.16) + beat(.26) + beat(.80)), z), (-.45, .22, 1), (-.35, .95, -.2), .42 - .16 * (beat(.16) + beat(.80)), (.8, -1, -.25))
    def right(p, _):
        x, y, z = around([(0, (-.14, 1.01, .33)), (.14, (-.13, 1.02, .33)), (.34, (-.20, 1.08, .37)), (.48, (-.27, 1.21, .42)), (.66, (-.30, 1.18, .44)), (.80, (-.19, 1.06, .36)), (.92, (-.14, 1.01, .33))], u); hand(p, 'r', (x, y - .045 * (beat(.50) + beat(.59) + beat(.68)), z), (.30, .45, 1), (.75, .45, -.3), .50 - .20 * beat(.59), (-.8, -1, -.25))
    p = lounge(u, left, right, .07 * wave(u, 1, .1), .02, .05); p.spin(HEAD, Quaternion((1, 0, 0), .05 * (beat(.17) + beat(.51) + beat(.69))) @ Quaternion((0, 0, 1), .06 * wave(u, 1, .35)))
    return p


def folding(u):
    """Arms crossed before the coat, one hand under the arm and one on it."""
    b = wave(u, 2, -.2)
    def left(p, _): p.spin('clavicle_l', Quaternion((0, 0, 1), -.10)); hand(p, 'l', (-.155, 1.205 + .006 * b, .285), (-1, .10, -.10), (-.1, -.2, -1), .35, (.7, -.9, .30))
    def right(p, _): p.spin('clavicle_r', Quaternion((0, 0, 1), .10)); hand(p, 'r', (.150, 1.245 + .006 * b, .325), (1, .22, -.12), (.1, -.1, -1), .30, (-.7, -.9, .35))
    return lounge(u, left, right, .02, .03, -.01)


def refusing(u):
    """No: the head says it, and a flat hand wipes it off the table."""
    on = rise_(.06, .24, u) - rise_(.62, .86, u); sway = math.sin(TAU * 3 * (u - .1) / .6) * (rise_(.10, .2, u) - rise_(.62, .74, u))
    def right(p, _):
        at = Vector((-.325, .800, .075)).lerp(Vector((-.18 - .13 * sway, 1.10, .40)), on); hand(p, 'r', tuple(at), tuple(Vector((.06, -1, .16)).lerp(Vector((.35, .10, 1)), on)), tuple(Vector((1, 0, .15)).lerp(Vector((.1, -1, .15)), on)), .62 - .45 * on, (-.7, -.6 * on - .15, -1 + .6 * on))
    p = lounge(u, None, right, .04 * on, .05 * on); p.spin(HEAD, Quaternion((0, 0, 1), .30 * sway)); p.spin('neck_01', Quaternion((0, 0, 1), .10 * sway))
    return p


# ---- Low

def sitting(u):
    """On a crate, bent a little forward, the forearms on his thighs."""
    b = wave(u, 2); p = Pose(); trunk(p, V(.008 * wave(u), .575, -.29), .30 + .012 * b, .04 * wave(u, 1, .2), .10 + .03 * wave(u, 1, .4)); breathe(p, b)
    foothold(p, 'l', V(.185, head['ball_l'].z, .30), 0, .55); foothold(p, 'r', V(-.205, head['ball_r'].z, .20), 0, .55)
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * .075, .640 + .004 * b + .018 * side, .175 + .012 * side), (-side * .75, -.35, .8), (-side * .2, -1 if side > 0 else -.6, -.2), .75, (side * 1, -.3, -.4))
    return p


def kneeling(u):
    """On one knee, both hands at something on the ground."""
    go = wave(u, 3); b = wave(u, 1, .2); p = Pose(); trunk(p, V(.015 * b, .505, -.06), .74 + .03 * b, .08 * wave(u), .62); foothold(p, 'l', V(.215, head['ball_l'].z, .30), 0, .4)
    limb(p, 'thigh_r', 'calf_r', 'foot_r', V(-.17, .115, -.44), V(-.25, -1, .8)); p.q['foot_r'] = Quaternion((1, 0, 0), .95) @ turn['foot_r']; p.q['ball_r'] = Quaternion((1, 0, 0), .0) @ turn['ball_r']
    hand(p, 'l', (.10, .175, .50 + .01 * b), (-.45, -.55, .8), (-.5, -.8, -.2), .7, (.9, .1, -.5)); hand(p, 'r', (-.07 + .035 * go, .20 + .012 * wave(u, 3, .25), .48 + .02 * go), (.35, -.65, .8), (.6, -.7, -.2), 1.15, (-.9, .1, -.5))
    return p


def crouching(u):
    """Low behind something, one fist on the ground, and ready to go."""
    b = wave(u, 2); p = Pose(); trunk(p, V(.012 * wave(u), .470 + .005 * b, -.17), .72 + .015 * b, -.10 + .04 * wave(u, 1, .3), .08 + .04 * wave(u, 1, .1)); foothold(p, 'l', V(.20, head['ball_l'].z, .27), 0, .4); foothold(p, 'r', V(-.17, head['ball_r'].z, -.22), -.75, .4)
    hand(p, 'l', (.13, .50 + .004 * b, .36), (-.75, -.2, .75), (-.1, -1, -.1), .7, (1, .1, -.3)); hand(p, 'r', (-.25, .065, .22), (.1, -.75, .65), (.3, -.3, -1), 1.35, (-.9, .1, -.7))
    return p


# ---- One movement

def taking(u):
    """Reaches across a table with his right hand, closes it, and brings the thing to himself."""
    there = rise_(.0, .42, u) - rise_(.52, .96, u); shut = rise_(.36, .50, u) - rise_(.90, 1, u); mine = rise_(.50, .74, u) - rise_(.80, 1, u)
    def right(p, _):
        a = Vector((-.325, .800, .075)).lerp(Vector((-.10, .96, .60)), there).lerp(Vector((-.12, 1.08, .32)), mine); k = max(there, mine); hand(p, 'r', tuple(a), tuple(Vector((.06, -1, .16)).lerp(Vector((.2, -.1, 1)), k)), tuple(Vector((1, 0, .15)).lerp(Vector((.7, -.75, 0)), k)), .62 - .35 * there + .75 * shut, (-.7, -.6, -.7))
    p = lounge(0, None, right, -.30 * there, .22 * there + .18 * mine, .03 + .24 * there); return p


def flinching(u):
    """Something hits his chest: the trunk goes back at once, the head comes after it, a foot saves him."""
    hit = math.exp(-u * 3.6) * (1 - math.exp(-u * 40)) * 1.25; late = math.exp(-u * 3.2) * (1 - math.exp(-u * 14)) * 1.4; back = rise_(.05, .28, u); up = math.sin(math.pi * min(1, max(0, (u - .03) / .25))) * .06; p = Pose()
    trunk(p, V(-.02 * hit, .955 - .05 * late, -.02 - .10 * hit), .03 - .42 * hit + .24 * late, -.30 * hit, -.30 * hit + .42 * late); carry(p, {'l': (.15, .17, 0, 0), 'r': (-.17 - .02 * back, .08 - .20 * back * (1 - rise_(.75, 1, u)), up, -.35 * math.sin(math.pi * back))}, 0, .5)
    for s, side in (('l', 1), ('r', -1)): hand(p, s, tuple(Vector((side * .325, .80, .075)).lerp(Vector((side * (.10 if s == 'r' else .38), 1.22 if s == 'r' else 1.02, .27)), min(1, late * 1.1))), (-side * (.06 + .6 * late), -1 + 1.5 * late, .16 + .3 * late), (-side, 0, -.4 * late), .62 + .4 * late, (side * .9, -.4, -.7)); p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * .28 * late))
    return p


def pistol(kick=0.0, load=None):
    """Both hands on the revolver before his eyes. load goes from 0 to 1 through one loading."""
    k = 0 if load is None else rise_(0, .14, load) - rise_(.86, 1, load); p = Pose(); trunk(p, V(0, .955, -.02 - .015 * kick), .09 - .05 * kick, .05 * k, .03 + .24 * k); carry(p, {'l': (.15, .27, 0, 0), 'r': (-.18, -.12, 0, -.10)}, 0, .5)
    r = Vector((-.035, 1.435, .545)).lerp(Vector((-.085, 1.215, .335)), k) + Vector((0, .045 * kick, -.045 * kick)); hand(p, 'r', tuple(r), (.10, .06 + .75 * kick - .30 * k, 1), (.95, -.2 + .4 * k, 0), 1.35, (-.75, -1, -.1), .5)
    l = r + Vector((.055, -.045, -.025)); along, face, curl = Vector((-.55, .25, 1)), Vector((-.9, .5, -.1)), 1.1
    if load is not None:
        # The left hand opens the drum, fetches rounds from the pocket three times, and closes it.
        dip = around([(0, 0), (.20, 0), (.30, 1), (.40, 0), (.50, 1), (.60, 0), (.70, 1), (.80, 0)], load); l = l.lerp(Vector((.235, .98, .16)), dip * k) + Vector((.02, .03, .015)) * k * (1 - dip); along = along.lerp(Vector((-.2, -.85, .35)), dip * k); face = face.lerp(Vector((-1, 0, -.1)), dip * k); curl = 1.1 - .2 * dip
    hand(p, 'l', tuple(l), tuple(along), tuple(face), curl, (.75, -1, -.1)); return p


def lie_(p, yaw=0.0, chest=0.0):
    """Turns the trunk onto its back."""
    p.spin('pelvis', Quaternion((0, 0, 1), yaw) @ Quaternion((1, 0, 0), -math.pi / 2 + chest)); return p


def falling(u):
    """His knees go first. He drops onto his seat, his back and his head come after it, and his limbs strike the ground one by one and lie still. 2.4 seconds."""
    t = u * 2.4; p = Pose()
    # The hips: a buckling, then free fall, a blow at .74 s and one small bounce.
    y = curve([(0, .955), (.18, .90), (.42, .66), (.60, .37), (.74, .135), (.84, .165), (.96, .140), (1.2, .140)], t); z = curve([(0, -.03), (.30, -.10), (.60, -.34), (.74, -.46), (1.0, -.51), (1.4, -.52)], t); x = curve([(0, 0), (.35, .045), (.74, .02), (1.1, .01)], t)
    lean = curve([(0, .03), (.20, .26), (.44, .20), (.70, -.40), (.90, -1.16), (1.02, -1.55), (1.12, -1.49), (1.24, -1.56), (2.4, -1.56)], t); whip = curve([(0, 0), (.22, .38), (.50, .10), (.80, .45), (1.02, .30), (1.12, -.10), (1.26, .06), (2.4, .02)], t); side = curve([(0, 0), (.40, .20), (.80, .10), (1.10, .16), (2.4, .16)], t); roll = curve([(0, 0), (1.05, 0), (1.35, .50), (2.4, .55)], t)
    trunk(p, V(x, y, z), 0, 0, 0); p.spin('pelvis', Quaternion((0, 0, 1), side) @ Quaternion((1, 0, 0), lean)); p.spin('spine_01', Quaternion((1, 0, 0), whip * .22)); p.spin('spine_02', Quaternion((1, 0, 0), whip * .22)); p.spin('spine_03', Quaternion((1, 0, 0), whip * .16)); p.spin('neck_01', Quaternion((1, 0, 0), whip * .5)); p.spin(HEAD, Quaternion((1, 0, 0), whip * .5) @ Quaternion((0, 1, 0), roll))
    # The feet hold until the hips are down. Then the legs fly up a little and fall open.
    for s, sd, ball in (('l', 1, (.15, .17)), ('r', -1, (-.17, .08))):
        off = rise_(.66, .84, t); late = .06 * (s == 'r'); up = curve([(.66, .0), (.90 + late, .24 if s == 'l' else .17), (1.14 + late, .0), (1.24 + late, .025), (1.34 + late, 0)], t); away = curve([(.62, 0), (.95, .16), (1.3, .26 if s == 'l' else .10)], t); wide = curve([(.8, 0), (1.35, .08 if s == 'l' else .16)], t)
        ankle = V(ball[0] + sd * wide, .095 + up, ball[1] - .10 + away); open_ = rise_(.95, 1.45 + late, t); pitch = curve([(.2, 0), (.60, -.25), (.85, .5), (1.3, 1.15), (2.4, 1.20)], t)
        limb(p, f'thigh_{s}', f'calf_{s}', f'foot_{s}', ankle, V(sd * (.35 + .9 * open_), 1 - .55 * open_, .7 * (1 - open_))); q = Quaternion((0, 1, 0), sd * .55 * open_) @ Quaternion((0, 0, 1), sd * .2) @ Quaternion((1, 0, 0), -pitch); p.q[f'foot_{s}'] = q @ turn[f'foot_{s}']; p.q[f'ball_{s}'] = q @ turn[f'ball_{s}']
    # The arms want to catch him and come too late.
    l = curve([(0, (.325, .80, .07)), (.25, (.30, .95, .24)), (.55, (.42, .62, -.20)), (.76, (.46, .12, -.62)), (.95, (.50, .20, -.95)), (1.16, (.56, .05, -1.00)), (1.26, (.57, .075, -1.01)), (1.38, (.57, .05, -1.02))], t); r = curve([(0, (-.325, .80, .07)), (.25, (-.12, 1.10, .27)), (.55, (-.16, .86, .06)), (.85, (-.25, .62, -.45)), (1.10, (-.46, .42, -.78)), (1.30, (-.58, .05, -.84)), (1.40, (-.59, .08, -.84)), (1.52, (-.60, .05, -.85))], t); k = rise_(.35, .95, t)
    hand(p, 'l', l, tuple(Vector((-.06, -1, .16)).lerp(Vector((.55, -.05, -.75)), k)), tuple(Vector((-1, 0, .15)).lerp(Vector((0, -1, 0)), rise_(.3, .8, t))), curve([(0, .6), (.4, .15), (1.3, .5)], t), (.7, .15, -.6)); hand(p, 'r', r, tuple(Vector((.06, -1, .16)).lerp(Vector((-.75, -.05, -.45)), k)), tuple(Vector((1, 0, .15)).lerp(Vector((0, 1, .15)), rise_(.6, 1.2, t))), curve([(0, .6), (.3, 1.1), (1.4, .55)], t), (-.7, -.2 + .4 * k, -.6))
    return p


def rising(u):
    """From his back over one arm to a knee and onto his feet. It costs him something: he stops twice for it."""
    p = Pose(); y, z = curve([(0, .145), (.18, .150), (.34, .30), (.50, .47), (.64, .52), (.86, .90), (1, .955)], u), curve([(0, -.20), (.30, -.18), (.52, -.12), (.80, -.05), (1, -.02)], u); lean = curve([(0, -1.45), (.20, -.45), (.36, .30), (.52, .62), (.66, .70), (.86, .30), (1, .05)], u); tilt = curve([(0, 0), (.18, .38), (.36, .52), (.54, .26), (.80, .05), (1, 0)], u); twist = curve([(0, 0), (.25, -.35), (.45, -.20), (.70, .10), (1, 0)], u)
    trunk(p, V(curve([(0, 0), (.3, .07), (.6, .02), (1, 0)], u), y, z), 0, 0, 0); p.spin('pelvis', Quaternion((0, 1, 0), tilt) @ Quaternion((1, 0, 0), lean)); p.spin('spine_02', Quaternion((0, 0, 1), twist) @ Quaternion((1, 0, 0), .16 * math.sin(math.pi * u))); nod = curve([(0, .35), (.2, .45), (.5, -.10), (.7, .10), (1, .02)], u); p.spin('neck_01', Quaternion((1, 0, 0), nod * .5)); p.spin(HEAD, Quaternion((1, 0, 0), nod * .5) @ Quaternion((0, 1, 0), -tilt * .5))
    l = curve([(0, (.20, .095, .68)), (.22, (.24, .10, .50)), (.40, (.20, .10, .26)), (1, (.15, .095, .08))], u); foot = curve([(0, .6), (.22, .1), (.35, 0), (1, 0)], u); limb(p, 'thigh_l', 'calf_l', 'foot_l', V(*l), V(.35, 1, .5)); q = Quaternion((1, 0, 0), -foot); p.q['foot_l'] = q @ turn['foot_l']; p.q['ball_l'] = q @ turn['ball_l']
    r = curve([(0, (-.22, .095, .66)), (.20, (-.30, .10, .38)), (.36, (-.24, .11, .02)), (.50, (-.17, .115, -.42)), (.66, (-.17, .15, -.36)), (.82, (-.18, .16, -.06)), (1, (-.17, .095, -.01))], u); down = curve([(0, -.6), (.2, 0), (.38, .8), (.5, 1.0), (.66, .85), (.84, .30), (1, 0)], u); kneel = rise_(.28, .48, u) - rise_(.66, .84, u); limb(p, 'thigh_r', 'calf_r', 'foot_r', V(*r), V(-.35, 1 - 1.9 * kneel, .5 + .4 * kneel)); q = Quaternion((1, 0, 0), down); p.q['foot_r'] = q @ turn['foot_r']; p.q['ball_r'] = Quaternion((1, 0, 0), min(0, down) if u < .3 else 0) @ turn['ball_r']
    prop = curve([(0, (.36, .05, -.12)), (.16, (.42, .045, -.30)), (.52, (.40, .045, -.06)), (.62, (.32, .30, .16)), (.74, (.20, .56, .24)), (1, (.325, .80, .075))], u); hand(p, 'l', prop, tuple(Vector((.45, -.35, -.5)).lerp(Vector((-.06, -1, .16)), rise_(.55, .95, u))), tuple(Vector((0, -1, .1)).lerp(Vector((-1, 0, .15)), rise_(.55, .85, u))), .25 + .37 * rise_(.6, 1, u), (.8, .3, -.8))
    other = curve([(0, (-.34, .05, -.05)), (.20, (-.10, .42, .22)), (.38, (.08, .56, .32)), (.56, (.14, .58, .32)), (.76, (.02, .78, .30)), (1, (-.325, .80, .075))], u); hand(p, 'r', other, tuple(Vector((-.2, -.2, .9)).lerp(Vector((.5, -.35, .8)), rise_(0, .3, u)).lerp(Vector((.06, -1, .16)), rise_(.75, 1, u))), tuple(Vector((0, -1, 0)).lerp(Vector((1, 0, .15)), rise_(.7, 1, u))), .55, (-.8, -.3, -.6))
    return p


# ---- The second seat of the plane. The seat lies .35 above the floor, and the wheel .65 ahead of his hips and .75 above his feet. The game sets his hands on it.

def flying(u=0.0, up=0.0, turn_=0.0, right=0.0, left=0.0, grab=0.0, shake_=1.0, to=None):
    """up draws the shoulders to the ears, turn_ goes to his left, and right and left take a hand off the wheel."""
    j = lambda k: shake(u, 11, .0022 * shake_, k); b = wave(u, 1, .2); p = Pose(); trunk(p, V(j(1), .455 + j(2), 0), .07 + .010 * b + .16 * up + .20 * grab, turn_ * .55, .03 + .55 * up); breathe(p, b)
    for s, side in (('l', 1), ('r', -1)): foothold(p, s, V(side * .150, .085, .60), .42, .30); p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * .34 * up))
    p.spin('neck_01', Quaternion((0, 0, 1), turn_ * .35)); p.spin(HEAD, Quaternion((0, 0, 1), turn_ * .40 + .05 * wave(u, 1, .4)) @ Quaternion((0, 1, 0), .06 * up))
    for s, side, off in (('l', 1, left), ('r', -1, right)):
        at, along, face, curl = Vector((side * .185 + j(3), .790 + j(4), .640)), Vector((-side * .12, .42, 1)), Vector((-side * .45, -1, .25)), 1.42
        if to and off > 0: a2, l2, f2, c2 = to[s]; at, along, face, curl = at.lerp(Vector(a2), off), along.lerp(Vector(l2), off), face.lerp(Vector(f2), off), curl + (c2 - curl) * off
        hand(p, s, tuple(at), tuple(along), tuple(face), curl, (side * .55, -1, -.25))
    return p


def flyflinch(u): return flying(0, rise_(0, .14, u) * (1 - rise_(.40, 1, u)))


def flypoint(u):
    """His arm shoots out to the glass on the right of the nose, and the finger stays there for a moment."""
    out_ = rise_(.04, .24, u) - rise_(.72, .98, u); p = flying(0, .25 * out_, -.35 * out_, out_, to=dict(r=((-.21, 1.16 + .012 * wave(u, 3), .72), (-.10, .16, 1), (.35, -1, 0), 1.35)))
    q = p.q['hand_r']; l = rise_(.10, .24, u) - rise_(.70, .86, u)
    for i in (1, 2, 3): n = f'index_0{i}_r'; p.q[n] = p.q[n].slerp(q @ turn['hand_r'].inverted() @ turn[n], l)
    return p


def flygrab(u):
    """He throws himself over to his left, at the wheel of the man beside him, and tears at it until somebody stops him."""
    on = rise_(.0, .22, u) - rise_(.84, 1, u); pull = max(0, math.sin(TAU * 3 * (u - .22) / .62)) * (rise_(.2, .3, u) - rise_(.75, .84, u)); y, z = .86 + .03 * pull, .60 - .16 * pull
    p = flying(0, .35 * on, .95 * on, on, on, on, to=dict(l=((.72, y, z), (.30, .30, 1), (-.2, -1, .2), 1.42), r=((.40, y - .02, z + .02), (.55, .25, 1), (.3, -1, .2), 1.42))); p.hips.x += .13 * on; p.spin('pelvis', Quaternion((0, 1, 0), .16 * on)); 
    for s, side in (('l', 1), ('r', -1)): foothold(p, s, V(side * .150, .085, .60), .42, .30)
    return p


# ---- All of it: name, poses and seconds

def once(f, seconds): n = round(seconds * RATE); return [f(k / n) for k in range(n + 1)], seconds


def everything():
    clips = dict(idle=loop(idling, 7.4), walk=gait(walking, 1.10), run=gait(running, .76), trudge=gait(trudging, 1.36), talk=loop(telling, 5.6), fold=loop(folding, 6.8), no=loop(refusing, 2.6), sit=loop(sitting, 6.4), kneel=loop(kneeling, 4.2), crouch=loop(crouching, 4.6),
                 take=once(taking, 1.1), flinch=once(flinching, .55), dies=once(falling, 2.4), rise=once(rising, 2.3), aimp=loop(lambda u: pistol(.03 * wave(u)), 2.4), shootp=once(lambda u: pistol(math.exp(-u * 9) * (1 - math.exp(-u * 60)) * 1.35), .55), loadp=once(lambda u: pistol(0, u), 2.1), fly=loop(flying, 3.2))
    clips['fly-flinch'] = once(flyflinch, .75); clips['fly-point'] = once(flypoint, 2.2); clips['fly-grab'] = once(flygrab, 2.8); return clips
