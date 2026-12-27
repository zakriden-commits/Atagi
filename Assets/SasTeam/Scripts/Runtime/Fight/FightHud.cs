using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SasTeam.Data;
using SasTeam.UI;

namespace SasTeam.Fight
{
    /// <summary>
    /// Интерфейс боя: раунд и таймер, полоски состояния, советы угла (клавиши 1–7), подсказки, журнал событий.
    /// </summary>
    public class FightHud
    {
        private readonly Canvas canvas;
        private readonly TextMeshProUGUI roundText;
        private readonly TextMeshProUGUI timerText;
        private readonly TextMeshProUGUI announceText;
        private readonly TextMeshProUGUI feedbackText;
        private readonly TextMeshProUGUI cluesText;
        private readonly TextMeshProUGUI logText;
        private readonly TextMeshProUGUI cooldownText;
        private readonly RectTransform[] staminaFill = new RectTransform[2];
        private readonly RectTransform[] hurtFill = new RectTransform[2];
        private readonly TextMeshProUGUI[] names = new TextMeshProUGUI[2];
        private readonly System.Collections.Generic.Queue<string> log = new System.Collections.Generic.Queue<string>();
        private float feedbackLeft;
        private const float BarWidth = 360f;

        /// <summary>Клавиши советов: 1–7 соответствуют <see cref="AdviceEffect"/> (кроме None).</summary>
        public static readonly AdviceEffect[] AdviceKeys =
        {
            AdviceEffect.PressAttack, AdviceEffect.Counter, AdviceEffect.BodyPunch, AdviceEffect.KeepDistance,
            AdviceEffect.Rest, AdviceEffect.Dodge, AdviceEffect.Combo
        };

        /// <summary>Построить HUD. onAdvice вызывается при выборе совета (клавишей или кнопкой).</summary>
        public FightHud(Action<AdviceEffect> onAdvice)
        {
            canvas = UiKit.CreateCanvas("FightCanvas", 200);

            roundText = UiKit.LabelAt(canvas.transform, "Round", "Раунд 1", 34f, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(400f, 50f), new Vector2(0f, -28f));
            roundText.fontStyle = FontStyles.Bold;
            timerText = UiKit.LabelAt(canvas.transform, "Timer", "1:00", 60f, UiKit.Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(300f, 80f), new Vector2(0f, -80f));
            timerText.fontStyle = FontStyles.Bold;

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -700f : 700f;
                names[i] = UiKit.LabelAt(canvas.transform, "Name" + i, "", 28f, UiKit.White, i == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, new Vector2(0.5f, 1f), new Vector2(BarWidth, 40f), new Vector2(x, -30f));
                BuildBar(i, x, -80f, UiKit.Green, "Выносливость", ref staminaFill[i]);
                BuildBar(i, x, -116f, UiKit.Red, "Урон", ref hurtFill[i]);
            }

            announceText = UiKit.LabelAt(canvas.transform, "Announce", "", 64f, UiKit.Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(1200f, 120f), new Vector2(0f, 220f));
            announceText.fontStyle = FontStyles.Bold;
            announceText.gameObject.SetActive(false);

            feedbackText = UiKit.LabelAt(canvas.transform, "Feedback", "", 30f, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(1000f, 60f), new Vector2(0f, 120f));
            cluesText = UiKit.Paragraph(canvas.transform, "Clues", "", 24f, UiKit.Gold, new Vector2(0f, 1f), new Vector2(560f, 140f), new Vector2(40f, -150f));
            cluesText.alignment = TextAlignmentOptions.TopLeft;
            logText = UiKit.Paragraph(canvas.transform, "Log", "", 22f, UiKit.Grey, new Vector2(1f, 1f), new Vector2(560f, 180f), new Vector2(-40f, -150f));
            logText.alignment = TextAlignmentOptions.TopRight;

            BuildAdvicePanel(onAdvice);
        }

        private void BuildBar(int side, float x, float y, Color fill, string title, ref RectTransform fillRect)
        {
            RectTransform bg = UiKit.Place(canvas.transform, "Bar_" + title + side, UiKit.Black, new Vector2(0.5f, 1f), new Vector2(BarWidth, 18f), new Vector2(x, y));
            // Заливка растягивается от левого края: ширину меняем через sizeDelta.
            RectTransform f = UiKit.Place(bg, "Fill", fill, new Vector2(0f, 0.5f), new Vector2(BarWidth, 18f), Vector2.zero);
            f.pivot = new Vector2(0f, 0.5f);
            fillRect = f;
            UiKit.LabelAt(bg, "Caption", title, 18f, UiKit.White, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(200f, 22f), new Vector2(6f, 0f));
        }

