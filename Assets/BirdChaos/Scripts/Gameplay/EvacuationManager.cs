using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ №4 EvacuationManager (+ модуль «Триггер»).
    /// Кормушка — зона-триггер: принимает добычу, после выполнения задания запускает таймер эвакуации.
    /// Успешная эвакуация сохраняет ОХ в кошелёк. Если птицу поймали — все несохранённые ОХ и добыча теряются,
    /// птица возвращается в кормушку, угроза падает на уровень.
    /// </summary>
    public class EvacuationManager : MonoBehaviour
    {
        public static EvacuationManager Instance { get; private set; }

        public Transform feeder;
        public Transform respawnPoint;
        public Transform pilePoint;
        public float safeRadius = 6f;
        public float respawnDelay = 1.8f;

        public bool BirdInZone { get; private set; }
        public float Progress { get; private set; }     // 0..1
        public float EvacTime => ModifierEffectHandler.Instance != null ? ModifierEffectHandler.Instance.EvacTime : 3f;

        readonly List<Pickup> _pile = new List<Pickup>();
        Collider _zone;

        void Awake() { Instance = this; }

        void Start()
        {
            var zone = feeder != null ? feeder.GetComponentInChildren<FeederZone>() : null;
            if (zone != null) _zone = zone.GetComponent<Collider>();
        }

        public bool InSafeZone(Vector3 p)
        {
            if (feeder == null) return false;
            Vector3 d = p - feeder.position;
            if (_zone != null)
            {
                var bounds = _zone.bounds;
                if (bounds.Contains(p + Vector3.up * 0.42f)) return true;
                if (p.y < bounds.min.y - 0.5f || p.y > bounds.max.y) return false;
            }
            d.y = 0;
            return d.magnitude < safeRadius;
        }

        void Update()
        {
            var flow = GameFlow.Instance;
            var bird = BirdController.Instance;
            if (flow != null && flow.State == FlowState.Paused) return;
            if (flow == null || bird == null || !flow.IsPlaying) { Progress = 0f; return; }

            // Проверяем положение каждый кадр, включая старт внутри зоны и телепортацию.
            var position = bird.transform.position + Vector3.up * 0.42f;
            BirdInZone = _zone != null ? _zone.bounds.Contains(position) : InSafeZone(position);

            if (!BirdInZone) { Progress = 0f; return; }

            // Сдать добычу
            if (bird.Carried != null)
            {
                var p = bird.TakeCargo();
                Deposit(p);
            }

            if (!flow.QuestDone)
            {
                Progress = 0f;
                return;
            }

            Progress += Time.deltaTime / Mathf.Max(0.1f, EvacTime);
            if (Progress >= 1f)
            {
                Progress = 1f;
                flow.EndRound(true, "Эвакуация");
            }
        }

        void Deposit(Pickup p)
        {
            if (p == null) return;
            Vector3 pile = (pilePoint != null ? pilePoint.position : feeder.position + Vector3.up * 2.6f)
                           + new Vector3(Random.Range(-0.8f, 0.8f), 0.1f * _pile.Count, Random.Range(-0.8f, 0.8f));
            p.Deposit(pile);
            _pile.Add(p);
            if (ChaosManager.Instance != null) ChaosManager.Instance.AddLoot(p.value, p.displayName, pile);
            Effects.Burst(pile, PC.Gold, 10, 3f, 0.1f);
            if (p.IsQuest && GameFlow.Instance != null) GameFlow.Instance.CompleteQuest();
        }

        /// <summary>Птицу поймали (сачок охраны, сеть дрона).</summary>
        public void OnBirdCaught(string reason)
        {
            var flow = GameFlow.Instance;
            var bird = BirdController.Instance;
            if (flow == null || bird == null || !flow.IsPlaying) return;
            if (InSafeZone(bird.transform.position)) return;
            StartCoroutine(CaughtRoutine(reason, bird, flow));
        }

        IEnumerator CaughtRoutine(string reason, BirdController bird, GameFlow flow)
        {
            flow.SetState(FlowState.Caught);
            flow.Stats.timesCaught++;

            // Потеря груза: квестовый предмет возвращается на место, остальное — «конфисковано»
            var carried = bird.TakeCargo();
            if (carried != null)
            {
                if (carried.IsQuest) carried.ReturnHome();
                else Destroy(carried.gameObject);
            }
            // Добыча в кормушке тоже не сохранена — её отбирают
            foreach (var p in _pile)
            {
                if (p == null) continue;
                if (p.IsQuest) continue; // задание уже засчитано
                Destroy(p.gameObject);
            }
            _pile.RemoveAll(p => p == null || !p.IsQuest);

            int lost = ChaosManager.Instance != null ? ChaosManager.Instance.LoseUnbanked() : 0;
            HUD.Big($"Поймали!\n{reason}" + (lost > 0 ? $"\nСгорело очков: {lost}" : ""), PC.Red);
            Effects.Burst(bird.transform.position + Vector3.up * 0.5f, PC.White, 16, 5f, 0.1f);
            bird.ControlsLocked = true;
            bird.Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            bird.Body.isKinematic = true;
            bird.gameObject.SetActive(true);

            yield return new WaitForSeconds(respawnDelay);

            bird.Body.isKinematic = false;
            bird.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 rp = respawnPoint != null ? respawnPoint.position : feeder.position + Vector3.up * 3f;
            bird.Teleport(rp, respawnPoint != null ? respawnPoint.eulerAngles.y : 0f);
            bird.ControlsLocked = false;
            if (ChaosManager.Instance != null) ChaosManager.Instance.CoolDownAfterCatch();
            // Преследователи на пару секунд теряют птицу
            foreach (var n in NPCAgent.All)
                if (n.type != NPCType.Passerby) n.Stun(2.5f);
            var cam = CameraFollow.Instance;
            if (cam != null) cam.Snap();
            flow.FinishRecovery();
        }
    }
}
