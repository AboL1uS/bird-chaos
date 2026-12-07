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

        public Vector3[] Nodes { get; private set; } = new Vector3[0];

        float _nextSpawn;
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
            // При резком росте угрозы — сразу «десант» новых врагов
            if (lvl > prev) _nextSpawn = 0f;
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
            if (Time.time < _nextSpawn) return;
            _nextSpawn = Time.time + spawnInterval;

            int level = ChaosManager.Instance != null ? ChaosManager.Instance.HeatLevel : 1;
            var counts = new Dictionary<NPCType, int>();
            foreach (var n in NPCAgent.All)
            {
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
