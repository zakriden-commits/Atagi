using TMPro;
using UnityEngine;
using SasTeam.UI;

namespace SasTeam.Gym
{
    /// <summary>Экран тренировки: название, подсказка клавиш, таймер, обратная связь и итог.</summary>
    public class TrainingHud
    {
        private readonly GameObject root;
        private readonly TextMeshProUGUI title;
        private readonly TextMeshProUGUI keys;
        private readonly TextMeshProUGUI timer;
        private readonly TextMeshProUGUI feedback;
        private readonly TextMeshProUGUI incoming;
        private readonly RectTransform resultPanel;
        private readonly TextMeshProUGUI resultText;
        private readonly RectTransform startButton;

        /// <summary>Тренер нажал кнопку «Старт».</summary>
        public bool StartRequested { get; private set; }

        /// <summary>Создаёт интерфейс тренировки на отдельном холсте.</summary>
        public TrainingHud()
        {
            Canvas canvas = UiKit.CreateCanvas("TrainingCanvas", 150);
            root = canvas.gameObject;
            Transform t = canvas.transform;

            title = UiKit.LabelAt(t, "Title", "", 40, UiKit.Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(1200f, 60f), new Vector2(0f, -40f));
            timer = UiKit.LabelAt(t, "Timer", "", 64, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(400f, 90f), new Vector2(0f, -110f));
            incoming = UiKit.LabelAt(t, "Incoming", "", 52, UiKit.Red, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(900f, 80f), new Vector2(0f, 180f));
            feedback = UiKit.LabelAt(t, "Feedback", "", 44, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(900f, 70f), new Vector2(0f, 60f));

            RectTransform bar = UiKit.Place(t, "KeysBar", new Color(0f, 0f, 0f, 0.7f), new Vector2(0.5f, 0f), new Vector2(1500f, 70f), new Vector2(0f, 60f));
            keys = UiKit.LabelAt(bar, "Keys", "", 26, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(1480f, 60f), Vector2.zero);

            resultPanel = UiKit.Place(t, "ResultPanel", new Color(0.03f, 0.03f, 0.04f, 0.92f), new Vector2(0.5f, 0.5f), new Vector2(980f, 420f), Vector2.zero);
            UiKit.Place(resultPanel, "Stripe", UiKit.Red, new Vector2(0.5f, 1f), new Vector2(980f, 6f), new Vector2(0f, -3f));
            resultText = UiKit.Paragraph(resultPanel, "ResultText", "", 30, UiKit.White, new Vector2(0.5f, 0.5f), new Vector2(900f, 360f), Vector2.zero);

            startButton = UiKit.ButtonAt(t, "StartButton", "Старт", () => StartRequested = true, new Vector2(0.5f, 0.5f), new Vector2(300f, 90f), new Vector2(0f, -120f), UiKit.Red, 40).GetComponent<RectTransform>();

            SetVisible(false);
        }

        /// <summary>Показать или спрятать кнопку «Старт».</summary>
        public void ShowStart(bool show)
        {
            startButton.gameObject.SetActive(show);
            if (show) StartRequested = false;
        }

        /// <summary>Показать экран тренировки.</summary>
        public void Show(string titleText, string infoText)
        {
            SetVisible(true);
            title.text = titleText;
            keys.text = infoText;
            feedback.text = "";
            incoming.text = "";
            resultPanel.gameObject.SetActive(false);
        }

        /// <summary>Скрыть экран тренировки целиком.</summary>
        public void SetVisible(bool visible)
        {
            root.SetActive(visible);
        }

        /// <summary>Строка подсказки клавиш.</summary>
        public void SetKeys(string text)
        {
            keys.text = text;
        }

        /// <summary>Оставшееся время.</summary>
        public void SetTimer(float secondsLeft)
        {
            timer.text = Mathf.CeilToInt(Mathf.Max(0f, secondsLeft)).ToString();
        }

        /// <summary>Короткая обратная связь по действию.</summary>
        public void SetFeedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
        }

        /// <summary>Подсказка о приближающемся ударе (для спарринга).</summary>
        public void SetIncoming(string text)
        {
            incoming.text = text;
        }

        /// <summary>Показать итог тренировки.</summary>
        public void ShowResult(string text)
        {
            resultPanel.gameObject.SetActive(true);
            resultText.text = text;
        }

        /// <summary>Скрыть итог.</summary>
        public void HideResult()
        {
            resultPanel.gameObject.SetActive(false);
        }
    }
}
