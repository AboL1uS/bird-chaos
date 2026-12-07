using System;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ №1 ChaosManager (+ модуль «Счётчик»).
    /// Учитывает Очки Хаоса (ОХ) за раунд и считает Уровень Угрозы 1–4.
    /// ОХ раунда «не сохранены», пока птица не эвакуируется в кормушку: если поймают — они сгорают.
    /// Угроза растёт от каждой пакости и понемногу от времени, проведённого на карте.
    /// </summary>
    public class ChaosManager : MonoBehaviour
    {
        public static ChaosManager Instance { get; private set; }

        [Tooltip("Порог очков угрозы для уровней 1..4 (в первом раунде)")]
        public float[] heatThresholds = { 0f, 25f, 60f, 110f };
        [Tooltip("Пассивный рост угрозы в секунду: город постепенно замечает банду")]
        public float passiveHeatPerSecond = 0.22f;
        [Tooltip("На сколько каждый следующий раунд снижает пороги (эскалация)")]
        public float roundEscalation = 0.2f;

        public int RoundChaos { get; private set; }
        public float Heat { get; private set; }
        public int HeatLevel { get; private set; } = 1;

        public event Action<int, int> HeatLevelChanged;   // (старый, новый)
        public event Action<int, string> ChaosAdded;

        float RoundScale => 1f + roundEscalation * (RunData.Round - 1);

        void Awake()
        {
            Instance = this;
        }

        public float Threshold(int level)
        {
            level = Mathf.Clamp(level, 1, heatThresholds.Length);
            return heatThresholds[level - 1] / RoundScale;
        }

        /// <summary>Прогресс внутри текущего уровня (0..1) — для полосы угрозы в HUD.</summary>
        public float LevelProgress
        {
            get
            {
                if (HeatLevel >= 4) return 1f;
                float a = Threshold(HeatLevel), b = Threshold(HeatLevel + 1);
                return Mathf.Clamp01((Heat - a) / Mathf.Max(0.01f, b - a));
            }
        }

        public static string LevelName(int level)
        {
            switch (level)
            {
                case 1: return "Прохожие";
                case 2: return "Дворники и бабки";
                case 3: return "Охрана с сачками";
                default: return "Спецназ и дроны";
            }
        }

        public static PC LevelColor(int level)
        {
            switch (level)
            {
                case 1: return PC.Green;
                case 2: return PC.Yellow;
                case 3: return PC.Orange;
                default: return PC.Red;
            }
        }

        bool Playing => GameFlow.Instance == null || GameFlow.Instance.IsPlaying;
        float HeatMult => ModifierEffectHandler.Instance != null ? ModifierEffectHandler.Instance.HeatGainMult : 1f;

        /// <summary>Начислить ОХ за пакость. Пакость поднимает угрозу.</summary>
        public void AddChaos(int amount, string reason, Vector3 worldPos)
        {
            if (!Playing || amount <= 0) return;
            RoundChaos += amount;
            var stats = GameFlow.Instance != null ? GameFlow.Instance.Stats : null;
            if (stats != null)
            {
                stats.chaosEarned += amount;
                if (GameFlow.Instance.QuestDone) stats.chaosAfterQuest += amount;
            }
            Heat += amount * HeatMult;
            HUD.Popup(worldPos + Vector3.up * 1.2f, $"+{amount} ОХ", PC.Yellow);
            HUD.Feed($"{reason}  +{amount}");
            Debug.Log($"[BirdChaos] ОХ +{amount}: {reason} @ {worldPos}  (t={Time.time:0.0})");
            ChaosAdded?.Invoke(amount, reason);
            Recalculate();
        }

        /// <summary>Добыча, сданная в кормушку: ОХ начисляются, но угроза не растёт.</summary>
        public void AddLoot(int amount, string name, Vector3 worldPos)
        {
            if (!Playing || amount <= 0) return;
            RoundChaos += amount;
            if (GameFlow.Instance != null)
            {
                GameFlow.Instance.Stats.chaosEarned += amount;
                if (GameFlow.Instance.QuestDone) GameFlow.Instance.Stats.chaosAfterQuest += amount;
            }
            HUD.Popup(worldPos + Vector3.up * 1.5f, $"+{amount} ОХ", PC.Gold);
            HUD.Feed($"Добыча в кормушке: {name}  +{amount}");
        }

        /// <summary>Перевести все ОХ раунда в кошелёк (успешная эвакуация).</summary>
        public int BankAll()
        {
            int b = RoundChaos;
            RoundChaos = 0;
            return b;
        }

        /// <summary>Потерять все несохранённые ОХ (поймали или вышло время).</summary>
        public int LoseUnbanked()
        {
            int lost = RoundChaos;
            RoundChaos = 0;
            if (GameFlow.Instance != null) GameFlow.Instance.Stats.chaosLost += lost;
            return lost;
        }

        /// <summary>После поимки город немного «успокаивается» — угроза падает на один уровень.</summary>
        public void CoolDownAfterCatch()
        {
            int target = Mathf.Max(1, HeatLevel - 1);
            Heat = Threshold(target) + 0.01f;
            Recalculate();
        }

        void Update()
        {
            if (!Playing) return;
            Heat += passiveHeatPerSecond * HeatMult * Time.deltaTime;
            Recalculate();
        }

        void Recalculate()
        {
            int lvl = 1;
            for (int i = 2; i <= heatThresholds.Length; i++)
                if (Heat >= Threshold(i)) lvl = i;
            if (lvl == HeatLevel) return;
            int prev = HeatLevel;
            HeatLevel = lvl;
            if (GameFlow.Instance != null)
                GameFlow.Instance.Stats.maxHeat = Mathf.Max(GameFlow.Instance.Stats.maxHeat, lvl);
            if (lvl > prev) HUD.Big($"УГРОЗА {lvl}: {LevelName(lvl).ToUpper()}!", LevelColor(lvl));
            else HUD.Big($"Угроза снизилась до {lvl}", LevelColor(lvl));
            HeatLevelChanged?.Invoke(prev, lvl);
        }
    }
}
