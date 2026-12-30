using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ №3 ModifierEffectHandler.
    /// Применяет купленные перки к физике и способностям птицы. Другие системы не знают о перках напрямую —
    /// они спрашивают у обработчика множители (скорость, штраф за груз, ОХ за помёт, рост угрозы, время эвакуации).
    /// </summary>
    public class ModifierEffectHandler : MonoBehaviour
    {
        public static ModifierEffectHandler Instance { get; private set; }

        [Header("Боевой крик")]
        public float cryRadius = 9f;
        public float cryStun = 2.5f;
        public float cryCooldown = 12f;

        float _cryReadyAt;

        // --- Множители, которые читают другие модули ---
        public float SpeedMult { get; private set; } = 1f;
        public float StaminaRegenMult { get; private set; } = 1f;
        public float CargoPenaltyMult { get; private set; } = 1f;
        public float RamForceMult { get; private set; } = 1f;
        public float KnockChaosMult { get; private set; } = 1f;
        public float PoopChaosMult { get; private set; } = 1f;
        public float PoopStunTime { get; private set; } = 1.5f;
        public float HeatGainMult { get; private set; } = 1f;
        public float EvacTime { get; private set; } = 3f;
        public bool HasBattleCry { get; private set; }

        public float CryCooldownLeft => Mathf.Max(0f, _cryReadyAt - Time.time);

        void Awake()
        {
            Instance = this;
            Apply();
        }

        public static bool Has(ModifierId id) => RunData.Owned.Contains(id);

        /// <summary>Пересчитать все эффекты из списка купленных модификаторов.</summary>
        public void Apply()
        {
            SpeedMult = Has(ModifierId.WideWings) ? 1.25f : 1f;
            StaminaRegenMult = Has(ModifierId.WideWings) ? 1.5f : 1f;
            CargoPenaltyMult = Has(ModifierId.SteelBeak) ? 0.4f : 1f;
            RamForceMult = Has(ModifierId.SteelBeak) ? 2f : 1f;
            KnockChaosMult = Has(ModifierId.SteelBeak) ? 1.5f : 1f;
            PoopChaosMult = Has(ModifierId.AcidPoop) ? 2f : 1f;
            PoopStunTime = Has(ModifierId.AcidPoop) ? 3f : 1.5f;
            HeatGainMult = Has(ModifierId.QuietFeathers) ? 0.65f : 1f;
            EvacTime = Has(ModifierId.FastFeeder) ? 1.2f : 3f;
            HasBattleCry = Has(ModifierId.BattleCry);
        }

        void Update()
        {
            var bird = BirdController.Instance;
            if (!HasBattleCry || bird == null || bird.Stunned || bird.ControlsLocked ||
                GameFlow.Instance == null || !GameFlow.Instance.IsPlaying) return;
            if (InputReader.AbilityPressed) TryBattleCry();
        }

        void TryBattleCry()
        {
            if (Time.time < _cryReadyAt)
            {
                HUD.Toast($"Крик перезаряжается: {CryCooldownLeft:0} с");
                return;
            }
            _cryReadyAt = Time.time + cryCooldown;
            int hit = 0;
            foreach (var npc in NPCAgent.All)
            {
                if (npc == null) continue;
                if (Vector3.Distance(npc.transform.position, transform.position) <= cryRadius)
                {
                    npc.Stun(cryStun);
                    hit++;
                }
            }
            HUD.Popup(transform.position + Vector3.up * 2f, "КРА-А-А!", PC.Red);
            if (hit > 0 && ChaosManager.Instance != null)
                ChaosManager.Instance.AddChaos(3 * hit, "Боевой крик", transform.position);
            Effects.Ring(transform.position, cryRadius, PC.Red);
            if (BirdController.Instance != null && BirdController.Instance.visual != null) BirdController.Instance.visual.Screech(0.9f);
        }
    }
}
