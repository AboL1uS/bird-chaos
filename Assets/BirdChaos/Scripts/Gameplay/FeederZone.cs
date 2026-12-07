using UnityEngine;

namespace BirdChaos
{
    /// <summary>Триггер-зона кормушки: сообщает EvacuationManager, что птица внутри.</summary>
    [RequireComponent(typeof(Collider))]
    public class FeederZone : MonoBehaviour
    {
        void Reset() { GetComponent<Collider>().isTrigger = true; }

        void OnTriggerEnter(Collider other)
        {
            var bird = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<BirdController>() : null;
            if (bird != null && EvacuationManager.Instance != null) EvacuationManager.Instance.ZoneEnter(bird);
        }

        void OnTriggerExit(Collider other)
        {
            var bird = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<BirdController>() : null;
            if (bird != null && EvacuationManager.Instance != null) EvacuationManager.Instance.ZoneExit(bird);
        }
    }
}
