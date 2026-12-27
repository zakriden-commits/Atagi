using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;

namespace SasTeam.Core
{
    /// <summary>Менеджер звука: слоты для аудиофайлов, которые пользователь добавит сам.
    /// Если файла нет — игра работает без звука, слоты пропускаются.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Источники")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource dialogueSource;
        [SerializeField] private int sfxPoolSize = 8;

        private AudioSource[] sfxPool;
        private int sfxCursor;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private Coroutine musicFade;

        /// <summary>Слоты аудио проекта. Положите файлы в Assets/SasTeam/Resources/Audio/.</summary>
        public static class Slots
        {
            public const string MusicMenu = "Music_Menu";
            public const string MusicGym = "Music_Gym";
            public const string MusicArena = "Music_Arena";
            public const string MusicChampion = "Music_Champion";
            public const string AmbientGym = "Ambient_Gym";
            public const string AmbientArena = "Ambient_Arena";
            public const string UiClick = "UI_Click";
            public const string UiOpen = "UI_Open";
            public const string UiClose = "UI_Close";
            public const string PunchLight = "Punch_Light";
            public const string PunchHeavy = "Punch_Heavy";
            public const string PunchMiss = "Punch_Miss";
            public const string Bell = "Bell";
            public const string CrowdCheer = "Crowd_Cheer";
            public const string CrowdGasp = "Crowd_Gasp";
            public const string CrowdBoo = "Crowd_Boo";
            public const string Knockdown = "Knockdown";
            public const string Whistle = "Whistle";
            public const string Plane = "Plane";
            public const string CameraShutter = "Camera_Shutter";
            public const string DialogueTrainer = "Dialogue_Trainer";
            public const string DialogueStudent = "Dialogue_Student";
            public const string DialogueOpponent = "Dialogue_Opponent";
            public const string DialogueAnnouncer = "Dialogue_Announcer";
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildSources();
        }

        private void BuildSources()
        {
            if (musicSource == null)
            {
                GameObject go = new GameObject("MusicSource");
                go.transform.SetParent(transform);
                musicSource = go.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }
            if (dialogueSource == null)
            {
                GameObject go = new GameObject("DialogueSource");
                go.transform.SetParent(transform);
                dialogueSource = go.AddComponent<AudioSource>();
                dialogueSource.playOnAwake = false;
            }

            if (sfxPool == null || sfxPool.Length == 0)
            {
                sfxPool = new AudioSource[sfxPoolSize];
                for (int i = 0; i < sfxPoolSize; i++)
                {
                    GameObject go = new GameObject("Sfx_" + i);
                    go.transform.SetParent(transform);
                    AudioSource src = go.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    sfxPool[i] = src;
                }
            }
        }

