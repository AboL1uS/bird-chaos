using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ «ПРОСТОЙ UI». HUD на IMGUI (работает без настройки Canvas/EventSystem):
    /// счётчики ОХ, полоса Уровня Угрозы, таймер, задание, выносливость, прогресс эвакуации,
    /// всплывающие «+10 ОХ» над объектами, лента событий, крупные сообщения, экран старта и паузы.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        class WorldPopup { public Vector3 pos; public string text; public Color color; public float t; }
        class Msg { public string text; public Color color; public float t; }

        readonly List<WorldPopup> _popups = new List<WorldPopup>();
        readonly List<Msg> _feed = new List<Msg>();
        Msg _big;
        Msg _toast;
        bool _showHelp = true;

        GUIStyle _label, _labelBig, _labelHuge, _labelSmall, _popupStyle, _panel, _button, _center;
        float _scale = 1f;

        void Awake() { Instance = this; }

        // ------------------------------------------------------------------ Статический API
        public static void Popup(Vector3 worldPos, string text, PC color)
        {
            if (Instance == null) return;
            Instance._popups.Add(new WorldPopup { pos = worldPos, text = text, color = Palette.Get(color), t = 0f });
            if (Instance._popups.Count > 40) Instance._popups.RemoveAt(0);
        }

        public static void Feed(string text)
        {
            if (Instance == null) return;
            Instance._feed.Insert(0, new Msg { text = text, color = Color.white, t = 0f });
            if (Instance._feed.Count > 6) Instance._feed.RemoveAt(Instance._feed.Count - 1);
        }

        public static void Big(string text, PC color = PC.Yellow)
        {
            if (Instance == null) return;
            Instance._big = new Msg { text = text, color = Palette.Get(color), t = 0f };
        }

        public static void Toast(string text)
        {
            if (Instance == null) return;
            Instance._toast = new Msg { text = text, color = Color.white, t = 0f };
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].t += dt;
                _popups[i].pos += Vector3.up * dt * 1.2f;
                if (_popups[i].t > 1.4f) _popups.RemoveAt(i);
            }
            foreach (var f in _feed) f.t += dt;
            _feed.RemoveAll(f => f.t > 6f);
            if (_big != null) { _big.t += dt; if (_big.t > 3f) _big = null; }
            if (_toast != null) { _toast.t += dt; if (_toast.t > 2f) _toast = null; }
            if (InputReader.HelpPressed) _showHelp = !_showHelp;
        }

        // ------------------------------------------------------------------ Отрисовка
        void InitStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
            _label.normal.textColor = Color.white;
            _labelSmall = new GUIStyle(_label) { fontSize = 17, fontStyle = FontStyle.Normal };
            _labelBig = new GUIStyle(_label) { fontSize = 30 };
            _labelHuge = new GUIStyle(_label) { fontSize = 46, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _popupStyle = new GUIStyle(_label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            _panel = new GUIStyle(GUI.skin.box);
            _button = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
        }

        public GUIStyle ButtonStyle { get { InitStyles(); return _button; } }
        public GUIStyle LabelStyle { get { InitStyles(); return _label; } }
        public GUIStyle SmallStyle { get { InitStyles(); return _labelSmall; } }
        public GUIStyle BigStyle { get { InitStyles(); return _labelBig; } }
        public GUIStyle CenterStyle { get { InitStyles(); return _center; } }
        public float Scale => _scale;

        public static void Rect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Shadowed(Rect r, string text, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, color.a * 0.75f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        void OnGUI()
        {
            InitStyles();
            _scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_scale, _scale, 1f));
            float W = Screen.width / _scale, H = 1080f;

            var flow = GameFlow.Instance;
            var chaos = ChaosManager.Instance;
            var bird = BirdController.Instance;

            DrawPopups();

            if (flow != null && (flow.State == FlowState.Playing || flow.State == FlowState.Caught || flow.State == FlowState.Paused))
            {
                DrawTopLeft(flow, chaos);
                DrawHeat(W, chaos);
                DrawQuest(W, flow, bird);
                DrawBottom(W, H, bird);
                DrawFeed(W);
                if (_showHelp) DrawHelp(H);
            }

            if (_big != null && flow != null && (flow.State == FlowState.Playing || flow.State == FlowState.Caught))
            {
                float a = Mathf.Clamp01(3f - _big.t);
                float pop = 1f + Mathf.Max(0f, 0.25f - _big.t) * 1.2f;
                var c = _big.color; c.a = a;
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(Vector2.one * pop, new Vector2(Screen.width / 2f, Screen.height * 0.3f));
                Shadowed(new Rect(W / 2 - 600, 230, 1200, 160), _big.text, _labelHuge, c);
                GUI.matrix = m;
            }

            if (flow != null && flow.State == FlowState.Intro) DrawIntro(W, H, flow);
            if (flow != null && flow.State == FlowState.Paused) DrawPause(W, H, flow);
        }

        void DrawPopups()
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var p in _popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.pos);
                if (sp.z < 0) continue;
                float x = sp.x / _scale, y = (Screen.height - sp.y) / _scale;
                var c = p.color; c.a = Mathf.Clamp01(1.4f - p.t);
                Shadowed(new Rect(x - 150, y - 20, 300, 40), p.text, _popupStyle, c);
            }
        }

        void DrawTopLeft(GameFlow flow, ChaosManager chaos)
        {
            Rect(new Rect(20, 20, 360, 150), new Color(0, 0, 0, 0.45f));
            int m = Mathf.FloorToInt(flow.TimeLeft / 60f), s = Mathf.FloorToInt(flow.TimeLeft % 60f);
            Color timeCol = flow.TimeLeft < 30f && Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f ? Palette.Get(PC.Red) : Color.white;
            Shadowed(new Rect(36, 28, 340, 34), $"Раунд {RunData.Round}", _label, Color.white);
            Shadowed(new Rect(220, 28, 150, 34), $"{m}:{s:00}", _labelBig, timeCol);
            Shadowed(new Rect(36, 70, 340, 30), $"Кошелёк: {RunData.Wallet} ОХ", _label, Palette.Get(PC.Gold));
            int unb = chaos != null ? chaos.RoundChaos : 0;
            Shadowed(new Rect(36, 104, 340, 30), $"В зобу: {unb} ОХ", _label, Palette.Get(PC.Yellow));
            Shadowed(new Rect(36, 134, 340, 26), "не сохранено, пока не эвакуируешься", _labelSmall, new Color(1, 1, 1, 0.7f));
        }

        void DrawHeat(float W, ChaosManager chaos)
        {
            if (chaos == null) return;
            float w = 560, x = W / 2 - w / 2, y = 22;
            Rect(new Rect(x - 10, y - 6, w + 20, 96), new Color(0, 0, 0, 0.45f));
            Shadowed(new Rect(x, y, w, 30), $"УРОВЕНЬ УГРОЗЫ {chaos.HeatLevel}: {ChaosManager.LevelName(chaos.HeatLevel)}", _label, Palette.Get(ChaosManager.LevelColor(chaos.HeatLevel)));
            float segW = (w - 18) / 4f;
            for (int i = 1; i <= 4; i++)
            {
                Rect r = new Rect(x + (i - 1) * (segW + 6), y + 38, segW, 22);
                Color baseC = Palette.Get(ChaosManager.LevelColor(i));
                Rect(r, new Color(baseC.r * 0.3f, baseC.g * 0.3f, baseC.b * 0.3f, 0.9f));
                float fill = i < chaos.HeatLevel ? 1f : (i == chaos.HeatLevel ? (i == 4 ? 1f : chaos.LevelProgress) : 0f);
                if (fill > 0f) Rect(new Rect(r.x, r.y, r.width * fill, r.height), baseC);
                Shadowed(new Rect(r.x, r.y + 22, r.width, 24), ShortName(i), _labelSmall, new Color(1, 1, 1, i <= chaos.HeatLevel ? 1f : 0.5f));
            }
        }

        static string ShortName(int i)
        {
            switch (i) { case 1: return "1 прохожие"; case 2: return "2 дворники"; case 3: return "3 охрана"; default: return "4 спецназ"; }
        }

        void DrawQuest(float W, GameFlow flow, BirdController bird)
        {
            float w = 430, x = W - w - 20;
            Rect(new Rect(x, 20, w, 190), new Color(0, 0, 0, 0.45f));
            Shadowed(new Rect(x + 14, 26, w - 20, 30), flow.QuestDone ? "ЗАДАНИЕ ВЫПОЛНЕНО" : "ЗАДАНИЕ:", _label,
                flow.QuestDone ? Palette.Get(PC.Green) : Palette.Get(PC.Yellow));
            var wrap = new GUIStyle(_labelSmall) { wordWrap = true };
            string q = flow.QuestDone ? "Лети в кормушку и посиди там, чтобы эвакуироваться. Или рискни и пошкодь ещё!" : flow.QuestText;
            Shadowed(new Rect(x + 14, 58, w - 24, 50), q, wrap, Color.white);

            float y = 112;
            if (bird != null)
            {
                if (flow.QuestItem != null && !flow.QuestDone)
                {
                    float d = Vector3.Distance(bird.transform.position, flow.QuestItem.transform.position);
                    Shadowed(new Rect(x + 14, y, w, 26), $"До цели: {d:0} м", _labelSmall, Palette.Get(PC.Yellow)); y += 24;
                }
                var evac = EvacuationManager.Instance;
                if (evac != null && evac.feeder != null)
                {
                    float d = Vector3.Distance(bird.transform.position, evac.feeder.position);
                    Shadowed(new Rect(x + 14, y, w, 26), $"До кормушки: {d:0} м", _labelSmall, Palette.Get(PC.SkyBlue)); y += 24;
                }
                string cargo = bird.Carried != null ? $"В клюве: {bird.Carried.displayName} ({bird.Carried.mass:0.#} кг)" : "В клюве: пусто";
                Shadowed(new Rect(x + 14, y, w, 26), cargo, _labelSmall, Color.white);
            }

            // Перки
            if (RunData.Owned.Count > 0)
            {
                float py = 220;
                Rect(new Rect(x, py, w, 30 + 24 * RunData.Owned.Count), new Color(0, 0, 0, 0.35f));
                Shadowed(new Rect(x + 14, py + 4, w, 26), "Модификаторы:", _labelSmall, Palette.Get(PC.Lavender));
                int i = 0;
                foreach (var id in RunData.Owned)
                {
                    var info = Modifiers.Get(id);
                    string extra = "";
                    if (id == ModifierId.BattleCry && ModifierEffectHandler.Instance != null)
                        extra = ModifierEffectHandler.Instance.CryCooldownLeft > 0 ? $"  ({ModifierEffectHandler.Instance.CryCooldownLeft:0} с)" : "  (готов)";
                    Shadowed(new Rect(x + 24, py + 28 + i * 24, w, 26), "• " + info.title + extra, _labelSmall, Palette.Get(info.color));
                    i++;
                }
            }
        }

        void DrawBottom(float W, float H, BirdController bird)
        {
            if (bird != null)
            {
                float w = 300, x = 20, y = H - 60;
                Rect(new Rect(x, y, w, 26), new Color(0, 0, 0, 0.5f));
                float f = bird.Stamina / bird.maxStamina;
                Rect(new Rect(x + 3, y + 3, (w - 6) * f, 20), f < 0.25f ? Palette.Get(PC.Red) : Palette.Get(PC.SkyBlue));
                Shadowed(new Rect(x, y - 30, w, 28), "Выносливость", _labelSmall, Color.white);
            }

            var evac = EvacuationManager.Instance;
            var flow = GameFlow.Instance;
            if (evac != null && evac.BirdInZone && flow != null && flow.IsPlaying)
            {
                float w = 560, x = W / 2 - w / 2, y = H - 190;
                Rect(new Rect(x - 10, y - 44, w + 20, 90), new Color(0, 0, 0, 0.5f));
                if (flow.QuestDone)
                {
                    Shadowed(new Rect(x, y - 40, w, 34), "ЭВАКУАЦИЯ...", _label, Palette.Get(PC.Green));
                    Rect(new Rect(x, y, w, 28), new Color(0.1f, 0.2f, 0.1f, 0.9f));
                    Rect(new Rect(x, y, w * evac.Progress, 28), Palette.Get(PC.Green));
                }
                else
                {
                    Shadowed(new Rect(x, y - 40, w, 34), "Кормушка: здесь безопасно", _label, Palette.Get(PC.SkyBlue));
                    Shadowed(new Rect(x, y - 4, w, 30), "Эвакуация откроется после выполнения задания", _labelSmall, Color.white);
                }
            }

            if (_toast != null)
                Shadowed(new Rect(W / 2 - 400, H - 100, 800, 34), _toast.text, _center, new Color(1, 1, 1, Mathf.Clamp01(2f - _toast.t)));
        }

        void DrawFeed(float W)
        {
            float x = W - 450, y = 420;
            for (int i = 0; i < _feed.Count; i++)
            {
                var f = _feed[i];
                var c = Palette.Get(PC.Yellow); c.a = Mathf.Clamp01(6f - f.t);
                Shadowed(new Rect(x, y + i * 28, 430, 28), f.text, _labelSmall, c);
            }
        }

        void DrawHelp(float H)
        {
            string t = "<b>W/S</b> вперёд/назад   <b>A/D, мышь</b> поворот   <b>Пробел</b> взмах (вверх)   <b>Ctrl</b> вниз   <b>Shift</b> рывок\n" +
                       "<b>E</b> схватить/бросить   <b>ЛКМ / F</b> помёт   <b>Q</b> крик (перк)   <b>Колесо</b> камера   <b>Esc</b> пауза   <b>H</b> скрыть подсказку";
            Rect(new Rect(340, H - 74, 1240, 62), new Color(0, 0, 0, 0.35f));
            GUI.Label(new Rect(352, H - 72, 1240, 62), t, _labelSmall);
        }

        void DrawIntro(float W, float H, GameFlow flow)
        {
            Rect(new Rect(0, 0, W, H), new Color(0.05f, 0.07f, 0.12f, 0.78f));
            float w = 1000, x = W / 2 - w / 2;
            Shadowed(new Rect(x, 110, w, 90), "BIRD CHAOS", new GUIStyle(_labelHuge) { fontSize = 84 }, Palette.Get(PC.Yellow));
            Shadowed(new Rect(x, 200, w, 40), "Украл, нашкодил, улетел!", _center, Color.white);
            Shadowed(new Rect(x, 270, w, 44), $"Раунд {RunData.Round}   •   Кошелёк: {RunData.Wallet} ОХ", new GUIStyle(_labelBig) { alignment = TextAnchor.MiddleCenter }, Palette.Get(PC.Gold));
            Shadowed(new Rect(x, 330, w, 70), "Задание: " + flow.QuestText, _center, Palette.Get(PC.Yellow));
            string rules =
                "Пакости приносят Очки Хаоса, но поднимают Уровень Угрозы: прохожие → дворники и бабки → охрана с сачками → дроны спецназа.\n" +
                "ОХ сохраняются только при эвакуации в кормушку. Поймали — всё несохранённое сгорает.\n" +
                "Выполнил задание — можно улетать. Или рискнуть ещё ради очков?";
            Shadowed(new Rect(x, 410, w, 160), rules, new GUIStyle(_center) { fontSize = 20, fontStyle = FontStyle.Normal }, Color.white);
            if (RunData.Owned.Count > 0)
            {
                var names = new List<string>();
                foreach (var id in RunData.Owned) names.Add(Modifiers.Get(id).title);
                Shadowed(new Rect(x, 570, w, 40), "Модификаторы: " + string.Join(", ", names), _center, Palette.Get(PC.Lavender));
            }
            if (GUI.Button(new Rect(W / 2 - 180, 650, 360, 70), "ВЫЛЕТ! (Пробел)", _button)) flow.BeginRound();
            DrawHelpCentered(W, H);
        }

        void DrawHelpCentered(float W, float H)
        {
            string t = "W/S — вперёд/назад,  A/D и мышь — поворот,  Пробел — взмах,  Ctrl — вниз,  Shift — рывок\n" +
                       "E — схватить/бросить,  ЛКМ или F — помёт,  Q — боевой крик (перк),  Esc — пауза,  F5 — новый забег";
            Shadowed(new Rect(W / 2 - 600, H - 160, 1200, 80), t, new GUIStyle(_center) { fontSize = 19, fontStyle = FontStyle.Normal }, new Color(1, 1, 1, 0.85f));
        }

        void DrawPause(float W, float H, GameFlow flow)
        {
            Rect(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            Shadowed(new Rect(W / 2 - 300, 300, 600, 80), "ПАУЗА", _labelHuge, Color.white);
            if (GUI.Button(new Rect(W / 2 - 180, 420, 360, 64), "Продолжить (Esc)", _button)) flow.SetState(FlowState.Playing);
            if (GUI.Button(new Rect(W / 2 - 180, 500, 360, 64), "Новый забег (F5)", _button)) flow.RestartRun();
        }
    }
}
