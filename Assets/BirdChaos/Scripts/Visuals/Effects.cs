using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>Простые «мультяшные» эффекты из low-poly кусочков: перья, кольцо крика, брызги.</summary>
    public static class Effects
    {
        static readonly Dictionary<PC, Mesh> BitMeshes = new Dictionary<PC, Mesh>();

        static Mesh BitMesh(PC color)
        {
            if (BitMeshes.TryGetValue(color, out var m) && m != null) return m;
            var b = new LowPolyMeshBuilder();
            b.Octa(Vector3.zero, 1f, color);
            m = b.Build("fx_" + color);
            m.hideFlags = HideFlags.DontSave;
            BitMeshes[color] = m;
            return m;
        }

        static TempFx Spawn(Vector3 pos, PC color, float size)
        {
            var go = new GameObject("fx");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * size;
            go.transform.rotation = Random.rotation;
            go.AddComponent<MeshFilter>().sharedMesh = BitMesh(color);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Palette.Material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.AddComponent<TempFx>();
        }

        /// <summary>Разлёт кусочков (перья, брызги, мусор).</summary>
        public static void Burst(Vector3 pos, PC color, int count = 8, float speed = 4f, float size = 0.12f)
        {
            for (int i = 0; i < count; i++)
            {
                var fx = Spawn(pos, color, size * Random.Range(0.6f, 1.3f));
                fx.velocity = (Random.onUnitSphere + Vector3.up * 0.8f) * speed;
                fx.gravity = 9f;
                fx.life = Random.Range(0.6f, 1.1f);
            }
        }

        /// <summary>Расходящееся кольцо (крик, оглушение).</summary>
        public static void Ring(Vector3 pos, float radius, PC color)
        {
            int n = 20;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var fx = Spawn(pos + dir * 0.5f, color, 0.25f);
                fx.velocity = dir * radius / 0.5f;
                fx.gravity = 0f;
                fx.life = 0.5f;
            }
        }
    }
}