        /// <summary>Загрузить клип из Resources. Возвращает null, если файла нет.</summary>
        private AudioClip GetClip(string slot)
        {
            if (string.IsNullOrEmpty(slot)) return null;
            if (clips.TryGetValue(slot, out AudioClip cached)) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + slot) as AudioClip;
            clips[slot] = clip;
            if (clip == null)
                Debug.LogWarning("[AudioManager] Нет аудиофайла для слота: " + slot + " (Resources/Audio/" + slot + ")");
            return clip;
        }

        /// <summary>Проиграть звук интерфейса/эффект.</summary>
        public void PlaySfx(string slot, float volume = 1f, float pitch = 1f)
        {
            AudioClip clip = GetClip(slot);
            if (clip == null) return;
            AudioSource src = sfxPool[sfxCursor];
            sfxCursor = (sfxCursor + 1) % sfxPool.Length;
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.Play();
        }

        /// <summary>Проиграть фоновую музыку.</summary>
        public void PlayMusic(string slot, float fade = 0.6f)
        {
            AudioClip clip = GetClip(slot);
            if (clip == null) return;
            if (musicFade != null) StopCoroutine(musicFade);
            musicFade = StartCoroutine(MusicFade(clip, fade));
        }

        private IEnumerator MusicFade(AudioClip clip, float fade)
        {
            if (musicSource.clip == clip && musicSource.isPlaying) yield break;
            float startVolume = musicSource.volume;
            if (musicSource.isPlaying)
            {
                for (float t = 0; t < fade * 0.5f; t += Time.unscaledDeltaTime)
                {
                    musicSource.volume = Mathf.Lerp(startVolume, 0f, t / (fade * 0.5f));
                    yield return null;
                }
            }
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
            for (float t = 0; t < fade * 0.5f; t += Time.unscaledDeltaTime)
            {
                musicSource.volume = Mathf.Lerp(0f, startVolume, t / (fade * 0.5f));
                yield return null;
            }
            musicSource.volume = startVolume;
        }

        /// <summary>Остановить музыку.</summary>
        public void StopMusic(float fade = 0.4f)
        {
            if (musicFade != null) StopCoroutine(musicFade);
            musicFade = StartCoroutine(MusicFadeOut(fade));
        }

        private IEnumerator MusicFadeOut(float fade)
        {
            float start = musicSource.volume;
            for (float t = 0; t < fade; t += Time.unscaledDeltaTime)
            {
                musicSource.volume = Mathf.Lerp(start, 0f, t / fade);
                yield return null;
            }
            musicSource.Stop();
        }

        /// <summary>Реплика с субтитром. Аудио — если файл добавлен, иначе только текст.</summary>
        public void PlayDialogue(string slot, string subtitle, float duration)
        {
            AudioClip clip = GetClip(slot);
            if (clip != null)
            {
                dialogueSource.Stop();
                dialogueSource.clip = clip;
                dialogueSource.Play();
            }
            if (!string.IsNullOrEmpty(subtitle) && SubtitleManager.Instance != null)
                SubtitleManager.Instance.Show(subtitle, Mathf.Max(duration, 1.5f));
        }

        /// <summary>Установить громкость музыки.</summary>
        public void SetMusicVolume(float v)
        {
            if (musicSource != null) musicSource.volume = Mathf.Clamp01(v);
        }

        /// <summary>Установить громкость эффектов.</summary>
        public void SetSfxVolume(float v)
        {
            if (sfxPool == null) return;
            foreach (AudioSource src in sfxPool) src.volume = Mathf.Clamp01(v);
        }

        /// <summary>Установить громкость речи.</summary>
        public void SetDialogueVolume(float v)
        {
            if (dialogueSource != null) dialogueSource.volume = Mathf.Clamp01(v);
        }
    }

    /// <summary>Субтитры в нижней части экрана. Создаёт собственный интерфейс.</summary>
    public class SubtitleManager : MonoBehaviour
    {
        public static SubtitleManager Instance { get; private set; }

        [SerializeField] private Canvas canvas;
        [SerializeField] private TextMeshProUGUI text;

        private Coroutine hideRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUi();
        }

        private void BuildUi()
        {
            if (canvas != null) return;
            GameObject canvasGo = new GameObject("SubtitleCanvas");
            canvasGo.transform.SetParent(transform);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            GameObject panelGo = new GameObject("Panel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            UnityEngine.UI.Image panelImage = panelGo.AddComponent<UnityEngine.UI.Image>();
            panelImage.color = new Color(0f, 0f, 0f, 0.65f);
            RectTransform panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(1f, 0.18f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            GameObject textGo = new GameObject("Text");
            textGo.transform.SetParent(panelGo.transform, false);
            text = textGo.AddComponent<TextMeshProUGUI>();
            text.font = SasTeam.UI.UiKit.DefaultFont;
            text.fontSize = 28;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.enableWordWrapping = true;
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.05f, 0.1f);
            textRect.anchorMax = new Vector2(0.95f, 0.9f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            text.text = "";
        }

        /// <summary>Показать субтитр на указанное время.</summary>
        public void Show(string message, float duration)
        {
            if (text == null) return;
            if (hideRoutine != null) StopCoroutine(hideRoutine);
            text.text = message;
            text.gameObject.SetActive(true);
            hideRoutine = StartCoroutine(HideAfter(duration));
        }

        /// <summary>Скрыть субтитр.</summary>
        public void Hide()
        {
            if (text == null) return;
            if (hideRoutine != null) StopCoroutine(hideRoutine);
            text.text = "";
            text.gameObject.SetActive(false);
        }

        private IEnumerator HideAfter(float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            Hide();
        }
    }
}
