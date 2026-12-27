using TMPro;
using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.UI;

namespace SasTeam.Menu
{
    /// <summary>
    /// Главное меню: логотип SasTeam, «Новая игра», «Продолжить», «Настройки», «Выход».
    /// Новая игра при существующем сохранении спрашивает подтверждение.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        private Canvas canvas;
        private RectTransform mainPanel;
        private RectTransform settingsPanel;

        private void Start()
        {
            if (GameManager.Instance.Config == null) return;
            AudioManager.Instance?.PlayMusic(AudioManager.Slots.MusicMenu, 1.5f);
            BuildUi();
        }

        private void BuildUi()
        {
            canvas = UiKit.CreateCanvas("MenuCanvas", 50);
            RectTransform shade = UiKit.Box(canvas.transform, "Shade", new Color(0f, 0f, 0f, 0.35f));
            shade.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            mainPanel = UiKit.Place(canvas.transform, "Main", new Color(0f, 0f, 0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(1400f, 900f), Vector2.zero);

            // Логотип: изображение, если назначено, иначе крупная надпись.
            Sprite logo = GameManager.Instance.Config.Logo;
            if (logo != null)
            {
                UiKit.ImageAt(mainPanel, "Logo", logo, new Vector2(0.5f, 1f), new Vector2(720f, 260f), new Vector2(0f, -150f), Color.white);
            }
            else
            {
                UiKit.LabelAt(mainPanel, "LogoText", "SasTeam", 150f, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(1200f, 180f), new Vector2(0f, -150f)).fontStyle = FontStyles.Bold;
            }
            UiKit.Place(mainPanel, "RedLine", UiKit.Red, new Vector2(0.5f, 1f), new Vector2(720f, 6f), new Vector2(0f, -300f));
            UiKit.LabelAt(mainPanel, "Tagline", "Бокс. Характер. Чемпионский пояс.", 30f, UiKit.Grey, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(900f, 50f), new Vector2(0f, -330f));

            bool hasSave = GameManager.Instance.HasSave;
            UiKit.ButtonAt(mainPanel, "NewGame", "Новая игра", OnNewGame, new Vector2(0.5f, 0.5f), new Vector2(480f, 76f), new Vector2(0f, 60f), UiKit.Red, 34);
            UiKit.ButtonAt(mainPanel, "Continue", "Продолжить", () => GameManager.Instance.ContinueGame(), new Vector2(0.5f, 0.5f), new Vector2(480f, 76f), new Vector2(0f, -40f), UiKit.PanelLight, 34).interactable = hasSave;
            UiKit.ButtonAt(mainPanel, "Settings", "Настройки", ShowSettings, new Vector2(0.5f, 0.5f), new Vector2(480f, 76f), new Vector2(0f, -140f), UiKit.PanelLight, 34);
            UiKit.ButtonAt(mainPanel, "Exit", "Выход", () => GameManager.Instance.QuitGame(), new Vector2(0.5f, 0.5f), new Vector2(480f, 76f), new Vector2(0f, -240f), UiKit.PanelLight, 34);

            settingsPanel = UiKit.Place(canvas.transform, "Settings", UiKit.Panel, new Vector2(0.5f, 0.5f), new Vector2(1000f, 880f), Vector2.zero);
            settingsPanel.gameObject.SetActive(false);
        }

        private void OnNewGame()
        {
            if (!GameManager.Instance.HasSave)
            {
                GameManager.Instance.NewGame();
                return;
            }
            UiKit.Dialog(canvas.transform, "Начать новую игру? Текущее сохранение будет удалено.", "Да, начать заново", "Отмена",
                () => GameManager.Instance.NewGame(), null);
        }

        private void ShowSettings()
        {
            mainPanel.gameObject.SetActive(false);
            settingsPanel.gameObject.SetActive(true);
            SettingsPanel.Build(settingsPanel, () =>
            {
                settingsPanel.gameObject.SetActive(false);
                mainPanel.gameObject.SetActive(true);
            });
        }
    }
}
