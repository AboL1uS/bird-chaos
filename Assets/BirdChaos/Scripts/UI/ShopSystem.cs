using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ №5 ShopSystem (второстепенный).
    /// Логика магазина между раундами (экран рисует HUD.Menus.cs): трата ОХ из кошелька на модификаторы,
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
            if (flow == null || InputReader.RestartPressed || InputReader.PausePressed ||
                (HUD.Instance != null && HUD.Instance.HasMenuPanel)) return;
            if (flow.State == FlowState.RoundSummary && InputReader.ConfirmPressed) flow.OpenShop();
            else if (flow.State == FlowState.Shop)
            {
                if (InputReader.ConfirmPressed) flow.NextRound();
                else
                {
                    for (int i = 0; i < Modifiers.All.Length; i++)
                        if (InputReader.KeyDown(KeyCode.Alpha1 + i)) TryBuy(Modifiers.All[i].id);
                }
            }
        }
    }
}
