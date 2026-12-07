using UnityEngine;

namespace BirdChaos
{
    /// <summary>Совместимость API: Unity 6.x использует linearVelocity, 2022 LTS — velocity.</summary>
    public static class Compat
    {
        public static Vector3 GetVel(this Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVel(this Rigidbody rb, Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
