using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Помёт — основное «оружие» хаоса. Попадание в людей, машины и памятники даёт ОХ,
    /// попадание в охрану — оглушает её. Оставляет кляксы (с лимитом).
    /// </summary>
    public class Poop : MonoBehaviour
    {
        static readonly Queue<GameObject> Splats = new Queue<GameObject>();
        const int MaxSplats = 60;
        bool _done;

        public static void Spawn(Vector3 pos, Vector3 velocity)
        {
            var go = new GameObject("Poop");
            go.transform.position = pos;
            LowPolyModel.Add(go, ModelKind.Poop, Vector3.one, PC.White, PC.OffWhite, 0, Random.Range(0, 999));
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.1f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.1f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.SetVel(velocity);
            go.AddComponent<Poop>();
            var bird = BirdController.Instance;
            if (bird != null)
                foreach (var bc in bird.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(col, bc);
            Destroy(go, 6f);
        }

        void OnCollisionEnter(Collision c)
        {
            if (_done) return;
            if (c.collider.GetComponentInParent<BirdController>() != null) return;
            _done = true;
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            Vector3 normal = c.contactCount > 0 ? c.GetContact(0).normal : Vector3.up;

            Transform parent = null;
            var npc = c.collider.GetComponentInParent<NPCAgent>();
            if (npc != null)
            {
                npc.OnPooped();
                parent = npc.transform;
            }
            else
            {
                var obj = c.collider.GetComponentInParent<ChaosObject>();
                if (obj != null)
                {
                    obj.OnPooped(point);
                    parent = obj.transform;
                }
            }
            SpawnSplat(point, normal, parent);
            Destroy(gameObject);
        }

        static void SpawnSplat(Vector3 point, Vector3 normal, Transform parent)
        {
            var s = new GameObject("Splat");
            s.transform.position = point + normal * 0.01f;
            s.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Random.Range(0, 360f), 0);
            float size = ModifierEffectHandler.Has(ModifierId.AcidPoop) ? 1.6f : 1f;
            var m = LowPolyModel.Add(s, ModelKind.Splat, Vector3.one * size,
                ModifierEffectHandler.Has(ModifierId.AcidPoop) ? PC.Green : PC.White, PC.OffWhite, 0, Random.Range(0, 9999));
            m.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (parent != null) s.transform.SetParent(parent, true);
            Splats.Enqueue(s);
            while (Splats.Count > MaxSplats)
            {
                var old = Splats.Dequeue();
                if (old != null) Destroy(old);
            }
        }
    }
}
