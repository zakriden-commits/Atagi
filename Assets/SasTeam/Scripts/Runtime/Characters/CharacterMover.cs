using UnityEngine;
using UnityEngine.AI;

namespace SasTeam.Characters
{
    /// <summary>
    /// Передвижение NPC по NavMesh (AI Navigation 1.1). Если NavMesh недоступен,
    /// персонаж идёт по прямой — игра не зависает ни при каких условиях.
    /// </summary>
    [RequireComponent(typeof(CharacterRig))]
    public class CharacterMover : MonoBehaviour
    {
        private NavMeshAgent agent;
        private CharacterRig rig;
        private Vector3 directTarget;
        private bool moving;
        private float speed = 2.2f;

        /// <summary>Персонаж дошёл до цели (или ничего не делает).</summary>
        public bool HasArrived => !moving;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            rig = GetComponent<CharacterRig>();
        }

        /// <summary>Идти к точке с заданной скоростью (м/с).</summary>
        public void MoveTo(Vector3 target, float walkSpeed = 2.2f, float stopDistance = 0.4f)
        {
            speed = walkSpeed;
            moving = true;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.speed = walkSpeed;
                agent.stoppingDistance = stopDistance;
                agent.isStopped = false;
                agent.SetDestination(target);
            }
            else
            {
                directTarget = target;
                directTarget.y = transform.position.y;
            }
        }

        /// <summary>Остановить движение.</summary>
        public void Stop()
        {
            moving = false;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = true;
            if (rig != null) rig.SetMoveSpeed(0f);
        }

        private void Update()
        {
            if (!moving) return;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.pathPending && agent.hasPath)
            {
                rig.SetMoveSpeed(agent.velocity.magnitude / Mathf.Max(0.01f, speed));
                if (agent.remainingDistance <= agent.stoppingDistance + 0.05f)
                {
                    Stop();
                }
                return;
            }
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.pathPending) return;

            // Прямое движение без NavMesh.
            Vector3 to = directTarget - transform.position;
            to.y = 0f;
            if (to.magnitude <= 0.4f)
            {
                Stop();
                return;
            }
            transform.position += to.normalized * speed * Time.deltaTime;
            rig.FaceTowards(directTarget, 10f);
            rig.SetMoveSpeed(1f);
        }
    }
}
