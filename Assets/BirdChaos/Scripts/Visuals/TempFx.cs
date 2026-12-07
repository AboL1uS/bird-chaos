using UnityEngine;

namespace BirdChaos
{
    /// <summary>Временный эффект-частица: летит, крутится, уменьшается и исчезает.</summary>
    public class TempFx : MonoBehaviour
    {
        public Vector3 velocity;
        public float gravity;
        public float life = 1f;
        float _t;
        Vector3 _scale;

        void Start() { _scale = transform.localScale; }

        void Update()
        {
            _t += Time.deltaTime;
            velocity += Vector3.down * gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0);
            transform.localScale = _scale * Mathf.Clamp01(1f - _t / life);
            if (_t >= life) Destroy(gameObject);
        }
    }
}
