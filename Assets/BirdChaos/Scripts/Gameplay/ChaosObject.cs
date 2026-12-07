using UnityEngine;

namespace BirdChaos
{
    public enum ChaosKind
    {
        KnockOver,   // опрокинуть / сбить (урна, стаканы, ящики)
        PoopTarget   // обгадить (машина, памятник)
    }

    /// <summary>
    /// МОДУЛЬ «КОЛЛИЗИЯ → ХАОС». Предмет городской среды, за вредительство с которым начисляются ОХ.
    /// KnockOver срабатывает по физике (наклон/сдвиг после столкновения), PoopTarget — по попаданию помёта.
    /// </summary>
    public class ChaosObject : MonoBehaviour
    {
        public ChaosKind kind = ChaosKind.KnockOver;
        public string label = "Погром";
        public int chaos = 8;
        public int maxTimes = 1;
        public float cooldown = 1.5f;
        public PC debrisColor = PC.Gray;

        bool _knocked;
        Vector3 _startPos;
        Vector3 _startUp;
        int _times;
        float _next;
        float _armAt;

        const float SettleTime = 1.5f;

        void Start()
        {
            _startPos = transform.position;
            _startUp = transform.up;
            _armAt = Time.time + SettleTime;
        }

        void Update()
        {
            if (kind != ChaosKind.KnockOver || _knocked) return;
            // Первые секунды физика «усаживает» предметы: запоминаем позу после этого, чтобы не начислять ОХ за самопадение
            if (_armAt > 0f)
            {
                if (Time.time < _armAt) return;
                _armAt = 0f;
                _startPos = transform.position;
                _startUp = transform.up;
                return;
            }
            if (Vector3.Angle(transform.up, _startUp) > 50f || (transform.position - _startPos).sqrMagnitude > 1.4f)
            {
                _knocked = true;
                float mult = ModifierEffectHandler.Instance != null ? ModifierEffectHandler.Instance.KnockChaosMult : 1f;
                Award(Mathf.RoundToInt(chaos * mult), transform.position);
            }
        }

        public void OnPooped(Vector3 point)
        {
            if (kind != ChaosKind.PoopTarget) return;
            if (_times >= maxTimes || Time.time < _next) return;
            _times++;
            _next = Time.time + cooldown;
            float mult = ModifierEffectHandler.Instance != null ? ModifierEffectHandler.Instance.PoopChaosMult : 1f;
            Award(Mathf.RoundToInt(chaos * mult), point);
            if (label.Contains("машин")) HUD.Popup(transform.position + Vector3.up * 2.5f, "ПИ-ПИ-ПИ!", PC.Red);
        }

        void Award(int amount, Vector3 pos)
        {
            if (ChaosManager.Instance != null) ChaosManager.Instance.AddChaos(amount, label, pos);
            Effects.Burst(pos + Vector3.up * 0.3f, debrisColor, 8, 3.5f, 0.1f);
        }
    }
}
