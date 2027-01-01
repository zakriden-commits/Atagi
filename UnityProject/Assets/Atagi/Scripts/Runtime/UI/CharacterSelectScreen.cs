using System;
using UnityEngine;
using UnityEngine.UI;

namespace Atagi.Game.UI
{
    /// <summary>
    /// Стартовый экран новичка: портрет «Рыжика» + кнопка «Выбрать».
    /// После выбора экран гаснет (ScreenFader) и начинается вход/игра.
    ///
    /// Портрет берётся из Resources/Atagi/UI/Ryzhik_Select (png/jpg, необязательно) —
    /// если файла нет, рисуется стилизованная заглушка.
    /// </summary>
    public sealed class CharacterSelectScreen : MonoBehaviour
    {
        public const string PortraitResource = "Atagi/UI/Ryzhik_Select";

        private Action<string> _onChosen;
        private Canvas _canvas;
        private bool _chosen;

        public static CharacterSelectScreen Create(string nickname, Action<string> onChosen)
        {
            var go = new GameObject("CharacterSelect");
            var screen = go.AddComponent<CharacterSelectScreen>();
            screen._onChosen = onChosen;
            screen.Build(nickname);
            return screen;
        }

        private void Build(string nickname)
        {
            UiKit.EnsureEventSystem();

            _canvas = UiKit.CreateCanvas("SelectCanvas", 50);
            _canvas.transform.SetParent(transform, false);

            // Фон-градиент (две плашки: тёмная основа + зимняя дымка сверху).
            Image background = UiKit.CreateImage("Background", _canvas.transform, UiKit.WhiteSprite, new Color(0.03f, 0.06f, 0.10f, 0.97f));
            UiKit.Stretch(background.rectTransform);

            Image glow = UiKit.CreateImage("Glow", _canvas.transform, UiKit.CircleSprite(256), new Color(0.30f, 0.52f, 0.75f, 0.16f));
            UiKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(860f, 860f));

            // Заголовок
            Text title = UiKit.CreateText("Title", _canvas.transform, "ВЫБОР ПЕРСОНАЖА", 30, new Color(0.96f, 0.97f, 0.99f, 0.95f), TextAnchor.MiddleCenter);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(760f, 42f));

            Text subtitle = UiKit.CreateText("Subtitle", _canvas.transform,
                string.IsNullOrEmpty(nickname) ? "Зимний сезон · Чечня" : nickname + " · зимний сезон",
                16, new Color(0.66f, 0.76f, 0.85f, 0.85f), TextAnchor.MiddleCenter);
            UiKit.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(760f, 24f));

            BuildCard();

            Text hint = UiKit.CreateText("Hint", _canvas.transform,
                "Это твой стартовый герой — «Рыжик». Сменить скин можно будет в игре.",
                14, new Color(1f, 1f, 1f, 0.42f), TextAnchor.MiddleCenter);
            UiKit.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(900f, 22f));
        }

        private void BuildCard()
        {
            Image card = UiKit.CreateRoundedPanel("Card", _canvas.transform, new Color(0.06f, 0.11f, 0.17f, 0.92f), 22);
            UiKit.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(560f, 430f));

            BuildPortrait(card.rectTransform);

            Text name = UiKit.CreateText("Name", card.rectTransform, "Рыжик", 26, new Color(0.96f, 0.97f, 0.99f, 0.98f), TextAnchor.MiddleCenter);
            UiKit.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(480f, 32f));

            Text role = UiKit.CreateText("Role", card.rectTransform, "Новичок · зимняя куртка", 14, new Color(0.95f, 0.84f, 0.56f, 0.95f), TextAnchor.MiddleCenter);
            UiKit.Place(role.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(480f, 20f));

            Button choose = UiKit.CreateButton("Choose", card.rectTransform, "Выбрать", new Color(0.15f, 0.52f, 0.42f, 1f), Color.white, 20);
            UiKit.Place(choose.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(300f, 44f));
            choose.onClick.AddListener(() => Select("Ryzhik"));
        }

        private void BuildPortrait(RectTransform card)
        {
            RectTransform frame = UiKit.CreateRect("PortraitFrame", card);
            UiKit.Place(frame, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(494f, 250f));

            Image frameBackground = UiKit.CreateImage("FrameBg", frame, UiKit.RoundedSprite(14), new Color(0.10f, 0.17f, 0.24f, 1f));
            UiKit.Stretch(frameBackground.rectTransform);

            Texture2D portrait = null;

            if (!string.IsNullOrEmpty(PortraitResource))
                portrait = Resources.Load<Texture2D>(PortraitResource);

            if (portrait != null)
            {
                RawImage photo = UiKit.CreateRawImage("Portrait", frame, Color.white);
                UiKit.Stretch(photo.rectTransform, 6f, 6f, 6f, 6f);
                photo.texture = portrait;

                var aspect = photo.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio = (float)portrait.width / Mathf.Max(1, portrait.height);
            }
            else
            {
                // Заглушка: круг-портрет + инициал, если картинку ещё не положили.
                Image blob = UiKit.CreateImage("Blob", frame, UiKit.CircleSprite(256), new Color(0.76f, 0.49f, 0.32f, 0.9f));
                UiKit.Place(blob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(150f, 150f));

                Image shoulders = UiKit.CreateImage("Shoulders", frame, UiKit.RoundedSprite(26), new Color(0.26f, 0.31f, 0.40f, 1f));
                UiKit.Place(shoulders.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(230f, 74f));

                Text initial = UiKit.CreateText("Initial", frame, "Р", 64, new Color(0.10f, 0.08f, 0.06f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Place(initial.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(150f, 150f));
            }

            Image badge = UiKit.CreateRoundedPanel("Badge", frame, new Color(0.15f, 0.52f, 0.42f, 0.95f), 10);
            UiKit.Place(badge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(112f, 24f));

            Text badgeText = UiKit.CreateText("BadgeText", badge.rectTransform, "СТАРТОВЫЙ", 11, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
            UiKit.Stretch(badgeText.rectTransform, 6f, 2f, 6f, 2f);
        }

        private void Select(string skinId)
        {
            if (_chosen)
                return;

            _chosen = true;

            ScreenFader fader = ScreenFader.Create();

            fader.FadeOut(0.45f, () =>
            {
                Action<string> callback = _onChosen;
                _onChosen = null;

                Destroy(gameObject);

                if (callback != null)
                    callback(skinId);
            });
        }
    }
}
