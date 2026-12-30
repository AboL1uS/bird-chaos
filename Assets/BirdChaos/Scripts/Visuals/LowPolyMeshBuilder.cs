using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BirdChaos
{
    /// <summary>
    /// Сборщик low-poly мешей с плоским затенением (flat shading):
    /// у каждого треугольника свои вершины, поэтому нормали «граненые», как в референсе.
    /// Цвет задаётся UV-координатой в текстуре-палитре.
    /// </summary>
    public class LowPolyMeshBuilder
    {
        readonly List<Vector3> _v = new List<Vector3>(512);
        readonly List<Vector2> _uv = new List<Vector2>(512);
        readonly List<int> _t = new List<int>(1024);
        readonly List<Color32> _c = new List<Color32>(512);
        readonly List<Vector4> _d = new List<Vector4>(512);

        /// <summary>Дополнительное преобразование для всех добавляемых точек.</summary>
        public Matrix4x4 Transform = Matrix4x4.identity;

        public int VertexCount => _v.Count;

        Vector3 P(Vector3 p) => Transform.MultiplyPoint3x4(p);

        /// <summary>Треугольник. Если задан center, ориентация исправляется так, чтобы грань смотрела наружу от center.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, PC col, Vector3? outwardFrom = null)
        {
            if (outwardFrom.HasValue)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                Vector3 centroid = (a + b + c) / 3f;
                if (Vector3.Dot(n, centroid - outwardFrom.Value) < 0f)
                {
                    var tmp = b; b = c; c = tmp;
                }
            }
            int i = _v.Count;
            _v.Add(P(a)); _v.Add(P(b)); _v.Add(P(c));
            var uv = Palette.UV(col);
            _uv.Add(uv); _uv.Add(uv); _uv.Add(uv);
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            Color32 cc = Palette.Get(col);
            var d = new Vector4(M.Plain, 0.2f, 0f, 0f);
            for (int k = 0; k < 3; k++) { _c.Add(cc); _d.Add(d); }
        }

        /// <summary>Двусторонний треугольник (для крыльев, хвоста, флагов).</summary>
        public void TriDouble(Vector3 a, Vector3 b, Vector3 c, PC front, PC back)
        {
            Tri(a, b, c, front);
            Tri(a, c, b, back);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, PC col, Vector3? outwardFrom = null)
        {
            Tri(a, b, c, col, outwardFrom);
            Tri(a, c, d, col, outwardFrom);
        }

        public void QuadDouble(Vector3 a, Vector3 b, Vector3 c, Vector3 d, PC front, PC back)
        {
            TriDouble(a, b, c, front, back);
            TriDouble(a, c, d, front, back);
        }

        /// <summary>Коробка. top — отдельный цвет верхней грани (по умолчанию = col).</summary>
        public void Box(Vector3 center, Vector3 size, PC col, PC? top = null, Quaternion? rot = null)
        {
            Quaternion r = rot ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            Vector3 C(float x, float y, float z) => center + r * new Vector3(x * h.x, y * h.y, z * h.z);
            Vector3 p000 = C(-1, -1, -1), p100 = C(1, -1, -1), p010 = C(-1, 1, -1), p110 = C(1, 1, -1);
            Vector3 p001 = C(-1, -1, 1), p101 = C(1, -1, 1), p011 = C(-1, 1, 1), p111 = C(1, 1, 1);
            PC t = top ?? col;
            Quad(p010, p011, p111, p110, t, center);      // верх
            Quad(p000, p100, p101, p001, col, center);    // низ
            Quad(p000, p010, p110, p100, col, center);    // -Z
            Quad(p001, p101, p111, p011, col, center);    // +Z
            Quad(p000, p001, p011, p010, col, center);    // -X
            Quad(p100, p110, p111, p101, col, center);    // +X
        }

        /// <summary>Коробка, сужающаяся кверху (например, юбка, торс, крыша).</summary>
        public void Frustum(Vector3 baseCenter, Vector2 bottomSize, Vector2 topSize, float height, PC col, PC? top = null)
        {
            Vector3 b = baseCenter;
            Vector3 hb = new Vector3(bottomSize.x * 0.5f, 0, bottomSize.y * 0.5f);
            Vector3 ht = new Vector3(topSize.x * 0.5f, 0, topSize.y * 0.5f);
            Vector3 up = Vector3.up * height;
            Vector3 b0 = b + new Vector3(-hb.x, 0, -hb.z), b1 = b + new Vector3(hb.x, 0, -hb.z), b2 = b + new Vector3(hb.x, 0, hb.z), b3 = b + new Vector3(-hb.x, 0, hb.z);
            Vector3 t0 = b + up + new Vector3(-ht.x, 0, -ht.z), t1 = b + up + new Vector3(ht.x, 0, -ht.z), t2 = b + up + new Vector3(ht.x, 0, ht.z), t3 = b + up + new Vector3(-ht.x, 0, ht.z);
            Vector3 c = b + up * 0.5f;
            Quad(t0, t3, t2, t1, top ?? col, c);
            Quad(b0, b1, b2, b3, col, c);
            Quad(b0, t0, t1, b1, col, c);
            Quad(b1, t1, t2, b2, col, c);
            Quad(b2, t2, t3, b3, col, c);
            Quad(b3, t3, t0, b0, col, c);
        }

        /// <summary>Многогранная призма (цилиндр с малым числом граней).</summary>
        public void Cylinder(Vector3 baseCenter, float radius, float height, int segments, PC col, PC? top = null, float topRadius = -1f)
        {
            if (topRadius < 0f) topRadius = radius;
            Vector3 c = baseCenter + Vector3.up * height * 0.5f;
            Vector3 topC = baseCenter + Vector3.up * height;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = baseCenter + d0 * radius, b1 = baseCenter + d1 * radius;
                Vector3 t0 = topC + d0 * topRadius, t1 = topC + d1 * topRadius;
                Quad(b0, t0, t1, b1, col, c);
                if (topRadius > 0.0001f) Tri(topC, t0, t1, top ?? col, c);
                Tri(baseCenter, b0, b1, col, c);
            }
        }

        public void Cone(Vector3 baseCenter, float radius, float height, int segments, PC col, PC? bottom = null)
        {
            Vector3 tip = baseCenter + Vector3.up * height;
            Vector3 c = baseCenter + Vector3.up * height * 0.3f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 b0 = baseCenter + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius;
                Vector3 b1 = baseCenter + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                Tri(b0, tip, b1, col, c);
                Tri(baseCenter, b0, b1, bottom ?? col, c);
            }
        }

        /// <summary>
        /// Граненый эллипсоид с лёгким шумом вершин — основа «органических» low-poly форм (тело птицы, крона дерева).
        /// colorFn получает центр треугольника в локальных координатах эллипсоида (нормированных к радиусам)
        /// и возвращает цвет; если null — используется col.
        /// </summary>
        public void Ellipsoid(Vector3 center, Vector3 radii, int lon, int lat, PC col, float jitter = 0f, int seed = 0,
            Func<Vector3, PC> colorFn = null, Func<Vector3, Vector3> deform = null)
        {
            var rng = new System.Random(seed);
            var pts = new Vector3[lat + 1, lon];
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, v);
                for (int x = 0; x < lon; x++)
                {
                    float theta = (x / (float)lon) * Mathf.PI * 2f + (y % 2 == 0 ? 0f : Mathf.PI / lon);
                    Vector3 unit = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                    if (y == 0 || y == lat) unit = new Vector3(0, Mathf.Sign(phi), 0);
                    float j = 1f + (float)(rng.NextDouble() * 2 - 1) * jitter;
                    pts[y, x] = deform != null ? deform(unit * j) : unit * j;
                }
            }
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int x1 = (x + 1) % lon;
                    Vector3 a = pts[y, x], b = pts[y, x1], c = pts[y + 1, x1], d = pts[y + 1, x];
                    EmitEll(center, radii, a, b, c, col, colorFn, y != 0);
                    EmitEll(center, radii, a, c, d, col, colorFn, y + 1 != lat);
                }
            }
        }

        void EmitEll(Vector3 center, Vector3 radii, Vector3 a, Vector3 b, Vector3 c, PC col, Func<Vector3, PC> fn, bool valid)
        {
            if ((a - b).sqrMagnitude < 1e-6f || (b - c).sqrMagnitude < 1e-6f || (a - c).sqrMagnitude < 1e-6f) return;
            PC cc = fn != null ? fn((a + b + c) / 3f) : col;
            Vector3 A = center + Vector3.Scale(a, radii);
            Vector3 B = center + Vector3.Scale(b, radii);
            Vector3 Cc = center + Vector3.Scale(c, radii);
            Tri(A, B, Cc, cc, center);
        }

        /// <summary>Октаэдр — для глаз, ягод, искр.</summary>
        public void Octa(Vector3 center, float size, PC col)
        {
            Vector3 u = center + Vector3.up * size, d = center + Vector3.down * size;
            Vector3[] r =
            {
                center + Vector3.right * size, center + Vector3.forward * size,
                center + Vector3.left * size, center + Vector3.back * size
            };
            for (int i = 0; i < 4; i++)
            {
                Tri(u, r[i], r[(i + 1) % 4], col, center);
                Tri(d, r[i], r[(i + 1) % 4], col, center);
            }
        }

        /// <summary>Пирамида из основания-многоугольника к вершине (клюв, нос, хвост).</summary>
        public void Pyramid(Vector3[] baseRing, Vector3 tip, PC col, bool closeBase = true)
        {
            Vector3 c = Vector3.zero;
            foreach (var p in baseRing) c += p;
            c /= baseRing.Length;
            Vector3 inside = Vector3.Lerp(c, tip, 0.25f);
            for (int i = 0; i < baseRing.Length; i++)
            {
                Tri(baseRing[i], baseRing[(i + 1) % baseRing.Length], tip, col, inside);
                if (closeBase) Tri(c, baseRing[i], baseRing[(i + 1) % baseRing.Length], col, inside);
            }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetUVs(0, _uv);
            m.SetColors(_c);
            m.SetUVs(1, _d);
            m.SetTriangles(_t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
