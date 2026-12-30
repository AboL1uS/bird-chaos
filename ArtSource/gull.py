"""Туловище, шея и голова чайки. Запуск: blender -b --python gull.py -- <папка вывода>
Клюв, глаза, крылья и лапы добавляет SeagullRig.cs: у них свои кости."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bc import *
OUT = sys.argv[sys.argv.index('--') + 1]
# (y, z, полуширина, полувысота): тот же профиль, что в SeagullRig.cs
PROF = [(.640,-.560,.012,.010),(.636,-.500,.052,.036),(.622,-.400,.100,.074),(.598,-.260,.152,.124),(.576,-.100,.190,.166),(.572,.060,.200,.186),(.602,.190,.183,.180),(.668,.282,.148,.152),
        (.752,.344,.116,.124),(.836,.386,.100,.110),(.912,.428,.102,.106),(.957,.484,.098,.096),(.958,.545,.076,.074),(.946,.590,.046,.045),(.940,.606,.010,.010)]
P = [Vector(p) for p in PROF]
def spl(t):
    n = len(P) - 1; f = max(0, min(1, t)) * n; i = min(int(f), n - 1); f -= i; a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(n, i + 2)]
    return .5 * ((2 * b) + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3)
N = 160; S = []
for j in range(N + 1):
    t = j / N; p = spl(t); q0 = spl(t - .055); q1 = spl(t + .055); d = Vector((0, q1[0] - q0[0], q1[1] - q0[1])).normalized(); S.append((t, Vector((0, p[0], p[1])), d, d.cross(Vector((1, 0, 0))).normalized(), max(.004, p[2]), max(.004, p[3])))
def sweep():
    vs = []; fs = []; seg = 40
    for t, c, d, up, rx, ry in S:
        for i in range(seg):
            a = 2 * math.pi * i / seg; cs, sn = math.cos(a), math.sin(a); v = c + Vector((1, 0, 0)) * sn * rx + up * cs * ry * (1.06 if cs < 0 else 1); vs.append(tuple(v))
    for j in range(N):
        for i in range(seg): a = j * seg + i; b = j * seg + (i + 1) % seg; fs.append((a, b, b + seg, a + seg))
    fs += [tuple(range(seg)), tuple(range(N * seg, (N + 1) * seg))]
    return new_obj('sweep', vs, fs)
def par(p):
    """Положение на теле: доля длины и угол от хребта (0) к брюху (180)."""
    q = Vector(p); best = min(S, key=lambda s: ((q - s[1]).dot(s[2])) ** 2 * 3 + (q - s[1]).length_squared); r = q - best[1]
    return best[0], math.degrees(math.atan2(r.x, r.dot(best[3])))
CACHE = {}
def par_c(p):
    k = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
    if k not in CACHE: CACHE[k] = par(p)
    return CACHE[k]
def scale(p):
    """Чешуйка пера: 0 у основания, 1 у кончика; на голове мельче и слабее."""
    t, a = par_c(p); n = 26; row = t * n; i = math.floor(row); f = row - i; w = 15 + 15 * 0; x = (a / 360 * w * 1.6 + .5 * (i % 2)) % 1.0 - .5
    tip = .78 - 1.5 * x * x                         # закруглённый край (к хвосту)
    g = 1 - f; k = g / max(.05, tip)                 # перья смотрят назад, к меньшему t
    amp = max(0, min(1, (.66 - t) / .10)) * min(1, max(0, (t - .03) / .06)) * max(0, min(1, (96 - abs(a)) / 24))   # чешуйки только на спине, брюхо гладкое
    return (k if k <= 1 else max(0, 1 - (k - 1) * 7) * .0), amp
def disp(p):
    s, amp = scale(p); d = .0024 * s * amp + .0035 * nz((p[0], p[1], p[2] * .45), 17, 4) * (1 - amp)
    d += .0016 * nz(p, 26) * (1 - amp)              # пушок на шее и голове
    for q in (-1, 1): d -= .005 * math.exp(-(((p[1] - .975) ** 2 + (p[2] - .508) ** 2) / .00075)) * (p[0] * q > .03)  # глазницы
    return d
reset(); m = Model('body'); m.aomin = .62
parts = [sweep()]
for q in (-1, 1):
    parts += [ell((.058 * q, .925, .500), (.040, .036, .056)), tube([(.052 * q, 1.018, .455), (.076 * q, 1.018, .500), (.066 * q, 1.000, .552)], [.006, .009, .005], 12),   # щёки и надбровья
              ell((.095 * q, .455, .015), (.075, .085, .110), (18, 0, 0)), ell((.115 * q, .640, .120), (.085, .090, .130))]                                                      # бёдра и плечи
parts += [ell((0, .545, .175), (.150, .125, .120))]                                                                                                                       # грудь
o = blob(parts, .0058, 12, 1.99, disp); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = .30; apply(o)
W, G = (246, 244, 238), (126, 138, 151)
def sm(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
def col(p, n):
    t, a = par_c(p); a = abs(a); s, amp = scale(p)
    k = (1 - sm(76, 98, a + 6 * nz(p, 14))) * sm(-.40, -.30, p[2]) * (1 - sm(.55, .62, t)); c = [W[i] * (1 - k) + G[i] * k for i in range(3)]
    e = 1 + (.08 * s - .05) * amp; b = sm(125, 180, a) * .10 * (t < .5); return tuple(max(0, min(255, v * e * (1 - b))) for v in c)
def wf(p):
    t, _ = par_c(p); two = lambda a, b, x: (a, b, sm(0, 1, x))
    if p[1] < .52 and t < .5: return (0, 0, 0.)
    if t < .10: return two(5, 0, t / .10)
    if t < .40: return (0, 0, 0.)
    if t < .53: return two(0, 1, (t - .40) / .13)
    if t < .62: return two(1, 2, (t - .53) / .09)
    if t < .79: return two(2, 3, (t - .62) / .17)
    return (3, 3, 0.)
m.add(o, 0xF6F4EE, 14, .22, 0, ('b',), col); m.parts[-1]['wfn'] = wf
m.bake(.18, 32)
with open(os.path.join(OUT, 'gull.bytes'), 'wb') as f: f.write(struct.pack('<i', 1)); m.write(f, {}, {})
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gull.blend')); print('[BC] готово')
