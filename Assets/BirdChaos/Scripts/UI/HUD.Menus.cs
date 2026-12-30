using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BirdChaos
{
    /// <summary>Экраны поверх игры: главное меню, пауза, настройки, управление, брифинг, итоги раунда и магазин.</summary>
    public partial class HUD
    {
        enum MenuPanel { None, Settings, Controls, Restart, MainMenu }
        static readonly string[] ModeNames = { "В окне", "Без рамки", "Полный экран" };
        readonly List<Vector2Int> _sizes = new List<Vector2Int>();
        MenuPanel _panel; int _sizeIndex, _mode, _previousMode; Vector2Int _previousSize; float _displayDeadline, _sensitivity;
        string _key; Label _countdown;

        public bool HasMenuPanel => _panel != MenuPanel.None;
        public void ConfirmRestart() => _panel = MenuPanel.Restart;
        public void ConfirmMainMenu() => _panel = MenuPanel.MainMenu;
        public void BackFromPanel() { if (_displayDeadline > 0f) RevertDisplay(); else _panel = MenuPanel.None; }

        public static IconKind PerkIcon(ModifierId id)
        {
            switch (id) { case ModifierId.SteelBeak: return IconKind.Beak; case ModifierId.AcidPoop: return IconKind.Drop; case ModifierId.WideWings: return IconKind.Wings; case ModifierId.QuietFeathers: return IconKind.Mute; case ModifierId.FastFeeder: return IconKind.Bolt; default: return IconKind.Shout; }
        }
        public static Color PerkColor(ModifierId id) => Ui.Of(Modifiers.Get(id).color);

        // Экран перестраивается, только когда меняется то, что на нём показано
        void UpdateScreens(GameFlow flow)
        {
            if (_countdown != null && _displayDeadline > 0f) _countdown.text = $"Вернётся само через {Mathf.CeilToInt(_displayDeadline - Time.realtimeSinceStartup)} с";
            string key = $"{flow.State}|{_panel}|{_displayDeadline > 0f}|{RunData.Wallet}|{RunData.Owned.Count}|{flow.QuestText}";
            if (_panel == MenuPanel.Settings) key += $"|{_mode}|{_sizeIndex}";
            if (key == _key) return;
            bool fresh = _key == null || _key.Split('|')[0] != flow.State.ToString() || _key.Split('|')[1] != _panel.ToString();
            _key = key; _screen.Clear(); _countdown = null;
            var s = _screen; s.style.backgroundColor = Color.clear;
            switch (_panel)
            {
                case MenuPanel.Settings: Settings(Side(s, flow)); break;
                case MenuPanel.Controls: Controls(Side(s, flow)); break;
                case MenuPanel.Restart: case MenuPanel.MainMenu: Confirm(Side(s, flow), flow); break;
                default:
                    switch (flow.State)
                    {
                        case FlowState.MainMenu: Main(Side(s, flow), flow); break;
                        case FlowState.Paused: Pause(Side(s, flow), flow); break;
                        case FlowState.Intro: Briefing(s, flow); break;
                        case FlowState.RoundSummary: Summary(s, flow); break;
                        case FlowState.Shop: Shop(s, flow); break;
                    }
                    break;
            }
            if (fresh && s.childCount > 0) s.experimental.animation.Start(0f, 1f, 220, (e, v) => e.style.opacity = v);
            else s.style.opacity = 1f;
        }

        static Texture2D _grad;
        VisualElement Side(VisualElement s, GameFlow flow)
        {
            if (_grad == null)
            {
                _grad = new Texture2D(128, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 128; x++) { float t = 1f - x / 127f; _grad.SetPixel(x, 0, new Color(1, 1, 1, t * t * (3 - 2 * t))); }
                _grad.Apply();
            }
            if (flow.State != FlowState.MainMenu) s.style.backgroundColor = Ui.A(Ui.Ink, .5f);
            var g = Ui.Abs(Ui.Box(s), 0, 0, float.NaN, 0); g.style.width = 1150; g.style.backgroundImage = _grad; g.style.unityBackgroundImageTintColor = Ui.A(Ui.Ink, .93f);
            var c = Ui.Abs(Ui.Box(s), 110, 0, float.NaN, 0); c.style.width = 680; c.style.justifyContent = Justify.Center;
            return c;
        }

        Label Title(VisualElement p, string t, float size = 86, Color? c = null)
        {
            var l = Ui.Shadow(Ui.Text(p, t, size, c ?? Ui.Paper)); l.style.marginBottom = 30; l.style.rotate = new Rotate(-2f); l.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); return l;
        }

        void Main(VisualElement c, GameFlow flow)
        {
            var logo = Ui.Box(c); logo.style.rotate = new Rotate(-4f); logo.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); logo.style.marginBottom = 14;
            var a = Ui.Shadow(Ui.Text(logo, "BIRD", 168, Ui.Paper), .9f); a.style.height = 150; a.style.letterSpacing = -4;
            var b = Ui.Shadow(Ui.Text(logo, "CHAOS", 168, Ui.Yellow), .9f); b.style.height = 168; b.style.letterSpacing = -4; b.style.marginLeft = 34;
            var t = Ui.Shadow(Ui.Text(c, "Украл, нашкодил, улетел!", 31, Ui.Dim, false)); t.style.marginBottom = 40;
            Ui.Btn(c, "Играть", IconKind.Play, () => flow.SetState(FlowState.Intro), true, 460, 82, 34);
            Ui.Btn(c, "Настройки", IconKind.Gear, OpenSettings); Ui.Btn(c, "Управление", IconKind.Keys, () => _panel = MenuPanel.Controls);
            Ui.Btn(c, "Выход", IconKind.Exit, Quit);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Pause(VisualElement c, GameFlow flow)
        {
            Title(c, "Пауза");
            Ui.Btn(c, "Продолжить", IconKind.Play, () => flow.SetState(FlowState.Playing), true, 460, 82, 34);
            Ui.Btn(c, "Настройки", IconKind.Gear, OpenSettings); Ui.Btn(c, "Управление", IconKind.Keys, () => _panel = MenuPanel.Controls);
            Ui.Btn(c, "Начать заново", IconKind.Restart, ConfirmRestart); Ui.Btn(c, "В главное меню", IconKind.Exit, ConfirmMainMenu);
        }

        void Confirm(VisualElement c, GameFlow flow)
        {
            bool menu = _panel == MenuPanel.MainMenu; Title(c, menu ? "Выйти в меню?" : "Начать заново?", 74);
            var t = Ui.Text(c, "Очки и купленные модификаторы пропадут.", 29, Ui.Dim, false); t.style.marginBottom = 38;
            Ui.Btn(c, menu ? "Выйти в меню" : "Начать заново", menu ? IconKind.Exit : IconKind.Restart, () => flow.RestartRun(menu)); Ui.Btn(c, "Остаться", IconKind.Play, BackFromPanel, true);
        }

        void Controls(VisualElement c)
        {
            Title(c, "Управление", 74);
            void R(string text, params string[] keys)
            {
                var r = Ui.Row(c); r.style.marginBottom = 15; var k = Ui.Row(r); k.style.width = 290; foreach (var q in keys) Ui.Key(k, q, 46); Ui.Text(r, text, 28, Ui.Paper, false);
            }
            R("лететь вперёд и назад", "W", "S"); R("поворот, можно мышью", "A", "D"); R("взмах, набрать высоту", "Пробел"); R("снизиться, пикировать", "Ctrl"); R("рывок", "Shift");
            R("схватить или бросить", "E"); R("сбросить помёт", "F", "ЛКМ"); R("боевой крик, если куплен", "Q"); R("пауза", "Esc"); R("дальность камеры", "Колесо");
            var b = Ui.Btn(c, "Назад", IconKind.Exit, BackFromPanel, true); b.style.marginTop = 22;
        }

        // ------------------------------------------------------------------ настройки
        void OpenSettings() { _panel = MenuPanel.Settings; _mode = DisplayOptions.CurrentMode; _sensitivity = InputReader.MouseSensitivity; RefreshSizes(DisplayOptions.CurrentSize); }

        void RefreshSizes(Vector2Int selected)
        {
            _sizes.Clear();
            foreach (var r in Screen.resolutions) { var z = new Vector2Int(r.width, r.height); if (!_sizes.Contains(z)) _sizes.Add(z); }
            var desktop = Screen.currentResolution;
            foreach (var z in new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) }) if (z.x <= desktop.width && z.y <= desktop.height && !_sizes.Contains(z)) _sizes.Add(z);
            if (!_sizes.Contains(selected)) _sizes.Add(selected);
            _sizes.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            _sizeIndex = _sizes.IndexOf(selected);
        }

        void PreviewDisplay(Vector2Int size, int mode) { _previousSize = DisplayOptions.CurrentSize; _previousMode = DisplayOptions.CurrentMode; DisplayOptions.Apply(size, mode); _displayDeadline = Time.realtimeSinceStartup + 15f; }
        void RevertDisplay() { _displayDeadline = 0f; DisplayOptions.Apply(_previousSize, _previousMode); _mode = _previousMode; RefreshSizes(_previousSize); }

        void Settings(VisualElement c)
        {
            if (_displayDeadline > 0f)
            {
                Title(c, "Оставить так?", 74); _countdown = Ui.Text(c, "", 29, Ui.Dim, false); _countdown.style.marginBottom = 38;
                Ui.Btn(c, "Оставить", IconKind.Check, () => { DisplayOptions.SaveDisplay(_sizes[_sizeIndex], _mode); _displayDeadline = 0f; }, true); Ui.Btn(c, "Вернуть как было", IconKind.Restart, RevertDisplay);
                return;
            }
            Title(c, "Настройки", 74);
            void Choice(string label, string value, System.Action<int> step)
            {
                var r = Ui.Row(c); r.style.marginBottom = 16; var l = Ui.Text(r, label, 28, Ui.Paper, false); l.style.width = 210;
                Ui.Btn(r, "‹", null, () => step(-1), false, 56, 56, 32).style.marginBottom = 0; var v = Ui.Text(r, value, 28, Ui.Yellow, true, TextAnchor.MiddleCenter); v.style.width = 280; Ui.Btn(r, "›", null, () => step(1), false, 56, 56, 32).style.marginBottom = 0;
            }
            Choice("Экран", ModeNames[_mode], d => _mode = (_mode + d + ModeNames.Length) % ModeNames.Length);
            var z = _sizes[_sizeIndex]; Choice("Разрешение", $"{z.x} × {z.y}", d => _sizeIndex = (_sizeIndex + d + _sizes.Count) % _sizes.Count);
            var sr = Ui.Row(c); sr.style.marginBottom = 34; sr.style.marginTop = 6; Ui.Text(sr, "Мышь", 28, Ui.Paper, false).style.width = 210;
            var sl = new Slider(.25f, 3f) { value = _sensitivity, focusable = false }; sl.style.width = 340; sl.style.height = 40; sr.Add(sl); var sv = Ui.Text(sr, _sensitivity.ToString("0.0"), 28, Ui.Yellow); sv.style.marginLeft = 18;
            StyleSlider(sl); sl.RegisterValueChangedCallback(e => { _sensitivity = e.newValue; sv.text = _sensitivity.ToString("0.0"); });
            Ui.Btn(c, "Применить", IconKind.Check, () => { DisplayOptions.SaveSensitivity(_sensitivity); var n = _sizes[_sizeIndex]; if (n != DisplayOptions.CurrentSize || _mode != DisplayOptions.CurrentMode) PreviewDisplay(n, _mode); else Applied(); }, true);
            Ui.Btn(c, "Сбросить", IconKind.Restart, () =>
            {
                _sensitivity = 1f; DisplayOptions.SaveSensitivity(1f); var d = Screen.currentResolution; _mode = 1; RefreshSizes(new Vector2Int(d.width, d.height)); _key = null;
                if (_sizes[_sizeIndex] != DisplayOptions.CurrentSize || _mode != DisplayOptions.CurrentMode) PreviewDisplay(_sizes[_sizeIndex], _mode);
            });
            Ui.Btn(c, "Назад", IconKind.Exit, BackFromPanel);
        }
        void Applied() => _panel = MenuPanel.None;

        static void StyleSlider(Slider s)
        {
            var track = s.Q("unity-tracker"); var knob = s.Q("unity-dragger"); var edge = s.Q("unity-dragger-border"); if (edge != null) edge.style.display = DisplayStyle.None;
            if (track != null) { Ui.Border(Ui.Round(track, 6), 0, Color.clear); track.style.height = 12; track.style.backgroundColor = Ui.A(Ui.Paper, .28f); track.style.top = 14; track.style.marginTop = 0; }
            if (knob != null) { Ui.Border(Ui.Round(knob, 15), 0, Color.clear); knob.style.width = 30; knob.style.height = 30; knob.style.backgroundColor = Ui.Yellow; knob.style.top = 5; knob.style.marginTop = 0; }
        }

        // ------------------------------------------------------------------ брифинг
        void Briefing(VisualElement s, GameFlow flow)
        {
            s.style.backgroundColor = Ui.A(Ui.Ink, .60f);
            var c = Ui.Fill(Ui.Box(s)); c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center;
            Ui.Shadow(Ui.Text(c, "РАУНД " + RunData.Round, 34, Ui.Yellow, true, TextAnchor.MiddleCenter)).style.letterSpacing = 6;
            var d = Ui.Border(Ui.Round(Ui.Size(Ui.Box(c), 290, 290), 145), 8, Ui.Yellow); d.style.backgroundColor = Ui.A(Ui.Ink2, .95f); d.style.marginTop = 18; d.style.marginBottom = 14; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
            if (flow.QuestItem != null) { var i = Ui.Size(Ui.Box(d), 250, 250); i.style.backgroundImage = FoodIcon.Get(flow.QuestItem); i.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); Ui.Pop(i, .3f, 520); }
            else d.Add(Ui.Size(new Icon(IconKind.Feather, Ui.Yellow), 150, 150));
            var t = Title(c, flow.QuestItem != null ? "Укради: " + flow.QuestItem.displayName.ToLower() : "Набери 40 очков", 78); t.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50)); t.style.marginBottom = 34;
            var r = Ui.Row(c, Align.Stretch); r.style.marginBottom = 40;
            void Tip(IconKind k, Color col, string text)
            {
                var b = Ui.Pad(Ui.Round(Ui.Box(r), 22), 24, 22); b.style.width = 300; b.style.marginLeft = b.style.marginRight = 11; b.style.backgroundColor = Ui.A(Ui.Ink2, .92f); b.style.alignItems = Align.Center;
                b.Add(Ui.Size(new Icon(k, col), 58, 58)); var l = Ui.Text(b, text, 24, Ui.Paper, false, TextAnchor.UpperCenter); l.style.whiteSpace = WhiteSpace.Normal; l.style.marginTop = 14;
            }
            Tip(IconKind.Star, Ui.Yellow, "Пакости дают очки, но растут звёзды розыска"); Tip(IconKind.Net, Ui.Coral, "Поймают — очки и добыча сгорят"); Tip(IconKind.Home, Ui.Mint, "Вернёшься в кормушку — всё твоё");
            var go = Ui.Btn(c, "Вылет!", IconKind.Wings, flow.BeginRound, true, 400, 86, 38); var hint = Ui.Row(c); Ui.Key(hint, "Пробел", 34); Ui.Text(hint, "тоже подойдёт", 22, Ui.Dim, false);
        }

        // ------------------------------------------------------------------ итоги
        void Summary(VisualElement s, GameFlow flow)
        {
            var st = flow.Stats; bool ok = st.result == "Эвакуация"; s.style.backgroundColor = Ui.A(Ui.Ink, .84f);
            var c = Ui.Fill(Ui.Box(s)); c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center;
            var t = Title(c, ok ? "Улетели!" : "Время вышло", 120, ok ? Ui.Mint : Ui.Coral); t.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50)); t.style.marginBottom = 6; Ui.Pop(t, 1.6f, 380);
            Ui.Text(c, ok ? "Добыча в кормушке, очки твои" : "Не успели вернуться, очки сгорели", 30, Ui.Dim, false);
            var row = Ui.Row(c); row.style.marginTop = 26; row.style.marginBottom = 26; row.Add(Ui.Size(new Icon(IconKind.Feather, Ui.Yellow), 110, 110));
            var n = Ui.Text(row, "0", 170, Ui.Yellow); n.style.marginLeft = 22; int bank = flow.LastBanked; n.experimental.animation.Start(0f, 1f, 1100, (e, v) => ((Label)e).text = "+" + Mathf.RoundToInt(bank * v)).Ease(UnityEngine.UIElements.Experimental.Easing.OutCubic);
            var g = Ui.Row(c, Align.Stretch); g.style.marginBottom = 44;
            void Tile(IconKind k, Color col, string v, string label)
            {
                var b = Ui.Pad(Ui.Round(Ui.Box(g), 22), 18, 22); b.style.width = 236; b.style.marginLeft = b.style.marginRight = 10; b.style.backgroundColor = Ui.A(Ui.Ink2, .96f); b.style.alignItems = Align.Center;
                b.Add(Ui.Size(new Icon(k, col), 44, 44)); Ui.Text(b, v, 48, Ui.Paper, true, TextAnchor.MiddleCenter).style.marginTop = 8; Ui.Text(b, label, 22, Ui.Dim, false, TextAnchor.MiddleCenter);
            }
            string T(float x) => $"{(int)x / 60}:{(int)x % 60:00}";
            Tile(st.questDone ? IconKind.Check : IconKind.Lock, st.questDone ? Ui.Mint : Ui.Coral, st.questDone ? "+" + flow.questBonus : "нет", "задание"); Tile(IconKind.Star, Ui.Yellow, st.maxHeat.ToString(), "звёзд розыска"); Tile(IconKind.Skull, Ui.Orange, st.chaosAfterQuest.ToString(), "очков на риске");
            Tile(IconKind.Net, Ui.Coral, st.timesCaught.ToString(), "раз поймали"); Tile(IconKind.Feather, Ui.Lilac, st.chaosLost.ToString(), "очков сгорело"); Tile(IconKind.Clock, Ui.Sky, T(st.duration), "в полёте");
            var bs = Ui.Row(c); Ui.Btn(bs, "На птичий рынок", IconKind.Feather, flow.OpenShop, true, 440, 82, 32).style.marginRight = 18; Ui.Btn(bs, "В меню", IconKind.Exit, ConfirmMainMenu, false, 250, 82, 28);
        }

        // ------------------------------------------------------------------ магазин
        void Shop(VisualElement s, GameFlow flow)
        {
            s.style.backgroundColor = Ui.A(Ui.Ink, .88f);
            var c = Ui.Fill(Ui.Box(s)); c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center;
            var head = Ui.Row(c); head.style.width = 1540; head.style.justifyContent = Justify.SpaceBetween; head.style.marginBottom = 22; Title(head, "Птичий рынок", 88).style.marginBottom = 0;
            var w = Ui.Pad(Ui.Round(Ui.Row(head), 34), 28, 0); w.style.height = 78; w.style.backgroundColor = Ui.A(Ui.Ink2, .98f); w.Add(Ui.Size(new Icon(IconKind.Feather, Ui.Yellow), 44, 44)); Ui.Text(w, RunData.Wallet.ToString(), 50, Ui.Yellow).style.marginLeft = 14;
            for (int row = 0; row < 2; row++)
            {
                var r = Ui.Row(c, Align.Stretch); r.style.marginBottom = 20;
                for (int i = row * 3; i < row * 3 + 3 && i < Modifiers.All.Length; i++) Card(r, Modifiers.All[i], i + 1);
            }
            var bs = Ui.Row(c); bs.style.marginTop = 12; Ui.Btn(bs, $"Раунд {RunData.Round + 1}", IconKind.Play, flow.NextRound, true, 400, 82, 34).style.marginRight = 18; Ui.Btn(bs, "В меню", IconKind.Exit, ConfirmMainMenu, false, 250, 82, 28);
            Ui.Text(c, "Дальше розыск растёт быстрее, а охраны больше", 23, Ui.Dim, false);
        }

        void Card(VisualElement r, ModifierInfo m, int num)
        {
            bool own = RunData.Owned.Contains(m.id), can = !own && RunData.Wallet >= m.cost; Color col = PerkColor(m.id);
            var b = Ui.Pad(Ui.Border(Ui.Round(Ui.Box(r), 24), 4, own ? Ui.Mint : can ? Ui.A(col, .85f) : Ui.A(Ui.Paper, .12f)), 24, 22); b.pickingMode = PickingMode.Position; b.style.width = 500; b.style.height = 282; b.style.marginLeft = b.style.marginRight = 10; b.style.backgroundColor = Ui.A(Ui.Ink2, .97f);
            var top = Ui.Row(b); var d = Ui.Round(Ui.Size(Ui.Box(top), 84, 84), 42); d.style.backgroundColor = Ui.A(col, own || can ? .22f : .1f); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; d.style.marginRight = 18; d.Add(Ui.Size(new Icon(PerkIcon(m.id), own || can ? col : Ui.A(col, .5f)), 48, 48));
            var tt = Ui.Text(top, m.title.Replace(" (Q)", ""), 31, own || can ? Ui.Paper : Ui.Dim); tt.style.whiteSpace = WhiteSpace.Normal; tt.style.flexShrink = 1;
            if (m.active) { var k = Ui.Key(top, "Q", 36); k.style.marginLeft = 14; k.style.marginRight = 0; }
            var t = Ui.Text(b, m.description, 21, Ui.Dim, false, TextAnchor.UpperLeft); t.style.whiteSpace = WhiteSpace.Normal; t.style.marginTop = 12; t.style.flexGrow = 1;
            var f = Ui.Row(b); f.style.justifyContent = Justify.SpaceBetween;
            var p = Ui.Row(f); if (!own) { p.Add(Ui.Size(new Icon(IconKind.Feather, can ? Ui.Yellow : Ui.Coral), 30, 30)); Ui.Text(p, m.cost.ToString(), 34, can ? Ui.Yellow : Ui.Coral).style.marginLeft = 8; }
            if (own) { var o = Ui.Row(f); o.Add(Ui.Size(new Icon(IconKind.Check, Ui.Mint), 30, 30)); Ui.Text(o, "Куплено", 27, Ui.Mint).style.marginLeft = 10; }
            else if (can) { var bt = Ui.Btn(f, "Купить", null, () => ShopSystem.Instance.TryBuy(m.id), true, 180, 56, 26); bt.style.marginBottom = 0; }
            else Ui.Text(f, "не хватает " + (m.cost - RunData.Wallet), 23, Ui.Dim, false);
        }
    }
}
