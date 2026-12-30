using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    public enum NPCType
    {
        Passerby,  // ур. 1 — прохожие (игнорируют птиц, но их можно обгадить)
        Janitor,   // ур. 2 — дворник: гоняется и бьёт метлой (оглушение, птица роняет добычу)
        Babushka,  // ур. 2 — бабка: кидается тапками
        Guard,     // ур. 3 — охрана с сачком: ловит низко летящую птицу -> потеря несохранённой добычи
        Drone      // ур. 4 — спецназ: дрон с сеткомётом, летает на любой высоте
    }

    /// <summary>
    /// Поведение одного NPC: блуждание по улицам, погоня за птицей, атака по типу.
    /// Навигация без NavMesh — по графу перекрёстков города (HeatLevelAI.Nodes) + прямая видимость.
    /// </summary>
    public class NPCAgent : MonoBehaviour
    {
        public static readonly List<NPCAgent> All = new List<NPCAgent>();

        public NPCType type;
        public float speed = 1.5f;
        public float detectRange = 15f;
        public float maxBirdHeight = 6f;
        [Tooltip("Дрон-перехватчик: вызывается, когда птица долго висит в небе (см. HeatLevelAI → Небо)")]
        public bool skyPatrol;
        [Header("Части тела для анимации")]
        public Transform body;
        public PersonRig rig;

        float _stunnedUntil;
        float _reactUntil;
        float _nextAttack;
        float _attackAnimUntil;
        int _node = -1;
        int _prevNode = -1;
        Vector3 _lane;
        bool _chasing;
        float _nextShout;
        // Застревание: если за 1.5 с не приблизились к цели — меняем маршрут
        float _stuckCheckAt;
        float _stuckBestDist = float.MaxValue;
        // Дрон-перехватчик
        float _birdLowFor;
        float _idleFor;
        bool _gaveUp;
        // Анти-фарм: один и тот же человек приносит ОХ не чаще раза в 3 с и всё меньше с каждым разом,
        // а после оглушения помётом 2.5 с невосприимчив к новому оглушению (нельзя держать охрану в стане вечно)
        int _harassCount;
        float _nextHarassReward;
        float _poopStunImmuneUntil;

        CapsuleCollider _cap;
        static readonly RaycastHit[] CastHits = new RaycastHit[16];
        static readonly Collider[] Overlaps = new Collider[16];
        // «Корпус» пешехода для проверки препятствий: от колен до плеч, чтобы не цеплять бордюры и газоны
        const float BodyLow = 0.75f, BodyHigh = 1.5f, BodyRadius = 0.3f;

        public bool Stunned => Time.time < _stunnedUntil;
        public bool IsChasing => _chasing;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            float roundMult = 1f + 0.12f * (RunData.Round - 1);
            speed *= roundMult;
            RollLane();
            _nextAttack = Time.time + 1.5f;
            _cap = GetComponent<CapsuleCollider>();
            if (type != NPCType.Drone) ResolvePenetration(); // мог заспавниться внутри машины
        }

        /// <summary>Полоса движения по улице. Машины припаркованы в 2.65–4.55 м от оси улицы,
        /// поэтому пешеходы ходят по полосе ±2.2 м и не упираются в них.</summary>
        void RollLane()
        {
            _lane = new Vector3(Random.Range(-2.2f, 2.2f), 0, Random.Range(-2.2f, 2.2f));
        }

        public void Stun(float duration)
        {
            _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + duration);
            HUD.Popup(transform.position + Vector3.up * 2.2f, "@#!%", PC.White);
        }

        public void OnPooped()
        {
            var mods = ModifierEffectHandler.Instance;
            float mult = mods != null ? mods.PoopChaosMult : 1f;
            if (type == NPCType.Passerby)
            {
                _reactUntil = Time.time + 2f;
                Shout(Random.value < 0.5f ? "ФУ!" : "Ах ты ж!");
                HarassAward(10 * mult, "Обгадил прохожего");
            }
            else
            {
                if (!Stunned && Time.time >= _poopStunImmuneUntil)
                {
                    float t = mods != null ? mods.PoopStunTime : 1.5f;
                    Stun(t);
                    _poopStunImmuneUntil = Time.time + t + 2.5f;
                }
                else if (!Stunned) Shout("Не возьмёшь!");
                HarassAward(15 * mult, type == NPCType.Drone ? "Залепил камеру дрона" : "Обгадил " + Title);
            }
        }

        public void HitByObject(Pickup p)
        {
            Stun(1.5f);
            Shout("ОЙ!");
            HarassAward(15, "Прямо по голове!");
        }

        /// <summary>ОХ за пакость конкретному человеку: 100% → 50% → 25%, дальше ничего; не чаще раза в 3 с.</summary>
        void HarassAward(float amount, string reason)
        {
            if (Time.time < _nextHarassReward || _harassCount >= 3) return;
            _nextHarassReward = Time.time + 3f;
            int value = Mathf.Max(1, Mathf.RoundToInt(amount / (1 << _harassCount)));
            _harassCount++;
            Award(value, reason);
        }

        string Title
        {
            get
            {
                switch (type)
                {
                    case NPCType.Janitor: return "дворника";
                    case NPCType.Babushka: return "бабку";
                    case NPCType.Guard: return "охранника";
                    case NPCType.Drone: return "дрон";
                    default: return "прохожего";
                }
            }
        }

        void Award(int amount, string reason)
        {
            if (ChaosManager.Instance != null) ChaosManager.Instance.AddChaos(amount, reason, transform.position + Vector3.up);
        }

        void Shout(string text)
        {
            if (Time.time < _nextShout) return;
            _nextShout = Time.time + 1.2f;
            HUD.Popup(transform.position + Vector3.up * 2.3f, text, PC.White);
        }

        // ---------------------------------------------------------------------------------------
        void Update()
        {
            float dt = Time.deltaTime;
            var flow = GameFlow.Instance;
            if (flow != null && !flow.IsPlaying && flow.State != FlowState.Caught) return;

            if (Stunned)
            {
                if (body != null) body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 20f) * 8f, 0, Mathf.Sin(Time.time * 13f) * 8f);
                if (type == NPCType.Drone) transform.position += Vector3.down * 0.5f * dt;
                Animate(0f, dt);
                return;
            }
            if (body != null) body.localRotation = Quaternion.identity;

            var bird = BirdController.Instance;
            var ai = HeatLevelAI.Instance;
            bool birdSafe = bird == null || (EvacuationManager.Instance != null && EvacuationManager.Instance.InSafeZone(bird.transform.position));

            if (type == NPCType.Drone)
            {
                UpdateDrone(bird, birdSafe, dt);
                return;
            }

            float birdHeight = bird != null ? bird.transform.position.y : 999f;
            Vector3 birdFlat = bird != null ? new Vector3(bird.transform.position.x, 0, bird.transform.position.z) : Vector3.zero;
            Vector3 myFlat = new Vector3(transform.position.x, 0, transform.position.z);
            float flatDist = Vector3.Distance(birdFlat, myFlat);

            _chasing = type != NPCType.Passerby && bird != null && !birdSafe
                       && flatDist < detectRange && birdHeight < maxBirdHeight && !bird.ControlsLocked;

            Vector3 dest;
            float moveSpeed = speed;
            if (Time.time < _reactUntil)
            {
                dest = myFlat; // стоит и возмущается
                moveSpeed = 0f;
                if (bird != null) Face(birdFlat - myFlat, dt);
            }
            else if (_chasing)
            {
                bool visible = ai == null || ai.LineClear(transform.position + Vector3.up, bird.transform.position);
                if (!visible)
                    dest = NextNodeToward(birdFlat, ai);
                else
                {
                    dest = birdFlat;
                    _node = -1;
                }
                if (visible && type == NPCType.Babushka && flatDist < 7f) moveSpeed = 0f; // бабка стреляет издалека
                if (visible) TryAttack(bird, flatDist, birdHeight);
            }
            else
            {
                dest = Wander(ai);
            }

            Vector3 delta = dest - myFlat;
            delta.y = 0;
            float step = 0f;
            if (delta.magnitude > 0.25f && moveSpeed > 0f)
            {
                Vector3 dir = Avoid(delta.normalized);
                step = moveSpeed;
                transform.position += dir * moveSpeed * dt;
                Face(dir, dt);
                if (!_chasing) CheckStuck(delta.magnitude);
            }
            var p = transform.position;
            p.y = 0f;
            transform.position = p;
            ResolvePenetration();
            Animate(step, dt);
        }

        Vector3 Wander(HeatLevelAI ai)
        {
            if (ai == null || ai.Nodes.Length == 0) return transform.position;
            if (_node < 0) _node = ai.NearestNode(transform.position);
            Vector3 target = ai.Nodes[_node] + _lane;
            if (Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z), target) < 0.6f)
            {
                int next = ai.RandomNeighbor(_node, _prevNode);
                _prevNode = _node;
                _node = next;
                target = ai.Nodes[_node] + _lane;
                _stuckBestDist = float.MaxValue;
            }
            return target;
        }

        Vector3 NextNodeToward(Vector3 goal, HeatLevelAI ai)
        {
            if (_node < 0) _node = ai.NearestNode(transform.position);
            Vector3 target = ai.Nodes[_node];
            if (Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z), target) < 1f)
            {
                _prevNode = _node;
                _node = ai.NeighborClosestTo(_node, goal);
                target = ai.Nodes[_node];
            }
            return target;
        }

        Vector3 Avoid(Vector3 dir)
        {
            if (!BodyBlocked(dir, 1.6f)) return dir;
            for (int i = 1; i <= 5; i++)
            {
                for (int s = 1; s >= -1; s -= 2)
                {
                    Vector3 d = Quaternion.Euler(0, 30f * i * s, 0) * dir;
                    if (!BodyBlocked(d, 1.6f)) return d;
                }
            }
            return -dir;
        }

        /// <summary>Твёрдое препятствие для пешехода: любые статичные коллайдеры (дома, машины, скамейки, киоски,
        /// фонари, деревья). Не считаются: триггеры, подвижные предметы (урны, еда), другие NPC и птица.</summary>
        bool IsSolid(Collider c)
        {
            if (c == null || c.isTrigger) return false;
            if (c.transform.IsChildOf(transform)) return false;
            var rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic) return false;
            if (rb != null && (rb.GetComponent<NPCAgent>() != null || rb.GetComponent<BirdController>() != null || rb.GetComponent<Pickup>() != null))
                return false;
            return true;
        }

        bool BodyBlocked(Vector3 dir, float dist)
        {
            Vector3 pos = transform.position;
            Vector3 a = pos + Vector3.up * BodyLow, b = pos + Vector3.up * BodyHigh;
            int n = Physics.CapsuleCastNonAlloc(a, b, BodyRadius, dir, CastHits, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                // distance 0 = уже пересекаемся; это разруливает ResolvePenetration
                if (CastHits[i].distance <= 0f) continue;
                if (IsSolid(CastHits[i].collider)) return true;
            }
            return false;
        }

        /// <summary>Выталкивает пешехода из машин и прочих препятствий (по горизонтали).
        /// Страховка на случай спавна внутри объекта или резкой погони.</summary>
        void ResolvePenetration()
        {
            if (_cap == null) return;
            for (int iter = 0; iter < 3; iter++)
            {
                Vector3 pos = transform.position;
                int n = Physics.OverlapCapsuleNonAlloc(pos + Vector3.up * BodyLow, pos + Vector3.up * BodyHigh, BodyRadius,
                    Overlaps, ~0, QueryTriggerInteraction.Ignore);
                Vector3 push = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    var c = Overlaps[i];
                    if (!IsSolid(c)) continue;
                    if (Physics.ComputePenetration(_cap, pos, transform.rotation, c, c.transform.position, c.transform.rotation,
                            out Vector3 dir, out float dist))
                    {
                        Vector3 flat = new Vector3(dir.x, 0f, dir.z);
                        if (flat.magnitude > 0.3f)
                        {
                            push += flat.normalized * (dist * flat.magnitude + 0.01f);
                        }
                        else
                        {
                            // Физика предлагает вытолкнуть вверх (низкий объект вроде скамейки) — выходим вбок, от центра
                            Vector3 away = pos - c.bounds.center;
                            away.y = 0f;
                            if (away.sqrMagnitude < 1e-4f) away = -transform.forward;
                            push += away.normalized * 0.1f;
                        }
                    }
                }
                if (push == Vector3.zero) return;
                transform.position = pos + push;
            }
        }

        void CheckStuck(float distToDest)
        {
            if (distToDest < _stuckBestDist - 0.3f)
            {
                _stuckBestDist = distToDest;
                _stuckCheckAt = Time.time + 1.5f;
                return;
            }
            if (Time.time < _stuckCheckAt) return;
            // Упёрлись: идём к соседнему перекрёстку другой полосой
            var ai = HeatLevelAI.Instance;
            if (ai != null && ai.Nodes.Length > 0 && _node >= 0)
            {
                int next = ai.RandomNeighbor(_node, -1);
                _prevNode = _node;
                _node = next;
            }
            RollLane();
            _stuckBestDist = float.MaxValue;
            _stuckCheckAt = Time.time + 1.5f;
        }

        void Face(Vector3 dir, float dt)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * dt));
        }

        void TryAttack(BirdController bird, float flatDist, float birdHeight)
        {
            if (Time.time < _nextAttack || bird.Stunned) return;
            switch (type)
            {
                case NPCType.Janitor:
                    if (flatDist < 2.1f && birdHeight < 2.6f)
                    {
                        _nextAttack = Time.time + 2.5f;
                        _attackAnimUntil = Time.time + 0.4f;
                        Vector3 kb = (bird.transform.position - transform.position).normalized * 7f + Vector3.up * 5f;
                        bird.Stun(1.4f, "ШМЯК МЕТЛОЙ!", kb);
                        Shout("Кыш отсюда!");
                    }
                    break;
                case NPCType.Babushka:
                    if (flatDist < 12f)
                    {
                        _nextAttack = Time.time + Mathf.Max(1.4f, 3.2f - 0.3f * (RunData.Round - 1));
                        _attackAnimUntil = Time.time + 0.4f;
                        Slipper.Throw(transform.position + Vector3.up * 1.7f + transform.forward * 0.3f, bird, this);
                        Shout(Random.value < 0.5f ? "Ах ты ж зараза!" : "Ну, погоди!");
                    }
                    break;
                case NPCType.Guard:
                    if (flatDist < 2.4f && birdHeight < 3.4f)
                    {
                        _nextAttack = Time.time + 3f;
                        _attackAnimUntil = Time.time + 0.5f;
                        if (EvacuationManager.Instance != null) EvacuationManager.Instance.OnBirdCaught("Охранник поймал сачком!");
                    }
                    break;
            }
        }

        void UpdateDrone(BirdController bird, bool birdSafe, float dt)
        {
            var ai = HeatLevelAI.Instance;
            Vector3 pos = transform.position;
            Vector3 dest;
            _chasing = bird != null && !birdSafe && !bird.ControlsLocked;
            if (skyPatrol)
            {
                // Перехватчик охотится только в небе. Птица опустилась ниже skyHeight на 1 с —
                // дрон окончательно теряет её и улетает (раньше снова цеплялся при каждом взмахе выше 9.5 м).
                bool low = bird == null || bird.transform.position.y < (ai != null ? ai.skyHeight : 14f);
                _birdLowFor = low ? _birdLowFor + dt : 0f;
                if (_birdLowFor >= 1f) _gaveUp = true;
                _chasing &= !_gaveUp;
                _idleFor = _chasing ? 0f : _idleFor + dt;
                if (_idleFor > 5f) { Destroy(gameObject); return; }
            }
            if (_chasing)
            {
                dest = bird.transform.position + Vector3.up * 0.4f;
                bool visible = ai == null || ai.LineClear(pos, dest);
                if (!visible)
                {
                    float clearance = CityGenerator.DroneClearance;
                    dest = pos.y < clearance - 0.1f
                        ? new Vector3(pos.x, clearance, pos.z)
                        : new Vector3(dest.x, clearance, dest.z);
                }
                bool canNet = !skyPatrol || bird.transform.position.y >= (ai != null ? ai.skyHeight : 14f);
                if (canNet && visible && Time.time >= _nextAttack && Vector3.Distance(pos, bird.transform.position + Vector3.up * 0.4f) < 1.9f && !bird.Stunned)
                {
                    _nextAttack = Time.time + 3f;
                    if (EvacuationManager.Instance != null) EvacuationManager.Instance.OnBirdCaught("Дрон спецназа накрыл сетью!");
                }
            }
            else if (skyPatrol)
            {
                dest = pos + transform.forward * 10f;
                dest.y = CityGenerator.DroneClearance;
            }
            else
            {
                Vector3 w = Wander(ai);
                dest = new Vector3(w.x, 18f, w.z);
            }
            Vector3 delta = dest - pos;
            float sp = speed * (_chasing ? 1f : 0.5f);
            if (delta.magnitude > 0.1f) transform.position = pos + Vector3.ClampMagnitude(delta.normalized * sp * dt, delta.magnitude);
            if (transform.position.y < 1.5f) transform.position = new Vector3(transform.position.x, 1.5f, transform.position.z);
            Vector3 flat = new Vector3(delta.x, 0, delta.z);
            Face(flat, dt);
            if (body != null)
                body.localRotation = Quaternion.Euler(Mathf.Clamp(flat.magnitude * 2f, 0, 15f), 0, Mathf.Sin(Time.time * 3f) * 3f);
        }

        void Animate(float moveSpeed, float dt)
        {
            if (type == NPCType.Drone) return;
            if (rig == null) return;
            var bird = BirdController.Instance;
            bool reaching = _chasing && (type == NPCType.Guard || type == NPCType.Janitor);
            rig.Animate(moveSpeed, Time.time < _reactUntil, Time.time < _attackAnimUntil, reaching, bird != null ? bird.transform : null, dt);
        }
    }
}
