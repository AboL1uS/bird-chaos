"""Общие инструменты моделирования Bird Chaos для Blender (запуск: blender -b --python people.py).
Координаты как в Unity: x вправо, y вверх, z вперёд (куда смотрит персонаж)."""
import bpy, bmesh, math, struct, random
import numpy as np
from mathutils import Vector, Matrix, Euler, noise

def B(p): return Vector((-p[0], -p[2], p[1]))          # Unity -> Blender
def srgb(h): return ((h >> 16 & 255), (h >> 8 & 255), (h & 255))

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def new_obj(name, verts, faces):
    m = bpy.data.meshes.new(name); m.from_pydata([B(v) for v in verts], [], faces); m.update()
    o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(m); bm.free()
    return o

def rot(e): return Euler([math.radians(a) for a in e], 'XYZ').to_matrix()

def ell(c, r, e=(0, 0, 0), lon=28, lat=18, deform=None):
    R = rot(e); vs = []; fs = []
    for j in range(lat + 1):
        ph = -math.pi / 2 + math.pi * j / lat
        for i in range(lon):
            th = 2 * math.pi * i / lon
            u = Vector((math.cos(ph) * math.cos(th), math.sin(ph), math.cos(ph) * math.sin(th)))
            if deform: u = Vector(deform(u))
            p = R @ Vector((u.x * r[0], u.y * r[1], u.z * r[2])); vs.append((c[0] + p.x, c[1] + p.y, c[2] + p.z))
    for j in range(lat):
        for i in range(lon):
            a = j * lon + i; b = j * lon + (i + 1) % lon
            fs.append((a, b, b + lon, a + lon))
    return new_obj('ell', vs, fs)

def box(c, s, e=(0, 0, 0), bevel=0.01, seg=3):
    R = rot(e); vs = []
    for k in range(8):
        p = R @ Vector(((k & 1) - .5, (k >> 1 & 1) - .5, (k >> 2 & 1) - .5)) if False else R @ Vector((((k & 1) - .5) * s[0], ((k >> 1 & 1) - .5) * s[1], ((k >> 2 & 1) - .5) * s[2]))
        vs.append((c[0] + p.x, c[1] + p.y, c[2] + p.z))
    o = new_obj('box', vs, [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)])
    if bevel > 0:
        m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = seg; m.limit_method = 'NONE'
        apply(o)
    return o

def tube(pts, rad, seg=20, flat=None, sub=6):
    """Труба со скруглёнными концами по сплайну. rad — число или список радиусов; flat=(kx,kz) сплющивает сечение."""
    P = [Vector(p) for p in pts]; n = len(P)
    Rr = [rad] * n if not isinstance(rad, (list, tuple)) else list(rad)
    def cr(a, b, c, d, t): return 0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
    C = []; R = []
    for i in range(n - 1):
        for k in range(sub):
            t = k / sub; a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(n - 1, i + 2)]
            C.append(cr(a, b, c, d, t)); ra, rb, rc, rd = Rr[max(0, i - 1)], Rr[i], Rr[i + 1], Rr[min(n - 1, i + 2)]
            R.append(max(1e-4, cr(ra, rb, rc, rd, t)))
    C.append(P[-1]); R.append(Rr[-1])
    d0 = (C[0] - C[1]).normalized(); d1 = (C[-1] - C[-2]).normalized()
    cap0 = [(C[0] + d0 * R[0] * math.sin(a), R[0] * math.cos(a)) for a in (1.5, 1.1, .7, .35)]
    cap1 = [(C[-1] + d1 * R[-1] * math.sin(a), R[-1] * math.cos(a)) for a in (.35, .7, 1.1, 1.5)]
    C = [c for c, _ in cap0] + C + [c for c, _ in cap1]; R = [r for _, r in cap0] + R + [r for _, r in cap1]
    vs = []; fs = []; up = Vector((0, 0, 1)); m = len(C)
    for j in range(m):
        t = (C[min(m - 1, j + 1)] - C[max(0, j - 1)]).normalized()
        if abs(t.dot(up)) > .95: up = Vector((1, 0, 0)) if abs(t.x) < .9 else Vector((0, 1, 0))
        x = up.cross(t).normalized(); y = t.cross(x); up = y
        for i in range(seg):
            a = 2 * math.pi * i / seg; o = x * math.cos(a) * R[j] + y * math.sin(a) * R[j]
            if flat: o = Vector((o.x * flat[0], o.y * (flat[2] if len(flat) > 2 else 1), o.z * flat[1]))
            vs.append(tuple(C[j] + o))
    for j in range(m - 1):
        for i in range(seg):
            a = j * seg + i; b = j * seg + (i + 1) % seg; fs.append((a, b, b + seg, a + seg))
    fs.append(tuple(range(seg))); fs.append(tuple(range((m - 1) * seg, m * seg)))
    return new_obj('tube', vs, fs)