        private void BuildAdvicePanel(Action<AdviceEffect> onAdvice)
        {
            RectTransform panel = UiKit.Place(canvas.transform, "AdvicePanel", UiKit.Panel, new Vector2(0.5f, 0f), new Vector2(1100f, 170f), new Vector2(0f, 20f));
            UiKit.LabelAt(panel, "Title", "Советы угла (клавиши 1–7)", 24f, UiKit.Gold, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(600f, 34f), new Vector2(16f, -10f));
            cooldownText = UiKit.LabelAt(panel, "Cooldown", "", 22f, UiKit.Grey, TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(400f, 34f), new Vector2(-16f, -10f));
            for (int i = 0; i < AdviceKeys.Length; i++)
            {
                AdviceEffect effect = AdviceKeys[i];
                float x = -495f + i * 165f;
                UiKit.ButtonAt(panel, "Advice" + (i + 1), (i + 1) + ". " + AdviceEffectNames.Get(effect), () => onAdvice?.Invoke(effect), new Vector2(0.5f, 0f), new Vector2(156f, 96f), new Vector2(x, 14f), UiKit.PanelLight, 20);
            }
        }

        /// <summary>Показать крупную надпись (раунд, бой, нокаут). Тайм-аут сам скрывает.</summary>
        public void Announce(string text, float seconds = 2.2f)
        {
            announceText.text = text;
            announceText.gameObject.SetActive(true);
            announceTimer = seconds;
        }

        private float announceTimer;

        /// <summary>Обновить интерфейс: таймер, полоски, подсказки, сообщения.</summary>
        public void Refresh(FightEngine engine, float roundSecondsLeft, string roundLabel, float adviceCooldown)
        {
            roundText.text = roundLabel;
            int secs = Mathf.Max(0, Mathf.CeilToInt(roundSecondsLeft));
            timerText.text = "0:" + secs.ToString("00");
            for (int i = 0; i < 2; i++)
            {
                FighterSim f = engine.Fighters[i];
                if (f == null) continue;
                names[i].text = f.Profile.ShortName;
                float st = Mathf.Clamp01(f.Stamina / 100f);
                float hu = Mathf.Clamp01(f.Hurt / 100f);
                staminaFill[i].sizeDelta = new Vector2(BarWidth * st, staminaFill[i].sizeDelta.y);
                hurtFill[i].sizeDelta = new Vector2(BarWidth * hu, hurtFill[i].sizeDelta.y);
            }
            cooldownText.text = adviceCooldown > 0.05f ? "Перезарядка: " + adviceCooldown.ToString("0") + " c" : "Совет доступен";
            cluesText.text = "Наблюдения:\n";
            int shown = 0;
            foreach (string clue in engine.Clues())
            {
                if (shown >= 3) break;
                cluesText.text += "• " + clue + "\n";
                shown++;
            }
            if (feedbackLeft > 0f)
            {
                feedbackLeft -= Time.deltaTime;
                if (feedbackLeft <= 0f) feedbackText.text = "";
            }
            if (announceTimer > 0f)
            {
                announceTimer -= Time.deltaTime;
                if (announceTimer <= 0f) announceText.gameObject.SetActive(false);
            }
            logText.text = string.Join("\n", log.ToArray());
        }

        /// <summary>Сообщение в журнале событий (последние пять строк).</summary>
        public void Log(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            log.Enqueue(text);
            while (log.Count > 5) log.Dequeue();
        }

        /// <summary>Строка обратной связи под боем (совет принят, ошибка и т. п.).</summary>
        public void Feedback(string text, Color color)
        {
            feedbackText.text = text;
            feedbackText.color = color;
            feedbackLeft = 3f;
        }

        /// <summary>Заполнить имена бойцов в углу (до первого Refresh).</summary>
        public void SetNames(string student, string opponent)
        {
            names[0].text = student;
            names[1].text = opponent;
        }

        /// <summary>Скрыть или показать интерфейс (например, на время катсцены).</summary>
        public void SetVisible(bool visible)
        {
            canvas.gameObject.SetActive(visible);
        }
    }
}
