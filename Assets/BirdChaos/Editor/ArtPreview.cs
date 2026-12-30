using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BirdChaos.EditorTools
{
    /// <summary>Снимки моделей в PNG без запуска игры (для проверки графики). Папка: Screenshots рядом с Assets.</summary>
    public static class ArtPreview
    {
        static string Dir { get { var d = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Screenshots"); Directory.CreateDirectory(d); return d; } }

        public static Texture2D Shoot(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            return t;
        }

        static Camera Cam(float fov)
        {
            var g = new GameObject("PreviewCam");
            var c = g.AddComponent<Camera>();
            c.fieldOfView = fov;
            c.nearClipPlane = 0.05f;
            c.farClipPlane = 500f;
            Atmosphere.SetupCamera(c);
            return c;
        }

        [MenuItem("Bird Chaos/Снимок чайки", priority = 40)]
        public static void Seagull()
        {
            BirdChaosSceneBuilder.EnsureArtAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Atmosphere.Setup().probe.RenderProbe();
            Factory.Slab(null, "Floor", new Vector3(0, -0.3f, 0), new Vector3(60, 0.3f, 60), PC.Sidewalk, PC.Gray);
            var bird = Factory.CreateBird(Vector3.zero, 0f);
            var vis = bird.visual;
            var cam = Cam(28f);
            const int W = 640, H = 480;
            var stand = new BirdVisual.Pose { grounded = true };
            var walk = new BirdVisual.Pose { grounded = true, localVel = new Vector3(0, 0, 2.2f) };
            var glide = new BirdVisual.Pose { localVel = new Vector3(0, -1f, 9f) };
            var flap = new BirdVisual.Pose { flapping = true, localVel = new Vector3(0, 3f, 8f) };
            var dive = new BirdVisual.Pose { localVel = new Vector3(0, -13f, 9f) };
            var land = new BirdVisual.Pose { landing = true, localVel = new Vector3(0, -2f, 5f) };
            // Скиннинг в редакторе обновляется раз в кадр, поэтому позу «запекаем» в обычный меш
            var baked = new GameObject("Baked", typeof(MeshFilter), typeof(MeshRenderer));
            baked.GetComponent<MeshRenderer>().sharedMaterial = Palette.Material;
            var bm = new Mesh();
            baked.GetComponent<MeshFilter>().sharedMesh = bm;
            vis.rig.skin.enabled = false;
            // поза, сколько секунд проиграть, откуда смотреть (азимут, высота, дистанция), на что смотреть по Y
            var ground = new (BirdVisual.Pose p, float t, float az, float el, float d, float y)[]
            {
                (stand, 1.2f, 90, 8, 2.3f, 0.5f), (stand, 0.3f, 35, 12, 2.3f, 0.5f), (stand, 0.3f, 180, 30, 2.3f, 0.5f),
                (stand, 0.3f, 50, 5, 0.95f, 0.93f), (walk, 1.10f, 90, 6, 2.3f, 0.5f), (walk, 0.20f, 60, 6, 2.3f, 0.5f),
            };
            var flight = new (BirdVisual.Pose p, float t, float az, float el, float d, float y)[]
            {
                (glide, 1.5f, 180, 60, 4.4f, 0.55f), (glide, 0.1f, 40, 15, 4.0f, 0.55f), (glide, 0.1f, 20, -30, 4.0f, 0.55f), (glide, 0.1f, 180, 14, 4.4f, 0.55f),
                (flap, 1.00f, 35, 10, 4.4f, 0.55f), (flap, 0.10f, 35, 10, 4.4f, 0.55f), (flap, 0.10f, 35, 10, 4.4f, 0.55f), (flap, 0.10f, 35, 10, 4.4f, 0.55f),
                (flap, 0.40f, 180, 20, 4.4f, 0.55f), (flap, 0.13f, 180, 20, 4.4f, 0.55f), (dive, 1.5f, 70, 10, 4.0f, 0.55f), (land, 1.2f, 60, 8, 4.0f, 0.55f),
            };
            Sheet("seagull_ground.png", ground, 3); Sheet("seagull_flight.png", flight, 4);

            void Sheet(string file, (BirdVisual.Pose p, float t, float az, float el, float d, float y)[] shots, int cols)
            {
                var sheet = new Texture2D(W * cols, H * (shots.Length / cols), TextureFormat.RGB24, false);
                for (int i = 0; i < shots.Length; i++)
                {
                    var s = shots[i];
                    bird.transform.position = s.p.grounded ? Vector3.zero : Vector3.up * 3f;
                    for (float t = 0; t < s.t; t += 1f / 60f) vis.Animate(s.p, 1f / 60f);
                    vis.rig.skin.BakeMesh(bm, true);
                    baked.transform.SetPositionAndRotation(vis.rig.skin.transform.position, vis.rig.skin.transform.rotation);
                    Quaternion q = Quaternion.Euler(s.el, s.az + 180f, 0);
                    Vector3 look = bird.transform.position + new Vector3(0, s.y, s.d < 1.5f ? 0.45f : 0f);
                    cam.transform.SetPositionAndRotation(look - q * Vector3.forward * s.d, q);
                    var tex = Shoot(cam, W, H);
                    sheet.SetPixels(i % cols * W, (shots.Length / cols - 1 - i / cols) * H, W, H, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(Dir, file), sheet.EncodeToPNG());
            }
            Debug.Log("[BirdChaos] снимок готов");
        }

        static void Bake(SkinnedMeshRenderer r)
        {
            var g = new GameObject("Baked", typeof(MeshFilter), typeof(MeshRenderer));
            var m = new Mesh();
            r.BakeMesh(m, true);
            g.GetComponent<MeshFilter>().sharedMesh = m;
            g.GetComponent<MeshRenderer>().sharedMaterial = r.sharedMaterial;
            g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            r.enabled = false;
        }

        [MenuItem("Bird Chaos/Снимок жителей", priority = 42)]
        public static void People()
        {
            BirdChaosSceneBuilder.EnsureArtAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Atmosphere.Setup().probe.RenderProbe();
            Factory.Slab(null, "Floor", new Vector3(0, -0.3f, 0), new Vector3(60, 0.3f, 60), PC.Sidewalk, PC.Gray);
            var types = new[] { NPCType.Passerby, NPCType.Passerby, NPCType.Passerby, NPCType.Passerby, NPCType.Passerby, NPCType.Passerby, NPCType.Janitor, NPCType.Babushka, NPCType.Guard };
            int[] seeds = { 1, 2, 3, 4, 5, 8, 1, 1, 2 };
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < types.Length; i++)
                {
                    var a = Factory.CreateNPC(types[i], new Vector3((i - 4) * 1.05f, 0, row * -40f), seeds[i]);
                    a.transform.rotation = Quaternion.Euler(0, row == 0 ? 180 : 100, 0);
                    float sp = row == 0 ? 0f : i < 6 ? 1.5f : 4.2f;
                    for (int q = 0; q < 60 + i * 7; q++) a.rig.Animate(sp, row == 1 && i == 5, false, row == 1 && i > 5, null, 1f / 60f);
                    foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>()) Bake(r);
                }
            var cam = Cam(24f);
            void S(string n, Vector3 p, Vector3 l) { cam.transform.position = p; cam.transform.LookAt(l); File.WriteAllBytes(Path.Combine(Dir, n + ".png"), Shoot(cam, 1600, 900).EncodeToPNG()); }
            S("people_a", new Vector3(-2.6f, 1.4f, -6.2f), new Vector3(-2.1f, 0.95f, 0)); S("people_b", new Vector3(2.4f, 1.4f, -6.2f), new Vector3(2.1f, 0.95f, 0));
            S("people_c", new Vector3(-2.6f, 1.4f, -46.4f), new Vector3(-2.1f, 0.95f, -40)); S("people_d", new Vector3(2.4f, 1.4f, -46.4f), new Vector3(2.1f, 0.95f, -40));
            S("people_e", new Vector3(-3.2f, 1.65f, -2.2f), new Vector3(-3.2f, 1.55f, 0)); S("people_f", new Vector3(3.2f, 1.65f, -2.2f), new Vector3(3.2f, 1.55f, 0));
            Debug.Log("[BirdChaos] снимок жителей готов");
        }

        [MenuItem("Bird Chaos/Снимки города", priority = 41)]
        public static void City()
        {
            if (Application.isBatchMode) BirdChaosSceneBuilder.BuildScene();
            else EditorSceneManager.OpenScene("Assets/BirdChaos/Scenes/BirdChaos_Prototype.unity");
            Object.FindFirstObjectByType<Atmosphere>().probe.RenderProbe();
            long tris = 0, verts = 0; int rend = 0;
            foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (f.sharedMesh != null) { tris += f.sharedMesh.GetIndexCount(0) / 3; verts += f.sharedMesh.vertexCount; rend++; }
            Debug.Log($"[BirdChaos] объектов {rend}, вершин {verts / 1000}k, треугольников {tris / 1000}k");
            // прохожие для масштаба
            int n = 0;
            foreach (var t in new[] { NPCType.Passerby, NPCType.Passerby, NPCType.Passerby, NPCType.Janitor, NPCType.Babushka, NPCType.Guard, NPCType.Drone })
            {
                var a = Factory.CreateNPC(t, new Vector3(-42f - 6f + n * 1.3f, t == NPCType.Drone ? 2f : 0f, -42f + 0.5f), 10 + n * 7);
                a.transform.rotation = Quaternion.Euler(0, 180, 0);
                if (a.rig != null) for (int q = 0; q < 30 + n * 5; q++) a.rig.Animate(n % 2 == 1 ? 1.5f : 0f, false, false, false, null, 1f / 60f);
                foreach (var sk in a.GetComponentsInChildren<SkinnedMeshRenderer>()) Bake(sk);
                n++;
            }
            var bird = Object.FindFirstObjectByType<BirdController>();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var cam = Cam(58f);
            Vector3 car = Vector3.zero;
            foreach (var m in Object.FindObjectsByType<LowPolyModel>(FindObjectsSortMode.None)) if (m.kind == ModelKind.Car && m.variant == 0 && Mathf.Abs(m.transform.position.x) < 60) { car = m.transform.position; break; }
            var shots = new (string f, Vector3 p, Vector3 look)[]
            {
                ("city_street", new Vector3(-42, 2.2f, -66), new Vector3(-42, 4f, -20)),
                ("city_people", new Vector3(-44, 1.7f, -47.5f), new Vector3(-44, 1.0f, -42)),
                ("city_cafe", new Vector3(-72, 6f, 2), new Vector3(-60, 1.5f, 22)),
                ("city_park", new Vector3(-34, 7f, 6), new Vector3(-20, 2f, 21)),
                ("city_feeder", new Vector3(-50, 4.5f, -50), new Vector3(-63, 3f, -63)),
                ("city_roofs", new Vector3(-20, 30f, -60), new Vector3(10, 6f, 10)),
                ("city_market", new Vector3(5, 5f, 30), new Vector3(-18, 1.5f, 58)),
                ("near_people", new Vector3(-47.2f, 1.5f, -45.3f), new Vector3(-46.0f, 1.1f, -41.5f)),
                ("near_people2", new Vector3(-43.2f, 1.6f, -45.0f), new Vector3(-42.9f, 1.1f, -41.5f)),
                ("near_market", new Vector3(-26f, 3.2f, 60f), new Vector3(-29f, 1.0f, 53f)),
                ("near_cafe", new Vector3(-66f, 2.2f, 8f), new Vector3(-63f, 1.0f, 12f)),
                ("near_car", new Vector3(car.x + 4.2f, 2.0f, car.z + 4.6f), car + Vector3.up * 0.7f),
                ("near_kiosk", new Vector3(-71f, 2.6f, 16f), new Vector3(-74.5f, 1.4f, 9.5f)),
                ("city_top", new Vector3(-95, 75f, -95), new Vector3(0, 0f, 0)),
            };
            foreach (var s in shots)
            {
                cam.transform.position = s.p; cam.transform.LookAt(s.look);
                var tex = Shoot(cam, 1600, 900);
                File.WriteAllBytes(Path.Combine(Dir, s.f + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            Debug.Log("[BirdChaos] снимки города готовы");
        }
    }
}
