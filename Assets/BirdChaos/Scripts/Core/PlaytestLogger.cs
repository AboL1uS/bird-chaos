using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Запись статистики раундов в CSV — данные для подтверждения/опровержения гипотезы.
    /// Файл: Application.persistentDataPath/BirdChaos_playtest.csv
    /// (Windows: C:\Users\ИМЯ\AppData\LocalLow\DefaultCompany\ИМЯ_ПРОЕКТА\).
    /// </summary>
    public static class PlaytestLogger
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "BirdChaos_playtest.csv");

        const string Header = "session;round;result;duration_s;quest_done;quest_done_at_s;risk_time_s;chaos_earned;chaos_after_quest;chaos_banked;chaos_lost;max_heat;times_caught;stuns;perks";

        public static void Write(RoundStats s)
        {
            try
            {
                bool exists = File.Exists(FilePath);
                var ci = CultureInfo.InvariantCulture;
                var sb = new StringBuilder();
                if (!exists) sb.AppendLine(Header);
                sb.Append(RunData.SessionId).Append(';')
                  .Append(s.round).Append(';')
                  .Append(s.result).Append(';')
                  .Append(s.duration.ToString("0.0", ci)).Append(';')
                  .Append(s.questDone ? 1 : 0).Append(';')
                  .Append(s.questDoneAt.ToString("0.0", ci)).Append(';')
                  .Append(s.riskTime.ToString("0.0", ci)).Append(';')
                  .Append(s.chaosEarned).Append(';')
                  .Append(s.chaosAfterQuest).Append(';')
                  .Append(s.chaosBanked).Append(';')
                  .Append(s.chaosLost).Append(';')
                  .Append(s.maxHeat).Append(';')
                  .Append(s.timesCaught).Append(';')
                  .Append(s.stuns).Append(';')
                  .Append(string.Join(", ", s.perks))
                  .AppendLine();
                File.AppendAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
                Debug.Log($"[BirdChaos] Статистика раунда записана: {FilePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BirdChaos] Не удалось записать статистику: " + e.Message);
            }
        }
    }
}
