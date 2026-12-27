using UnityEngine;
using SasTeam.Core;
using SasTeam.Gym;

namespace SasTeam.UI
{
    /// <summary>Меню паузы (Esc): продолжить, настройки, в главное меню, выход из игры.</summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        /// <summary>Открыто ли меню паузы.</summary>
        public bool IsOpen { get; private set; }

        private int closedFrame = -1;

        /// <summary>Меню закрыто в этом кадре (чтобы Esc не открыл его повторно в том же кадре).</summary>
        public bool JustClosed => closedFrame == Time.frameCount;

        private Canvas canvas;
        private RectTransform mainPanel;
        private RectTransform settingsPanel;

        /// <summary>Создать меню паузы, если его ещё нет.</summary>
        public static void Ensure()
        {
            if (Instance == null) new GameObject("[PauseMenu]").AddComponent<PauseMenu>();
        }

        private void Awake()
        {
            Instance = this;
            canvas = UiKit.CreateCanvas("PauseCanvas", 900);
            RectTransform shade = UiKit.Box(canvas.transform, "Shade", new Color(0f, 0f, 0f, 0.7f));
            shade.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            mainPanel = UiKit.Place(canvas.transform, "Main", UiKit.Panel, new Vector2(0.5f, 0.5f), new Vector2(560f, 600f), Vector2.zero);
            UiKit.Place(mainPanel, "Accent", UiKit.Red, new Vector2(0.5f, 1f), new Vector2(560f, 8f), new Vector2(0f, -4f));
            UiKit.LabelAt(mainPanel, "Title", "Пауза", 46f, UiKit.Gold, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(500f, 70f), new Vector2(0f, -50f)).fontStyle = TMPro.FontStyles.Bold;
            UiKit.ButtonAt(mainPanel, "Resume", "Продолжить", Close, new Vector2(0.5f, 0.5f), new Vector2(400f, 66f), new Vector2(0f, 110f), UiKit.Red, 30);
            UiKit.ButtonAt(mainPanel, "Settings", "Настройки", ShowSettings, new Vector2(0.5f, 0.5f), new Vector2(400f, 66f), new Vector2(0f, 30f), UiKit.PanelLight, 30);
            UiKit.ButtonAt(mainPanel, "MainMenu", "В главное меню", ToMainMenu, new Vector2(0.5f, 0.5f), new Vector2(400f, 66f), new Vector2(0f, -50f), UiKit.PanelLight, 30);
            UiKit.ButtonAt(mainPanel, "Quit", "Выход из игры", () => GameManager.Instance.QuitGame(), new Vector2(0.5f, 0.5f), new Vector2(400f, 66f), new Vector2(0f, -130f), UiKit.PanelLight, 30);

            settingsPanel = UiKit.Place(canvas.transform, "Settings", UiKit.Panel, new Vector2(0.5f, 0.5f), new Vector2(1000f, 880f), Vector2.zero);
            settingsPanel.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Открыть меню паузы: останавливаем игру и отпускаем курсор.</summary>
        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            canvas.gameObject.SetActive(true);
            ShowMain();
            GameManager.Instance.SetPaused(true);
            TrainerController.Instance?.SetInputBlocked(true);
            TrainerController.Instance?.SetCursorLocked(false);
        }

        /// <summary>Закрыть меню паузы и вернуть управление.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedFrame = Time.frameCount;
            canvas.gameObject.SetActive(false);
            GameManager.Instance.SetPaused(false);
            TrainerController.Instance?.SetInputBlocked(false);
            TrainerController.Instance?.SetCursorLocked(true);
        }

        private void Update()
        {
            if (!IsOpen || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (settingsPanel.gameObject.activeSelf) ShowMain();
            else Close();
        }

        private void ShowMain()
        {
            settingsPanel.gameObject.SetActive(false);
            mainPanel.gameObject.SetActive(true);
        }

        private void ShowSettings()
        {
            mainPanel.gameObject.SetActive(false);
            settingsPanel.gameObject.SetActive(true);
            SettingsPanel.Build(settingsPanel, ShowMain);
        }

        private void ToMainMenu()
        {
            IsOpen = false;
            canvas.gameObject.SetActive(false);
            GameManager.Instance.SetPaused(false);
            GameManager.Instance.SaveGame();
            GameManager.Instance.LoadScene(GameManager.Instance.Config.MenuScene);
        }
    }
}
