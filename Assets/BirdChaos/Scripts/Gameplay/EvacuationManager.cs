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
        int _zoneContacts;

        void Awake() { Instance = this; }

        public bool InSafeZone(Vector3 p)
        {
            if (feeder == null) return false;
            Vector3 d = p - feeder.position;
            d.y = 0;
            return d.magnitude < safeRadius;
        }

        // Вызываются из FeederZone
        public void ZoneEnter(BirdController bird) { _zoneContacts++; BirdInZone = true; }
        public void ZoneExit(BirdController bird)
        {
            _zoneContacts = Mathf.Max(0, _zoneContacts - 1);
            if (_zoneContacts == 0) BirdInZone = false;
        }

        void Update()
        {
            var flow = GameFlow.Instance;
            var bird = BirdController.Instance;
            if (flow == null || bird == null || !flow.IsPlaying) { Progress = 0f; return; }

            // Подстраховка: зона считается по расстоянию, если физический триггер «пропустил» выход
            if (BirdInZone && !InSafeZone(bird.transform.position)) { BirdInZone = false; _zoneContacts = 0; }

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
            HUD.Big($"ПОЙМАЛИ! {reason}\nПотеряно {lost} ОХ", PC.Red);
            Effects.Burst(bird.transform.position + Vector3.up * 0.5f, PC.White, 16, 5f, 0.1f);
            bird.ControlsLocked = true;
            bird.Body.isKinematic = true;
            bird.gameObject.SetActive(true);

            yield return new WaitForSeconds(respawnDelay);

            bird.Body.isKinematic = false;
            Vector3 rp = respawnPoint != null ? respawnPoint.position : feeder.position + Vector3.up * 3f;
            bird.Teleport(rp, respawnPoint != null ? respawnPoint.eulerAngles.y : 0f);
            bird.ControlsLocked = false;
            if (ChaosManager.Instance != null) ChaosManager.Instance.CoolDownAfterCatch();
            // Преследователи на пару секунд теряют птицу
            foreach (var n in NPCAgent.All)
                if (n.type != NPCType.Passerby) n.Stun(2.5f);
            var cam = CameraFollow.Instance;
            if (cam != null) cam.Snap();
            flow.SetState(FlowState.Playing);
        }
    }
}
