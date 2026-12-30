using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BirdChaos
{
    /// <summary>Небо, солнце, дымка, отражения и цветокоррекция. Материал неба и профиль лежат в Resources.</summary>
    public class Atmosphere : MonoBehaviour
    {
        public const string SkyResource = "BirdChaosSky", PostResource = "BirdChaosPost";
        public ReflectionProbe probe;

        void Start()
        {
            // Отражения в окнах и машинах: один снимок города при старте
            QualitySettings.realtimeReflectionProbes = true; // в шаблоне Unity выключено
            if (probe != null) probe.RenderProbe();
        }

        public static Atmosphere Setup()
        {
            QualitySettings.realtimeReflectionProbes = true;
            var go = new GameObject("Atmosphere");
            var at = go.AddComponent<Atmosphere>();

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(go.transform, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.90f, 0.74f);
            sun.intensity = 1.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sunGo.transform.rotation = Quaternion.Euler(38f, -52f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.skybox = Resources.Load<Material>(SkyResource);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.56f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.35f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.82f, 0.92f);
            RenderSettings.fogDensity = 0.0036f;

            var pg = new GameObject("SkyReflections");
            pg.transform.SetParent(go.transform, false);
            pg.transform.position = new Vector3(0, 14f, 0);
            var p = pg.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            p.resolution = 128;
            p.hdr = true;
            p.size = new Vector3(600, 300, 600);
            p.nearClipPlane = 1f;
            p.farClipPlane = 400f;
            p.shadowDistance = 0f;
            at.probe = p;

            var vg = new GameObject("PostFX");
            vg.transform.SetParent(go.transform, false);
            var vol = vg.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            vol.sharedProfile = Resources.Load<VolumeProfile>(PostResource);
            return at;
        }

        public static void SetupCamera(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            var d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true;
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            d.antialiasingQuality = AntialiasingQuality.High;
        }

        /// <summary>Значения цветокоррекции: используются редактором при создании профиля.</summary>
        public static void FillProfile(VolumeProfile p)
        {
            var tm = Get<Tonemapping>(p); tm.mode.Override(TonemappingMode.Neutral);
            var bl = Get<Bloom>(p); bl.threshold.Override(1.15f); bl.intensity.Override(0.35f); bl.scatter.Override(0.62f); bl.highQualityFiltering.Override(true);
            var ca = Get<ColorAdjustments>(p); ca.postExposure.Override(0.12f); ca.contrast.Override(11f); ca.saturation.Override(6f);
            var wb = Get<WhiteBalance>(p); wb.temperature.Override(6f);
            var vg = Get<Vignette>(p); vg.intensity.Override(0.20f); vg.smoothness.Override(0.5f);
            var smh = Get<ShadowsMidtonesHighlights>(p);
            smh.shadows.Override(new Vector4(0.93f, 0.98f, 1.10f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.94f, 0f));
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent => p.TryGet<T>(out var c) ? c : p.Add<T>(true);
    }
}
