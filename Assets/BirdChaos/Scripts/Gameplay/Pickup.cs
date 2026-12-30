using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ «ПОДБОР ПРЕДМЕТОВ». Добыча, которую птица хватает клювом (E).
    /// Масса добычи влияет на физику полёта. Первый захват чужой еды — кража (+ОХ).
    /// Брошенный предмет, попавший в человека, даёт бонус «Прямо по голове!».
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Pickup : MonoBehaviour
    {
        /// <summary>Все предметы-добыча на сцене (реестр вместо медленного FindObjectsByType).</summary>
        public static readonly System.Collections.Generic.List<Pickup> All = new System.Collections.Generic.List<Pickup>();

        public string displayName = "Еда";
        [Tooltip("Масса в кг — чем тяжелее, тем неуклюжее полёт")]
        public float mass = 1f;
        [Tooltip("Сколько ОХ даёт, если донести до кормушки")]
        public int value = 10;
        public bool stolenFromPeople = true;
        public bool isQuestCandidate;

        public bool IsQuest { get; private set; }
        public bool IsHeld { get; private set; }
        public bool IsDeposited { get; private set; }

        Rigidbody _rb;
        Collider[] _cols;
        bool _stolen;
        float _droppedAt = -10f;
        Vector3 _homePos;
        Quaternion _homeRot;
        QuestMarker _marker;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _cols = GetComponentsInChildren<Collider>();
        }

        void Start()
        {
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _rb.mass = Mathf.Max(0.2f, mass * 0.5f);
        }

        public void MakeQuest()
        {
            IsQuest = true;
            value += 20;
            _marker = QuestMarker.Create(transform);
        }

        public void Attach(BirdController bird)
        {
            _droppedAt = -10f;
            IsHeld = true;
            _rb.isKinematic = true;
            foreach (var c in _cols) c.enabled = false;
            transform.SetParent(bird.carrySocket != null ? bird.carrySocket : bird.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            if (!_stolen && stolenFromPeople && ChaosManager.Instance != null)
                ChaosManager.Instance.AddChaos(5, "Кража: " + displayName, transform.position);
            _stolen = true;
            if (mass >= 2f) HUD.Toast(displayName + ": тяжело!");
        }

        public void Detach(Vector3 velocity)
        {
            IsHeld = false;
            transform.SetParent(null, true);
            foreach (var c in _cols) c.enabled = true;
            _rb.isKinematic = false;
            _rb.SetVel(velocity);
            _droppedAt = Time.time;
        }

        /// <summary>Добыча сдана в кормушку — лежит в куче, пока раунд не закончится.</summary>
        public void Deposit(Vector3 pilePos)
        {
            IsHeld = false;
            IsDeposited = true;
            transform.SetParent(null, true);
            transform.position = pilePos;
            transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            _rb.isKinematic = true;
            foreach (var c in _cols) c.enabled = false;
            if (_marker != null) _marker.gameObject.SetActive(false);
        }

        /// <summary>Вернуть предмет на исходное место (если потерян при поимке или упал за карту).</summary>
        public void ReturnHome()
        {
            IsHeld = false;
            IsDeposited = false;
            _droppedAt = -10f;
            transform.SetParent(null, true);
            _rb.isKinematic = false;
            foreach (var c in _cols) c.enabled = true;
            transform.position = _homePos + Vector3.up * 0.3f;
            transform.rotation = _homeRot;
            _rb.SetVel(Vector3.zero);
            _rb.angularVelocity = Vector3.zero;
            if (_marker != null) _marker.gameObject.SetActive(true);
        }

        void Update()
        {
            if (!IsHeld && !IsDeposited && transform.position.y < -5f) ReturnHome();
        }

        void OnCollisionEnter(Collision c)
        {
            if (IsHeld || IsDeposited || Time.time - _droppedAt > 3f) return;
            var npc = c.collider.GetComponentInParent<NPCAgent>();
            if (npc != null)
            {
                _droppedAt = -10f;
                npc.HitByObject(this);
            }
        }
    }
}
