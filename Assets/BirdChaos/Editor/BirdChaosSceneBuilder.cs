using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
        const string TexturePath = ResourcesDir + "/BirdChaosPalette.png";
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
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Resources");
            EnsurePaletteMaterial();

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
            EditorUtility.DisplayDialog("Bird Chaos", "Готово! Сцена сохранена:\n" + ScenePath + "\n\nНажми ▶ Play, чтобы играть.", "Ок");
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

        /// <summary>Сохраняет текстуру-палитру и материал (URP/Lit) в Resources — они попадут в билд.</summary>
        static void EnsurePaletteMaterial()
        {
            var tex = new Texture2D(Palette.TexWidth, Palette.TexHeight, TextureFormat.RGBA32, false);
            tex.SetPixels32(Palette.BuildPixels());
            tex.Apply();
            File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }
            var savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var shader = Palette.FindLitShader();
            if (mat == null)
            {
                mat = Palette.CreateMaterial(shader, savedTex);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            else
            {
                if (shader != null && mat.shader != shader) mat.shader = shader;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", savedTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", savedTex);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
            Palette.ResetCache();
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
