using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ «КАМЕРА». Камера от третьего лица следует за птицей: сзади-сверху, мягко догоняет,
    /// мышь по вертикали меняет угол обзора, колесо — дистанцию. Не проходит сквозь стены.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform target;
        public float distance = 6.5f;
        public float minDistance = 3f;
        public float maxDistance = 12f;
        public float height = 1.2f;
        public float pitch = 18f;
        public float minPitch = -15f;
        public float maxPitch = 65f;
        public float followSharpness = 8f;
        public float yawSharpness = 5f;
        public float mouseYSensitivity = 2f;
        public float collisionRadius = 0.3f;

        float _yaw;
        float _currentDistance;
        Vector3 _focus;

        float _menu = 1f;

        void Awake() { Instance = this; }

        void Start()
        {
            if (target == null && BirdController.Instance != null) target = BirdController.Instance.transform;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
                _focus = target.position;
            }
            _currentDistance = distance;
        }

        public void Snap()
        {
            if (target == null) return;
            _yaw = target.eulerAngles.y;
            _focus = target.position;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (target == null)
            {
                if (BirdController.Instance != null) target = BirdController.Instance.transform;
                else return;
            }
            float dt = Time.unscaledDeltaTime;
            bool playing = GameFlow.Instance == null || GameFlow.Instance.IsPlaying;
            if (playing)
            {
                pitch = Mathf.Clamp(pitch - InputReader.MouseDelta.y * mouseYSensitivity, minPitch, maxPitch);
                distance = Mathf.Clamp(distance - InputReader.Scroll * 1.2f, minDistance, maxDistance);
            }

            var bird = target.GetComponent<BirdController>();
            float targetYaw = bird != null ? bird.Yaw : target.eulerAngles.y;
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-yawSharpness * dt));
            _focus = Vector3.Lerp(_focus, target.position, 1f - Mathf.Exp(-followSharpness * dt));

            // Чем быстрее летим, тем дальше камера — ощущение скорости
            float speedBoost = 0f;
            if (bird != null) speedBoost = Mathf.Clamp01(bird.Velocity.magnitude / 18f) * 1.5f;

            Vector3 focus = _focus + Vector3.up * height;
            Quaternion rot = Quaternion.Euler(pitch, _yaw, 0);
            float wanted = distance + speedBoost;

            // Камера не уходит в стены
            if (Physics.SphereCast(focus, collisionRadius, rot * Vector3.back, out var hit, wanted, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.attachedRigidbody == null)
                wanted = Mathf.Max(0.8f, hit.distance - 0.1f);
            _currentDistance = wanted < _currentDistance ? wanted : Mathf.Lerp(_currentDistance, wanted, 1f - Mathf.Exp(-4f * dt));

            transform.position = focus + rot * Vector3.back * _currentDistance;
            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);

            // В главном меню камера медленно облетает чайку спереди: она справа, кнопки слева. При старте плавно уходит за спину.
            bool menu = GameFlow.Instance != null && GameFlow.Instance.State == FlowState.MainMenu;
            _menu = Mathf.MoveTowards(_menu, menu ? 1f : 0f, dt / 1.1f);
            if (_menu > 0f)
            {
                float a = targetYaw + 158f + Mathf.Sin(Time.unscaledTime * 0.16f) * 16f, k = Mathf.SmoothStep(0f, 1f, _menu);
                Quaternion q = Quaternion.Euler(5f, a, 0f);
                Vector3 p = target.position + Vector3.up * 0.62f - q * Vector3.forward * 2.7f - q * Vector3.right * 0.85f;
                transform.position = Vector3.Lerp(transform.position, p, k);
                transform.rotation = Quaternion.Slerp(transform.rotation, q, k);
            }
        }
    }
}
