using System;
using Atagi.Game.Core;
using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Спавн «Рыжика» на перроне станции «Амбулаторная».
    /// Создаёт префаб игрока и навешивает на него ник из сессии.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Vector3 fallbackOffset = new Vector3(0f, 0.1f, 0f);

        public GameObject Current { get; private set; }

        public event Action<GameObject> Spawned;

        public Transform SpawnTransform => spawnPoint != null ? spawnPoint : transform;

        public GameObject Spawn(string nickname)
        {
            if (playerPrefab == null)
            {
                AtagiLog.Error("[Atagi] PlayerSpawner: не задан playerPrefab (запустите Atagi → 1. Создать сцену Bootstrap).");
                return null;
            }

            if (Current != null)
                Destroy(Current);

            Transform point = SpawnTransform;
            Vector3 position = point.position + fallbackOffset;
            Quaternion rotation = point.rotation;

            Current = Instantiate(playerPrefab, position, rotation);
            Current.name = "Player_" + (string.IsNullOrEmpty(nickname) ? "Ryzhik" : nickname);

            var identity = Current.GetComponent<PlayerIdentity>();
            if (identity != null)
                identity.SetNickname(nickname);

            var motor = Current.GetComponent<PlayerMotor>();
            if (motor != null)
                motor.Teleport(position, rotation);

            AtagiLog.Info("[Atagi] Заспавнен персонаж: " + nickname + " @ " + position);

            Action<GameObject> handler = Spawned;
            if (handler != null)
                handler(Current);

            return Current;
        }

        public void Despawn()
        {
            if (Current == null)
                return;

            Destroy(Current);
            Current = null;
        }

        private void OnDrawGizmos()
        {
            Transform point = SpawnTransform;
            Gizmos.color = new Color(0.28f, 0.88f, 0.54f, 0.9f);
            Gizmos.DrawWireSphere(point.position + fallbackOffset, 0.6f);
            Gizmos.DrawRay(point.position, point.forward * 2f);
        }
    }
}
