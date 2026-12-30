using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>Уличные предметы, растения, машины, еда. Размеры совпадают с коллайдерами из Factory.</summary>
    public static class ArtProps
    {
        static readonly Color32 Iron = MeshKit.Hex(0x2B3236), Steel = MeshKit.Hex(0x9AA1A5), WoodC = MeshKit.Hex(0x9A6A42), WoodD = MeshKit.Hex(0x6B4830);
        static Color32 H(int c) => MeshKit.Hex(c);
        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 V2(float x, float y) => new Vector2(x, y);

        // ------------------------------------------------------------------ земля
        public static void Slab(MeshKit k, Vector3 s, PC top, PC side)
        {
            Color32 c = Palette.Get(top), sc = Palette.Get(side);
            Vector3 cen = V3(0, s.y * 0.5f, 0);
            switch (top)
            {
                case PC.Asphalt:
                    k.Brush(c, M.Asphalt, 0.2f); k.Box(cen, s); break;
                case PC.Sidewalk:
                {
                    // бордюрный камень по краю и плитка внутри
                    k.Brush(H(0xB4AEA2), M.Plaster, 0.2f);
                    const float b = 0.34f;
                    for (int i = 0; i < 4; i++)
                    {
                        bool x = i < 2; float sg = i % 2 == 0 ? -1 : 1;
                        float len = x ? s.x : s.z - 2 * b;
                        int n = Mathf.RoundToInt(len / 1.5f);
                        for (int q = 0; q < n; q++)
                        {
                            float t = -len * 0.5f + len * (q + 0.5f) / n, l = len / n - 0.012f;
                            k.RBox(x ? V3(t, s.y * 0.5f + 0.005f, sg * (s.z - b) * 0.5f) : V3(sg * (s.x - b) * 0.5f, s.y * 0.5f + 0.005f, t),
                                x ? V3(l, s.y + 0.01f, b) : V3(b, s.y + 0.01f, l), 0.03f);
                        }
                    }
                    k.Brush(c, M.Paving, 0.25f);
                    k.Quad(V3(0, s.y, 0), Vector3.right * (s.x * 0.5f - b), Vector3.forward * (s.z * 0.5f - b), Vector3.up);
                    break;
                }
                case PC.Grass:
                {
                    k.Brush(H(0xA59C8C), M.Plaster, 0.2f);
                    k.RBox(cen - Vector3.up * 0.004f, V3(s.x + 0.16f, s.y, s.z + 0.16f), 0.025f);
                    k.Brush(c, M.Grass, 0.12f);
                    k.Quad(V3(0, s.y, 0), Vector3.right * s.x * 0.5f, Vector3.forward * s.z * 0.5f, Vector3.up);
                    GrassTufts(k, s);
                    break;
                }
                case PC.Beige:
                    k.Brush(H(0xC9B48E), M.Plaster, 0.1f); k.RBox(cen, s, 0.012f); break;
                default:
                    k.Brush(c, M.Plain, 0.2f); k.RBox(cen, s, 0.02f); break;
            }
        }

        static void GrassTufts(MeshKit k, Vector3 s)
        {
            var rnd = new System.Random((int)(s.x * 13));
            float R() => (float)rnd.NextDouble();
            bool park = s.x > 20f;
            int n = (int)(s.x * s.z * 2.6f);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = V3((R() - 0.5f) * (s.x - 0.3f), s.y, (R() - 0.5f) * (s.z - 0.3f));
                if (park && (Mathf.Abs(p.x) < 1.7f || Mathf.Abs(p.z) < 1.7f)) continue; // дорожки
                Color32 c = MeshKit.Mix(H(0x6A8A40), H(0x8FA353), R());
                float h = 0.11f + R() * 0.13f, a = R() * 360f;
                for (int b = 0; b < 3; b++)
                {
                    Quaternion q = Quaternion.Euler(R() * 26f - 13f, a + b * 60f, R() * 26f - 13f);
                    Vector3 x = q * Vector3.right * 0.035f, y = q * Vector3.up * h;
                    k.Brush(c, M.Leaf, 0.2f, 0.25f, R());
                    int v = k.Vert(p - x - y * 0.2f, Vector3.up, V2(-1, -1), 0.7f);
                    k.Vert(p + x - y * 0.2f, Vector3.up, V2(1, -1), 0.7f);
                    k.Vert(p + x + y, Vector3.up, V2(1, 1)); k.Vert(p - x + y, Vector3.up, V2(-1, 1));
                    k.Tri(v, v + 1, v + 2); k.Tri(v, v + 2, v + 3);
                }
            }
            // цветы пятнами
            int[] fl = { 0xF4F1E6, 0xF1C93B, 0xD9628A, 0xB57BD0 };
            for (int g = 0; g < (park ? 16 : 3); g++)
            {
                Vector3 c = V3((R() - 0.5f) * (s.x - 2f), s.y, (R() - 0.5f) * (s.z - 2f));
                if (park && (Mathf.Abs(c.x) < 2.6f || Mathf.Abs(c.z) < 2.6f)) continue;
                k.Leaves(c + Vector3.up * 0.15f, V3(0.6f, 0.05f, 0.6f), 46, 0.038f, H(fl[g % fl.Length]), rnd, 0.2f);
            }
        }

        public static void RoadMarkings(MeshKit k)
        {
            int lines = CityGenerator.Blocks + 1;
            float half = CityGenerator.HalfExtent + CityGenerator.Margin, st = CityGenerator.Street;
            Color32 white = H(0xDAD8CF);
            void Mark(float x, float z, float sx, float sz)
            {
                k.Quad(V3(x, 0.012f, z), Vector3.right * sx * 0.5f, Vector3.forward * sz * 0.5f, Vector3.up);
            }
            k.Brush(white, M.Asphalt, 0.3f);
            bool Near(float t)
            {
                for (int q = 0; q < lines; q++) if (Mathf.Abs(t - CityGenerator.Line(q)) < st * 0.5f + 4.6f) return true;
                return false;
            }
            for (int i = 0; i < lines; i++)
            {
                float c = CityGenerator.Line(i);
                for (float t = -half; t < half; t += 5f)
                {
                    if (Near(t + 1.25f)) continue;
                    Mark(c, t + 1.25f, 0.16f, 2.5f); Mark(t + 1.25f, c, 2.5f, 0.16f);
                }
            }
            for (int x = 0; x < lines; x++)
                for (int z = 0; z < lines; z++)
                {
                    float nx = CityGenerator.Line(x), nz = CityGenerator.Line(z), off = st * 0.5f + 1.7f;
                    for (int s = -5; s <= 5; s++)
                    {
                        float o = s * 1.05f;
                        Mark(nx + o, nz + off, 0.52f, 2.7f); Mark(nx + o, nz - off, 0.52f, 2.7f);
                        Mark(nx + off, nz + o, 2.7f, 0.52f); Mark(nx - off, nz + o, 2.7f, 0.52f);
                    }
                    foreach (int s in new[] { -1, 1 })
                    {
                        Mark(nx + s * 3f, nz + s * (off + 2.2f), 5.6f, 0.3f); Mark(nx + s * (off + 2.2f), nz - s * 3f, 0.3f, 5.6f);
                    }
                    // люк
                    k.Brush(H(0x55585A), M.Metal, 0.45f);
                    k.Cyl(V3(nx + 2.1f, 0f, nz - 1.4f), 0.42f, 0.018f, 20);
                    k.Brush(white, M.Asphalt, 0.3f);
                }
        }

        // ------------------------------------------------------------------ растения
        public static void Tree(MeshKit k, float s, int variant, int seed)
        {
            var rnd = new System.Random(seed * 71 + 5);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int[] greens = { 0x5F8B3C, 0x6E9A44, 0x55803F, 0x7DA048 };
            Color32 leaf = variant == 1 ? H(new[] { 0xD9A03A, 0xE59AAE }[seed % 2]) : H(greens[seed % greens.Length]);
            Color32 bark = H(0x6E5644);
            k.Brush(bark, M.Plain, 0.15f);
            Vector3 lean = V3(R(-0.18f, 0.18f), 0, R(-0.18f, 0.18f)) * s;
            Vector3 fork = V3(0, 1.75f * s, 0) + lean;
            k.Tube(new[] { V3(0, -0.05f, 0), V3(0, 0.12f * s, 0), V3(0, 0.5f * s, 0) + lean * 0.2f, V3(0, 1.1f * s, 0) + lean * 0.6f, fork, fork + V3(0, 1.0f * s, 0) }, 0.23f * s, 9, 0.09f * s);
            for (int i = 0; i < 5; i++) // корневые наплывы
            {
                float a = i * 72f + R(0, 30f);
                k.Tube(new[] { V3(0, 0.38f * s, 0), Quaternion.Euler(0, a, 0) * V3(0.20f * s, 0.10f * s, 0), Quaternion.Euler(0, a, 0) * V3(0.40f * s, -0.04f, 0) }, 0.10f * s, 6, 0.03f * s);
            }
            int n = 6;
            var blobs = new List<Vector4>();
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 360f + R(-20, 20);
                Vector3 e = fork + Quaternion.Euler(0, a, 0) * V3(R(0.75f, 1.05f) * s, R(0.75f, 1.35f) * s, 0);
                k.Brush(bark, M.Plain, 0.15f);
                k.Tube(new[] { fork - Vector3.up * 0.1f * s, Vector3.Lerp(fork, e, 0.5f) + Vector3.up * 0.1f * s, e }, 0.085f * s, 6, 0.03f * s);
                blobs.Add(new Vector4(e.x, e.y + 0.1f * s, e.z, R(0.78f, 1.0f) * s));
            }
            blobs.Add(new Vector4(fork.x, fork.y + 1.9f * s, fork.z, 1.05f * s));
            blobs.Add(new Vector4(fork.x + R(-0.3f, 0.3f), fork.y + 1.2f * s, fork.z, 1.15f * s));
            foreach (var b in blobs)
            {
                Vector3 c = b;
                k.Brush(MeshKit.Mul(leaf, 0.66f), M.Leaf, 0.1f, 0.6f, 0.3f);
                int v0 = k.V.Count;
                k.Ellipsoid(c, V3(b.w * 0.72f, b.w * 0.62f, b.w * 0.72f), 12, 8);
                for (int v = v0; v < k.V.Count; v++) k.UV[v] = Vector2.zero; // сплошная сердцевина без вырезов
                k.Leaves(c, V3(b.w, b.w * 0.86f, b.w), 400, 0.15f * s, leaf, rnd, 1f);
            }
        }

        public static void Bush(MeshKit k, Vector3 s, int seed)
        {
            var rnd = new System.Random(seed);
            Color32 leaf = MeshKit.Mix(H(0x55803A), H(0x7A9C48), (float)rnd.NextDouble());
            k.Brush(MeshKit.Mul(leaf, 0.66f), M.Leaf, 0.1f, 0.2f, 0.3f);
            int v0 = k.V.Count;
            k.Ellipsoid(V3(0, 0.42f * s.y, 0), V3(0.68f * s.x, 0.46f * s.y, 0.68f * s.z), 12, 8);
            for (int v = v0; v < k.V.Count; v++) k.UV[v] = Vector2.zero;
            k.Leaves(V3(0, 0.5f * s.y, 0), V3(0.82f * s.x, 0.55f * s.y, 0.82f * s.z), 480, 0.095f, leaf, rnd, 0.4f);
            if (seed % 2 == 0) k.Leaves(V3(0, 0.62f * s.y, 0), V3(0.84f * s.x, 0.5f * s.y, 0.84f * s.z), 40, 0.075f, H(seed % 4 == 0 ? 0xF2E9EE : 0xD8557C), rnd, 0.4f);
        }

        public static void Planter(MeshKit k, int seed)
        {
            var rnd = new System.Random(seed);
            k.Brush(H(0xA79E90), M.Plaster, 0.15f);
            k.RBox(V3(0, 0.28f, 0), V3(1.7f, 0.56f, 0.6f), 0.04f, null, V2(1.04f, 1.06f));
            k.RBox(V3(0, 0.54f, 0), V3(1.86f, 0.09f, 0.74f), 0.03f);
            k.Brush(H(0x4A382B), M.Plain, 0.05f);
            k.Quad(V3(0, 0.59f, 0), Vector3.right * 0.85f, Vector3.forward * 0.28f, Vector3.up);
            k.Leaves(V3(0, 0.76f, 0), V3(0.82f, 0.26f, 0.32f), 200, 0.11f, H(0x628F40), rnd, 0.4f);
            int[] fl = { 0xE2475C, 0xF3C63D, 0xF1ECF2, 0xB565CC };
            k.Leaves(V3(0, 0.88f, 0), V3(0.8f, 0.2f, 0.32f), 90, 0.065f, H(fl[seed % 4]), rnd, 0.4f);
        }

        // ------------------------------------------------------------------ уличная мебель
        public static void Bench(MeshKit k)
        {
            k.Brush(WoodC, M.Wood, 0.3f, 0f);
            for (int i = 0; i < 4; i++) k.RBox(V3(0, 0.46f, -0.17f + i * 0.125f), V3(1.8f, 0.045f, 0.10f), 0.015f);
            for (int i = 0; i < 3; i++) k.RBox(V3(0, 0.62f + i * 0.135f, -0.245f - i * 0.03f), V3(1.8f, 0.105f, 0.04f), 0.015f, Quaternion.Euler(-12, 0, 0));
            k.Brush(Iron, M.Plain, 0.45f);
            foreach (float x in new[] { -0.72f, 0f, 0.72f })
            {
                k.Tube(new[] { V3(x, 0.02f, 0.24f), V3(x, 0.25f, 0.18f), V3(x, 0.42f, 0.2f), V3(x, 0.43f, -0.2f), V3(x, 0.7f, -0.275f), V3(x, 0.95f, -0.335f) }, 0.024f, 6);
                k.Tube(new[] { V3(x, 0.42f, -0.18f), V3(x, 0.2f, -0.2f), V3(x, 0.02f, -0.27f) }, 0.024f, 6);
            }
            foreach (float x in new[] { -0.8f, 0.8f })
                k.Tube(new[] { V3(x, 0.44f, 0.2f), V3(x, 0.62f, 0.22f), V3(x, 0.68f, 0.12f), V3(x, 0.68f, -0.22f) }, 0.022f, 6);
        }

        public static void Lamp(MeshKit k)
        {
            k.Brush(Iron, M.Plain, 0.5f);
            k.Lathe(Vector3.zero, new[] { V2(0, 0), V2(0.2f, 0), V2(0.2f, 0), V2(0.2f, 0.12f), V2(0.2f, 0.12f), V2(0.14f, 0.18f), V2(0.13f, 0.5f), V2(0.09f, 0.62f), V2(0.11f, 0.68f), V2(0.065f, 0.76f), V2(0.05f, 3.6f), V2(0.08f, 3.66f), V2(0.045f, 3.74f), V2(0.035f, 4.2f), V2(0, 4.25f) }, 14);
            for (int s = 0; s < 2; s++)
            {
                float z = s == 0 ? 0.62f : -0.62f;
                k.Brush(Iron, M.Plain, 0.5f);
                k.Tube(new[] { V3(0, 3.75f, 0), V3(0, 4.02f, z * 0.35f), V3(0, 4.12f, z * 0.75f), V3(0, 4.02f, z) }, 0.028f, 7);
                k.Tube(new[] { V3(0, 3.55f, 0), V3(0, 3.72f, z * 0.32f), V3(0, 3.98f, z * 0.45f) }, 0.018f, 6);
                k.Lathe(V3(0, 3.92f, z), new[] { V2(0, 0.14f), V2(0.05f, 0.12f), V2(0.09f, 0.06f), V2(0.24f, -0.02f), V2(0.24f, -0.05f), V2(0.19f, -0.05f) }, 14);
                k.Brush(H(0xFFEBC2), M.Glow, 0.7f, 1.05f);
                k.Ellipsoid(V3(0, 3.76f, z), V3(0.16f, 0.17f, 0.16f), 16, 10);
            }
        }

        public static void Bin(MeshKit k, Color32 c)
        {
            k.Brush(Iron, M.Plain, 0.4f);
            k.Cyl(Vector3.zero, 0.27f, 0.08f, 18);
            k.Brush(c, M.Plain, 0.45f);
            k.Cyl(V3(0, 0.07f, 0), 0.27f, 0.74f, 18, 0.31f);
            k.Brush(MeshKit.Mul(c, 0.72f), M.Plain, 0.45f);
            for (int i = 0; i < 18; i++)
            {
                Quaternion q = Quaternion.Euler(0, i * 20f, 0);
                k.Box(q * V3(0, 0.44f, 0.297f), V3(0.035f, 0.66f, 0.02f), q * Quaternion.Euler(3f, 0, 0));
            }
            k.Brush(Steel, M.Metal, 0.6f);
            k.Lathe(V3(0, 0.80f, 0), new[] { V2(0.30f, 0), V2(0.335f, 0.01f), V2(0.335f, 0.06f), V2(0.30f, 0.12f), V2(0.18f, 0.17f), V2(0.14f, 0.17f), V2(0.14f, 0.17f), V2(0.12f, 0.08f) }, 20);
            k.Brush(H(0x16181A), M.Plain, 0.1f);
            k.Cyl(V3(0, 0.86f, 0), 0.13f, 0.03f, 14);
        }

        public static void CafeTable(MeshKit k)
        {
            k.Brush(Iron, M.Plain, 0.5f);
            k.Lathe(Vector3.zero, new[] { V2(0, 0), V2(0.26f, 0), V2(0.26f, 0.02f), V2(0.08f, 0.06f), V2(0.035f, 0.12f), V2(0.03f, 0.70f), V2(0.12f, 0.74f), V2(0, 0.74f) }, 14);
            k.Brush(H(0xEDE7DA), M.Plain, 0.6f);
            k.Cyl(V3(0, 0.75f, 0), 0.6f, 0.045f, 28);
            k.Brush(H(0xB88A55), M.Metal, 0.6f);
            k.Lathe(V3(0, 0.75f, 0), new[] { V2(0.602f, 0.005f), V2(0.612f, 0.022f), V2(0.602f, 0.04f) }, 28);
            // стулья (без столкновений, как и раньше стол был единственным препятствием)
            for (int i = 0; i < 2; i++)
            {
                k.X = Matrix4x4.TRS(V3(0, 0, 0), Quaternion.Euler(0, 40 + i * 180, 0), Vector3.one) * Matrix4x4.Translate(V3(0, 0, -0.88f));
                k.Brush(Iron, M.Plain, 0.5f);
                foreach (float x in new[] { -0.19f, 0.19f })
                {
                    k.Tube(new[] { V3(x, 0, 0.2f), V3(x * 0.95f, 0.45f, 0.17f) }, 0.013f, 5);
                    k.Tube(new[] { V3(x, 0, -0.22f), V3(x * 0.95f, 0.45f, -0.18f), V3(x, 0.68f, -0.23f), V3(x * 0.7f, 0.86f, -0.27f), V3(0, 0.9f, -0.28f) }, 0.013f, 5);
                }
                k.Brush(H(0xC08A52), M.Wood, 0.3f, 0.5f);
                k.Cyl(V3(0, 0.44f, 0), 0.215f, 0.03f, 18);
                k.RBox(V3(0, 0.72f, -0.235f), V3(0.33f, 0.1f, 0.02f), 0.008f, Quaternion.Euler(-10, 0, 0));
                k.Reset();
            }
        }

        public static void Umbrella(MeshKit k, Color32 c)
        {
            k.Brush(H(0xC9B79A), M.Wood, 0.3f, 0f);
            k.Cyl(V3(0, 0.8f, 0), 0.028f, 1.95f, 8);
            k.Ellipsoid(V3(0, 2.77f, 0), Vector3.one * 0.05f, 10, 8);
            const int n = 8, m = 6;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                k.Brush(i % 2 == 0 ? c : H(0xF3EEE2), M.Fabric, 0.12f, 0.15f);
                var rows = new List<Vector3[]>();
                for (int j = 0; j <= m; j++)
                {
                    float t = j / (float)m, r = 1.55f * Mathf.Max(0.01f, t), y = 2.74f - 0.52f * Mathf.Pow(t, 1.45f);
                    var row = new Vector3[5];
                    for (int q = 0; q <= 4; q++)
                    {
                        float u = q / 4f, sag = Mathf.Sin(u * Mathf.PI) * t;
                        Vector3 p = Vector3.Lerp(V3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), V3(Mathf.Cos(a1), 0, Mathf.Sin(a1)), u) * r * (1f - 0.03f * sag);
                        row[q] = p + Vector3.up * (y - 0.045f * sag);
                    }
                    rows.Add(row);
                }
                var val = new Vector3[5];
                for (int q = 0; q <= 4; q++) val[q] = rows[m][q] * 1.004f + Vector3.up * (-0.012f * 1f - 0.15f - 0.04f * Mathf.Sin(q / 4f * Mathf.PI));
                k.Loft(rows, null, null, false);
                k.Loft(new List<Vector3[]> { rows[m], val }, null, null, false);
                k.Brush(H(0xB9A888), M.Plain, 0.3f);
                k.Tube(new[] { V3(0, 2.05f, 0), V3(Mathf.Cos(a0) * 0.8f, 2.48f, Mathf.Sin(a0) * 0.8f) }, 0.010f, 4);
            }
        }

        public static void Hydrant(MeshKit k)
        {
            k.Brush(H(0xC23A2C), M.Paint, 0.6f);
            k.Lathe(Vector3.zero, new[] { V2(0, 0), V2(0.19f, 0), V2(0.19f, 0.05f), V2(0.14f, 0.07f), V2(0.13f, 0.45f), V2(0.17f, 0.47f), V2(0.17f, 0.51f), V2(0.14f, 0.53f), V2(0.12f, 0.62f), V2(0.05f, 0.67f), V2(0.045f, 0.73f), V2(0, 0.73f) }, 16);
            foreach (int s in new[] { -1, 1 }) k.Cyl(V3(0, 0.36f, 0), 0.07f, 0.23f, 12, -1, 0.012f, Quaternion.Euler(0, 0, 90 * s));
            k.Cyl(V3(0, 0.34f, 0), 0.085f, 0.21f, 12, -1, 0.012f, Quaternion.Euler(90, 0, 0));
        }

        public static void Crate(MeshKit k)
        {
            k.Brush(H(0x6A4A30), M.Wood, 0.15f, 0f);
            k.Box(V3(0, 0.3f, 0), V3(0.53f, 0.55f, 0.53f));
            k.Brush(H(0xB98B58), M.Wood, 0.2f, 0f);
            for (int s = 0; s < 4; s++)
            {
                Quaternion q = Quaternion.Euler(0, s * 90, 0);
                for (int i = 0; i < 4; i++) k.RBox(q * V3(0, 0.085f + i * 0.143f, 0.283f), V3(0.56f, 0.115f, 0.022f), 0.006f, q);
                k.RBox(q * V3(0.267f, 0.3f, 0.267f), V3(0.06f, 0.6f, 0.06f), 0.008f, q);
            }
            // яблоки сверху
            var rnd = new System.Random(3);
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 4; z++)
                {
                    k.Brush(H(new[] { 0xC43B2E, 0xD8A13A, 0x9DB04A }[rnd.Next(3)]), M.Plain, 0.55f);
                    k.Ellipsoid(V3(-0.18f + x * 0.12f, 0.565f, -0.18f + z * 0.12f), V3(0.063f, 0.055f, 0.063f), 8, 6);
                }
        }

        public static void Cup(MeshKit k, Color32 c)
        {
            k.Brush(H(0xF4EFE4), M.Plain, 0.35f);
            k.Lathe(Vector3.zero, new[] { V2(0, 0), V2(0.055f, 0), V2(0.055f, 0), V2(0.08f, 0.185f) }, 16);
            k.Brush(c, M.Plain, 0.2f);
            k.Lathe(Vector3.zero, new[] { V2(0.066f, 0.06f), V2(0.079f, 0.14f) }, 16);
            k.Brush(H(0x3A2A22), M.Plain, 0.45f);
            k.Lathe(V3(0, 0.18f, 0), new[] { V2(0.084f, 0), V2(0.086f, 0.012f), V2(0.074f, 0.018f), V2(0.07f, 0.03f), V2(0, 0.03f) }, 16);
        }

        public static void Kiosk(MeshKit k, Color32 c, Color32 c2)
        {
            k.Brush(H(0x4B4F52), M.Plain, 0.3f); k.RBox(V3(0, 0.12f, 0), V3(3.06f, 0.24f, 2.46f), 0.03f);
            k.Brush(c, M.Paint, 0.5f);
            k.RBox(V3(0, 0.68f, 0), V3(3f, 0.92f, 2.4f), 0.06f);
            k.RBox(V3(0, 1.75f, -0.5f), V3(3f, 1.4f, 1.4f), 0.05f);
            k.RBox(V3(0, 2.42f, 0), V3(3.1f, 0.26f, 2.5f), 0.08f);
            foreach (int s in new[] { -1, 1 }) k.RBox(V3(1.42f * s, 1.75f, 0.7f), V3(0.16f, 1.4f, 1.0f), 0.04f);
            k.Brush(H(0xF2ECDD), M.Plain, 0.4f); k.RBox(V3(0, 0.72f, 0.01f), V3(3.02f, 0.18f, 2.41f), 0.02f);
            // внутри: стенка, полка с бутылками, гриль
            k.Brush(H(0xE9DDC0), M.Plain, 0.3f); k.Quad(V3(0, 1.75f, 0.21f), Vector3.right * 1.34f, Vector3.up * 0.62f, Vector3.forward);
            k.Brush(WoodD, M.Plain, 0.2f); k.Box(V3(0, 1.72f, 0.33f), V3(2.5f, 0.04f, 0.22f), null, true);
            int[] bt = { 0xC0392B, 0xE1B12C, 0x4C8C4A, 0xE8E0D0 };
            for (int i = 0; i < 9; i++) { k.Brush(H(bt[i % 4]), M.Plain, 0.6f); k.Lathe(V3(-1.08f + i * 0.27f, 1.74f, 0.33f), new[] { V2(0, 0), V2(0.05f, 0), V2(0.05f, 0.16f), V2(0.018f, 0.22f), V2(0.018f, 0.27f), V2(0, 0.28f) }, 8); }
            k.Brush(Steel, M.Metal, 0.7f); k.RBox(V3(0, 1.10f, 0.98f), V3(2.9f, 0.07f, 0.95f), 0.02f);
            // меню-доска
            k.Brush(H(0x26302C), M.Plain, 0.2f); k.RBox(V3(-1.51f, 1.7f, 0.0f), V3(0.04f, 0.9f, 1.1f), 0.01f);
            k.Brush(H(0xE8E3D3), M.Plain, 0.1f); for (int i = 0; i < 5; i++) k.Box(V3(-1.535f, 1.98f - i * 0.14f, 0.05f * (i % 2)), V3(0.01f, 0.035f, 0.75f - 0.12f * (i % 3)));
            k.X = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 180, 0), Vector3.one);
            ArtBuildings.Awning(k, V3(0, 2.52f, -1.24f), 3.05f, 0.95f, 0.42f, c2, H(0xF4EFE2));
            k.Reset();
            // хот-дог на крыше
            k.X = Matrix4x4.TRS(V3(0, 2.92f, 0.2f), Quaternion.Euler(0, 90, 0), Vector3.one * 3.1f);
            HotDog(k); k.Reset();
        }

        public static void Stall(MeshKit k, Color32 c, int seed)
        {
            k.Brush(H(0xA87B4C), M.Wood, 0.2f, 0.8f);
            k.RBox(V3(0, 0.43f, 0), V3(2.36f, 0.86f, 1.06f), 0.02f);
            k.Brush(H(0xC79A65), M.Wood, 0.25f, 0.5f); k.RBox(V3(0, 0.88f, 0), V3(2.5f, 0.07f, 1.2f), 0.02f);
            k.Brush(WoodD, M.Wood, 0.2f, 0f);
            for (int i = 0; i < 4; i++) k.RBox(V3(i % 2 == 0 ? -1.15f : 1.15f, 1.25f, i < 2 ? -0.52f : 0.52f), V3(0.08f, 2.5f + (i < 2 ? 0.35f : 0f), 0.08f), 0.012f);
            int n = 6; float sw = 2.7f / n;
            for (int i = 0; i < n; i++)
            {
                k.Brush(i % 2 == 0 ? c : H(0xF3EEE2), M.Fabric, 0.12f, 0.1f);
                var rows = new List<Vector3[]>();
                for (int j = 0; j <= 6; j++)
                {
                    float t = j / 6f, z = Mathf.Lerp(-0.75f, 0.95f, t), y = Mathf.Lerp(2.82f, 2.36f, t) - 0.07f * Mathf.Sin(t * Mathf.PI);
                    rows.Add(new[] { V3(-1.35f + sw * i, y, z), V3(-1.35f + sw * (i + 1), y, z) });
                }
                k.Loft(rows, null, null, false);
                var f = new Vector3[7];
                f[0] = rows[6][0]; f[6] = rows[6][1];
                for (int q = 1; q < 6; q++) f[q] = V3(-1.35f + sw * i + sw * (q - 1) / 4f, 2.22f - 0.07f * Mathf.Sin((q - 1) / 4f * Mathf.PI), 0.955f);
                k.Poly(f, Vector3.forward);
            }
            // лотки с фруктами по краям прилавка: центр остаётся свободным для добычи
            var rnd = new System.Random(seed);
            foreach (float x in new[] { -1.0f, 0.05f, 1.05f })
            {
                k.Brush(H(0x8D6540), M.Wood, 0.2f, 0f); k.RBox(V3(x, 0.96f, -0.36f), V3(0.42f, 0.1f, 0.36f), 0.01f);
                Color32 fr = H(new[] { 0xD0452F, 0xE59A2E, 0x8FAE43, 0xE8C83D, 0x7A3B6E }[rnd.Next(5)]);
                for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++)
                    { k.Brush(MeshKit.Mul(fr, 0.85f + 0.25f * (float)rnd.NextDouble()), M.Plain, 0.5f); k.Ellipsoid(V3(x - 0.12f + a * 0.12f, 1.03f, -0.47f + b * 0.11f), V3(0.062f, 0.058f, 0.06f), 8, 6); }
            }
        }

        public static void Statue(MeshKit k)
        {
            k.Brush(H(0xA9A296), M.Stone, 0.25f);
            k.RBox(V3(0, 0.16f, 0), V3(3.2f, 0.32f, 3.2f), 0.05f); k.RBox(V3(0, 0.42f, 0), V3(2.7f, 0.22f, 2.7f), 0.05f);
            k.Brush(H(0xBDB5A6), M.Plaster, 0.3f);
            k.RBox(V3(0, 1.35f, 0), V3(1.9f, 1.75f, 1.9f), 0.05f, null, V2(0.92f, 0.92f));
            k.RBox(V3(0, 0.62f, 0), V3(2.2f, 0.22f, 2.2f), 0.06f); k.RBox(V3(0, 2.33f, 0), V3(2.2f, 0.26f, 2.2f), 0.08f);
            k.Brush(H(0xB08D45), M.Metal, 0.6f); k.RBox(V3(0, 1.4f, 0.93f), V3(1.1f, 0.6f, 0.05f), 0.02f);
            // бронзовая фигура с патиной
            Color32 br = H(0x5C8878);
            k.Brush(br, M.Metal, 0.42f);
            Vector3 o = V3(0, 2.46f, 0);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(new[] { o + V3(0.21f * s, 1.65f, 0), o + V3(0.23f * s, 0.9f, 0.05f * s), o + V3(0.24f * s, 0.08f, 0.04f * s) }, 0.19f, 12, 0.13f);
                k.RBox(o + V3(0.25f * s, 0.07f, 0.13f + 0.04f * s), V3(0.24f, 0.15f, 0.5f), 0.06f);
            }
            var rings = new List<Vector3[]>();
            float[,] pr = { { 0.75f, 0.50f, 0.36f }, { 1.2f, 0.44f, 0.32f }, { 1.62f, 0.40f, 0.29f }, { 2.1f, 0.44f, 0.30f }, { 2.5f, 0.50f, 0.29f }, { 2.72f, 0.42f, 0.24f }, { 2.84f, 0.17f, 0.15f }, { 2.98f, 0.13f, 0.13f } };
            for (int j = 0; j < 8; j++) rings.Add(Oval(o + V3(0, pr[j, 0], 0), pr[j, 1], pr[j, 2], 20));
            k.Loft(rings);
            k.Ellipsoid(o + V3(0, 3.18f, 0.02f), V3(0.21f, 0.27f, 0.24f), 16, 12);
            k.Ellipsoid(o + V3(0, 3.13f, 0.25f), V3(0.045f, 0.06f, 0.06f), 8, 6);
            k.Lathe(o + V3(0, 3.32f, 0), new[] { V2(0.36f, 0), V2(0.36f, 0.03f), V2(0.21f, 0.05f), V2(0.20f, 0.32f), V2(0, 0.34f) }, 18);
            k.Tube(new[] { o + V3(0.44f, 2.58f, 0), o + V3(0.72f, 2.85f, 0.18f), o + V3(0.80f, 3.45f, 0.45f) }, 0.13f, 10, 0.08f);
            k.Ellipsoid(o + V3(0.81f, 3.55f, 0.49f), V3(0.09f, 0.12f, 0.08f), 10, 8);
            k.Tube(new[] { o + V3(-0.44f, 2.58f, 0), o + V3(-0.66f, 2.0f, 0.02f), o + V3(-0.44f, 1.62f, 0.26f) }, 0.13f, 10, 0.085f);
            // следы голубей
            k.Brush(H(0xEDEBE2), M.Plain, 0.4f);
            k.Ellipsoid(o + V3(0.08f, 3.66f, 0.05f), V3(0.09f, 0.02f, 0.07f), 8, 4); k.Ellipsoid(o + V3(-0.3f, 2.66f, 0.06f), V3(0.09f, 0.03f, 0.1f), 8, 4);
        }

        static Vector3[] Oval(Vector3 c, float rx, float rz, int n)
        {
            var r = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float a = (i % n) / (float)n * Mathf.PI * 2f; r[i] = c + V3(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz); }
            return r;
        }

        /// <summary>Кормушка — база птиц и зона эвакуации.</summary>
        public static void Feeder(MeshKit k)
        {
            k.Brush(H(0x7A5236), M.Wood, 0.2f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 2.2f, z = (i < 2 ? -1 : 1) * 2.2f;
                k.RBox(V3(x, 2.4f, z), V3(0.3f, 4.8f, 0.3f), 0.04f);
                foreach (int s in new[] { 0, 1 })
                {
                    Vector3 d = s == 0 ? V3(-Mathf.Sign(x), 0, 0) : V3(0, 0, -Mathf.Sign(z));
                    k.Tube(new[] { V3(x, 1.25f, z), V3(x, 2.05f, z) + d * 0.8f }, 0.07f, 6);
                    k.Tube(new[] { V3(x, 3.95f, z), V3(x, 4.65f, z) + d * 0.7f }, 0.07f, 6);
                }
                k.Brush(H(0x9B948A), M.Plaster, 0.2f); k.RBox(V3(x, 0.1f, z), V3(0.55f, 0.26f, 0.55f), 0.04f);
                k.Brush(H(0x7A5236), M.Wood, 0.2f, 0f);
            }
            k.Brush(H(0xB98A57), M.Wood, 0.25f, 0f);
            for (int i = 0; i < 13; i++) k.RBox(V3(-2.4f + i * 0.4f, 2.27f, 0), V3(0.385f, 0.16f, 5.2f), 0.02f);
            k.Brush(H(0x8E633E), M.Wood, 0.2f, 0f);
            foreach (int s in new[] { -1, 1 })
            {
                k.RBox(V3(0, 2.12f, 1.9f * s), V3(5.1f, 0.16f, 0.2f), 0.02f);
                k.RBox(V3(0, 2.48f, 2.55f * s), V3(5.3f, 0.3f, 0.12f), 0.03f); k.RBox(V3(2.55f * s, 2.48f, 0), V3(0.12f, 0.3f, 5.0f), 0.03f);
            }
            // крыша: дранка в четыре ряда на скат
            for (int s = -1; s <= 1; s += 2)
            {
                float ang = -26.6f * s;
                Quaternion q = Quaternion.Euler(0, 0, ang);
                for (int i = 0; i < 6; i++)
                {
                    float t = (i + 0.5f) / 6f;
                    Vector3 c = V3(Mathf.Lerp(3.2f, 0.05f, t) * s, Mathf.Lerp(4.72f, 6.3f, t) + 0.02f, 0);
                    k.Brush(MeshKit.Mul(H(0xB3472F), i % 2 == 0 ? 1f : 0.93f), M.Tiles, 0.2f);
                    k.RBox(c, V3(0.70f, 0.07f, 6.4f), 0.02f, q * Quaternion.Euler(0, 0, 3.5f * s));
                }
                k.Brush(H(0xEADFC6), M.Plain, 0.25f);
                foreach (int z in new[] { -1, 1 }) k.RBox(V3(1.62f * s, 5.47f, 3.2f * z), V3(3.62f, 0.26f, 0.08f), 0.02f, q);
            }
            k.Brush(H(0x8E3524), M.Plain, 0.25f); k.Tube(new[] { V3(0, 6.36f, -3.25f), V3(0, 6.36f, 3.25f) }, 0.12f, 8);
            // фронтоны с окошком-сердечком (круглым)
            foreach (int z in new[] { -1, 1 })
            {
                k.Brush(H(0xC49A66), M.Wood, 0.2f, 1f);
                k.Poly(new[] { V3(-2.45f, 4.85f, 2.2f * z), V3(0, 6.15f, 2.2f * z), V3(2.45f, 4.85f, 2.2f * z) }, V3(0, 0, z));
                k.Brush(H(0x3B2A1E), M.Plain, 0.1f); k.Cyl(V3(0, 5.35f, 2.19f * z), 0.3f, 0.03f, 18, -1, 0.005f, Quaternion.Euler(90 * z, 0, 0));
                k.Brush(H(0xEADFC6), M.Plain, 0.25f); k.RBox(V3(0, 4.83f, 2.2f * z), V3(4.7f, 0.14f, 0.12f), 0.02f);
            }
            // горка зерна
            var rnd = new System.Random(7);
            k.Brush(H(0xD0A55C), M.Plain, 0.2f);
            k.Ellipsoid(V3(0, 2.36f, 0), V3(1.3f, 0.34f, 1.3f), 22, 10);
            for (int i = 0; i < 260; i++)
            {
                float a = (float)rnd.NextDouble() * 6.283f, r = Mathf.Sqrt((float)rnd.NextDouble()) * 1.5f;
                float y = r < 1.28f ? 0.34f * Mathf.Sqrt(1 - r * r / 1.69f) : 0f;
                k.Brush(H(new[] { 0xE8C987, 0x4B3A2A, 0xC98A3A, 0xF0E2BC }[rnd.Next(4)]), M.Plain, 0.35f);
                k.Ellipsoid(V3(Mathf.Cos(a) * r, 2.37f + y, Mathf.Sin(a) * r), V3(0.045f, 0.022f, 0.028f), 5, 4, Quaternion.Euler(0, a * 57f * 3f, 0));
            }
            // табличка со стрелкой-чайкой
            k.Brush(H(0x7A5236), M.Wood, 0.2f, 0f); k.RBox(V3(0, 0.9f, 3.0f), V3(0.13f, 1.8f, 0.13f), 0.02f);
            k.Brush(H(0xE9BE4A), M.Wood, 0.3f, 0.6f); k.RBox(V3(0, 1.68f, 3.09f), V3(1.6f, 0.6f, 0.08f), 0.03f);
            k.Brush(H(0xFAF7EE), M.Plain, 0.2f);
            foreach (int s in new[] { -1, 1 }) k.Tube(new[] { V3(0, 1.62f, 3.145f), V3(0.2f * s, 1.80f, 3.145f), V3(0.46f * s, 1.70f, 3.145f) }, 0.035f, 6, 0.01f);
        }

        // ------------------------------------------------------------------ еда
        static void HotDog(MeshKit k)
        {
            foreach (int s in new[] { -1, 1 })
            {
                k.Brush(H(0xD79A4E), M.Plain, 0.3f);
                k.Ellipsoid(V3(0.05f * s, -0.01f, 0), V3(0.065f, 0.065f, 0.29f), 14, 10, null, u => MeshKit.Mix(H(0xC5813A), H(0xF0D3A0), Mathf.Clamp01(-u.x * s * 0.8f + 0.1f)));
            }
            k.Brush(H(0xA83E28), M.Plain, 0.65f); k.Ellipsoid(V3(0, 0.045f, 0), V3(0.048f, 0.048f, 0.335f), 12, 12);
            k.Brush(H(0xF2C230), M.Plain, 0.6f);
            var z = new List<Vector3>();
            for (int i = 0; i <= 26; i++) z.Add(V3(Mathf.Sin(i * 1.15f) * 0.026f, 0.094f - Mathf.Pow(i / 13f - 1f, 4) * 0.02f, -0.25f + i * 0.0192f));
            k.Tube(z, 0.0105f, 6);
        }

        /// <summary>variant: 0 багет, 1 бургер, 2 пицца, 3 рыба, 4 хот-дог, 5 пончик.</summary>
        public static void Food(MeshKit k, int variant)
        {
            var rnd = new System.Random(variant + 11);
            switch (variant)
            {
                case 0:
                    k.Brush(H(0xC98A41), M.Plain, 0.35f);
                    k.Ellipsoid(Vector3.zero, V3(0.085f, 0.072f, 0.43f), 16, 18, null, u => MeshKit.Mix(H(0xE0AE68), H(0xB8712E), Mathf.Clamp01(u.y + 0.3f)));
                    k.Brush(H(0xF3DDAE), M.Plain, 0.2f);
                    for (int i = -2; i <= 2; i++) k.Ellipsoid(V3(0, 0.060f - i * i * 0.004f, i * 0.135f), V3(0.018f, 0.018f, 0.068f), 8, 6, Quaternion.Euler(0, 38, 0));
                    break;
                case 1:
                    k.Brush(H(0xD08B3E), M.Plain, 0.4f);
                    k.Lathe(V3(0, -0.13f, 0), new[] { V2(0, 0), V2(0.17f, 0), V2(0.205f, 0.03f), V2(0.20f, 0.065f), V2(0, 0.065f) }, 22);
                    k.Brush(H(0x5A3420), M.Plain, 0.45f); k.Lathe(V3(0, -0.068f, 0), new[] { V2(0, 0), V2(0.2f, 0), V2(0.215f, 0.028f), V2(0.2f, 0.055f), V2(0, 0.055f) }, 22);
                    k.Brush(H(0xF5B731), M.Plain, 0.5f); k.RBox(V3(0, -0.006f, 0), V3(0.335f, 0.014f, 0.335f), 0.004f, Quaternion.Euler(0, 22, 0));
                    k.Brush(H(0xCB3E2C), M.Plain, 0.5f); k.Cyl(V3(0.02f, 0.002f, 0), 0.185f, 0.022f, 20);
                    k.Brush(H(0x7DB045), M.Fabric, 0.3f, 0f);
                    {
                        var a = new Vector3[41]; var b = new Vector3[41];
                        for (int i = 0; i <= 40; i++) { float t = i / 40f * Mathf.PI * 2f; a[i] = V3(Mathf.Cos(t) * 0.1f, 0.032f, Mathf.Sin(t) * 0.1f); b[i] = V3(Mathf.Cos(t) * 0.232f, 0.026f + 0.016f * Mathf.Sin(i * 2.4f), Mathf.Sin(t) * 0.232f); }
                        k.Loft(new List<Vector3[]> { a, b }, null, null, false);
                    }
                    k.Brush(H(0xD48E3C), M.Plain, 0.5f); k.Lathe(V3(0, 0.035f, 0), new[] { V2(0, 0), V2(0.2f, 0), V2(0.215f, 0.03f), V2(0.195f, 0.075f), V2(0.14f, 0.115f), V2(0.07f, 0.134f), V2(0, 0.138f) }, 22);
                    k.Brush(H(0xF6E8C4), M.Plain, 0.3f);
                    for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = 0.028f * Mathf.Sqrt(i); k.Ellipsoid(V3(Mathf.Cos(a) * r, 0.035f + 0.139f * Mathf.Sqrt(1 - r * r / 0.05f), Mathf.Sin(a) * r), V3(0.007f, 0.004f, 0.011f), 5, 4, Quaternion.Euler(0, a * 57f, 0)); }
                    break;
                case 2:
                {
                    k.Brush(H(0xD79C4C), M.Plain, 0.25f);
                    Vector3 a = V3(0, 0, 0.32f), l = V3(-0.21f, 0, -0.2f), r = V3(0.21f, 0, -0.2f), up = V3(0, 0.03f, 0);
                    k.Poly(new[] { a, r, l }, Vector3.down);
                    k.Poly(new[] { l, a, a + up, l + up }, V3(-0.92f, 0, 0.37f)); k.Poly(new[] { r, a, a + up, r + up }, V3(0.92f, 0, 0.37f));
                    k.Brush(H(0xF3C24A), M.Plain, 0.55f); k.Poly(new[] { a + up, r + up, l + up }, Vector3.up);
                    k.Brush(H(0xC97F36), M.Plain, 0.35f); k.Tube(new[] { V3(-0.225f, 0.025f, -0.2f), V3(-0.1f, 0.03f, -0.228f), V3(0.1f, 0.03f, -0.228f), V3(0.225f, 0.025f, -0.2f) }, 0.04f, 10);
                    k.Brush(H(0xB8352A), M.Plain, 0.5f);
                    foreach (var p in new[] { V3(0, 0.03f, 0.11f), V3(-0.08f, 0.03f, -0.07f), V3(0.09f, 0.03f, -0.10f) }) k.Cyl(p, 0.052f, 0.012f, 16);
                    k.Brush(H(0x5F9A3E), M.Plain, 0.4f);
                    foreach (var p in new[] { V3(0.03f, 0.036f, 0.0f), V3(-0.02f, 0.036f, -0.15f), V3(0.01f, 0.036f, 0.2f) }) k.Ellipsoid(p, V3(0.024f, 0.005f, 0.013f), 8, 4, Quaternion.Euler(0, p.z * 500, 0));
                    break;
                }
                case 3:
                {
                    var rings = new List<Vector3[]>();
                    float[,] q = { { 0.34f, 0.006f, 0.01f }, { 0.30f, 0.035f, 0.045f }, { 0.2f, 0.062f, 0.095f }, { 0.05f, 0.07f, 0.12f }, { -0.12f, 0.05f, 0.09f }, { -0.26f, 0.022f, 0.04f }, { -0.31f, 0.014f, 0.035f } };
                    var sp = new Vector4[7]; for (int i = 0; i < 7; i++) sp[i] = new Vector4(q[i, 0], q[i, 1], q[i, 2], 0);
                    for (int j = 0; j <= 20; j++)
                    {
                        Vector4 p = MeshKit.Spline(sp, j / 20f); var r = new Vector3[17];
                        for (int i = 0; i <= 16; i++) { float a = (i % 16) / 16f * Mathf.PI * 2f; r[i] = V3(Mathf.Sin(a) * p.y, Mathf.Cos(a) * p.z, p.x); }
                        rings.Add(r);
                    }
                    k.Brush(H(0x9FB4C0), M.Plumage, 0.75f, 0.8f);
                    k.Loft(rings, (j, i) => MeshKit.Mix(H(0xE9EEF0), H(0x4F6F86), Mathf.SmoothStep(0, 1, Mathf.Cos(i / 16f * Mathf.PI * 2f) * 0.8f + 0.35f)), (j, i) => new Vector2(i / 16f * 12f, j * 1.0f));
                    k.Brush(H(0x5C7B90), M.Fabric, 0.5f, 0f);
                    k.Poly(new[] { V3(0, 0, -0.28f), V3(0, 0.16f, -0.47f), V3(0, 0.02f, -0.41f) }, Vector3.right); k.Poly(new[] { V3(0, 0, -0.28f), V3(0, 0.02f, -0.41f), V3(0, -0.14f, -0.47f) }, Vector3.right);
                    k.Poly(new[] { V3(0, 0.11f, 0.12f), V3(0, 0.18f, 0.0f), V3(0, 0.09f, -0.12f) }, Vector3.right);
                    foreach (int s in new[] { -1, 1 })
                    {
                        k.Brush(H(0xF2E9C9), M.Plain, 0.9f); k.Ellipsoid(V3(0.045f * s, 0.028f, 0.26f), V3(0.010f, 0.02f, 0.02f), 10, 8);
                        k.Brush(H(0x15171A), M.Plain, 0.9f); k.Ellipsoid(V3(0.052f * s, 0.028f, 0.262f), V3(0.006f, 0.011f, 0.011f), 8, 6);
                    }
                    break;
                }
                case 4: HotDog(k); break;
                default:
                {
                    k.Brush(H(0xD29A52), M.Plain, 0.35f); Torus(k, Vector3.zero, 0.125f, 0.072f, 0.85f, false);
                    k.Brush(H(0xEE86A6), M.Plain, 0.75f); Torus(k, V3(0, 0.010f, 0), 0.125f, 0.075f, 0.85f, true);
                    int[] sp = { 0xFFF4E0, 0x5BB5D6, 0xF7D348, 0x7AC05A };
                    for (int i = 0; i < 40; i++)
                    {
                        float a = (float)rnd.NextDouble() * 6.283f, r = 0.125f + ((float)rnd.NextDouble() - 0.5f) * 0.09f, dr = (r - 0.125f) / 0.075f;
                        k.Brush(H(sp[i % 4]), M.Plain, 0.4f);
                        k.Ellipsoid(V3(Mathf.Cos(a) * r, 0.012f + 0.064f * Mathf.Sqrt(1 - dr * dr), Mathf.Sin(a) * r), V3(0.0045f, 0.0045f, 0.014f), 5, 4, Quaternion.Euler(0, a * 170f, 0));
                    }
                    break;
                }
            }
        }

        static void Torus(MeshKit k, Vector3 c, float R, float r, float flat, bool topOnly)
        {
            const int n = 28, m = 14;
            var rings = new List<Vector3[]>();
            for (int j = 0; j <= n; j++)
            {
                float a = j / (float)n * Mathf.PI * 2f; var row = new Vector3[m + 1];
                for (int i = 0; i <= m; i++)
                {
                    float lo = topOnly ? -0.12f - 0.1f * Mathf.Sin(a * 7f) : 0;
                    float b = topOnly ? Mathf.Lerp(lo, Mathf.PI - lo, i / (float)m) : (i % m) / (float)m * Mathf.PI * 2f;
                    float d = R + Mathf.Cos(b) * r;
                    row[i] = c + V3(Mathf.Cos(a) * d, Mathf.Sin(b) * r * flat, Mathf.Sin(a) * d);
                }
                rings.Add(row);
            }
            int s = k.V.Count;
            k.Loft(rings, null, null, !topOnly);
            for (int j = 0; j <= n; j++) // точные нормали тора
                for (int i = 0; i <= m; i++)
                {
                    float a = j / (float)n * Mathf.PI * 2f;
                    Vector3 p = rings[j][i], cc = c + V3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R);
                    k.N[s + j * (m + 1) + i] = k.X.MultiplyVector(p - cc).normalized;
                }
            // порядок вершин под новые нормали
            for (int t = 0; t < k.T.Count; t += 3)
            {
                int x = k.T[t], y = k.T[t + 1], z = k.T[t + 2];
                if (x < s) continue;
                if (Vector3.Dot(Vector3.Cross(k.V[y] - k.V[x], k.V[z] - k.V[x]), k.N[x] + k.N[y] + k.N[z]) < 0) { k.T[t + 1] = z; k.T[t + 2] = y; }
            }
        }

        // ------------------------------------------------------------------ машина
        /// <summary>variant: 0 седан, 1 хэтчбек, 2 фургон, 3 такси.</summary>
        public static void Car(MeshKit k, Color32 body, int variant)
        {
            bool van = variant == 2, hatch = variant == 1, taxi = variant == 3;
            if (taxi) body = H(0xEBB02E);
            // нижний кузов: z, полуширина, верх, низ
            Vector4[] lo = van
                ? new[] { new Vector4(-2.10f, 0.78f, 0.98f, 0.42f), new Vector4(-2.04f, 0.90f, 1.06f, 0.30f), new Vector4(-1.2f, 0.95f, 1.08f, 0.24f), new Vector4(0.6f, 0.95f, 1.08f, 0.24f), new Vector4(1.35f, 0.94f, 1.02f, 0.24f), new Vector4(1.95f, 0.88f, 0.88f, 0.28f), new Vector4(2.10f, 0.74f, 0.72f, 0.42f) }
                : new[] { new Vector4(-2.10f, 0.72f, 0.80f, 0.42f), new Vector4(-2.02f, 0.86f, 0.92f, 0.30f), new Vector4(-1.3f, 0.93f, 0.97f, 0.24f), new Vector4(-0.2f, 0.95f, 0.95f, 0.23f), new Vector4(0.8f, 0.94f, 0.93f, 0.24f), new Vector4(1.55f, 0.91f, 0.84f, 0.25f), new Vector4(2.0f, 0.82f, 0.71f, 0.30f), new Vector4(2.10f, 0.68f, 0.60f, 0.42f) };
            k.Brush(body, M.Paint, 0.86f);
            var rings = new List<Vector3[]>();
            const int N = 28;
            for (int j = 0; j <= 30; j++)
            {
                Vector4 p = MeshKit.Spline(lo, j / 30f);
                var r = new Vector3[N + 1];
                float hy = (p.z - p.w) * 0.5f, cy = (p.z + p.w) * 0.5f;
                for (int i = 0; i <= N; i++)
                {
                    float a = (i % N) / (float)N * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    // суперэллипс: почти коробка с мягкими углами
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.32f), y = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.42f);
                    float belt = 1f - 0.05f * Mathf.Clamp01(y) - 0.07f * Mathf.Clamp01(-y);
                    r[i] = V3(x * p.y * belt, cy + y * hy, p.x);
                }
                rings.Add(r);
            }
            k.Loft(rings);
            Cap(k, rings[0], Vector3.back); Cap(k, rings[30], Vector3.forward);

            // остекление и крыша: z низа, z верха
            float yb = van ? 0.98f : 0.92f, yt = van ? 1.56f : 1.50f;
            float fb = van ? 1.30f : 0.98f, ft = van ? 0.78f : 0.32f, bb = van ? -2.02f : hatch ? -1.92f : -1.55f, bt = van ? -1.94f : hatch ? -1.42f : -0.92f;
            float wb = 0.87f, wt = van ? 0.80f : 0.68f;
            Vector3 P(float u, float v, float sx) // u 0..1 от носа к корме, v 0..1 снизу вверх
            {
                float vv = Mathf.Sin(v * Mathf.PI * 0.5f);
                return V3(sx * Mathf.Lerp(wb, wt, v * v * 0.7f + v * 0.3f), Mathf.Lerp(yb, yt, vv * 0.35f + v * 0.65f), Mathf.Lerp(Mathf.Lerp(fb, ft, v), Mathf.Lerp(bb, bt, v), u));
            }
            Color32 glass = H(0x1E2A31);
            k.Brush(glass, M.Glass, 0.95f);
            void Patch(System.Func<float, float, Vector3> f, int nu, int nv)
            {
                var rows = new List<Vector3[]>();
                for (int j = 0; j <= nv; j++) { var row = new Vector3[nu + 1]; for (int i = 0; i <= nu; i++) row[i] = f(i / (float)nu, j / (float)nv); rows.Add(row); }
                int s = k.V.Count, t0 = k.T.Count;
                k.Loft(rows, null, null, false);
                Vector3 cen = k.X.MultiplyPoint3x4(V3(0, 1.0f, -0.3f)); int mid = s + (nv / 2) * (nu + 1) + nu / 2;
                if (Vector3.Dot(k.N[mid], k.V[mid] - cen) < 0)
                {
                    for (int q = s; q < k.N.Count; q++) k.N[q] = -k.N[q];
                    for (int q = t0; q < k.T.Count; q += 3) (k.T[q + 1], k.T[q + 2]) = (k.T[q + 2], k.T[q + 1]);
                }
            }
            float glassEnd = van ? 0.36f : 1f;
            foreach (int s in new[] { -1, 1 })
            {
                Patch((u, v) => P(u * glassEnd, v, s), 8, 4);
                if (van) { k.Brush(body, M.Paint, 0.86f); Patch((u, v) => P(Mathf.Lerp(glassEnd, 1f, u), v, s) + V3(0.004f * s, 0, 0), 8, 4); k.Brush(glass, M.Glass, 0.95f); }
            }
            Patch((u, v) => Vector3.Lerp(P(0, v, -1), P(0, v, 1), u) + V3(0, 0, 0.10f * Mathf.Sin(u * Mathf.PI)), 10, 4);
            if (van) k.Brush(body, M.Paint, 0.86f);
            Patch((u, v) => Vector3.Lerp(P(1, v, -1), P(1, v, 1), u) - V3(0, 0, 0.07f * Mathf.Sin(u * Mathf.PI)), 10, 4);
            // крыша и стойки
            k.Brush(body, M.Paint, 0.86f);
            Patch((u, v) => Vector3.Lerp(P(v, 1, -1), P(v, 1, 1), u) + V3(0, 0.055f * Mathf.Sin(u * Mathf.PI) + 0.004f, (v < 0.5f ? 0.10f : -0.07f) * Mathf.Sin(u * Mathf.PI) * Mathf.Abs(v * 2 - 1)), 12, 8);
            foreach (int s in new[] { -1, 1 })
            {
                void Pillar(float u, float w) => k.Tube(new[] { P(u, 0f, s), P(u, 0.35f, s), P(u, 0.7f, s), P(u, 1f, s) }, w, 6);
                Pillar(0f, 0.045f); Pillar(1f, 0.06f); if (!van) Pillar(0.47f, 0.032f); if (hatch) Pillar(0.80f, 0.05f);
                k.Tube(new[] { P(0, 1, s), P(0.5f, 1, s), P(1, 1, s) }, 0.045f, 6);
                k.Brush(MeshKit.Mul(body, 0.42f), M.Plain, 0.3f);
                // щели дверей и ручки
                foreach (float z in van ? new[] { 0.95f, -0.10f } : new[] { 0.80f, -0.28f, -1.18f }) k.Box(V3(0.938f * s, 0.62f, z), V3(0.012f, 0.62f, 0.014f));
                k.Brush(Steel, M.Metal, 0.7f);
                foreach (float z in van ? new[] { 0.05f } : new[] { -0.12f, -1.02f }) k.RBox(V3(0.952f * s, 0.80f, z), V3(0.03f, 0.03f, 0.17f), 0.01f);
                // зеркала
                k.Brush(body, M.Paint, 0.8f); k.Ellipsoid(V3(1.02f * s, yb + 0.12f, fb - 0.32f), V3(0.10f, 0.075f, 0.06f), 12, 8);
                // пороги
                k.Brush(H(0x24272A), M.Plain, 0.3f); k.RBox(V3(0.88f * s, 0.27f, 0), V3(0.12f, 0.1f, 1.9f), 0.03f);
                k.Brush(body, M.Paint, 0.86f);
            }
            // колёса с арками и дисками
            foreach (int s in new[] { -1, 1 })
                foreach (float z in new[] { -1.30f, 1.30f })
                {
                    Quaternion q = Quaternion.Euler(0, 0, -90 * s);
                    k.Brush(H(0x101214), M.Plain, 0.05f); k.Cyl(V3(0.80f * s, 0.40f, z), 0.415f, 0.150f, 26, -1, 0.01f, q);
                    k.Brush(H(0x1D1F21), M.Plain, 0.3f);
                    k.Lathe(V3(0.74f * s, 0.355f, z), new[] { V2(0.2f, 0), V2(0.32f, 0), V2(0.355f, 0.035f), V2(0.355f, 0.19f), V2(0.325f, 0.225f), V2(0.235f, 0.225f), V2(0.225f, 0.18f) }, 26, q);
                    k.Brush(H(0xB9BEC2), M.Metal, 0.75f);
                    k.Lathe(V3(0.74f * s, 0.355f, z), new[] { V2(0.228f, 0.205f), V2(0.205f, 0.215f), V2(0.195f, 0.16f), V2(0.07f, 0.17f), V2(0.06f, 0.205f), V2(0, 0.21f) }, 22, q);
                    k.Brush(H(0x2A2D30), M.Plain, 0.3f);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 d = Quaternion.Euler(i * 72f, 0, 0) * Vector3.up * 0.135f;
                        k.Ellipsoid(V3(0.905f * s, 0.355f, z) + d, V3(0.012f, 0.044f, 0.030f), 10, 6, Quaternion.Euler(i * 72f, 0, 0));
                    }
                }
            // фары, фонари, решётка, бамперы, номера
            float fz = 2.02f, hy2 = van ? 0.70f : 0.63f;
            foreach (int s in new[] { -1, 1 })
            {
                k.Brush(H(0xC9CFD2), M.Metal, 0.85f); k.Ellipsoid(V3(0.60f * s, hy2, fz - 0.02f), V3(0.19f, 0.088f, 0.10f), 16, 10, Quaternion.Euler(0, 18 * s, 0));
                k.Brush(H(0xFFF6DD), M.Glow, 0.9f, 0.9f); k.Ellipsoid(V3(0.59f * s, hy2, fz + 0.012f), V3(0.13f, 0.062f, 0.09f), 14, 8, Quaternion.Euler(0, 18 * s, 0));
                k.Brush(H(0xC4231C), M.Glow, 0.9f, 0.45f); k.RBox(V3(0.63f * s, van ? 0.84f : 0.74f, -2.055f), V3(0.30f, 0.15f, 0.12f), 0.035f, Quaternion.Euler(0, 12 * s, 0));
            }
            k.Brush(H(0x1C1F21), M.Plain, 0.4f);
            k.RBox(V3(0, hy2 - 0.02f, 2.08f), V3(0.66f, 0.13f, 0.06f), 0.03f); k.RBox(V3(0, 0.38f, 2.06f), V3(1.36f, 0.12f, 0.12f), 0.05f); k.RBox(V3(0, 0.40f, -2.06f), V3(1.40f, 0.14f, 0.12f), 0.05f);
            k.Brush(Steel, M.Metal, 0.8f); k.Box(V3(0, hy2 + 0.01f, 2.115f), V3(0.6f, 0.014f, 0.01f)); k.Box(V3(0, hy2 - 0.04f, 2.115f), V3(0.6f, 0.014f, 0.01f));
            k.Brush(H(0xF2F0E8), M.Plain, 0.4f); k.RBox(V3(0, 0.45f, 2.125f), V3(0.42f, 0.10f, 0.02f), 0.008f); k.RBox(V3(0, 0.60f, -2.11f), V3(0.42f, 0.10f, 0.03f), 0.008f);
            if (taxi)
            {
                k.Brush(H(0xFFF2C0), M.Glow, 0.5f, 0.6f); k.RBox(V3(0, 1.66f, -0.3f), V3(0.52f, 0.15f, 0.18f), 0.04f);
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 16; i++) { k.Brush(i % 2 == 0 ? H(0x1C1F21) : H(0xF4F1E8), M.Plain, 0.4f); k.Box(V3(0.949f * s, 0.73f + (i % 2) * 0f, -1.0f + i * 0.12f), V3(0.012f, 0.07f, 0.12f)); }
            }
        }

        static void Cap(MeshKit k, Vector3[] ring, Vector3 n)
        {
            var p = new Vector3[ring.Length - 1];
            for (int i = 0; i < p.Length; i++) p[i] = ring[i];
            k.Poly(p, n);
        }

        // ------------------------------------------------------------------ дрон
        public static void Drone(MeshKit k)
        {
            k.Brush(H(0x2C3136), M.Paint, 0.7f);
            k.Ellipsoid(V3(0, 0.02f, 0), V3(0.34f, 0.13f, 0.42f), 22, 12);
            k.Brush(H(0xD8DCDD), M.Paint, 0.7f); k.Ellipsoid(V3(0, 0.075f, -0.02f), V3(0.25f, 0.10f, 0.31f), 20, 10);
            foreach (int s in new[] { -1, 1 }) { k.Brush(H(s < 0 ? 0xE0302A : 0x2F6BE0), M.Glow, 0.8f, 2.6f); k.RBox(V3(0.14f * s, 0.18f, -0.05f), V3(0.11f, 0.05f, 0.2f), 0.02f); }
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + 90 * i) * Mathf.Deg2Rad; Vector3 p = V3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.72f;
                k.Brush(H(0x2C3136), M.Plain, 0.5f);
                k.Tube(new[] { p * 0.3f, p * 0.7f + V3(0, 0.05f, 0), p + V3(0, 0.03f, 0) }, 0.045f, 8, 0.035f); k.Cyl(p - V3(0, 0.02f, 0), 0.07f, 0.13f, 14);
                k.Lathe(p + V3(0, 0.07f, 0), new[] { V2(0.335f, 0), V2(0.355f, 0.02f), V2(0.335f, 0.05f), V2(0.325f, 0.02f), V2(0.335f, 0) }, 28);
                k.Brush(H(0x8E9599), M.Plain, 0.4f); k.Lathe(p + V3(0, 0.115f, 0), new[] { V2(0.02f, 0), V2(0.31f, 0.004f) }, 24);
                k.Brush(H(0x15181A), M.Plain, 0.4f); for (int b = 0; b < 2; b++) k.Box(p + V3(0, 0.122f, 0), V3(0.6f, 0.008f, 0.05f), Quaternion.Euler(0, 40 * i + 90 * b, 0));
            }
            k.Brush(H(0x15181A), M.Plain, 0.95f); k.Ellipsoid(V3(0, -0.06f, 0.33f), Vector3.one * 0.095f, 16, 12);
            k.Brush(H(0xE03226), M.Glow, 0.9f, 2.2f); k.Ellipsoid(V3(0, -0.06f, 0.405f), Vector3.one * 0.035f, 10, 8);
            k.Brush(H(0xE07B2A), M.Plain, 0.5f); k.Cyl(V3(0, -0.18f, -0.15f), 0.085f, 0.42f, 16, 0.10f, 0.012f, Quaternion.Euler(90, 0, 0));
            k.Brush(H(0x15181A), M.Plain, 0.3f); k.Cyl(V3(0, -0.18f, 0.25f), 0.085f, 0.03f, 16, -1, 0.005f, Quaternion.Euler(90, 0, 0));
            foreach (int s in new[] { -1, 1 }) k.Tube(new[] { V3(0.18f * s, -0.05f, 0.15f), V3(0.27f * s, -0.3f, 0.2f), V3(0.27f * s, -0.3f, -0.2f), V3(0.18f * s, -0.05f, -0.15f) }, 0.016f, 6);
        }

        // ------------------------------------------------------------------ оживление улиц
        public static void TrafficLight(MeshKit k)
        {
            k.Brush(Iron, M.Plain, 0.45f);
            k.Cyl(Vector3.zero, 0.13f, 0.35f, 12, 0.10f); k.Cyl(Vector3.zero, 0.06f, 3.5f, 10, 0.05f);
            k.RBox(V3(0, 3.35f, 0.14f), V3(0.32f, 0.95f, 0.24f), 0.05f);
            int[] c = { 0xE23A2C, 0x5A4A1E, 0x1E4A30 };
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = V3(0, 3.65f - i * 0.3f, 0.265f);
                k.Brush(H(c[i]), i == 0 ? M.Glow : M.Plain, 0.8f, 1.8f); k.Ellipsoid(p, V3(0.095f, 0.095f, 0.03f), 14, 8);
                k.Brush(Iron, M.Plain, 0.4f);
                var arc = new List<Vector3[]>(); // козырёк
                foreach (float z in new[] { 0f, 0.13f }) { var r = new Vector3[9]; for (int q = 0; q <= 8; q++) { float a = Mathf.Lerp(0, Mathf.PI, q / 8f); r[q] = p + V3(Mathf.Cos(a) * 0.115f, Mathf.Sin(a) * 0.115f, z); } arc.Add(r); }
                k.Loft(arc, null, null, false);
            }
        }

        public static void StreetSign(MeshKit k, int variant)
        {
            k.Brush(Steel, M.Metal, 0.5f); k.Cyl(Vector3.zero, 0.035f, 2.75f, 8);
            Quaternion f = Quaternion.Euler(90, 0, 0);
            if (variant % 3 == 0) { k.Brush(H(0x2A5DA8), M.Plain, 0.5f); k.RBox(V3(0, 2.45f, 0.05f), V3(0.58f, 0.58f, 0.03f), 0.012f); k.Brush(H(0xF5F3EC), M.Plain, 0.4f); k.Box(V3(-0.1f, 2.45f, 0.07f), V3(0.07f, 0.4f, 0.01f)); k.Box(V3(0.02f, 2.62f, 0.07f), V3(0.22f, 0.06f, 0.01f)); k.Box(V3(0.02f, 2.45f, 0.07f), V3(0.22f, 0.06f, 0.01f)); k.Box(V3(0.12f, 2.535f, 0.07f), V3(0.06f, 0.17f, 0.01f)); }
            else if (variant % 3 == 1) { k.Brush(H(0xC5281F), M.Plain, 0.5f); k.Cyl(V3(0, 2.45f, 0.03f), 0.32f, 0.03f, 24, -1, 0.005f, f); k.Brush(H(0xF5F3EC), M.Plain, 0.4f); k.Box(V3(0, 2.45f, 0.068f), V3(0.42f, 0.11f, 0.01f)); }
            else { k.Brush(H(0xF0EDE4), M.Plain, 0.4f); k.Cyl(V3(0, 2.45f, 0.03f), 0.32f, 0.03f, 24, -1, 0.005f, f); k.Brush(H(0xC5281F), M.Plain, 0.5f); k.Lathe(V3(0, 2.45f, 0.066f), new[] { V2(0.25f, 0), V2(0.32f, 0) }, 24, f); k.Brush(H(0x222528), M.Plain, 0.4f); k.Box(V3(-0.08f, 2.45f, 0.068f), V3(0.05f, 0.24f, 0.01f)); k.Box(V3(0.08f, 2.45f, 0.068f), V3(0.13f, 0.24f, 0.01f)); }
        }

        public static void Bike(MeshKit k, Color32 c)
        {
            foreach (float z in new[] { -0.52f, 0.52f })
            {
                k.Brush(H(0x1D1F21), M.Plain, 0.3f);
                var ring = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI * 2f; ring.Add(V3(0, 0.34f + Mathf.Sin(a) * 0.32f, z + Mathf.Cos(a) * 0.32f)); }
                k.Tube(ring, 0.018f, 6);
                k.Brush(Steel, M.Metal, 0.7f); for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2f; k.Tube(new[] { V3(0, 0.34f, z), V3(0, 0.34f + Mathf.Sin(a) * 0.31f, z + Mathf.Cos(a) * 0.31f) }, 0.003f, 3); }
            }
            k.Brush(c, M.Paint, 0.8f);
            Vector3 bb = V3(0, 0.30f, -0.05f), st = V3(0, 0.78f, -0.22f), hd = V3(0, 0.80f, 0.33f), rw = V3(0, 0.34f, -0.52f), fw = V3(0, 0.34f, 0.52f);
            foreach (var t in new[] { new[] { bb, st }, new[] { st, hd }, new[] { bb, hd + V3(0, -0.08f, 0.02f) }, new[] { bb, rw }, new[] { st, rw }, new[] { hd + V3(0, 0.14f, -0.04f), hd, fw } }) k.Tube(t, 0.02f, 7);
            k.Brush(H(0x2A2420), M.Plain, 0.4f); k.RBox(V3(0, 0.88f, -0.25f), V3(0.13f, 0.06f, 0.26f), 0.025f); k.Tube(new[] { V3(-0.28f, 0.98f, 0.2f), V3(-0.12f, 0.97f, 0.3f), V3(0.12f, 0.97f, 0.3f), V3(0.28f, 0.98f, 0.2f) }, 0.016f, 6);
            k.Brush(H(0xB08A58), M.Wood, 0.2f, 0.4f); k.RBox(V3(0, 0.82f, 0.52f), V3(0.32f, 0.22f, 0.24f), 0.03f, null, V2(1.15f, 1.15f));
        }

        public static void BusStop(MeshKit k)
        {
            k.Brush(Iron, M.Plain, 0.45f);
            foreach (float x in new[] { -1.7f, 1.7f }) foreach (float z in new[] { -0.6f, 0.55f }) k.Cyl(V3(x, 0, z), 0.045f, 2.45f, 8);
            k.RBox(V3(0, 2.5f, 0.05f), V3(3.9f, 0.12f, 1.75f), 0.05f);
            k.Brush(H(0x9FB9BF), M.Glass, 0.95f); k.Box(V3(0, 1.3f, -0.6f), V3(3.3f, 1.7f, 0.03f)); k.Box(V3(-1.7f, 1.3f, -0.02f), V3(0.03f, 1.7f, 1.0f));
            k.Brush(WoodC, M.Wood, 0.3f, 0f); for (int i = 0; i < 3; i++) k.RBox(V3(0, 0.48f, -0.42f + i * 0.13f), V3(2.4f, 0.04f, 0.11f), 0.012f);
            k.Brush(Iron, M.Plain, 0.45f); foreach (float x in new[] { -0.9f, 0.9f }) k.Box(V3(x, 0.23f, -0.29f), V3(0.05f, 0.46f, 0.3f));
            // афиша
            k.RBox(V3(1.7f, 1.25f, 0f), V3(0.14f, 1.8f, 1.05f), 0.03f); k.Brush(H(0xF0B73F), M.Glow, 0.6f, 0.25f); k.Box(V3(1.7f, 1.3f, 0f), V3(0.16f, 1.55f, 0.9f));
            k.Brush(H(0xF7F4EA), M.Plain, 0.3f); foreach (int s in new[] { -1, 1 }) foreach (float x in new[] { 1.785f, 1.615f }) k.Tube(new[] { V3(x, 1.35f, 0), V3(x, 1.52f, 0.17f * s), V3(x, 1.44f, 0.36f * s) }, 0.035f, 5, 0.01f);
        }

        /// <summary>Гирлянда с флажками через улицу. size.x — длина.</summary>
        public static void Festoon(MeshKit k, float len, int seed)
        {
            int n = Mathf.RoundToInt(len / 0.42f); var pts = new List<Vector3>(); float sag = len * 0.055f;
            for (int i = 0; i <= n; i++) { float t = i / (float)n * 2f - 1f; pts.Add(V3(t * len * 0.5f, -sag * (1 - t * t), 0)); }
            k.Brush(H(0x2B2E31), M.Plain, 0.2f); k.Tube(pts, 0.012f, 4);
            int[] c = { 0xD94B3D, 0xF1C142, 0x4D8FB8, 0xF3EEE2, 0x6BA368 };
            for (int i = 1; i < n; i++)
            {
                if (i % 3 == 0) { k.Brush(H(0xFFE0A0), M.Glow, 0.7f, 1.8f); k.Ellipsoid(pts[i] - Vector3.up * 0.08f, V3(0.05f, 0.065f, 0.05f), 8, 6); continue; }
                k.Brush(H(c[(i + seed) % c.Length]), M.Fabric, 0.1f, 0f);
                k.Poly(new[] { pts[i] + V3(-0.15f, 0, 0), pts[i] + V3(0.15f, 0, 0), pts[i] + V3(0, -0.36f, 0.03f) }, Vector3.back);
            }
        }

        public static void Hedge(MeshKit k, float len, int seed)
        {
            var rnd = new System.Random(seed); Color32 leaf = H(0x4F7A38);
            k.Brush(MeshKit.Mul(leaf, 0.72f), M.Leaf, 0.1f, 0f, 0.3f); int v0 = k.V.Count;
            k.Box(V3(0, 0.42f, 0), V3(len - 0.1f, 0.78f, 0.5f)); for (int v = v0; v < k.V.Count; v++) k.UV[v] = Vector2.zero;
            for (float x = -len * 0.5f + 0.25f; x < len * 0.5f; x += 0.42f) k.Leaves(V3(x, 0.45f, 0), V3(0.36f, 0.47f, 0.35f), 110, 0.082f, leaf, rnd, 0.15f);
        }
    }
}
