using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ «ПЕРЕМЕЩЕНИЕ / ФИЗИКА ПОЛЁТА».
    /// Аркадный полёт на Rigidbody: взмахи тратят выносливость, на скорости птица планирует,
    /// тяжёлая добыча делает полёт неуклюжим (медленнее, хуже набирает высоту, заносит на поворотах).
    /// Столкновения: тараном сбивает предметы, при ударе о стену на скорости — оглушение («БУМ!»).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BirdController : MonoBehaviour
    {
        public static BirdController Instance { get; private set; }

        [Header("Скорость")]
        public float flySpeed = 11f;
        public float groundSpeed = 4.5f;
        public float boostMultiplier = 1.6f;
        public float acceleration = 9f;
        [Header("Повороты")]
        public float turnSpeed = 140f;
        public float mouseTurn = 2.2f;
        public float airGrip = 4.5f;
        public float groundGrip = 14f;
        [Header("Вертикаль")]
        public float takeoffImpulse = 5.5f;
        public float flapAcceleration = 24f;
        public float maxClimb = 7f;
        public float glideGravity = 4.5f;
        public float glideMaxFall = -3.2f;
        public float fallGravity = 15f;
        public float descendAcceleration = 16f;
        public float maxFall = -15f;
        public float ceiling = 48f;
        [Header("Выносливость")]
        public float maxStamina = 100f;
        public float flapCost = 20f;
        public float boostCost = 28f;
        [Tooltip("Восстановление в планировании ниже высоты разреженного воздуха")]
        public float regenGlideLow = 8f;
        [Header("Высота (разреженный воздух)")]
        [Tooltip("Выше этой высоты выносливость в воздухе не восстанавливается, а взмахи дорожают")]
        public float thinAirHeight = 12f;
        [Tooltip("На сколько дорожают взмахи и рывок за каждые 10 м выше thinAirHeight (1 = +100%)")]
        public float thinAirCostPer10m = 1f;
        [Tooltip("Выдохлась в воздухе: взмахи и рывок недоступны, пока выносливость не восстановится до этого уровня")]
        public float exhaustRecover = 35f;
        public float regenGround = 45f;
        [Header("Груз")]
        [Tooltip("Насколько каждый кг добычи ухудшает скорость/набор высоты")]
        public float cargoPenalty = 0.35f;
        [Header("Столкновения")]
        public float bonkSpeed = 12f;
        public float poopCooldown = 0.45f;

        [Header("Ссылки")]
        public Transform carrySocket;
        public BirdVisual visual;

        public Rigidbody Body { get; private set; }
        public bool Grounded { get; private set; }
        public bool Flapping { get; private set; }
        public bool Boosting { get; private set; }
        public float Stamina { get; private set; }
        /// <summary>Выносливость кончилась в воздухе: только планирование вниз, пока не отдохнёт.</summary>
        public bool Exhausted { get; private set; }
        /// <summary>Птица выше thinAirHeight: восстановления нет, взмахи дороже.</summary>
        public bool InThinAir => !Grounded && transform.position.y > thinAirHeight;
        public bool Stunned => Time.time < _stunnedUntil;
        public bool ControlsLocked { get; set; }
        public Pickup Carried { get; private set; }
        public float CargoMass => Carried != null ? Carried.mass : 0f;
        public float TurnRate { get; private set; }
        public float Yaw => _yaw;
        public Vector3 Velocity => Body.GetVel();

        float _yaw;
        float _stunnedUntil;
        float _nextPoop;
        bool _wasFlapHeld;
        Vector2 _move;
        float _yawLastFrame;

        void Awake()
        {
            Instance = this;
            Body = GetComponent<Rigidbody>();
            Body.useGravity = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.mass = 1f;
            Stamina = maxStamina;
            _yaw = transform.eulerAngles.y;
            if (visual == null) visual = GetComponentInChildren<BirdVisual>();
        }

        ModifierEffectHandler Mods => ModifierEffectHandler.Instance;

        bool CanControl => !Stunned && !ControlsLocked && (GameFlow.Instance == null || GameFlow.Instance.IsPlaying);

        void Update()
        {
            if (!CanControl)
            {
                _move = Vector2.zero;
                return;
            }

            _move = InputReader.Move;
            float dt = Time.deltaTime;
            float cargo = CargoMass * (Mods != null ? Mods.CargoPenaltyMult : 1f);
            float turnMult = 1f / (1f + cargo * 0.15f);
            _yaw += InputReader.MouseDelta.x * mouseTurn * turnMult;
            _yaw += _move.x * turnSpeed * turnMult * dt;

            if (InputReader.InteractPressed)
            {
                if (Carried != null) DropCargo(true);
                else TryPickup();
            }

            if (InputReader.PoopPressed && Time.time >= _nextPoop)
            {
                _nextPoop = Time.time + poopCooldown;
                Vector3 p = transform.position + Vector3.up * 0.35f - transform.forward * 0.35f;
                Poop.Spawn(p, Body.GetVel() * 0.8f + Vector3.down * 2f);
            }
        }

        void FixedUpdate()
        {
            if (Body.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            Grounded = CheckGround();

            float cargo = CargoMass * (Mods != null ? Mods.CargoPenaltyMult : 1f);
            float cargoFactor = 1f + cargo * cargoPenalty;
            float speedMult = Mods != null ? Mods.SpeedMult : 1f;

            Quaternion rot = Quaternion.Euler(0, _yaw, 0);
            Vector3 fwd = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;
            Vector3 v = Body.GetVel();
            float vf = Vector3.Dot(v, fwd);
            float vr = Vector3.Dot(v, right);
            float vy = v.y;

            bool control = CanControl;
            bool flapHeld = control && InputReader.Flap;
            bool descend = control && InputReader.Descend;
            if (Exhausted && Stamina >= exhaustRecover) Exhausted = false;
            float altitudeCost = 1f + Mathf.Max(0f, transform.position.y - thinAirHeight) / 10f * thinAirCostPer10m;
            Boosting = control && !Exhausted && InputReader.Boost && !Grounded && _move.y > 0.1f && Stamina > 1f;

            // ---- Горизонталь: вперёд/назад
            float maxSpeed = (Grounded ? groundSpeed : flySpeed) * speedMult * (Boosting ? boostMultiplier : 1f) / (1f + cargo * 0.12f);
            float throttle = control ? _move.y : 0f;
            float target = throttle * maxSpeed;
            if (throttle < 0f) target *= 0.5f;
            float accel = acceleration / (1f + cargo * 0.25f);
            if (Mathf.Abs(throttle) < 0.01f)
            {
                // без ввода: в воздухе птица по инерции планирует, на земле быстро тормозит
                target = Grounded ? 0f : vf * 0.985f;
                accel = Grounded ? acceleration * 1.5f : 1.2f;
            }
            vf = Mathf.MoveTowards(vf, target, accel * dt);

            // ---- Занос: боковая скорость гасится тем медленнее, чем тяжелее груз
            float grip = Grounded ? groundGrip : airGrip / (1f + cargo * 1.1f);
            vr *= Mathf.Exp(-grip * dt);

            // ---- Вертикаль
            Flapping = false;
            if (!control && !Grounded)
            {
                vy = Mathf.Max(vy - fallGravity * dt, maxFall);
            }
            else if (flapHeld && !Exhausted && Stamina > 0.5f)
            {
                if (Grounded && !_wasFlapHeld) vy = Mathf.Max(vy, takeoffImpulse / cargoFactor);
                float climbCap = maxClimb / cargoFactor;
                vy = Mathf.Min(vy + flapAcceleration / cargoFactor * dt, climbCap);
                Stamina -= flapCost * (Grounded ? 1f : altitudeCost) * dt;
                Flapping = true;
            }
            else if (descend && !Grounded)
            {
                vy = Mathf.Max(vy - descendAcceleration * dt, maxFall);
            }
            else if (!Grounded)
            {
                bool gliding = vf > 4.5f;
                float g = (gliding ? glideGravity : fallGravity) + cargo * 1.2f;
                float minVy = gliding ? glideMaxFall - cargo * 0.6f : maxFall;
                vy = vy < minVy ? Mathf.MoveTowards(vy, minVy, 20f * dt) : Mathf.Max(vy - g * dt, minVy);
            }
            else
            {
                vy -= fallGravity * dt;
            }
            _wasFlapHeld = flapHeld;

            if (transform.position.y > ceiling && vy > 0f) vy = 0f;

            if (Boosting) Stamina -= boostCost * altitudeCost * dt;
            if (!Flapping && !Boosting)
            {
                float air = InThinAir ? 0f : regenGlideLow;
                float regen = (Grounded ? regenGround : air) * (Mods != null ? Mods.StaminaRegenMult : 1f);
                Stamina += regen * dt;
            }
            Stamina = Mathf.Clamp(Stamina, 0f, maxStamina);
            if (Stamina <= 0.5f && !Grounded && !Exhausted)
            {
                Exhausted = true;
                HUD.Toast("Выдохлась! Планируй вниз и отдохни");
            }

            Body.SetVel(fwd * vf + right * vr + Vector3.up * vy);
            Body.MoveRotation(rot);

            TurnRate = Mathf.DeltaAngle(_yawLastFrame, _yaw) / dt;
            _yawLastFrame = _yaw;
        }

        bool CheckGround()
        {
            Vector3 origin = transform.position + Vector3.up * 0.45f;
            var hits = Physics.SphereCastAll(origin, 0.3f, Vector3.down, 0.3f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.attachedRigidbody == Body) continue;
                if (Carried != null && h.collider.transform.IsChildOf(Carried.transform)) continue;
                if (h.normal.y > 0.5f) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- Груз
        void TryPickup()
        {
            Vector3 c = transform.TransformPoint(0f, 0.9f, 0.78f); // не от клюва: голова вертится, а дотягиваться птица должна всегда одинаково
            var cols = Physics.OverlapSphere(c, 1.7f, ~0, QueryTriggerInteraction.Collide);
            Pickup best = null;
            float bestD = float.MaxValue;
            foreach (var col in cols)
            {
                var p = col.GetComponentInParent<Pickup>();
                if (p == null || p.IsHeld || p.IsDeposited) continue;
                float d = (p.transform.position - c).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
            if (best != null)
            {
                Carried = best;
                best.Attach(this);
                if (visual != null) visual.Screech(0.5f);
            }
            else
            {
                HUD.Toast("Рядом нечего схватить");
            }
        }

        public void DropCargo(bool voluntary)
        {
            if (Carried == null) return;
            var p = Carried;
            Carried = null;
            p.Detach(Body.GetVel() + (voluntary ? Vector3.zero : Vector3.up * 3f + Random.insideUnitSphere * 2f));
        }

        /// <summary>Кормушка забирает груз.</summary>
        public Pickup TakeCargo()
        {
            var p = Carried;
            Carried = null;
            return p;
        }

        // ---------------------------------------------------------------- Урон / оглушение
        public void Stun(float duration, string text, Vector3 knockback = default)
        {
            if (Stunned || ControlsLocked || Body.isKinematic || (GameFlow.Instance != null && !GameFlow.Instance.IsPlaying)) return;
            _stunnedUntil = Time.time + duration;
            DropCargo(false);
            if (knockback != Vector3.zero) Body.SetVel(knockback);
            HUD.Popup(transform.position + Vector3.up * 1.6f, text, PC.Yellow);
            Effects.Burst(transform.position + Vector3.up * 0.6f, PC.White, 10, 4f, 0.09f);
            if (GameFlow.Instance != null) GameFlow.Instance.Stats.stuns++;
            if (visual != null) visual.ShowStars(duration);
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            Body.position = pos;
            Body.rotation = Quaternion.Euler(0, yaw, 0);
            transform.SetPositionAndRotation(pos, Body.rotation);
            _move = Vector2.zero;
            _wasFlapHeld = false;
            Flapping = false;
            Boosting = false;
            TurnRate = 0f;
            _yaw = yaw;
            _yawLastFrame = yaw;
            Body.SetVel(Vector3.zero);
            Stamina = maxStamina;
            Exhausted = false;
            _stunnedUntil = 0f;
        }

        void OnCollisionEnter(Collision c)
        {
            if (ControlsLocked || (GameFlow.Instance != null && !GameFlow.Instance.IsPlaying)) return;
            float speed = c.relativeVelocity.magnitude;
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            Vector3 normal = c.contactCount > 0 ? c.GetContact(0).normal : Vector3.up;

            var other = c.rigidbody;
            if (other != null && !other.isKinematic)
            {
                // Таран: сбиваем лёгкие предметы
                float ram = Mods != null ? Mods.RamForceMult : 1f;
                Vector3 dir = (Body.GetVel().normalized + Vector3.up * 0.3f).normalized;
                other.AddForceAtPosition(dir * speed * 0.6f * ram, point, ForceMode.Impulse);
                return;
            }

            // Удар о стену на большой скорости — оглушение (слэпстик)
            if (other == null && Mathf.Abs(normal.y) < 0.55f && speed > bonkSpeed && !Stunned)
            {
                Vector3 bounce = Vector3.Reflect(-c.relativeVelocity, normal) * 0.35f + Vector3.up * 2f;
                Stun(1.0f, "БУМ!", bounce);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
