using UnityEngine;
using SasTeam.Core;

namespace SasTeam.Fight
{
    /// <summary>
    /// Тряска камеры при сильных ударах. Выполняется после Cinemachine (порядок 1000),
    /// поэтому смещение не теряется. Отключается настройкой «Тряска камеры».
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        private float strength;
        private float timeLeft;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Запустить тряску силой strength (в метрах) на duration секунд.</summary>
        public static void Play(float strength, float duration)
        {
            if (Instance == null) return;
            if (GameManager.Instance != null && GameManager.Instance.Save != null && !GameManager.Instance.Settings.CameraShake) return;
            Instance.strength = Mathf.Max(Instance.strength, strength);
            Instance.timeLeft = Mathf.Max(Instance.timeLeft, duration);
        }

        private void LateUpdate()
        {
            if (timeLeft <= 0f) return;
            timeLeft -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(timeLeft * 4f);
            transform.position += new Vector3(
                Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * strength * k;
            if (timeLeft <= 0f) strength = 0f;
        }
    }
}
