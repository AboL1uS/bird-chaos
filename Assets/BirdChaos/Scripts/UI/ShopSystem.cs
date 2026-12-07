using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ №5 ShopSystem (второстепенный).
    /// Экран итогов раунда и магазин между раундами: трата ОХ из кошелька на модификаторы,
    /// после чего — переход к следующему, более злому раунду.
    /// </summary>
    public class ShopSystem : MonoBehaviour
    {
        public static ShopSystem Instance { get; private set; }

        void Awake() { Instance = this; }

        /// <summary>Попытка покупки. Возвращает true, если модификатор куплен.</summary>
        public bool TryBuy(ModifierId id)
        {
            var info = Modifiers.Get(id);
            if (RunData.Owned.Contains(id)) return false;
            if (RunData.Wallet < info.cost) return false;
            RunData.Wallet -= info.cost;
            RunData.Owned.Add(id);
            if (ModifierEffectHandler.Instance != null) ModifierEffectHandler.Instance.Apply();
            return true;
        }

        void Update()
        {
            var flow = GameFlow.Instance;
            if (flow == null) return;
            if (flow.State == FlowState.RoundSummary && InputReader.ConfirmPressed) flow.OpenShop();
            else if (flow.State == FlowState.Shop)
            {
                if (InputReader.ConfirmPressed) flow.NextRound();
                for (int i = 0; i < Modifiers.All.Length; i++)
                    if (InputReader.KeyDown(KeyCode.Alpha1 + i)) TryBuy(Modifiers.All[i].id);
            }
        }

        void OnGUI()
        {
            var flow = GameFlow.Instance;
            var hud = HUD.Instance;
            if (flow == null || hud == null) return;
            if (flow.State != FlowState.RoundSummary && flow.State != FlowState.Shop) return;

            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float W = Screen.width / s, H = 1080f;
            HUD.Rect(new Rect(0, 0, W, H), new Color(0.05f, 0.07f, 0.12f, 0.88f));

            if (flow.State == FlowState.RoundSummary) DrawSummary(W, H, flow, hud);
            else DrawShop(W, H, flow, hud);
        }

        void DrawSummary(float W, float H, GameFlow flow, HUD hud)
        {
            var st = flow.Stats;
            bool ok = st.result == "Эвакуация";
            var title = new GUIStyle(hud.CenterStyle) { fontSize = 54 };
            HUD.Shadowed(new Rect(W / 2 - 600, 80, 1200, 80), ok ? "ЭВАКУАЦИЯ УСПЕШНА!" : "ВРЕМЯ ВЫШЛО!", title, Palette.Get(ok ? PC.Green : PC.Red));
            HUD.Shadowed(new Rect(W / 2 - 600, 160, 1200, 40), $"Раунд {st.round}", hud.CenterStyle, Color.white);

            float x = W / 2 - 360, y = 230, lh = 40;
            void Row(string k, string v, PC c = PC.White)
            {
                HUD.Shadowed(new Rect(x, y, 500, lh), k, hud.LabelStyle, Color.white);
                HUD.Shadowed(new Rect(x + 520, y, 220, lh), v, hud.LabelStyle, Palette.Get(c));
                y += lh;
            }
            Row("Время в раунде", $"{st.duration:0} с");
            Row("Задание", st.questDone ? $"выполнено на {st.questDoneAt:0} с" : "не выполнено", st.questDone ? PC.Green : PC.Red);
            Row("Заработано ОХ всего", st.chaosEarned.ToString(), PC.Yellow);
            Row("…из них ПОСЛЕ задания (риск)", st.chaosAfterQuest.ToString(), PC.Orange);
            Row("Время на карте после задания", $"{st.riskTime:0} с", PC.Orange);
            Row("Макс. уровень угрозы", st.maxHeat.ToString(), ChaosManager.LevelColor(st.maxHeat));
            Row("Поймали раз", st.timesCaught.ToString(), st.timesCaught > 0 ? PC.Red : PC.Green);
            Row("Потеряно ОХ", st.chaosLost.ToString(), st.chaosLost > 0 ? PC.Red : PC.White);
            Row("Сохранено в кошелёк", $"+{flow.LastBanked}" + (st.questDone && ok ? $" (вкл. бонус за задание {flow.questBonus})" : ""), PC.Gold);
            y += 10;
            HUD.Shadowed(new Rect(x, y, 760, 44), $"Кошелёк: {RunData.Wallet} ОХ", hud.BigStyle, Palette.Get(PC.Gold));
            y += 60;
            var small = new GUIStyle(hud.SmallStyle) { wordWrap = true };
            HUD.Shadowed(new Rect(x, y, 760, 50), "Статистика для проверки гипотезы записана в:\n" + PlaytestLogger.FilePath, small, new Color(1, 1, 1, 0.7f));

            if (GUI.Button(new Rect(W / 2 - 200, H - 170, 400, 70), "В МАГАЗИН (Enter)", hud.ButtonStyle)) flow.OpenShop();
        }

        void DrawShop(float W, float H, GameFlow flow, HUD hud)
        {
            var title = new GUIStyle(hud.CenterStyle) { fontSize = 54 };
            HUD.Shadowed(new Rect(W / 2 - 600, 60, 1200, 80), "ПТИЧИЙ РЫНОК", title, Palette.Get(PC.Yellow));
            HUD.Shadowed(new Rect(W / 2 - 600, 140, 1200, 40), $"Кошелёк: {RunData.Wallet} ОХ", new GUIStyle(hud.CenterStyle) { fontSize = 30 }, Palette.Get(PC.Gold));

            int cols = 3;
            float cw = 440, ch = 250, gap = 24;
            float total = cols * cw + (cols - 1) * gap;
            float x0 = W / 2 - total / 2, y0 = 210;
            var wrap = new GUIStyle(hud.SmallStyle) { wordWrap = true };
            for (int i = 0; i < Modifiers.All.Length; i++)
            {
                var m = Modifiers.All[i];
                float x = x0 + (i % cols) * (cw + gap);
                float y = y0 + (i / cols) * (ch + gap);
                bool owned = RunData.Owned.Contains(m.id);
                bool afford = RunData.Wallet >= m.cost;
                HUD.Rect(new Rect(x, y, cw, ch), new Color(1, 1, 1, owned ? 0.16f : 0.08f));
                HUD.Rect(new Rect(x, y, cw, 8), Palette.Get(m.color));
                HUD.Shadowed(new Rect(x + 18, y + 18, cw - 30, 34), $"{i + 1}. {m.title}", hud.LabelStyle, Palette.Get(m.color));
                HUD.Shadowed(new Rect(x + 18, y + 56, cw - 36, 110), m.description, wrap, Color.white);
                HUD.Shadowed(new Rect(x + 18, y + ch - 62, 200, 40), m.active ? "активный" : "пассивный", hud.SmallStyle, new Color(1, 1, 1, 0.6f));
                GUI.enabled = !owned && afford;
                string label = owned ? "КУПЛЕНО" : $"{m.cost} ОХ";
                if (GUI.Button(new Rect(x + cw - 190, y + ch - 70, 170, 54), label, hud.ButtonStyle)) TryBuy(m.id);
                GUI.enabled = true;
            }

            // История забега
            float hy = y0 + 2 * (ch + gap) + 10;
            HUD.Shadowed(new Rect(x0, hy, total, 30), "История забега:", hud.SmallStyle, new Color(1, 1, 1, 0.8f));
            for (int i = 0; i < RunData.History.Count && i < 4; i++)
            {
                var r = RunData.History[RunData.History.Count - 1 - i];
                HUD.Shadowed(new Rect(x0, hy + 26 + i * 24, total, 26),
                    $"Раунд {r.round}: {r.result}, ОХ +{r.chaosBanked} / потеряно {r.chaosLost}, угроза до {r.maxHeat}, поймали {r.timesCaught}, риск после задания {r.riskTime:0} с",
                    hud.SmallStyle, new Color(1, 1, 1, 0.7f));
            }

            if (GUI.Button(new Rect(W / 2 - 260, H - 130, 520, 80), $"РАУНД {RunData.Round + 1} → (Enter)", hud.ButtonStyle)) flow.NextRound();
            HUD.Shadowed(new Rect(W / 2 - 600, H - 50, 1200, 30), "Каждый следующий раунд: угроза растёт быстрее, NPC быстрее, больше охраны и дронов. Клавиши 1–6 — быстрая покупка.",
                new GUIStyle(hud.CenterStyle) { fontSize = 17, fontStyle = FontStyle.Normal }, new Color(1, 1, 1, 0.7f));
        }
    }
}
