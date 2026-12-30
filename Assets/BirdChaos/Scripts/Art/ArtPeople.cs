using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>Инструменты в руках жителей и тапок бабушки. Сами жители — PersonRig (модели из Blender).</summary>
    public static class ArtPeople
    {
        static Color32 H(int c) => MeshKit.Hex(c);
        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>1 — метла, 2 — сачок, 3 — тапок. Точка отсчёта — плечо, ладонь на −0.6.</summary>
        public static void Tool(MeshKit k, int tool)
        {
            switch (tool)
            {
                case 1:
                {
                    Quaternion r = Quaternion.Euler(20, 0, 0); Vector3 c = V3(0, -0.6f, 0.05f);
                    k.Brush(H(0xB98A55), M.Wood, 0.3f, 0f); k.Tube(new[] { c + r * V3(0, 0.75f, 0), c - r * V3(0, 0.7f, 0) }, 0.02f, 8);
                    Vector3 b = c - r * V3(0, 0.68f, 0); k.Brush(H(0xA5342C), M.Plain, 0.3f); k.Cyl(b - r * V3(0, 0.1f, 0), 0.055f, 0.12f, 12, 0.035f, 0.01f, r);
                    var rnd = new System.Random(4); k.Brush(H(0xD9B357), M.Plain, 0.15f);
                    for (int i = 0; i < 60; i++) { float a = i * 2.4f, q = 0.006f * Mathf.Sqrt(i) * 1.1f; Vector3 d = V3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q); k.Tube(new[] { b + r * (d - Vector3.up * 0.06f), b + r * (V3(d.x * 3.6f, -0.34f - (float)rnd.NextDouble() * 0.05f, d.z * 2f)) }, 0.006f, 3); }
                    break;
                }
                case 2:
                {
                    Quaternion r = Quaternion.Euler(-60, 0, 0); Vector3 bp = V3(0, -0.6f, 0), d = r * Vector3.down, rc = bp + d * 1.4f;
                    k.Brush(H(0x8A5F3A), M.Wood, 0.3f, 0f); k.Tube(new[] { bp - d * 0.2f, bp + d * 1.12f }, 0.022f, 8);
                    var ring = new List<Vector3>(); for (int i = 0; i <= 28; i++) { float a = i / 28f * 6.2832f; ring.Add(rc + r * V3(Mathf.Cos(a) * 0.32f, Mathf.Sin(a) * 0.32f, 0)); }
                    k.Brush(H(0xB9BEC2), M.Metal, 0.7f); k.Tube(ring, 0.016f, 7);
                    k.Brush(H(0xEDEAE0), M.Plain, 0.2f); Vector3 back = r * Vector3.back;
                    for (int i = 0; i < 14; i++) { var line = new List<Vector3>(); float a = i / 14f * 6.2832f; for (int j = 0; j <= 6; j++) { float t = j / 6f, q = 0.32f * Mathf.Sqrt(1 - t * t * 0.96f); line.Add(rc + r * V3(Mathf.Cos(a) * q, Mathf.Sin(a) * q, 0) + back * (t * 0.62f)); } k.Tube(line, 0.0045f, 3); }
                    for (int j = 1; j < 6; j++) { float t = j / 6f, q = 0.32f * Mathf.Sqrt(1 - t * t * 0.96f); var l = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float a = i / 14f * 6.2832f; l.Add(rc + r * V3(Mathf.Cos(a) * q, Mathf.Sin(a) * q, 0) + back * (t * 0.62f)); } k.Tube(l, 0.0045f, 3); }
                    break;
                }
                case 3: Slipper(k, V3(0, -0.69f, 0.07f)); break;
            }
        }

        public static void Slipper(MeshKit k, Vector3 p)
        {
            k.Brush(H(0xF1DFC9), M.Plain, 0.2f); k.Ellipsoid(p, V3(0.062f, 0.02f, 0.155f), 16, 8);
            k.Brush(H(0xD86A8C), M.Plain, 0.2f); k.Ellipsoid(p + V3(0, 0.012f, 0.055f), V3(0.069f, 0.055f, 0.095f), 16, 10, null, null, u => V3(u.x, Mathf.Max(u.y, -0.2f), u.z));
            k.Brush(H(0xFBF7F0), M.Plain, 0.1f); for (int i = 0; i < 9; i++) k.Ellipsoid(p + V3(Mathf.Cos(i * 2.4f) * 0.02f, 0.066f + 0.008f * (i % 3), 0.07f + Mathf.Sin(i * 2.4f) * 0.02f), Vector3.one * 0.017f, 8, 6);
        }
    }
}
