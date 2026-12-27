using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SasTeam.Core
{
    /// <summary>
    /// Снимки экрана: портреты для анкет и кадры ключевых моментов боя для новостей.
    /// Файлы сохраняются в persistentDataPath/photos. Новости используют только реальные снимки.
    /// </summary>
    public class PhotoCapture : MonoBehaviour
    {
        public static PhotoCapture Instance { get; private set; }

        [SerializeField] private int width = 1280;
        [SerializeField] private int height = 720;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>Снять кадр с основной камеры.</summary>
        public void Capture(string name, Action<string> onDone)
        {
            Capture(Camera.main, name, onDone);
        }

        /// <summary>Снять кадр с указанной камеры. onDone получает путь к файлу или null.</summary>
        public void Capture(Camera cam, string name, Action<string> onDone)
        {
            StartCoroutine(CaptureRoutine(cam, name, onDone));
        }

        private IEnumerator CaptureRoutine(Camera cam, string name, Action<string> onDone)
        {
            yield return new WaitForEndOfFrame();

            if (cam == null)
            {
                Debug.LogWarning("[PhotoCapture] Нет камеры для снимка.");
                onDone?.Invoke(null);
                yield break;
            }

            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousTarget = cam.targetTexture;
            RenderTexture previousActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(rt);

            byte[] png = tex.EncodeToPNG();
            Destroy(tex);

            string path = null;
            try
            {
                string folder = SaveSystem.GetPhotoFolder("photos");
                path = Path.Combine(folder, MakeSafeName(name) + ".png");
                File.WriteAllBytes(path, png);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PhotoCapture] Не удалось сохранить снимок: " + e.Message);
                path = null;
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Slots.CameraShutter, 0.6f);
            onDone?.Invoke(path);
        }

        /// <summary>Безопасное имя файла.</summary>
        private static string MakeSafeName(string name)
        {
            string safe = name ?? "shot";
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c.ToString(), "_");
            if (safe.Length > 80) safe = safe.Substring(safe.Length - 80);
            return safe;
        }

        /// <summary>Спрайт из файла фото. Возвращает null, если файла нет.</summary>
        public static Sprite SpriteFromPath(string path)
        {
            Texture2D tex = SaveSystem.LoadTexture(path);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
