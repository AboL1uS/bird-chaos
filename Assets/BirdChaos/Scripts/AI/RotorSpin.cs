using UnityEngine;

namespace BirdChaos
{
    /// <summary>Вращение пропеллеров дрона.</summary>
    public class RotorSpin : MonoBehaviour
    {
        float _phase;

        void Awake() { _phase = Random.Range(0f, 10f); }

        void Update()
        {
            // Пропеллеры встроены в меш — покачиваем корпус для «живости»
            transform.position += Vector3.up * Mathf.Sin(Time.time * 6f + _phase) * 0.004f;
        }
    }
}
