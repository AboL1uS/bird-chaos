using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BirdChaos.EditorTools
{
    /// <summary>Сборка игры для Windows: меню «Bird Chaos → Собрать игру (Windows)». Результат в папке Builds.</summary>
    public static class BuildGame
    {
        [MenuItem("Bird Chaos/3. Собрать игру (Windows)", priority = 3)]
        public static void Windows()
        {
            // Проверено с режимом Both: с ним мышь в меню работает в готовой игре
            var ps = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            if (ps.FindProperty("activeInputHandler").intValue == 1)
            {
                Debug.LogError("[BirdChaos] Поставь Edit → Project Settings → Player → Active Input Handling → Both и перезапусти Unity: иначе в сборке не будут работать кнопки меню.");
                if (Application.isBatchMode) EditorApplication.Exit(3);
                return;
            }
            string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "BirdChaos");
            Directory.CreateDirectory(dir);
            var r = BuildPipeline.BuildPlayer(new[] { "Assets/BirdChaos/Scenes/BirdChaos_Prototype.unity" },
                Path.Combine(dir, "BirdChaos.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log($"[BirdChaos] Сборка: {r.summary.result}, ошибок {r.summary.totalErrors}, размер {r.summary.totalSize / 1048576} МБ");
            if (r.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(2);
        }
    }
}
