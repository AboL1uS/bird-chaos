using UnityEngine;

namespace BirdChaos
{
    /// <summary>Тапок бабки: летит по баллистической дуге с упреждением, оглушает птицу.</summary>
    public class Slipper : MonoBehaviour
    {
        bool _done;

        public static void Throw(Vector3 from, BirdController bird, NPCAgent thrower)
        {
            var go = new GameObject("Slipper");
            go.transform.position = from;
            LowPolyModel.Add(go, ModelKind.Slipper, Vector3.one, PC.Pink);
            go.transform.localScale = Vector3.one * 1.6f;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.05f, 0);
            col.size = new Vector3(0.16f, 0.1f, 0.34f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            go.AddComponent<Slipper>();
            foreach (var c in thrower.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(col, c);

            // Упреждение: целимся туда, где птица будет через время полёта
            Vector3 target = bird.transform.position + Vector3.up * 0.5f;
            float dist = Vector3.Distance(from, target);
            float t = Mathf.Clamp(dist / 14f, 0.35f, 1.2f);
            target += bird.Velocity * t * 0.8f;
            Vector3 g = Physics.gravity;
            Vector3 v = (target - from) / t - 0.5f * g * t;
            // Бабки не снайперы — небольшой разброс
            v += Random.insideUnitSphere * 0.8f;
            rb.SetVel(v);
            rb.angularVelocity = new Vector3(Random.Range(-15f, 15f), Random.Range(-15f, 15f), 0);
            Destroy(go, 5f);
        }

        void OnCollisionEnter(Collision c)
        {
            if (_done) return;
            var bird = c.collider.GetComponentInParent<BirdController>();
            if (bird != null)
            {
                _done = true;
                Vector3 kb = GetComponent<Rigidbody>().GetVel() * 0.4f + Vector3.up * 2f;
                bird.Stun(1.1f, "ТАПКОМ!", kb);
                Destroy(gameObject, 0.1f);
                return;
            }
            if (c.collider.GetComponentInParent<NPCAgent>() != null) return;
            _done = true;
            Destroy(gameObject, 1.5f);
        }
    }
}
