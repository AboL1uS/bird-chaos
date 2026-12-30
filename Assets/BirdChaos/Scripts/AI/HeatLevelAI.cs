using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ №2 HeatLevelAI.
    /// Спавнит и поддерживает население города в зависимости от Уровня Угрозы:
    ///   1 — прохожие; 2 — + дворники и бабки; 3 — + охрана с сачками; 4 — + дроны спецназа.
    /// Каждый следующий раунд добавляет охраны/дронов и ускоряет NPC (эскалация).
    /// Также хранит граф перекрёстков для навигации без NavMesh.
    /// </summary>
    public class HeatLevelAI : MonoBehaviour
    {
        public static HeatLevelAI Instance { get; private set; }

        [Header("Граф улиц (задаётся генератором города)")]
        public Vector3 gridOrigin;
        public int gridCount = 5;
        public float gridStep = 42f;

        [Header("Спавн")]
        public float spawnInterval = 0.8f;
        public float minSpawnDistance = 22f;

        [Header("Небо: защита от «отсидки» в высоте")]
        [Tooltip("Выше этой высоты птицу видно со всего города")]
        public float skyHeight = 14f;
        [Tooltip("Сколько секунд подряд выше skyHeight до вылета перехватчика. Главный ограничитель высоты — выносливость, дрон лишь страховка")]
        public float skyGraceSeconds = 12f;
        [Tooltip("Как быстро заметность спадает ниже skyHeight (в секундах заметности за секунду)")]
        public float skyDecayRate = 4f;
        [Tooltip("Скорость перехватчика. Обычный полёт птицы 11, рывок 17.6")]
        public float interceptorSpeed = 11f;

        public Vector3[] Nodes { get; private set; } = new Vector3[0];
        /// <summary>Заметность в небе 0..1 (1 = вылетел перехватчик). Можно вывести в HUD.</summary>
        public float SkyExposure01 => Mathf.Clamp01(_exposure / Mathf.Max(0.1f, skyGraceSeconds));

        float _nextSpawn;
        float _exposure;
        bool _skyWarned;
        bool _skyAlarm;
        float _nextSkySpawn;
        static readonly RaycastHit[] Hits = new RaycastHit[16];

        void Awake()
        {
            Instance = this;
            BuildNodes();
        }

        public void BuildNodes()
        {
            Nodes = new Vector3[gridCount * gridCount];
            for (int x = 0; x < gridCount; x++)
                for (int z = 0; z < gridCount; z++)
                    Nodes[x * gridCount + z] = gridOrigin + new Vector3(x * gridStep, 0, z * gridStep);
        }

        void Start()
        {
            // Стартовая толпа прохожих — сразу по всему городу
            int start = Desired(NPCType.Passerby, 1);
            for (int i = 0; i < start; i++) Spawn(NPCType.Passerby, true);
            if (ChaosManager.Instance != null) ChaosManager.Instance.HeatLevelChanged += OnHeatChanged;
        }

        void OnDestroy()
        {
            if (ChaosManager.Instance != null) ChaosManager.Instance.HeatLevelChanged -= OnHeatChanged;
        }

        void OnHeatChanged(int prev, int lvl)
        {
            _nextSpawn = 0f;
            if (lvl >= prev) return;

            // Выводим лишних преследователей при снижении угрозы.
            var remaining = new Dictionary<NPCType, int>();
            for (int i = NPCAgent.All.Count - 1; i >= 0; i--)
            {
                var npc = NPCAgent.All[i];
                if (npc.type == NPCType.Passerby || npc.skyPatrol) continue;
                if (!remaining.TryGetValue(npc.type, out int allowance))
                    allowance = Desired(npc.type, lvl);

                if (allowance > 0) remaining[npc.type] = allowance - 1;
                else
                {
                    remaining[npc.type] = 0;
                    npc.gameObject.SetActive(false);
                    Destroy(npc.gameObject);
                }
            }
        }

        /// <summary>Сколько NPC каждого типа должно быть на данном уровне угрозы.</summary>
        public static int Desired(NPCType t, int level)
        {
            int extra = RunData.Round - 1;
            switch (t)
            {
                case NPCType.Passerby: return level >= 4 ? 8 : 12;
                case NPCType.Janitor: return level >= 2 ? 2 + (level >= 3 ? 1 : 0) : 0;
                case NPCType.Babushka: return level >= 2 ? 2 : 0;
                case NPCType.Guard: return level >= 3 ? 3 + (level >= 4 ? 1 : 0) + extra : 0;
                case NPCType.Drone: return level >= 4 ? 2 + extra : 0;
            }
            return 0;
        }

        void Update()
        {
            var flow = GameFlow.Instance;
            if (flow != null && !flow.IsPlaying) return;
            UpdateSky(Time.deltaTime);
            if (Time.time < _nextSpawn) return;
            _nextSpawn = Time.time + spawnInterval;

            int level = ChaosManager.Instance != null ? ChaosManager.Instance.HeatLevel : 1;
            var counts = new Dictionary<NPCType, int>();
            foreach (var n in NPCAgent.All)
            {
                if (n.skyPatrol) continue;
                counts.TryGetValue(n.type, out int c);
                counts[n.type] = c + 1;
            }
            foreach (NPCType t in System.Enum.GetValues(typeof(NPCType)))
            {
                counts.TryGetValue(t, out int have);
                if (have < Desired(t, level)) Spawn(t, false);
            }
        }

        public NPCAgent Spawn(NPCType type, bool anywhere)
        {
            if (Nodes.Length == 0) return null;
            Vector3 birdPos = BirdController.Instance != null ? BirdController.Instance.transform.position : Vector3.zero;
            Vector3 pos = Nodes[Random.Range(0, Nodes.Length)];
            for (int tries = 0; tries < 12 && !anywhere; tries++)
            {
                pos = Nodes[Random.Range(0, Nodes.Length)];
                float d = Vector3.Distance(new Vector3(birdPos.x, 0, birdPos.z), pos);
                if (d > minSpawnDistance && d < 110f) break;
            }
            pos += new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
            if (type == NPCType.Drone) pos.y = 22f;
            var npc = Factory.CreateNPC(type, pos, Random.Range(0, 10000));
            npc.transform.SetParent(transform, true);
            return npc;
        }

        // ------------------------------------------------------------------ Небо
        /// <summary>
        /// Страховка поверх выносливости (главный ограничитель высоты — BirdController, «Высота»):
        /// если птица всё же держится выше skyHeight дольше skyGraceSeconds, вылетает дрон-перехватчик.
        /// Спустилась ниже skyHeight — он не может её поймать, а через секунду улетает.
        /// </summary>
        void UpdateSky(float dt)
        {
            var bird = BirdController.Instance;
            if (bird == null) return;
            if (bird.ControlsLocked)
            {
                // Поймали — после возврата в кормушку заметность начинается с нуля
                _exposure = 0f; _skyWarned = false; _skyAlarm = false;
                return;
            }
            float y = bird.transform.position.y;
            bool safe = EvacuationManager.Instance != null && EvacuationManager.Instance.InSafeZone(bird.transform.position);

            // Считаем только настоящее «небо» выше skyHeight; полёт ниже и невысокие крыши не в счёт.
            // Заметность ограничена сверху, поэтому, спустившись, птица быстро «остывает»
            // (раньше она копилась без предела, и после долгого полёта дрон вылетал сразу при новом подъёме).
            if (!safe && y > skyHeight) _exposure = Mathf.Min(skyGraceSeconds, _exposure + dt);
            else _exposure = Mathf.Max(0f, _exposure - skyDecayRate * dt);

            if (!_skyWarned && _exposure > skyGraceSeconds * 0.5f)
            {
                _skyWarned = true;
                HUD.Toast("Слишком высоко: тебя видит весь город. Снижайся к улицам!");
            }
            if (_exposure <= 0f) { _skyWarned = false; _skyAlarm = false; }

            if (_exposure < skyGraceSeconds || y <= skyHeight) return;

            if (!_skyAlarm)
            {
                _skyAlarm = true;
                HUD.Big("Заметили в небе!\nВылетел дрон-перехватчик. Ныряй к улицам!", PC.Red);
            }

            // Один перехватчик; с 3-го раунда — два
            int want = RunData.Round >= 3 ? 2 : 1;
            int have = 0;
            foreach (var n in NPCAgent.All) if (n.skyPatrol) have++;
            if (have < want && Time.time >= _nextSkySpawn)
            {
                _nextSkySpawn = Time.time + 4f;
                SpawnSkyDrone(bird.transform.position);
            }
        }

        void SpawnSkyDrone(Vector3 birdPos)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            Vector3 pos = birdPos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 26f;
            pos.y = Mathf.Clamp(birdPos.y + 4f, skyHeight, CityGenerator.DroneClearance);
            var npc = Factory.CreateNPC(NPCType.Drone, pos, Random.Range(0, 10000));
            npc.skyPatrol = true;
            npc.speed = interceptorSpeed;
            npc.transform.SetParent(transform, true);
        }

        // ------------------------------------------------------------------ Навигация
        public int NearestNode(Vector3 p)
        {
            int best = 0;
            float bd = float.MaxValue;
            for (int i = 0; i < Nodes.Length; i++)
            {
                float d = (new Vector3(p.x, 0, p.z) - Nodes[i]).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public List<int> Neighbors(int i)
        {
            var list = new List<int>(4);
            int x = i / gridCount, z = i % gridCount;
            if (x > 0) list.Add((x - 1) * gridCount + z);
            if (x < gridCount - 1) list.Add((x + 1) * gridCount + z);
            if (z > 0) list.Add(x * gridCount + z - 1);
            if (z < gridCount - 1) list.Add(x * gridCount + z + 1);
            return list;
        }

        public int RandomNeighbor(int i, int avoid)
        {
            var n = Neighbors(i);
            if (n.Count == 0) return i;
            if (n.Count > 1) n.Remove(avoid);
            return n[Random.Range(0, n.Count)];
        }

        public int NeighborClosestTo(int i, Vector3 goal)
        {
            int best = i;
            float bd = (Nodes[i] - goal).sqrMagnitude;
            foreach (int n in Neighbors(i))
            {
                float d = (Nodes[n] - goal).sqrMagnitude;
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        /// <summary>Есть ли прямая видимость между точками (мешают только здания).</summary>
        public bool LineClear(Vector3 a, Vector3 b)
        {
            a.y = Mathf.Max(a.y, 0.9f);
            b.y = Mathf.Max(b.y, 0.9f);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            return !IsObstacleHit(a, d / len, len);
        }

        public static bool IsObstacleHit(Vector3 origin, Vector3 dir, float dist)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, Hits, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Hits[i].collider.GetComponentInParent<Obstacle>() != null) return true;
            return false;
        }
    }
}
