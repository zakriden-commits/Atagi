using UnityEngine;
using SasTeam.Tutorial;

namespace SasTeam.Core
{
    /// <summary>
    /// Создаёт постоянные менеджеры до загрузки первой сцены.
    /// Благодаря этому игра запускается из любой сцены (например, из редактора без меню).
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (GameManager.Instance == null) new GameObject("[GameManager]").AddComponent<GameManager>();
            if (AudioManager.Instance == null) new GameObject("[Audio]").AddComponent<AudioManager>();
            if (SubtitleManager.Instance == null) new GameObject("[Subtitles]").AddComponent<SubtitleManager>();
            if (PhotoCapture.Instance == null) new GameObject("[Photo]").AddComponent<PhotoCapture>();
            if (TutorialManager.Instance == null) new GameObject("[Tutorial]").AddComponent<TutorialManager>();
        }
    }
}
