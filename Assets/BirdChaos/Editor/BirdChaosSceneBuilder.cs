using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BirdChaos.EditorTools
{
    /// <summary>
    /// Автосборка сцены прототипа: меню «Bird Chaos → Собрать сцену прототипа».
    /// Создаёт материал-палитру, генерирует город, птицу, камеру, свет и игровые системы,
    /// сохраняет сцену и добавляет её в Build Settings. Ничего вручную настраивать не нужно.
    /// </summary>
    [InitializeOnLoad]
    public static class BirdChaosSceneBuilder
    {
        const string Root = "Assets/BirdChaos";
        const string ScenePath = Root + "/Scenes/BirdChaos_Prototype.unity";
        const string ResourcesDir = Root + "/Resources";
        const string MaterialPath = ResourcesDir + "/" + Palette.ResourceName + ".mat";
        const string AskedKey = "BirdChaos_AskedToBuild";

        static BirdChaosSceneBuilder()
        {
            // При первом открытии проекта предлагаем собрать сцену автоматически
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (SessionState.GetBool(AskedKey, false)) return;
                SessionState.SetBool(AskedKey, true);
                if (File.Exists(ScenePath)) return;
                if (EditorUtility.DisplayDialog("Bird Chaos",
                        "Сцена прототипа ещё не собрана.\nСобрать её сейчас? (займёт несколько секунд)",
                        "Собрать", "Позже"))
                    BuildScene();
            };
        }

        [MenuItem("Bird Chaos/1. Собрать сцену прототипа", priority = 1)]
        public static void BuildScene()
        {
            bool batch = Application.isBatchMode;
            if (!batch && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Resources");
            EnsureArtAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var result = CityGenerator.Build();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);

            if (result.bird != null) Selection.activeGameObject = result.bird.gameObject;
            if (SceneView.lastActiveSceneView != null && result.bird != null)
            {
                SceneView.lastActiveSceneView.LookAt(result.bird.transform.position, Quaternion.Euler(35, 45, 0), 30f);
            }
            Debug.Log("[BirdChaos] Сцена собрана и сохранена: " + ScenePath + ". Нажми Play!");
            if (!batch) EditorUtility.DisplayDialog("Bird Chaos", "Готово! Сцена сохранена:\n" + ScenePath + "\n\nНажми ▶ Play, чтобы играть.", "Ок");
        }

        [MenuItem("Bird Chaos/2. Открыть сцену прототипа", priority = 2)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath))
            {
                if (EditorUtility.DisplayDialog("Bird Chaos", "Сцена ещё не собрана. Собрать?", "Да", "Нет")) BuildScene();
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Bird Chaos/Открыть папку со статистикой плейтестов", priority = 20)]
        public static void RevealStats()
        {
            if (File.Exists(PlaytestLogger.FilePath)) EditorUtility.RevealInFinder(PlaytestLogger.FilePath);
            else EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem("Bird Chaos/Очистить статистику плейтестов", priority = 21)]
        public static void ClearStats()
        {
            if (File.Exists(PlaytestLogger.FilePath) &&
                EditorUtility.DisplayDialog("Bird Chaos", "Удалить файл статистики?\n" + PlaytestLogger.FilePath, "Удалить", "Отмена"))
            {
                File.Delete(PlaytestLogger.FilePath);
                Debug.Log("[BirdChaos] Статистика очищена.");
            }
        }

        // ------------------------------------------------------------------
        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>Материалы мира и неба, профиль цветокоррекции: лежат в Resources, поэтому попадают в билд.</summary>
        public static void EnsureArtAssets()
        {
            EnsureFolder(Root, "Resources");
            EnsureMaterial(MaterialPath, Palette.ShaderName).enableInstancing = true;
            EnsureMaterial(ResourcesDir + "/" + Atmosphere.SkyResource + ".mat", "BirdChaos/Sky");
            string postPath = ResourcesDir + "/" + Atmosphere.PostResource + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(postPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, postPath);
            }
            Atmosphere.FillProfile(profile);
            foreach (var c in profile.components)
                if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            TunePipeline();
            // Панель интерфейса: один масштаб для любого разрешения
            string uiPath = ResourcesDir + "/" + HUD.PanelResource + ".asset";
            var ui = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(uiPath);
            if (ui == null) { ui = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>(); AssetDatabase.CreateAsset(ui, uiPath); }
            ui.themeStyleSheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(ResourcesDir + "/BirdChaosTheme.tss");
            ui.scaleMode = UnityEngine.UIElements.PanelScaleMode.ScaleWithScreenSize;
            ui.referenceResolution = new Vector2Int(1920, 1080);
            ui.screenMatchMode = UnityEngine.UIElements.PanelScreenMatchMode.Expand;
            EditorUtility.SetDirty(ui);
            AssetDatabase.SaveAssets();
            Palette.ResetCache();
        }

        static Material EnsureMaterial(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Качество URP: дальние мягкие тени и сглаживание. Меняет только активный профиль рендера проекта.</summary>
        static void TunePipeline()
        {
            var rp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (rp == null) { Debug.LogWarning("[BirdChaos] URP не найден: графика рассчитана на шаблон Universal 3D."); return; }
            rp.msaaSampleCount = 4;
            rp.shadowDistance = 120f;
            var so = new SerializedObject(rp);
            var res = so.FindProperty("m_MainLightShadowmapResolution");
            if (res != null) res.intValue = 4096;
            var db = so.FindProperty("m_ShadowDepthBias"); if (db != null) db.floatValue = 1f;
            var nb = so.FindProperty("m_ShadowNormalBias"); if (nb != null) nb.floatValue = 1f;
            var split = so.FindProperty("m_Cascade4Split");
            if (split != null) split.vector3Value = new Vector3(0.09f, 0.24f, 0.52f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
        }

        static void AddToBuildSettings(string path)
        {
            var list = EditorBuildSettings.scenes.ToList();
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
