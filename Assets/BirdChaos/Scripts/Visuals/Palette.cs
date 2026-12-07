using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Цвета палитры. Каждый цвет — один пиксель общей текстуры-палитры
    /// (подход «1x1 texture» из референса): все модели используют ОДИН материал.
    /// </summary>
    public enum PC
    {
        White, OffWhite, LightGray, Gray, DarkGray, Black,
        Yellow, Orange, Red, DarkRed, Pink, Purple,
        Brown, DarkBrown, Beige, Skin,
        Green, DarkGreen, Grass, Mint,
        Blue, DarkBlue, SkyBlue, Window,
        Asphalt, Sidewalk, Cream, Peach, Lavender, LightBlue, Teal, Gold
    }

    public static class Palette
    {
        const int W = 8;
        const int H = 4;

        static readonly Color32[] Colors =
        {
            new Color32(245, 245, 242, 255), // White
            new Color32(230, 228, 220, 255), // OffWhite
            new Color32(190, 194, 200, 255), // LightGray
            new Color32(138, 143, 152, 255), // Gray
            new Color32(72, 76, 84, 255),    // DarkGray
            new Color32(28, 28, 32, 255),    // Black
            new Color32(245, 190, 40, 255),  // Yellow
            new Color32(240, 128, 40, 255),  // Orange
            new Color32(220, 60, 55, 255),   // Red
            new Color32(140, 35, 40, 255),   // DarkRed
            new Color32(240, 140, 170, 255), // Pink
            new Color32(130, 80, 170, 255),  // Purple
            new Color32(150, 100, 60, 255),  // Brown
            new Color32(95, 62, 40, 255),    // DarkBrown
            new Color32(225, 195, 140, 255), // Beige
            new Color32(240, 196, 160, 255), // Skin
            new Color32(95, 175, 75, 255),   // Green
            new Color32(55, 120, 60, 255),   // DarkGreen
            new Color32(130, 190, 90, 255),  // Grass
            new Color32(150, 215, 185, 255), // Mint
            new Color32(60, 120, 210, 255),  // Blue
            new Color32(35, 55, 110, 255),   // DarkBlue
            new Color32(150, 205, 240, 255), // SkyBlue
            new Color32(70, 105, 140, 255),  // Window
            new Color32(88, 92, 100, 255),   // Asphalt
            new Color32(175, 172, 165, 255), // Sidewalk
            new Color32(240, 225, 190, 255), // Cream
            new Color32(240, 175, 140, 255), // Peach
            new Color32(185, 165, 215, 255), // Lavender
            new Color32(165, 200, 225, 255), // LightBlue
            new Color32(60, 160, 160, 255),  // Teal
            new Color32(230, 175, 50, 255),  // Gold
        };

        public const string ResourceName = "BirdChaosPalette";
        static Texture2D _texture;
        static Material _material;

        public static Color Get(PC c) => Colors[(int)c];

        public static Vector2 UV(PC c)
        {
            int i = (int)c;
            int x = i % W;
            int y = i / W;
            return new Vector2((x + 0.5f) / W, (y + 0.5f) / H);
        }

        public static Texture2D Texture
        {
            get
            {
                if (_texture != null) return _texture;
                _texture = new Texture2D(W, H, TextureFormat.RGBA32, false)
                {
                    name = "BirdChaos_Palette",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                _texture.SetPixels32(BuildPixels());
                _texture.Apply(false, false);
                return _texture;
            }
        }

        /// <summary>Общий матовый материал (URP/Lit, если доступен).</summary>
        public static Material Material
        {
            get
            {
                if (_material != null) return _material;
                // 1) Материал-ассет из Resources (его создаёт Editor-скрипт сборки сцены) — гарантирует попадание в билд.
                var fromResources = Resources.Load<Material>(ResourceName);
                if (fromResources != null) { _material = fromResources; return _material; }
                // 2) Запасной вариант — материал создаётся в памяти.
                Shader shader = FindLitShader();
                _material = CreateMaterial(shader, Texture);
                _material.hideFlags = HideFlags.DontSave;
                return _material;
            }
        }

        /// <summary>Пиксели палитры — используется Editor-скриптом, чтобы сохранить текстуру ассетом.</summary>
        public static Color32[] BuildPixels()
        {
            var pixels = new Color32[W * H];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = i < Colors.Length ? Colors[i] : new Color32(255, 0, 255, 255);
            return pixels;
        }

        public static int TexWidth => W;
        public static int TexHeight => H;

        public static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            return shader;
        }

        public static Material CreateMaterial(Shader shader, Texture2D tex)
        {
            if (shader == null) shader = FindLitShader();
            var mat = new Material(shader) { name = "BirdChaos_LowPoly" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.enableInstancing = true;
            return mat;
        }

        /// <summary>Сбросить кэш (после создания ассета материала редактором).</summary>
        public static void ResetCache()
        {
            _material = null;
        }

        /// <summary>Если в проекте задан свой материал (например, из FBX), его можно подменить.</summary>
        public static void OverrideMaterial(Material m)
        {
            if (m != null) _material = m;
        }
    }
}
