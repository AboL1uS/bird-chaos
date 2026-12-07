using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Процедурная анимация чайки: взмахи крыльев, планирование, крен в поворотах, сложенные крылья на земле,
    /// поджатые лапы в полёте, «звёздочки» при оглушении.
    /// Для замены на модель из Blender: положи FBX в поле customModel — процедурные части скроются.
    /// </summary>
    public class BirdVisual : MonoBehaviour
    {
        public BirdController bird;
        public Transform tilt;       // наклон/крен всего тела
        public Transform wingLeft;
        public Transform wingRight;
        public Transform legs;
        public Transform head;
        [Tooltip("Необязательно: префаб/FBX своей модели птицы. Если задан, процедурная модель скрывается.")]
        public GameObject customModel;

        float _flapPhase;
        float _bank;
        float _pitch;
        float _fold;          // 0 — раскрыты, 1 — сложены
        float _starsUntil;
        Transform _stars;
        float _squash;
        Vector3 _tiltBase, _legsBase;

        void Start()
        {
            if (bird == null) bird = GetComponentInParent<BirdController>();
            if (tilt != null) _tiltBase = tilt.localPosition;
            if (legs != null) _legsBase = legs.localPosition;
            if (customModel != null && tilt != null)
            {
                foreach (Transform t in tilt) t.gameObject.SetActive(false);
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

        void Update()
        {
            if (bird == null) return;
            float dt = Time.deltaTime;
            Vector3 v = bird.Velocity;
            float speed = new Vector3(v.x, 0, v.z).magnitude;

            bool grounded = bird.Grounded && !bird.Flapping;
            _fold = Mathf.MoveTowards(_fold, grounded ? 1f : 0f, dt * 4f);

            // Крылья
            float flapAngle;
            if (bird.Flapping)
            {
                _flapPhase += dt * (bird.CargoMass > 0 ? 15f : 12f);
                flapAngle = Mathf.Sin(_flapPhase) * 55f + 5f;
            }
            else if (bird.Boosting)
            {
                _flapPhase += dt * 16f;
                flapAngle = Mathf.Sin(_flapPhase) * 30f - 5f;
            }
            else
            {
                _flapPhase += dt * 2f;
                flapAngle = 8f + Mathf.Sin(_flapPhase) * 4f; // планирование
            }
            if (bird.Stunned) flapAngle = Mathf.Sin(Time.time * 25f) * 35f;

            Quaternion openR = Quaternion.Euler(0, 0, flapAngle);
            Quaternion openL = Quaternion.Euler(0, 0, -flapAngle);
            Quaternion foldR = Quaternion.Euler(-5, 78, -18);
            Quaternion foldL = Quaternion.Euler(-5, -78, 18);
            if (wingRight != null) wingRight.localRotation = Quaternion.Slerp(openR, foldR, _fold);
            if (wingLeft != null) wingLeft.localRotation = Quaternion.Slerp(openL, foldL, _fold);
            if (wingRight != null) wingRight.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, _fold);
            if (wingLeft != null) wingLeft.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, _fold);

            // Лапы поджимаются в полёте
            if (legs != null)
            {
                float tuck = 1f - _fold;
                legs.localRotation = Quaternion.Euler(Mathf.Lerp(0, 70, tuck), 0, 0);
                legs.localPosition = _legsBase + new Vector3(0, Mathf.Lerp(0f, 0.12f, tuck), Mathf.Lerp(0f, -0.1f, tuck));
                if (grounded && speed > 0.5f)
                {
                    // Утиная походка: покачивание
                    float w = Mathf.Sin(Time.time * 14f);
                    legs.localRotation = Quaternion.Euler(w * 10f, 0, 0);
                }
            }

            // Наклон и крен
            float targetBank = Mathf.Clamp(-bird.TurnRate * 0.12f, -40f, 40f) * (1f - _fold);
            float targetPitch = grounded ? 0f : Mathf.Clamp(-v.y * 3.5f, -25f, 30f) + (bird.Boosting ? 10f : 0f);
            if (grounded && speed > 0.5f) targetBank = Mathf.Sin(Time.time * 14f) * 6f;
            _bank = Mathf.Lerp(_bank, targetBank, dt * 6f);
            _pitch = Mathf.Lerp(_pitch, targetPitch, dt * 5f);

            // «Тяжёлая добыча»: клюв тянет вниз
            float cargoNose = bird.CargoMass * 6f;
            _squash = Mathf.Lerp(_squash, 0f, dt * 8f);
            if (tilt != null)
            {
                tilt.localRotation = Quaternion.Euler(_pitch + cargoNose * (1f - _fold), 0, _bank);
                tilt.localPosition = _tiltBase + (grounded ? Vector3.zero : new Vector3(0, -0.2f, 0));
            }

            if (head != null)
                head.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.7f) * (grounded ? 20f : 5f), 0);

            if (_stars != null)
            {
                bool on = Time.time < _starsUntil;
                if (_stars.gameObject.activeSelf != on) _stars.gameObject.SetActive(on);
                if (on) _stars.Rotate(0, 360f * dt, 0);
            }
        }
    }
}
