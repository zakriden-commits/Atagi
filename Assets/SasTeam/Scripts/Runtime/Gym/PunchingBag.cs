using UnityEngine;

namespace SasTeam.Gym
{
    /// <summary>Боксёрская груша: качается пружиной после каждого удара.</summary>
    public class PunchingBag : MonoBehaviour
    {
        [SerializeField] private float stiffness = 60f;
        [SerializeField] private float damping = 4f;

        private float swing;
        private float velocity;

        /// <summary>Удар по груше: отклонение от направления удара.</summary>
        public void Hit(float force)
        {
            velocity += force;
        }

        private void Update()
        {
            float accel = -stiffness * swing - damping * velocity;
            velocity += accel * Time.deltaTime;
            swing += velocity * Time.deltaTime;
            swing = Mathf.Clamp(swing, -25f, 25f);
            transform.localRotation = Quaternion.Euler(swing, 0f, 0f);
        }
    }
}