def loft(prof, seg=36, power=2.4, close=True):
    """prof: (y, z, rx, rz) снизу вверх, сечение — суперэллипс."""
    vs = []; fs = []
    P = [Vector(p) for p in prof]; n = len(P); L = []
    for i in range(n - 1):
        for k in range(6):
            t = k / 6; a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(n - 1, i + 2)]
            L.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    L.append(P[-1])
    for p in L:
        for i in range(seg):
            a = 2 * math.pi * i / seg; c, s = math.cos(a), math.sin(a)
            f = lambda v: math.copysign(abs(v) ** (2 / power), v)
            vs.append((f(c) * p[2], p[0], p[1] + f(s) * p[3]))
    for j in range(len(L) - 1):
        for i in range(seg):
            a = j * seg + i; b = j * seg + (i + 1) % seg; fs.append((a, b, b + seg, a + seg))
    if close: fs.append(tuple(range(seg))); fs.append(tuple(range((len(L) - 1) * seg, len(L) * seg)))
    return new_obj('loft', vs, fs)

def apply(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg)
    m = bpy.data.meshes.new_from_object(ev); old = o.data; o.modifiers.clear(); o.data = m; bpy.data.meshes.remove(old)

def join(objs):
    vs = []; fs = []
    for o in objs:
        k = len(vs); vs += [v.co.copy() for v in o.data.vertices]; fs += [tuple(k + i for i in p.vertices) for p in o.data.polygons]
        bpy.data.objects.remove(o)
    m = bpy.data.meshes.new('j'); m.from_pydata(vs, [], fs); m.update()
    o = bpy.data.objects.new('j', m); bpy.context.scene.collection.objects.link(o); return o

def blob(objs, voxel=0.011, smooth=6, ratio=0.35, disp=None, factor=0.5):
    ratio *= 0.5
    """Сплавляет фигуры в одну гладкую поверхность (воксельный remesh), сглаживает, добавляет складки, упрощает."""
    o = join(objs) if isinstance(objs, list) else objs
    m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; m.use_smooth_shade = True
    s = o.modifiers.new('s', 'SMOOTH'); s.factor = factor; s.iterations = smooth
    apply(o)
    if disp:
        me = o.data; ns = [v.normal.copy() for v in me.vertices]
        for v, n in zip(me.vertices, ns):
            p = (-v.co.x, v.co.z, -v.co.y); v.co += n * disp(p)
        me.update()
    if ratio < 1:
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; apply(o)
    return o

def grid_smooth(o, levels=1):
    m = o.modifiers.new('s', 'SUBSURF'); m.levels = levels; apply(o); return o

def nz(p, f, seed=0.0): return noise.noise(Vector((p[0] * f + seed, p[1] * f, p[2] * f)))

