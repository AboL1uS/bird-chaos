using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BirdChaos
{
    public enum FlowState { Intro, Playing, Caught, Paused, RoundSummary, Shop }

    /// <summary>
    /// Игровой цикл раунда (core loop из диздока): Подготовка → Вылет и задание → Хаос и погоня → Эвакуация → Магазин → следующий раунд.
    /// Хранит таймер, задание раунда, статистику для проверки гипотезы.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public float roundDuration = 240f;
        public int questBonus = 30;

        public FlowState State { get; private set; } = FlowState.Intro;
        public bool IsPlaying => State == FlowState.Playing;
        public float TimeLeft { get; private set; }
        public float Elapsed { get; private set; }
        public RoundStats Stats { get; private set; }
        public Pickup QuestItem { get; private set; }
        public bool QuestDone { get; private set; }
        public string QuestText { get; private set; } = "";
        public int LastBanked { get; private set; }
        public int LastLost { get; private set; }

        FlowState _beforePause;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            TimeLeft = roundDuration;
            Stats = new RoundStats { round = RunData.Round };
            foreach (var id in RunData.Owned) Stats.perks.Add(Modifiers.Get(id).title);
            SetState(FlowState.Intro);
        }

        void Start()
        {
            // Обязательное задание раунда: украсть случайный «заказ» и донести до кормушки
            var candidates = new List<Pickup>();
            foreach (var p in Pickup.All) if (p.isQuestCandidate) candidates.Add(p);
            if (candidates.Count > 0)
            {
                QuestItem = candidates[(RunData.Round * 7 + Random.Range(0, 1000)) % candidates.Count];
                QuestItem.MakeQuest();
                QuestText = $"Украсть «{QuestItem.displayName}» и принести в кормушку";
            }
            else
            {
                QuestText = "Набрать 40 ОХ";
            }
        }

        public void BeginRound()
        {
            SetState(FlowState.Playing);
            HUD.Big($"Раунд {RunData.Round}. Вылет!", PC.Yellow);
        }

        public void SetState(FlowState s)
        {
            State = s;
            Time.timeScale = (s == FlowState.Paused || s == FlowState.RoundSummary || s == FlowState.Shop || s == FlowState.Intro) ? 0f : 1f;
        }

        void Update()
        {
            bool lockCursor = State == FlowState.Playing || State == FlowState.Caught;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;

            if (InputReader.RestartPressed) { RestartRun(); return; }

            if (State == FlowState.Intro)
            {
                if (InputReader.ConfirmPressed || InputReader.Flap) BeginRound();
                return;
            }

            if (InputReader.PausePressed)
            {
                if (State == FlowState.Playing) { _beforePause = State; SetState(FlowState.Paused); }
                else if (State == FlowState.Paused) SetState(_beforePause);
            }

            if (State != FlowState.Playing && State != FlowState.Caught) return;

            float dt = Time.deltaTime;
            Elapsed += dt;
            TimeLeft -= dt;
            Stats.duration = Elapsed;
            if (QuestDone) Stats.riskTime += dt;

            if (!QuestDone && QuestItem == null && ChaosManager.Instance != null && ChaosManager.Instance.RoundChaos >= 40)
                CompleteQuest();

            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                EndRound(false, "Время вышло");
            }
        }

        public void CompleteQuest()
        {
            if (QuestDone) return;
            QuestDone = true;
            Stats.questDone = true;
            Stats.questDoneAt = Elapsed;
            HUD.Big("ЗАДАНИЕ ВЫПОЛНЕНО!\nСиди в кормушке, чтобы эвакуироваться… или ещё пошкодим?", PC.Green);
        }

        public void EndRound(bool evacuated, string result)
        {
            if (State == FlowState.RoundSummary || State == FlowState.Shop) return;
            Stats.result = result;
            if (evacuated)
            {
                int banked = ChaosManager.Instance != null ? ChaosManager.Instance.BankAll() : 0;
                if (QuestDone) banked += questBonus;
                LastBanked = banked;
                LastLost = 0;
                RunData.Wallet += banked;
                Stats.chaosBanked = banked;
            }
            else
            {
                LastBanked = 0;
                LastLost = ChaosManager.Instance != null ? ChaosManager.Instance.LoseUnbanked() : 0;
            }
            RunData.History.Add(Stats);
            PlaytestLogger.Write(Stats);
            SetState(FlowState.RoundSummary);
        }

        public void OpenShop() => SetState(FlowState.Shop);

        public void NextRound()
        {
            RunData.Round++;
            Reload();
        }

        public void RestartRun()
        {
            RunData.ResetRun();
            Reload();
        }

        static void Reload()
        {
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
                return;
            }
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.name);
#endif
        }
    }
}
