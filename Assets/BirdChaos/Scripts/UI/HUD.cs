using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BirdChaos
{
    /// <summary>
    /// Интерфейс игры на UI Toolkit. Этот файл — экран во время полёта: карта с выносливостью, звёзды розыска,
    /// очки, таймер, задание с картинкой, подсказки по ситуации. Меню, брифинг, итоги и магазин — в HUD.Menus.cs.
    /// Другие системы пользуются только статическими методами Popup, Feed, Big и Toast.
    /// </summary>
    public partial class HUD : MonoBehaviour
    {
        public const string PanelResource = "BirdChaosUI";
        public static HUD Instance { get; private set; }

        class Pop { public Vector3 pos; public Label l; public float t; public float x; }

        VisualElement _root, _game, _screen, _vignette, _questCard, _questImg, _perks, _prompt, _bigBox, _feed, _evac, _edge;
        Label _questTitle, _questSub, _timer, _chaos, _wallet, _heatName, _toast, _bigTitle, _bigSub, _promptText, _evacText;
        VisualElement _timerBox, _promptKey, _toastBox;
        Icon _questCheck; Ring _evacRing, _cryRing;
        readonly Icon[] _stars = new Icon[4];
        Minimap _map;
        readonly List<Pop> _pops = new List<Pop>();
        float _bigT = 9f, _bigLen = 3f, _toastT = 9f, _heatT, _chaosShown, _hintT;
        int _level = 1, _chaosTarget, _hint, _shownSec = -1, _perkCount = -1; bool _questWas, _carryWas; string _promptWas;

        void Awake()
        {
            Instance = this;
            var go = new GameObject("UI"); go.transform.SetParent(transform, false); go.SetActive(false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = Resources.Load<PanelSettings>(PanelResource);
            if (doc.panelSettings == null) { Debug.LogError("[BirdChaos] Нет Resources/BirdChaosUI.asset: пересобери сцену через меню Bird Chaos."); return; }
            go.SetActive(true);
            _root = doc.rootVisualElement; _root.style.flexGrow = 1; _root.pickingMode = PickingMode.Ignore;
            BuildGame();
            _screen = Ui.Fill(Ui.Box(_root, "screen"));
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ сообщения от других систем
        public static void Popup(Vector3 worldPos, string text, PC color)
        {
            var h = Instance; if (h == null || h._game == null) return;
            bool score = text.EndsWith(" ОХ"); if (score) text = text.Substring(0, text.Length - 3);
            var l = Ui.Shadow(Ui.Abs(Ui.Text(h._game, text, score ? 44 : 32, Ui.Of(color), true, TextAnchor.MiddleCenter)), .9f);
            Ui.Size(l, 340, 60); h._game.Insert(0, l); Ui.Pop(l, 1.7f, 320);
            h._pops.Add(new Pop { pos = worldPos, l = l, x = Random.Range(-18f, 18f) });
            if (h._pops.Count > 24) { h._pops[0].l.RemoveFromHierarchy(); h._pops.RemoveAt(0); }
        }

        public static void Feed(string text)
        {
            var h = Instance; if (h == null || h._feed == null) return;
            int i = text.LastIndexOf('+');
            var r = Ui.Row(null); r.style.justifyContent = Justify.FlexEnd; r.style.marginBottom = 5;
            Ui.Shadow(Ui.Text(r, i > 0 ? text.Substring(0, i).Trim() : text, 23, Ui.Paper, false));
            if (i > 0) { var n = Ui.Shadow(Ui.Text(r, text.Substring(i), 25, Ui.Yellow)); n.style.marginLeft = 12; }
            h._feed.Insert(0, r);
            r.experimental.animation.Start(0f, 1f, 180, (e, v) => { e.style.opacity = v; e.style.translate = new Translate((1 - v) * 60, 0); });
            r.schedule.Execute(() => r.experimental.animation.Start(1f, 0f, 400, (e, v) => e.style.opacity = v).OnCompleted(r.RemoveFromHierarchy)).StartingIn(3600);
            while (h._feed.childCount > 4) h._feed.RemoveAt(h._feed.childCount - 1);
        }

        /// <summary>Крупное событие. Первая строка — заголовок, остальные — пояснение.</summary>
        public static void Big(string text, PC color = PC.Yellow)
        {
            var h = Instance; if (h == null || h._bigBox == null) return;
            int i = text.IndexOf('\n');
            h._bigTitle.text = i < 0 ? text : text.Substring(0, i); h._bigSub.text = i < 0 ? "" : text.Substring(i + 1);
            h._bigTitle.style.color = Ui.Of(color); h._bigTitle.style.fontSize = h._bigTitle.text.Length > 20 ? 62 : 92;
            h._bigT = 0f; h._bigLen = i < 0 ? 2.2f : 3.4f; Ui.Pop(h._bigBox, 1.5f, 300);
        }

        public static void Toast(string text)
        {
            var h = Instance; if (h == null || h._toast == null) return;
            h._toast.text = text; h._toastT = 0f; Ui.Pop(h._toastBox, 1.12f, 180);
        }

        // ------------------------------------------------------------------ построение
        void BuildGame()
        {
            _game = Ui.Fill(Ui.Box(_root, "game"));
            _vignette = Ui.Fill(Ui.Box(_game)); _vignette.style.backgroundImage = VignetteTex(); _vignette.style.unityBackgroundImageTintColor = new Color(0, 0, 0, .5f);

            // задание: картинка + одна строка
            _questCard = Ui.Abs(Ui.Row(_game), 40, 34);
            var disc = Ui.Border(Ui.Round(Ui.Size(Ui.Box(_questCard), 104, 104), 52), 4, Ui.Yellow);
            disc.style.backgroundColor = Ui.A(Ui.Ink, .78f); disc.style.alignItems = Align.Center; disc.style.justifyContent = Justify.Center; disc.style.marginRight = 18;
            _questImg = Ui.Size(Ui.Box(disc), 92, 92); _questImg.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            _questCheck = Ui.Size(new Icon(IconKind.Home, Ui.Mint), 54, 54); disc.Add(_questCheck);
            var qt = Ui.Box(_questCard);
            _questTitle = Ui.Shadow(Ui.Text(qt, "", 36, Ui.Paper)); _questSub = Ui.Shadow(Ui.Text(qt, "", 22, Ui.Dim, false)); _questSub.style.marginTop = 2;

            // таймер
            var top = Ui.Abs(Ui.Box(_game), 0, 30, 0); top.style.alignItems = Align.Center;
            _timerBox = Ui.Pad(Ui.Round(Ui.Row(top), 26), 24, 0); _timerBox.style.height = 54; _timerBox.style.backgroundColor = Ui.A(Ui.Ink, .62f);
            var ci = Ui.Size(new Icon(IconKind.Clock, Ui.Paper), 26, 26); ci.style.marginRight = 12; _timerBox.Add(ci);
            _timer = Ui.Text(_timerBox, "4:00", 32, Ui.Paper); _timer.style.minWidth = 74;

            // звёзды розыска и очки
            var tr = Ui.Abs(Ui.Box(_game), float.NaN, 30, 40); tr.style.alignItems = Align.FlexEnd;
            var sr = Ui.Row(tr);
            for (int i = 0; i < 4; i++) { _stars[i] = Ui.Size(new Icon(IconKind.Star, Ui.Yellow) { Fill01 = 0, Empty = new Color(.05f, .08f, .13f, .62f) }, 56, 56); _stars[i].style.marginLeft = 2; sr.Add(_stars[i]); }
            _heatName = Ui.Shadow(Ui.Text(tr, "", 24, Ui.Yellow)); _heatName.style.opacity = 0; _heatName.style.height = 32;
            var cr = Ui.Row(tr); var fi = Ui.Size(new Icon(IconKind.Feather, Ui.Yellow), 42, 42); fi.style.marginRight = 10; cr.Add(fi);
            _chaos = Ui.Shadow(Ui.Text(cr, "0", 62, Ui.Paper));
            _wallet = Ui.Shadow(Ui.Text(tr, "", 22, Ui.Dim, false));
            _feed = Ui.Box(tr); _feed.style.marginTop = 22; _feed.style.alignItems = Align.FlexEnd;

            // карта и модификаторы
            _map = Ui.Abs(new Minimap(), 26, float.NaN, float.NaN, 22); _game.Add(_map);
            _perks = Ui.Abs(Ui.Row(_game, Align.FlexEnd), 318, float.NaN, float.NaN, 40);

            // подсказка действия, эвакуация, сообщения
            var bot = Ui.Abs(Ui.Box(_game), 0, float.NaN, 0, 74); bot.style.alignItems = Align.Center;
            _evac = Ui.Box(bot); _evac.style.alignItems = Align.Center; _evac.style.marginBottom = 26;
            _evacRing = Ui.Size(new Ring { Width = 15, From = -90, Fg = Ui.Mint }, 150, 150); _evac.Add(_evacRing);
            var hi = Ui.Size(Ui.Abs(new Icon(IconKind.Home, Ui.Mint), 46, 44), 58, 58); _evacRing.Add(hi);
            _evacText = Ui.Shadow(Ui.Text(_evac, "Не улетай!", 32, Ui.Mint)); _evacText.style.marginTop = 8;
            _toastBox = Ui.Pad(Ui.Round(Ui.Box(bot), 18), 26, 11); _toastBox.style.backgroundColor = Ui.A(Ui.Ink, .8f); _toastBox.style.marginBottom = 16; _toast = Ui.Text(_toastBox, "", 25, Ui.Paper, false);
            _prompt = Ui.Row(bot); _prompt.style.height = 54; _promptKey = Ui.Row(_prompt); _promptText = Ui.Shadow(Ui.Text(_prompt, "", 31, Ui.Paper), .95f);

            _bigBox = Ui.Abs(Ui.Box(_game), 0, 210, 0); _bigBox.style.alignItems = Align.Center;
            _bigTitle = Ui.Shadow(Ui.Text(_bigBox, "", 92, Ui.Yellow, true, TextAnchor.MiddleCenter), .9f); _bigTitle.style.rotate = new Rotate(-2.5f);
            _bigSub = Ui.Shadow(Ui.Text(_bigBox, "", 32, Ui.Paper, false, TextAnchor.MiddleCenter), .95f); _bigSub.style.marginTop = 4;

            _edge = Ui.Size(Ui.Abs(new Icon(IconKind.Arrow, Ui.Yellow)), 46, 46); _game.Add(_edge);
        }

        // ------------------------------------------------------------------ обновление
        void Update()
        {
            if (_root == null) return;
            if (_displayDeadline > 0f && Time.realtimeSinceStartup >= _displayDeadline) RevertDisplay();
            var flow = GameFlow.Instance; if (flow == null) return;
            UpdateScreens(flow);
            bool play = !HasMenuPanel && (flow.State == FlowState.Playing || flow.State == FlowState.Caught);
            Ui.Show(_game, play);
            if (play && BirdController.Instance != null) Tick(flow, ChaosManager.Instance, BirdController.Instance, Time.unscaledDeltaTime);
        }

        void Tick(GameFlow flow, ChaosManager chaos, BirdController bird, float dt)
        {
            // задание
            bool carry = bird.Carried != null && bird.Carried == flow.QuestItem;
            if (flow.QuestItem != null && _questImg.style.backgroundImage.value.texture == null) _questImg.style.backgroundImage = FoodIcon.Get(flow.QuestItem);
            string name = flow.QuestItem != null ? flow.QuestItem.displayName.ToLower() : "";
            _questTitle.text = flow.QuestDone ? "Домой, в кормушку" : flow.QuestItem == null ? "Набери 40 очков" : carry ? "Неси в кормушку" : "Укради: " + name;
            _questSub.text = flow.QuestDone ? "или пошкодь ещё, если не страшно" : carry ? "добыча тяжёлая, лети ниже" : "жёлтый ромб на карте";
            if (carry && bird.CargoMass < 2f) _questSub.text = "дом отмечен на карте";
            Ui.Show(_questImg, !flow.QuestDone); Ui.Show(_questCheck, flow.QuestDone);
            if (_questWas != flow.QuestDone || _carryWas != carry) { _questWas = flow.QuestDone; _carryWas = carry; Ui.Pop(_questCard, 1.15f); }

            // таймер
            int sec = Mathf.CeilToInt(flow.TimeLeft);
            if (sec != _shownSec)
            {
                _shownSec = sec; _timer.text = $"{sec / 60}:{sec % 60:00}";
                bool hot = sec <= 30; _timerBox.style.backgroundColor = hot ? Ui.A(Ui.Coral, .92f) : Ui.A(Ui.Ink, .62f); if (hot) Ui.Pop(_timerBox, 1.14f, 220);
            }

            // звёзды: уровень — целые, следующая наполняется
            if (chaos != null)
            {
                bool chased = false; foreach (var n in NPCAgent.All) if (n != null && n.IsChasing) { chased = true; break; }
                Color sc = chaos.HeatLevel >= 4 ? Ui.Coral : chaos.HeatLevel == 3 ? Ui.Orange : Ui.Yellow;
                float blink = chased ? .55f + .45f * Mathf.Sin(Time.unscaledTime * 9f) : 1f;
                for (int i = 0; i < 4; i++)
                {
                    bool full = i < chaos.HeatLevel; _stars[i].Set(full ? sc : Ui.A(Ui.Paper, .5f));
                    _stars[i].SetFill(full ? 1f : i == chaos.HeatLevel ? chaos.LevelProgress : 0f); _stars[i].style.opacity = full ? .35f + .65f * blink : 1f;
                }
                if (chaos.HeatLevel != _level)
                {
                    if (chaos.HeatLevel > _level) for (int i = _level; i < chaos.HeatLevel; i++) Ui.Pop(_stars[i], 2.3f, 420);
                    _level = chaos.HeatLevel; _heatName.text = ChaosManager.LevelName(_level); _heatName.style.color = sc; _heatT = 5f;
                }
                _heatT -= dt; _heatName.style.opacity = Mathf.Clamp01(_heatT);
                if (chaos.RoundChaos != _chaosTarget) { if (chaos.RoundChaos > _chaosTarget) Ui.Pop(_chaos, 1.4f); _chaosTarget = chaos.RoundChaos; }
                _chaosShown = Mathf.MoveTowards(_chaosShown, _chaosTarget, dt * Mathf.Max(20f, Mathf.Abs(_chaosTarget - _chaosShown) * 6f));
                _chaos.text = Mathf.RoundToInt(_chaosShown).ToString();
                _wallet.text = RunData.Wallet > 0 ? "в копилке " + RunData.Wallet : _chaosTarget > 0 ? "донеси до кормушки" : "";
            }

            float yaw = CameraFollow.Instance != null ? CameraFollow.Instance.transform.eulerAngles.y : bird.Yaw;
            _map.Tick(bird, flow, yaw, dt);
            Perks();
            Prompt(flow, bird, dt);
            Edge(flow, bird, carry);

            var ev = EvacuationManager.Instance; bool leaving = ev != null && ev.BirdInZone && flow.QuestDone && flow.IsPlaying;
            Ui.Show(_evac, leaving); if (leaving) _evacRing.Set(ev.Progress, Ui.Mint);

            _toastT += dt; Ui.Show(_toastBox, _toastT < 2.2f); _toastBox.style.opacity = Mathf.Clamp01((2.2f - _toastT) * 4f);
            _bigT += dt; Ui.Show(_bigBox, _bigT < _bigLen); _bigBox.style.opacity = Mathf.Clamp01((_bigLen - _bigT) * 3f);
            Color v = flow.State == FlowState.Caught ? Ui.A(Ui.Coral, .95f) : bird.Exhausted ? Ui.A(Ui.Coral, .45f) : new Color(0, 0, 0, .5f);
            _vignette.style.unityBackgroundImageTintColor = Color.Lerp(_vignette.resolvedStyle.unityBackgroundImageTintColor, v, 1f - Mathf.Exp(-8f * dt));

            // очки, вылетающие из предметов
            var cam = Camera.main;
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var p = _pops[i]; p.t += dt;
                if (p.t > 1.3f || cam == null) { p.l.RemoveFromHierarchy(); _pops.RemoveAt(i); continue; }
                Vector3 w = p.pos + Vector3.up * (1.6f * (1f - Mathf.Pow(1f - p.t / 1.3f, 3f)));
                bool vis = cam.WorldToViewportPoint(w).z > 0; Ui.Show(p.l, vis); if (!vis) continue;
                Vector2 s = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, w, cam);
                p.l.style.left = s.x - 170 + p.x; p.l.style.top = s.y - 30; p.l.style.opacity = Mathf.Clamp01((1.3f - p.t) * 3f);
            }
        }

        void Perks()
        {
            var me = ModifierEffectHandler.Instance;
            if (_perkCount != RunData.Owned.Count)
            {
                _perkCount = RunData.Owned.Count; _perks.Clear(); _cryRing = null;
                foreach (var id in RunData.Owned)
                {
                    var c = Ui.Round(Ui.Size(Ui.Box(_perks), 60, 60), 30); c.style.backgroundColor = Ui.A(Ui.Ink, .72f); c.style.marginRight = 12; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center;
                    c.Add(Ui.Size(new Icon(PerkIcon(id), PerkColor(id)), 32, 32));
                    if (id == ModifierId.BattleCry)
                    {
                        _cryRing = Ui.Size(Ui.Abs(new Ring { Width = 5, From = -90 }, 0, 0), 60, 60); c.Add(_cryRing);
                        var k = Ui.Abs(Ui.Key(c, "Q", 26), 38, 38); k.style.marginRight = 0;
                    }
                }
            }
            if (_cryRing != null && me != null) { float r = 1f - me.CryCooldownLeft / Mathf.Max(.1f, me.cryCooldown); _cryRing.Set(r, r >= 1f ? Ui.Coral : Ui.Dim); }
        }

        // Обучение без стены текста: показываем одну клавишу и убираем, как только игрок её применил
        void Prompt(GameFlow flow, BirdController bird, float dt)
        {
            string key = null, text = null;
            if (flow.IsPlaying && !bird.Stunned)
            {
                Pickup near = null; float best = 1.7f * 1.7f; Vector3 c = bird.transform.TransformPoint(0f, .9f, .78f);
                if (bird.Carried == null) foreach (var p in Pickup.All) { if (p.IsHeld || p.IsDeposited) continue; float d = (p.transform.position - c).sqrMagnitude; if (d < best) { best = d; near = p; } }
                if (near != null) { key = "E"; text = near.displayName; }
                else if (RunData.Round == 1 && !flow.QuestDone)
                {
                    _hintT += dt;
                    if (_hint == 0) { key = "Пробел"; text = "взлететь"; if (!bird.Grounded && bird.transform.position.y > 1.5f) Next(); }
                    else if (_hint == 1) { key = "W"; text = "вперёд, поворот мышью"; if (new Vector2(bird.Velocity.x, bird.Velocity.z).magnitude > 6f && _hintT > 1.5f) Next(); }
                    else if (_hint == 2) { key = "Shift"; text = "рывок"; if (bird.Boosting || _hintT > 9f) Next(); }
                    else if (_hint == 3) { key = "F"; text = "сбросить помёт"; if (InputReader.PoopPressed || _hintT > 9f) Next(); }
                }
            }
            string now = key + text;
            if (now == _promptWas) return;
            _promptWas = now; _promptKey.Clear(); Ui.Show(_prompt, key != null);
            if (key == null) return;
            Ui.Key(_promptKey, key, 46); _promptText.text = text; Ui.Pop(_prompt, 1.15f, 180);
        }
        void Next() { _hint++; _hintT = 0f; }

        // Стрелка у края экрана, если цель за спиной
        void Edge(GameFlow flow, BirdController bird, bool carry)
        {
            var cam = Camera.main; var ev = EvacuationManager.Instance; Transform t = !flow.QuestDone && !carry && flow.QuestItem != null ? flow.QuestItem.transform : ev != null ? ev.feeder : null;
            bool on = cam != null && t != null && flow.IsPlaying; float W = _root.layout.width, H = _root.layout.height;
            if (on)
            {
                Vector3 p = cam.WorldToViewportPoint(t.position + Vector3.up); on = p.z < 0 || p.x < .02f || p.x > .98f || p.y < .02f || p.y > .98f;
                if (on)
                {
                    Vector3 l = cam.transform.InverseTransformPoint(t.position); Vector2 d = new Vector2(l.x, -l.y); if (l.z < 0) d.y = Mathf.Abs(d.y) + Mathf.Abs(l.z) * .4f; d.Normalize();
                    float k = Mathf.Min((W * .5f - 70) / Mathf.Max(.01f, Mathf.Abs(d.x)), (H * .5f - 90) / Mathf.Max(.01f, Mathf.Abs(d.y))); Vector2 q = new Vector2(W, H) * .5f + d * k;
                    if (q.x < 330 && q.y > H - 330) q.y = H - 330; // не заезжать на карту
                    _edge.style.left = q.x - 23; _edge.style.top = q.y - 23; _edge.style.rotate = new Rotate(Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg);
                    ((Icon)_edge).Set(flow.QuestDone || carry ? Ui.Mint : Ui.Yellow); _edge.style.scale = new Scale(Vector3.one * (1f + .12f * Mathf.Sin(Time.unscaledTime * 6f)));
                }
            }
            Ui.Show(_edge, on);
        }

        static Texture2D _vig;
        static Texture2D VignetteTex()
        {
            if (_vig != null) return _vig; const int n = 128; _vig = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = x / (n - 1f) * 2 - 1, v = y / (n - 1f) * 2 - 1; float a = Mathf.Clamp01((Mathf.Sqrt(u * u * .8f + v * v) - .55f) / .85f); _vig.SetPixel(x, y, new Color(1, 1, 1, a * a)); }
            _vig.Apply(); return _vig;
        }
    }
}
