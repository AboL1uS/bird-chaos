using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BirdChaos
{
    /// <summary>Картинка еды для задания: снимок настоящей модели из игры на прозрачном фоне.</summary>
    public static class FoodIcon
    {
        static readonly Dictionary<int, Texture2D> Cache = new Dictionary<int, Texture2D>();

        public static Texture2D Get(Pickup p)
        {
            var m = p != null ? p.GetComponent<LowPolyModel>() : null;
            if (m == null) return null;
            if (Cache.TryGetValue(m.variant, out var t) && t != null) return t;
            const int n = 320;
            Vector3 at = new Vector3(0, -900f, 0);
            var go = new GameObject("FoodIcon"); go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, m.variant == 1 || m.variant == 5 ? 25 : 118, 0);
            LowPolyModel.Add(go, ModelKind.Food, Vector3.one, m.color, m.color2, m.variant, m.seed);
            var b = go.GetComponent<MeshRenderer>().bounds;
            var cg = new GameObject("FoodIconCamera"); var cam = cg.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.orthographicSize = b.extents.magnitude * .78f;
            cam.transform.rotation = Quaternion.Euler(m.variant == 2 || m.variant == 5 ? 52 : 30, 0, 0);
            cam.transform.position = b.center - cam.transform.forward * 4f; cam.farClipPlane = 8f; cam.nearClipPlane = .1f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.allowHDR = false;
            var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false;
            var rt = RenderTexture.GetTemporary(n, n, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            cam.targetTexture = rt; cam.Render(); RenderSettings.fog = fog;
            var old = RenderTexture.active; RenderTexture.active = rt;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            t.ReadPixels(new Rect(0, 0, n, n), 0, 0); t.Apply(false, true);
            RenderTexture.active = old; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(cg); Object.DestroyImmediate(go);
            return Cache[m.variant] = t;
        }
    }
}
