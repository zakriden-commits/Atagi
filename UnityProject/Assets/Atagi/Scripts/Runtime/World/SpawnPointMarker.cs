using UnityEngine;

namespace Atagi.Game.World
{
    /// <summary>Точка возрождения игрока и подпись локации для HUD/миникарты.</summary>
    public sealed class SpawnPointMarker : MonoBehaviour
    {
        [SerializeField] private string stationName = "Амбулаторная";
        [SerializeField] private string description = "вокзал";
        [SerializeField] private Color gizmoColor = new Color(0.28f, 0.88f, 0.54f, 0.9f);

        public string StationName => stationName;
        public string Description => description;

        private void OnDrawGizmos()
        {
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.05f, new Vector3(1.2f, 0.1f, 1.2f));
            Gizmos.DrawRay(transform.position + Vector3.up * 0.1f, Vector3.up * 2.5f);
        }
    }
}
