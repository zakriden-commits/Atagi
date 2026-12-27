using System;
using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.Tutorial;

namespace SasTeam.UI
{
    /// <summary>
    /// Панель настроек: громкость, чувствительность, субтитры, инверсия, подсказки, качество, экран.
    /// Используется и в главном меню, и в меню паузы. Изменения сразу применяются и сохраняются.
    /// </summary>
    public static class SettingsPanel
    {
        private static readonly string[] QualityNames = { "Низкое", "Среднее", "Высокое", "Ультра" };

        /// <summary>Построить панель настроек внутри root (старое содержимое очищается).</summary>
        public static void Build(RectTransform root, Action onBack)
        {
            UiKit.Clear(root);
            GameSettings s = GameManager.Instance.Settings;

            UiKit.LabelAt(root, "Title", "Настройки", 44f, UiKit.Gold, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(900f, 70f), new Vector2(0f, -40f)).fontStyle = TMPro.FontStyles.Bold;

            float y = -130f;
            const float step = 64f;

            Volume(root, "Музыка", y, s.MusicVolume, v => { s.MusicVolume = v; AudioManager.Instance?.SetMusicVolume(v); Save(s); });
            y -= step;
            Volume(root, "Звуковые эффекты", y, s.SfxVolume, v => { s.SfxVolume = v; AudioManager.Instance?.SetSfxVolume(v); Save(s); });
            y -= step;
            Volume(root, "Озвучка", y, s.DialogueVolume, v => { s.DialogueVolume = v; AudioManager.Instance?.SetDialogueVolume(v); Save(s); });
            y -= step;
            Sensitivity(root, "Чувствительность мыши", y, s.MouseSensitivity, v => { s.MouseSensitivity = v; Save(s); });
            y -= step;
            Toggle(root, "Субтитры", y, s.Subtitles, v => { s.Subtitles = v; Save(s); });
            y -= step;
            Toggle(root, "Инвертировать ось Y", y, s.InvertY, v => { s.InvertY = v; Save(s); });
            y -= step;
            Toggle(root, "Тряска камеры", y, s.CameraShake, v => { s.CameraShake = v; Save(s); });
            y -= step;
            Toggle(root, "Подсказки", y, s.ShowHints, v =>
            {
                if (v) TutorialManager.Instance?.EnableAll();
                else TutorialManager.Instance?.DisableAll();
                Build(root, onBack);
            });
            y -= step;
            UiKit.ButtonAt(root, "ShowHintsAgain", "Показать все подсказки заново", () =>
            {
                TutorialManager.Instance?.EnableAll();
                Build(root, onBack);
            }, new Vector2(0.5f, 1f), new Vector2(620f, 52f), new Vector2(0f, y), UiKit.PanelLight, 24);
            y -= step;
            Cycle(root, "Качество графики", y, QualityNames[Mathf.Clamp(s.QualityIndex, 0, QualityNames.Length - 1)], () =>
            {
                s.QualityIndex = (s.QualityIndex + 1) % QualityNames.Length;
                GameManager.Instance.ApplyQuality(s.QualityIndex);
                Save(s);
                Build(root, onBack);
            });
            y -= step;
            Toggle(root, "Полноэкранный режим", y, s.Fullscreen, v => { s.Fullscreen = v; Screen.fullScreen = v; Save(s); });

            UiKit.ButtonAt(root, "Back", "Назад", onBack, new Vector2(0.5f, 0f), new Vector2(320f, 64f), new Vector2(0f, 40f), UiKit.Red, 28);
        }

        private static void Save(GameSettings s) => GameManager.Instance.SetSettings(s);

        private static void Row(RectTransform root, string label, float y)
        {
            UiKit.LabelAt(root, "Label", label, 26f, UiKit.White, TMPro.TextAlignmentOptions.Left, new Vector2(0.5f, 1f), new Vector2(560f, 48f), new Vector2(-190f, y));
        }

        private static void Volume(RectTransform root, string label, float y, float value, Action<float> onChange)
        {
            Row(root, label, y);
            float v = Mathf.Clamp01(value);
            UiKit.ButtonAt(root, "Minus", "−", () => onChange(Mathf.Round(Mathf.Max(0f, v - 0.1f) * 10f) / 10f), new Vector2(0.5f, 1f), new Vector2(52f, 46f), new Vector2(120f, y), UiKit.PanelLight, 28);
            UiKit.LabelAt(root, "Value", Mathf.RoundToInt(v * 100f) + "%", 26f, UiKit.Gold, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(120f, 46f), new Vector2(230f, y));
            UiKit.ButtonAt(root, "Plus", "+", () => onChange(Mathf.Round(Mathf.Min(1f, v + 0.1f) * 10f) / 10f), new Vector2(0.5f, 1f), new Vector2(52f, 46f), new Vector2(340f, y), UiKit.PanelLight, 28);
        }

        private static void Sensitivity(RectTransform root, string label, float y, float value, Action<float> onChange)
        {
            Row(root, label, y);
            float v = Mathf.Clamp(value, 0.25f, 3f);
            UiKit.ButtonAt(root, "Minus", "−", () => onChange(Mathf.Max(0.25f, v - 0.25f)), new Vector2(0.5f, 1f), new Vector2(52f, 46f), new Vector2(120f, y), UiKit.PanelLight, 28);
            UiKit.LabelAt(root, "Value", v.ToString("0.00"), 26f, UiKit.Gold, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(120f, 46f), new Vector2(230f, y));
            UiKit.ButtonAt(root, "Plus", "+", () => onChange(Mathf.Min(3f, v + 0.25f)), new Vector2(0.5f, 1f), new Vector2(52f, 46f), new Vector2(340f, y), UiKit.PanelLight, 28);
        }

        private static void Toggle(RectTransform root, string label, float y, bool value, Action<bool> onChange)
        {
            Row(root, label, y);
            UiKit.ButtonAt(root, "Toggle", value ? "Вкл" : "Выкл", () => onChange(!value), new Vector2(0.5f, 1f), new Vector2(160f, 46f), new Vector2(230f, y), value ? UiKit.Green : UiKit.PanelLight, 26);
        }

        private static void Cycle(RectTransform root, string label, float y, string value, Action onClick)
        {
            Row(root, label, y);
            UiKit.ButtonAt(root, "Cycle", value, onClick, new Vector2(0.5f, 1f), new Vector2(220f, 46f), new Vector2(230f, y), UiKit.PanelLight, 24);
        }
    }
}
