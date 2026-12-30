using UnityEngine;

namespace BirdChaos
{
    /// <summary>Помечает коллайдер, задающий границы зоны эвакуации.</summary>
    [RequireComponent(typeof(Collider))]
    public class FeederZone : MonoBehaviour
    {
        void Reset() { GetComponent<Collider>().isTrigger = true; }
    }
}
