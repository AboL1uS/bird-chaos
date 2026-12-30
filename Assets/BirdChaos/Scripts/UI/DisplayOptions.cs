using UnityEngine;

namespace BirdChaos
{
    internal static class DisplayOptions
    {
        internal static readonly FullScreenMode[] Modes =
        {
            FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen
        };

        const string Prefix = "BirdChaos.";
        static bool _initialized;

        internal static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            InputReader.MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Sensitivity", 1f), 0.25f, 3f);
            if (!PlayerPrefs.HasKey(Prefix + "Mode")) return;
            var size = new Vector2Int(PlayerPrefs.GetInt(Prefix + "Width"), PlayerPrefs.GetInt(Prefix + "Height"));
            Apply(size, Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Mode"), 0, Modes.Length - 1));
        }

        internal static int CurrentMode => Mathf.Max(0, System.Array.IndexOf(Modes, Screen.fullScreenMode));
        internal static Vector2Int CurrentSize => new Vector2Int(Screen.width, Screen.height);

        internal static void Apply(Vector2Int size, int mode)
        {
            Screen.SetResolution(size.x, size.y, Modes[mode]);
        }

        internal static void SaveDisplay(Vector2Int size, int mode)
        {
            PlayerPrefs.SetInt(Prefix + "Width", size.x);
            PlayerPrefs.SetInt(Prefix + "Height", size.y);
            PlayerPrefs.SetInt(Prefix + "Mode", mode);
            PlayerPrefs.Save();
        }

        internal static void SaveSensitivity(float value)
        {
            InputReader.MouseSensitivity = value;
            PlayerPrefs.SetFloat(Prefix + "Sensitivity", value);
            PlayerPrefs.Save();
        }
    }
}