class Model:
    """Собирает части с цветом/материалом/костями, печёт затенение и пишет двоичный файл для Unity."""
    def __init__(s, name): s.name = name; s.parts = []; s.aomin = 0.25
    def add(s, o, color, mat=0, smooth=0.2, tint=0, bones=('head',), colorfn=None, sigma=0.03, z=0.0):
        o.name = f'{s.name}_{len(s.parts)}'
        for p in o.data.polygons: p.use_smooth = True
        s.parts.append(dict(o=o, c=srgb(color) if isinstance(color, int) else color, mat=mat, sm=smooth, tint=tint, bones=bones, fn=colorfn, sigma=sigma, z=z)); return o
    def bake(s, dist=0.25, samples=24):
        sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples
        if not sc.world: sc.world = bpy.data.worlds.new('w')
        sc.world.light_settings.distance = dist
        mt = bpy.data.materials.get('bake') or bpy.data.materials.new('bake')
        bpy.ops.object.select_all(action='DESELECT')
        for p in s.parts:
            me = p['o'].data; me.materials.clear(); me.materials.append(mt)
            a = me.color_attributes.new('ao', 'FLOAT_COLOR', 'POINT'); me.color_attributes.active_color = a
            p['o'].select_set(True); bpy.context.view_layer.objects.active = p['o']
        bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    def write(s, f, bones, idx):
        V = []; N = []; C = []; D = []; W = []; T = []
        for p in s.parts:
            me = p['o'].data; me.calc_loop_triangles(); k = len(V)
            ao = me.color_attributes['ao'].data if 'ao' in me.color_attributes else None
            for i, v in enumerate(me.vertices):
                u = (-v.co.x, v.co.z, -v.co.y); n = v.normal; V.append(u); N.append((-n.x, n.z, -n.y))
                c, tint = p['c'], p['tint']
                if p['fn']:
                    r = p['fn'](u, (-n.x, n.z, -n.y))
                    if r is not None:
                        if len(r) == 2: c, tint = (srgb(r[0]) if isinstance(r[0], int) else r[0]), r[1]
                        else: c = r
                a = ao[i].color[0] if ao else 1.0
                C.append((int(c[0]), int(c[1]), int(c[2]), int(max(0, min(1, s.aomin + (1 - s.aomin) * a)) * 255)))
                D.append((p['mat'], int(p['sm'] * 255), tint, int(p['z'] * 100)))
                W.append(p['wfn'](u) if p.get('wfn') else weights(u, p['bones'], bones, idx, p['sigma']))
            for t in me.loop_triangles: a, b, c = t.vertices; T += [k + a, k + c, k + b]
        nm = s.name.encode(); f.write(struct.pack('<B', len(nm))); f.write(nm); f.write(struct.pack('<ii', len(V), len(T)))
        f.write(np.array(V, '<f4').tobytes()); f.write(np.array(N, '<f4').tobytes()); f.write(np.array(C, 'u1').tobytes()); f.write(np.array(D, 'u1').tobytes())
        f.write(np.array([(a, b) for a, b, _ in W], 'u1').tobytes()); f.write(np.array([w for _, _, w in W], '<f4').tobytes()); f.write(np.array(T, '<i4').tobytes())
        print(f'[BC] {s.name}: вершин {len(V)}, треугольников {len(T)//3}')

def weights(p, names, bones, idx, sigma):
    """Две ближайшие кости по расстоянию до отрезков; возвращает (кость0, кость1, вес1)."""
    if len(names) == 1: return idx[names[0]], idx[names[0]], 0.0
    if 'armL_R' in names:
        # одежда с рукавами: рукав отдельно от корпуса, иначе ткань тянется за рукой
        s = 'R' if p[0] > 0 else 'L'; q = Vector(p); U0, U1, _ = bones['armU_' + s]; L0, L1, _ = bones['armL_' + s]
        def seg(a, b): a = Vector(a); d = Vector(b) - a; t = max(0, min(1, (q - a).dot(d) / d.length_squared)); return (q - a - d * t).length, t
        du, tu = seg(U0, U1); dl, tl = seg(L0, L1); ax = abs(p[0]); d = min(du, dl)
        sm = lambda e0, e1, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - e0) / (e1 - e0))))
        arm = sm(.125, .215, ax) if p[1] > 1.30 else (1.0 if (d < .068 and ax > .187 + (p[1] < 1.1) * .02) else sm(.165, .215, ax) if p[1] > 1.24 else 0.0)
        if arm > .02:
            e = sm(-.045, .045, U1[1] - p[1])
            if arm > .98 or e > .5: return idx['armU_' + s], idx['armL_' + s], e
            return idx['chest'], idx['armU_' + s], arm
        names = [n for n in names if not n.startswith('arm')]
    q = Vector(p); r = []
    for n in names:
        a, b, rad = bones[n]; a = Vector(a); b = Vector(b); d = b - a
        t = max(0, min(1, (q - a).dot(d) / max(1e-9, d.length_squared))); r.append(((q - a - d * t).length - rad, n))
    r.sort(); w0 = 1.0; w1 = math.exp(-(r[1][0] - r[0][0]) / sigma)
    return idx[r[0][1]], idx[r[1][1]], w1 / (w0 + w1)
