using UnityEngine;

namespace BirdChaos
{
    public enum ModifierId
    {
        SteelBeak,
        AcidPoop,
        WideWings,
        QuietFeathers,
        FastFeeder,
        BattleCry
    }

    public struct ModifierInfo
    {
        public ModifierId id;
        public string title;
        public string description;
        public int cost;
        public bool active;   // активная способность (клавиша Q) или пассивный бафф
        public PC color;
    }

    /// <summary>Каталог модификаторов (перков), которые продаются в магазине между раундами.</summary>
    public static class Modifiers
    {
        public static readonly ModifierInfo[] All =
        {
            new ModifierInfo { id = ModifierId.SteelBeak, title = "Стальной клюв", cost = 40, color = PC.LightGray,
                description = "Тяжёлая добыча почти не заносит (-60% штрафа за груз). Тараном сбиваешь урны вдвое сильнее, +50% ОХ за погром." },
            new ModifierInfo { id = ModifierId.AcidPoop, title = "Кислотный помёт", cost = 35, color = PC.Green,
                description = "Помёт приносит x2 ОХ и оглушает охрану на 3 секунды вместо 1.5." },
            new ModifierInfo { id = ModifierId.WideWings, title = "Широкие крылья", cost = 30, color = PC.SkyBlue,
                description = "+25% к скорости полёта, выносливость восстанавливается на 50% быстрее." },
            new ModifierInfo { id = ModifierId.QuietFeathers, title = "Тихие перья", cost = 45, color = PC.Lavender,
                description = "Пакости поднимают Уровень Угрозы на 35% медленнее." },
            new ModifierInfo { id = ModifierId.FastFeeder, title = "Быстрая кормушка", cost = 25, color = PC.Gold,
                description = "Эвакуация занимает 1.2 с вместо 3 с." },
            new ModifierInfo { id = ModifierId.BattleCry, title = "Боевой крик (Q)", cost = 50, color = PC.Red, active = true,
                description = "Активный перк: оглушает всех людей и дроны в радиусе 9 м на 2.5 с. Перезарядка 12 с." },
        };

        public static ModifierInfo Get(ModifierId id)
        {
            foreach (var m in All) if (m.id == id) return m;
            return All[0];
        }
    }
}
