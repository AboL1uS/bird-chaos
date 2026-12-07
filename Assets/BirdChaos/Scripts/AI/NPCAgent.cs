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
        [Header("Части тела для анимации")]
        public Transform legLeft, legRight, armLeft, armRight, body;

        float _stunnedUntil;
        float _reactUntil;
        float _nextAttack;
        float _attackAnimUntil;
        int _node = -1;
        int _prevNode = -1;
        Vector3 _lane;
        float _walkPhase;
        bool _chasing;
        float _nextShout;

        public bool Stunned => Time.time < _stunnedUntil;
        public bool IsChasing => _chasing;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            float roundMult = 1f + 0.12f * (RunData.Round - 1);
            speed *= roundMult;
            _lane = new Vector3(Random.Range(-3.8f, 3.8f), 0, Random.Range(-3.8f, 3.8f));
            _nextAttack = Time.time + 1.5f;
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
                Award(Mathf.RoundToInt(10 * mult), "Обгадил прохожего");
            }
            else
            {
                Stun(mods != null ? mods.PoopStunTime : 1.5f);
                Award(Mathf.RoundToInt(15 * mult), type == NPCType.Drone ? "Залепил камеру дрона" : "Обгадил " + Title);
            }
        }

        public void HitByObject(Pickup p)
        {
            Stun(1.5f);
            Shout("ОЙ!");
            Award(15, "Прямо по голове!");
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
                if (ai != null && !ai.LineClear(transform.position, bird.transform.position))
                    dest = NextNodeToward(birdFlat, ai);
                else
                {
                    dest = birdFlat;
                    _node = -1;
                }
                if (type == NPCType.Babushka && flatDist < 7f) moveSpeed = 0f; // бабка стреляет издалека
                TryAttack(bird, flatDist, birdHeight);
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
            }
            var p = transform.position;
            p.y = 0f;
            transform.position = p;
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
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            if (!HeatLevelAI.IsObstacleHit(origin, dir, 1.6f)) return dir;
            for (int i = 1; i <= 4; i++)
            {
                foreach (int s in new[] { 1, -1 })
                {
                    Vector3 d = Quaternion.Euler(0, 30f * i * s, 0) * dir;
                    if (!HeatLevelAI.IsObstacleHit(origin, d, 1.6f)) return d;
                }
            }
            return -dir;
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
                    if (flatDist < 12f && HeatLevelAI.Instance != null && HeatLevelAI.Instance.LineClear(transform.position, bird.transform.position))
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
            if (_chasing)
            {
                dest = bird.transform.position + Vector3.up * 0.4f;
                if (ai != null && !ai.LineClear(pos, dest)) dest.y = Mathf.Max(dest.y, 26f); // перелетаем крыши
                if (Time.time >= _nextAttack && Vector3.Distance(pos, bird.transform.position + Vector3.up * 0.4f) < 1.9f && !bird.Stunned)
                {
                    _nextAttack = Time.time + 3f;
                    if (EvacuationManager.Instance != null) EvacuationManager.Instance.OnBirdCaught("Дрон спецназа накрыл сетью!");
                }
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
            _walkPhase += dt * (moveSpeed > 0.01f ? 4f + moveSpeed * 1.5f : 0f);
            float amp = moveSpeed > 0.01f ? Mathf.Clamp(15f + moveSpeed * 6f, 0f, 45f) : 0f;
            float s = Mathf.Sin(_walkPhase) * amp;
            if (legLeft != null) legLeft.localRotation = Quaternion.Euler(s, 0, 0);
            if (legRight != null) legRight.localRotation = Quaternion.Euler(-s, 0, 0);

            bool angry = Time.time < _reactUntil;
            bool attacking = Time.time < _attackAnimUntil;
            if (armLeft != null)
                armLeft.localRotation = angry ? Quaternion.Euler(-150f + Mathf.Sin(Time.time * 18f) * 25f, 0, 10f) : Quaternion.Euler(-s, 0, 0);
            if (armRight != null)
            {
                if (attacking) armRight.localRotation = Quaternion.Euler(-120f, 0, 0);
                else if (_chasing && (type == NPCType.Guard || type == NPCType.Janitor)) armRight.localRotation = Quaternion.Euler(-60f + Mathf.Sin(Time.time * 6f) * 15f, 0, 0);
                else if (angry) armRight.localRotation = Quaternion.Euler(-150f + Mathf.Cos(Time.time * 18f) * 25f, 0, -10f);
                else armRight.localRotation = Quaternion.Euler(s, 0, 0);
            }
        }
    }
}
