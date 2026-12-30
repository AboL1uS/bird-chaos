"""Жители Bird Chaos. Запуск: blender -b --python people.py -- <папка вывода>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bc import *
OUT = sys.argv[sys.argv.index('--') + 1]
# кость: (начало, конец, радиус). Порядок = порядок в PersonRig.cs
BONES = {
 'hips': ((0, .93, 0), (0, 1.00, 0), .10), 'spine': ((0, 1.03, 0), (0, 1.15, 0), .11), 'chest': ((0, 1.20, 0), (0, 1.40, 0), .12),
 'neck': ((0, 1.46, 0), (0, 1.51, .005), .05), 'head': ((0, 1.54, .01), (0, 1.78, .02), .12),
 'armU_R': ((.170, 1.390, 0), (.285, 1.155, -.012), .045), 'armL_R': ((.285, 1.150, -.012), (.362, .935, .02), .04), 'hand_R': ((.368, .92, .022), (.405, .82, .035), .03),
 'thigh_R': ((.095, .88, 0), (.10, .52, .01), .07), 'shin_R': ((.10, .49, .012), (.10, .12, -.015), .05), 'foot_R': ((.10, .07, -.02), (.105, .04, .12), .04)}
for k in list(BONES):
    if k.endswith('_R'): a, b, r = BONES[k]; BONES[k[:-1] + 'L'] = ((-a[0], a[1], a[2]), (-b[0], b[1], b[2]), r)
IDX = {k: i for i, k in enumerate(BONES)}
ARMS = ('hips', 'spine', 'chest', 'armU_R', 'armL_R', 'armU_L', 'armL_L'); LEGS = ('hips', 'thigh_R', 'shin_R', 'thigh_L', 'shin_L')
SKIN, SHIRT, PANTS, HAIR = 4, 1, 2, 3
H = Vector((0, 1.655, .018))
def h(x, y, z): return (H.x + x, H.y + y, H.z + z)
def pt(a, b, t): return tuple(Vector(a).lerp(Vector(b), t))

def head(m, jaw=1.0, nose=1.0, old=0.0, cheek=1.0, brow=0, lash=False, skin=0xECBB95, smile=1.0):
    P = [ell(h(0, .035, -.012), (.123, .132, .137)), ell(h(0, -.045, .028), (.098 * jaw, .098, .100)), ell(h(0, -.108, .062), (.043 * jaw, .032, .038)),
         tube([(0, 1.40, -.012), (0, 1.50, -.006), h(0, -.07, -.01)], [.066, .056, .060])]
    for s in (-1, 1):
        P += [ell(h(.062 * s, -.040, .078), (.040 * cheek, .035, .032)), ell(h(.128 * s, .002, -.012), (.016, .040, .028), (0, 22 * s, 0)), ell(h(.050 * s, .055, .110), (.042, .016, .020))]
    P += [tube([h(0, .045, .118), h(0, .005, .142 + .01 * nose), h(0, -.014, .150 + .012 * nose)], [.012, .017 * nose, .023 * nose]), ell(h(0, -.075, .110), (.036, .016, .018))]
    for s in (-1, 1): P.append(ell(h(.017 * s * nose, -.018, .140), (.013 * nose, .011, .014)))
    def sock(p):
        d = 0.0
        for s in (-1, 1): d -= .013 * math.exp(-((p[0] - H.x - .050 * s) ** 2 + (p[1] - H.y - .020) ** 2) / .00075) * (1 if p[2] > H.z + .07 else 0)
        if old and p[2] > H.z: d += old * .0022 * math.sin((p[1] - H.y) * 260) * max(0, (p[1] - H.y - .06) * 14)
        for s in (-1, 1): d += .006 * math.exp(-((p[0] - .128 * s) ** 2 + (p[1] - H.y - .002) ** 2) / .0001) * -1
        return d
    o = blob(P, .0075, 5, .30, sock)
    sk = srgb(skin)
    def col(p, n):
        x, y, z = p[0] - H.x, p[1] - H.y, p[2] - H.z; k = 0
        for s in (-1, 1): k = max(k, math.exp(-((x - .066 * s) ** 2 + (y + .038) ** 2) / .0011) * .5 * (z > .05))
        k = max(k, math.exp(-(x * x + (y + .012) ** 2) / .0006) * .42 * (z > .12)); k = max(k, .4 * (abs(x) > .125))
        red = (216, 120, 100); return tuple(sk[i] * (1 - k) + red[i] * k for i in range(3))
    m.add(o, skin, 0, .32, SKIN, ('neck', 'head'), col, .02)
    # глаза, веки, брови, рот
    for s in (-1, 1):
        c = h(.050 * s, .020, .098); e = (0, 9 * s, 0)
        m.add(ell(c, (.0265, .0285, .024), e), 0xF7F4EC, 0, .9)
        iris = ell((c[0] - .001 * s, c[1] - .001, c[2] + .0185), (.0135, .0145, .0075), e, 20, 10); m.add(iris, brow_eye[0], 0, .9)
        m.add(ell((c[0] - .001 * s, c[1] - .001, c[2] + .0235), (.0070, .0076, .0042), e, 14, 8), 0x120E0C, 0, .95)
        m.add(ell((c[0] + .004, c[1] + .006, c[2] + .0268), (.0027, .0027, .0015), e, 8, 6), 0xFFFFFF, 13, .9, z=1.2)
        lid = lambda k0, k1, sc: ell(c, (.0265 * sc, .0285 * sc, .024 * sc), (0, 9 * s, 0), 24, 14, lambda u: (u.x, u.y if u.y > k0 else k0, u.z) if k1 else (u.x, u.y if u.y < k0 else k0, u.z))
        m.add(lid(.42 - .30 * old, True, 1.10), tuple(int(v * .93) for v in sk), 0, .3, SKIN); m.add(lid(-.62 + .12 * old, False, 1.09), tuple(int(v * .95) for v in sk), 0, .3, SKIN)
        if lash: m.add(tube([(c[0] - .024 * s, c[1] + .010, c[2] + .014), (c[0], c[1] + .015, c[2] + .027), (c[0] + .029 * s, c[1] + .014, c[2] + .010)], [.0012, .0026, .0014], 8), 0x1E1614, 0, .3)
        by = .064 + .004 * smile; m.add(tube([h(.022 * s, by - .010 * brow, .128), h(.050 * s, by + .008 + .002 * brow, .124), h(.084 * s, by - .003 + .006 * brow, .098)], [.0050, .0072, .0030], 10, None), brow_eye[1], 0, .15, HAIR if not old else 0)
    k = .008 * smile
    m.add(tube([h(-.036, -.066 + k, .117), h(-.016, -.0735, .1275), h(.016, -.0735, .1275), h(.036, -.066 + k, .117)], [.0018, .0034, .0034, .0018], 8), 0x8E3E38, 0, .4)
    m.add(tube([h(-.020, -.080 + k * .3, .122), h(0, -.083 + k * .2, .127), h(.020, -.080 + k * .3, .122)], [.003, .0062, .003], 10), 0xCB7468, 0, .45, 0)

brow_eye = [0x3E6A86, 0x4A3326]

def to_wrist(o, s):
    a = math.radians(13.5) * s; ca, sa = math.cos(a), math.sin(a)
    for v in o.data.vertices:
        x, y, z = -v.co.x - .274 * s, v.co.z - .885, -v.co.y; v.co = B((.367 * s + x * ca - y * sa, .915 + x * sa + y * ca, z))
    o.data.update(); return o

def hands(m, skin=0xECBB95):
    for s in (-1, 1):
        w = Vector((.274 * s, .885, .020)); P = [tube([(.268 * s, .935, .014), tuple(w)], [.026, .027]), ell((.279 * s, .838, .030), (.019, .043, .037), (0, 0, 4 * s))]
        for i in range(4):
            z = .058 - .019 * i; L = (.046, .052, .049, .038)[i]
            P.append(tube([(.281 * s, .812, z), (.283 * s, .812 - L * .6, z + .002), (.274 * s, .812 - L * 1.05, z + .004), (.262 * s, .812 - L * 1.18, z + .005)], [.0105, .0100, .0092, .0082], 10))
        P.append(tube([(.272 * s, .862, .048), (.264 * s, .836, .072), (.257 * s, .812, .078)], [.013, .0115, .0095], 10))
        m.add(to_wrist(blob(P, .0048, 3, .32), s), skin, 0, .32, SKIN, (('hand_R' if s > 0 else 'hand_L'),))

def legs(m, kind='jeans', color=0x3F5878, tint=PANTS, w=1.0):
    P = [loft([(.80, 0, .15 * w, .10 * w), (.86, 0, .165 * w, .118 * w), (.93, 0, .160 * w, .114 * w), (.98, 0, .145 * w, .104 * w)])]
    wide = 1.12 if kind == 'uniform' else 1.0
    for s in (-1, 1): P.append(tube([(.085 * s, .88, 0), (.095 * s, .70, .008), (.10 * s, .50, .012), (.10 * s, .30, .000), (.10 * s, .115, -.014)], [.092, .083 * wide, .066 * wide, .062 * wide, .062 * wide]))
    def f(p):
        x, y, z = p; s = 1 if x > 0 else -1; d = 0
        kn = math.exp(-((y - .50) / .075) ** 2); an = math.exp(-((y - .15) / .06) ** 2); hp = math.exp(-((y - .84) / .05) ** 2)
        d += .0050 * (kn + hp * .8) * math.sin(y * 150 + z * 60 * s + nz(p, 9) * 5) * (.55 + .45 * (z < 0)) + .0065 * an * math.sin(y * 170 + nz(p, 11, 3) * 6)
        if kind == 'uniform': d += .005 * math.exp(-((x - .10 * s) / .010) ** 2) * (z > 0) * (y < .8)
        return d + .002 * nz(p, 22)
    o = blob(P, .0095, 5, .30, f)
    def col(p, n):
        k = 1 + .10 * nz(p, 14) + (.10 * math.exp(-((p[1] - .62) / .12) ** 2) * (n[2] > .3) if kind == 'jeans' else 0)
        b = srgb(color); return tuple(min(255, v * k) for v in b)
    m.add(o, color, 15 if False else 0, .12, tint, LEGS, col, .03)
    if kind == 'jeans':
        for s in (-1, 1):
            m.add(blob([tube([(.10 * s + .064 * math.cos(a), .108, -.014 + .064 * math.sin(a)) for a in [i * math.pi / 6 for i in range(13)]], .0085, 8)], .006, 2, .4), 0x8FA6BE, 0, .1, 0, ('shin_R' if s > 0 else 'shin_L',))

def shoes(m, color=0xE9E4DA, sole=0xF7F5EF, boot=False, lace=0xFFFFFF):
    for s in (-1, 1):
        b = ('foot_R' if s > 0 else 'foot_L',); x = .102 * s; t = 6 * s
        P = [ell((x, .058, -.022), (.043, .046, .056)), ell((x + .003 * s, .052, .045), (.045, .036, .075), (0, t, 0)), ell((x + .006 * s, .046, .100), (.047, .031, .052), (0, t, 0)), tube([(x, .075, -.022), (x, .150 if boot else .100, -.020)], [.046, .050 if boot else .044])]
        o = blob(P, .0065, 4, .30, lambda p: -.004 if p[1] < .022 else 0); m.add(o, color, 0, .45 if boot else .30, 0, b)
        so = loft([(.000, 0, 1, 1), (.006, 0, 1.03, 1.02), (.022, 0, 1.03, 1.02), (.027, 0, .98, .98)], 36, 2.5)
        for v in so.data.vertices:
            p = (-v.co.x, v.co.z, -v.co.y); z = p[2]; w = .050 - .008 * math.exp(-((z + .15) / .35) ** 2); v.co = B((x + p[0] * w + (.006 * s) * (z + .3), p[1], .040 + z * .122))
        m.add(so, sole, 0, .3, 0, b)
        if lace is not None:
            for i in range(4): m.add(tube([(x - .020, .090 - i * .008, .012 + i * .017), (x + .002 * s, .097 - i * .0085, .016 + i * .017), (x + .022, .090 - i * .008, .012 + i * .017)], .0030, 6), lace, 0, .2, 0, b)

def top(m, kind='tee', color=0x6E8FA8, tint=SHIRT, w=1.0, waist=1.0, bust=0.0, bottom=.90, belly=0.0, trim=None):
    fl = 1.13 if bust else 1.04
    P = [loft([(bottom, 0, .176 * w * fl, .128 + belly * .3), (.98, belly * .15, .170 * w * (fl if bust else waist), .128 + belly * .55), (1.10, belly * .22, .163 * waist * w, .122 + belly * .7), (1.22, .004, .178 * w, .126 + belly * .3), (1.33, 0, .186 * w, .120), (1.41, -.006, .160 * w, .098), (1.465, -.010, .080, .070)])]
    if bust: P += [ell((.068 * s, 1.265, .085), (.066, .062, .055 * bust)) for s in (-1, 1)]
    slim = .92 if bust else 1.0; thick = 1.14 if kind in ('hoodie', 'jacket', 'cardigan') else 1.0
    end = .905 if kind != 'tee' else 1.17
    for s in (-1, 1):
        A = [(.135 * s, 1.392, -.004), (.187 * s, 1.358, -.002), (.240 * s, 1.250, -.006), (.285 * s, 1.155, -.010)]; R = [.070, .066 * slim, .054 * slim, .050 * slim]
        if kind != 'tee': A += [(.325 * s, 1.040, .004), (.363 * s, .938, .017)]; R += [.046 * slim, .041 * slim]
        else: A = A[:3] + [(.262 * s, 1.205, -.008)]; R = R[:3] + [.056 * slim]
        P.append(tube(A, [r * thick for r in R]))
    def f(p):
        x, y, z = p; ax = abs(x); d = 0
        if ax > .20 and y < 1.30: d += .0055 * math.exp(-((y - 1.155) / .055) ** 2) * math.sin(y * 190 + z * 70 + nz(p, 9) * 4) + .0045 * math.exp(-((y - .95) / .05) ** 2) * math.sin(y * 210 + nz(p, 9, 2) * 4)
        else: d += .0050 * math.exp(-((y - (bottom + .07)) / .06) ** 2) * math.sin(y * 130 + ax * 45 + nz(p, 8, 5) * 5) + .0040 * math.exp(-((ax - .14) / .035) ** 2) * math.sin((y + ax) * 120) * (y > 1.2) * (z > 0)
        return d + .0022 * nz(p, 16, 9)
    o = blob(P, .0095, 5, .28, f)
    base = srgb(color); m.add(o, color, 0, .12, tint, ARMS, lambda p, n: tuple(min(255, v * (1 + .07 * nz(p, 13))) for v in base), .028)
    dk = tuple(int(v * .78) for v in base)
    ring = lambda y, z, rx, rz, r, tl=0: blob([tube([(rx * math.cos(a), y + tl * math.sin(a), z + rz * math.sin(a)) for a in [i * math.pi / 12 for i in range(25)]], r, 10, sub=2)], .0055, 2, .35)
    if kind in ('tee', 'cardigan'): m.add(ring(1.458, -.006, .070, .064, .010, -.012), dk, 0, .12, tint, ('chest', 'neck'))
    if kind == 'hoodie':
        m.add(blob([tube([(.088 * math.cos(a), 1.452 - .020 * math.sin(a), -.022 + .082 * math.sin(a)) for a in [i * math.pi / 12 for i in range(25)]], .027, 12, sub=2), ell((0, 1.415, -.112), (.098, .070, .046))], .008, 5, .3, lambda p: .003 * math.sin(p[1] * 150 + p[0] * 40)), dk, 0, .1, tint, ('chest',))
        m.add(blob([box((0, 1.02, .128), (.19, .10, .022), (4, 0, 0), .010)], .006, 4, .3), dk, 0, .1, tint, ('spine', 'hips'), None, .05)
        for s in (-1, 1): m.add(tube([(.026 * s, 1.425, .070), (.030 * s, 1.36, .122), (.032 * s, 1.30, .128)], .0042, 6), 0xF3EFE6, 0, .2, 0, ('chest',)); m.add(blob([tube([(.358 * s + .042 * math.cos(a), .950 + .010 * s * math.cos(a), .016 + .042 * math.sin(a)) for a in [i * math.pi / 8 for i in range(17)]], .0085, 8, sub=2)], .0055, 2, .35), dk, 0, .1, tint, ('armL_R' if s > 0 else 'armL_L',))
    if kind in ('jacket', 'uniform', 'cardigan'):
        c2 = trim or 0xF2EFE8
        m.add(blob([tube([(0, 1.44, .066), (0, 1.36, .112), (0, 1.22, .130 + belly * .3), (0, 1.08, .128 + belly * .85), (0, .95, .128 + belly * .6)], .0062, 8)], .005, 2, .4), dk, 0, .2, 0, ('hips', 'spine', 'chest'), None, .04)
        for s in (-1, 1): m.add(blob([box((.044 * s, 1.448, .046), (.060, .038, .016), (28, 28 * s, -22 * s), .006)], .0045, 3, .4), dk if kind != 'uniform' else color, 0, .15, tint, ('chest',))
        for i in range(5): m.add(ell((.012, 1.35 - i * .085, .122 + (.012 if i in (1, 2, 3) else 0) + belly * (.2, .4, .75, .85, .7)[i]), (.0075, .0075, .0045), lon=12, lat=8), c2 if kind != 'uniform' else 0xD9B24A, 0, .5, 0, ('hips', 'spine', 'chest'), None, .04)
        if kind != 'cardigan':
            for s in (-1, 1): m.add(blob([box((.092 * s, 1.275, .118), (.066, .062, .012), (-4, 20 * s, 0), .005), box((.092 * s, 1.305, .122), (.070, .020, .012), (-4, 20 * s, 0), .004)], .0045, 2, .4), dk, 0, .15, tint, ('chest',))
    return o

def strands(paths, rad, vox=.0075, sm=3, ratio=.35): return blob([tube(p, r, 12, sub=4) for p, r in zip(paths, rad)], vox, sm, ratio, lambda p: .0018 * math.sin(p[0] * 330 + p[2] * 210 + p[1] * 60))

def hair(m, kind, color, tint=HAIR):
    rnd = random.Random(kind); P = [ell(h(0, .052, -.026), (.130, .128, .136), (-10, 0, 0))]; R = None
    if kind == 'short':
        for i in range(15):
            a = -70 + i * 10; x = math.sin(math.radians(a)) * .105
            P.append(tube([h(x * .8, .150 - abs(x) * .5, .010), h(x * 1.02, .150 - abs(x) * .55, .080 - abs(x) * .3), h(x * 1.12 + .012, .108 - abs(x) * .4, .118 - abs(x) * .55)], [.028, .024, .008], 10))
    if kind == 'swoop':
        for i in range(12): t = i / 11; P.append(tube([h(-.09 + .05 * t, .120 + .03 * t, .055), h(-.02 + .07 * t, .172 - .012 * t, .095 - .02 * t), h(.055 + .07 * t, .135 - .055 * t, .108 - .055 * t)], [.022, .026, .008], 10))
    if kind in ('pony', 'bun', 'bob'):
        for s in (-1, 1):
            for i in range(6): t = i / 5; P.append(tube([h(.008 * s, .165 - .03 * t, .070 - .12 * t), h(.080 * s, .125 - .02 * t, .080 - .10 * t), h(.128 * s, .050, .040 - .09 * t), h(.122 * s, (-.02 if kind != 'bob' else -.10), -.01 - .07 * t)], [.022, .025, .022, .012 if kind != 'bob' else .022], 10))
        if kind == 'pony': P.append(tube([h(0, .085, -.135), h(0, .100, -.185), h(.01, .035, -.225), h(.0, -.085, -.215), h(.012, -.165, -.180)], [.022, .040, .044, .034, .006], 14, sub=6))
        if kind == 'bun': P.append(ell(h(0, .165, -.075), (.062, .056, .060)))
        if kind == 'bob':
            for i in range(9): a = math.radians(200 + i * 17.5); P.append(tube([h(.115 * math.cos(a), .04, -.02 + .125 * math.sin(a)), h(.128 * math.cos(a), -.06, -.02 + .132 * math.sin(a)), h(.112 * math.cos(a), -.135, -.02 + .112 * math.sin(a))], [.030, .032, .012], 10))
    if kind == 'side':  # под кепку/фуражку
        P = [ell(h(0, .020, -.040), (.128, .092, .118))]
    if kind == 'bald': P = [tube([h(-.120, .02, .000), h(-.118, .025, -.070), h(0, .020, -.142), h(.118, .025, -.070), h(.120, .02, .000)], [.016, .026, .028, .026, .016], 12)]
    o = blob(P, .0085, 3, .30, lambda p: .0026 * math.sin(math.atan2(p[0], p[2] - H.z + .02) * 46 + p[1] * 30) - (.03 if (p[2] > H.z + .085 and p[1] < H.y + .068 and kind not in ('side', 'bald')) else 0))
    m.add(o, color, 0, .38, tint, ('head',), lambda p, n: tuple(min(255, v * (1 + .16 * math.sin(math.atan2(p[0], p[2] - H.z + .02) * 23 + p[1] * 40))) for v in srgb(color)))
    if kind in ('pony',): m.add(blob([tube([h(.024 * math.cos(a), .090 + .024 * math.sin(a), -.152) for a in [i * math.pi / 5 for i in range(11)]], .008, 8)], .005, 2, .4), 0xD8475A, 0, .3)

def cap(m, color, logo=0xF2EFE8, tint=0):
    dome = blob([ell(h(0, .068, -.016), (.137, .115, .145), (-6, 0, 0), deform=lambda u: (u.x, max(u.y, -.18), u.z))], .008, 4, .3, lambda p: -.0016 * (abs(math.sin(math.atan2(p[0], p[2] - H.z + .016) * 3)) < .07)); m.add(dome, color, 0, .15, tint)
    br = ell(h(0, .052, .140), (.092, .010, .088), (9, 0, 0), deform=lambda u: (u.x, u.y - .9 * u.x * u.x, u.z)); m.add(br, tuple(int(v * .82) for v in srgb(color)), 0, .2, tint); m.add(ell(h(0, .184, -.020), (.011, .007, .011)), color, 0, .2, tint)
    if logo: m.add(ell(h(0, .100, .126), (.026, .020, .006), (-32, 0, 0)), logo, 0, .3)

def glasses(m, color=0x2B2622, dark=False, r=.030):
    for s in (-1, 1):
        c = h(.050 * s, .018, .130); m.add(tube([(c[0] + r * math.cos(a), c[1] + r * .92 * math.sin(a), c[2] - .010 * math.cos(a) * s) for a in [i * math.pi / 10 for i in range(21)]], .0030, 8, sub=1), color, 0, .7)
        if dark: m.add(ell((c[0], c[1], c[2] - .001), (r, r * .92, .004), (0, 14 * s, 0)), 0x15181B, 17, .95)
        m.add(tube([(c[0] + r * s, c[1] + .006, c[2] - .012), h(.120 * s, .024, .060), h(.136 * s, .018, -.010)], .0026, 6), color, 0, .7)
    m.add(tube([h(-.020, .022, .133), h(0, .027, .140), h(.020, .022, .133)], .0026, 6), color, 0, .7)

def beard(m, color, full=True):
    P = [tube([h(-.040, -.058, .108), h(-.018, -.046, .134), h(0, -.050, .138), h(.018, -.046, .134), h(.040, -.058, .108)], [.006, .013, .011, .013, .006], 10)]
    if full:
        for i in range(13): a = math.radians(-78 + i * 13); P.append(tube([h(.112 * math.sin(a), -.030 - .055 * math.cos(a), .012 + .082 * math.cos(a)), h(.100 * math.sin(a), -.075 - .062 * math.cos(a), .016 + .088 * math.cos(a))], [.017, .019], 8))
    m.add(blob(P, .006, 2, .32, lambda p: .0022 * math.sin(p[0] * 420 + p[1] * 90)), color, 0, .2, HAIR)

def backpack(m, c=0xB5533A):
    m.add(blob([box((0, 1.20, -.205), (.27, .36, .13), (4, 0, 0), .05), box((0, 1.12, -.275), (.20, .16, .05), (4, 0, 0), .02)], .010, 5, .3, lambda p: .003 * nz(p, 20)), c, 0, .2, 0, ('chest', 'spine'), None, .05)
    for s in (-1, 1): m.add(tube([(.085 * s, 1.36, -.15), (.098 * s, 1.445, -.03), (.108 * s, 1.36, .118), (.125 * s, 1.18, .125), (.150 * s, 1.05, -.02), (.10 * s, 1.03, -.15)], .013, 8, (1.3, .7)), tuple(int(v * .7) for v in srgb(c)), 0, .2, 0, ('chest', 'spine'), None, .04)
def bag(m, c=0x7A4F30):
    m.add(blob([box((.215, .93, -.01), (.075, .17, .22), (0, 0, -4), .025), box((.232, .96, -.01), (.06, .12, .20), (0, 0, -4), .02)], .009, 4, .3), c, 0, .45, 0, ('hips',))
    m.add(tube([(.215, 1.02, .05), (.13, 1.20, .150), (0, 1.36, .135), (-.10, 1.44, .04), (-.10, 1.42, -.07), (.05, 1.25, -.14), (.20, 1.03, -.06)], .008, 8, (1, 1)), tuple(int(v * .8) for v in srgb(c)), 0, .4, 0, ('hips', 'spine', 'chest'), None, .05)

def skirt(m, color, bottom=.47, w=.25, tint=PANTS, dots=None):
    o = loft([(bottom, 0, w, w * .84), (.62, 0, w * .92, w * .78), (.80, 0, .200, .160), (.93, 0, .172, .130), (1.0, 0, .160, .122)], 72, 2.1, False)
    for v in o.data.vertices:
        p = (-v.co.x, v.co.z, -v.co.y); k = max(0, min(1, (.92 - p[1]) / .4)); a = math.atan2(p[2], p[0]); r = 1 + .075 * k * math.sin(a * 11) + .02 * k * math.sin(a * 5 + 1); v.co = B((p[0] * r, p[1] + .012 * k * math.sin(a * 11), p[2] * r))
    sol = o.modifiers.new('s', 'SOLIDIFY'); sol.thickness = .008; apply(o)
    m.add(o, color, 0, .12, tint, LEGS, (lambda p, n: (dots, 0) if (math.sin(math.atan2(p[2], p[0]) * 14) * math.sin(p[1] * 75)) > .72 else None) if dots else None, .07)

def bare_legs(m, color, tint=0):
    for s in (-1, 1): m.add(blob([tube([(.085 * s, .75, 0), (.10 * s, .49, .012), (.10 * s, .33, -.010), (.10 * s, .10, -.018)], [.072, .050, .050, .034])], .008, 4, .3), color, 0, .25, tint, ('thigh_R', 'shin_R') if s > 0 else ('thigh_L', 'shin_L'))

def build(name):
    m = Model(name); global brow_eye; brow_eye = [0x3E6A86, 0x4A3326]
    if name == 'man1': head(m); hands(m); legs(m); shoes(m); top(m, 'hoodie'); hair(m, 'swoop', 0x5A3C28); backpack(m, 0x3E5C78)
    if name == 'man2': brow_eye = [0x5A3E28, 0x2A1E18]; head(m, 1.08, 1.15, smile=.6); hands(m); legs(m, 'chino', 0x8C7A60); shoes(m, 0x4A3A30, 0xD8CDB8); top(m, 'jacket', 0x5D7A5C, w=1.05, bottom=.88); hair(m, 'side', 0x2A1E18); beard(m, 0x2A1E18); cap(m, 0xB23A2E)
    if name == 'man3': brow_eye = [0x4E6B4A, 0xB9B2A8]; head(m, 1.03, 1.35, .8, smile=.3); hands(m); legs(m, 'chino', 0x6A6258); shoes(m, 0x3A2C24, 0x241C18, lace=0x241C18); top(m, 'cardigan', 0xA8794A, belly=.055, w=1.05, bottom=.86); hair(m, 'bald', 0xC9C3B8, 0); beard(m, 0xC9C3B8, False); glasses(m, 0x4A3A2A)
    if name == 'woman1': brow_eye = [0x5B7F4B, 0x6A3E22]; head(m, .90, .82, lash=True, cheek=1.05); hands(m); legs(m, 'jeans', 0x3A4E70, w=.93); shoes(m, 0xD8566A, 0xFAF7F0); top(m, 'jacket', 0xD9A441, w=.90, waist=.90, bust=.75, bottom=.92); hair(m, 'pony', 0x8A4B26); bag(m)
    if name == 'woman2': brow_eye = [0x4A3324, 0x241A16]; head(m, .90, .85, lash=True, smile=1.2); hands(m); bare_legs(m, 0xECBB95, SKIN); skirt(m, 0x3F6F7A, .50, .235, PANTS); shoes(m, 0xF0EBE0, 0xD8B888, lace=None); top(m, 'tee', 0xF0E6D8, w=.88, waist=.86, bust=.8, bottom=.94); hair(m, 'bob', 0x241A16); glasses(m, 0x1E1E20, True, .032)
    if name == 'woman3': brow_eye = [0x3E6A86, 0xC79A50]; head(m, .88, .8, lash=True); hands(m); legs(m, 'jeans', 0x55606E, w=.93); shoes(m, 0x2E3338, 0xF7F5EF); top(m, 'hoodie', 0xB9A5D0, w=.90, waist=.93, bust=.6); hair(m, 'bun', 0xD9B064)
    if name == 'janitor':
        brow_eye = [0x4A3324, 0x4A382A]; head(m, 1.08, 1.4, .4, brow=1, smile=-.7); hands(m); legs(m, 'uniform', 0x2F4058); shoes(m, 0x3A3630, 0x1E1C1A, True, 0x8A7A58); top(m, 'jacket', 0x3A7472, tint=0, belly=.03, w=1.04, bottom=.88)
        v = loft([(.90, .008, .196, .158), (.98, .012, .192, .162), (1.10, .014, .188, .164), (1.22, .006, .200, .154), (1.33, 0, .200, .138), (1.415, -.006, .150, .112)], 48, 2.3, False)
        for q in v.data.vertices:
            if abs(q.co.x) > .150 and q.co.z > 1.27: q.co.x *= .86
        sl = v.modifiers.new('s', 'SOLIDIFY'); sl.thickness = .01; apply(v); v = grid_smooth(v)
        stripe = lambda p, n: srgb(0xF0F29A) if (1.015 < p[1] < 1.06 or 1.14 < p[1] < 1.185 or (.085 < abs(p[0]) < .125 and p[1] > 1.185)) else srgb(0xF07A22)
        m.add(v, 0xF07A22, 0, .2, 0, ('hips', 'spine', 'chest'), stripe, .04); hair(m, 'side', 0x4A382A); beard(m, 0x4A382A, False); cap(m, 0xE8701E, None)
    if name == 'granny':
        brow_eye = [0x4E7A94, 0xC4BDB2]; head(m, 1.02, 1.3, 1.0, 1.15, brow=1, smile=-.5); hands(m); bare_legs(m, 0xC9A88C); skirt(m, 0x7C6C98, .36, .275, 0, 0xE8DDF0)
        for s in (-1, 1): m.add(blob([ell((.102 * s, .045, .030), (.050, .036, .108)), ell((.102 * s, .062, .058), (.055, .044, .072))], .007, 4, .3), 0xD86A8C, 0, .1, 0, ('foot_R' if s > 0 else 'foot_L',)); m.add(ell((.102 * s, .100, .085), (.026, .024, .026)), 0xFBF7F0, 0, .05, 0, ('foot_R' if s > 0 else 'foot_L',))
        top(m, 'cardigan', 0x8E4A6A, tint=0, belly=.075, w=1.08, waist=1.06, bust=.9, bottom=.88, trim=0xF0D9A0)
        ap = loft([(.50, .0, .20, .262), (.70, 0, .185, .232), (.88, 0, .165, .205), (.99, 0, .155, .204), (1.02, 0, .150, .200)], 64, 2.0, False)
        bm = bmesh.new(); bm.from_mesh(ap.data); bmesh.ops.delete(bm, geom=[q for q in bm.verts if -q.co.y < .115], context='VERTS'); bm.to_mesh(ap.data); bm.free(); sl = ap.modifiers.new('s', 'SOLIDIFY'); sl.thickness = .008; sl.offset = 1; apply(ap)
        m.add(ap, 0xF4EFE2, 0, .1, 0, ('hips', 'spine', 'thigh_R', 'thigh_L'), lambda p, n: srgb(0xD0556A) if math.sin(p[0] * 85) * math.sin(p[1] * 85) > .8 else None, .1)
        m.add(blob([ell(h(0, .090, .020), (.112, .070, .104))], .008, 3, .3, lambda p: .003 * math.sin(p[0] * 190)), 0xDAD5CC, 0, .3)
        sc = blob([ell(h(0, .030, -.036), (.150, .152, .142), (-8, 0, 0)), ell(h(0, -.090, -.060), (.112, .070, .085)), ell(h(0, -.128, .070), (.034, .024, .024)), tube([h(-.112, -.02, .055), h(-.082, -.095, .078), h(0, -.128, .078), h(.082, -.095, .078), h(.112, -.02, .055)], .022, 12), tube([h(-.128, .03, .045), h(-.085, .120, .078), h(0, .155, .082), h(.085, .120, .078), h(.128, .03, .045)], .020, 12)] + [tube([h(.012 * s, -.130, .085), h(.045 * s, -.185, .098)], [.014, .022], 10, (1.3, .5)) for s in (-1, 1)], .008, 3, .32, lambda p: .0028 * math.sin(p[1] * 120 + abs(p[0]) * 90))
        m.add(sc, 0xB8324A, 0, .15, 0, ('head',), lambda p, n: srgb(0xF2DDA8) if math.sin(p[0] * 120) * math.sin(p[1] * 120) * math.sin(p[2] * 120 + 1) > .42 else None); glasses(m, 0xC9A24A, False, .033)
    if name == 'guard':
        brow_eye = [0x5A6670, 0x3A2A20]; head(m, 1.14, 1.1, brow=1.5, smile=-.9); hands(m); legs(m, 'uniform', 0x26344F, 0); shoes(m, 0x17181A, 0x0E0F10, True, 0x17181A); top(m, 'uniform', 0x3F67A0, tint=0, w=1.10, belly=.02, bottom=.90); hair(m, 'side', 0x3A2A20)
        ring = [(.180 * math.cos(a), .945, .134 * math.sin(a)) for a in [i * math.pi / 16 for i in range(33)]]; m.add(tube(ring, .020, 8, (.7, .7), 2), 0x191A1C, 0, .5, 0, ('hips',)); m.add(box((0, .945, .146), (.055, .042, .012), bevel=.004), 0xD0D3D5, 8, .8, 0, ('hips',))
        m.add(blob([box((-.190, .93, .05), (.045, .13, .07), bevel=.012)], .007, 2, .4), 0x1E2022, 0, .4, 0, ('hips',)); m.add(box((-.190, 1.02, .06), (.010, .07, .010), bevel=.003), 0x1E2022, 0, .4, 0, ('hips',))
        m.add(blob([box((0, 1.40, .088), (.036, .040, .020), (30, 0, 0), .008), box((0, 1.27, .134), (.044, .25, .010), (-3, 0, 0), .004)], .005, 3, .4), 0x1B2338, 0, .25, 0, ('chest',)); m.add(ell((.095, 1.335, .118), (.022, .028, .008), (-10, 20, 0), 10, 6), 0xE6BE55, 8, .85, 0, ('chest',))
        for s in (-1, 1): m.add(box((.150 * s, 1.437, -.004), (.090, .012, .056), (0, 0, -20 * s), .005), 0x22304E, 0, .2, 0, ('chest', 'armU_R' if s > 0 else 'armU_L'))
        pc = loft([(0, 0, .130, .136), (.040, 0, .134, .140), (.085, 0, .178, .180), (.100, 0, .178, .180), (.112, 0, .120, .125), (.114, 0, .01, .01)], 48, 2.0)
        for q in pc.data.vertices:
            p = (-q.co.x, q.co.z, -q.co.y); q.co = B(h(p[0], p[1] + .072 + (p[2]) * .16, p[2] - .012))
        m.add(pc, 0x26375C, 0, .22, 0, ('head',), lambda p, n: srgb(0x15181F) if p[1] < H.y + .112 + (p[2] - H.z) * .16 else None); m.add(ell(h(0, .072, .118), (.112, .008, .080), (20, 0, 0), deform=lambda u: (u.x, u.y - .8 * u.x * u.x, u.z)), 0x101215, 0, .9); m.add(ell(h(0, .140, .160), (.024, .028, .010), (-14, 0, 0), 10, 8), 0xE6BE55, 8, .85)
    return m

names = ['man1', 'man2', 'man3', 'woman1', 'woman2', 'woman3', 'janitor', 'granny', 'guard']
only = [a[5:] for a in sys.argv if a.startswith('only=')]
reset(); random.seed(1)
with open(os.path.join(OUT, 'people.bytes'), 'wb') as f:
    f.write(struct.pack('<i', len(names))); x = 0
    for n in names:
        m = build(n); m.bake(); m.write(f, BONES, IDX)
        for p in m.parts:
            me = p['o'].data; a = me.color_attributes.new('Col', 'BYTE_COLOR', 'POINT'); c = p['c']
            p['o'].location.x = x
        for p in m.parts: p['o'].hide_render = True
        x += 1.0
for o in bpy.data.objects: o.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'people.blend'))
print('[BC] готово')
