using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Анимация чайки. Всё движение считается кодом и зависит от физики птицы:
    /// взмахи волной от плеча к кончику пера, планирование, пикирование, посадка с выпущенными лапами,
    /// складывание крыльев, шаг с постановкой лап, стабилизация головы, моргание и «дела на досуге».
    /// Для замены на свою модель положи FBX в customModel: чайка из кода скроется.
    /// </summary>
    public class BirdVisual : MonoBehaviour
    {
        public BirdController bird;
        public Transform tilt;       // наклон/крен всего тела
        public SeagullRig rig;
        [Tooltip("Необязательно: префаб/FBX своей модели птицы. Если задан, модель из кода скрывается.")]
        public GameObject customModel;

        /// <summary>Для просмотра модели в редакторе: заменяет данные физики.</summary>
        public struct Pose { public bool grounded, flapping, boosting, stunned, landing; public Vector3 localVel; public float turnRate, cargo; }

        float _flapPhase, _flapAmp, _bank, _pitch, _fold = 1f, _dive, _flare, _tailSpread, _legOut = 1f;
        float _walkPhase, _walkAmt, _breath, _rate = 13f;
        float _starsUntil, _nextBlink, _blink, _headYaw, _headPitch, _headYawT, _headPitchT, _nextLook, _jaw, _screechUntil;
        int _idle; float _idleT, _idleLen, _nextIdle = 4f;
        float _landSquash, _time;
        bool _wasGrounded = true;
        Transform _stars;
        static readonly Vector3 _tiltBase = new Vector3(0, 0.6f, 0);
        readonly System.Random _rnd = new System.Random(7);

        const float L1 = 0.1867f, L2 = 0.2091f, A1 = 20.4f, A2 = -13.8f; // длины и углы голени и цевки в позе покоя

        float Rnd(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

        void Start()
        {
            if (bird == null) bird = GetComponentInParent<BirdController>();
            if (customModel != null && tilt != null)
            {
                foreach (Transform t in tilt) t.gameObject.SetActive(false);
                rig = null;
                var inst = Instantiate(customModel, tilt);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
            }
        }

        public void ShowStars(float duration)
        {
            _starsUntil = Time.time + duration;
            if (_stars == null)
            {
                var go = new GameObject("Stars");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0, 1.35f, 0.3f);
                for (int i = 0; i < 3; i++)
                {
                    var s = new GameObject("Star");
                    s.transform.SetParent(go.transform, false);
                    float a = i / 3f * Mathf.PI * 2f;
                    s.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.3f, 0, Mathf.Sin(a) * 0.3f);
                    LowPolyModel.Add(s, ModelKind.Marker, Vector3.one * 0.15f, PC.Yellow);
                }
                _stars = go.transform;
            }
            _stars.gameObject.SetActive(true);
        }

        /// <summary>Открыть клюв и крикнуть (боевой крик, кража).</summary>
        public void Screech(float duration = 0.7f) => _screechUntil = _time + duration;

        void Update()
        {
            if (_stars != null)
            {
                bool on = Time.time < _starsUntil;
                if (_stars.gameObject.activeSelf != on) _stars.gameObject.SetActive(on);
                if (on) _stars.Rotate(0, 360f * Time.deltaTime, 0);
            }
            if (bird == null) return;

            // В меню время остановлено, но чайка продолжает жить
            float dt = Time.deltaTime;
            var flow = GameFlow.Instance;
            if (Time.timeScale == 0f && flow != null && (flow.State == FlowState.MainMenu || flow.State == FlowState.Intro)) dt = Time.unscaledDeltaTime;

            Vector3 v = bird.Velocity;
            var p = new Pose
            {
                grounded = bird.Grounded && !bird.Flapping,
                flapping = bird.Flapping,
                boosting = bird.Boosting,
                stunned = bird.Stunned,
                localVel = Quaternion.Inverse(Quaternion.Euler(0, bird.Yaw, 0)) * v,
                turnRate = bird.TurnRate,
                cargo = bird.CargoMass
            };
            if (Time.timeScale == 0f) p.grounded = true;
            p.landing = !p.grounded && !p.flapping && v.y < -0.5f && v.y > -9f &&
                        Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore);
            Animate(p, Mathf.Min(dt, 0.05f));
        }

        static float Damp(float a, float b, float speed, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-speed * dt));

        public void Animate(Pose p, float dt)
        {
            if (rig == null || tilt == null) return;
            _time += dt;
            Vector3 lv = p.localVel;
            float speed = new Vector2(lv.x, lv.z).magnitude;

            // ---------------------------------------------------------------- веса состояний
            _fold = Mathf.MoveTowards(_fold, p.grounded ? 1f : 0f, dt * (p.grounded ? 2.6f : 6f));
            float fold = Mathf.SmoothStep(0f, 1f, _fold), air = 1f - fold;
            float ampT = p.stunned ? 0.8f : p.flapping ? 1f : p.boosting ? 0.62f : p.landing ? 0.45f : 0f;
            _flapAmp = Damp(_flapAmp, ampT, ampT > _flapAmp ? 14f : 6f, dt);
            float rateT = p.stunned ? 24f : p.boosting ? 21f : p.flapping ? (speed < 4f ? 18.5f : 15.5f) + p.cargo * 1.2f : p.landing ? 17f : 12f;
            _rate = Damp(_rate, rateT, 6f, dt);
            _flapPhase += dt * _rate * Mathf.Clamp01(_flapAmp * 4f);
            if (_flapAmp < 0.02f) _flapPhase = 0f;
            _dive = Damp(_dive, !p.grounded && !p.flapping && !p.landing ? Mathf.InverseLerp(-5f, -12f, lv.y) : 0f, 6f, dt);
            _flare = Damp(_flare, p.landing ? 1f : 0f, 7f, dt);
            _breath += dt * 2.2f;

            if (p.grounded && !_wasGrounded) _landSquash = 1f;
            _wasGrounded = p.grounded;
            _landSquash = Damp(_landSquash, 0f, 7f, dt);

            // ---------------------------------------------------------------- фаза взмаха: вниз медленнее и сильнее, вверх быстрее
            float ph = _flapPhase + 0.35f * Mathf.Sin(_flapPhase);
            float c = Mathf.Cos(ph), s = Mathf.Sin(ph);              // c: +1 вверху, -1 внизу; s > 0 — крыло идёт вниз
            float down = Mathf.Max(0f, s), upst = Mathf.Max(0f, -s);
            float A = _flapAmp;
            float wobble = Mathf.Sin(_time * 1.7f) * 1.6f + Mathf.Sin(_time * 4.3f) * 0.7f;

            float glideDihedral = 9f + wobble + _flare * 16f - _dive * 4f;
            float flap = Mathf.Lerp(glideDihedral, 9f + c * 47f, A);
            float twist = Mathf.Lerp(-2f - _flare * 16f, s * 15f - 4f, A);
            float handLag = Mathf.Lerp(-13f + _flare * 6f, Mathf.Cos(ph - 0.95f) * 24f - 5f, A);   // кисть отстаёт от плеча
            float upFold = upst * 0.36f * A * (1f - 0.4f * _flare);                                   // на подъёме крыло подгибается
            float airFold = Mathf.Clamp01(upFold + _dive * 0.52f + (p.boosting ? 0.10f : 0f) + (1f - A) * 0.05f);
            float flex = A * (down * 15f - upst * 10f) + (1f - A) * (4f + _flare * 5f);              // кончики гнутся от напора воздуха
            float spread = Mathf.Lerp(_flare * 0.8f, down * 1f - upst * 0.4f, A) - _dive * 0.6f;

            // крен: внутреннее крыло чуть поджато
            float turn = Mathf.Clamp(p.turnRate / 140f, -1f, 1f) * air;
            float shake = _idle == 3 ? Mathf.Sin(_idleT * 34f) * IdleEnv() : 0f;
            float open = _idle == 4 ? IdleEnv() : 0f;                                                  // потянуться
            float stunR = p.stunned ? Mathf.Sin(_time * 31f) * 18f * air : 0f;

            SetWing(rig.right, 1f, fold, airFold + Mathf.Max(0, turn) * 0.16f, flap + stunR, twist + turn * 5f, handLag, flex, spread, shake, open);
            SetWing(rig.left, -1f, fold, airFold + Mathf.Max(0, -turn) * 0.16f, flap - stunR, twist - turn * 5f, handLag, flex, spread, -shake, 0f);

            // ---------------------------------------------------------------- шаг
            _walkAmt = Damp(_walkAmt, p.grounded ? Mathf.Clamp01(speed / 1.2f) : 0f, 10f, dt);
            float stride = Mathf.Lerp(0.20f, 0.42f, Mathf.InverseLerp(0.5f, 4.5f, speed));
            _walkPhase += dt * Mathf.Min(speed / (stride * 2f), 3.4f) * Mathf.PI * 2f * Mathf.Sign(lv.z + 0.01f);
            float wp = _walkPhase, wa = _walkAmt * fold;

            // ---------------------------------------------------------------- тело
            float bankT = p.grounded ? 0f : Mathf.Clamp(-p.turnRate * 0.22f, -46f, 46f);
            float pitchT = p.grounded ? 0f : Mathf.Clamp(-lv.y * 3.2f, -24f, 52f) * (1f - _flare) - _flare * 24f + (p.boosting ? 7f : 0f) + p.cargo * 4f;
            _bank = Damp(_bank, bankT, 6f, dt);
            _pitch = Damp(_pitch, pitchT, 5.5f, dt);
            float waddle = Mathf.Sin(wp) * 5.5f * wa;
            float bob = -c * 0.050f * A * air + Mathf.Abs(Mathf.Cos(wp)) * 0.014f * wa - _landSquash * 0.085f * fold;
            float breathe = Mathf.Sin(_breath) * 0.004f * fold;
            float stunRoll = p.stunned ? Mathf.Sin(_time * 9f) * 22f : 0f;
            tilt.localRotation = Quaternion.Euler(_pitch, 0, _bank + stunRoll * air);
            tilt.localPosition = _tiltBase + new Vector3(0, -0.12f * air, 0);

            float groundPitch = -7f * fold + _landSquash * 14f * fold;
            rig.body.localPosition = SeagullRig.BodyP + new Vector3(Mathf.Sin(wp) * 0.016f * wa, bob + breathe, 0);
            rig.body.localRotation = Quaternion.Euler(groundPitch + s * 4f * A * air, Mathf.Sin(wp) * 4f * wa, waddle + shake * 5f);

            // ---------------------------------------------------------------- хвост
            float spreadTail = Mathf.Clamp01(0.10f * fold + air * (0.34f + _flare * 0.66f + A * 0.18f + Mathf.Abs(turn) * 0.25f) - _dive * 0.35f);
            _tailSpread = Damp(_tailSpread, spreadTail, 8f, dt);
            rig.tail.localRotation = Quaternion.Euler(4f * fold + air * (_flare * 26f - s * 6f * A) + (p.grounded ? Mathf.Sin(wp * 2f) * 3f * wa : 0f) , -turn * 10f + shake * 14f, turn * 22f);
            for (int i = 0; i < rig.tailFeathers.Length; i++)
            {
                float a = SeagullRig.TailAngle(i);
                rig.tailFeathers[i].localRotation = Quaternion.Euler(-Mathf.Abs(a) * 3f, -a * Mathf.Lerp(3f, 40f, _tailSpread), 0);
            }

            Head(p, dt, air, fold, wa, wp, c, A, groundPitch, waddle);
            Legs(p, dt, wa, wp, stride, air);
        }

        // ---------------------------------------------------------------- крыло
        static Quaternion Q(float x, float y, float z, float side) => side > 0 ? Quaternion.Euler(x, y, z) : MirrorQ(Quaternion.Euler(x, y, z));
        static Quaternion MirrorQ(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

        void SetWing(SeagullRig.Wing w, float side, float fold, float airFold, float flap, float twist, float handRoll, float flex, float spread, float shake, float stretch)
        {
            fold = Mathf.Lerp(fold, 0.12f, stretch);
            float f = Mathf.Lerp(airFold, 1f, fold);
            // углы сгиба в плоскости крыла: плечо назад, предплечье вперёд, кисть назад
            float hum = Mathf.Lerp(0f, 76f, f), elb = Mathf.Lerp(0f, -147f, f), wri = Mathf.Lerp(0f, 157f, f);
            float handWorld = hum + elb + wri, armWorld = hum + elb;
            float roll = Mathf.Lerp(flap, -50f + shake * 8f, fold);
            roll = Mathf.Lerp(roll, 6f, stretch);
            float air = 1f - fold;
            Quaternion shoulder = Quaternion.AngleAxis(roll, Vector3.forward) * Quaternion.AngleAxis(Mathf.Lerp(twist, 3f, fold), Vector3.right) * Quaternion.AngleAxis(hum, Vector3.up);
            w.shoulder.localRotation = side > 0 ? shoulder : MirrorQ(shoulder);
            // сложенное крыло прижимается к спине и сдвигается назад
            Vector3 sp = SeagullRig.ShoulderP + new Vector3(-0.035f, 0.012f, -0.075f) * fold - SeagullRig.BodyP;
            w.shoulder.localPosition = new Vector3(sp.x * side, sp.y, sp.z);
            w.elbow.localRotation = Q(0, elb, handRoll * 0.35f * air, side);
            w.wrist.localRotation = Q(0, wri, handRoll * air, side);

            for (int i = 0; i < w.primaries.Length; i++)
            {
                float n = i / (SeagullRig.Primaries - 1f), rest = SeagullRig.PrimaryAngle(i);
                float target = 101f - n * 5f;                                // сложенные перья смотрят назад
                float folded = target - rest - handWorld;
                float openA = -spread * (n - 0.35f) * 9f;
                float y = Mathf.Lerp(openA, folded, Mathf.Pow(f, 1.15f));
                w.primaries[i].localRotation = Q(0, y, flex * (0.25f + n * 0.9f) * air, side);
                w.primaries[i].localScale = Vector3.one * Mathf.Lerp(1f, 1.38f, fold);
            }
            for (int i = 0; i < w.secondaries.Length; i++)
            {
                float n = i / (SeagullRig.Secondaries - 1f), rest = SeagullRig.SecondaryAngle(i);
                float target = Mathf.Lerp(86f, 63f, n);
                float y = Mathf.Lerp(0f, target - rest - armWorld, f);
                w.secondaries[i].localRotation = Q(-flex * 0.45f * air, y, 0, side);
            }
            for (int i = 0; i < w.tertials.Length; i++)
            {
                float n = i / (SeagullRig.Tertials - 1f), rest = SeagullRig.TertialAngle(i);
                float target = Mathf.Lerp(98f, 78f, n);
                float y = Mathf.Lerp(0f, target - rest - hum, f);
                w.tertials[i].localRotation = Q(-flex * 0.2f * air, y, 0, side);
            }
        }

        // ---------------------------------------------------------------- голова, клюв, веки
        float IdleEnv()
        {
            if (_idle == 0 || _idleLen <= 0f) return 0f;
            float t = _idleT / _idleLen;
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 5f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1f - t) * 5f));
        }

        void Head(Pose p, float dt, float air, float fold, float wa, float wp, float c, float A, float groundPitch, float waddle)
        {
            bool idleOk = p.grounded && wa < 0.1f && p.cargo <= 0f && !p.stunned;
            // занятия на досуге: 1 — чистит перья, 2 — кричит, 3 — встряхивается, 4 — потягивает крыло, 5 — смотрит вниз
            if (_idle != 0)
            {
                _idleT += dt;
                if (_idleT >= _idleLen || !idleOk) { _idle = 0; _nextIdle = _time + Rnd(2.5f, 6f); }
            }
            else if (idleOk && _time > _nextIdle)
            {
                _idle = 1 + _rnd.Next(5);
                _idleT = 0f;
                _idleLen = _idle == 1 ? 2.8f : _idle == 2 ? 1.9f : _idle == 3 ? 0.9f : _idle == 4 ? 1.8f : 1.4f;
            }
            float e = IdleEnv();

            // взгляд: резкие птичьи повороты
            if (_time > _nextLook)
            {
                _nextLook = _time + Rnd(0.5f, 2.4f);
                float k = p.grounded ? 1f : 0.3f;
                _headYawT = Rnd(-58f, 58f) * k;
                _headPitchT = Rnd(-10f, 14f) * k;
            }
            if (wa > 0.3f) { _headYawT *= 0.9f; }
            float yawGoal = _headYawT, pitchGoal = _headPitchT, neckUp = 0f, headRoll = 0f, jawT = 0f;
            yawGoal = Mathf.Lerp(yawGoal, Mathf.Clamp(p.turnRate * 0.18f, -30f, 30f), air * 0.8f);
            if (_idle == 1) { yawGoal = Mathf.Lerp(yawGoal, 150f, e); pitchGoal = Mathf.Lerp(pitchGoal, 38f + Mathf.Sin(_idleT * 17f) * 8f, e); jawT = e * (0.35f + 0.3f * Mathf.Sin(_idleT * 17f)); }
            if (_idle == 2) { yawGoal *= 1f - e; pitchGoal = Mathf.Lerp(pitchGoal, -34f, e); neckUp = e; jawT = e * (0.75f + 0.25f * Mathf.Sin(_idleT * 26f)); }
            if (_idle == 3) headRoll = Mathf.Sin(_idleT * 34f) * 16f * e;
            if (_idle == 5) { pitchGoal = Mathf.Lerp(pitchGoal, 46f, e); neckUp = -e * 0.6f; }
            if (p.stunned) { yawGoal = Mathf.Sin(_time * 6f) * 35f; pitchGoal = Mathf.Cos(_time * 6f) * 18f; headRoll = Mathf.Sin(_time * 6f + 1f) * 22f; jawT = 0.7f; }
            if (_time < _screechUntil) { jawT = 1f; pitchGoal -= 16f; }
            if (p.cargo > 0f) jawT = Mathf.Max(jawT, 0.34f);
            else if (p.boosting) jawT = Mathf.Max(jawT, 0.25f);

            _headYaw = Damp(_headYaw, yawGoal, 13f, dt);
            _headPitch = Damp(_headPitch, pitchGoal, 11f, dt);
            _jaw = Damp(_jaw, jawT, 18f, dt);

            // На земле шея поднята «S», в полёте вытянута вперёд. Голова держит горизонт, пока тело качается.
            float walkBob = (Mathf.Repeat(wp / Mathf.PI, 1f) < 0.35f ? Mathf.SmoothStep(-1f, 1f, Mathf.Repeat(wp / Mathf.PI, 1f) / 0.35f) : Mathf.Lerp(1f, -1f, (Mathf.Repeat(wp / Mathf.PI, 1f) - 0.35f) / 0.65f)) * wa;
            float n1 = Mathf.Lerp(-groundPitch * 0.5f - neckUp * 14f + walkBob * 9f + p.cargo * 3f, 33f, air);
            float n2 = Mathf.Lerp(-neckUp * 10f - walkBob * 3f, 14f, air);
            float twistN = _headYaw * 0.28f;
            rig.neck1.localRotation = Quaternion.Euler(n1, twistN * 0.6f, 0);
            rig.neck2.localRotation = Quaternion.Euler(n2, twistN, 0);

            float bodyPitch = air * (_pitch * 0.72f) + groundPitch;
            float counterBob = Mathf.Clamp(-c * 3f * A * air, -6f, 6f);
            Quaternion level = Quaternion.Euler(0, 0, -(_bank * 0.75f * air + waddle));
            rig.head.localRotation = Quaternion.Euler(-(n1 + n2) - bodyPitch + _headPitch + counterBob + 6f * air, 0, 0) * level * Quaternion.Euler(0, _headYaw - twistN * 1.6f, headRoll);
            rig.jaw.localRotation = Quaternion.Euler(_jaw * 26f, 0, 0);

            // моргание; когда оглушена — полуприкрытые глаза
            if (_time > _nextBlink) { _nextBlink = _time + Rnd(1.6f, 5f); _blink = 1f; }
            _blink = Mathf.MoveTowards(_blink, 0f, dt * 6f);
            float lid = Mathf.Sin(Mathf.Clamp01(_blink) * Mathf.PI);
            float close = Mathf.Max(lid, p.stunned ? 0.55f : 0f, _idle == 1 ? e * 0.5f : 0f, _dive * 0.25f);
            rig.lidR.localRotation = LidQ(1f, close);
            rig.lidL.localRotation = LidQ(-1f, close);
        }

        static Quaternion LidQ(float s, float close)
        {
            // веко вращается вокруг горизонтальной оси глаза
            Vector3 fwd = new Vector3(s, 0.10f, 0.42f).normalized;
            Vector3 axis = Vector3.Cross(Vector3.up, fwd).normalized;
            return Quaternion.AngleAxis(close * 72f, axis);
        }

        // ---------------------------------------------------------------- лапы
        void Legs(Pose p, float dt, float wa, float wp, float stride, float air)
        {
            float outT = p.grounded ? 1f : Mathf.Clamp01(_flare * 1.1f);
            _legOut = Damp(_legOut, outT, p.grounded ? 22f : 7f, dt);
            Leg(rig.legR, 1f, wp, wa, stride, air, p.stunned);
            Leg(rig.legL, -1f, wp + Mathf.PI, wa, stride, air, p.stunned);
        }

        void Leg(SeagullRig.Leg leg, float side, float ph, float wa, float stride, float air, bool stunned)
        {
            // путь стопы: опора — ровно назад, перенос — дугой вперёд
            float t = Mathf.Repeat(ph / (Mathf.PI * 2f), 1f);
            float z, y, toe;
            if (t < 0.58f) { float u = t / 0.58f; z = Mathf.Lerp(0.5f, -0.5f, u); y = 0f; toe = Mathf.Max(0f, u - 0.75f) * 90f; }
            else { float u = (t - 0.58f) / 0.42f; z = Mathf.Lerp(-0.5f, 0.5f, Mathf.SmoothStep(0, 1, u)); y = Mathf.Sin(u * Mathf.PI); toe = Mathf.Lerp(45f, -14f, u) * Mathf.Sin(u * Mathf.PI); }
            Vector3 foot = new Vector3(SeagullRig.FootP.x * side, SeagullRig.FootP.y + y * 0.085f * wa, SeagullRig.FootP.z + z * stride * wa);
            // при посадке лапы тянутся вперёд
            foot += new Vector3(0, 0.02f, 0.13f) * air * _flare;

            // в пространство тела
            Vector3 hip = new Vector3(SeagullRig.ThighP.x * side, SeagullRig.ThighP.y, SeagullRig.ThighP.z) - SeagullRig.BodyP;
            Vector3 tgt = Quaternion.Inverse(rig.body.localRotation) * (foot - rig.body.localPosition);
            Vector3 d = tgt - hip;
            float len = Mathf.Clamp(new Vector2(d.y, d.z).magnitude, 0.10f, L1 + L2 - 0.002f);
            float at = Mathf.Atan2(-d.z, -d.y) * Mathf.Rad2Deg;
            float a = Mathf.Acos(Mathf.Clamp((L1 * L1 + len * len - L2 * L2) / (2 * L1 * len), -1f, 1f)) * Mathf.Rad2Deg;
            float b = Mathf.Acos(Mathf.Clamp((L2 * L2 + len * len - L1 * L1) / (2 * L2 * len), -1f, 1f)) * Mathf.Rad2Deg;
            float thigh = at + a - A1, shin = at - b - A2 - thigh;
            float bodyPitch = Mathf.DeltaAngle(0, rig.body.localEulerAngles.x);
            float footA = toe * wa - bodyPitch - thigh - shin - 18f * air * _flare;

            // в полёте лапы вытянуты назад под хвост
            float dangle = stunned ? Mathf.Sin(_time * 17f + side) * 25f : 0f;
            float k = Mathf.SmoothStep(0, 1, _legOut);
            thigh = Mathf.Lerp(66f + dangle, thigh, k);
            shin = Mathf.Lerp(44f, shin, k);
            footA = Mathf.Lerp(62f, footA, k);
            leg.thigh.localRotation = Quaternion.Euler(thigh, 0, Mathf.Lerp(0, -side * 3f, air));
            leg.shin.localRotation = Quaternion.Euler(shin, 0, 0);
            leg.foot.localRotation = Quaternion.Euler(footA, 0, 0);
        }
    }
}
