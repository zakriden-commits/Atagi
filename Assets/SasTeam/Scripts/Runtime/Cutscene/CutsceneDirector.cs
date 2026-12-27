using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Core;

namespace SasTeam.Cutscene
{
    /// <summary>
    /// Запуск катсцен: блокирует управление тренером, выполняет последовательность шагов
    /// (реплики, ходьба, анимации, смена камер) и возвращает управление по окончании.
    /// </summary>
    public class CutsceneDirector : MonoBehaviour
    {
        public static CutsceneDirector Instance { get; private set; }

        /// <summary>Идёт ли катсцена сейчас.</summary>
        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>Получить директора (создаётся при первом обращении).</summary>
        public static CutsceneDirector Get()
        {
            if (Instance == null) new GameObject("[CutsceneDirector]").AddComponent<CutsceneDirector>();
            return Instance;
        }

        /// <summary>Запустить сценарий. По окончании вызывается onDone и возвращается управление.</summary>
        public void Run(IEnumerator script, Action onDone = null, bool lockControl = true)
        {
            StartCoroutine(RunRoutine(script, onDone, lockControl));
        }

        private IEnumerator RunRoutine(IEnumerator script, Action onDone, bool lockControl)
        {
            IsPlaying = true;
            if (lockControl && GameManager.Instance != null) GameManager.Instance.SetControlLocked(true);
            GameEvents.RaiseCutsceneStarted();
            yield return script;
            IsPlaying = false;
            SubtitleManager.Instance?.Hide();
            if (lockControl && GameManager.Instance != null) GameManager.Instance.SetControlLocked(false);
            GameEvents.RaiseCutsceneFinished();
            onDone?.Invoke();
        }

        // ------------------------- Шаги сценариев -------------------------

        /// <summary>Реплика с субтитром (и аудио, если слот заполнен). Ждёт окончания реплики.</summary>
        public static IEnumerator Say(string speaker, string text, float seconds, string audioSlot = null)
        {
            bool showSubtitles = GameManager.Instance == null || GameManager.Instance.Save == null || GameManager.Instance.Save.Settings.Subtitles;
            string line = string.IsNullOrEmpty(speaker) ? text : speaker + ": " + text;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayDialogue(audioSlot, showSubtitles ? line : null, seconds);
            }
            yield return new WaitForSeconds(seconds);
        }

        /// <summary>Пауза.</summary>
        public static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        /// <summary>Ждать, пока условие станет истинным (с ограничением по времени, чтобы сцена не зависла).</summary>
        public static IEnumerator WaitUntil(Func<bool> condition, float timeout = 20f)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>Идти к точке и дождаться прибытия.</summary>
        public static IEnumerator Walk(CharacterMover mover, Vector3 target, float speed = 2.2f)
        {
            if (mover == null) yield break;
            mover.MoveTo(target, speed);
            yield return WaitUntil(() => mover.HasArrived, 25f);
        }

        /// <summary>Проиграть действие и подождать его длительность.</summary>
        public static IEnumerator Act(CharacterRig rig, string action, float duration = 1.2f)
        {
            if (rig == null) yield break;
            rig.Play(action, duration);
            yield return new WaitForSeconds(duration);
        }

        /// <summary>Повернуть персонажа к цели перед репликой.</summary>
        public static IEnumerator LookAt(CharacterRig rig, Vector3 target, float seconds = 0.6f)
        {
            if (rig == null) yield break;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                rig.FaceTowards(target, 6f);
                yield return null;
            }
        }

        /// <summary>Снимок с кинокамеры по имени, с ожиданием.</summary>
        public static IEnumerator Shot(string cameraName, float seconds)
        {
            CameraDirector.Show(cameraName);
            yield return new WaitForSeconds(seconds);
        }

        /// <summary>Фото-момент: снимок основной камеры с именем ключевого кадра.</summary>
        public static IEnumerator Snapshot(string kind, Action<string> onPath)
        {
            bool done = false;
            string result = null;
            if (PhotoCapture.Instance == null)
            {
                onPath?.Invoke(null);
                yield break;
            }
            PhotoCapture.Instance.Capture(Camera.main, kind + "_" + DateTime.Now.ToString("HHmmssfff"), path =>
            {
                result = path;
                done = true;
            });
            yield return WaitUntil(() => done, 5f);
            onPath?.Invoke(result);
        }
    }

    /// <summary>Управление кинокамерами Cinemachine 2.x по имени объекта.</summary>
    public static class CameraDirector
    {
        /// <summary>Приоритет активной камеры — выше остальных.</summary>
        private const int ActivePriority = 30;
        private const int IdlePriority = 10;

        /// <summary>Сделать указанную виртуальную камеру активной. Пустое имя возвращает игрока.</summary>
        public static void Show(string cameraName)
        {
            CinemachineVirtualCamera[] cams = UnityEngine.Object.FindObjectsOfType<CinemachineVirtualCamera>();
            foreach (CinemachineVirtualCamera cam in cams)
            {
                cam.Priority = !string.IsNullOrEmpty(cameraName) && cam.name == cameraName ? ActivePriority : IdlePriority;
            }
        }

        /// <summary>Вернуть камеру игрока.</summary>
        public static void ResetToPlayer()
        {
            Show(null);
        }

        /// <summary>Виртуальная камера по имени или null.</summary>
        public static CinemachineVirtualCamera Find(string cameraName)
        {
            CinemachineVirtualCamera[] cams = UnityEngine.Object.FindObjectsOfType<CinemachineVirtualCamera>();
            foreach (CinemachineVirtualCamera cam in cams)
            {
                if (cam.name == cameraName) return cam;
            }
            return null;
        }
    }
}
