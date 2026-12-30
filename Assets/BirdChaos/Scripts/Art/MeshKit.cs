using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BirdChaos
{
    /// <summary>Номера материалов шейдера BirdChaos/World (совпадают с BirdChaosWorld.hlsl).</summary>
    public static class M
    {
        public const int Plain = 0, Plaster = 1, Brick = 2, Asphalt = 3, Paving = 4, Grass = 5, Window = 6, Paint = 7,
            Metal = 8, Leaf = 9, Feather = 10, Wood = 11, Tiles = 12, Glow = 13, Plumage = 14, Fabric = 15, Stone = 16, Glass = 17;
    }

    /// <summary>
    /// Сборщик «красивых» мешей: гладкие формы, фаски на рёбрах, цвет и материал в вершинах.
    /// Перед добавлением фигуры выставь кисть: Brush(цвет, материал, гладкость).
    /// </summary>
    public class MeshKit
    {
        public readonly List<Vector3> V = new List<Vector3>(4096);
        public readonly List<Vector3> N = new List<Vector3>(4096);
        public readonly List<Color32> C = new List<Color32>(4096);
        public readonly List<Vector2> UV = new List<Vector2>(4096);
        public readonly List<Vector4> D = new List<Vector4>(4096);
        public readonly List<int> T = new List<int>(8192);

        public Matrix4x4 X = Matrix4x4.identity;
        Color32 _c = new Color32(255, 255, 255, 255);
        Vector4 _d;

        public static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
        public static Color32 Mul(Color32 c, float k) =>
            new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        public static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);

        public MeshKit Brush(Color32 c, int mat = M.Plain, float smooth = 0.2f, float z = 0f, float w = 0f)
        {
            _c = new Color32(c.r, c.g, c.b, 255);
            _d = new Vector4(mat, smooth, z, w);
            return this;
        }

        public MeshKit At(Vector3 pos, Quaternion? rot = null) { X = Matrix4x4.TRS(pos, rot ?? Quaternion.identity, Vector3.one); return this; }
        public MeshKit Reset() { X = Matrix4x4.identity; return this; }

        public int Vert(Vector3 p, Vector3 n, Vector2 uv, float ao = 1f, Color32? col = null)
        {
            V.Add(X.MultiplyPoint3x4(p));
            N.Add(X.MultiplyVector(n).normalized);
            var c = col ?? _c;
            c.a = (byte)Mathf.Clamp(ao * 255f, 0, 255);
            C.Add(c);
            UV.Add(uv);
            D.Add(_d);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        // ------------------------------------------------------------------ плоские фигуры
        /// <summary>Прямоугольник: центр, полувекторы вправо и вверх, нормаль = вправо x вверх наружу задаётся n. UV в метрах либо 0..1.</summary>
        public void Quad(Vector3 c, Vector3 r, Vector3 u, Vector3 n, bool unitUV = false, float aoBottom = 1f, float aoTop = 1f, Vector2 uvOff = default)
        {
            float w = r.magnitude * 2f, h = u.magnitude * 2f;
            Vector2 s = unitUV ? Vector2.one : new Vector2(w, h);
            int i = Vert(c - r - u, n, uvOff, aoBottom);
            Vert(c + r - u, n, uvOff + new Vector2(s.x, 0), aoBottom);
            Vert(c + r + u, n, uvOff + s, aoTop);
            Vert(c - r + u, n, uvOff + new Vector2(0, s.y), aoTop);
            bool flip = Vector3.Dot(Vector3.Cross(r, u), n) > 0f;
            if (flip) { Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3); }
            else { Tri(i, i + 2, i + 1); Tri(i, i + 3, i + 2); }
        }

        /// <summary>Выпуклый многоугольник с одной нормалью (фронтон, вывеска, лист).</summary>
        public void Poly(IList<Vector3> pts, Vector3 n)
        {
            int s = V.Count;
            Vector3 ax = Vector3.Cross(Vector3.up, n);
            if (ax.sqrMagnitude < 0.01f) ax = Vector3.right;
            ax.Normalize();
            Vector3 ay = Vector3.Cross(n, ax);
            foreach (var p in pts) Vert(p, n, new Vector2(Vector3.Dot(p, ax), Vector3.Dot(p, ay)));
            bool ok = pts.Count > 2 && Vector3.Dot(Vector3.Cross(pts[1] - pts[0], pts[2] - pts[0]), n) > 0f;
            for (int i = 1; i < pts.Count - 1; i++)
                if (ok) Tri(s, s + i, s + i + 1); else Tri(s, s + i + 1, s + i);
        }

        /// <summary>Простая коробка без фасок (дёшево, для мелочей). UV в метрах.</summary>
        public void Box(Vector3 c, Vector3 size, Quaternion? rot = null, bool bottom = false)
        {
            Quaternion q = rot ?? Quaternion.identity;
            Vector3 x = q * Vector3.right * size.x * 0.5f, y = q * Vector3.up * size.y * 0.5f, z = q * Vector3.forward * size.z * 0.5f;
            Quad(c + y, x, z, y);
            if (bottom) Quad(c - y, x, z, -y);
            Quad(c + z, x, y, z);
            Quad(c - z, x, y, -z);
            Quad(c + x, z, y, x);
            Quad(c - x, z, y, -x);
        }

        /// <summary>Коробка с фаской: рёбра мягко ловят свет. Основа «дорогого» вида.</summary>
        public void RBox(Vector3 c, Vector3 size, float bevel = 0.03f, Quaternion? rot = null, Vector2? topScale = null)
        {
            Quaternion q = rot ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            Vector2 ts = topScale ?? Vector2.one;
            int s = V.Count;
            // 8 углов * 3 вершины (по граням X, Y, Z)
            for (int k = 0; k < 8; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1, sz = (k & 4) == 0 ? -1 : 1;
                float kx = sy > 0 ? ts.x : 1f, kz = sy > 0 ? ts.y : 1f;
                for (int a = 0; a < 3; a++)
                {
                    Vector3 p = new Vector3(sx * (h.x * kx - (a == 0 ? 0 : bevel)), sy * (h.y - (a == 1 ? 0 : bevel)), sz * (h.z * kz - (a == 2 ? 0 : bevel)));
                    Vector3 n = a == 0 ? new Vector3(sx, 0, 0) : a == 1 ? new Vector3(0, sy, 0) : new Vector3(0, 0, sz);
                    Vector2 uv = a == 0 ? new Vector2(p.z, p.y) : a == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                    Vert(c + q * p, q * n, uv);
                }
            }
            int I(int corner, int axis) => s + corner * 3 + axis;
            void Q(int a, int b, int d, int e)
            {
                // ориентируем по средней нормали
                Vector3 nn = N[a] + N[b] + N[d] + N[e];
                Vector3 g = Vector3.Cross(V[b] - V[a], V[d] - V[a]);
                if (Vector3.Dot(g, nn) > 0) { Tri(a, b, d); Tri(a, d, e); } else { Tri(a, d, b); Tri(a, e, d); }
            }
            Q(I(1, 0), I(3, 0), I(7, 0), I(5, 0)); Q(I(0, 0), I(2, 0), I(6, 0), I(4, 0));
            Q(I(2, 1), I(3, 1), I(7, 1), I(6, 1)); Q(I(0, 1), I(1, 1), I(5, 1), I(4, 1));
            Q(I(4, 2), I(5, 2), I(7, 2), I(6, 2)); Q(I(0, 2), I(1, 2), I(3, 2), I(2, 2));
            int[] ex = { 0, 1, 2, 3, 4, 5, 6, 7 };
            for (int k = 0; k < 4; k++)
            {
                int a = ex[k * 2], b = ex[k * 2 + 1];               // ребро вдоль X
                Q(I(a, 1), I(b, 1), I(b, 2), I(a, 2));
                int c0 = (k & 1) | ((k & 2) << 1), c1 = c0 | 2;       // вдоль Y
                Q(I(c0, 0), I(c1, 0), I(c1, 2), I(c0, 2));
                int d0 = k, d1 = k | 4;                               // вдоль Z
                Q(I(d0, 0), I(d1, 0), I(d1, 1), I(d0, 1));
            }
            for (int k = 0; k < 8; k++)
            {
                int a = I(k, 0), b = I(k, 1), d = I(k, 2);
                if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[d] - V[a]), N[a] + N[b] + N[d]) > 0) Tri(a, b, d); else Tri(a, d, b);
            }
        }

        // ------------------------------------------------------------------ тела вращения и трубы
        /// <summary>Тело вращения вокруг Y. Профиль: x = радиус, y = высота. Резкие изломы — повтори точку.</summary>
        public void Lathe(Vector3 c, IList<Vector2> prof, int seg = 16, Quaternion? rot = null, Func<int, Color32> color = null)
        {
            Quaternion q = rot ?? Quaternion.identity;
            int s = V.Count, m = prof.Count;
            for (int j = 0; j < m; j++)
            {
                Vector2 t0 = j > 0 ? prof[j] - prof[j - 1] : Vector2.zero, t1 = j < m - 1 ? prof[j + 1] - prof[j] : Vector2.zero;
                Vector2 t = t0.sqrMagnitude < 1e-9f ? t1 : t1.sqrMagnitude < 1e-9f ? t0 : t0.normalized + t1.normalized;
                Vector2 nn = new Vector2(t.y, -t.x).normalized;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vert(c + q * (dir * prof[j].x + Vector3.up * prof[j].y), q * (dir * nn.x + Vector3.up * nn.y),
                        new Vector2(a * Mathf.Max(0.2f, prof[j].x), prof[j].y), 1f, color?.Invoke(j));
                }
            }
            for (int j = 0; j < m - 1; j++)
            {
                if ((prof[j] - prof[j + 1]).sqrMagnitude < 1e-9f) continue;
                for (int i = 0; i < seg; i++)
                {
                    int a = s + j * (seg + 1) + i, b = a + 1, d = a + seg + 1, e = d + 1;
                    Tri(a, d, e); Tri(a, e, b);
                }
            }
        }

        /// <summary>Цилиндр/конус с фаской и крышками.</summary>
        public void Cyl(Vector3 baseC, float r0, float h, int seg = 14, float r1 = -1f, float bevel = 0.015f, Quaternion? rot = null)
        {
            if (r1 < 0) r1 = r0;
            float b0 = Mathf.Min(bevel, r0 * 0.5f), b1 = Mathf.Min(bevel, r1 * 0.5f);
            Lathe(baseC, new[]
            {
                new Vector2(0, 0), new Vector2(r0 - b0, 0), new Vector2(r0 - b0, 0), new Vector2(r0, b0), new Vector2(r0, b0),
                new Vector2(r1, h - b1), new Vector2(r1, h - b1), new Vector2(r1 - b1, h), new Vector2(r1 - b1, h), new Vector2(0, h)
            }, seg, rot);
        }

        /// <summary>Труба по точкам (провода, ручки, рамы). radius может меняться.</summary>
        public void Tube(IList<Vector3> path, float r, int seg = 6, float rEnd = -1f)
        {
            if (rEnd < 0) rEnd = r;
            int s = V.Count, m = path.Count;
            Vector3 up = Vector3.up;
            for (int j = 0; j < m; j++)
            {
                Vector3 t = (path[Mathf.Min(j + 1, m - 1)] - path[Mathf.Max(j - 1, 0)]).normalized;
                if (Mathf.Abs(Vector3.Dot(t, up)) > 0.95f) up = Vector3.forward;
                Vector3 x = Vector3.Cross(up, t).normalized, y = Vector3.Cross(t, x);
                up = y;
                float rr = Mathf.Lerp(r, rEnd, j / (float)(m - 1));
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    Vector3 n = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                    Vert(path[j] + n * rr, n, new Vector2(i, j));
                }
            }
            for (int j = 0; j < m - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = s + j * (seg + 1) + i, b = a + 1, d = a + seg + 1, e = d + 1;
                    Tri(a, b, d); Tri(b, e, d);
                }
        }

        public void Ellipsoid(Vector3 c, Vector3 r, int lon = 16, int lat = 10, Quaternion? rot = null, Func<Vector3, Color32> color = null, Func<Vector3, Vector3> deform = null)
        {
            Quaternion q = rot ?? Quaternion.identity;
            int s = V.Count;
            for (int y = 0; y <= lat; y++)
            {
                float phi = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, y / (float)lat);
                for (int x = 0; x <= lon; x++)
                {
                    float th = x / (float)lon * Mathf.PI * 2f;
                    Vector3 u = new Vector3(Mathf.Cos(phi) * Mathf.Cos(th), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(th));
                    Vector3 p = deform != null ? deform(u) : u;
                    Vector3 n = new Vector3(u.x / r.x, u.y / r.y, u.z / r.z).normalized;
                    Vert(c + q * Vector3.Scale(p, r), q * n, new Vector2(x / (float)lon, y / (float)lat), 1f, color?.Invoke(u));
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = s + y * (lon + 1) + x, b = a + 1, d = a + lon + 1, e = d + 1;
                    Tri(a, d, e); Tri(a, e, b);
                }
            if (deform != null) SmoothGrid(s, lon + 1, lat + 1, true);
        }

        /// <summary>
        /// Поверхность по сечениям (loft): rings[j][i] — точки j-го сечения. Нормали считаются по сетке, замкнуто по i.
        /// Последняя точка каждого сечения должна совпадать с первой (шов UV).
        /// </summary>
        public int Loft(IList<Vector3[]> rings, Func<int, int, Color32> color = null, Func<int, int, Vector2> uv = null, bool closed = true, Func<int, int, float> ao = null)
        {
            int s = V.Count, w = rings[0].Length, t0 = T.Count;
            for (int j = 0; j < rings.Count; j++)
                for (int i = 0; i < w; i++)
                    Vert(rings[j][i], Vector3.up, uv != null ? uv(j, i) : new Vector2(i / (float)(w - 1), j / (float)(rings.Count - 1)), ao != null ? ao(j, i) : 1f, color?.Invoke(j, i));
            for (int j = 0; j < rings.Count - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = s + j * w + i, b = a + 1, d = a + w, e = d + 1;
                    Tri(a, d, e); Tri(a, e, b);
                }
            SmoothGrid(s, w, rings.Count, closed);
            // если нормали смотрят внутрь — переворачиваем
            if (closed)
            {
                Vector3 mid = Vector3.zero;
                int cnt = rings.Count * w;
                for (int k = 0; k < cnt; k++) mid += V[s + k];
                mid /= cnt;
                int jm = rings.Count / 2;
                Vector3 rc = Vector3.zero;
                for (int i = 0; i < w - 1; i++) rc += V[s + jm * w + i];
                rc /= w - 1;
                float sum = 0;
                for (int i = 0; i < w - 1; i++) sum += Vector3.Dot(N[s + jm * w + i], V[s + jm * w + i] - rc);
                if (sum < 0) for (int k = 0; k < cnt; k++) N[s + k] = -N[s + k];
                FixWinding(t0);
            }
            return s;
        }

        void FixWinding(int start)
        {
            for (int t = start; t < T.Count; t += 3)
            {
                int a = T[t], b = T[t + 1], c = T[t + 2];
                if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), N[a] + N[b] + N[c]) < 0) { T[t + 1] = c; T[t + 2] = b; }
            }
        }

        void SmoothGrid(int s, int w, int h, bool closed)
        {
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int il = i - 1, ir = i + 1;
                    if (closed) { if (il < 0) il = w - 2; if (ir > w - 1) ir = 1; }
                    else { il = Mathf.Max(0, il); ir = Mathf.Min(w - 1, ir); }
                    Vector3 du = V[s + j * w + ir] - V[s + j * w + il];
                    Vector3 dv = V[s + Mathf.Min(h - 1, j + 1) * w + i] - V[s + Mathf.Max(0, j - 1) * w + i];
                    if (du.sqrMagnitude < 1e-10f)
                    {
                        // полюс: берём направление от соседнего кольца
                        int jn = j == 0 ? 1 : j == h - 1 ? h - 2 : j;
                        du = V[s + jn * w + ir] - V[s + jn * w + il];
                    }
                    Vector3 n = Vector3.Cross(dv, du);
                    if (n.sqrMagnitude > 1e-14f) N[s + j * w + i] = n.normalized;
                }
        }

        // ------------------------------------------------------------------ листва
        /// <summary>Облако листьев: много маленьких листиков, нормали от центра — мягкая объёмная крона.</summary>
        public void Leaves(Vector3 c, Vector3 r, int count, float size, Color32 col, System.Random rnd, float wind = 1f)
        {
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < count; k++)
            {
                float z = R() * 2f - 1f, a = R() * Mathf.PI * 2f, rr = Mathf.Sqrt(1 - z * z);
                Vector3 u = new Vector3(rr * Mathf.Cos(a), z, rr * Mathf.Sin(a));
                float depth = Mathf.Pow(R(), 0.35f);
                Vector3 p = c + Vector3.Scale(u, r) * depth;
                Vector3 n = (u + new Vector3(R() - 0.5f, R() * 0.6f, R() - 0.5f) * 0.5f).normalized;
                Quaternion q = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(R() * 70f - 35f, R() * 70f - 35f, R() * 360f);
                float sz = size * Mathf.Lerp(0.7f, 1.25f, R());
                Vector3 x = q * Vector3.right * sz * 0.62f, y = q * Vector3.up * sz;
                float ao = Mathf.Lerp(0.35f, 1f, depth * depth) * Mathf.Lerp(0.62f, 1f, u.y * 0.5f + 0.5f);
                Color32 cc = Mul(col, Mathf.Lerp(0.62f, 1.1f, depth * (u.y * 0.35f + 0.65f)));
                Brush(cc, M.Leaf, 0.25f, wind, R());
                int i = Vert(p - x - y, u, new Vector2(-1, -1), ao);
                Vert(p + x - y, u, new Vector2(1, -1), ao);
                Vert(p + x + y, u, new Vector2(1, 1), ao);
                Vert(p - x + y, u, new Vector2(-1, 1), ao);
                Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
            }
        }

        // ------------------------------------------------------------------
        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V);
            m.SetNormals(N);
            m.SetColors(C);
            m.SetUVs(0, UV);
            m.SetUVs(1, D);
            m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Catmull-Rom сплайн через точки.</summary>
        public static Vector4 Spline(IList<Vector4> p, float t)
        {
            int n = p.Count - 1;
            float f = Mathf.Clamp01(t) * n;
            int i = Mathf.Min((int)f, n - 1);
            f -= i;
            Vector4 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(n, i + 2)];
            return 0.5f * ((2f * b) + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }
    }
}
