using UnityEngine;

namespace BirdChaos
{
    /// <summary>Жёлтый ромб-указатель над целью задания. Следует за целью, но не вращается вместе с ней.</summary>
    public class QuestMarker : MonoBehaviour
    {
        public Transform target;
        public float height = 1.6f;

        public static QuestMarker Create(Transform target)
        {
            var go = new GameObject("QuestMarker");
            LowPolyModel.Add(go, ModelKind.Marker, Vector3.one * 0.8f, PC.Yellow);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = go.AddComponent<QuestMarker>();
            m.target = target;
            return m;
        }

        void LateUpdate()
        {
            if (target == null) { Destroy(gameObject); return; }
            float bob = Mathf.Sin(Time.time * 3f) * 0.2f;
            transform.position = target.position + Vector3.up * (height + bob);
            transform.rotation = Quaternion.Euler(0, Time.time * 120f, 0);
            float s = 0.8f;
            var bird = BirdController.Instance;
            if (bird != null)
                s = Mathf.Lerp(0.8f, 2.5f, Mathf.InverseLerp(10f, 80f, Vector3.Distance(bird.transform.position, transform.position)));
            transform.localScale = Vector3.one * s;
        }
    }
}
