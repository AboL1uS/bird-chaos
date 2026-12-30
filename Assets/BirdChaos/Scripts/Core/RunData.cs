using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>Статистика одного раунда — для проверки гипотезы.</summary>
    [System.Serializable]
    public class RoundStats
    {
        public int round;
        public float duration;            // сколько длился раунд, с
        public int chaosEarned;           // всего ОХ заработано за раунд (до потерь)
        public int chaosBanked;           // сколько ОХ донесено до кормушки
        public int chaosLost;             // сколько ОХ потеряно при поимке/по таймеру
        public int maxHeat = 1;           // максимальный Уровень Угрозы
        public int timesCaught;           // сколько раз поймали
        public int stuns;                 // сколько раз оглушили (метла, тапок, удар о стену)
        public bool questDone;
        public float questDoneAt = -1f;   // время выполнения задания, с от начала раунда
        public float riskTime;            // время, проведённое на карте ПОСЛЕ выполнения задания (добровольный риск)
        public int chaosAfterQuest;       // ОХ, заработанные после выполнения задания
        public string result = "";        // «Эвакуация» / «Время вышло»
        public List<string> perks = new List<string>();
    }

    /// <summary>
    /// Данные забега (серии раундов): кошелёк ОХ, номер раунда, купленные модификаторы.
    /// Статические, чтобы переживать перезагрузку сцены между раундами.
    /// </summary>
    public static class RunData
    {
        public static int Wallet;
        public static int Round = 1;
        public static readonly HashSet<ModifierId> Owned = new HashSet<ModifierId>();
        public static readonly List<RoundStats> History = new List<RoundStats>();
        public static string SessionId = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetRun()
        {
            Wallet = 0;
            Round = 1;
            Owned.Clear();
            History.Clear();
            SessionId = System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        }
    }
}
